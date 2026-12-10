#nullable enable

using System.Collections.Generic;
using System.Linq;
using KnittedPicture.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KnittedPicture.Game
{
    /// <summary>Построение экрана: шапка, таймер, цели, картинка, станок, поле, бустеры, баннеры входа.</summary>
    public sealed partial class GameScreen
    {
        // ---------- Построение ----------

        private void BuildHud()
        {
            Ui.RoundButton(Root, Icon.Pause, Pad, 8, menu: true).OnClick(() =>
            {
                if (!_ended)
                {
                    App.ShowPopup(new PausePopup(App, Restart, LeaveHome, StreakWarning()));
                }
            });

            // Плашка уровня открывает правило. Значок показывает, что на неё можно нажать.
            var hasTip = !string.IsNullOrEmpty(_level.tip) || !string.IsNullOrEmpty(_introStatusText);
            var text = _run.Pattern ? L.T("Узор дня") : _level.id.ToString();
            var width = _run.Pattern ? 120f : 64f;
            var pill = Ui.Card(Root, "Level", W / 2f - width / 2f, 8, width, 44, 22,
                _level.hard ? Palette.Danger : MenuStyle.Paper, MenuStyle.Line, 0f, hasTip);
            var pillInk = _level.hard ? Color.white : MenuStyle.Ink;
            Ui.Fit(Ui.Label(pill, text, 20, pillInk, 6, 0, width - (hasTip ? 27f : 12f), 44), 12);
            if (hasTip)
            {
                Ui.IconImage(pill, Icon.Info, pillInk, width - 13f, 22f, 14f);
                pill.gameObject.AddComponent<Tap>().OnClick(() =>
                {
                    if (!_ended && !_failShown)
                    {
                        _introTipPending = false;
                        HideTip();
                        var info = string.IsNullOrEmpty(_level.tip) ? _introStatusText
                            : string.IsNullOrEmpty(_introStatusText) ? L.T(IntroTip)
                            : L.T(IntroTip) + "\n\n" + _introStatusText;
                        App.ShowPopup(new InfoPopup(App, L.T("Подсказка уровня"), info, menu: true));
                    }
                });
            }
            BuildYarnBadge();

            // Монеты на уровне не показываем: цена бустера видна в окне покупки, заработанное — на победе.
            _coins = Ui.Label(Root, "", 1, Color.clear, 0, 0, 1, 1);
            _coins.enabled = false;
        }

        /// <summary>
        /// Значок мотка на спицах справа в шапке: круглый моток и сила бонуса «+N». Виден, только когда бонусы открыты
        /// и моток выбран. Тап напоминает, что именно он даёт. Слева его ограничивает плашка уровня
        /// (она ровно по центру, у «Узора дня» шире), так что на 320 и 390 точек ничего не перекрывается.
        /// </summary>
        private void BuildYarnBadge()
        {
            var progress = App.Progress;
            var id = progress.ActiveYarn;
            if (!progress.PerksOpen || id < 0)
            {
                return;
            }

            var yarn = YarnCatalog.All[id];
            var perk = YarnCatalog.PerkOf(id);
            var power = progress.ActivePower;
            var bonus = perk == YarnPerk.Coins ? YarnCatalog.CoinsBonus(power) : YarnCatalog.GoldBonus(power);

            // «Тёплая копилка» платит только за новую картинку (не за повтор и не в «Узоре дня»): тогда значок
            // тусклый и без «+N», чтобы не обещать монеты, которых не будет.
            var idle = perk == YarnPerk.Coins && (_run.Pattern || progress.IsCompleted(_level.id));
            var width = idle ? 44f : 72f;
            var pill = Ui.Card(Root, "YarnBadge", W - Pad - width, 8, width, 44, 22, MenuStyle.Paper, MenuStyle.Line, 0f, true);
            YarnView.Create(pill, yarn, idle ? 22f : 24f, 22f, 26f, true);
            if (idle)
            {
                pill.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
            }
            else
            {
                Ui.Fit(Ui.Label(pill, "+" + bonus, 16, MenuStyle.Ink, 40f, 0, width - 46f, 44, true, TextAnchor.MiddleLeft), 11);
            }

            pill.gameObject.AddComponent<Tap>().OnClick(() =>
            {
                var text = YarnCatalog.PerkText(perk, power);
                App.Toast(idle ? L.F("«{0}» на спицах: {1}. Только за новую картинку", yarn.Name, text) : L.F("«{0}» на спицах: {1}", yarn.Name, text));
            });
            _yarnBadge = pill;
            _yarnPerk = perk;
            _yarnBonus = perk == YarnPerk.Gold ? bonus : 0;
        }

        private void BuildTimer()
        {
            const float y = 60f;
            _timerX = 44f;
            _timerW = W - 44f - 100f;
            var yarn = Ui.Image(Root, "Target", Art2.YarnBall(_colors[0]), Color.white);
            Ui.PlaceCenter(yarn.rectTransform, 26, y + 13, 24, 24);
            var track = Ui.Box(Root, "TimerTrack", 5, MenuStyle.Line);
            Ui.Place(track.rectTransform, _timerX, y + 8, _timerW, 10);
            _timerFillImage = Ui.Box(track.rectTransform, "Fill", 5, Palette.Primary);
            _timerFill = _timerFillImage.rectTransform;
            Ui.Place(_timerFill, 0, 0, _timerW, 10);
            _timerIcon = Ui.IconImage(Root, Icon.Moth, Palette.WithAlpha(MenuStyle.Ink, 0.5f), _timerX + _timerW + 16f, y + 13, 18);
            _timerText = Ui.Label(Root, "", 16, MenuStyle.Ink, W - Pad - 56, y, 56, 26, true, TextAnchor.MiddleRight);

            // Опора справа посередине: на сердцебиении цифры растут от своего края, а не уезжают.
            _timerText.rectTransform.pivot = new Vector2(1f, 0.5f);
            _timerText.rectTransform.anchoredPosition = new Vector2(W - Pad, -(y + 13f));
            RefreshTimer();
        }

        /// <summary>Плашки цели над картинкой больше нет: золотые кольца видны прямо на картинке, итог — на победе.</summary>
        private bool HasGoals => false;

        private float GoalsY => _game.TimeLimit > 0 ? 94f : 60f;

        /// <summary>Цель уровня над картинкой: золотые петли (одна плашка по центру).</summary>
        private void BuildGoals()
        {
            if (!HasGoals)
            {
                return;
            }

            const float chipW = 150f;
            var chip = Ui.Card(Root, "GoldGoal", W / 2f - chipW / 2f, GoalsY, chipW, 28, 14, Palette.Card, Palette.CardShadow, 2f, true);

            // Тап по цели — короткая справка; игра на это время стоит.
            var info = L.F("Вяжи петли в золотом кольце, пока горит комбо: +{0} {1} за каждую", _goldPerLoop, YarnCatalog.CoinsWord(_goldPerLoop));
            chip.gameObject.AddComponent<Tap>().OnClick(() => App.ShowPopup(new InfoPopup(App, L.T("Золотые петли"), info)));
            Ui.Star(chip, true, Palette.Coin, 18, 14, 18);
            _goldGoal = Ui.Fit(Ui.Label(chip, "", 14, Palette.Ink, 32, 0, chipW - 38, 28, true, TextAnchor.MiddleLeft), 10);
            RefreshGoals();
        }

        private void RefreshGoals()
        {
            if (_goldGoal != null)
            {
                _goldGoal.text = L.F("Золото {0}/{1}", _goldCaught, _level.gold.Length);
            }
        }

        private void ComputeLayout()
        {
            _top = (_game.TimeLimit > 0 ? 96f : 62f) + (HasGoals ? 34f : 0f);
            var statusHeight = PrepareIntroBanner();
            _top += statusHeight;
            ComputeFieldLayout();
            var footer = _game.Band > 0 ? 48f : 26f;
            if (statusHeight > 0f && _loomY - 10f - _top - 16f - footer < 80f)
            {
                // При нехватке места тот же статус остаётся в справке по номеру уровня.
                CancelIntroBanner();
                _top -= statusHeight;
                ComputeFieldLayout();
            }
        }

        private void ComputeFieldLayout()
        {
            // На первых уровнях бустеров нет: их место отдаём полю, а клубки делаем крупнее.
            var boosterRow = new[] { BoosterType.Scissors, BoosterType.Undo, BoosterType.Slot }.Any(t => App.Progress.IsBoosterOpen(t, BoosterLevel));
            var boostersY = boosterRow ? H - 10f - 60f : H - 4f;
            _colW = (W - 2 * Pad - 16f) / _game.ColumnCount;
            _spoolSize = Mathf.Min((boosterRow ? 52f : 58f) + (App.Tablet ? 8f : 0f), _colW - 12f);

            for (var attempt = 0; attempt < 4; attempt++)
            {
                _fieldH = VisibleRows * (_spoolSize + 10f) + 10f + DepthRow;
                _fieldY = boostersY - 16f - _fieldH;
                _loomY = _fieldY - 12f - LoomTop - LoomH;
                if (_loomY - 10f - _top >= 170f || _spoolSize <= 40f)
                {
                    break;
                }

                _spoolSize -= 4f;
            }
        }

        private const float CanvasInset = 19f;
        private const float CanvasMargin = 2f * CanvasInset;
        private static Texture2D? _pictureRailArt;
        private static Texture2D? _pictureStrapArt;
        private static Texture2D? _queuePocketArt;
        private static Texture2D? _queuePocketLip;

        private void BuildPicture()
        {
            var availH = _loomY - 10f - _top;
            var footer = _game.Band > 0 ? 48f : 26f;
            var step = Mathf.Min((W - 2 * Pad - CanvasMargin) / _game.Width,
                (availH - CanvasMargin - footer) / _game.Height, App.Tablet ? 46f : 42f);
            var screenScale = Mathf.Abs(Root.lossyScale.x);
            if (screenScale > 0f && step * screenScale >= 1f)
            {
                step = Mathf.Floor(step * screenScale) / screenScale;
            }
            const float gap = 0f;
            var cell = step - gap;
            var gridW = _game.Width * step - gap;
            var gridH = _game.Height * step - gap;
            var cardW = gridW + CanvasMargin;
            var cardH = gridH + CanvasMargin + footer;
            var y = _top + Mathf.Max(0f, (availH - cardH) / 2f);

            _pictureCard = Ui.Layer(Ui.Card(Root, "PictureCard", (W - cardW) / 2f, y, cardW, cardH, 14, Palette.WorkshopPaper, Palette.CardShadow, 0.5f), true);
            BuildStretchedCanvas(gridW, gridH);
            _picture = new PictureView(_pictureCard, _game, _colors, cell, gap);
            Ui.Place(_picture.Root, CanvasInset, CanvasInset, gridW, gridH);

            _progressWidth = gridW - (_game.Band > 0 ? 52f : 0f);
            var bar = Ui.Box(_pictureCard, "ProgressTrack", 4, Palette.Track);
            Ui.Place(bar.rectTransform, CanvasInset, CanvasMargin + gridH + (footer - 8f) / 2f, _progressWidth, 8);
            _progressFill = Ui.Box(bar.rectTransform, "Fill", 4, Palette.Primary).rectTransform;
            Ui.Place(_progressFill, 0, 0, 8, 8);
            _progressText = Ui.Label(_pictureCard, "0%", 13, Palette.Ink2, CanvasInset, CanvasMargin + gridH + 5, 44, 24, true, TextAnchor.MiddleRight);
            if (_game.Band > 0)
            {
                var help = Ui.Box(_pictureCard, "TensionHelp", 22f, Palette.ButtonFill);
                Ui.Place(help.rectTransform, cardW - CanvasInset - 44f, gridH + CanvasMargin, 44f, 44f);
                help.raycastTarget = true;
                Ui.Label(help.rectTransform, "?", 20, Palette.Ink2, 0, 0, 44, 44, true, TextAnchor.MiddleCenter);
                help.gameObject.AddComponent<Tap>().OnClick(() => ShowTensionTip(help.rectTransform));
                _picture.SetTensionHelp(help.gameObject);
            }
        }

        private void BuildStretchedCanvas(float gridW, float gridH)
        {
            _pictureRailArt ??= Resources.Load<Texture2D>("FieldCraft/frame_rail");
            _pictureStrapArt ??= Resources.Load<Texture2D>("FieldCraft/frame_strap");
            if (_pictureRailArt == null || _pictureStrapArt == null || gridW <= 0f || gridH <= 0f)
            {
                return;
            }

            var w = gridW + CanvasMargin;
            var h = gridH + CanvasMargin;
            var frame = Ui.Place(Ui.Node(_pictureCard, "CanvasTension"), 0f, 0f, w, h);
            var recess = Ui.Box(frame, "Recess", 10f, Palette.Hex("#AD8863"));
            Ui.Place(recess.rectTransform, 3f, 3f, w - 6f, h - 6f);
            var well = Ui.Box(frame, "WellShadow", 8f, Palette.Hex("#8D6B4D"));
            Ui.Place(well.rectTransform, 7f, 7f, w - 14f, h - 14f);
            var shadow = Ui.Box(frame, "ClothShadow", 7f, Palette.Hex("#765538"));
            Ui.Place(shadow.rectTransform, 12f, 13.5f, w - 24f, h - 24f);
            var border = Ui.Box(frame, "CanvasSelvedge", 7f, Palette.Hex("#EAD0A8"));
            Ui.Place(border.rectTransform, 12f, 12f, w - 24f, h - 24f);
            var lining = Ui.Box(frame, "CanvasLining", 5f, Palette.Hex("#F3DFC0"));
            Ui.Place(lining.rectTransform, 14f, 14f, w - 28f, h - 28f);

            const float rail = 6f;
            const float strap = 10f;
            PlaceFieldDecor(frame, "RailTop", _pictureRailArt, w / 2f, rail, w - 7f, 7f);
            PlaceFieldDecor(frame, "RailBottom", _pictureRailArt, w / 2f, h - rail, w - 7f, 7f);
            PlaceFieldDecor(frame, "RailLeft", _pictureRailArt, rail, h / 2f, h - 7f, 7f, true);
            PlaceFieldDecor(frame, "RailRight", _pictureRailArt, w - rail, h / 2f, h - 7f, 7f, true);

            StitchHem(frame, w, h, false);
            StitchHem(frame, w, h, true);
            var across = Mathf.Clamp(Mathf.RoundToInt(gridW / 53f), 2, 7);
            var down = Mathf.Clamp(Mathf.RoundToInt(gridH / 53f), 2, 7);
            for (var i = 0; i < across; i++)
            {
                var x = CanvasInset + gridW * (i + 0.5f) / across;
                PlaceFieldDecor(frame, "StrapTop", _pictureStrapArt, x, strap, 11f, 17f);
                PlaceFieldDecor(frame, "StrapBottom", _pictureStrapArt, x, h - strap, 11f, 17f);
            }

            for (var i = 0; i < down; i++)
            {
                var y = CanvasInset + gridH * (i + 0.5f) / down;
                PlaceFieldDecor(frame, "StrapLeft", _pictureStrapArt, strap, y, 11f, 17f, true);
                PlaceFieldDecor(frame, "StrapRight", _pictureStrapArt, w - strap, y, 11f, 17f, true);
            }
        }

        private static void StitchHem(RectTransform frame, float w, float h, bool vertical)
        {
            var span = (vertical ? h : w) - 2f * CanvasInset;
            var count = Mathf.Clamp(Mathf.RoundToInt(span / 9f), 3, 50);
            for (var i = 0; i < count; i++)
            {
                var along = CanvasInset + span * (i + 0.5f) / count;
                for (var side = 0; side < 2; side++)
                {
                    var across = side == 0 ? 16.5f : (vertical ? w : h) - 16.5f;
                    var thread = Ui.Box(frame, "HemStitch", 1f, Palette.Hex("#FFF0D3"));
                    Ui.PlaceCenter(thread.rectTransform, vertical ? across : along, vertical ? along : across,
                        vertical ? 1.3f : 5f, vertical ? 5f : 1.3f);
                }
            }
        }

        private static void PlaceFieldDecor(RectTransform parent, string name, Texture2D texture,
            float x, float y, float width, float height, bool turn = false)
        {
            var root = Ui.PlaceCenter(Ui.Node(parent, name), x, y, width, height);
            if (turn)
            {
                root.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            var art = root.gameObject.AddComponent<RawImage>();
            art.texture = texture;
            art.raycastTarget = false;
        }

        private void BuildLoom()
        {
            // Подписи станка нет: слоты видны. Надпись появляется, только когда места кончаются.
            _loomTitle = Ui.Label(Root, "", 13, MenuStyle.Quiet, Pad + 6, _loomY + 2f, 120, 24, true, TextAnchor.MiddleLeft);
            _loomLabel = Ui.Label(Root, "", 13, MenuStyle.Quiet, W - Pad - 186, _loomY + 2f, 180, 24, true, TextAnchor.MiddleRight);
            _loomBgImage = Ui.Box(Root, "Loom", 22, Palette.WorkshopLoom);
            _loomBg = Ui.Layer(_loomBgImage.rectTransform, true);
            Ui.Place(_loomBg, Pad, _loomY + LoomTop, W - 2 * Pad, LoomH);
            // Рамки тревоги и «Разгона» лежат ровно по краю станка, внутрь, а не выступают на соседей.
            _loomAlert = Ui.Image(Root, "LoomAlert", Art.RoundRectOutline(22, 3), Color.clear);
            _loomAlert.type = Image.Type.Sliced;
            _loomAlert.pixelsPerUnitMultiplier = Art.Density;
            Ui.Place(_loomAlert.rectTransform, Pad, _loomY + LoomTop, W - 2 * Pad, LoomH);
            _rushGlow = Ui.Image(Root, "RushGlow", Art.RoundRectOutline(22, 4), Color.clear);
            _rushGlow.type = Image.Type.Sliced;
            _rushGlow.pixelsPerUnitMultiplier = Art.Density;
            Ui.Place(_rushGlow.rectTransform, Pad, _loomY + LoomTop, W - 2 * Pad, LoomH);
            BuildComboChip();
            RebuildSlots();
        }

        /// <summary>
        /// Плашка комбо в строке над станком, на месте подписи «Станок»: «Комбо ×3» и полоска —
        /// сколько ещё станок может простоять. Компактная и целиком в своей строке.
        /// </summary>
        private void BuildComboChip()
        {
            _comboChip = Ui.Place(Ui.Node(Root, "Combo"), Pad + 2f, _loomY + 2f, ComboW, 24);
            _comboGroup = _comboChip.gameObject.AddComponent<CanvasGroup>();
            _comboGroup.blocksRaycasts = false;
            _comboGroup.alpha = 0f;
            _comboBack = Ui.Box(_comboChip, "Back", 13, Palette.Link);
            Ui.Stretch(_comboBack.rectTransform);
            _comboBolt = Ui.IconImage(_comboChip, Icon.Bolt, Color.white, 14, 11, 14);
            _comboText = Ui.Fit(Ui.Label(_comboChip, "", 13, Color.white, 24, 0, ComboW - 30, 19, true, TextAnchor.MiddleLeft), 10);
            var track = Ui.Box(_comboChip, "HeatTrack", 1.5f, Palette.WithAlpha(Color.white, 0.3f));
            Ui.Place(track.rectTransform, 10, 18, ComboW - 20, 3);
            _comboHeat = Ui.Box(track.rectTransform, "Heat", 1.5f, Color.white).rectTransform;
            Ui.Place(_comboHeat, 0, 0, ComboW - 20, 3);
        }

        private void RebuildSlots()
        {
            Ui.Clear(_loomBg);

            // Полотно внутри края лотка; маска сохраняет скруглённый силуэт при повторе текстуры.
            var textileMask = Ui.Box(_loomBg, "LinenMask", 20f, Color.white);
            Ui.Place(textileMask.rectTransform, 2f, 2f, W - 2f * Pad - 4f, LoomH - 4f);
            textileMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var textile = Ui.Stretch(Ui.Node(textileMask.rectTransform, "Linen")).gameObject.AddComponent<RawImage>();
            textile.texture = Art2.Linen;
            textile.uvRect = new Rect(0f, 0f, (W - 2f * Pad - 4f) / 40f, (LoomH - 4f) / 40f);
            textile.color = new Color(1f, 1f, 1f, 0.16f);
            textile.raycastTarget = false;

            // Радиус станка 22 = радиус лунок 14 + отступ 8: углы лунок и станка концентричны.
            // Чёткий контур лотка (внутри станка: трясётся и пружинит вместе с ним).
            Ui.Outline(_loomBg, 22, MenuStyle.Line, 1.5f);
            var n = _game.Slots.Count;
            const float gap = SlotGap;
            var slotW = (W - 2 * Pad - 16f - gap * (n - 1)) / n;
            _slotSpool = FitLoomSpool(slotW, 39f);
            _slotFrames = new RectTransform[n];
            _slotOutlines = new Image[n];
            _slotViews = new SlotSpool?[n];
            _tailViews = new RectTransform?[n];
            for (var i = 0; i < n; i++)
            {
                // Слот — выточенная лунка (вдавленная плашка с тенью сверху и кромкой), а не плоский квадрат.
                var frame = Ui.Box(_loomBg, "Slot", 14, Palette.WorkshopWell);
                frame.gameObject.name = "Slot" + i;
                Ui.Place(frame.rectTransform, 8 + i * (slotW + gap), 8, slotW, 58);
                if (AddLoomNest(frame.rectTransform)) { frame.color = Color.clear; }
                var outline = Ui.Image(frame.rectTransform, "Outline", Art.RoundRectOutline(14, 2), Palette.WorkshopSlot);
                outline.type = Image.Type.Sliced;
                outline.pixelsPerUnitMultiplier = Art.Density;
                Ui.Stretch(outline.rectTransform);
                _slotFrames[i] = frame.rectTransform;
                _slotOutlines[i] = outline;
                var slot = i;
                var tap = frame.gameObject.AddComponent<Tap>();
                frame.raycastTarget = true;
                tap.ClickSound = false;
                tap.PressFeedback = false;

                // Тап по слоту (вернуть клубок, занять платный) тоже на нажатии, как ход по клубку.
                tap.FireOnPress = true;
                tap.OnClick(() => OnSlotTap(slot));
            }
        }

        private static bool AddLoomNest(RectTransform parent)
        {
            var nest = FieldCraftArt.Nest;
            if (nest == null) { return false; }
            var well = Ui.Image(parent, "Nest", nest, Color.white);
            well.type = Image.Type.Sliced;
            well.pixelsPerUnitMultiplier = 4.2f;
            well.raycastTarget = false;
            Ui.Stretch(well.rectTransform);
            return true;
        }

        private static float FitLoomSpool(float width, float maxSize) =>
            Mathf.Min(maxSize, (width - 12.5f) / 1.12f);

        private void BuildField()
        {
            var card = Ui.Layer(Ui.Card(Root, "Field", Pad, _fieldY, W - 2 * Pad, _fieldH, 16, Palette.WorkshopPaper, Palette.CardShadow, 1f), true);
            _queuePocketArt ??= Resources.Load<Texture2D>("FieldCraft/queue_pocket");
            if (_queuePocketArt != null && _colW > 4f && _fieldH > DepthRow + 12f)
            {
                var pockets = Ui.Stretch(Ui.Node(card, "QueuePockets"));
                var pocketHeight = _fieldH - DepthRow - 12f;
                for (var column = 0; column < _game.ColumnCount; column++)
                {
                    var (x, _) = FieldPosition(column, 0);
                    PlaceFieldDecor(pockets, "Pocket" + column, _queuePocketArt, x, 5f + pocketHeight / 2f,
                        _colW - 3f, pocketHeight);
                }
            }

            _fieldContent = Ui.Stretch(Ui.Node(card, "Content"));
            _queuePocketLip ??= Resources.Load<Texture2D>("FieldCraft/pocket_lip");
            if (_queuePocketLip != null && _colW > 4f)
            {
                var fronts = Ui.Stretch(Ui.Node(card, "PocketFronts"));
                for (var column = 0; column < _game.ColumnCount; column++)
                {
                    for (var depth = 0; depth < VisibleRows; depth++)
                    {
                        var (x, y) = FieldPosition(column, depth);
                        var lipTop = depth == 0 ? 0.46f : 0.30f;
                        var height = _spoolSize * (0.61f - lipTop) + 2f;
                        PlaceFieldDecor(fronts, "PocketLip", _queuePocketLip, x,
                            y + _spoolSize * lipTop + height / 2f, _colW - 8f, height);
                    }
                }
            }
        }

        private void BuildBoosters()
        {
            // Только открытые бустеры: закрытая серая кнопка «ур. 12» ничего не делает и только шумит.
            var types = new[] { BoosterType.Scissors, BoosterType.Undo, BoosterType.Slot }
                .Where(t => App.Progress.IsBoosterOpen(t, BoosterLevel)).ToArray();
            if (types.Length == 0)
            {
                return;
            }

            const float gap = 10f;
            var w = Mathf.Min((W - 2 * Pad - gap * 2) / 3f, (W - 2 * Pad - gap * (types.Length - 1)) / types.Length);
            var x0 = (W - (w * types.Length + gap * (types.Length - 1))) / 2f;
            var y = H - 10f - 60f;
            for (var i = 0; i < types.Length; i++)
            {
                var type = types[i];
                var button = new BoosterButton(Root, type, x0 + i * (w + gap), y, w);
                button.Tap.OnClick(() => OnBooster(type));
                _boosters[type] = button;
            }
        }

        private void ShowIntro()
        {
            var beginnerReplay = !_run.Pattern && _level.id <= 4 && App.Progress.IsCompleted(_level.id);
            _introTipPending = !string.IsNullOrEmpty(_level.tip) && !beginnerReplay;
            _introTipDelay = 0.6f;

            StartIntroBanner();
        }

        private float _introBannerHold;
        private float _introBannerDelay;
        private string _introStatusText = string.Empty;
        private Color _introStatusInk;

        private void ChooseIntroStatus()
        {
            if (_game.Taps > 0) { return; }
            _introBannerHold = 1.6f;
            _introBannerDelay = 0f;
            if (_run.StuckHelp)
            {
                _introStatusText = ScissorsOpen() ? L.T("Не сдаёмся: ножницы в подарок на эту попытку") : L.T("Не сдаёмся: подсказка хода включена");
                _introStatusInk = Palette.CoinInk;
                _introBannerHold = 3.2f;
                _introBannerDelay = 0.3f;
            }
            else if (_level.mystery)
            {
                _introStatusText = L.T("Загадка: что получится?");
                _introStatusInk = MenuStyle.Accent;
            }
            else if (_run.Warm.Any)
            {
                _introStatusText = L.F("Серия ×{0}: {1}", _run.WarmStreak, WarmGifts(_run.Warm));
                _introStatusInk = Palette.CoinInk;
                _introBannerDelay = 0.3f;
            }
            else if (_level.hard)
            {
                _introStatusText = L.T("Сложный уровень");
                _introStatusInk = Palette.Danger;
            }
        }

        /// <summary>Измерить единственную стартовую строку до расчёта размера картинки.</summary>
        private float PrepareIntroBanner()
        {
            if (string.IsNullOrEmpty(_introStatusText)) { return 0f; }
            var width = W - 2f * Pad;
            var banner = Ui.Card(Root, "Banner", Pad, _top, width, 32f, 8f, MenuStyle.Paper, MenuStyle.Line, 0f);
            var label = Ui.Label(banner, _introStatusText, 14f, _introStatusInk, 12f, 0f, width - 24f, 32f);
            label.resizeTextForBestFit = false;
            var height = Mathf.Max(32f, label.preferredHeight + 12f);
            Ui.Place(label.rectTransform, 12f, 0f, width - 24f, height);
            banner.sizeDelta = new Vector2(width, height);
            Ui.Stretch((RectTransform)banner.Find("Face"));
            var group = Ui.Group(banner);
            group.alpha = 0f;
            group.blocksRaycasts = false;
            _introBanner = banner;
            _introBannerBusy = true;
            return height + 8f;
        }


        /// <summary>Уровень, по которому открыты бустеры: у «узора дня» — текущий уровень кампании.</summary>
        private int BoosterLevel => _run.Pattern ? App.Progress.CurrentLevel : _level.id;

        /// <summary>Серия есть и уровень новый: перезапуск или уход её обнулят — честно предупредить.</summary>
        private string? StreakWarning() =>
            !_run.Pattern && App.Progress.Streak > 0 && !App.Progress.IsCompleted(_level.id)
                ? L.F("«Заново» или «Домой» обнулят тёплую серию ×{0}", App.Progress.Streak)
                : null;

        /// <summary>Подарок серии словами: «+1 слот, ножницы и отмена».</summary>
        public static string WarmGifts(WarmStart warm)
        {
            var parts = new List<string>();
            if (warm.ExtraSlot)
            {
                parts.Add(L.T("+1 место"));
            }

            if (warm.FreeScissors)
            {
                parts.Add(L.T("ножницы"));
            }

            if (warm.FreeUndo)
            {
                parts.Add(L.T("отмена"));
            }

            return parts.Count <= 1 ? string.Concat(parts) : string.Join(", ", parts.Take(parts.Count - 1)) + L.T(" и ") + parts[parts.Count - 1];
        }

        /// <summary>Ножницы на этом уровне уже открыты: подарок «Не сдаёмся» включает и их.</summary>
        private bool ScissorsOpen() => App.Progress.IsBoosterOpen(BoosterType.Scissors, BoosterLevel);

        private void StartIntroBanner()
        {
            if (_introBanner == null) { return; }
            var banner = _introBanner;
            var group = banner.GetComponent<CanvasGroup>();
            Tweens.Delay(banner, _introBannerDelay, () =>
            {
                if (App.CurrentScreen != this || _ended || _finishing || _failShown || _scissors || _game.Taps > 0 ||
                    _game.Status != GameStatus.Playing)
                {
                    CancelIntroBanner();
                    return;
                }
                Tweens.Fade(group, 0f, 1f, 0.12f);
                Tweens.Delay(banner, _introBannerHold, () =>
                    Tweens.Fade(group, group.alpha, 0f, 0.18f, CancelIntroBanner));
            });
        }
    }
}
