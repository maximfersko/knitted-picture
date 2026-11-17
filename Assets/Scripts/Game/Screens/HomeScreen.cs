#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using KnittedPicture.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KnittedPicture.Game
{
    /// <summary>Главная мастерской: текущая работа, вход в игру и события дня.</summary>
    public sealed class HomeScreen : ScreenView
    {
        private const float HeaderHeight = 60f;
        private const float RowHeight = 52f;
        private const float EventHeight = HomeLayoutRaster.EventHeight;
        private const float Margin = HomeLayoutRaster.Margin;
        private readonly int _displayedDay;

        private readonly int[] _available;
        private readonly RectTransform _content;
        private readonly RectTransform _workBlock;
        private readonly float _hoop;
        private RectTransform? _hoopZone;
        private RectTransform? _hoopVisual;
        private int _focusedLevel;
        private bool _hoopSwiped;
        private Text? _swipeHint;

        /// <summary>Временный выбор, который переносится только при перестройке главной.</summary>
        public int SelectedLevel { get; private set; }

        public HomeScreen(App app, int selectedLevel = 0)
            : base(app, "Home", menu: true)
        {
            var progress = app.Progress;
            _displayedDay = app.Today;
            _hoopSwiped = app.CurrentScreen is HomeScreen previous && previous._hoopSwiped;
            _available = app.Levels.Ids.Where(progress.IsAvailable).ToArray();
            SelectedLevel = Array.IndexOf(_available, selectedLevel) >= 0 ? selectedLevel : 0;
            MenuStyle.Backdrop(Root);
            BuildHeader();

            var viewportHeight = Mathf.Max(1f, H - HeaderHeight - TabBar.Height);
            var content = _content = Ui.Scroll(Root, 0, HeaderHeight, W, viewportHeight);
            _hoop = HomeLayoutRaster.WorkHoop(W, viewportHeight, _available.Length > 1);
            var positions = HomeLayoutRaster.WorkText(_hoop, _available.Length > 1);
            var top = HomeLayoutRaster.TodayTop(positions.Play);
            _workBlock = Ui.Place(Ui.Node(content, "WorkBlock"), 0f, 0f, W, top);
            BuildWork();
            var todayTop = top;
            var today = Ui.Label(content, L.T("Сегодня"), 18, MenuStyle.Ink, Margin + 10f, top, W - 2f * Margin - 20f, 32, true,
                TextAnchor.MiddleLeft);
            Ui.Fit(today, 14);
            top += HomeLayoutRaster.TodayHeaderHeight;
            BuildEvents(content, top);
            top += EventHeight + 6f;
            if (progress.PatternOpen)
            {
                BuildPattern(content, top);
                top += RowHeight + 8f;
            }

            if (progress.SeasonOpen)
            {
                BuildSeason(content, top);
                top += RowHeight;
            }

            var todayPaper = Ui.Box(content, "TodayPaper", 12f, MenuStyle.Paper);
            Ui.Place(todayPaper.rectTransform, Margin, todayTop, W - 2f * Margin, top - todayTop + 4f);
            todayPaper.transform.SetAsFirstSibling();
            top += 10f;
            if (progress.ActiveYarn >= 0)
            {
                BuildYarn(content, top);
                top += RowHeight;
            }

            content.sizeDelta = new Vector2(W, Mathf.Max(viewportHeight, top + 16f));
            AttachSwipe((RectTransform)content.parent);
            TabBar.Create(app, Root, W, H, MainTab.Home);
            QueueNotices();
        }

        public override void Tick(float dt)
        {
            if (App.Today != _displayedDay)
            {
                App.RefreshScreen();
            }
        }

        /// <summary>Шапка закреплена над прокруткой и использует штатный счётчик монет.</summary>
        private void BuildHeader()
        {
            var balance = Ui.CoinPill(Root, App.Progress.Coins, W - 60f, 8f, menu: true);
            var coinRoot = (RectTransform)balance.transform.parent;
            var titleWidth = W - 60f - coinRoot.sizeDelta.x - Margin - 8f;
            Ui.Fit(Ui.Label(Root, L.T("Мастерская"), 19, MenuStyle.Ink, Margin, 8f, titleWidth, 44f, true,
                TextAnchor.MiddleLeft), 13);
            var gear = Ui.Box(Root, "RoundSettings", 9f, MenuStyle.Paper, true);
            Ui.Place(gear.rectTransform, W - 56f, 8f, 44f, 44f);
            var glyph = Ui.Image(gear.rectTransform, "Icon", Art.MenuIcon(MenuGlyph.Settings), MenuStyle.Ink);
            Ui.PlaceCenter(glyph.rectTransform, 22f, 22f, 24f, 24f);
            gear.gameObject.AddComponent<Tap>().OnClick(() => App.ShowPopup(new SettingsPopup(App)));
            MenuStyle.Rule(Root, Margin, HeaderHeight - 1f, W - 2f * Margin);
        }

        /// <summary>Направление определяется один раз, а горизонтальный жест остаётся в области начала.</summary>
        private void AttachSwipe(RectTransform viewport)
        {
            var scroll = viewport.GetComponent<ScrollRect>();
            var pager = viewport.gameObject.AddComponent<Pager>();
            var axis = 0;
            var overHoop = false;
            var startPosition = Vector2.zero;
            pager.Began += () =>
            {
                axis = 0;
                startPosition = _content.anchoredPosition;
                overHoop = _hoopZone != null
                    && RectTransformUtility.RectangleContainsScreenPoint(viewport, pager.PressPosition, null)
                    && RectTransformUtility.RectangleContainsScreenPoint(_hoopZone, pager.PressPosition, null);
            };
            pager.Moved += _ =>
            {
                if (axis == 0 && pager.Total.magnitude >= 10f)
                {
                    axis = Mathf.Abs(pager.Total.x) > 1.4f * Mathf.Abs(pager.Total.y) ? 1 : 2;
                    if (axis == 1)
                    {
                        scroll.vertical = false;
                        scroll.StopMovement();
                        _content.anchoredPosition = startPosition;
                    }
                }

                if (axis == 1 && overHoop && _hoopVisual != null && !Tweens.Calm)
                {
                    Tweens.Kill(_hoopVisual);
                    var travel = HomeLayoutRaster.WorkTravel(W, _hoop);
                    var limit = Adjacent(pager.Total.x < 0 ? 1 : -1) > 0 ? travel : Mathf.Min(10f, travel);
                    _hoopVisual.anchoredPosition = new Vector2(Mathf.Clamp(pager.Total.x * 0.38f, -limit, limit), 0f);
                }
            };
            void ResetSwipe()
            {
                scroll.vertical = true;
                if (overHoop && _hoopVisual != null && _hoopVisual.anchoredPosition != Vector2.zero)
                {
                    var artwork = _hoopVisual;
                    var from = artwork.anchoredPosition;
                    Tweens.Run(artwork, 0.15f, t => artwork.anchoredPosition = Vector2.Lerp(from, Vector2.zero, t), Ease.OutCubic);
                }
            }

            pager.Cancelled += ResetSwipe;
            pager.Swiped += direction =>
            {
                ResetSwipe();
                if (axis == 1 && direction != 0)
                {
                    if (overHoop)
                    {
                        _hoopSwiped = true;
                        if (_swipeHint != null)
                        {
                            _swipeHint.gameObject.SetActive(false);
                            _swipeHint = null;
                        }

                        SelectLevel(Adjacent(-direction));
                    }
                    else
                    {
                        TabBar.Go(App, MainTab.Home, -direction);
                    }
                }
            };
        }

        private int Adjacent(int direction)
        {
            var index = Array.IndexOf(_available, _focusedLevel) + direction;
            return index >= 0 && index < _available.Length ? _available[index] : 0;
        }

        private void SelectLevel(int id)
        {
            if (!ReferenceEquals(App.CurrentScreen, this) || !App.Levels.Has(id) || !App.Progress.IsAvailable(id))
            {
                return;
            }

            var direction = Math.Sign(id - _focusedLevel);
            var next = !App.Progress.AllDone && id == App.Progress.CurrentLevel ? 0 : id;
            if (SelectedLevel == next)
            {
                return;
            }

            SelectedLevel = next;
            RebuildWork(direction);
        }

        private void RebuildWork(int direction = 0)
        {
            for (var i = _workBlock.childCount - 1; i >= 0; i--)
            {
                var child = _workBlock.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }

            BuildWork();
            if (_hoopVisual != null && !Tweens.Calm)
            {
                var fade = Ui.Group(_hoopVisual);
                Tweens.Fade(fade, 0.55f, 1f, 0.16f);
                var distance = Mathf.Min(18f, HomeLayoutRaster.WorkTravel(W, _hoop));
                Tweens.Offset(_hoopVisual, new Vector2(distance * direction, 0f), Vector2.zero, 0.16f, Ease.OutCubic);
            }
        }

        /// <summary>Пяльцы, соседние работы и запуск используют один выбранный номер.</summary>
        private void BuildWork()
        {
            var progress = App.Progress;
            var overview = progress.AllDone && SelectedLevel == 0;
            var missing = overview ? progress.MissingStars() : 0;
            var first = missing > 0 ? progress.FirstUnderThreeStars() : 0;
            var reviewLevel = Array.IndexOf(_available, first) >= 0 ? first : 0;
            var level = SelectedLevel > 0 ? SelectedLevel
                : reviewLevel > 0 ? reviewLevel
                : Array.IndexOf(_available, progress.CurrentLevel) >= 0 ? progress.CurrentLevel : _available.LastOrDefault();
            _focusedLevel = level;

            var data = App.Levels.Has(level) ? App.Levels.Get(level) : null;
            var completed = progress.IsCompleted(level);
            var mystery = data != null && data.mystery && !completed;
            var title = overview ? L.T("Все картинки связаны!") : mystery ? L.T("Загадка") : data?.Title ?? L.F("Уровень {0}", level);
            var hoop = _hoop;
            var hoopY = hoop / 2f + HomeLayoutRaster.WorkTop;
            var zone = _hoopZone = Ui.PlaceCenter(Ui.Node(_workBlock, "Work"), W / 2f, hoopY, hoop, hoop);
            var work = _hoopVisual = Ui.Place(Ui.Node(zone, "Artwork"), 0f, 0f, hoop, hoop);
            var shadow = Ui.Image(work, "Shadow", Art.Glow, Palette.WithAlpha(MenuStyle.Ink, 0.22f));
            Ui.PlaceCenter(shadow.rectTransform, hoop / 2f + 5f, hoop * 0.91f, hoop * 1.12f, hoop * 0.27f);
            var cloth = Ui.Image(work, "Cloth", Art.Circle, MenuStyle.Paper);
            Ui.PlaceCenter(cloth.rectTransform, hoop / 2f, hoop / 2f, hoop - 5f, hoop - 5f);

            RectTransform? preview = null;
            if (data != null)
            {
                if (!overview)
                {
                    Art2.Prefetch(data);
                }

                var aspect = (float)data.width / Mathf.Max(1, data.height);
                var shortSide = Mathf.Min(aspect, 1f / aspect);
                var pictureSize = hoop * 0.86f / Mathf.Sqrt(1f + shortSide * shortSide);
                preview = Ui.PlaceCenter(Ui.Node(work, "Preview"), hoop / 2f, hoop / 2f, pictureSize, pictureSize);
                MiniPicture.Create(preview, data, pictureSize / 2f, pictureSize / 2f, pictureSize, faded: mystery);
                if (mystery)
                {
                    Ui.Label(preview, "?", pictureSize * 0.36f, MenuStyle.Quiet, 0f, 0f, pictureSize, pictureSize);
                }
            }
            else
            {
                Ui.IconImage(work, Icon.Check, MenuStyle.Accent, hoop / 2f, hoop / 2f, hoop * 0.28f);
            }

            var ring = Ui.Image(work, "Hoop", Art2.Hoop, Color.white);
            Ui.PlaceCenter(ring.rectTransform, hoop / 2f, hoop * 0.465f, hoop * 1.12f, hoop * 1.12f * 400f / 384f);

            var neighbors = _available.Length > 1;
            var positions = HomeLayoutRaster.WorkText(hoop, neighbors);
            _swipeHint = null;
            if (neighbors && !overview && SelectedLevel == 0 && level == progress.CurrentLevel && !_hoopSwiped)
            {
                _swipeHint = Ui.Label(_workBlock, L.T("Листай пяльце"), 13f, MenuStyle.Quiet, Margin,
                    positions.Caption - HomeLayoutRaster.SwipeHintHeight, W - 2f * Margin, HomeLayoutRaster.SwipeHintHeight, false);
                Ui.Fit(_swipeHint, 11);
            }

            var caption = overview ? missing > 0 ? L.F("Ещё {0} ★ до всех звёзд", missing) : progress.TotalStars + " ★"
                : WorkCaption(level, data?.hard == true);
            Ui.Fit(Ui.Label(_workBlock, caption, 14f, MenuStyle.Quiet, Margin, positions.Caption, W - 2f * Margin, 26f, false), 11);
            Ui.Fit(Ui.Label(_workBlock, title, 29f, MenuStyle.Ink, Margin, positions.Title, W - 2f * Margin, HomeLayoutRaster.WorkTitleHeight), 18);
            if (neighbors)
            {
                BuildArrow(-1, Margin, hoopY);
                BuildArrow(1, W - Margin - HomeLayoutRaster.ArrowSize, hoopY);
                BuildNeighbors(positions.Play - HomeLayoutRaster.FilmHeight);
            }

            var playWidth = Mathf.Min(W - 40f, 300f);
            var patternReady = progress.PatternOpen && !progress.PatternDone(App.Today);
            var playText = !overview ? completed ? L.T("Перевязать") : L.T("Играть")
                : reviewLevel > 0 ? L.T("Перевязать на три звезды") : patternReady ? L.T("Узор дня") : L.T("Открыть альбом");
            var tap = MenuStyle.PrimaryButton(_workBlock, playText, (W - playWidth) / 2f, positions.Play, playWidth,
                HomeLayoutRaster.PlayHeight);
            tap.Interactable = overview || data != null;
            tap.OnClick(() =>
            {
                if (!ReferenceEquals(App.CurrentScreen, this))
                {
                    return;
                }

                if (!overview)
                {
                    if (data == null || !App.Levels.Has(level) || !progress.IsAvailable(level))
                    {
                        return;
                    }

                    if (preview != null && Mathf.Abs(_content.anchoredPosition.y) < 1f)
                    {
                        App.HeroFrom(preview, data);
                    }

                    App.StartLevel(level);
                }
                else if (reviewLevel > 0 && data != null)
                {
                    App.ShowPopup(new LevelInfoPopup(App, data, menu: true));
                }
                else if (progress.PatternOpen && !progress.PatternDone(App.Today))
                {
                    App.StartPattern();
                }
                else
                {
                    App.ShowAlbum();
                }
            });

            BuildPicker(positions.Play + HomeLayoutRaster.PlayHeight + HomeLayoutRaster.PickerGap, playWidth, overview ? 0 : level);
        }

        private void BuildArrow(int direction, float x, float centerY)
        {
            const float size = HomeLayoutRaster.ArrowSize;
            var id = Adjacent(direction);
            var enabled = id > 0;
            var arrow = Ui.Card(_workBlock, direction < 0 ? "PreviousLevel" : "NextLevel", x, centerY - size / 2f, size, size,
                size / 2f, MenuStyle.Paper, MenuStyle.Line, enabled ? 2f : 0f, enabled);
            var icon = Ui.IconImage(arrow, Icon.Back, enabled ? MenuStyle.Accent : MenuStyle.Line, size / 2f, size / 2f, 19f);
            if (direction > 0)
            {
                icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            }

            if (enabled)
            {
                arrow.gameObject.AddComponent<Tap>().OnClick(() => SelectLevel(id));
            }
        }

        private void BuildNeighbors(float y)
        {
            const float cellWidth = HomeLayoutRaster.FilmTileWidth;
            const float spacing = HomeLayoutRaster.FilmGap;
            const float frameSize = 44f;
            var count = Math.Min(3, _available.Length);
            var index = Array.IndexOf(_available, _focusedLevel);
            var start = Mathf.Clamp(index - 1, 0, _available.Length - count);
            var x = (W - (cellWidth * count + spacing * (count - 1))) / 2f;
            for (var i = 0; i < count; i++)
            {
                var id = _available[start + i];
                var level = App.Levels.Get(id);
                var selected = id == _focusedLevel;
                var mystery = level.mystery && !App.Progress.IsCompleted(id);
                var cell = Ui.Box(_workBlock, "PreviewLevel" + id, 9f, selected ? MenuStyle.Paper : Color.clear, true).rectTransform;
                Ui.Place(cell, x + i * (cellWidth + spacing), y, cellWidth, HomeLayoutRaster.FilmTileHeight);
                if (selected)
                {
                    Ui.Outline(cell, 9f, MenuStyle.Accent, 1.5f);
                }

                var frame = Ui.Place(Ui.Node(cell, "ThumbnailFrame"), (cellWidth - frameSize) / 2f, 4f, frameSize, frameSize);
                MiniPicture.Framed(frame, 0, frameSize, mystery ? null : level, effects: false);
                if (mystery)
                {
                    MiniPicture.Create(frame, level, frameSize / 2f, frameSize / 2f, frameSize * FrameRaster.Opening, faded: true);
                    Ui.Label(frame, "?", 14f, MenuStyle.Ink, 0f, 0f, frameSize, frameSize);
                }

                if (selected)
                {
                    var marker = Ui.Image(cell, "Selected", Art.Circle, MenuStyle.Accent);
                    Ui.PlaceCenter(marker.rectTransform, 51f, 12f, 14f, 14f);
                    Ui.IconImage(cell, Icon.Check, Color.white, 51f, 12f, 8f);
                }

                Ui.Label(cell, id.ToString(), 12f, selected ? MenuStyle.Ink : MenuStyle.Quiet, 4f, 49f, cellWidth - 8f, 17f, selected);
                cell.gameObject.AddComponent<Tap>().OnClick(() => SelectLevel(id));
            }
        }

        private void BuildPicker(float y, float width, int selected)
        {
            var reset = SelectedLevel > 0;
            var x = (W - width) / 2f;
            var catalogWidth = reset ? width * 0.56f : width;
            Ui.TextButton(_workBlock, L.T("Все уровни"), x, y, catalogWidth, 44f, MenuStyle.Accent, 15f, Icon.Album)
                .OnClick(() => App.ShowPopup(new HomeLevelPickerPopup(App, _focusedLevel, selected, SelectLevel)));
            if (reset)
            {
                var progress = App.Progress;
                var title = progress.AllDone ? L.T("К обзору") : L.F("К уровню {0}", progress.CurrentLevel);
                var back = Ui.TextButton(_workBlock, title, x + catalogWidth, y, width - catalogWidth, 44f, MenuStyle.Quiet, 14f);
                Ui.Fit(back.GetComponentInChildren<Text>(), 11);
                back.OnClick(() =>
                {
                    SelectedLevel = 0;
                    RebuildWork();
                });
            }
        }

        private string WorkCaption(int level, bool hard)
        {
            var marker = hard ? L.F("Уровень {0} · сложный", level) : L.F("Уровень {0}", level);
            if (App.Progress.WarmStartFor(level).Any)
            {
                marker += L.F(" · серия ×{0}", App.Progress.Streak);
            }

            return Collections.Of(level).Name + " · " + marker;
        }

        /// <summary>Моток на спицах остаётся доступен с главной через одну спокойную строку.</summary>
        private void BuildYarn(RectTransform content, float y)
        {
            var progress = App.Progress;
            var id = progress.ActiveYarn;
            var yarn = YarnCatalog.All[id];
            var row = Row(content, "ActiveYarn", y, MenuStyle.Linen,
                () => App.ShowPopup(new YarnCardPopup(App, id, App.ShowHome, menu: true)));
            YarnView.Create(row, yarn, 24f, RowHeight / 2f, 32f, true, animate: false);
            RowText(row, L.F("На спицах: {0} · ур. {1}", yarn.Name, progress.YarnLevel(id)));
            MenuStyle.Rule(content, Margin, y + RowHeight - 1f, W - 2f * Margin);
        }

        private void BuildPattern(RectTransform content, float y)
        {
            var progress = App.Progress;
            var done = progress.PatternDone(App.Today);
            var row = Row(content, "Rail" + L.T("Узор дня"), y, MenuStyle.Paper, OpenPattern);
            var cloth = Ui.Image(row, "Cloth", Art.Circle, MenuStyle.Surface);
            Ui.PlaceCenter(cloth.rectTransform, 24f, RowHeight / 2f, 31f, 31f);
            EventArt.Create(row, EventKind.Pattern, 24f, RowHeight / 2f, 22f);
            var ring = Ui.Image(row, "Hoop", Art2.Hoop, Color.white);
            Ui.PlaceCenter(ring.rectTransform, 24f, RowHeight / 2f - 1f, 36f, 38f);
            var note = done ? L.T("Узор дня связан") : L.T("Новый узор дня");
            RowText(row, L.T("Узор дня"), note);
            if (done)
            {
                Ui.IconImage(row, Icon.Check, MenuStyle.Accent, W - 2f * Margin - 42f, RowHeight / 2f, 14f);
            }
        }

        private void OpenPattern()
        {
            var progress = App.Progress;
            if (!progress.PatternDone(App.Today))
            {
                App.StartPattern();
                return;
            }

            // При переводе часов назад узор открывается после даты последней связанной работы.
            var when = progress.PatternAhead(App.Today)
                ? L.T("Новый узор откроется после даты последнего: на телефоне переводили часы назад.")
                : L.F("Новый узор через {0}.", Limits.ResetIn(Limits.NextMidnight()));
            App.ShowPopup(new InfoPopup(App, L.T("Узор дня связан"),
                L.F("{0} Серия: {1} дн. подряд, каждый {2}-й день моток в подарок.", when, progress.PatternStreak(App.Today), DailyPattern.YarnEvery),
                menu: true));
        }

        /// <summary>Готовность события обозначена неподвижной меткой. Каждое действие занимает свою ячейку.</summary>
        private void BuildEvents(RectTransform content, float top)
        {
            var progress = App.Progress;
            var items = new List<(EventKind kind, string title, bool ready, Action open)>
            {
                (EventKind.Gift, L.T("Подарок"), progress.CanClaimDaily(App.Today),
                    () => App.ShowPopup(new DailyGiftPopup(App, App.ShowHome))),
            };
            if (progress.MissionsOpen)
            {
                items.Add((EventKind.Missions, L.T("Задания"), progress.CanClaimMissions(App.Today),
                    () => App.ShowPopup(new MissionsPopup(App, App.ShowHome))));
            }

            items.Add((EventKind.Chest, L.T("Сундук"), progress.CanOpenChest, App.ShowChest));
            var width = HomeLayoutRaster.EventWidth(W, items.Count);
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var center = HomeLayoutRaster.EventCenter(W, items.Count, i);
                var cell = Ui.Place(Ui.Node(content, "Rail" + item.title), center - width / 2f, top, width, EventHeight);
                var hit = Ui.Image(cell, "Hit", null, Color.clear, true);
                Ui.Stretch(hit.rectTransform);
                var face = Ui.Box(cell, "Face", 8f, item.ready ? MenuStyle.Paper : MenuStyle.Surface);
                Ui.Place(face.rectTransform, 4f, 0f, width - 8f, EventHeight);
                if (item.ready)
                {
                    Ui.Outline(face.rectTransform, 8f, MenuStyle.Accent, 1f);
                    Ui.IconImage(cell, Icon.Check, MenuStyle.Accent, width - 17f, 13f, 11f);
                    Ui.Fit(Ui.Label(cell, L.T("Забрать"), 11f, MenuStyle.Accent, 8f, 46f, width - 16f, 18f), 9);
                }

                EventArt.Create(cell, item.kind, width / 2f, 16f, 22f, item.ready);
                Ui.Fit(Ui.Label(cell, item.title, 13f, item.ready ? MenuStyle.Ink : MenuStyle.Quiet, 8f,
                    item.ready ? 28f : 33f, width - 16f, 18f, item.ready), 10);

                cell.gameObject.AddComponent<Tap>().OnClick(item.open);
            }
        }

        private void BuildSeason(RectTransform content, float y)
        {
            var progress = App.Progress;
            var today = App.Today;
            var theme = Season.ThemeOf(Season.SeasonOf(today));
            var waiting = progress.SeasonWaiting(today);
            var next = Season.Step(Mathf.Min(Season.Steps, progress.SeasonClaimed(today) + 1), theme);
            var row = Row(content, "Season", y, MenuStyle.Linen, () => App.ShowPopup(new SeasonPopup(App, App.ShowHome)));
            var gem = Ui.Image(row, "Gem", Art2.Gem(next.Rarity), Color.white);
            Ui.PlaceCenter(gem.rectTransform, 24f, RowHeight / 2f, 22f, 22f);
            var reached = Mathf.Min(progress.SeasonReached(today) + 1, Season.Steps);
            var note = waiting > 0 ? L.T("Забрать награду") : L.F("{0}/{1}", reached, Season.Steps);
            RowText(row, Season.Name(theme), note);
            if (waiting > 0)
            {
                ReadyMark(row, W - 2f * Margin - 42f, RowHeight / 2f);
            }
        }

        private RectTransform Row(RectTransform content, string name, float y, Color color, Action open)
        {
            var width = W - 2f * Margin;
            var face = Ui.Box(content, name, 8f, color, true);
            var row = Ui.Place(face.rectTransform, Margin, y, width, RowHeight);
            var arrow = Ui.IconImage(row, Icon.Back, MenuStyle.Quiet, width - 15f, RowHeight / 2f, 12f);
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            row.gameObject.AddComponent<Tap>().OnClick(open);
            return row;
        }

        private void RowText(RectTransform row, string title, string? note = null)
        {
            var width = W - 2f * Margin - 110f;
            Ui.Fit(Ui.Label(row, title, 15f, MenuStyle.Ink, 49f, note != null ? 3f : 0f, width, note != null ? 25f : RowHeight,
                true, TextAnchor.MiddleLeft), 11);
            if (note != null)
            {
                Ui.Fit(Ui.Label(row, note, 12f, MenuStyle.Quiet, 49f, 28f, width, 19f, false, TextAnchor.MiddleLeft), 10);
            }
        }

        private static void ReadyMark(RectTransform root, float cx, float cy)
        {
            var dot = Ui.Image(root, "Ready", Art.Circle, MenuStyle.Accent);
            Ui.PlaceCenter(dot.rectTransform, cx, cy, 7f, 7f);
        }

        /// <summary>Сохранение, согласие и подсказка об открывшейся функции сохраняют прежний приоритет.</summary>
        private void QueueNotices()
        {
            var app = App;
            var progress = app.Progress;
            // Сохранение восстановили из копии или не смогли прочитать: сказать об этом один раз, раньше остальных окон.
            if (!app.ManualTestActive && SaveStore.NoticePending)
            {
                Tweens.Delay(Root, 0.5f, () =>
                {
                    if (!SaveStore.NoticePending || app.HasPopups || !ReferenceEquals(app.CurrentScreen, this))
                    {
                        return;
                    }

                    var lost = SaveStore.Outcome == LoadOutcome.Lost;
                    var support = StoreLinks.Support(app) != null;
                    SaveStore.NoticeShown();
                    var text = !lost ? L.T("Прогресс восстановлен из резервной копии")
                        : support ? L.T("Не получилось прочитать сохранение. Если прогресс пропал, напиши нам: поможем")
                        : L.T("Не получилось прочитать сохранение, прогресс начат заново");
                    app.ShowPopup(new InfoPopup(app, L.T("Сохранение"), text, lost, menu: true));
                });
            }

            // До первой рекламы — один раз спросить про персональную рекламу.
            if (app.Ads.NeedsConsent && progress.Data.adsConsent == 0)
            {
                Tweens.Delay(Root, 0.6f, () =>
                {
                    if (!app.HasPopups && ReferenceEquals(app.CurrentScreen, this) && app.Progress.Data.adsConsent == 0)
                    {
                        app.ShowPopup(new ConsentPopup(app));
                    }
                });
            }

            // Новая механика только что открылась — коротко рассказать о ней новому игроку, не больше одной за день.
            Tweens.Delay(Root, 0.7f, () =>
            {
                if (app.HasPopups || !ReferenceEquals(app.CurrentScreen, this))
                {
                    return;
                }

                var feature = app.Progress.TakeFeatureIntro(app.Today);
                if (feature == null)
                {
                    return;
                }

                app.Save();
                var (title, text) = FeatureText(feature.Value);
                app.ShowPopup(new InfoPopup(app, title, text, menu: true));
            });
        }

        private static (string title, string text) FeatureText(Feature feature) => feature switch
        {
            Feature.Season => (L.T("Вязальный сезон"),
                L.T("Звёзды за картинки двигают тебя по дорожке из 30 ступеней. В конце сезона особая рамка и легендарный моток. Ищи сезон в разделе «Сегодня» на главной.")),
            Feature.Missions => (L.T("Задания дня"),
                L.T("Каждый день три небольших задания. Выполни все и забери награду в разделе «Сегодня» на главной.")),
            Feature.Pattern => (L.T("Узор дня"),
                L.F("Каждый день новый узор, один для всех. Вяжи дни подряд: каждый {0}-й день моток в подарок.", DailyPattern.YarnEvery)),
            _ => (L.T("Выставка недели"),
                L.T("Каждую неделю новая тема. Выставь три картинки из альбома в рамках и получи медаль. Ищи во вкладке «Альбом»."))
        };

        /// <summary>Системная «Назад» на главной сворачивает приложение на Android.</summary>
        public override bool OnBack()
        {
            Platform.MoveToBack();
            return true;
        }
    }
}
