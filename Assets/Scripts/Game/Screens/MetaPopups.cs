#nullable enable

using System;
using System.Collections.Generic;
using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    /// <summary>Что получил игрок: монеты, бустер, моток — каждое в своей плитке, по очереди.</summary>
    public sealed class RewardPopup : Popup
    {
        /// <param name="art">Объёмная картинка вместо значка (медаль достижения, полочка коллекции, кубок).</param>
        public RewardPopup(App app, string title, Icon icon, Granted granted, Action? closed = null, Sprite? art = null, bool menu = false, bool dailyGift = false)
            : base(app, menu: menu)
        {
            Closed = closed;

            // Тёплый свет за наградой: лучи медленно вращаются из-за карточки, мягкое свечение под значком.
            // Ярко, но спокойно: без вспышек на весь экран.
            const float badgeSize = 84f;
            var badgeCy = Cursor + badgeSize / 2f;
            if (!IsMenu)
            {
                var rays = Ui.Image(Card, "Rays", Art.Rays, Palette.WithAlpha(Palette.CoinSoft, 0f));
                Ui.PlaceCenter(rays.rectTransform, CardWidth / 2f, badgeCy, 520, 520);
                rays.rectTransform.SetAsFirstSibling();
                var raysRt = rays.rectTransform;
                Tweens.Run(raysRt, 40f, t => raysRt.localRotation = Quaternion.Euler(0, 0, -360f * t), null, null, 0f, true);
                Tweens.Run(rays, 0.6f, t => rays.color = Palette.WithAlpha(Palette.CoinSoft, 0.55f * t), Ease.OutCubic);
                var glow = Ui.Image(Card, "Glow", Art.Glow, Palette.WithAlpha(Palette.Coin, 0f));
                Ui.PlaceCenter(glow.rectTransform, CardWidth / 2f, badgeCy, 190, 190);
                Tweens.Run(glow, 0.5f, t => glow.color = Palette.WithAlpha(Palette.Coin, 0.4f * t), Ease.OutCubic);
                var glowRt = glow.rectTransform;
                Tweens.Run(glowRt, 2.4f, t => glowRt.localScale = Vector3.one * (1f + 0.08f * Ease.Bump(t)), null, null, 0.5f, true);
            }

            RectTransform badge;
            if (art != null)
            {
                badge = Ui.PlaceCenter(Ui.Node(Card, "IconBadge"), CardWidth / 2f, Cursor + badgeSize / 2f, badgeSize, badgeSize);
                Ui.Stretch(Ui.Image(badge, "Art", art, Color.white).rectTransform);
                Space(badgeSize + 14f);
            }
            else
            {
                badge = dailyGift
                    ? AddIcon(Icon.Check, MenuStyle.Accent, MenuStyle.Surface, 56f)
                    : AddIcon(icon, Palette.CoinShadow, Palette.CoinSoft, badgeSize);
            }

            if (!IsMenu)
            {
                Tweens.Scale(badge, 0.2f, 1f, 0.45f, Ease.OutBack);
                Tweens.Run(badge, 0.6f, t => badge.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 5f) * 10f * (1f - t)), null, null, 0.35f);
                Tweens.Delay(badge, 0.2f, () => Fx.Sparkle(Card, Ui.WorldCenter(badge), Palette.Coin, 14, 70f));

                // Три звёздочки мерцают вокруг значка.
                var twinkles = new[] { (-56f, -30f, 16f), (58f, -18f, 12f), (46f, 34f, 10f) };
                for (var i = 0; i < twinkles.Length; i++)
                {
                    var (dx, dy, size) = twinkles[i];
                    var star = Ui.Image(Card, "Twinkle", Art.Icon(Icon.Star), Palette.Coin);
                    Ui.PlaceCenter(star.rectTransform, CardWidth / 2f + dx, badgeCy + dy, size, size);
                    var srt = star.rectTransform;
                    srt.localScale = Vector3.zero;
                    Tweens.Run(srt, 1.6f, t => srt.localScale = Vector3.one * Ease.Bump(t), null, null, 0.4f + i * 0.45f, true);
                }
            }

            AddTitle(title, 24);

            var items = Items(app, granted, IsMenu);
            const float itemW = 92f;
            var x = CardWidth / 2f - items.Count * itemW / 2f;
            var y = Cursor;
            for (var i = 0; i < items.Count; i++)
            {
                var (build, caption, captionColor) = items[i];
                var cell = Ui.Place(Ui.Node(Card, "Item"), x + i * itemW, y, itemW, 118);
                var tile = Ui.Box(cell, "Tile", IsMenu ? 8 : 16, IsMenu ? MenuStyle.Surface : Palette.Surface);
                Ui.Place(tile.rectTransform, 6, 0, itemW - 12, 62);
                if (!IsMenu)
                {
                    Ui.Outline(tile.rectTransform, 16, Palette.Line, 1.5f);
                }
                build(cell);
                // Подпись до трёх строк («Золотая нить» в две и «новый моток!»); длиннее ужимается, а не наезжает на кнопку.
                var label = Ui.Fit(Ui.Label(cell, caption, 13, captionColor, 0, 66, itemW, 52, true, TextAnchor.UpperCenter), 10);
                label.lineSpacing = 0.85f;
                if (IsMenu)
                {
                    continue;
                }

                // Каждая плитка «выпрыгивает» с лёгким подскоком и искрами своего цвета.
                cell.localScale = Vector3.zero;
                var rest = cell.anchoredPosition;
                var sparkColor = i == 0 ? Palette.Coin : captionColor == Palette.Ink ? Palette.Primary : captionColor;
                Tweens.Delay(cell, 0.35f + i * 0.2f, () =>
                {
                    Tweens.Scale(cell, 0.3f, 1f, 0.35f, Ease.OutBack);
                    Tweens.Run(cell, 0.35f, t => cell.anchoredPosition = rest + new Vector2(0, 14f * Ease.Bump(t)));
                    Fx.Sparkle(Card, cell.TransformPoint(new Vector3(itemW / 2f, -31f, 0)), sparkColor, 8, 46f);
                    Sfx.Play(i == 0 ? Sound.Coin : Sound.Star, 0.55f);
                    Haptics.Play(Haptic.Soft);
                });
            }

            Space(126);
            var coins = granted.Reward.Coins + (dailyGift ? granted.DuplicateCoins : 0);
            var coinsFrom = items.Count > 0 && coins > 0 ? (RectTransform)Card.Find("Item") : null;
            AddMenuPrimary(dailyGift ? L.T("Готово") : L.T("Забрать")).OnClick(Close);

            // Монеты летят из плитки в счётчик экрана при любом закрытии (кнопка, крестик, «назад»): награда «переезжает»
            // к игроку. Монеты уже начислены при получении награды, здесь только полёт, поэтому дважды они не прибавятся.
            var after = closed;
            Closed = () =>
            {
                if (coinsFrom != null)
                {
                    var from = coinsFrom.localScale.x > 0.5f ? coinsFrom.TransformPoint(new Vector3(46f, -30f, 0)) : Ui.WorldCenter(Card);
                    app.FlyCoins(from, coins);
                }

                after?.Invoke();
            };
            Finish(8);
            Sfx.Play(Sound.Win, 0.6f);
        }

        protected override bool CloseOnDim => false;

        public static List<(Action<RectTransform> build, string caption, Color color)> Items(App app, Granted granted, bool menu = false)
        {
            var reward = granted.Reward;
            var items = new List<(Action<RectTransform>, string, Color)>();
            if (reward.Coins > 0)
            {
                items.Add((cell => Ui.Coin(cell, 46, 30, 48), "+" + reward.Coins, Palette.Ink));
            }

            if (reward.Booster != null)
            {
                var type = reward.Booster.Value;
                items.Add((cell =>
                {
                    var circle = Ui.Image(cell, "Back", Art.Circle, Palette.PrimarySoft);
                    Ui.PlaceCenter(circle.rectTransform, 46, 30, 56, 56);
                    Ui.IconImage(cell, BoosterInfo.Icon(type), Palette.Primary, 46, 30, 30);
                }, $"{BoosterInfo.Name(type)} ×{reward.BoosterCount}", Palette.Ink));
            }

            if (reward.Yarn >= 0)
            {
                var yarn = YarnCatalog.All[reward.Yarn];
                var caption = granted.NewYarn ? L.F("{0}\nновый моток!", yarn.Name)
                    : granted.YarnLevelUp ? L.F("{0}\nуровень {1}!", yarn.Name, app.Progress.YarnLevel(yarn.Id))
                    : granted.BecameGolden ? L.F("{0}\nзолотой!", yarn.Name)
                    : granted.GoldStep > 0 ? L.F("{0}\nзолото {1}/{2}", yarn.Name, granted.GoldStep, YarnCatalog.GoldenAfter)
                    : L.F("{0}\nповтор: +{1}", yarn.Name, granted.DuplicateCoins);
                items.Add((cell =>
                {
                    YarnView.Aura(cell, yarn.Rarity, 46, 30, 56, lite: menu);
                    YarnView.Create(cell, yarn, 46, 30, 56, true, animate: !menu);
                }, caption, granted.NewYarn ? YarnView.RarityColor(yarn.Rarity) : Palette.Ink2));
            }

            return items;
        }
    }

    /// <summary>Текущая награда и порядок подарков в семидневном цикле.</summary>
    public sealed class DailyGiftPopup : Popup
    {
        private readonly Action _changed;
        private readonly int _day;
        private readonly int _lastClaim;
        private readonly int _index;

        public DailyGiftPopup(App app, Action changed)
            : base(app, menu: true)
        {
            _changed = changed;
            _day = app.Today;
            var progress = app.Progress;
            _lastClaim = progress.Data.dailyLastDay;
            var canClaim = progress.CanClaimDaily(_day);
            var lastIndex = canClaim ? -1 : progress.DailyIndex(_lastClaim);
            var days = DailyGift.Days;
            _index = canClaim ? progress.DailyIndex(_day) : (lastIndex + 1) % days.Length;
            var reward = days[_index];

            AddTitle(L.T("Подарок дня"), 24f);
            Ui.InfoButton(Card, 30f, 30f, L.T("Как работает подарок"), GiftDetails(), 26f, menu: true);
            var state = canClaim ? L.T("Сегодня") : L.T("Следующий подарок");
            var hero = Ui.Card(Card, "GiftPreview", 24f, Cursor, Inner, 184f, 14f,
                MenuStyle.Surface, MenuStyle.Line, 2f);
            Ui.Fit(Ui.Label(hero, state + " · " + L.F("День {0}", _index + 1), 14f, MenuStyle.Quiet,
                10f, 8f, Inner - 20f, 26f), 11);
            var shadow = Ui.Image(hero, "ParcelShadow", Art.Glow, Palette.WithAlpha(MenuStyle.Ink, 0.18f));
            Ui.PlaceCenter(shadow.rectTransform, Inner / 2f, 123f, 94f, 22f);
            var parcel = Ui.Image(hero, "Parcel", Art2.Gift, Color.white);
            Ui.PlaceCenter(parcel.rectTransform, Inner / 2f, 83f, 100f, 100f);
            if (reward.Yarn == DailyGift.RandomYarn)
            {
                Ui.Coin(hero, Inner / 2f - 49f, 104f, 28f);
                var yarn = Ui.Image(hero, "SkeinPreview", Art2.YarnBall(MenuStyle.Line), Color.white);
                Ui.PlaceCenter(yarn.rectTransform, Inner / 2f + 49f, 104f, 33f, 33f);
            }

            Ui.Fit(Ui.Label(hero, RewardText(reward), 19f, MenuStyle.Ink,
                10f, 141f, Inner - 20f, 34f), 13);
            Space(198f);

            BuildDays(canClaim ? _index : lastIndex + 1, canClaim);
            if (_index != days.Length - 1 && lastIndex != days.Length - 1)
            {
                AddText(FinaleText(), 13f, 1f);
            }

            if (canClaim)
            {
                AddMenuPrimary(L.T("Забрать"), 52f).OnClick(Claim);
            }
            else
            {
                var next = Limits.StartOfDay(_lastClaim + 1);
                AddLimit(() => L.F("Следующий подарок через {0}", Limits.ResetIn(next)));
                AddMenuPrimary(L.T("Понятно"), 52f).OnClick(Close);
            }

            Finish(12f);
        }

        private void BuildDays(int claimedCount, bool canClaim)
        {
            var step = Inner / DailyGift.Days.Length;
            var diameter = Mathf.Min(31f, step - 4f);
            for (var day = 0; day < DailyGift.Days.Length; day++)
            {
                var x = 24f + (day + 0.5f) * step;
                var claimed = day < claimedCount;
                var current = day == _index && canClaim;
                var finale = day == DailyGift.Days.Length - 1;
                var node = Ui.PlaceCenter(Ui.Node(Card, "GiftDay" + (day + 1)), x, Cursor + 17f, diameter, diameter);
                var fill = claimed ? MenuStyle.Accent : MenuStyle.Surface;
                Ui.Stretch(Ui.Image(node, "Mark", Art.Circle, fill).rectTransform);
                if (current)
                {
                    Ui.Outline(node, diameter / 2f, MenuStyle.Accent, 1.5f);
                }

                if (claimed || finale)
                {
                    Ui.IconImage(node, claimed ? Icon.Check : Icon.Star, claimed ? Color.white : Palette.CoinInk,
                        diameter / 2f, diameter / 2f, 14f);
                }

                Ui.Label(Card, (day + 1).ToString(), 12f, current ? MenuStyle.Ink : MenuStyle.Quiet,
                    x - step / 2f, Cursor + 34f, step, 19f, current);
            }

            Space(60f);
        }

        /// <summary>Смена даты или получение подарка в другом окне обновляет карточку до следующего касания.</summary>
        internal bool RefreshIfChanged() => RefreshIfChanged(App.Today);

        private bool RefreshIfChanged(int today)
        {
            if (!IsOpen || (today == _day && App.Progress.Data.dailyLastDay == _lastClaim))
            {
                return false;
            }

            Close();
            App.ShowPopup(new DailyGiftPopup(App, _changed));
            return true;
        }

        private void Claim()
        {
            var today = App.Today;
            if (!IsOpen || RefreshIfChanged(today))
            {
                return;
            }

            var granted = App.Progress.ClaimDaily(today, App.Random);
            if (granted == null)
            {
                return;
            }

            Analytics.Event("daily_gift", ("day", _index + 1), ("level", App.Progress.CurrentLevel));
            App.Save();
            Close();
            App.ShowPopup(new RewardPopup(App, L.T("Подарок получен"), Icon.Check, granted.Value, _changed,
                menu: true, dailyGift: true));
        }

        private static string RewardText(Reward reward)
        {
            if (reward.Booster != null)
            {
                return $"{BoosterInfo.Name(reward.Booster.Value)} ×{reward.BoosterCount}";
            }

            var coins = $"{reward.Coins} {YarnCatalog.CoinsWord(reward.Coins)}";
            return reward.Yarn == DailyGift.RandomYarn ? L.F("{0} и {1}", coins, L.T("случайный моток")) : coins;
        }

        private static string FinaleText()
        {
            var last = DailyGift.Days.Length - 1;
            return L.F("День {0} · {1}", last + 1, RewardText(DailyGift.Days[last]));
        }

        private static string GiftDetails()
        {
            var lines = new string[DailyGift.Days.Length];
            for (var i = 0; i < lines.Length; i++)
            {
                lines[i] = L.F("День {0} · {1}", i + 1, RewardText(DailyGift.Days[i]));
            }

            return L.T("Подарки идут по кругу 7 дней. Если пропустить день, цикл продолжится с того же места.")
                + "\n\n" + string.Join("\n", lines);
        }
    }

}

namespace KnittedPicture.Game
{
    /// <summary>
    /// Карточка пройденного уровня. Сверху — картинка, название и звёзды; ниже — особенности уровня
    /// плашками и понятный разбор: за что даётся каждая звезда, что уже получено, твой рекорд.
    /// Кнопка «Перевязать» не даёт случайно запустить старый уровень одним тапом.
    /// </summary>
    public sealed class LevelInfoPopup : Popup
    {
        public LevelInfoPopup(App app, KnittedPicture.Core.LevelData level, bool menu = false)
            : base(app, menu: menu)
        {
            var progress = app.Progress;
            var stars = progress.StarsOf(level.id);
            var collection = KnittedPicture.Core.Collections.Of(level.id);
            if (IsMenu)
            {
                BuildMenuCard(level, collection, stars);
                return;
            }

            // Шапка: картинка слева, справа название, номер и звёзды.
            const float pic = 108f;
            var top = Cursor + 28f;
            var ink = Palette.Ink;
            var quiet = Palette.Ink2;
            var frame = Ui.Card(Card, "Frame", 24, top, pic, pic, 14, Palette.Surface, Palette.CardShadow, 3f, true);
            MiniPicture.Create(frame, level, pic / 2f, pic / 2f, pic - 18f);

            // Карточка открывается только у пройденных уровней (картинка готова): тап по ней — крупный просмотр «как вязалось»
            // поверх этой карточки. В углу значок «играть», чтобы тап не оставался тайной.
            var replayable = progress.IsCompleted(level.id);
            void OpenReplay() => app.ShowPopup(new KnitReplayPopup(app, level, menu: false));
            if (replayable)
            {
                var badge = Ui.Image(frame, "PlayBack", Art.Circle, Palette.Card);
                Ui.PlaceCenter(badge.rectTransform, pic - 18f, pic - 18f, 28f, 28f);
                Ui.IconImage(frame, Icon.Play, ink, pic - 18f, pic - 18f, 14f);
                frame.gameObject.AddComponent<Tap>().OnClick(OpenReplay);
            }
            var textX = 24 + pic + 16;
            var textW = CardWidth - textX - 20;
            // Длинные названия («Мордочка котика») ужимаются в свою строку и не наезжают на подпись.
            Ui.Fit(Ui.Label(Card, level.Title, 21, ink, textX, top + 6, textW, 28, true, TextAnchor.MiddleLeft), 14);
            Ui.Fit(Ui.Label(Card, L.F("Уровень {0} · {1}", level.id, collection.Name), 13, quiet, textX, top + 36, textW, 24, false,
                TextAnchor.MiddleLeft), 10);
            for (var i = 0; i < 3; i++)
            {
                var star = Ui.Image(Card, "Star", Art.Icon(Icon.Star), i < stars ? Palette.Coin : Palette.Track);
                Ui.PlaceCenter(star.rectTransform, textX + 12 + i * 27, top + 71, 22, 22);
            }

            if (replayable)
            {
                // Звёзды заканчиваются над зоной ссылки. Ссылка и картинка открывают один просмотр.
                var replayLink = Ui.TextButton(Card, L.T("Как вязалось"), textX, top + 84f, textW, 44f, Palette.Link, 13f);
                var label = replayLink.GetComponentInChildren<UnityEngine.UI.Text>();
                label.alignment = TextAnchor.MiddleLeft;
                Ui.Fit(label, 11);
                replayLink.OnClick(OpenReplay);
            }

            Space(pic + 50f);

            // Особенности уровня — чтобы было понятно, что ждёт.
            var chips = new List<(string text, Color back, Color ink)>();
            if (level.hard)
            {
                chips.Add((L.T("Сложный"), Palette.DangerSoft, Palette.Danger));
            }

            if (level.timeLimit > 0)
            {
                chips.Add((L.F("Моль {0} с", level.timeLimit), Palette.Surface, ink));
            }

            if (level.mystery)
            {
                chips.Add((L.T("Загадка"), Palette.Hex("#E1EAF8"), Palette.Link));
            }

            if (level.gold.Length > 0)
            {
                chips.Add((L.F("Золото ×{0}", level.gold.Length), Palette.CoinSoft, Palette.CoinShadow));
            }

            var chipX = 24f;
            var chipY = Cursor;
            foreach (var (text, back, textColor) in chips)
            {
                // Ширина — по настоящей ширине текста: плашка не обрезает и не переносит подпись.
                var chip = Ui.Box(Card, "Chip", 12, back).rectTransform;
                var label = Ui.Label(chip, text, 12, textColor);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                var w = Mathf.Min(Inner, Mathf.Max(text.Length * 7.2f, label.preferredWidth) + 20f);
                if (chipX + w > CardWidth - 24f)
                {
                    chipX = 24f;
                    chipY += 32f;
                }

                Ui.Place(chip, chipX, chipY, w, 26);
                Ui.Stretch(label.rectTransform);
                chipX += w + 6f;
            }

            Space(chips.Count > 0 ? chipY - Cursor + 38f : 0f);

            // Разбор звёзд: каждая строка — условие и отметка, получено ли.
            Ui.Fit(Ui.Label(Card, L.T("Как получить звёзды"), 14, ink, 24, Cursor, Inner - 48, 44, true, TextAnchor.MiddleLeft), 11);
            Ui.InfoButton(Card, 24 + Inner - 22, Cursor + 22, L.T("Повтор уровня"),
                L.F("Повтор даёт +{0} {1}. Сохраняется лучший результат по звёздам. ", KnittedPicture.Core.Economy.ReplayReward, YarnCatalog.CoinsWord(KnittedPicture.Core.Economy.ReplayReward)) +
                L.T("Три звезды: пройди уровень без бустеров и без спасения."), 24, menu: false);
            Space(48f);
            var third = L.T("Без бустеров");
            StarRow(1, L.T("Довязать картинку"), stars >= 1);
            StarRow(2, L.T("Без спасения после затора или моли"), stars >= 2);
            StarRow(3, third, stars >= 3);

            Space(6f);

            AddPrimary(stars >= 3 ? L.T("Перевязать") : L.T("Перевязать на три звезды")).OnClick(() => app.StartLevel(level.id));
            Finish(6);
        }

        /// <summary>Карточка готовой работы: крупная миниатюра, звёзды, повтор и справка.</summary>
        private void BuildMenuCard(LevelData level, CollectionInfo collection, int stars)
        {
            // Оставляем крестик над работой, в том числе когда карточка прокручивается.
            Space(30f);
            var replayable = App.Progress.IsCompleted(level.id);
            var size = Mathf.Min(Inner, Mathf.Clamp(App.Height - 300f, 170f, 240f));
            var picture = Ui.Place(Ui.Node(Card, "FramedWork"), (CardWidth - size) / 2f, Cursor, size, size);
            MiniPicture.Framed(picture, App.Progress.SelectedFrame.Id, size, level, effects: false);
            Space(size + 12f);

            Ui.Fit(AddTitle(level.Title, 25f), 15);
            var caption = Ui.Label(Card, L.F("Уровень {0} · {1}", level.id, collection.Name), 13f, MenuStyle.Quiet,
                24f, Cursor - 4f, Inner, 22f, false);
            Ui.Fit(caption, 10);
            Space(22f);

            if (replayable)
            {
                var replay = Ui.TextButton(Card, L.T("Смотреть повтор"), 24f, Cursor, Inner, 44f, MenuStyle.Accent, 15f, Icon.Play);
                replay.OnClick(() => App.ShowPopup(new KnitReplayPopup(App, level, menu: true)));
                Space(44f);
            }

            for (var i = 0; i < 3; i++)
            {
                Ui.IconImage(Card, Icon.Star, i < stars ? Palette.Coin : MenuStyle.Line,
                    CardWidth / 2f + (i - 1) * 32f, Cursor + 14f, 25f);
            }

            Space(32f);
            StarRow(1, L.T("Довязать картинку"), stars >= 1);
            StarRow(2, L.T("Без спасения после затора или моли"), stars >= 2);
            StarRow(3, L.T("Без бустеров"), stars >= 3);

            var detailsTitle = L.T("Особенности и звёзды");
            var details = Ui.TextButton(Card, detailsTitle, 24f, Cursor, Inner, 44f, MenuStyle.Quiet, 14f);
            details.OnClick(() => App.ShowPopup(new InfoPopup(App, detailsTitle, MenuDetails(level, stars), menu: true)));
            Space(46f);
            AddMenuPrimary(L.T("Сыграть снова"), 54f).OnClick(() => App.StartLevel(level.id));
            Finish(4f);
        }

        private static string MenuDetails(LevelData level, int stars)
        {
            var features = new List<string>();
            if (level.hard) { features.Add(L.T("Сложный")); }
            if (level.timeLimit > 0) { features.Add(L.F("Моль {0} с", level.timeLimit)); }
            if (level.mystery) { features.Add(L.T("Загадка")); }
            if (level.gold.Length > 0) { features.Add(L.F("Золото ×{0}", level.gold.Length)); }

            var rules = new[]
            {
                L.T("Довязать картинку"),
                L.T("Без спасения после затора или моли"),
                L.T("Без бустеров"),
            };
            var lines = new List<string>();
            for (var i = 0; i < rules.Length; i++)
            {
                var status = stars > i ? L.T("Звезда получена") : L.T("Звезда не получена");
                lines.Add(new string('★', i + 1) + "  " + rules[i] + "\n" + status);
            }

            var summary = features.Count > 0 ? string.Join(" · ", features) + "\n\n" : "";
            return summary + string.Join("\n\n", lines) + "\n\n" +
                L.F("Повтор даёт +{0} {1}. Сохраняется лучший результат по звёздам. ", Economy.ReplayReward, YarnCatalog.CoinsWord(Economy.ReplayReward));
        }

        /// <summary>Строка разбора: N звёзд, условие, зелёная галочка или пустой кружок.</summary>
        private void StarRow(int count, string text, bool done)
        {
            var row = Ui.Box(Card, "StarRow", 12, IsMenu ? done ? MenuStyle.Paper : MenuStyle.Surface
                : done ? Palette.PrimarySoft : Palette.Surface).rectTransform;
            Ui.Place(row, 24, Cursor, Inner, 36);
            for (var i = 0; i < count; i++)
            {
                Ui.IconImage(row, Icon.Star, done ? Palette.Coin : Palette.Ink3, 16 + i * 13, 18, 14);
            }

            var label = Ui.Fit(Ui.Label(row, text, 13, done ? Palette.Ink : Palette.Ink2, 58, 0, Inner - 58 - 44, 36, done, TextAnchor.MiddleLeft), 10);
            label.lineSpacing = 0.85f;
            var mark = Ui.Image(row, "Mark", done ? Art.Circle : Art.Ring,
                IsMenu ? done ? MenuStyle.Accent : MenuStyle.Line : done ? Palette.Primary : Palette.Inactive);
            Ui.PlaceCenter(mark.rectTransform, Inner - 22, 18, 22, 22);
            if (done)
            {
                Ui.IconImage(row, Icon.Check, Color.white, Inner - 22, 18, 14);
            }

            Space(42f);
        }

        /// <summary>Тап по плитке уровня где угодно: закрытый — подсказка, текущий — сразу в игру, пройденный — карточка.</summary>
        public static void OnTile(App app, int levelId, RectTransform tile, bool menu = false)
        {
            var progress = app.Progress;
            if (!app.Levels.Has(levelId))
            {
                return;
            }

            if (!progress.IsAvailable(levelId))
            {
                Ui.Deny(tile, L.F("Уровень {0} пока закрыт. Сейчас ты на уровне {1}", levelId, progress.CurrentLevel), 6f);
                return;
            }

            if (!progress.IsCompleted(levelId))
            {
                app.StartLevel(levelId);
                return;
            }

            app.ShowPopup(new LevelInfoPopup(app, app.Levels.Get(levelId), menu: menu));
        }
    }
}

namespace KnittedPicture.Game
{
    /// <summary>Короткая справка по кнопке «i»: значок, заголовок, пара строк и «Понятно». Закрывается и тапом мимо.</summary>
    public sealed class InfoPopup : Popup
    {
        /// <summary>offerSupport: под «Понятно» ссылка «Написать нам», если в сборке задан адрес поддержки (как в «Об игре»).</summary>
        public InfoPopup(App app, string title, string text, bool offerSupport = false, bool menu = false)
            : base(app, menu: menu)
        {
            AddIcon(Icon.Info, IsMenu ? MenuStyle.Accent : Palette.Link, IsMenu ? MenuStyle.Surface : Palette.Hex("#E1EAF8"), 52);
            AddTitle(title, 19);
            AddText(text, 14, 1);
            AddPrimary(L.T("Понятно"), 50).OnClick(Close);
            var mail = offerSupport ? StoreLinks.Support(app) : null;
            if (mail != null)
            {
                AddLink(L.T("Написать нам")).OnClick(() => Application.OpenURL(mail));
            }

            Finish(4);
        }
    }
}
