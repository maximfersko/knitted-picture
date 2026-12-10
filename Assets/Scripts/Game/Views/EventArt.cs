#nullable enable

using UnityEngine;

namespace KnittedPicture.Game
{
    public enum EventKind
    {
        Gift,
        Missions,
        Chest,
        Pattern,
    }

    /// <summary>Знаки событий на главной в общей палитре мастерской.</summary>
    public static class EventArt
    {
        public static void Create(RectTransform parent, EventKind kind, float cx, float cy, float size, bool ready = false)
        {
            var glyph = kind switch
            {
                EventKind.Gift => MenuGlyph.Gift,
                EventKind.Missions => MenuGlyph.Missions,
                EventKind.Chest => MenuGlyph.Chest,
                _ => MenuGlyph.Pattern,
            };
            Sprite? item = null;
            var physical = size >= Ui.PhysicalIconMin && ItemIcons.TryGet(glyph, out item);
            var icon = Ui.Image(parent, "Event" + kind, physical ? item : Art.MenuIcon(glyph), physical ? Color.white : ready ? MenuStyle.Accent : MenuStyle.Quiet);
            Ui.PlaceCenter(icon.rectTransform, cx, cy, size, size);
        }
    }
}
