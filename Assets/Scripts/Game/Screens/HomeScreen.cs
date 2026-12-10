#nullable enable

using System;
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
        private readonly float _heroHeight;
        private int _focusedLevel;

        private static Texture2D? _workshopLoom;
        private static Texture2D? _workshopEvent;
        private static Texture2D? _workshopButton;

        /// <summary>Временный выбор, который переносится только при перестройке главной.</summary>
        public int SelectedLevel { get; private set; }

        public HomeScreen(App app, int selectedLevel = 0)
            : base(app, "Home", menu: true)
        {
            var progress = app.Progress;
            _displayedDay = app.Today;
            _available = app.Levels.Ids.Where(progress.IsAvailable).ToArray();
            SelectedLevel = Array.IndexOf(_available, selectedLevel) >= 0 ? selectedLevel : 0;
            MenuStyle.Backdrop(Root);
            BuildHeader();

            var viewportHeight = Mathf.Max(1f, H - HeaderHeight - TabBar.Height);
            var content = _content = Ui.Scroll(Root, 0, HeaderHeight, W, viewportHeight);
            _heroHeight = HomeLayoutRaster.HeroHeight(W, viewportHeight);
            var positions = HomeLayoutRaster.WorkText(_heroHeight);
            var top = HomeLayoutRaster.EventsTop(positions.Play);
            _workBlock = Ui.Place(Ui.Node(content, "WorkBlock"), 0f, 0f, W, top);
            BuildWork();
            BuildEvents(content, top);
            top += EventHeight + 10f;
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

            if (progress.ActiveYarn >= 0)
            {
                BuildYarn(content, top);
                top += RowHeight;
            }

            content.sizeDelta = new Vector2(W, Mathf.Max(viewportHeight, top + 16f));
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
            Ui.Card(Root, "WorkshopHeader", 10f, 4f, W - 20f, 51f, 17f, MenuStyle.Paper, MenuStyle.Line, 2f);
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
        }

        private void SelectLevel(int id)
        {
            if (!ReferenceEquals(App.CurrentScreen, this) || !App.Levels.Has(id) || !App.Progress.IsAvailable(id))
            {
                return;
            }

            var next = !App.Progress.AllDone && id == App.Progress.CurrentLevel ? 0 : id;
            if (SelectedLevel == next)
            {
                return;
            }

            SelectedLevel = next;
            RebuildWork();
        }

        private void RebuildWork()
        {
            for (var i = _workBlock.childCount - 1; i >= 0; i--)
            {
                var child = _workBlock.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }

            BuildWork();
        }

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
            var heroWidth = HomeLayoutRaster.HeroWidth(W);
            var work = Ui.Place(Ui.Node(_workBlock, "Artwork"), (W - heroWidth) / 2f, HomeLayoutRaster.WorkTop, heroWidth, _heroHeight);
            var linen = Ui.Box(work, "Cloth", 22f, MenuStyle.Paper);
            Ui.Place(linen.rectTransform, heroWidth * 0.06f, _heroHeight * 0.10f, heroWidth * 0.88f, _heroHeight * 0.79f);
            Material(work, "WorkshopLoom", ref _workshopLoom, "Home/loom");

            RectTransform? preview = null;
            if (data != null)
            {
                if (!overview)
                {
                    Art2.Prefetch(data);
                }

                var aspect = Mathf.Max(1, data.width) / (float)Mathf.Max(1, data.height);
                var picture = HomeLayoutRaster.PictureSize(heroWidth, _heroHeight, aspect);
                preview = Ui.PlaceCenter(Ui.Node(work, "Preview"), heroWidth / 2f, _heroHeight * 0.48f, picture.Width, picture.Height);
                var art = preview.gameObject.AddComponent<RawImage>();
                art.texture = MiniPicture.TextureOf(data, mystery, hero: true);
                art.raycastTarget = false;
                if (mystery)
                {
                    Ui.Label(preview, "?", Mathf.Min(picture.Width, picture.Height) * 0.36f,
                        MenuStyle.Quiet, 0f, 0f, picture.Width, picture.Height);
                }
            }
            else
            {
                Ui.IconImage(work, Icon.Check, MenuStyle.Accent, heroWidth / 2f, _heroHeight * 0.48f, 54f);
            }

            var positions = HomeLayoutRaster.WorkText(_heroHeight);
            var caption = overview ? missing > 0 ? L.F("Ещё {0} ★ до всех звёзд", missing) : progress.TotalStars + " ★"
                : WorkCaption(level, data?.hard == true);
            Ui.Fit(Ui.Label(_workBlock, title, 30f, MenuStyle.Ink, Margin, positions.Title, W - 2f * Margin, HomeLayoutRaster.WorkTitleHeight), 17);
            var returnGoal = App.ShowReturnGoal && SelectedLevel == 0 && !overview && !completed &&
                data != null && level == progress.CurrentLevel;
            if (returnGoal)
            {
                caption = L.F("Уже связано: {0}/{1} · Следующая работа", progress.Data.completed.Count, progress.LevelCount);
            }

            var captionLabel = Ui.Label(_workBlock, caption, 14f, MenuStyle.Quiet, Margin, positions.Caption, W - 2f * Margin, 25f, false);
            if (returnGoal)
            {
                captionLabel.gameObject.name = "ReturnGoal";
            }

            Ui.Fit(captionLabel, 11);

            var playWidth = W - 2f * Margin;
            var patternReady = progress.PatternOpen && !progress.PatternDone(App.Today);
            var playText = !overview ? completed ? L.T("Перевязать") : L.T("Играть")
                : reviewLevel > 0 ? L.T("Перевязать на три звезды") : patternReady ? L.T("Узор дня") : L.T("Открыть альбом");
            var button = Ui.Card(_workBlock, "WorkshopPlay", Margin, positions.Play, playWidth,
                HomeLayoutRaster.PlayHeight, 21f, MenuStyle.Accent, MenuStyle.AccentShadow, 2f, true);
            Material(button, "WovenButton", ref _workshopButton, "Home/button");
            Ui.Fit(Ui.Label(button, playText, 22f, Color.white, 12f, 0f, playWidth - 24f, HomeLayoutRaster.PlayHeight), 13);
            var tap = button.gameObject.AddComponent<Tap>();
            tap.Sound = Sound.Needles;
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

            return marker;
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
            var row = Row(content, "DailyPattern", y, MenuStyle.Paper, OpenPattern);
            var mark = Ui.PlaceCenter(Ui.Node(row, "PatternMount"), 24f, RowHeight / 2f, 36f, 36f);
            MiniPicture.Framed(mark, 0, 36f, null, effects: false).raycastTarget = false;
            EventArt.Create(row, EventKind.Pattern, 24f, RowHeight / 2f, 20f);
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

        private void BuildEvents(RectTransform content, float top)
        {
            var progress = App.Progress;
            var giftReady = progress.CanClaimDaily(App.Today);
            var missionsReady = progress.MissionsOpen && progress.CanClaimMissions(App.Today);
            var todayNote = giftReady ? L.T("Подарок готов") : progress.MissionsOpen ? L.T("Задания") : L.T("Подарок");
            var chestNote = progress.CanOpenChest ? L.T("Сундук готов!")
                : L.F("Ещё {0} ★", Mathf.Max(0, ProgressService.ChestEvery - progress.ChestProgress));
            var width = HomeLayoutRaster.EventWidth(W);
            BuildEvent(content, Margin, top, width, EventKind.Gift, L.T("Сегодня"), todayNote, giftReady || missionsReady,
                () => App.ShowPopup(new WorkshopTodayPopup(App)));
            BuildEvent(content, W - Margin - width, top, width, EventKind.Chest, L.T("Сундук"), chestNote, progress.CanOpenChest, App.ShowChest);
        }

        private static void BuildEvent(RectTransform content, float x, float y, float width,
            EventKind kind, string title, string note, bool ready, Action open)
        {
            var cell = Ui.Place(Ui.Node(content, "Workshop" + kind), x, y, width, EventHeight);
            Ui.Stretch(Ui.Box(cell, "Face", 15f, MenuStyle.Paper, true).rectTransform);
            Material(cell, "StitchedLinen", ref _workshopEvent, "Home/event");
            EventArt.Create(cell, kind, width / 2f, 47f, 75f, ready);
            if (ready)
            {
                ReadyMark(cell, width - 18f, 18f);
            }

            Ui.Fit(Ui.Label(cell, title, 18f, MenuStyle.Ink, 10f, 84f, width - 20f, 25f), 13);
            Ui.Fit(Ui.Label(cell, note, 13f, MenuStyle.Quiet, 9f, 109f, width - 28f, 22f, false), 10);
            var arrow = Ui.IconImage(cell, Icon.Back, MenuStyle.Accent, width - 16f, 120f, 12f);
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            cell.gameObject.AddComponent<Tap>().OnClick(open);
        }

        private static void Material(RectTransform parent, string name, ref Texture2D? texture, string resource)
        {
            texture ??= Resources.Load<Texture2D>(resource);
            if (texture == null)
            {
                return;
            }

            var material = Ui.Stretch(Ui.Node(parent, name)).gameObject.AddComponent<RawImage>();
            material.texture = texture;
            material.raycastTarget = false;
        }

        private sealed class WorkshopTodayPopup : Popup
        {
            public WorkshopTodayPopup(App app) : base(app, bottomSheet: true, menu: true)
            {
                AddTitle(L.T("Сегодня"));
                var progress = app.Progress;
                var giftReady = progress.CanClaimDaily(app.Today);
                var missionsReady = progress.MissionsOpen && progress.CanClaimMissions(app.Today);
                var gift = giftReady ? AddMenuPrimary(L.T("Подарок готов")) : AddSecondary(L.T("Подарок"), Icon.Gift);
                gift.OnClick(() =>
                {
                    Close();
                    app.ShowPopup(new DailyGiftPopup(app, app.ShowHome));
                });
                if (progress.MissionsOpen)
                {
                    var label = missionsReady ? L.T("Награда за задания готова") : L.T("Задания");
                    var missions = missionsReady && !giftReady ? AddMenuPrimary(label) : AddSecondary(label);
                    missions.OnClick(() =>
                    {
                        Close();
                        app.ShowPopup(new MissionsPopup(app, app.ShowHome));
                    });
                }

                Finish(12f);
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
