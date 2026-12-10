#nullable enable

using System;

namespace KnittedPicture.Game
{
    public enum MenuGlyph
    {
        Home, Album, Yarn, Gift, Chest, Missions, Pattern, Settings,
    }

    public static partial class IconRaster
    {
        /// <summary>Навигация использует тот же набор знаков, что и игровые действия.</summary>
        public static Raster Menu(MenuGlyph glyph) => Ui(glyph switch
        {
            MenuGlyph.Home => Icon.Home,
            MenuGlyph.Album => Icon.Album,
            MenuGlyph.Yarn => Icon.Yarn,
            MenuGlyph.Gift => Icon.Gift,
            MenuGlyph.Chest => Icon.Chest,
            MenuGlyph.Missions => Icon.Missions,
            MenuGlyph.Pattern => Icon.Pattern,
            MenuGlyph.Settings => Icon.Settings,
            _ => throw new ArgumentOutOfRangeException(nameof(glyph)),
        });
    }
}
