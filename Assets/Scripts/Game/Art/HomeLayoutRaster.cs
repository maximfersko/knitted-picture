#nullable enable
using System;
namespace KnittedPicture.Game
{
    /// <summary>Размер пялец и положение зон касания на главной.</summary>
    public static class HomeLayoutRaster
    {
        public const float Margin = 16f;
        public const float PlayHeight = 54f;
        public const float WorkTop = 22f;
        public const float PickerGap = 8f;
        public const float PickerHeight = PickerGap + 44f;
        public const float FilmTileWidth = 60f;
        public const float FilmTileHeight = 68f;
        public const float FilmGap = 10f;
        public const float FilmHeight = FilmTileHeight + 10f;
        public const float SwipeHintHeight = 20f;
        public const float WorkTitleHeight = 44f;
        public const float ArrowSize = 44f;
        public const float TodayHeaderHeight = 34f;
        public const float EventHeight = 66f;

        /// <summary>Верх секции событий после блока выбора уровня.</summary>
        public static float TodayTop(float playTop) => playTop + PlayHeight + PickerHeight + 12f;

        /// <summary>Диаметр пялец по доступной ширине и высоте области над вкладками.</summary>
        public static float WorkHoop(float width, float viewportHeight, bool neighbors = false)
        {
            var widthLimit = neighbors ? (width - 2f * (Margin + ArrowSize + 16f)) / 1.12f : width - 72f;
            var room = viewportHeight - WorkText(0f, neighbors).Play - PlayHeight - PickerHeight - 4f;
            var roomWithEvents = viewportHeight - TodayTop(WorkText(0f, neighbors).Play) - TodayHeaderHeight - EventHeight - 4f;
            if (roomWithEvents >= 130f)
            {
                room = roomWithEvents;
            }

            return Math.Max(100f, Math.Min(room, Math.Min(270f, widthLimit)));
        }

        /// <summary>Ход пялец между стрелками с зазором до обеих зон касания.</summary>
        public static float WorkTravel(float width, float hoop) =>
            Math.Max(0f, Math.Min(32f, width / 2f - Margin - ArrowSize - hoop * 0.56f - 4f));

        /// <summary>Положение подписи, названия и кнопки под пяльцами.</summary>
        public static (float Caption, float Title, float Play) WorkText(float hoop, bool neighbors = false)
        {
            var caption = WorkTop + hoop + 12f + (neighbors ? SwipeHintHeight : 0f);
            var title = caption + 28f;
            return (caption, title, title + WorkTitleHeight + 7f + (neighbors ? FilmHeight : 0f));
        }

        /// <summary>События делят одну строку поровну, сохраняя боковые поля экрана.</summary>
        public static float EventWidth(float width, int count) => Math.Min(144f, (width - 2f * Margin) / count);
        public static float EventCenter(float width, int count, int index)
        {
            var step = EventWidth(width, count);
            return width / 2f + (index - (count - 1) / 2f) * step;
        }
    }
}
