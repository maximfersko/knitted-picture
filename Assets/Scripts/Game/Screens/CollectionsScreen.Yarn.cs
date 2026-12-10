#nullable enable

using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    public sealed partial class CollectionsScreen
    {
        /// <summary>Моток на спицах, книга находок и тематические наборы пряжи.</summary>
        private float BuildYarn(RectTransform content)
        {
            var progress = App.Progress;
            var width = W - 40f;
            const float heroY = 8f;
            const float heroH = 128f;
            BuildYarnHero(content, heroY, width, heroH);
            var y = heroY + heroH + 8f;

            // В книге считаются и мотки, и рамки. Строка целиком открывает находки.
            const float bookH = 52f;
            var found = progress.YarnKinds;
            foreach (var frame in AlbumFrames.All)
            {
                found += progress.FrameOwned(frame.Id) ? 1 : 0;
            }

            var book = Ui.Place(Ui.Node(content, "Finds"), 20f, y, width, bookH);
            Ui.Stretch(Ui.Image(book, "Hit", null, Color.clear, true).rectTransform);
            MenuStyle.Rule(book, 0, 0, width);
            Ui.PlaceCenter(Ui.Image(book, "Book", Art2.AlbumBook, Color.white).rectTransform, 20, bookH / 2f, 30, 30);
            Ui.Fit(Ui.Label(book, L.T("Книга находок"), 16, MenuStyle.Ink, 42, 0, width - 142f, bookH, true, TextAnchor.MiddleLeft), 13);
            Ui.Fit(Ui.Label(book, L.F("{0} из {1}", found, YarnCatalog.Count + AlbumFrames.All.Length), 13, MenuStyle.Quiet,
                width - 90, 0, 64, bookH, false, TextAnchor.MiddleRight), 11);
            Ui.IconImage(book, Icon.Back, MenuStyle.Accent, width - 10f, bookH / 2f, 15).rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
            book.gameObject.AddComponent<Tap>().OnClick(() => App.ShowPopup(new FindsPopup(App)));
            y += bookH + 18f;

            const int specialSetId = 2;
            const float shortcutH = 46f;
            const float gap = 10f;
            var specialY = -1f;
            var claimY = -1f;
            var hasClaim = System.Array.Exists(YarnCatalog.Sets, progress.CanClaimSet);
            var shortcutW = hasClaim ? (width - gap) / 2f : width;
            Ui.TextButton(content, L.T("Особая пряжа"), 20f, y, shortcutW, shortcutH, MenuStyle.Accent, 14)
                .OnClick(() => JumpToYarnSet(content, specialY));
            if (hasClaim)
            {
                Ui.TextButton(content, L.T("Награда готова"), 20f + shortcutW + gap, y, shortcutW, shortcutH,
                    MenuStyle.Accent, 14).OnClick(() => JumpToYarnSet(content, claimY));
            }

            y += shortcutH + 12f;
            const int columns = 2;
            const float cellH = 118f;
            const float cellsY = 60f;
            var cellW = (width - gap) / columns;
            foreach (var set in YarnCatalog.Sets)
            {
                var owned = 0;
                for (var i = set.First; i < set.First + set.Count; i++)
                {
                    owned += progress.HasYarn(i) ? 1 : 0;
                }

                var rows = (set.Count + columns - 1) / columns;
                var stripY = cellsY + rows * (cellH + gap);
                var cardH = stripY + 54f;
                var cardY = y;
                if (set.Id == specialSetId) { specialY = cardY; }
                if (claimY < 0f && progress.CanClaimSet(set)) { claimY = cardY + stripY - 48f; }
                var ownedCount = owned;

                void BuildSet()
                {
                    var card = Ui.Place(Ui.Node(content, set.Name), 20, cardY, width, cardH);
                    Header(card, width, set.Name, L.F("{0} из {1} мотков", ownedCount, set.Count),
                        ownedCount == set.Count ? L.T("Собран") : null, "");
                    for (var i = 0; i < set.Count; i++)
                    {
                        var yarn = YarnCatalog.All[set.First + i];
                        var x = (i % columns) * (cellW + gap);
                        var top = cellsY + (i / columns) * (cellH + gap);
                        YarnTile(card, yarn, x, top, cellW, cellH);
                    }

                    var booster = BoosterInfo.Name(set.Reward.Booster!.Value).ToLower();
                    RewardStrip.Build(card, 0, stripY, width,
                        L.F("За весь набор: {0} {3} и {1} ×{2}", set.Reward.Coins, booster, set.Reward.BoosterCount, YarnCatalog.CoinsWord(set.Reward.Coins)),
                        (float)ownedCount / set.Count, progress.CanClaimSet(set), progress.IsSetClaimed(set), L.T("Набор собран!"),
                        () => Claim(progress.ClaimSet(set, App.Random), L.F("Набор «{0}»", set.Name), Icon.Gift, CollectionsTab.Yarn));
                }

                if (cardY > H)
                {
                    Defer(BuildSet);
                }
                else
                {
                    BuildSet();
                }

                y += cardH + 18f;
            }

            return y;
        }

        private static void JumpToYarnSet(RectTransform content, float offset)
        {
            if (offset < 0f || !content.parent.TryGetComponent<UnityEngine.UI.ScrollRect>(out var scroll)) { return; }
            var viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            var distance = content.rect.height - viewport.rect.height;
            if (distance <= 0f) { return; }
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(offset / distance);
        }

        /// <summary>На витрине один крупный моток. У пустой коллекции вместо него корзинка.</summary>
        private void BuildYarnHero(RectTransform content, float y, float width, float height)
        {
            var progress = App.Progress;
            var active = progress.ActiveYarn;
            var hero = Ui.Card(content, "Basket", 20, y, width, height, 14, MenuStyle.Paper, MenuStyle.Line, 2f);
            const float artW = 104f;
            const float textX = 112f;
            if (active >= 0)
            {
                var item = YarnCatalog.All[active];
                var swatch = Ui.Place(Ui.Node(hero, "Active"), 4, 5, artW, height - 10f);
                Ui.Stretch(Ui.Image(swatch, "Hit", null, Color.clear, true).rectTransform);
                var shadow = Ui.Image(swatch, "YarnShadow", Art.Glow, Palette.WithAlpha(MenuStyle.Ink, 0.19f));
                Ui.PlaceCenter(shadow.rectTransform, artW / 2f, 92f, 88f, 22f);
                YarnView.Create(swatch, item, artW / 2f, (height - 10f) / 2f, 90f, true, animate: false);
                swatch.gameObject.AddComponent<Tap>().OnClick(() => OpenYarn(active));
                Ui.Fit(Ui.Label(hero, L.T("На спицах"), 13, MenuStyle.Accent, textX, 9f, width - textX - 48f, 22f,
                    false, TextAnchor.MiddleLeft), 11);
                Ui.Fit(Ui.Label(hero, item.Name, 18, MenuStyle.Ink, textX, 30f, width - textX - 48f, 27f,
                    true, TextAnchor.MiddleLeft), 12);
            }
            else
            {
                const float basketW = 88f;
                const float basketH = basketW * 96f / 120f;
                if (ItemIcons.TryGet(ItemIcon.Basket, out var basket))
                {
                    Ui.PlaceCenter(Ui.Image(hero, "Basket", basket, Color.white).rectTransform, 56, height / 2f, basketW, basketH);
                }
                else
                {
                    Ui.PlaceCenter(Ui.Image(hero, "BasketBack", Art2.BasketBack, Color.white).rectTransform, 56, height / 2f, basketW, basketH);
                    Ui.PlaceCenter(Ui.Image(hero, "BasketFront", Art2.BasketFront, Color.white).rectTransform, 56, height / 2f, basketW, basketH);
                }
                Ui.Fit(Ui.Label(hero, L.T("Корзинка пряжи"), 19, MenuStyle.Ink, textX, 14, width - textX - 48f, 42f,
                    true, TextAnchor.MiddleLeft), 13);
            }

            var description = !progress.PerksOpen
                ? L.F("Бонусы пряжи откроются на уровне {0}", YarnCatalog.PerksFromLevel)
                : active >= 0
                    ? YarnCatalog.PerkText(YarnCatalog.PerkOf(active), progress.ActivePower)
                    : progress.YarnKinds > 0
                        ? L.T("Выбери моток из коллекции")
                        : L.T("На спицах пока ничего: найди первый моток");
            var textW = width - textX - 14f;
            Ui.Fit(Ui.Label(hero, description, 13, MenuStyle.Quiet, textX, 60f, textW, 32f, false, TextAnchor.MiddleLeft), 11);
            Ui.Fit(Ui.Label(hero, L.F("{0} из {1} мотков", progress.YarnKinds, YarnCatalog.Count), 13, MenuStyle.Ink,
                textX, 94, textW, 21f, false, TextAnchor.MiddleLeft), 11);
            Ui.InfoButton(hero, width - 24f, 24f, L.T("Пряжа и её бонусы"),
                L.T("Мотки выпадают за новые картинки, в звёздном сундуке и на 7-й день подарков. ") +
                L.F("С уровня {0} моток на спицах даёт бонус: монеты за картинку или дороже золотые петли. ", YarnCatalog.PerksFromLevel) +
                L.T("Повтор поднимает уровень мотка до 3, потом 5 повторов делают моток золотым (бонус сильнее), а у золотого повтор даёт монеты. Полный набор приносит награду."),
                24f, menu: true);
        }

        /// <summary>Подпись, уровень и метка выбора читаются рядом с самим мотком.</summary>
        private void YarnTile(RectTransform card, YarnInfo yarn, float x, float y, float width, float height)
        {
            var progress = App.Progress;
            var owned = progress.HasYarn(yarn.Id);
            var selected = progress.ActiveYarn == yarn.Id;
            var face = selected ? MenuStyle.Paper : MenuStyle.Surface;
            var cell = Ui.Card(card, "Yarn", x, y, width, height, 12, face, MenuStyle.Line, selected ? 2f : 0f, true);
            if (selected)
            {
                Ui.Outline(cell, 12, MenuStyle.Accent, 1.5f);
                var mark = Ui.Image(cell, "Active", Art.Circle, MenuStyle.Accent);
                Ui.PlaceCenter(mark.rectTransform, 16, 16, 20, 20);
                Ui.IconImage(cell, Icon.Check, Color.white, 16, 16, 12);
            }

            YarnView.Create(cell, yarn, width / 2f, 40, 58, owned, animate: false);
            if (owned)
            {
                Ui.Fit(Ui.Label(cell, L.F("Ур. {0}", progress.YarnLevel(yarn.Id)), 12, MenuStyle.Quiet, width - 64, 5, 54, 22,
                    true, TextAnchor.MiddleRight), 10);
            }

            Ui.Fit(Ui.Label(cell, owned ? yarn.Name : L.T("Моток не найден"), 14, owned ? MenuStyle.Ink : MenuStyle.Quiet,
                7, 72, width - 14, 23f), 11);
            if (selected)
            {
                Ui.Fit(Ui.Label(cell, L.T("На спицах"), 12f, MenuStyle.Accent, 7f, 94f, width - 14f, 18f), 10);
            }
            cell.gameObject.AddComponent<Tap>().OnClick(() => OpenYarn(yarn.Id));
        }

        private void OpenYarn(int id) =>
            App.ShowPopup(new YarnCardPopup(App, id, () => App.ShowCollections(CollectionsTab.Yarn), menu: true, previewSwatch: true));
    }
}
