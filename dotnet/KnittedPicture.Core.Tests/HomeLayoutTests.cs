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
        [InlineData(390, 680)]
        [InlineData(540, 830)]
        public void Level_controls_are_visible_above_scroll_fold(float width, float viewportHeight)
        {
            foreach (var neighbors in new[] { false, true })
            {
                var hoop = HomeLayoutRaster.WorkHoop(width, viewportHeight, neighbors);
                var positions = HomeLayoutRaster.WorkText(hoop, neighbors);
                var reserved = HomeLayoutRaster.Margin + (neighbors ? HomeLayoutRaster.ArrowSize : 0f);
                Assert.True((width - hoop * 1.12f) / 2f >= reserved);
                Assert.True(positions.Play + HomeLayoutRaster.PlayHeight + HomeLayoutRaster.PickerHeight <= viewportHeight);
                if (neighbors)
                {
                    Assert.True(hoop * 0.56f + HomeLayoutRaster.WorkTravel(width, hoop) <= width / 2f - reserved);
                    Assert.True(positions.Play - HomeLayoutRaster.FilmHeight >= positions.Title + HomeLayoutRaster.WorkTitleHeight + 6f);
                    Assert.True(3f * HomeLayoutRaster.FilmTileWidth + 2f * HomeLayoutRaster.FilmGap <= width - 2f * HomeLayoutRaster.Margin);
                    Assert.True(HomeLayoutRaster.FilmHeight - HomeLayoutRaster.FilmTileHeight >= 8f);
                    var withoutNeighbors = HomeLayoutRaster.WorkText(hoop);
                    Assert.Equal(withoutNeighbors.Caption + HomeLayoutRaster.SwipeHintHeight, positions.Caption);
                }
            }
        }

        [Theory]
        [InlineData(390, 640, false)]
        [InlineData(390, 640, true)]
        [InlineData(540, 830, true)]
        public void Event_cards_fit_above_fold_on_typical_screens(float width, float viewportHeight, bool neighbors)
        {
            var hoop = HomeLayoutRaster.WorkHoop(width, viewportHeight, neighbors);
            var work = HomeLayoutRaster.WorkText(hoop, neighbors);
            var cardBottom = HomeLayoutRaster.TodayTop(work.Play) + HomeLayoutRaster.TodayHeaderHeight + HomeLayoutRaster.EventHeight;
            Assert.True(HomeLayoutRaster.EventHeight >= 44f);
            Assert.True(cardBottom <= viewportHeight);
        }

        [Theory]
        [InlineData(320, 2)] [InlineData(320, 3)]
        [InlineData(390, 2)] [InlineData(390, 3)]
        [InlineData(540, 2)] [InlineData(540, 3)]
        public void Event_hit_areas_fit_and_do_not_overlap(float width, int count)
        {
            var size = HomeLayoutRaster.EventWidth(width, count);
            Assert.True(size >= 44f);
            for (var i = 0; i < count; i++)
            {
                var x = HomeLayoutRaster.EventCenter(width, count, i);
                Assert.InRange(x - size / 2f, HomeLayoutRaster.Margin - 0.001f, width);
                Assert.InRange(x + size / 2f, 0f, width - HomeLayoutRaster.Margin + 0.001f);
                if (i > 0)
                {
                    Assert.True(x - size / 2f >= HomeLayoutRaster.EventCenter(width, count, i - 1) + size / 2f - 0.001f);
                }
            }
        }
    }
}
