#nullable enable

using System.Collections.Generic;
using KnittedPicture.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KnittedPicture.Game
{
    /// <summary>Как прошёл уровень: для строк награды и подсказки про третью звезду.</summary>
    public sealed class LevelStats
    {
        public LevelStats(int rushCoins, int goldCoins, int goldCaught, int goldTotal, int taps, int bestCombo, bool helped,
            int stitches, int rushes)
        {
            Stitches = stitches;
            Rushes = rushes;
            RushCoins = rushCoins;
            GoldCoins = goldCoins;
            GoldCaught = goldCaught;
            GoldTotal = goldTotal;
            Taps = taps;
            BestCombo = bestCombo;
            Helped = helped;
        }

        public int RushCoins { get; }

        public int GoldCoins { get; }

        public int GoldCaught { get; }

        public int GoldTotal { get; }

        public int Taps { get; }

        public int BestCombo { get; }

        /// <summary>Сколько петель связано и сколько раз включался «Разгон» — для достижений.</summary>
        public int Stitches { get; }

        public int Rushes { get; }

        /// <summary>Были бустеры или спасение.</summary>
        public bool Helped { get; }
    }

    /// <summary>Что нового открылось этой победой: достижение ждёт в коллекциях, сундук готов.</summary>
    public sealed class WinNews
    {
        public WinNews(bool achievement, bool chest, bool mission = false, bool allMissions = false, bool record = false, bool replay = false, string? collectionFrame = null)
        {
            Record = record;
            Replay = replay;
            Achievement = achievement;
            Chest = chest;
            Mission = mission;
            AllMissions = allMissions;
            CollectionFrame = collectionFrame;
        }

        public bool Achievement { get; }

        /// <summary>Перепрохождение со звёздами больше прежних: штамп «Рекорд!».</summary>
        public bool Record { get; }

        /// <summary>Повтор уже пройденной картинки: в альбоме сохраняется лучший результат.</summary>
        public bool Replay { get; }

        /// <summary>Этой победой выполнено задание дня; все три — награда ждёт.</summary>
        public bool Mission { get; }

        public bool AllMissions { get; }

        public bool Chest { get; }

        public string? CollectionFrame { get; }
    }

    /// <summary>
    /// Готовая работа, звёзды и компактный итог. Следующая картинка и действие видны сразу.
    /// </summary>
    public sealed class WinScreen : ScreenView
    {
        private readonly Text _coins;
        private readonly int _rewardCoins;

        public WinScreen(App app, LevelData level, WinReward reward, LevelStats stats, WinNews news)
            : base(app, "Win", menu: true)
        {
            Sfx.Play(Sound.Win);
            MenuStyle.Backdrop(Root);
            _rewardCoins = reward.Total;
            Ui.RoundButton(Root, Icon.Home, 16, 8, menu: true).OnClick(app.ShowHome);

            // Ширина пилюли по самой большой сумме, до которой счётчик дорастёт на этом экране: итог после награды
            // и, если удвоение за видео ещё доступно, вместе с удвоенной частью. Левый край пилюли не прыгает.
            var finalCoins = app.Progress.Coins + (app.Progress.DoublesLeft(app.Today) > 0 ? reward.Total : 0);
            _coins = Ui.CoinPill(Root, app.Progress.Coins, W - 16, 8, finalCoins, menu: true);

            // Разбивка награды доступна в деталях, сумма показана сразу.
            var goldBonus = stats.GoldCaught * YarnCatalog.GoldBonus(app.Progress.PerkPower(YarnPerk.Gold));
            goldBonus = Mathf.Clamp(goldBonus, 0, stats.GoldCoins);
            var parts = new List<(string name, int coins)> { (L.T("за картинку"), reward.BaseCoins) };
            if (stats.RushCoins > 0)
            {
                parts.Add((L.F("разгон ×{0}", stats.BestCombo), stats.RushCoins));
            }

            if (stats.GoldCoins - goldBonus > 0)
            {
                parts.Add((L.F("золото {0}/{1}", stats.GoldCaught, stats.GoldTotal), stats.GoldCoins - goldBonus));
            }

            if (reward.PerkCoins + goldBonus > 0)
            {
                parts.Add((L.T("пряжа"), reward.PerkCoins + goldBonus));
            }

            if (reward.YarnCoins > 0)
            {
                parts.Add((L.T("повтор мотка"), reward.YarnCoins));
            }

            var hasStatus = reward.Yarn >= 0 || app.Progress.CanOpenChest;
            var notice = RewardNotice(app, news);
            var layout = WinLayoutRaster.Result(W, H, hasStatus, notice != null);
            var hoop = layout.Hoop;
            var hoopY = layout.HoopTop;
            Ui.Fit(Ui.Label(Root, level.Title, 28f, MenuStyle.Ink, 20f, layout.Title, W - 40f,
                layout.TitleH), 18);

            var hoopRoot = Ui.PlaceCenter(Ui.Node(Root, "Hoop"), W / 2f, hoopY + hoop / 2f, hoop, hoop);
            var frameId = app.Progress.SelectedFrame.Id;
            var mount = MiniPicture.Framed(hoopRoot, frameId, hoop, null, effects: false);
            mount.raycastTarget = false;
            var imageSize = hoop * Art2.FrameOpening(frameId);
            var replay = KnitReplay.Create(hoopRoot, level, hoop / 2f, hoop / 2f, imageSize,
                separateCanvas: Art2.HasTensionedCanvas(frameId));
            replay.Celebrate = false;
            void ReplayAgain()
            {
                replay.Celebrate = false;
                if (Tweens.Calm) { replay.ShowDone(); }
                else { replay.Play(1.6f); }
                Analytics.Event("replay_view", ("from", "win"), ("level", level.id));
            }

            replay.IdleTap = ReplayAgain;

            // Кнопка «посмотреть, как вязалось» у правого нижнего края пялец; на малых пяльцах (меньше 140) — справа от них
            // на уровне центра. Звёзды ниже (hoopY + hoop + 10), «Домой» и монеты выше, поэтому ни с чем не пересекается.
            // Левый край кнопки не заходит на зону картинки (replay.Root ловит тап), поэтому на небольших пяльцах она сдвинута вправо.
            var playX = W / 2f + Mathf.Max(hoop / 2f - 34f, replay.Root.sizeDelta.x / 2f + 2f);
            var playButton = hoop >= 140f
                ? Ui.RoundButton(Root, Icon.Play, playX, hoopY + hoop - 44f, 44f, menu: true)
                : Ui.RoundButton(Root, Icon.Play, W / 2f + hoop * 0.56f + 6f, hoopY + hoop / 2f - 22f, 44f, menu: true);
            playButton.OnClick(ReplayAgain);

            if (Tweens.Calm)
            {
                replay.ShowDone();
            }
            else
            {
                replay.Play(0.55f, done: () => Haptics.Play(Haptic.Success));
            }

            BuildStars(layout.Stars, reward.Stars);
            var hint = StarsHint(level, reward.Stars, stats, news.Replay);
            var record = reward.NewRecord || news.Record;
            if (layout.HintH > 0f)
            {
                if (record)
                {
                    Ui.Label(Root, L.T("Новый рекорд!"), 13f, MenuStyle.Accent, 20f, layout.Hint, W - 40f, 18f);
                }
                Ui.Fit(Ui.Label(Root, hint, 14f, MenuStyle.Quiet, 20f, layout.Hint + (record ? 18f : 0f), W - 40f,
                    layout.HintH - (record ? 18f : 0f)), 12);
            }
            var details = record ? L.T("Новый рекорд!") + "\n" + hint : hint;
            if (layout.Notice < 0f && notice != null)
            {
                details += "\n" + notice;
            }

            CoinsCard(parts, reward, layout.Reward, layout.RewardH, details);
            if (layout.Notice >= 0f && notice != null)
            {
                var banner = Ui.Place(Ui.Node(Root, "RewardNotice"), 20f, layout.Notice, W - 40f, WinLayoutRaster.NoticeHeight);
                Ui.Fit(Ui.Label(banner, notice, 13f, MenuStyle.Accent, 8f, 0f, W - 56f, WinLayoutRaster.NoticeHeight), 10);
            }

            if (layout.Status >= 0f) { BuildStatus(reward, layout.Status); }
            BuildNext(app, level, layout.Next);
        }

        /// <summary>Новость относится к этой победе и не должна перекрывать другой экран.</summary>
        private static string? RewardNotice(App app, WinNews news)
        {
            if (news.CollectionFrame != null)
            {
                return L.F("Новая рамка «{0}»: все звёзды коллекции!", news.CollectionFrame);
            }

            if (news.AllMissions)
            {
                return L.T("Все задания дня выполнены! Награда ждёт на главной");
            }

            if (news.Chest)
            {
                return L.F("{0} готов! Открой его на главной", ChestScreen.Title(app.Progress.NextChestRarity));
            }

            if (news.Achievement)
            {
                return L.T("Новое достижение! Награда ждёт в альбоме");
            }

            return news.Mission
                ? L.F("Задание дня выполнено: {0} из {1}", app.Progress.MissionsDone(app.Today), DailyMissions.Count)
                : null;
        }

        /// <summary>У экрана своя постановка входа: волна блоков ей бы мешала.</summary>
        protected override bool CascadeOnEnter => false;

        public override bool OnBack()
        {
            App.ShowHome();
            return true;
        }

        /// <summary>«Дальше» с эскизом следующей картинки и тихая кнопка «удвоить за видео».</summary>
        private void BuildNext(App app, LevelData level, float nextY)
        {
            var nextRoot = Ui.Card(Root, "Next", 20f, nextY, W - 40f, 70f, 9f, MenuStyle.Accent,
                MenuStyle.AccentShadow, 2f, true);
            var next = nextRoot.gameObject.AddComponent<Tap>();
            next.Sound = Sound.Needles;
            var face = (RectTransform)next.transform;
            RectTransform? heroFrame = null;
            LevelData? heroData = null;
            next.OnClick(() =>
            {
                // Двойной тап: после первого кнопка не реагирует (App.ContinueAfterWin тоже защищён от повторного входа).
                if (!next.Interactable)
                {
                    return;
                }

                next.Interactable = false;

                // Эскиз следующей картинки перелетит с кнопки на станок, как с «Играть» на главной.
                if (heroFrame != null && heroData != null)
                {
                    app.HeroFrom(heroFrame, heroData);
                }

                app.ContinueAfterWin(level.id);
            });
            var nextId = app.Progress.CurrentLevel;
            if (!app.Progress.AllDone && app.Levels.Has(nextId))
            {
                var data = app.Levels.Get(nextId);

                // Клубки следующего уровня красятся в фоне, пока идёт празднование.
                Art2.Prefetch(data);
                var frame = Ui.Box(face, "Preview", 6f, MenuStyle.Paper);
                Ui.Place(frame.rectTransform, 10, 9, 52, 52);
                MiniPicture.Create(frame.rectTransform, data, 26, 26, 44, faded: data.mystery);
                heroFrame = frame.rectTransform;
                heroData = data;
                if (data.mystery)
                {
                    Ui.Label(frame.rectTransform, "?", 26, Palette.Ink2, 0, 0, 52, 52);
                }

                Ui.Label(face, L.T("Дальше"), 22f, Color.white, 72f, 8f, W - 130f, 30f, false, TextAnchor.MiddleLeft);
                Ui.Fit(Ui.Label(face, data.mystery ? L.T("Загадка") : data.Title, 14f, Color.white,
                    72f, 37f, W - 130f, 24f, false, TextAnchor.MiddleLeft), 11);
            }
            else
            {
                // Все картинки связаны: сколько звёзд ещё можно собрать (или что их уже все собрали).
                var missing = app.Progress.MissingStars();
                Ui.Label(face, L.T("На главную"), 22, Color.white, 0, 8, W - 40, 30);
                Ui.Fit(Ui.Label(face, missing > 0 ? L.F("Ещё {0} ★ до всех звёзд", missing) : L.T("Все звёзды собраны! Загляни в узор дня"),
                    13, Color.white, 10, 40, W - 60, 22, false), 10);
            }

            // Удвоение за видео — до Economy.DoublesPerDay раз в день: видео помогает, но не печатает монеты.
            // Лимит выбран — не пропадает молча, а становится строкой с причиной и временем обновления.
            if (app.Progress.DoublesLeft(app.Today) <= 0)
            {
                DoubleStatus(app);
                return;
            }

            Analytics.Event("offer_view", ("placement", "double_reward"));
            var doubleTap = Ui.TextButton(Root, L.T("Удвоить награду за видео"), 20, H - 24f - 44f, W - 40, 44, MenuStyle.Quiet, 15, Icon.Video);
            var total = _rewardCoins;
            doubleTap.DeniedHint = L.T("Видео уже загружается");
            doubleTap.OnClick(() =>
            {
                doubleTap.Interactable = false;
                // Лимит дня тратится только после досмотренного видео; иначе кнопка возвращается как была, а тост объясняет почему.
                app.ShowRewarded("double_reward", () =>
                {
                    if (Root == null)
                    {
                        return;
                    }

                    app.Progress.AddCoins(total);
                    app.Progress.RecordDouble(app.Today);
                    app.Save();
                    Sfx.Play(Sound.Coin);
                    _coins.text = app.Progress.Coins.ToString();
                    doubleTap.gameObject.SetActive(false);
                    DoubleStatus(app);
                }, () => { if (Root != null) { doubleTap.Interactable = true; } });
            });
        }

        /// <summary>
        /// Вместо кнопки «Удвоить»: сколько удвоений за видео уже сделано сегодня; когда лимит выбран, ещё и когда он обновится.
        /// </summary>
        private void DoubleStatus(App app)
        {
            string Text()
            {
                var used = Economy.DoublesPerDay - app.Progress.DoublesLeft(app.Today);
                var line = L.F("Удвоить за видео: {0} из {1} на сегодня", used, Economy.DoublesPerDay);
                return used >= Economy.DoublesPerDay ? line + " · " + L.F("новые через {0}", Limits.ResetIn(Limits.NextMidnight())) : line;
            }

            Limits.Line(Root, Text(), 20, H - 24f - 44f + 2f, W - 40, Text, 40f, TextAnchor.MiddleCenter);
        }

        /// <summary>Под заголовком: чего не хватило до трёх звёзд, иначе — про альбом.</summary>
        private static string StarsHint(LevelData level, int stars, LevelStats stats, bool replay)
        {
            if (stars < 3 && stats.Helped)
            {
                return L.T("Третья звезда: пройди без бустеров и спасений");
            }

            // Повтор: картинка уже была в альбоме, там остаётся лучший результат.
            return replay ? L.T("Лучший результат сохранён в альбоме") : L.F("«{0}» теперь в альбоме", level.Title);
        }

        /// <summary>Заработанные звёзды коротко проявляются, кнопка продолжения уже работает.</summary>
        private void BuildStars(float y, int stars)
        {
            const float size = 30f;
            for (var i = 0; i < 3; i++)
            {
                var star = Ui.Image(Root, "Star", Art2.RewardStar(i < stars), Color.white);
                Ui.PlaceCenter(star.rectTransform, W / 2f + (i - 1) * 40f, y + size / 2f, size, size);
                if (!Tweens.Calm && i < stars)
                {
                    var group = Ui.Group(star.rectTransform);
                    Tweens.Fade(group, 0f, 1f, 0.18f, delay: 0.12f + i * 0.07f);
                }
            }
        }

        /// <summary>Итог награды и доступная по нажатию полная разбивка.</summary>
        private void CoinsCard(List<(string name, int coins)> parts, WinReward reward, float y, float height, string resultHint)
        {
            var cardW = W - 32f;
            var total = 0;
            foreach (var (_, coins) in parts)
            {
                total += coins;
            }

            var card = Ui.Card(Root, "Reward", 16f, y, cardW, height, 9f,
                MenuStyle.Paper, MenuStyle.Line, 0f);
            Ui.Coin(card, 25f, height / 2f, 24f);
            Ui.Label(card, "+" + total, 24f, MenuStyle.Ink, 44f, 4f, cardW - 148f, height - 8f, true, TextAnchor.MiddleLeft);
            var details = Ui.TextButton(card, L.T("Подробнее"), cardW - 108f, (height - 44f) / 2f, 100f, 44f, MenuStyle.Quiet, 13f);
            details.OnClick(() =>
            {
                var lines = new List<string> { resultHint };
                foreach (var (name, coins) in parts)
                {
                    lines.Add(name + ": +" + coins);
                }
                if (reward.Yarn >= 0)
                {
                    var yarn = YarnCatalog.All[reward.Yarn];
                    var caption = reward.NewYarn ? L.T("Новый моток")
                        : reward.YarnLevelUp ? L.F("Уровень {0}!", App.Progress.YarnLevel(yarn.Id))
                        : reward.GoldStep >= YarnCatalog.GoldenAfter ? L.T("Золотой моток!")
                        : reward.GoldStep > 0 ? L.F("Золото {0}/{1}", reward.GoldStep, YarnCatalog.GoldenAfter)
                        : L.T("Повтор мотка");
                    lines.Add(caption + ": " + yarn.Name);
                }
                else if (reward.NextYarnChance > 0)
                {
                    lines.Add(reward.NextYarnChance >= 100 ? L.T("Моток в следующий раз") + ": " + L.T("наверняка")
                        : L.T("Моток не выпал") + ": " + L.F("дальше шанс {0}%", reward.NextYarnChance));
                }
                var progress = App.Progress;
                lines.Add((progress.CanOpenChest ? L.T("Сундук готов!") : L.T("Сундук")) + ": " +
                    Mathf.Min(progress.ChestProgress, ProgressService.ChestEvery) + "/" + ProgressService.ChestEvery + " ★");
                App.ShowPopup(new RewardDetailsPopup(App, string.Join("\n", lines)));
            });
        }

        private sealed class RewardDetailsPopup : Popup
        {
            public RewardDetailsPopup(App app, string text) : base(app, menu: true)
            {
                AddTitle(L.T("НАГРАДА"), 22f);
                AddText(text, 16f, 1f).alignment = TextAnchor.MiddleLeft;
                AddMenuPrimary(L.T("Понятно"), 50f).OnClick(Close);
                Finish(16f);
            }
        }

        /// <summary>Только полученный моток и готовый сундук занимают строку под наградой.</summary>
        private void BuildStatus(WinReward reward, float y)
        {
            var chestReady = App.Progress.CanOpenChest;
            var hasYarn = reward.Yarn >= 0;
            var width = hasYarn && chestReady ? (W - 40f) / 2f : W - 40f;
            if (hasYarn)
            {
                var yarn = YarnCatalog.All[reward.Yarn];
                var row = Ui.Place(Ui.Node(Root, "YarnReward"), 20f, y, width, 44f);
                YarnView.Create(row, yarn, 18f, 22f, 28f, owned: true, animate: false);
                var caption = reward.NewYarn ? L.T("Новый моток") : reward.YarnLevelUp ? L.T("Пряжа") : L.T("Повтор мотка");
                Ui.Fit(Ui.Label(row, caption, 11f, MenuStyle.Quiet, 40f, 1f, width - 44f, 18f, false, TextAnchor.MiddleLeft), 10);
                Ui.Fit(Ui.Label(row, yarn.Name, 13f, MenuStyle.Ink, 40f, 18f, width - 44f, 20f, true, TextAnchor.MiddleLeft), 10);
            }
            if (chestReady)
            {
                var x = hasYarn ? 20f + width : 20f;
                var tap = Ui.TextButton(Root, L.T("Сундук готов!"), x, y, width, 44f, MenuStyle.Accent, 13f, Icon.Chest);
                tap.OnClick(App.ShowChest);
            }
        }
    }
}
