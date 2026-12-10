#nullable enable

using System;

namespace KnittedPicture.Game
{
    public static class HomeLayoutRaster
    {
        public const float Margin = 16f;
        public const float PlayHeight = 56f;
        public const float WorkTop = 12f;
        public const float PickerGap = 4f;
        public const float PickerHeight = PickerGap + 44f;
        public const float WorkTitleHeight = 40f;
        public const float EventHeight = 140f;
        public const float EventGap = 10f;

        public static float HeroWidth(float width) => Math.Min(460f, width - 2f * Margin);
        public static float HeroHeight(float width, float viewportHeight) =>
            Math.Max(96f, Math.Min(HeroWidth(width) * 584f / 768f,
                viewportHeight - WorkText(0f).Play - PlayHeight - PickerHeight - 8f));

        public static (float Title, float Caption, float Play) WorkText(float heroHeight)
        {
            var title = WorkTop + heroHeight + 4f;
            var caption = title + WorkTitleHeight;
            return (title, caption, caption + 30f);
        }

        public static float EventsTop(float playTop) => playTop + PlayHeight + PickerHeight + 12f;

        public static float EventWidth(float width) => (width - 2f * Margin - EventGap) / 2f;

        public static (float Width, float Height) PictureSize(float frameWidth, float frameHeight, float aspect)
        {
            var width = Math.Min(frameWidth * 0.72f, frameHeight * 0.68f * aspect);
            return (width, width / aspect);
        }
    }
}
