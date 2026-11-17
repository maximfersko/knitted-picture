#if UNITY_EDITOR || DEVELOPMENT_BUILD || KNITTED_QA
#nullable enable

using System;
using KnittedPicture.Core;

namespace KnittedPicture.Game.Qa
{
    /// <summary>Панель ручной проверки с обычными игровыми экранами и временным прогрессом.</summary>
    internal sealed class ManualTestPopup : ListSheet
    {
        public ManualTestPopup(App app, Action? back)
            : base(app, menu: true)
        {
            AddBack(back ?? (() => { }));
            AddTitle(L.T("Тестовый режим"), 24);
            AddText(L.T(app.ManualTestActive
                ? "Режим включён. Изменения сохраняются только до выхода"
                : "Можно открывать любые уровни и проверять награды на временном прогрессе"), 15);
            BeginList();

            if (app.ManualTestActive)
            {
                AddSection(L.T("Проверить"));
                var screens = Group(7);
                NavRow(screens, 0, Icon.Play, Palette.Primary, L.T("Выбрать уровень"), () =>
                {
                    Close();
                    var level = app.CurrentScreen is GameScreen game ? game.AnalyticsLevel : 1;
                    app.ShowPopup(new HomeLevelPickerPopup(app, level, level, id => app.StartLevel(id), allowLocked: true));
                });
                NavRow(screens, 1, Icon.Gift, Palette.CoinShadow, L.T("Сундук готов к открытию"), () => app.OpenManualTestChest(false));
                NavRow(screens, 2, Icon.Gift, Palette.CoinShadow, L.T("Сундук с уменьшенным движением"), () => app.OpenManualTestChest(true));
                NavRow(screens, 3, Icon.Album, Palette.Primary, L.T("Альбом"), app.ShowAlbum);
                NavRow(screens, 4, Icon.Star, Palette.Link, L.T("Пряжа"), () => app.ShowCollections(CollectionsTab.Yarn));
                NavRow(screens, 5, Icon.Check, Palette.Primary, L.T("Задания дня"),
                    () => Open(() => new MissionsPopup(app, app.RefreshScreen)));
                NavRow(screens, 6, Icon.Gift, Palette.CoinShadow, L.T("Подарок дня"),
                    () => Open(() => new DailyGiftPopup(app, app.ShowHome)));

                ListSpace(14f);
                AddSection(L.T("Временный прогресс"));
                var session = Group(4);
                NavRow(session, 0, Icon.Star, Palette.CoinShadow, L.T("Пополнить монеты и бустеры"), () =>
                {
                    app.SupplyManualTest();
                    Close();
                    app.RefreshScreen();
                    app.OpenManualTestPanel(back);
                    app.Toast(L.T("Монеты и бустеры пополнены"));
                });
                NavRow(session, 1, Icon.Restart, Palette.Link, L.T("Начать тест заново"), () =>
                {
                    if (app.ResetManualTest()) { app.OpenManualTestPanel(); }
                });
                NavRow(session, 2, Icon.Play, Palette.Primary, L.T("Проверить первый запуск"), app.StartManualTestTutorial);
                NavRow(session, 3, Icon.Back, Palette.Danger, L.T("Выйти из режима"), app.ExitManualTest);
            }
            else
            {
                NavRow(Group(1), 0, Icon.Play, Palette.Primary, L.T("Включить тестовый режим"), () =>
                {
                    if (app.StartManualTest()) { app.OpenManualTestPanel(back); }
                });
            }

            FinishList();
        }

        private void Open<T>(Func<T> create) where T : Popup
        {
            Close();
            App.ShowPopup(create());
        }
    }
}
#endif
