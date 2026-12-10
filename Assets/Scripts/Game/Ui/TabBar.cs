#nullable enable

using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    /// <summary>Главные разделы вне уровней.</summary>
    public enum MainTab
    {
        Album,
        Home,
        Yarn,
    }

    /// <summary>
    /// Нижняя панель вкладок: «Альбом», «Главная», «Пряжа». Так устроены и iOS (tab bar), и Android
    /// (bottom navigation): 3 раздела, значок и подпись, активная вкладка выделена, ячейки не меньше 48 dp
    /// по высоте — палец попадает с первого раза. Вкладки — только переходы, не действия.
    /// Фон уходит под системную полоску жеста внизу экрана, а сами кнопки остаются в безопасной зоне.
    /// Неподвижная метка с числом показывает, сколько наград ждёт в разделе.
    /// </summary>
    public static class TabBar
    {
        public const float Height = 64f;

        public static void Create(App app, RectTransform root, float w, float h, MainTab active)
        {
            // Свой Canvas: при перелистывании панель стоит, пока экран под ней едет, — без пересборки экрана.
            var bar = Ui.Layer(Ui.Place(Ui.Node(root, "TabBar"), 0, h - Height, w, Height + app.BottomInset), true);
            var back = Ui.Image(bar, "Back", null, MenuStyle.Paper, true);
            Ui.Stretch(back.rectTransform);
            MenuStyle.Rule(bar, 0, 0, w);

            var progress = app.Progress;
            var albumBadge = CollectionsScreen.PendingCount(progress, CollectionsTab.Album) + CollectionsScreen.PendingCount(progress, CollectionsTab.Achievements);
            var yarnBadge = CollectionsScreen.PendingCount(progress, CollectionsTab.Yarn);
            var cellW = w / 3f;
            Item(app, bar, 0, cellW, MainTab.Album, active, L.T("Альбом"), albumBadge, () => app.ShowCollections(CollectionsTab.Album));
            Item(app, bar, 1, cellW, MainTab.Home, active, L.T("Главная"), 0, app.ShowHome);
            Item(app, bar, 2, cellW, MainTab.Yarn, active, L.T("Пряжа"), yarnBadge, () => app.ShowCollections(CollectionsTab.Yarn));
        }

        /// <summary>
        /// Свайп между разделами: соседняя вкладка слева (direction = -1) или справа (+1) от текущей,
        /// с тем же въездом, что и по тапу на вкладку. За краем (левее альбома, правее пряжи) — ничего.
        /// </summary>
        public static void Go(App app, MainTab from, int direction)
        {
            var to = (int)from + direction;
            if (direction == 0 || to < (int)MainTab.Album || to > (int)MainTab.Yarn || app.HasPopups)
            {
                return;
            }

            app.SlideNext(direction);
            switch ((MainTab)to)
            {
                case MainTab.Album:
                    app.ShowCollections(CollectionsTab.Album);
                    break;
                case MainTab.Yarn:
                    app.ShowCollections(CollectionsTab.Yarn);
                    break;
                default:
                    app.ShowHome();
                    break;
            }
        }

        private static void Item(App app, RectTransform bar, int index, float cellW, MainTab tab, MainTab active, string title, int badge, System.Action open)
        {
            var on = tab == active;
            var color = on ? MenuStyle.Ink : MenuStyle.Quiet;
            var cell = Ui.Image(bar, "Tab" + tab, null, Color.clear, true);
            Ui.Place(cell.rectTransform, index * cellW, 0, cellW, Height);
            var rt = cell.rectTransform;
            RectTransform? activeMarker = null;
            if (on)
            {
                var marker = Ui.Box(rt, "Active", 1.5f, MenuStyle.Accent);
                Ui.PlaceCenter(marker.rectTransform, cellW / 2f, 61f, 34f, 3f);
                activeMarker = marker.rectTransform;
            }

            var glyph = tab == MainTab.Yarn ? MenuGlyph.Yarn : tab == MainTab.Album ? MenuGlyph.Album : MenuGlyph.Home;
            var physical = ItemIcons.TryGet(glyph, out var item);
            var icon = Ui.Image(rt, "Icon", physical ? item : Art.MenuIcon(glyph), physical ? Color.white : color);
            Ui.PlaceCenter(icon.rectTransform, cellW / 2f, 22f, 24f, 24f);
            if (on && !Tweens.Calm)
            {
                var rest = icon.rectTransform.anchoredPosition;
                icon.rectTransform.anchoredPosition = rest + Vector2.down * 3f;
                if (activeMarker != null) { activeMarker.localScale = new Vector3(0.45f, 1f, 1f); }
                Tweens.Run(icon, 0.22f, t =>
                {
                    icon.rectTransform.anchoredPosition = rest + Vector2.down * (3f * (1f - Ease.OutCubic(t)));
                    if (activeMarker != null)
                    {
                        activeMarker.localScale = new Vector3(Mathf.Lerp(0.45f, 1f, Ease.OutCubic(t)), 1f, 1f);
                    }
                });
            }
            Ui.Fit(Ui.Label(rt, title, 13f, color, 2f, 37f, cellW - 4f, 21f, on), 10);
            if (badge > 0)
            {
                var count = badge.ToString();
                var width = count.Length > 1 ? 24f : 18f;
                var mark = Ui.Box(rt, "Badge", 9f, MenuStyle.Accent);
                Ui.PlaceCenter(mark.rectTransform, cellW / 2f + 20f, 13f, width, 18f);
                Ui.Fit(Ui.Label(mark.rectTransform, count, 11f, Color.white, 0f, 0f, width, 18f), 8);
            }

            var tap = cell.gameObject.AddComponent<Tap>();
            tap.OnClick(() =>
            {
                if (!on)
                {
                    app.SlideNext(tab > active ? 1 : -1);
                    open();
                }
            });
        }
    }
}
