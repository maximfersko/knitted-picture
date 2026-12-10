#nullable enable

using System;
using System.Collections.Generic;
using KnittedPicture.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KnittedPicture.Game
{
    /// <summary>
    /// Закрытый сундук готовится к рывку, открывает крышку и выпускает награды.
    /// Монеты попадают в лоток, после них игрок выбирает бустер и моток.
    /// Награда записывается только в самом конце: закрыл посередине — сундук остался тем же.
    /// </summary>
    public sealed class ChestOpening : Popup
    {
        private enum Step
        {
            Closed,
            Opening,
            Boosters,
            Yarns,
            Transition,
            Done,
        }

        private const float CardH = 150f;
        private const float CardItemY = 39f;
        private const float CardItemScale = 60f / 76f;

        private readonly ChestContents _contents;
        private readonly Action _finished;
        private readonly RectTransform _stage;
        private readonly float _w;
        private readonly float _h;
        private readonly ChestView _chest;
        private readonly ChestRewardPreview _rewards;
        private readonly List<GameObject?> _rewardObjects = new List<GameObject?>();
        private readonly CanvasGroup _hintGroup;
        private readonly Text _stepTitle;
        private readonly Text _description;
        private readonly RectTransform _button;
        private readonly Text _buttonLabel;
        private readonly CanvasGroup _buttonGroup;
        private readonly GameObject _skipOpening;
        private readonly List<RectTransform> _tray = new List<RectTransform>();
        private readonly List<(RectTransform root, RectTransform visual, CanvasGroup group, Image outline)> _cards =
            new List<(RectTransform, RectTransform, CanvasGroup, Image)>();

        private Step _step;
        private int _pick = -1;
        private int _booster = -1;
        private bool _claimed;
        private bool _selectable;
        private Action? _confirm;
        private bool _confirming;
        private bool _coinsShown;
        private readonly List<(GameObject? model, RectTransform? sprite)> _coinFlights =
            new List<(GameObject?, RectTransform?)>();
        private const int CoinFlightMotion = 54;
        private const int CardMotion = 51;
        private const int ChestMotion = 52;

        public ChestOpening(App app, Action finished, Action? closed = null)
            : base(app, menu: true)
        {
            _finished = finished;
            Closed = closed;
            _contents = app.Progress.PeekChest();
            Card.gameObject.SetActive(false);
            var dim = Root.Find("Dim").GetComponent<Image>();
            dim.color = Palette.Hex("#23382E");

            // Сцена совпадает с колонкой экрана: те же координаты, что и у остальных экранов.
            _stage = Ui.Node(Root, "Stage");
            var frame = app.Frame;
            _stage.anchorMin = frame.anchorMin;
            _stage.anchorMax = frame.anchorMax;
            _stage.pivot = frame.pivot;
            _stage.anchoredPosition = frame.anchoredPosition;
            _stage.sizeDelta = frame.sizeDelta;
            _w = app.Width;
            _h = app.Height;

            var catcher = Ui.Image(_stage, "Hit", null, Color.clear, true);
            Ui.Stretch(catcher.rectTransform);
            var catcherTap = catcher.gameObject.AddComponent<Tap>();
            catcherTap.PressFeedback = false;
            catcherTap.ClickSound = false;
            catcherTap.OnClick(OnStageTap);

            var rewardsNode = Ui.Stretch(Ui.Node(_stage, "RewardPreview"));
            var rewardsImage = rewardsNode.gameObject.AddComponent<RawImage>();
            rewardsImage.raycastTarget = false;
            _rewards = rewardsNode.gameObject.AddComponent<ChestRewardPreview>();
            _rewards.Configure();
            RewardFlightArea();

            Ui.Label(_stage, ChestScreen.Title(_contents.Rarity), 26, Color.white, 16, _h * 0.06f, _w - 32, 36);
            RarityStyle.Chip(_stage, _contents.Rarity, _w / 2f, _h * 0.06f + 50f, 0f, Gender.Masculine);
            _chest = ChestView.Create(_stage, _w / 2f, _h * 0.42f, 210f, _contents.Rarity);
            var hint = Ui.Label(_stage, L.T("Тапни, чтобы открыть"), 16, Palette.WithAlpha(Color.white, 0.8f), 16, _h * 0.42f + 120f, _w - 32, 24, false);
            _hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            _stepTitle = Ui.Label(_stage, string.Empty, 21, Color.white, 16, StepTitleY, _w - 32, 30);
            _description = Ui.Label(_stage, string.Empty, 14, Palette.WithAlpha(Color.white, 0.82f), 24, CardsTop + CardH + 14f, _w - 48, 44, false);
            _description.lineSpacing = 0.95f;
            Ui.Fit(_description, 11);

            var tap = MenuStyle.PrimaryButton(_stage, L.T("Взять"), 24, _h - 96f, _w - 48f, 60f);
            _button = (RectTransform)tap.transform;
            _buttonLabel = _button.GetComponentInChildren<Text>();
            _buttonGroup = _button.gameObject.AddComponent<CanvasGroup>();
            _buttonGroup.alpha = 0f;
            _buttonGroup.blocksRaycasts = false;
            var skip = Ui.TextButton(_stage, L.T("Пропустить"), 24f, _h - 84f, _w - 48f, 48f, Color.white, 15f);
            _skipOpening = skip.gameObject;
            _skipOpening.SetActive(false);
            skip.OnClick(SkipOpening);
            tap.OnClick(() =>
            {
                if (!IsOpen || _confirming || _confirm == null)
                {
                    return;
                }

                _confirming = true;
                _buttonGroup.blocksRaycasts = false;
                _selectable = false;
                foreach (var card in _cards)
                {
                    card.root.GetComponent<Tap>().Interactable = false;
                }

                _confirm();
            });

            // Короткая постановка не меняет позу корпуса и прерывается первым тапом.
            var chest = _chest.Root;
            var rest = chest.anchoredPosition;
            var chestGroup = chest.gameObject.AddComponent<CanvasGroup>();
            if (!Tweens.Calm)
            {
                chest.anchoredPosition = rest + new Vector2(0, 20f);
                chestGroup.alpha = 0f;
                Tweens.Run(chest, 0.3f, t =>
                {
                    chest.anchoredPosition = Vector2.Lerp(rest + new Vector2(0, 20f), rest, t);
                    chestGroup.alpha = t;
                }, Ease.OutCubic, () =>
                {
                    if (!IsOpen || _step != Step.Closed) { return; }
                    _chest.Breathe();
                    _chest.Shine(0.28f, 0.06f);
                }, channel: ChestMotion);
            }
            else
            {
                _chest.Shine(0.28f, 0f);
            }
            Tweens.Run(hint, 1.8f, t => hint.color = Palette.WithAlpha(Color.white, 0.45f + 0.4f * Ease.Bump(t)), null, null, 0.8f, true);
        }

        /// <summary>Назад можно, пока награда не записана: сундук останется тем же.</summary>
        public override bool Closable => !_claimed && _step != Step.Opening;

        protected override bool CloseOnDim => false;

        private float ChestTopY => Mathf.Min(Mathf.Max(_h * 0.19f, 132f), Mathf.Max(60f, _h - 492f));

        private float TrayY => ChestTopY + 96f;

        private float StepTitleY => TrayY + 52f;

        private float CardsTop => StepTitleY + 40f;

        private void RewardFlightArea()
        {
            var top = Mathf.Max(0f, ChestTopY - 90f);
            _rewards.SetArea(0, top, _w, CardsTop + 95f - top);
        }

        private void RewardRowArea() => _rewards.SetArea(0, CardsTop + 4f, _w, 88f);

        private float CardW => Mathf.Min(104f, (_w - 32f - 20f) / 3f);

        private void OnStageTap()
        {
            if (_step == Step.Opening)
            {
                SkipOpening();
                return;
            }
            if (_step != Step.Closed) { return; }

            _step = Step.Opening;
            _skipOpening.SetActive(!Tweens.Calm);
            var chestRoot = _chest.Root;
            Tweens.Kill(chestRoot, ChestMotion);
            chestRoot.GetComponent<CanvasGroup>().alpha = 1f;
            var rest = new Vector2(chestRoot.anchoredPosition.x, -_h * 0.42f);
            var current = chestRoot.anchoredPosition;
            Tweens.Fade(_hintGroup, _hintGroup.alpha, 0f, 0.16f);
            if (Tweens.Calm)
            {
                chestRoot.anchoredPosition = rest;
                RevealChest();
                return;
            }

            Sfx.Play(Sound.Needles, 0.4f);
            Tweens.Run(chestRoot, 0.20f, t =>
            {
                chestRoot.anchoredPosition = Vector2.Lerp(current, rest - Vector2.up * 9f, t);
                chestRoot.localScale = Vector3.one * (1f - 0.06f * t);
            }, Ease.InCubic, RevealChest, channel: ChestMotion);
        }

        /// <summary>Сразу показывает ту же раскладку, даже если крышка ещё не начала открываться.</summary>
        private void SkipOpening()
        {
            if (!IsOpen || _step != Step.Opening || !_chest.FinishOpen())
            {
                return;
            }

            SettleChest(instant: true);
        }

        private void RevealChest()
        {
            if (!IsOpen || _step != Step.Opening) { return; }
            var chest = _chest.Root;
            if (_chest.Open(() => SettleChest()))
            {
                if (!Tweens.Calm && _step == Step.Opening)
                {
                    var from = chest.anchoredPosition;
                    Tweens.Run(chest, 0.36f, t =>
                    {
                        chest.anchoredPosition = from + Vector2.up * (9f * t + 14f * Ease.Bump(t));
                        chest.localScale = Vector3.one * (Mathf.Lerp(0.94f, 1f, t) + 0.08f * Ease.Bump(t));
                    }, Ease.OutCubic, channel: ChestMotion);
                }

                return;
            }

            _step = Step.Closed;
            _skipOpening.SetActive(false);
            chest.anchoredPosition = new Vector2(chest.anchoredPosition.x, -_h * 0.42f);
            chest.localScale = Vector3.one;
            Tweens.Kill(_hintGroup);
            _hintGroup.alpha = 1f;
        }

        private void SettleChest(bool instant = false)
        {
            if (!IsOpen || _step != Step.Opening) { return; }
            if (instant)
            {
                StopCoinFlights();
                Tweens.Kill(_hintGroup);
                _hintGroup.alpha = 0f;
            }

            var chest = _chest.Root;
            Tweens.Kill(chest, ChestMotion);
            var from = chest.anchoredPosition;
            var fromScale = chest.localScale;
            var to = new Vector2(from.x, -ChestTopY);

            void Arrived()
            {
                if (!IsOpen || _step != Step.Opening) { return; }
                if (!_coinsShown)
                {
                    _coinsShown = true;
                    ShowCoins(instant);
                }

                if (Tweens.Calm || instant) { ShowBoosters(instant); }
                else
                {
                    Tweens.Delay(_stage, 0.48f, () =>
                    {
                        if (IsOpen && _step == Step.Opening) { ShowBoosters(); }
                    });
                }
            }

            if (Tweens.Calm || instant)
            {
                chest.anchoredPosition = to;
                chest.localScale = Vector3.one * 0.66f;
                Arrived();
                return;
            }

            Haptics.Play(Haptic.Soft);
            Sfx.Play(Sound.Puff, 0.7f);
            _chest.Fluff(_stage, new[] { Palette.CoinSoft, Palette.Hex("#F3D9C4"), Palette.Hex("#DCE3EC"), Color.white }, 12);
            Tweens.Run(chest, 0.24f, t =>
            {
                chest.anchoredPosition = Vector2.Lerp(from, to, t);
                chest.localScale = Vector3.Lerp(fromScale, Vector3.one * 0.66f, t);
            }, Ease.OutCubic, Arrived, channel: ChestMotion);
        }

        // ---------- Лоток: что уже твоё ----------

        private RectTransform AddTrayChip(Action<RectTransform> icon, string text, bool wideLabel = false)
        {
            var label = Ui.Label(_stage, text, 15, MenuStyle.Ink, true, TextAnchor.MiddleLeft);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            // Два коротких чипа оставляют имени мотка остальную ширину, включая узкий экран.
            var w = wideLabel ? Mathf.Clamp(label.preferredWidth + 46f, 104f, _w - 192f) : 72f;
            var chip = Ui.Card(_stage, "Chip", 0, TrayY, w, 40, 12, MenuStyle.Paper, MenuStyle.Line, 1f);
            chip.pivot = new Vector2(0.5f, 0.5f);
            icon(chip);
            label.rectTransform.SetParent(chip, false);
            Ui.Place(label.rectTransform, 40f, 0f, w - 46f, 40f);
            label.resizeTextForBestFit = false;
            while (label.fontSize > 10 && label.preferredWidth > w - 46f)
            {
                label.fontSize--;
            }
            _tray.Add(chip);
            if (!Tweens.Calm)
            {
                chip.localScale = Vector3.one * 0.9f;
                Tweens.Scale(chip, 0.9f, 1f, 0.2f, Ease.OutCubic);
            }
            LayoutTray();
            return chip;
        }

        /// <summary>Фишки лотка — ровным рядом по центру; новая сдвигает остальные плавно.</summary>
        private void LayoutTray()
        {
            const float gap = 8f;
            var width = (_tray.Count - 1) * gap;
            foreach (var chip in _tray) { width += chip.sizeDelta.x; }
            var x0 = (_w - width) / 2f;
            for (var i = 0; i < _tray.Count; i++)
            {
                var chip = _tray[i];
                var w = chip.sizeDelta.x;
                var from = chip.anchoredPosition;
                var to = new Vector2(x0 + w / 2f, -(TrayY + 20f));
                x0 += w + gap;
                if (i == _tray.Count - 1)
                {
                    chip.anchoredPosition = to;
                    continue;
                }

                Tweens.Kill(chip, 53);
                if (Tweens.Calm) { chip.anchoredPosition = to; }
                else { Tweens.Run(chip, 0.2f, t => chip.anchoredPosition = Vector2.Lerp(from, to, t), Ease.OutCubic, channel: 53); }
            }
        }

        private void ShowCoins(bool instant)
        {
            RewardFlightArea();
            var chip = AddTrayChip(c => Ui.Coin(c, 22, 20, 24), "+" + _contents.Coins);
            if (Tweens.Calm || instant) { return; }
            var target = Ui.WorldCenter(chip);
            var from = _chest.Mouth;
            var unit = _stage.lossyScale.x;
            const int flyers = 5;
            for (var i = 0; i < flyers; i++)
            {
                var coin = _rewards.Booster(null);
                var sprite = coin == null ? Ui.Coin(_stage, 0, 0, 24) : null;
                var flight = (coin, sprite);
                _coinFlights.Add(flight);
                var spread = (i - (flyers - 1) / 2f) / flyers;
                var peak = from + new Vector3(spread * 160f * unit, 65f * unit, 0);
                var angle = spread * 70f;
                if (sprite != null) { sprite.position = from; sprite.gameObject.SetActive(false); }
                if (coin != null) { _rewards.Position(coin, from, 0.45f); _rewards.Opacity(coin, 0f); }
                Tweens.Run(_stage, 0.33f, t =>
                {
                    var u = 1f - t;
                    var position = u * u * from + 2f * u * t * peak + t * t * target;
                    if (coin != null)
                    {
                        _rewards.Opacity(coin, 1f);
                        _rewards.Position(coin, position, Mathf.Lerp(0.45f, 0.62f, t), angle * t);
                    }
                    if (sprite != null)
                    {
                        sprite.gameObject.SetActive(true);
                        sprite.position = position;
                        sprite.localRotation = Quaternion.Euler(0f, 0f, angle * t);
                    }
                }, Ease.OutCubic, () =>
                {
                    _coinFlights.Remove(flight);
                    RemoveFlight(flight);
                    if (IsOpen) { Sfx.Play(Sound.Coin, 0.25f); }
                }, i * 0.035f, channel: CoinFlightMotion);
            }
        }

        private void StopCoinFlights()
        {
            Tweens.Kill(_stage, CoinFlightMotion);
            foreach (var flight in _coinFlights)
            {
                RemoveFlight(flight);
            }

            _coinFlights.Clear();
        }

        private void RemoveFlight((GameObject? model, RectTransform? sprite) flight)
        {
            _rewards.Remove(flight.model);
            if (flight.sprite != null)
            {
                flight.sprite.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(flight.sprite.gameObject);
            }
        }

        // ---------- Карточки выбора ----------

        /// <summary>Пустая карточка в слоте index; видимая часть вылетает из сундука и встаёт на место.</summary>
        private (RectTransform root, RectTransform visual, CanvasGroup group, Image outline) AddCard(int index, int count)
        {
            var w = CardW;
            const float gap = 10f;
            var x0 = _w / 2f - (count * w + (count - 1) * gap) / 2f;
            var root = Ui.Place(Ui.Node(_stage, "Choice" + index), x0 + index * (w + gap), CardsTop, w, CardH);
            var hit = Ui.Image(root, "Hit", null, Color.clear, true);
            Ui.Stretch(hit.rectTransform);
            var visual = Ui.PlaceCenter(Ui.Node(root, "Visual"), w / 2f, CardH / 2f, w, CardH);
            var group = visual.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var outline = Ui.Image(visual, "Selected", Art.RoundRectOutline(12f, 2f), Palette.CoinSoft);
            outline.type = Image.Type.Sliced;
            outline.pixelsPerUnitMultiplier = Art.Density;
            Ui.PlaceCenter(outline.rectTransform, w / 2f, CardH / 2f, w - 2f, CardH - 2f);
            outline.gameObject.SetActive(false);

            var card = (root, visual, group, outline);
            _cards.Add(card);
            var tap = root.gameObject.AddComponent<Tap>();
            tap.PressFeedback = false;
            tap.OnClick(() => Select(index));
            return card;
        }

        /// <summary>Проявляет карточку и сообщает о завершении её входа.</summary>
        private void EnterCard(RectTransform visual, CanvasGroup group, GameObject? item, float delay, Action arrived, bool instant = false)
        {
            var target = visual.TransformPoint(new Vector3(0, CardH / 2f - CardItemY, 0));
            _rewardObjects.Add(item);
            if (Tweens.Calm || instant)
            {
                group.alpha = 1f;
                if (item != null) { _rewards.Position(item, target, CardItemScale); }
                arrived();
                return;
            }
            group.alpha = 0f;
            var from = _chest.Mouth;
            var unit = _stage.lossyScale.x;
            var launch = from + Vector3.up * 22f * unit;
            var peak = (launch + target) * 0.5f + Vector3.up * 42f * unit;
            if (item != null) { _rewards.Position(item, from, CardItemScale); _rewards.Opacity(item, 0f); }
            Tweens.Run(visual, 0.52f, t =>
            {
                group.alpha = Mathf.Clamp01((t - 0.76f) / 0.24f);
                if (item == null) { return; }
                _rewards.Opacity(item, 1f);
                Vector3 position;
                float turn;
                if (t < 0.16f)
                {
                    position = Vector3.Lerp(from, launch, t / 0.16f);
                    turn = 20f;
                }
                else if (t < 0.76f)
                {
                    var u = (t - 0.16f) / 0.60f;
                    var v = 1f - u;
                    position = v * v * launch + 2f * v * u * peak + u * u * target;
                    turn = 20f * (1f - u);
                }
                else
                {
                    var u = (t - 0.76f) / 0.24f;
                    position = target + Vector3.up * (3f * unit * Mathf.Sin(u * Mathf.PI) * (1f - u));
                    turn = 5f * Mathf.Sin(u * Mathf.PI) * (1f - u);
                }
                _rewards.Position(item, position, CardItemScale, turn);
            }, null, arrived, delay, channel: CardMotion);
        }

        /// <summary>Выбор: карточка приподнимается с зелёной рамкой, остальные отступают в тень.</summary>
        private void Select(int index)
        {
            if (!_selectable || (_step != Step.Boosters && _step != Step.Yarns))
            {
                return;
            }

            if (_pick == index) { return; }
            _pick = index;
            for (var i = 0; i < _cards.Count; i++)
            {
                var (_, visual, group, outline) = _cards[i];
                var chosen = i == index;
                var item = i < _rewardObjects.Count ? _rewardObjects[i] : null;
                outline.gameObject.SetActive(chosen);
                group.alpha = 1f;
                Tweens.Kill(visual, CardMotion);
                if (item == null) { continue; }
                var from = _rewards.WorldPosition(item);
                var target = visual.TransformPoint(new Vector3(0, CardH / 2f - CardItemY + (chosen && !Tweens.Calm ? 5f : 0f), 0));
                if (Tweens.Calm) { _rewards.Position(item, target, CardItemScale); }
                else { Tweens.Run(visual, 0.16f, t => _rewards.Position(item, Vector3.Lerp(from, target, t), CardItemScale), Ease.OutCubic, channel: CardMotion); }
            }

            if (_step == Step.Boosters)
            {
                var type = _contents.Boosters[index];
                _description.text = BoosterInfo.Description(type);
            }
            else
            {
                var yarn = YarnCatalog.All[_contents.Yarns[index]];
                var set = SetOf(yarn.Id);
                // Выбор со смыслом: что даст моток — новый бонус, следующий уровень или монеты за повтор.
                var level = App.Progress.YarnLevel(yarn.Id);
                var perk = YarnCatalog.PerkOf(yarn.Id);
                _description.text = !App.Progress.PerksOpen
                    ? (level == 0 ? L.F("{0}. Набор «{1}»", yarn.Description, set) : L.T("Уже есть: повтор поднимет уровень мотка"))
                    : level == 0
                    ? L.F("Набор «{0}». Бонус: {1}", set, YarnCatalog.PerkText(perk, YarnCatalog.Power(yarn.Id, 1)))
                    : level < YarnCatalog.MaxLevel
                        ? L.F("Уровень {0}: {1}", level + 1, YarnCatalog.PerkText(perk, YarnCatalog.Power(yarn.Id, level + 1)))
                        : App.Progress.IsGolden(yarn.Id)
                            ? L.F("Уже золотой: повтор даст {0} {1}", YarnCatalog.DuplicateCoins(yarn.Rarity), YarnCatalog.CoinsWord(YarnCatalog.DuplicateCoins(yarn.Rarity)))
                            : L.F("Шаг к золотой версии: {0} из {1}", App.Progress.GoldProgress(yarn.Id) + 1, YarnCatalog.GoldenAfter);
                _description.text = L.F("{0}. Редкость: {1}", _description.text, Rarities.Name(yarn.Rarity, Gender.Masculine));
            }

            ShowButton(L.T("Взять"));
        }

        /// <summary>
        /// Тихая ссылка «Не сейчас» под кнопкой «Взять на спицы»: закрывает окно как «Готово». Появляется вместе с кнопкой.
        /// </summary>
        private CanvasGroup BuildLaterLink()
        {
            var node = Ui.Place(Ui.Node(_stage, "Later"), 24, _h - 44f, _w - 48f, 44f);
            var group = node.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            Ui.Stretch(Ui.Image(node, "Hit", null, Color.clear, true).rectTransform);
            Ui.Label(node, L.T("Не сейчас"), 15, Palette.WithAlpha(Color.white, 0.7f), 0, 0, _w - 48f, 44f, false);
            node.gameObject.AddComponent<Tap>().OnClick(() =>
            {
                Close();
                _finished();
            });
            return group;
        }

        private void ShowButton(string text)
        {
            _buttonLabel.text = text;
            _confirming = false;
            _buttonGroup.blocksRaycasts = true;
            Tweens.Kill(_buttonGroup);
            if (_buttonGroup.alpha < 0.99f)
            {
                Tweens.Fade(_buttonGroup, _buttonGroup.alpha, 1f, 0.2f);
            }
        }

        private void HideButton()
        {
            _buttonGroup.blocksRaycasts = false;
            Tweens.Kill(_buttonGroup);
            Tweens.Fade(_buttonGroup, _buttonGroup.alpha, 0f, 0.15f);
        }

        /// <summary>Выбранная карточка улетает в лоток, остальные тают.</summary>
        private void ClearCards(int chosen, Vector3 to)
        {
            RewardFlightArea();
            for (var i = 0; i < _cards.Count; i++)
            {
                var (root, visual, group, _) = _cards[i];
                var item = i < _rewardObjects.Count ? _rewardObjects[i] : null;
                root.GetComponent<Tap>().Interactable = false;
                Tweens.Kill(visual, CardMotion);
                if (Tweens.Calm)
                {
                    _rewards.Remove(item);
                    UnityEngine.Object.Destroy(root.gameObject);
                    continue;
                }
                var from = item != null ? _rewards.WorldPosition(item) : visual.position;
                var isChosen = i == chosen;
                Tweens.Run(visual, 0.24f, t =>
                {
                    group.alpha = 1f - t;
                    if (item == null) { return; }
                    if (isChosen) { _rewards.Position(item, Vector3.Lerp(from, to, t), Mathf.Lerp(CardItemScale, 0.65f, t)); }
                    else
                    {
                        var drop = Vector3.down * (12f * visual.lossyScale.y * t);
                        _rewards.Position(item, from + drop, Mathf.Lerp(CardItemScale, 0.32f, t));
                    }
                }, Ease.InOutCubic, () => { _rewards.Remove(item); UnityEngine.Object.Destroy(root.gameObject); });
            }
            _cards.Clear();
            _rewardObjects.Clear();
            _pick = -1;
            _selectable = false;
            _description.text = string.Empty;
        }

        // ---------- Шаг 1: бустер ----------

        private void ShowBoosters(bool instant = false)
        {
            RewardFlightArea();
            _step = Step.Boosters;
            _skipOpening.SetActive(false);
            _stepTitle.text = L.T("Выбери бустер");
            var count = _contents.BoosterCount;
            _description.text = L.F("Выбери 1 из {0}. Тапни, чтобы узнать, что он делает", _contents.Boosters.Length);
            var options = _contents.Boosters;
            var remaining = options.Length;
            for (var i = 0; i < options.Length; i++)
            {
                var type = options[i];
                var (_, visual, group, _) = AddCard(i, options.Length);
                var w = CardW;
                var item = _rewards.Booster(type);
                if (item == null)
                {
                    Ui.IconImage(visual, BoosterInfo.Icon(type), Palette.CoinSoft, w / 2f, CardItemY, 45, physical: true);
                }

                Ui.Fit(Ui.Label(visual, BoosterInfo.Name(type), 15, Color.white, 6, 82, w - 12, 22), 11);
                Ui.Label(visual, "×" + count, 13, Palette.CoinSoft, 0, 106, w, 20);
                Ui.Fit(Ui.Label(visual, L.F("в запасе {0}", App.Progress.Stock(type)), 11, Palette.WithAlpha(Color.white, 0.8f), 4, 130, w - 8, 16, false), 9);
                EnterCard(visual, group, item, i * 0.08f, () =>
                {
                    if (IsOpen && _step == Step.Boosters && --remaining == 0) { _selectable = true; RewardRowArea(); }
                }, instant);
            }

            _confirm = () =>
            {
                if (!IsOpen || _step != Step.Boosters || _pick < 0) { return; }
                _step = Step.Transition;
                _booster = _pick;
                var type = _contents.Boosters[_booster];
                HideButton();
                var chip = AddTrayChip(c =>
                {
                    var circle = Ui.Image(c, "Back", Art.Circle, MenuStyle.Surface);
                    Ui.PlaceCenter(circle.rectTransform, 22, 20, 30, 30);
                    Ui.IconImage(c, BoosterInfo.Icon(type), MenuStyle.Accent, 22, 20, 18);
                }, "×" + _contents.BoosterCount);
                ClearCards(_booster, Ui.WorldCenter(chip));
                Tweens.Delay(_stage, Tweens.Calm ? 0.05f : 0.3f, () =>
                {
                    if (IsOpen && _step == Step.Transition) { ShowYarns(); }
                });
            };
        }

        // ---------- Шаг 2: моток ----------

        private void ShowYarns()
        {
            RewardFlightArea();
            _step = Step.Yarns;
            _stepTitle.text = L.T("Выбери моток");
            _description.text = App.Progress.PerksOpen
                ? L.T("Моток на спицах приносит монеты. Повтор делает его сильнее")
                : L.F("С уровня {0} моток на спицах начнёт приносить монеты", YarnCatalog.PerksFromLevel);
            var options = _contents.Yarns;
            var remaining = options.Length;
            for (var i = 0; i < options.Length; i++)
            {
                var yarn = YarnCatalog.All[options[i]];
                var card = AddCard(i, options.Length);
                var visual = card.visual;
                var w = CardW;

                var golden = App.Progress.IsGolden(yarn.Id);
                var item = _rewards.Yarn(yarn, golden);
                if (item == null)
                {
                    YarnView.Create(visual, yarn, w / 2f, CardItemY, 53, true, animate: false);
                }

                var front = Ui.Node(visual, "Details");
                Ui.Place(front, 0, 0, w, CardH);
                var rarityChip = Ui.Box(front, "RarityChip", 6f, RarityStyle.Soft(yarn.Rarity)).rectTransform;
                Ui.Place(rarityChip, 4f, 72f, w - 8f, 16f);
                Ui.Fit(Ui.Label(rarityChip, Rarities.Name(yarn.Rarity, Gender.Masculine), 10, RarityStyle.Ink(yarn.Rarity),
                    2f, 0f, w - 12f, 16f), 8);
                // Лицо: имя, под ним строка выгоды (когда бонусы открыты), внизу чип состояния.
                var perksOpen = App.Progress.PerksOpen;
                var name = perksOpen
                    ? Ui.Label(front, yarn.Name, 13, Color.white, 6, 90, w - 12, 22)
                    : Ui.Label(front, yarn.Name, 13, Color.white, 6, 90, w - 12, 34);
                name.lineSpacing = 0.85f;
                Ui.Fit(name, perksOpen ? 9 : 10);
                var perkOf = YarnCatalog.PerkOf(yarn.Id);
                var powerAfter = App.Progress.PowerAfterTake(yarn.Id);
                var stronger = App.Progress.StrongerThanActive(yarn.Id, powerAfter);
                if (perksOpen)
                {
                    var benefit = Ui.Label(front, YarnCatalog.PerkTiny(perkOf, powerAfter), 10, stronger ? Palette.CoinSoft : Color.white, 4, 112, w - 8, 16);
                    Ui.Fit(benefit, 8);
                }
                var isNew = !App.Progress.HasYarn(yarn.Id);
                var yarnLevel = App.Progress.YarnLevel(yarn.Id);
                var levelUp = !isNew && yarnLevel < YarnCatalog.MaxLevel;
                var chipText = isNew ? L.T("новый!") : levelUp ? L.F("ур. {0}!", yarnLevel + 1)
                    : golden ? L.F("+{0} {1}", YarnCatalog.DuplicateCoins(yarn.Rarity), YarnCatalog.CoinsWord(YarnCatalog.DuplicateCoins(yarn.Rarity)))
                    : L.F("золото {0}/{1}", App.Progress.GoldProgress(yarn.Id) + 1, YarnCatalog.GoldenAfter);
                var chip = Ui.Box(front, "State", 11, isNew ? Palette.DangerSoft : levelUp ? MenuStyle.Surface : Palette.CoinSoft).rectTransform;
                Ui.PlaceCenter(chip, w / 2f, 139, w - 16, 22);
                Ui.Fit(Ui.Label(chip, chipText, 12, isNew ? Palette.Danger : levelUp ? MenuStyle.Accent : Palette.CoinInk, 0, 0, w - 16, 22), 9);

                // Значок бонуса в углу: сразу видно, чем поможет моток (когда бонусы уже открыты).
                if (App.Progress.PerksOpen)
                {
                    var perkBack = Ui.Image(front, "Perk", Art.Circle, MenuStyle.Surface);
                    Ui.PlaceCenter(perkBack.rectTransform, 18, 18, 26, 26);
                    YarnCardPopup.PerkIcon(front, YarnCatalog.PerkOf(yarn.Id), 18, 18, 15);
                }

                // Ленточка «сильнее» в правом верхнем углу: этот моток лучше того, что на спицах.
                if (stronger)
                {
                    var ribbonText = Ui.Label(front, L.T("сильнее"), 10, Color.white, 0, 0, 10, 16);
                    var ribbonW = Mathf.Min(ribbonText.preferredWidth + 12f, w - 40f);
                    var ribbon = Ui.Box(front, "Stronger", 8, MenuStyle.Accent).rectTransform;
                    Ui.Place(ribbon, w - 5f - ribbonW, 2f, ribbonW, 16f);
                    ribbonText.rectTransform.SetParent(ribbon, false);
                    Ui.Place(ribbonText.rectTransform, 0, 0, ribbonW, 16f);
                    Ui.Fit(ribbonText, 8);
                }
                EnterCard(visual, card.group, item, i * 0.08f, () =>
                {
                    if (IsOpen && _step == Step.Yarns && --remaining == 0) { _selectable = true; RewardRowArea(); }
                });
            }

            _confirm = () =>
            {
                if (!IsOpen || _step != Step.Yarns || _pick < 0) { return; }
                Claim(_pick);
            };
        }

        private static string SetOf(int yarn)
        {
            foreach (var set in YarnCatalog.Sets)
            {
                if (set.Contains(yarn))
                {
                    return set.Name;
                }
            }

            return string.Empty;
        }

        // ---------- Итог ----------

        private void Claim(int yarnChoice)
        {
            if (!IsOpen || _step != Step.Yarns || _claimed) { return; }
            var big = App.Progress.NextChestBig;
            var granted = App.Progress.ClaimChest(_booster, yarnChoice);
            if (granted == null)
            {
                _confirming = false;
                _selectable = true;
                foreach (var card in _cards) { card.root.GetComponent<Tap>().Interactable = true; }
                _buttonGroup.blocksRaycasts = true;
                return;
            }
            Analytics.Event("chest_open", ("big", big), ("rarity", _contents.Rarity.ToString()), ("level", App.Progress.CurrentLevel));
            App.Save();
            _claimed = true;
            _step = Step.Done;
            HideButton();
            var yarn = YarnCatalog.All[_contents.Yarns[yarnChoice]];
            var levelUp = granted != null && granted.Value.YarnLevelUp;
            var goldStep = granted?.GoldStep ?? 0;
            var duplicate = granted != null && !granted.Value.NewYarn && !levelUp && goldStep == 0;
            var level = App.Progress.YarnLevel(yarn.Id);
            var chip = AddTrayChip(c => YarnView.Create(c, yarn, 22, 20, 28, true),
                duplicate ? "+" + granted!.Value.DuplicateCoins : levelUp ? L.F("ур. {0}", level)
                    : goldStep > 0 ? $"{goldStep}/{YarnCatalog.GoldenAfter}" : yarn.Name,
                wideLabel: !duplicate && !levelUp && goldStep == 0);
            ClearCards(yarnChoice, Ui.WorldCenter(chip));

            _stepTitle.text = L.T("Всё в корзинке");
            _description.text = goldStep >= YarnCatalog.GoldenAfter
                ? L.F("Моток «{0}» стал золотым: особый вид и бонус сильнее", yarn.Name)
                : goldStep > 0
                ? L.F("Моток «{0}»: шаг к золотой версии, {1} из {2}", yarn.Name, goldStep, YarnCatalog.GoldenAfter)
                : duplicate
                ? L.F("Моток «{0}» уже золотой: повтор стал монетами", yarn.Name)
                : levelUp
                    ? L.F("«{0}» теперь уровня {1}: бонус сильнее", yarn.Name, level)
                    : L.F("Новый моток «{0}» в коллекции", yarn.Name);
            _description.rectTransform.anchoredPosition = new Vector2(24, -(CardsTop + 10f));
            if (yarn.Rarity >= Rarity.Rare)
            {
                var itemCenter = chip.TransformPoint(new Vector3(chip.rect.xMin + 22f, chip.rect.yMax - 20f, 0f));
                Fx.RewardStitches(_stage, itemCenter, Palette.CoinSoft);
            }
            else if (!Tweens.Calm) { Fx.Sparkle(_stage, Ui.WorldCenter(chip), Palette.Coin, 10, 60f); }
            Sfx.Play(Sound.Win, 0.5f);
            Haptics.Play(Haptic.Success);

            // Новый или подросший моток сильнее того, что на спицах: сразу предлагаем взять его в работу.
            var progress = App.Progress;
            var power = progress.PowerOf(yarn.Id);
            var active = progress.ActiveYarn;

            // AddYarn сам ставит первый моток на спицы, так что active здесь всегда есть, если бонусы открыты.
            if (granted != null && active >= 0 && progress.StrongerThanActive(yarn.Id, power))
            {
                var perk = YarnCatalog.PerkOf(yarn.Id);
                var offer = L.F("Он сильнее мотка на спицах: {0} вместо {1}", YarnCatalog.PerkShort(perk, power), YarnCatalog.PerkShort(YarnCatalog.PerkOf(active), progress.ActivePower));
                _description.text += "\n" + offer;
                _description.rectTransform.sizeDelta = new Vector2(_w - 48, 78f);
                var later = BuildLaterLink();
                Tweens.Delay(_stage, Tweens.Calm ? 0.05f : 0.5f, () =>
                {
                    if (!IsOpen || _step != Step.Done) { return; }
                    // Кнопка выше обычного: под ней место для ссылки «Не сейчас» с нормальной зоной тапа.
                    _button.anchoredPosition = new Vector2(_button.anchoredPosition.x, -(_h - 116f));
                    ShowButton(L.T("Взять на спицы"));
                    later.blocksRaycasts = true;
                    Tweens.Fade(later, 0f, 1f, 0.2f);
                });
                _confirm = () =>
                {
                    progress.SetActiveYarn(yarn.Id);
                    App.Save();
                    App.Toast(L.F("«{0}» на спицах: {1}", yarn.Name, YarnCatalog.PerkText(perk, power)));
                    Analytics.Event("yarn_equip", ("source", "chest"), ("yarn", yarn.Id), ("perk", perk.ToString()), ("level", progress.YarnLevel(yarn.Id)));
                    Close();
                    _finished();
                };
                return;
            }

            Tweens.Delay(_stage, Tweens.Calm ? 0.05f : 0.5f, () =>
            {
                if (IsOpen && _step == Step.Done) { ShowButton(L.T("Готово")); }
            });
            _confirm = () =>
            {
                Close();
                _finished();
            };
        }
    }

    /// <summary>
    /// «Сундук»: один главный объект — сундук. Под ним звёзды до открытия (или «Открыть»),
    /// что внутри (монеты, бустер на выбор, моток на выбор) и путь из четырёх сундуков, у каждого своя
    /// редкость. Ниже — возможный выигрыш с шансами; описание бустера — по тапу на плитку.
    /// Корзинка пряжи живёт во вкладке «Пряжа», здесь её нет, чтобы не дублировать.
    /// </summary>
    public sealed class ChestScreen : ScreenView
    {
        private RectTransform? _bar;
        private bool _opening;

        /// <summary>Название сундука по редкости: «Обычный сундук» … «Легендарный сундук».</summary>
        public static string Title(Rarity rarity) => rarity switch
        {
            Rarity.Uncommon => L.T("Необычный сундук"),
            Rarity.Rare => L.T("Редкий сундук"),
            Rarity.Epic => L.T("Эпический сундук"),
            Rarity.Legendary => L.T("Легендарный сундук"),
            _ => L.T("Обычный сундук"),
        };

        public ChestScreen(App app)
            : base(app, "ChestScreen", menu: true)
        {
            MenuStyle.Backdrop(Root);
            Ui.RoundButton(Root, Icon.Back, 16, 8, menu: true).OnClick(app.ShowHome);
            Ui.Fit(Ui.Label(Root, L.T("Сундук"), 22, MenuStyle.Ink, 66, 8, W - 66 - 136, 44, true, TextAnchor.MiddleLeft), 15);
            Ui.CoinPill(Root, app.Progress.Coins, W - 16, 8, menu: true);
            var h = H - 64f;
            var content = Ui.Scroll(Root, 0, 64, W, h);
            var y = 6f;
            y = BuildChest(content, y) + 18f;
            y = BuildPrizes(content, y) + 16f;
            y = BuildChestRoute(content, y) + 16f;
            content.sizeDelta = new Vector2(W, Mathf.Max(y + 24f, h));
        }

        private float BuildChest(RectTransform content, float y)
        {
            var progress = App.Progress;
            var cardW = W - 32f;
            const float cardH = 376f;
            var card = Ui.Card(content, "ChestCard", 16, y, cardW, cardH, 14, MenuStyle.Paper, MenuStyle.Line, 1f);

            var rarity = progress.NextChestRarity;
            var ready = progress.CanOpenChest;

            // Сундук — главный объект: крупно, дышит, готовый светится. Тап по готовому открывает его,
            // по неготовому — сундук подпрыгивает и мигает полоска звёзд: видно, чего не хватает.
            var area = Ui.Place(Ui.Node(card, "ChestArea"), 0, 0, cardW, 184);
            area.gameObject.AddComponent<RectMask2D>();
            Ui.Stretch(Ui.Image(area, "Hit", null, Color.clear, true).rectTransform);
            var chest = ChestView.Create(area, cardW / 2f, 104, 168f, rarity);

            var tap = area.gameObject.AddComponent<Tap>();
            tap.PressFeedback = false;
            tap.OnClick(() =>
            {
                if (App.Progress.CanOpenChest)
                {
                    Open();
                    return;
                }

                if (!Tweens.Calm) { Tweens.Shake(chest.Root, 6f, 0.3f); }
                Haptics.Play(Haptic.Soft);
                if (_bar != null)
                {
                    var bar = _bar;
                    Tweens.Kill(bar, 54);
                    bar.localScale = Vector3.one;
                    if (!Tweens.Calm)
                    {
                        Tweens.Run(bar, 0.3f, t => bar.localScale = new Vector3(1f, 1f + 0.15f * Ease.Bump(t), 1f), channel: 54);
                    }
                }
            });

            // Название цветом редкости и камень слева от него.
            var title = Ui.Label(card, Title(rarity), 20, rarity == Rarity.Common ? MenuStyle.Ink : RarityStyle.Ink(rarity), 16, 186, cardW - 32, 28);
            var titleW = Mathf.Min(title.preferredWidth, cardW - 72f);
            var gem = Ui.Image(card, "Gem", Art2.Gem(rarity), Color.white);
            Ui.PlaceCenter(gem.rectTransform, cardW / 2f - titleW / 2f - 14f, 200, 20, 20);
            if (ready)
            {
                MenuStyle.PrimaryButton(card, L.T("Открыть"), 24, 222, cardW - 48, 56).OnClick(Open);
            }
            else
            {
                var value = Mathf.Min(progress.ChestProgress, ProgressService.ChestEvery);
                Ui.IconImage(card, Icon.Star, Palette.Coin, 36, 246, 24);
                var track = Ui.Box(card, "Track", 6, MenuStyle.Line).rectTransform;
                Ui.Place(track, 56, 240, cardW - 56 - 80, 12);
                _bar = track;
                if (value > 0)
                {
                    var fill = Ui.Box(track, "Fill", 6, Palette.Coin).rectTransform;
                    Ui.Place(fill, 0, 0, (cardW - 136) * value / ProgressService.ChestEvery, 12);
                }
                Ui.Label(card, $"{value}/{ProgressService.ChestEvery}", 17, MenuStyle.Ink, cardW - 76, 234, 60, 24, true, TextAnchor.MiddleRight);
            }

            BuildInside(card, cardW, 296f, rarity);
            return y + cardH;
        }

        private void Open()
        {
            if (_opening || !App.Progress.CanOpenChest) { return; }
            _opening = true;
            var popup = new ChestOpening(App, App.ShowChest, () => _opening = false);
            App.ShowPopup(popup);
        }

        /// <summary>
        /// Что внутри — три плашки: монеты, бустер на выбор, моток на выбор. Ожидание награды
        /// работает сильнее любой подсказки; чем реже сундук, тем щедрее, плашки — цвета редкости.
        /// </summary>
        private void BuildInside(RectTransform card, float cardW, float y, Rarity rarity)
        {
            var range = Chest.CoinRange(rarity);
            var boosters = Chest.BoosterCountOf(rarity);
            var floor = Chest.YarnFloor(rarity);
            const float gap = 8f;
            const float h = 66f;
            var w = (cardW - 32f - gap * 2f) / 3f;
            var items = new (string text, System.Action<RectTransform, float> icon)[]
            {
                ($"{range.Min}–{range.Max}", (c, cx) => Ui.Coin(c, cx, 22, 26)),
                (boosters > 1 ? L.F("бустер ×{0}", boosters) : L.T("бустер"), (c, cx) => Ui.IconImage(c, Icon.PlusSlot, MenuStyle.Accent, cx, 22, 24)),
                (floor > Rarity.Common ? L.F("моток: {0}", Rarities.Name(floor, Gender.Masculine)) : L.T("моток"), (c, cx) =>
                {
                    var ball = Ui.Image(c, "Ball", Art2.YarnBall(floor > Rarity.Common ? RarityStyle.Color(floor) : Palette.Hex("#E2683C")), Color.white);
                    Ui.PlaceCenter(ball.rectTransform, cx, 22, 28, 28);
                }),
            };
            for (var i = 0; i < items.Length; i++)
            {
                var x = 16f + i * (w + gap);
                var cell = Ui.Box(card, "Inside", 16, rarity == Rarity.Common ? MenuStyle.Surface : RarityStyle.Soft(rarity)).rectTransform;
                Ui.Place(cell, x, y, w, h);
                items[i].icon(cell, w / 2f);
                Ui.Fit(Ui.Label(cell, items[i].text, 13, rarity == Rarity.Common ? MenuStyle.Quiet : RarityStyle.Ink(rarity), 4, 40, w - 8, 20, true), 10);
            }
        }

        /// <summary>
        /// Путь из четырёх сундуков: открытые с галочкой, текущий в кольце, у каждого — цвет и подпись редкости
        /// (большие крупнее). Под путём — сколько осталось до ближайшего эпического и легендарного.
        /// </summary>
        private float BuildChestRoute(RectTransform content, float y)
        {
            var cardW = W - 32f;
            const float height = 152f;
            var card = Ui.Card(content, "ChestRoute", 16f, y, cardW, height, 14f,
                MenuStyle.Paper, MenuStyle.Line, 1f);
            Ui.Fit(Ui.Label(card, L.T("Путь сундуков"), 16, MenuStyle.Ink, 16, 8, cardW - 32, 22,
                true, TextAnchor.MiddleLeft), 12);
            BuildCycle(card, cardW, 36f);
            return y + height;
        }

        private void BuildCycle(RectTransform card, float cardW, float y)
        {
            var opened = App.Progress.ChestsOpened;
            var first = opened - opened % Chest.Cycle;
            var step = Mathf.Min(76f, (cardW - 16f) / Chest.Cycle);
            var x0 = cardW / 2f - step * (Chest.Cycle - 1) / 2f;
            var track = Ui.Box(card, "Track", 2, MenuStyle.Line);
            Ui.Place(track.rectTransform, x0, y + 23, step * (Chest.Cycle - 1), 4);
            for (var i = 0; i < Chest.Cycle; i++)
            {
                var number = first + i;
                var big = Chest.IsBig(number);
                var rarity = Chest.RarityOf(number);
                var done = number < opened;
                var current = number == opened;
                var cx = x0 + i * step;
                var size = big ? 48f : 40f;
                var back = done ? MenuStyle.Surface : rarity == Rarity.Common ? MenuStyle.Surface : RarityStyle.Soft(rarity);
                var circle = Ui.Image(card, "Cycle" + i, Art.Circle, back);
                Ui.PlaceCenter(circle.rectTransform, cx, y + 25, size, size);
                if (current)
                {
                    var ring = Ui.Image(card, "Current", Art.Ring, MenuStyle.Accent);
                    Ui.PlaceCenter(ring.rectTransform, cx, y + 25, size + 10, size + 10);
                }

                Ui.IconImage(card, done ? Icon.Check : Icon.Chest, done ? MenuStyle.Accent : rarity == Rarity.Common ? MenuStyle.Quiet : RarityStyle.Ink(rarity),
                    cx, y + 25, big ? 26 : 22);

                // Подпись редкости у неоткрытых (кроме обычных): галочка и кольцо понятны без слов.
                if (rarity != Rarity.Common && !done)
                {
                    Ui.Fit(Ui.Label(card, Rarities.Name(rarity, Gender.Masculine), 13, RarityStyle.Ink(rarity), cx - step / 2f, y + 54, step, 20, true), 11);
                }
            }

            // Сколько ещё до эпического и легендарного: их видно заранее, есть чего ждать.
            var epic = ChestsUntil(opened, Rarity.Epic);
            var legendary = ChestsUntil(opened, Rarity.Legendary);
            var line = Ui.Label(card, L.F("До эпического: {0} · до легендарного: {1}", epic, legendary), 12, MenuStyle.Quiet, 16, y + 82, cardW - 32, 18);
            Ui.Fit(line, 9);
        }

        /// <summary>Сколько сундуков открыть до ближайшего сундука этой редкости (0 — следующий такой).</summary>
        private static int ChestsUntil(int opened, Rarity rarity)
        {
            for (var n = opened; n < opened + Chest.Cycle * 12; n++)
            {
                if (Chest.RarityOf(n) == rarity)
                {
                    return n - opened;
                }
            }

            return 0;
        }

        /// <summary>
        /// Возможный выигрыш этого сундука — честно, как требуют магазины для случайных наград: сколько монет,
        /// из каких бустеров будет выбор (закрытые — с уровнем) и шанс каждой редкости мотка. От необычного
        /// сундука и выше — гарантия: хотя бы один моток не ниже редкости сундука. Тап по бустеру — что он делает.
        /// </summary>
        private float BuildPrizes(RectTransform content, float y)
        {
            var progress = App.Progress;
            var rarity = progress.NextChestRarity;
            var floor = Chest.YarnFloor(rarity);
            var guarantee = floor > Rarity.Common;
            var cardW = W - 32f;
            Ui.Label(content, L.T("Возможный выигрыш"), 18, MenuStyle.Ink, 20, y, cardW, 26, true, TextAnchor.MiddleLeft);
            y += 32f;

            var types = (BoosterType[])Enum.GetValues(typeof(BoosterType));
            const float tileH = 92f;
            const float rowH = 30f;
            var tiers = Rarities.All;
            var cardH = 16f + 44f + 18f + 30f + tileH + 18f + 30f + tiers.Length * rowH + (guarantee ? 30f : 0f) + 12f;
            var card = Ui.Card(content, "Prizes", 16, y, cardW, cardH, 14, MenuStyle.Paper, MenuStyle.Line, 1f);
            var cy = 16f;

            // Монеты: сразу, без выбора.
            Ui.Coin(card, 38, cy + 22, 30);
            Ui.Label(card, L.T("Монеты"), 16, MenuStyle.Ink, 64, cy, cardW - 180, 44, true, TextAnchor.MiddleLeft);
            var range = Chest.CoinRange(rarity);
            Ui.Label(card, $"{range.Min}–{range.Max}", 18, Palette.CoinInk, cardW - 136, cy, 120, 44, true, TextAnchor.MiddleRight);
            cy += 44f + 8f;
            Divider(card, cardW, cy);
            cy += 10f;

            // Бустеры: один на выбор из трёх открытых.
            var count = Chest.BoosterCountOf(rarity);
            Ui.Label(card, count > 1 ? L.F("Бустер на выбор ×{0}", count) : L.T("Бустер на выбор"), 15, MenuStyle.Ink, 20, cy, cardW - 40, 24, true, TextAnchor.MiddleLeft);
            cy += 30f;
            const float gap = 8f;
            var tileW = (cardW - 32f - gap * (types.Length - 1)) / types.Length;
            for (var i = 0; i < types.Length; i++)
            {
                var type = types[i];
                var unlocked = progress.IsUnlocked(type, progress.CurrentLevel);
                var boosterRarity = Economy.RarityOf(type);
                var tile = Ui.Box(card, type.ToString(), 16, unlocked ? RarityStyle.Soft(boosterRarity) : MenuStyle.Surface, true).rectTransform;
                Ui.Place(tile, 16 + i * (tileW + gap), cy, tileW, tileH);
                var circle = Ui.Image(tile, "Back", Art.Circle, unlocked ? MenuStyle.Paper : MenuStyle.Line);
                Ui.PlaceCenter(circle.rectTransform, tileW / 2f, 32, 44, 44);
                Ui.IconImage(tile, unlocked ? BoosterInfo.Icon(type) : Icon.Lock, unlocked ? RarityStyle.Ink(boosterRarity) : MenuStyle.Quiet, tileW / 2f, 32, 22);
                if (unlocked)
                {
                    var gem = Ui.Image(tile, "Gem", Art2.Gem(boosterRarity), Color.white);
                    Ui.PlaceCenter(gem.rectTransform, tileW / 2f + 19f, 48, 16, 16);
                }

                Ui.Fit(Ui.Label(tile, unlocked ? BoosterInfo.Name(type) : L.F("ур. {0}", Economy.UnlockLevel(type)), 12,
                    unlocked ? MenuStyle.Ink : MenuStyle.Quiet, 4, 58, tileW - 8, 28, unlocked), 9).lineSpacing = 0.85f;

                var target = type;
                tile.gameObject.AddComponent<Tap>().OnClick(() => App.ShowPopup(new InfoPopup(App, BoosterInfo.Name(target),
                    App.Progress.IsUnlocked(target, App.Progress.CurrentLevel)
                        ? L.F("{0}. Редкость: {1}", BoosterInfo.Description(target), Rarities.Name(Economy.RarityOf(target), Gender.Masculine))
                        : L.F("{0}. Откроется на уровне {1}", BoosterInfo.Description(target), Economy.UnlockLevel(target)), menu: true)));
            }

            cy += tileH + 10f;
            Divider(card, cardW, cy);
            cy += 10f;

            // Мотки: один на выбор из трёх; шанс каждой редкости — у каждого из трёх мотков.
            Ui.Label(card, L.T("Моток на выбор"), 15, MenuStyle.Ink, 20, cy, cardW - 150, 24, true, TextAnchor.MiddleLeft);
            Ui.Fit(Ui.Label(card, L.T("шанс у каждого"), 12, MenuStyle.Quiet, cardW - 150, cy, 130, 24, false, TextAnchor.MiddleRight), 9);
            cy += 30f;
            const float nameW = 112f;
            const float pctW = 46f;
            var barX = 20f + 22f + nameW;
            var barW = cardW - barX - pctW - 24f;
            foreach (var tier in tiers)
            {
                var percent = YarnCatalog.TierPercent(tier);
                var gem = Ui.Image(card, "Gem", Art2.Gem(tier), Color.white);
                Ui.PlaceCenter(gem.rectTransform, 30, cy + rowH / 2f, 18, 18);
                var name = Rarities.Name(tier);
                Ui.Fit(Ui.Label(card, char.ToUpper(name[0]) + name.Substring(1), 13, RarityStyle.Ink(tier), 44, cy, nameW, rowH, true, TextAnchor.MiddleLeft), 9);
                Ui.ProgressBar(card, barX, cy + rowH / 2f - 4f, barW, 8, Mathf.Max(0.03f, percent / 50f), RarityStyle.Color(tier));
                var text = percent < 1f ? "<1%" : Mathf.RoundToInt(percent) + "%";
                Ui.Label(card, text, 13, MenuStyle.Quiet, cardW - pctW - 20f, cy, pctW, rowH, true, TextAnchor.MiddleRight);
                cy += rowH;
            }

            if (guarantee)
            {
                var text = floor == Rarity.Legendary
                    ? L.T("Гарантия: легендарный моток среди вариантов")
                    : L.F("Гарантия: хотя бы один моток {0} или лучше", Rarities.Name(floor, Gender.Masculine));
                var gem = Ui.Image(card, "Gem", Art2.Gem(floor), Color.white);
                Ui.PlaceCenter(gem.rectTransform, 30, cy + 15f, 18, 18);
                var note = Ui.Label(card, text, 12, RarityStyle.Ink(floor), 44, cy + 4f, cardW - 64, 22, true, TextAnchor.MiddleLeft);
                Ui.Fit(note, 9);
            }

            return y + cardH;
        }

        private static void Divider(RectTransform card, float cardW, float y)
        {
            var line = Ui.Box(card, "Divider", 1, MenuStyle.Line);
            Ui.Place(line.rectTransform, 20, y, cardW - 40, 1.5f);
        }
    }
}
