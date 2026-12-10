#nullable enable

using System.Linq;
using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    /// <summary>Первые три работы на одной полке. Прогресс берётся из альбома, без отдельной награды.</summary>
    internal sealed class FirstExhibitionPopup : Popup
    {
        private static readonly int[] Works = { 1, 2, 3 };

        internal static bool IsAvailable(App app) => app.Progress.FirstCompletedLevel > 0 && Works.All(app.Levels.Has);

        internal FirstExhibitionPopup(App app) : base(app, bottomSheet: true, menu: true)
        {
            var progress = app.Progress;
            AddTitle(L.T("Первая витрина"), 24);
            var completed = Works.Count(progress.IsCompleted);
            AddText(completed == Works.Length ? L.T("Все три работы на полке") : L.T("Свяжи первые три работы. Уже готовые засчитываются."), 14, 2);

            const float gap = 8f;
            var cell = Mathf.Floor((Inner - 2f * gap) / Works.Length);
            var size = Mathf.Min(cell - 2f, 104f);
            var width = Works.Length * cell + 2f * gap;
            var start = (CardWidth - width) / 2f;
            var y = Cursor + 3f;
            MiniPicture.Shelf(Card, start, y + size - 2f, width);
            for (var i = 0; i < Works.Length; i++)
            {
                var id = Works[i];
                var level = app.Levels.Get(id);
                var done = progress.IsCompleted(id);
                var x = start + i * (cell + gap);
                var tile = Ui.Place(Ui.Node(Card, "FirstDisplayWork" + id), x + (cell - size) / 2f, y, size, size);
                var frame = progress.SelectedFrame.Id;
                if (done)
                {
                    MiniPicture.Framed(tile, frame, size, level, effects: false);
                }
                else
                {
                    MiniPicture.Framed(tile, frame, size, null, effects: false);
                    MiniPicture.Create(tile, level, size / 2f, size / 2f, size * Art2.FrameOpening(frame),
                        faded: true, separateCanvas: Art2.HasTensionedCanvas(frame));
                }

                var title = !done && level.mystery ? L.T("Загадка") : level.Title;
                Ui.Fit(Ui.Label(Card, title, 13f, MenuStyle.Ink, x, y + size + 8f, cell, 24f), 10);
                Ui.Fit(Ui.Label(Card, done ? L.T("Готово") : L.T("Ещё не связано"), 11f,
                    done ? MenuStyle.Accent : MenuStyle.Quiet, x, y + size + 32f, cell, 22f), 9);
            }

            Space(size + 62f);
            AddText(L.F("{0} из {1} картинок", completed, Works.Length), 14f, 1);
            var next = Works.FirstOrDefault(id => !progress.IsCompleted(id) && progress.IsAvailable(id));
            if (next > 0)
            {
                var title = app.Levels.Get(next);
                AddMenuPrimary(L.F("Связать «{0}»", title.mystery ? L.T("Загадка") : title.Title)).OnClick(() =>
                {
                    if (!IsOpen || !app.Levels.Has(next) || !app.Progress.IsAvailable(next) || app.Progress.IsCompleted(next))
                    {
                        return;
                    }

                    Close();
                    app.StartLevel(next);
                });
            }
            else
            {
                AddMenuPrimary(L.T("Понятно")).OnClick(Close);
            }

            Finish(10f);
        }
    }
}
