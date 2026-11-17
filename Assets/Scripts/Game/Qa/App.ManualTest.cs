#nullable enable

#if UNITY_EDITOR || DEVELOPMENT_BUILD || KNITTED_QA
using System;
using KnittedPicture.Core;
using KnittedPicture.Game.Qa;
#endif

namespace KnittedPicture.Game
{
    public sealed partial class App
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || KNITTED_QA
        private ProgressService? _manualTestOriginalProgress;
        private IAds? _manualTestOriginalAds;
        private IPurchases? _manualTestOriginalPurchases;
        private int _manualTestOriginalJustAdded;
        private int _manualTestOriginalPausedDay;
        private bool _manualTestOriginalNewDayPending;

        public bool ManualTestActive => _manualTestOriginalProgress != null;

        public void OpenManualTestPanel(Action? back = null)
        {
            if (_screen == null || _popups.Count > 0 &&
                (_popups[_popups.Count - 1] is ManualTestPopup || !_popups[_popups.Count - 1].Closable))
            {
                return;
            }

            ShowPopup(new ManualTestPopup(this, back));
        }

        internal bool StartManualTest()
        {
            if (ManualTestActive || !CanSwitchManualTest()) { return false; }
            if (QaBot.Running)
            {
                Toast(L.T("Останови бота перед ручным тестом"));
                return false;
            }

            _manualTestOriginalProgress = Progress;
            _manualTestOriginalAds = Ads;
            _manualTestOriginalPurchases = Purchases;
            _manualTestOriginalJustAdded = JustAdded;
            _manualTestOriginalPausedDay = _pausedDay;
            _manualTestOriginalNewDayPending = _newDayPending;

            Ads = new StubAds(this);
            Purchases = new NoPurchases();
            _pausedDay = -1;
            _newDayPending = false;
            _rewardedToken++;
            SeedManualTest();
            return true;
        }

        internal bool ResetManualTest()
        {
            if (!ManualTestActive || !CanSwitchManualTest()) { return false; }
            _rewardedToken++;
            SeedManualTest();
            return true;
        }

        internal void StartManualTestTutorial()
        {
            if (!ManualTestActive || !CanSwitchManualTest()) { return; }
            _rewardedToken++;
            SeedManualTest(unlockAll: false);
        }

        internal void ExitManualTest()
        {
            if (_manualTestOriginalProgress == null || !CanSwitchManualTest()) { return; }

            ClearManualTestScreen();
            Progress = _manualTestOriginalProgress;
            Ads = _manualTestOriginalAds!;
            Purchases = _manualTestOriginalPurchases!;
            JustAdded = _manualTestOriginalJustAdded;
            _pausedDay = _manualTestOriginalPausedDay;
            _newDayPending = _manualTestOriginalNewDayPending;
            _rewardedToken++;
            ApplyManualTestSettings();
            _manualTestOriginalProgress = null;
            _manualTestOriginalAds = null;
            _manualTestOriginalPurchases = null;
            Show(() => new HomeScreen(this));
            if (Purchases.Available) { RestorePurchases(false); }
        }

        internal void OpenManualTestChest(bool calm)
        {
            if (!ManualTestActive) { return; }
            var data = Progress.Data;
            var stars = data.stars;
            if (!Progress.CanOpenChest)
            {
                // Текущий номер сундука сохраняет его редкость. Добавляем только недостающие звёзды.
                var needed = ProgressService.ChestEvery * (data.chestsOpened + 1) - Progress.TotalStars;
                foreach (var id in Levels.Ids)
                {
                    while (stars.Count < id) { stars.Add(0); }
                    var add = Math.Min(3 - stars[id - 1], needed);
                    stars[id - 1] += add;
                    needed -= add;
                    if (needed == 0) { break; }
                }
                if (needed > 0)
                {
                    // После исчерпания всех звёзд каталога снова берём первый сундук.
                    data.chestsOpened = 0;
                }
            }
            data.reduceMotion = calm;
            Comfort.Apply(data);
            ShowChest();
        }

        internal void SupplyManualTest()
        {
            if (!ManualTestActive) { return; }
            var data = Progress.Data;
            foreach (BoosterType type in Enum.GetValues(typeof(BoosterType)))
            {
                if (!data.introsShown.Contains((int)type)) { data.introsShown.Add((int)type); }
            }
            data.coins = Math.Max(data.coins, 5000);
            data.slotBoosters = Math.Max(data.slotBoosters, 20);
            data.scissorsBoosters = Math.Max(data.scissorsBoosters, 20);
            data.undoBoosters = Math.Max(data.undoBoosters, 20);
            data.timeBoosters = Math.Max(data.timeBoosters, 20);
            if (_screen is GameScreen game) { game.RefreshManualTestSupplies(); }
        }

        private bool CanSwitchManualTest()
        {
            if (!PurchaseBusy && DateTime.UtcNow >= _rewardedUntil && !_continuing && CoinsInFlight == 0) { return true; }
            Toast(L.T("Дождись завершения текущего действия"));
            return false;
        }

        private void ClearManualTestScreen()
        {
            CloseAllPopups();
            _screen?.Dispose();
            _screen = null;
            _hero = null;
            _slide = 0;
        }

        private void SeedManualTest(bool unlockAll = true)
        {
            ClearManualTestScreen();
            var data = _manualTestOriginalProgress!.Data.FreshKeepingSettings();
            data.nextLevel = unlockAll ? Levels.Count : 1;
            data.introSeen = unlockAll;
            data.funnel = 0;
            data.launches = 1;
            data.remindersAsked = true;
            data.remindersOn = false;
            data.adsConsent = 2;
            data.dailyLastDay = Today - 1;
            Progress = new ProgressService(data, Levels.Count);
            JustAdded = 0;
            ApplyManualTestSettings();
            if (unlockAll)
            {
                SupplyManualTest();
                ShowHome();
            }
            else
            {
                StartFirstRun();
            }
        }

        private void ApplyManualTestSettings()
        {
            Sfx.Enabled = Progress.SoundOn;
            Music.Enabled = Progress.Data.musicOn;
            Haptics.Enabled = Progress.Data.hapticsOn;
            Comfort.Apply(Progress.Data);
            L.Set(LanguageFor(Progress.Data.language));
        }
#else
        public bool ManualTestActive => false;
#endif
    }
}
