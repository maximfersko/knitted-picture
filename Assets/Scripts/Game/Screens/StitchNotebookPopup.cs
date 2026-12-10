#nullable enable

using System.Linq;
using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    internal sealed class StitchNotebookPopup : Popup
    {
        private static readonly (int Id, string Lesson)[] Works =
        {
            (8, "Убери лишний моток"),
            (9, "Оставь два места для пары"),
            (14, "Толстому мотку нужны два места")
        };

        internal static bool IsAvailable(App app) =>
            Works.All(work => app.Levels.Has(work.Id) && app.Progress.IsAvailable(work.Id));

        internal static int Completed(App app) =>
            Works.Count(work => app.Progress.IsCompleted(work.Id));

        internal StitchNotebookPopup(App app) : base(app, menu: true)
        {
            AddTitle(L.T("Тетрадь мастера"), 22);
            AddTitle(L.T("Свободное место") + " · " + Completed(app) + "/" + Works.Length, 18);
            AddText(L.T("Три работы про места на станке. Выбирай в любом порядке."), 13, 2);
            foreach (var work in Works)
            {
                var id = work.Id;
                if (!app.Levels.Has(id) || !app.Progress.IsAvailable(id))
                {
                    continue;
                }

                var level = app.Levels.Get(id);
                var done = app.Progress.IsCompleted(id);
                const float height = 66f;
                var row = Ui.Card(Card, "NotebookWork" + id, 24f, Cursor, Inner, height, 12f,
                    MenuStyle.Surface, MenuStyle.Line, 1f, true);
                MiniPicture.Create(row, level, 32f, height / 2f, 42f, faded: !done && level.mystery);
                var title = !done && level.mystery ? L.T("Загадка") : level.Title;
                var titleWidth = Inner - 98f;
                Ui.Fit(Ui.Label(row, title, 15f, MenuStyle.Ink, 60f, 8f, titleWidth, 24f,
                    true, TextAnchor.MiddleLeft), 11);
                Ui.Fit(Ui.Label(row, L.T(work.Lesson), 12f, MenuStyle.Quiet, 60f, 30f, titleWidth, 28f,
                    false, TextAnchor.MiddleLeft), 10);
                Ui.IconImage(row, done ? Icon.Restart : Icon.Play, MenuStyle.Accent, Inner - 21f, height / 2f, 17f);
                row.gameObject.AddComponent<Tap>().OnClick(() =>
                {
                    if (!IsOpen || !app.Progress.IsAvailable(id))
                    {
                        return;
                    }

                    Close();
                    app.StartLevel(id);
                });
                Space(height + 8f);
            }

            Finish(12);
        }
    }
}
