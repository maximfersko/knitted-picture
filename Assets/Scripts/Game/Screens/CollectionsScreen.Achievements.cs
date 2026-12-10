#nullable enable

using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    public sealed partial class CollectionsScreen
    {
        // ---------- Достижения ----------

        /// <summary>Готовые к получению достижения выше, затем текущий прогресс и полученные медали.</summary>
        private float BuildAchievements(RectTransform content)
        {
            var progress = App.Progress;
            var y = 4f;
            var sections = new[]
            {
                (L.T("Можно забрать"), 0),
                (L.T("В процессе"), 1),
                (L.T("Получено"), 2),
            };
            foreach (var (title, rank) in sections)
            {
                var items = new System.Collections.Generic.List<AchievementInfo>();
                foreach (var a in Achievements.All)
                {
                    if (Rank(a) == rank)
                    {
                        items.Add(a);
                    }
                }

                if (items.Count == 0)
                {
                    continue;
                }

                Ui.Label(content, $"{title} · {items.Count}", 17, MenuStyle.Ink, 20, y, W - 40, 28, true, TextAnchor.MiddleLeft);
                y += 32f;
                foreach (var a in items)
                {
                    // Строки ниже первого экрана — в следующих кадрах; высота строки известна заранее.
                    var rowY = y;
                    var item = a;
                    if (rowY > H)
                    {
                        Defer(() => AchievementRow(content, item, rowY));
                        y = rowY + AchievementRowH;
                    }
                    else
                    {
                        y = AchievementRow(content, item, rowY);
                    }
                }

                y += 18f;
            }

            return y;

            int Rank(AchievementInfo a) => progress.CanClaimAchievement(a) ? 0 : progress.IsAchievementClaimed(a) ? 2 : 1;
        }

        private const float AchievementRowH = 110f;

        /// <summary>Медаль, описание и отдельная нижняя строка статуса или действия.</summary>
        private float AchievementRow(RectTransform content, AchievementInfo achievement, float y)
        {
            const float h = AchievementRowH;
            const float medal = 50f;
            const float medalX = 26f;
            const float medalY = 43f;
            const float textX = 63f;
            const float rewardW = 116f;
            var progress = App.Progress;
            var claimed = progress.IsAchievementClaimed(achievement);
            var ready = progress.CanClaimAchievement(achievement);
            var w = W - 40f;
            var replayLevel = achievement.Id == Achievements.FirstPicture.Id ? progress.FirstCompletedLevel : 0;
            var hasReplay = (ready || claimed) && replayLevel > 0 && App.Levels.Has(replayLevel);
            var row = Ui.Place(Ui.Node(content, "Achievement"), 20, y, w, h);
            MenuStyle.Rule(row, 0, 0, w);
            var icon = Ui.Image(row, "Trophy", Art2.Medal(Art2.BadgeOf(achievement), ready || claimed),
                Palette.WithAlpha(Color.white, ready || claimed ? 1f : 0.82f));
            Ui.PlaceCenter(icon.rectTransform, medalX, medalY, medal, medal);
            if (achievement.Rarity != Rarity.Common)
            {
                var gem = Ui.Image(row, "RarityGem", Art2.Gem(achievement.Rarity), Color.white);
                Ui.PlaceCenter(gem.rectTransform, 11, medalY - 14f, 16, 16);
            }

            var textW = w - textX;
            Ui.Fit(Ui.Label(row, achievement.Title, 16, MenuStyle.Ink, textX, 8, textW, 24,
                true, TextAnchor.MiddleLeft), 12);
            Ui.Fit(Ui.Label(row, achievement.Description, 13, MenuStyle.Quiet, textX, 33, textW, 30,
                false, TextAnchor.UpperLeft), 11);
            if (hasReplay)
            {
                var replayWidth = Mathf.Min(108f, w - textX - 120f);
                var play = Ui.TextButton(row, L.T("Смотреть"), textX, 64f, replayWidth, 44f, MenuStyle.Accent, 13f);
                play.OnClick(() => App.ShowPopup(new KnitReplayPopup(App, App.Levels.Get(replayLevel), menu: true)));
            }

            if (ready)
            {
                const float claimW = 112f;
                var claimButton = Ui.Button(row, L.T("Забрать"), w - claimW, 64, claimW, 44,
                    MenuStyle.Accent, MenuStyle.AccentShadow, Color.white, 15);
                claimButton.OnClick(() => Claim(progress.ClaimAchievement(achievement, App.Random), achievement.Title,
                    Icon.Trophy, CollectionsTab.Achievements, Art2.Medal(Art2.BadgeOf(achievement), true)));
            }
            else if (claimed)
            {
                var claimX = hasReplay ? w - 112f : textX;
                Ui.IconImage(row, Icon.Check, MenuStyle.Accent, claimX + 8f, 81, 16);
                Ui.Fit(Ui.Label(row, L.T("Получено"), 13, MenuStyle.Accent, claimX + 23, 68, w - claimX - 23, 26,
                    true, TextAnchor.MiddleLeft), 11);
            }
            else
            {
                var value = progress.AchievementValue(achievement);
                var progressW = textW - rewardW - 8f;
                Ui.Fit(Ui.Label(row, $"{value}/{achievement.Target}", 13, MenuStyle.Quiet, textX, 63, progressW, 20,
                    true, TextAnchor.MiddleLeft), 11);
                Ui.ProgressBar(row, textX, 88, progressW, 5, (float)value / achievement.Target, MenuStyle.Accent);
                RewardInline(row, achievement.Reward, w - 2f, 81);
            }

            return y + h;
        }

        /// <summary>
        /// Награда в строке достижения — колонками: плашка монет одной ширины всегда на одном месте,
        /// справа от неё — место под значок бустера (пустое, если бустера нет). Так монеты стоят ровно в ряд.
        /// </summary>
        private static void RewardInline(RectTransform parent, Reward reward, float rightEdge, float cy)
        {
            const float boosterColumn = 32f;
            const float chipW = 78f;
            if (reward.Booster != null)
            {
                var badge = Ui.Image(parent, "Booster", Art.Circle, MenuStyle.Surface);
                Ui.PlaceCenter(badge.rectTransform, rightEdge - 12, cy, 28, 28);
                var art = Ui.Image(parent, "BoosterArt", Art2.Booster(reward.Booster.Value), Color.white);
                Ui.PlaceCenter(art.rectTransform, rightEdge - 12, cy, 24, 24);
            }

            if (reward.Coins > 0)
            {
                var chip = Ui.Box(parent, "Coins", 12, MenuStyle.Paper).rectTransform;
                Ui.PlaceCenter(chip, rightEdge - boosterColumn - chipW / 2f, cy, chipW, 24);
                Ui.Label(chip, "+" + reward.Coins, 14, MenuStyle.Ink, 6, 0, chipW - 36, 24, true, TextAnchor.MiddleRight);
                Ui.Coin(chip, chipW - 16, 12, 17);
            }
        }
    }
}
