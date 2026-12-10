using KnittedPicture.Game;
using Xunit;
namespace KnittedPicture.Core.Tests
{
    public class HomeLayoutTests
    {
        [Theory]
        [InlineData(320, 436)] [InlineData(320, 568)] [InlineData(320, 640)] [InlineData(390, 844)] [InlineData(540, 1000)]
        public void Win_reward_fits_above_continue_using_measured_height(float width, float height)
        {
            foreach (var status in new[] { false, true })
            {
                var layout = WinLayoutRaster.Result(width, height, status);
                var rewardBottom = layout.Reward + layout.RewardH;
                if (layout.Status >= 0f) { rewardBottom += WinLayoutRaster.StatusHeight; }
                Assert.True(rewardBottom <= layout.Next - 12f + 0.001f);
                Assert.True(layout.Title >= 54f);
                Assert.True(layout.Hoop >= 100f);
                Assert.True(layout.Hoop * 1.12f <= width - 40f + 0.001f);
                Assert.True(layout.HoopTop - layout.Hoop * 0.12f >= layout.Title + layout.TitleH + (height < 568f ? 4f : 8f) - 0.001f);
                Assert.True(layout.Stars >= layout.HoopTop + layout.Hoop * 1.05f);
                Assert.True(layout.Hint >= layout.Stars + WinLayoutRaster.StarsHeight);
                Assert.True(layout.Next + 70f <= height - 62f + 0.001f);
            }
        }

        [Theory]
        [InlineData(320, 436)]
        [InlineData(320, 500)]
        [InlineData(320, 568)]
        [InlineData(390, 844)]
        [InlineData(540, 1000)]
        public void Victory_notice_never_overlaps_status_or_next(float width, float height)
        {
            foreach (var status in new[] { false, true })
            {
                var layout = WinLayoutRaster.Result(width, height, status, notice: true);
                var afterReward = layout.Reward + layout.RewardH;
                if (height < 500f)
                {
                    Assert.True(layout.Notice < 0f);
                }
                else
                {
                    Assert.Equal(afterReward, layout.Notice, 3);
                    afterReward += WinLayoutRaster.NoticeHeight;
                }

                if (layout.Status >= 0f)
                {
                    Assert.Equal(afterReward, layout.Status, 3);
                    afterReward += WinLayoutRaster.StatusHeight;
                }

                Assert.True(afterReward <= layout.Next - 12f + 0.001f);
                Assert.True(layout.Hoop >= 100f);
                Assert.True(layout.Title + layout.TitleH <= layout.HoopTop);
            }
        }

        [Theory]
        [InlineData(320, 436)]
        [InlineData(320, 560)]
        [InlineData(390, 640)]
        [InlineData(540, 830)]
        public void Workshop_keeps_continue_and_catalog_above_fold(float width, float viewportHeight)
        {
            var heroWidth = HomeLayoutRaster.HeroWidth(width);
            var heroHeight = HomeLayoutRaster.HeroHeight(width, viewportHeight);
            var layout = HomeLayoutRaster.WorkText(heroHeight);

            Assert.True(heroWidth <= width - 2f * HomeLayoutRaster.Margin);
            Assert.True(heroHeight >= 96f);
            Assert.True(layout.Title > HomeLayoutRaster.WorkTop + heroHeight);
            Assert.Equal(layout.Title + HomeLayoutRaster.WorkTitleHeight, layout.Caption);
            Assert.True(layout.Play + HomeLayoutRaster.PlayHeight + HomeLayoutRaster.PickerHeight <= viewportHeight);
            Assert.True(HomeLayoutRaster.EventsTop(layout.Play) > layout.Play + HomeLayoutRaster.PlayHeight + HomeLayoutRaster.PickerHeight);
        }

        [Theory]
        [InlineData(320)]
        [InlineData(390)]
        [InlineData(540)]
        public void Workshop_event_cards_fit_with_a_gap(float width)
        {
            var card = HomeLayoutRaster.EventWidth(width);
            var right = width - HomeLayoutRaster.Margin - card;
            Assert.True(card >= 44f);
            Assert.True(HomeLayoutRaster.EventHeight >= 44f);
            Assert.Equal(HomeLayoutRaster.EventGap, right - (HomeLayoutRaster.Margin + card), 3);
            Assert.Equal(width - HomeLayoutRaster.Margin, right + card, 3);
        }

        [Theory]
        [InlineData(0.35f)]
        [InlineData(1f)]
        [InlineData(3.2f)]
        public void Workshop_art_preserves_aspect_inside_the_canvas(float aspect)
        {
            var art = HomeLayoutRaster.PictureSize(350f, 260f, aspect);
            Assert.Equal(aspect, art.Width / art.Height, 4);
            Assert.InRange(art.Width, 0f, 350f * 0.72f + 0.001f);
            Assert.InRange(art.Height, 0f, 260f * 0.68f + 0.001f);
        }
    }
}
