#nullable enable
using System;
namespace KnittedPicture.Game
{
    /// <summary>Общий вертикальный бюджет пялец и звёзд для игры и нативного превью.</summary>
    public static class WinLayoutRaster
    {
        public const float RewardHeight = 64f;
        public const float StarsHeight = 36f;
        public const float ResultHintHeight = 40f;
        public const float TitleHeight = 34f;
        public const float StatusHeight = 44f;
        public const float NoticeHeight = 34f;

        /// <summary>Кнопки закреплены снизу, работа и итог собираются в одну группу над ними.</summary>
        public static (float Title, float HoopTop, float Hoop, float Stars, float Hint, float Reward, float Status, float Next,
            float TitleH, float HintH, float RewardH, float Notice) Result(
            float width, float height, bool status, bool notice = false)
        {
            var next = height - 132f;
            var statusHeight = status && height >= 700f ? StatusHeight : 0f;
            var noticeHeight = notice && height >= 500f ? NoticeHeight : 0f;
            var extra = statusHeight + noticeHeight;
            var shortScreen = height < 568f;
            var titleHeight = shortScreen ? 24f : TitleHeight;
            var hintHeight = shortScreen ? 0f : ResultHintHeight;
            var rewardHeight = shortScreen ? 52f : RewardHeight;
            var gap = shortScreen ? 4f : 8f;
            var top = shortScreen ? 54f : 60f;
            var fixedHeight = titleHeight + gap * 2f + StarsHeight + hintHeight + rewardHeight;
            var room = next - 12f - top;
            var hoop = Math.Max(1f, Math.Min((width - 40f) / 1.12f, (room - fixedHeight - extra) / 1.18f));
            var groupHeight = fixedHeight + extra + hoop * 1.18f;
            var title = top + Math.Max(0f, (room - groupHeight) / 2f);
            var hoopTop = title + titleHeight + gap + hoop * 0.12f;
            var stars = hoopTop + hoop * 1.06f + gap;
            var hint = stars + StarsHeight;
            var reward = hint + hintHeight;
            var afterReward = reward + rewardHeight;
            var noticeY = noticeHeight > 0f ? afterReward : -1f;
            var statusY = statusHeight > 0f ? afterReward + noticeHeight : -1f;
            return (title, hoopTop, hoop, stars, hint, reward, statusY, next, titleHeight, hintHeight, rewardHeight, noticeY);
        }

        public static float HintHeight(float height, float cardHeight, bool compact, float bottomSpace = 72f)
        {
            var top = compact ? 52f : 64f;
            var available = height - 144f - 12f - top - 20f - 48f - 40f - 30f - cardHeight - bottomSpace;
            return available < 46f ? 14f : 30f;
        }
        public static float Hoop(float width, float height, float cardHeight, bool compact, float bottomSpace = 72f)
        {
            var hoopY = compact ? 52f : 64f;
            var card = cardHeight + bottomSpace;
            var nextTop = height - 24f - 44f - 6f - 70f;
            var room = (nextTop - 12f - hoopY - 20f - 48f - 40f - HintHeight(height, cardHeight, compact, bottomSpace) - card) / 1.15f;
            return Math.Max(1f, Math.Min(room, Math.Min((width - 40f) / 1.18f, compact ? 196f : 240f)));
        }
        public static float StarsTop(float hoopY, float hoop) => hoopY + hoop * 1.15f + 20f;
    }
}
