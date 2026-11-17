using KnittedPicture.Game;
using Xunit;
namespace KnittedPicture.Core.Tests
{
    public class HomeLayoutTests
    {
        [Theory]
        [InlineData(320, 640)] [InlineData(390, 844)] [InlineData(540, 1000)]
        public void Win_reward_fits_above_continue_using_measured_height(float width, float height)
        {
            const float cardHeight = 96f;
            var compact = height < 760f;
            var top = compact ? 52f : 64f;
            var hoop = WinLayoutRaster.Hoop(width, height, cardHeight, compact, 0f);
            var rewardBottom = WinLayoutRaster.StarsTop(top, hoop) + 48f + 40f +
                WinLayoutRaster.HintHeight(height, cardHeight, compact, 0f) + cardHeight;
            var continueTop = height - 24f - 44f - 6f - 70f;
            Assert.True(rewardBottom <= continueTop - 12f + 0.001f);
            Assert.True(hoop > 1f);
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
