#nullable enable

using System;

namespace KnittedPicture.Game
{
    /// <summary>Узор для заставки Knitglow.</summary>
    public static class SplashRaster
    {
        public const int Side = 32;

        /// <summary>Один растр вязки для всей заставки. У гор и сияния разные направления нитей.</summary>
        public static Raster Landscape()
        {
            var palette = new[]
            {
                Rgba.Hex("#263F50"), Rgba.Hex("#405B68"), Rgba.Hex("#779895"), Rgba.Hex("#DFDAC7"),
                Rgba.Hex("#6FA58B"), Rgba.Hex("#9AC7A5"), Rgba.Hex("#E4C382")
            };
            var colors = new Rgba?[Side * Side];
            var variants = new int[colors.Length];
            for (var y = 0; y < Side; y++)
            {
                for (var x = 0; x < Side; x++)
                {
                    var ridge = MathF.Min(25f - MathF.Max(0f, 9f - MathF.Abs(x - 9)) * 1.13f,
                        26f - MathF.Max(0f, 11f - MathF.Abs(x - 24)) * 1.06f);
                    var ribbon = 12f + MathF.Sin(x * 0.21f) * 3f - x * 0.22f;
                    var shade = 0;
                    if (y >= ridge)
                    {
                        shade = y < ridge + 1.8f ? 3 : y < ridge + 4.6f ? 2 : 1;
                    }
                    else if (x > 2 && x < 30 && MathF.Abs(y - ribbon) < 2.6f)
                    {
                        shade = y > ribbon ? 4 : 5;
                    }
                    else if ((x == 7 && y == 5) || (x == 25 && y == 5) || (x == 19 && y == 10))
                    {
                        shade = 6;
                    }

                    var index = y * Side + x;
                    colors[index] = palette[shade];
                    variants[index] = shade is 4 or 5 ? 2 : shade is 1 or 2 or 3 ? 1 : 0;
                }
            }

            return MetaRaster.Mini(Side, Side, colors, new bool[colors.Length], 256, variants);
        }
    }
}
