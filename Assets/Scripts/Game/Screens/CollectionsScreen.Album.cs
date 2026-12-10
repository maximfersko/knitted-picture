#nullable enable

using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    public sealed partial class CollectionsScreen
    {
        // ---------- Альбом ----------

        /// <summary>Коллекции идут в порядке прохождения. На каждой полке помещается до трёх работ.</summary>
        private float BuildAlbum(RectTransform content)
        {
            var progress = App.Progress;
            var y = 8f;
            var cardW = W - 40f;
            const int columns = 3;
            const float gap = 10f;
            const float tilesY = 64f;
            const float captionH = 48f;
            var tile = Mathf.Min(136f, Mathf.Floor((cardW - gap * (columns - 1)) / columns));
            var gridX = (cardW - columns * tile - (columns - 1) * gap) / 2f;
            var rowHeight = tile + captionH + 12f;
            var justAdded = App.JustAdded;
            var firstPicture = progress.FirstCompletedLevel;

            void BuildActions()
            {
                const float height = 48f;
                var canPreview = FirstExhibitionPopup.IsAvailable(App);
                var count = progress.ExhibitionOpen || canPreview ? 2 : 1;
                var width = (cardW - (count - 1) * gap) / count;
                var directory = Ui.Box(content, "AlbumTools", 16f, MenuStyle.Paper);
                Ui.Place(directory.rectTransform, 20f, y, cardW, height);
                var frames = Ui.TextButton(content, L.T("Рамки"), 20f, y, width, height, MenuStyle.Accent, 15);
                frames.OnClick(() => App.ShowPopup(new FramesPopup(App)));
                if (progress.ExhibitionOpen)
                {
                    var label = progress.ExhibitionDone(App.Today) ? L.T("Выставка") + " ✓" : L.T("Выставка");
                    var exhibition = Ui.TextButton(content, label, 20f + width + gap, y, width, height, MenuStyle.Accent, 15);
                    exhibition.OnClick(() => App.ShowPopup(new ExhibitionPopup(App, App.RefreshScreen)));
                }
                else if (canPreview)
                {
                    var first = Ui.TextButton(content, L.T("Первая витрина"), 20f + width + gap, y, width, height, MenuStyle.Accent, 15);
                    first.OnClick(() => App.ShowPopup(new FirstExhibitionPopup(App)));
                }
                y += height + 14f;
            }

            BuildActions();
            if (StitchNotebookPopup.IsAvailable(App))
            {
                const float height = 46f;
                var row = Ui.Card(content, "StitchNotebook", 20f, y - 4f, cardW, height, 12f, MenuStyle.Paper, MenuStyle.Line, 1f, true);
                Ui.Fit(Ui.Label(row, L.T("Тетрадь мастера"), 15f, MenuStyle.Ink, 14f, 0f, cardW - 86f, height,
                    true, TextAnchor.MiddleLeft), 11);
                Ui.Label(row, StitchNotebookPopup.Completed(App) + "/3", 13f, MenuStyle.Quiet,
                    cardW - 64f, 0f, 50f, height, false, TextAnchor.MiddleRight);
                row.gameObject.AddComponent<Tap>().OnClick(() => App.ShowPopup(new StitchNotebookPopup(App)));
                y += height + 6f;
            }

            for (var c = 0; c < Collections.All.Length; c++)
            {
                var collection = Collections.All[c];
                var done = 0;
                var stars = 0;
                for (var id = collection.FirstLevel; id <= collection.LastLevel; id++)
                {
                    done += progress.IsCompleted(id) ? 1 : 0;
                    stars += progress.StarsOf(id);
                }

                var rows = (collection.Count + columns - 1) / columns;
                var stripY = tilesY + rows * rowHeight;
                var cardH = stripY + 56f;
                var cardY = y;
                var index = c;

                // Карточки ниже первого экрана достраиваются в следующих кадрах (Defer): альбом открывается сразу.
                void BuildCard()
                {
                    var card = Ui.Place(Ui.Node(content, collection.Name), 20, cardY, cardW, cardH);
                    Header(card, cardW, collection.Name, L.F("{0} из {1} картинок", done, collection.Count), done == collection.Count ? L.T("Собрана") : null,
                        $"★ {stars}/{collection.Count * 3}");

                    for (var i = 0; i < collection.Count; i++)
                    {
                        var id = collection.FirstLevel + i;
                        if (!App.Levels.Has(id))
                        {
                            continue;
                        }

                        var level = App.Levels.Get(id);
                        var state = progress.IsCompleted(id) ? TileState.Done : progress.IsAvailable(id) ? TileState.Current : TileState.Locked;
                        var x = gridX + (i % columns) * (tile + gap);
                        var top = tilesY + (i / columns) * rowHeight;
                        var tap = MiniPicture.AlbumTile(card, level, state, x, top, tile, progress.StarsOf(id));
                        var rt = (RectTransform)tap.transform;
                        tap.OnClick(() => LevelInfoPopup.OnTile(App, id, rt, menu: true));

                        var nameY = top + tile + 16f;
                        var name = state == TileState.Locked ? L.F("Ур. {0}", id)
                            : state == TileState.Current && level.mystery ? L.T("Загадка") : level.Title;
                        var nameColor = state == TileState.Current ? MenuStyle.Accent : MenuStyle.Ink;
                        var caption = Ui.Fit(Ui.Label(card, name, 13, nameColor, x, nameY, tile, 28f,
                            state == TileState.Current, TextAnchor.UpperCenter), id == firstPicture ? 10 : 11);
                        if (state == TileState.Current && id == progress.CurrentLevel)
                        {
                            Ui.Fit(Ui.Label(card, L.T("Текущая работа"), 11, MenuStyle.Accent, x, top + tile, tile, 17f), 10);
                        }

                        if (state == TileState.Done && id == firstPicture)
                        {
                            var achievement = Achievements.FirstPicture;
                            var tag = AlbumTag(card, x, top, tile, achievement.Title, "FirstPictureTag", animate: id == justAdded,
                                width: Mathf.Min(tile - 6f, 90f));
                            Ui.PlaceCenter(Ui.Image(tag, "Hit", null, Color.clear, true).rectTransform,
                                tag.sizeDelta.x / 2f, tag.sizeDelta.y / 2f, tag.sizeDelta.x, 44f);
                            var expanded = false;
                            tag.gameObject.AddComponent<Tap>().OnClick(() =>
                            {
                                expanded = !expanded;
                                caption.text = expanded ? achievement.Description : name;
                                caption.color = expanded ? MenuStyle.Accent : nameColor;
                            });
                        }
                        else if (id == justAdded && state == TileState.Done)
                        {
                            AlbumTag(card, x, top, tile, L.T("Новое"), "NewWorkTag", animate: true);
                        }
                    }

                    CollectionReward.Build(App, card, index, 0, stripY, cardW, () => App.ShowCollections(CollectionsTab.Album));
                }

                if (cardY > H)
                {
                    Defer(BuildCard);
                }
                else
                {
                    BuildCard();
                }

                y += cardH + 18f;
            }

            // Подсветка новой картинки — один раз.
            App.JustAdded = 0;
            return y;
        }

        /// <summary>Бирка привязана к одной работе; движение только при первом показе после победы.</summary>
        private static RectTransform AlbumTag(RectTransform card, float x, float y, float size, string title,
            string nodeName, bool animate, float width = 56f)
        {
            const float height = 21f;
            var tag = Ui.PlaceCenter(Ui.Node(card, nodeName), x + size / 2f, y + 3f, width, height);
            var shadow = Ui.Box(tag, "TagShadow", 6f, Palette.WithAlpha(Palette.Ink, 0.22f));
            Ui.Place(shadow.rectTransform, 0f, 1.5f, width, height);
            var cloth = Ui.Box(tag, "TagCloth", 6f, Palette.Hex("#EDE0C4"));
            Ui.Stretch(cloth.rectTransform);
            Ui.Outline(tag, 6f, Palette.Hex("#C9AE7F"), 0.8f);
            Ui.PlaceCenter(Ui.Image(tag, "Pin", Art.Circle, Palette.Hex("#B19058")).rectTransform, 9f, height / 2f, 4f, 4f);
            Ui.Fit(Ui.Label(tag, title, 11, MenuStyle.Ink, 14f, 0f, width - 17f, height, true), 10);

            if (!animate || Tweens.Calm) { return tag; }

            var final = tag.anchoredPosition;
            const int tagMotion = 61;
            Tweens.Run(tag, 0.26f, t =>
            {
                var remaining = 1f - Ease.OutCubic(t);
                tag.anchoredPosition = final + Vector2.up * (6f * remaining);
                tag.localRotation = Quaternion.Euler(0f, 0f, -7f * remaining);
            }, null, () =>
            {
                tag.anchoredPosition = final;
                tag.localRotation = Quaternion.identity;
            }, channel: tagMotion);
            return tag;
        }

        /// <summary>Заголовок коллекции и счёт отделены от полотен тонкой линией.</summary>
        private static void Header(RectTransform card, float cardW, string title, string subtitle, string? doneChip, string score)
        {
            var status = doneChip != null ? "✓ " + doneChip : score;
            var statusW = status.Length > 0 ? Mathf.Min(110f, cardW * 0.36f) : 0f;
            Ui.Fit(Ui.Label(card, title, 21, MenuStyle.Ink, 0, 2, cardW, 30f, true, TextAnchor.MiddleLeft), 15);
            Ui.Fit(Ui.Label(card, subtitle, 13, MenuStyle.Quiet, 0, 32, cardW - statusW, 22f, false, TextAnchor.MiddleLeft), 11);
            if (statusW > 0f)
            {
                Ui.Fit(Ui.Label(card, status, 13, MenuStyle.Accent, cardW - statusW, 32, statusW, 22f, true, TextAnchor.MiddleRight), 11);
            }

            MenuStyle.Rule(card, 0, 55, cardW);
        }
    }
}
