#nullable enable

using System;
using System.Linq;
using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    /// <summary>Каталог мастерской. Выбор возвращает номер на главную, где доступен запуск.</summary>
    public sealed class HomeLevelPickerPopup : Popup
    {
        private const int Columns = 3;
        private const float Gap = 8f;
        private const float Heading = 34f;
        private readonly bool _allowLocked;

        public HomeLevelPickerPopup(App app, int focusLevel, int selectedLevel, Action<int> select, bool allowLocked = false)
            : base(app, bottomSheet: true, menu: true)
        {
            _allowLocked = allowLocked;
            AddTitle(L.T("Уровни"));
            var groups = app.Levels.Ids.GroupBy(Collections.Of)
                .Select(group => (Collection: group.Key, Ids: group.ToArray())).ToArray();
            var cellWidth = (Inner - Gap * (Columns - 1)) / Columns;
            var picture = Mathf.Min(cellWidth - 10f, 108f);
            var rowHeight = picture + 66f;
            var top = 4f;
            var focus = 0f;
            var starts = new float[groups.Length];
            for (var i = 0; i < groups.Length; i++)
            {
                starts[i] = top;
                var index = Array.IndexOf(groups[i].Ids, focusLevel);
                if (index >= 0)
                {
                    focus = top + index / Columns * rowHeight;
                }

                top += Heading + ((groups[i].Ids.Length + Columns - 1) / Columns) * rowHeight + 12f;
            }

            var viewHeight = Mathf.Min(RoomFor(28f), Mathf.Max(64f, top));
            var content = Ui.Scroll(Card, 24f, Cursor, Inner, viewHeight);
            content.sizeDelta = new Vector2(Inner, Mathf.Max(top, viewHeight));
            var offset = Mathf.Clamp(focus, 0f, Mathf.Max(0f, top - viewHeight));
            content.anchoredPosition = new Vector2(0f, offset);

            var delayed = 0;
            for (var i = 0; i < groups.Length; i++)
            {
                var (collection, ids) = groups[i];
                var y = starts[i];
                var end = i + 1 < starts.Length ? starts[i + 1] : top;
                var visible = end >= offset && y <= offset + viewHeight;
                Ui.Fit(Ui.Label(content, collection.Name, 17f, MenuStyle.Ink, 2f, y, Inner - 4f, 27f, true, TextAnchor.MiddleLeft), 13);
                MenuStyle.Rule(content, 2f, y + 28f, Inner - 4f);
                for (var j = 0; j < ids.Length; j++)
                {
                    var id = ids[j];
                    var x = j % Columns * (cellWidth + Gap);
                    var tileY = y + Heading + j / Columns * rowHeight;
                    void Build()
                    {
                        if (IsOpen)
                        {
                            BuildTile(content, id, selectedLevel, select, x, tileY, cellWidth, picture, rowHeight - 6f);
                        }
                    }

                    if (visible)
                    {
                        Build();
                    }
                    else
                    {
                        Stagger(delayed++, 0, Build);
                    }
                }
            }

            Space(viewHeight + 8f);
            Finish(12f);
        }

        private void BuildTile(RectTransform content, int id, int selectedLevel, Action<int> select,
            float x, float y, float width, float picture, float height)
        {
            var progress = App.Progress;
            var level = App.Levels.Get(id);
            var available = _allowLocked || progress.IsAvailable(id);
            var completed = progress.IsCompleted(id);
            var selected = id == selectedLevel;
            var current = !progress.AllDone && id == progress.CurrentLevel;
            var cell = Ui.Place(Ui.Node(content, "Level" + id), x, y, width, height);
            if (selected)
            {
                Ui.Stretch(Ui.Box(cell, "Selected", 10f, MenuStyle.Surface).rectTransform);
                Ui.Outline(cell, 10f, MenuStyle.Accent, 1.5f);
                Ui.IconImage(cell, Icon.Check, MenuStyle.Accent, width - 10f, 11f, 12f);
            }

            if (available)
            {
                var tap = MiniPicture.AlbumTile(cell, level, completed ? TileState.Done : TileState.Current,
                    (width - picture) / 2f, 5f, picture, progress.StarsOf(id), effects: false);
                var target = (RectTransform)tap.transform;
                Ui.Place(Ui.Image(target, "CellHit", null, Color.clear, true).rectTransform,
                    (picture - width) / 2f, -5f, width, height);
                tap.OnClick(() =>
                {
                    if (IsOpen && App.Levels.Has(id) && (_allowLocked || App.Progress.IsAvailable(id)))
                    {
                        Close();
                        select(id);
                    }
                });
            }
            else
            {
                var cloth = Ui.Image(cell, "Cloth", Art.Circle, MenuStyle.Surface);
                var centerY = 5f + picture / 2f;
                Ui.PlaceCenter(cloth.rectTransform, width / 2f, centerY, picture * 0.81f, picture * 0.81f);
                var hoop = Ui.Image(cell, "Hoop", Art2.Hoop, Palette.WithAlpha(Color.white, 0.38f));
                Ui.PlaceCenter(hoop.rectTransform, width / 2f, centerY - picture * 0.032f, picture, picture * 400f / 384f);
                Ui.IconImage(cell, Icon.Lock, MenuStyle.Quiet, width / 2f, centerY, picture * 0.25f);
            }

            var title = !available ? L.F("Ур. {0}", id)
                : level.mystery && !completed ? L.T("Загадка") : level.Title;
            Ui.Fit(Ui.Label(cell, title, 13f, MenuStyle.Ink, 4f, picture + 22f, width - 8f, 21f), 10);
            if (available)
            {
                var caption = current ? L.T("Текущая работа") : L.F("Ур. {0}", id);
                Ui.Fit(Ui.Label(cell, caption, 11f, MenuStyle.Quiet, 4f, picture + 41f, width - 8f, 18f, false), 9);
            }
        }
    }
}
