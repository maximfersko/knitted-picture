#nullable enable

using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    /// <summary>
    /// Карточка мотка: как выглядит, откуда (набор, редкость), и главное — характеристика:
    /// какой бонус даёт моток на спицах, его уровень (растёт от повторов) и что будет на следующем.
    /// Ненайденный моток показывает набор, редкость и бонус — понятно, за чем охотиться.
    /// </summary>
    public sealed class YarnCardPopup : Popup
    {
        public YarnCardPopup(App app, int yarnId, System.Action changed, bool menu = false, bool previewSwatch = false)
            : base(app, menu: menu)
        {
            var progress = app.Progress;
            var yarn = YarnCatalog.All[yarnId];
            var owned = progress.HasYarn(yarnId);
            var level = progress.YarnLevel(yarnId);
            var active = progress.ActiveYarn == yarnId;
            var perk = YarnCatalog.PerkOf(yarnId);
            var set = YarnCatalog.SetOf(yarnId);
            var rarityColor = YarnView.RarityColor(yarn.Rarity);

            // Моток на пушистой подложке цвета редкости: край рваный, как ворс, а не ровный круг.
            const float ball = 92f;
            var cy = Cursor + ball / 2f + 4f;
            var back = Ui.Image(Card, "Back", Art.FluffDisc, RarityStyle.Back(yarn.Rarity));
            Ui.PlaceCenter(back.rectTransform, CardWidth / 2f, cy, (ball + 28f) * 1.3f, (ball + 28f) * 1.3f);
            if (owned)
            {
                YarnView.Aura(Card, yarn.Rarity, CardWidth / 2f, cy, ball, lite: IsMenu);
            }

            if (active)
            {
                // Моток «на спицах» — так и показан: две спицы воткнуты в клубок крест-накрест (как на главной),
                // бусины сверху. Знак из самого мира игры вместо плашки поверх картинки.
                foreach (var angle in new[] { -140f, 140f })
                {
                    var needle = Ui.Image(Card, "Needle", Art.KnittingNeedle, Color.white);
                    Ui.PlaceCenter(needle.rectTransform, CardWidth / 2f, cy - ball * 0.04f, ball * 0.12f, ball * 1.42f);
                    needle.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
                    if (!IsMenu)
                    {
                        Tweens.Scale(needle.rectTransform, 0.6f, 1f, 0.35f, Ease.OutBack);
                    }
                }
            }

            var skein = YarnView.Create(Card, yarn, CardWidth / 2f, cy, ball, owned, animate: !IsMenu);
            if (!IsMenu)
            {
                Tweens.Scale(skein, 0.6f, 1f, 0.35f, Ease.OutBack);
            }

            // Под мотком — воздух до названия; у мотка на спицах ещё тихая подпись об этом.
            Space(ball + 34f);
            if (active)
            {
                var onNeedles = AddText(L.T("Сейчас на спицах"), 13, 1);
                onNeedles.color = Palette.PrimaryShadow;
                onNeedles.fontStyle = FontStyle.Bold;
            }

            Ui.Fit(AddTitle(owned ? yarn.Name : L.T("Ещё не найдена"), 22), 15);
            var sub = AddText(L.F("Набор «{0}» · {1}", set.Name, YarnCatalog.RarityName(yarn.Rarity)), 13, 1);
            sub.color = rarityColor;
            if (owned)
            {
                AddText(yarn.Description, 14, 1);
                if (previewSwatch)
                {
                    var activeId = progress.ActiveYarn;
                    var compare = activeId >= 0 && !active && progress.HasYarn(activeId) ? YarnCatalog.All[activeId] : null;
                    BuildSwatch(yarn, compare);
                }
            }

            // Раздел «Бонус»: что делает моток — одним понятным предложением — и работает ли он сейчас.
            var open = progress.PerksOpen;
            var power = YarnCatalog.Power(yarnId, owned ? level : 1);
            var (status, statusBack, statusInk) = !owned ? (L.T("не найден"), Palette.Track, Palette.Ink3)
                : !open ? (L.F("с ур. {0}", YarnCatalog.PerksFromLevel), Palette.Track, Palette.Ink3)
                : active ? (L.T("работает"), Palette.Primary, Color.white)
                : (L.T("не на спицах"), Palette.Track, Palette.Ink2);

            var working = owned && open && active;
            BeginSection(L.T("Бонус"), active && open);
            var iconBack = Ui.Image(_box!, "IconBack", Art.Circle, PerkSoft(perk));
            Ui.PlaceCenter(iconBack.rectTransform, 30, _boxY + 14f, 32, 32);
            PerkIcon(_box!, perk, 30, _boxY + 14f, 18);
            // Статус справа — плашка по ширине текста; название бонуса занимает остаток строки с зазором 10,
            // а если не влезает — ужимается, но на плашку не заходит.
            var statusText = Ui.Label(_box!, status, 11, statusInk, true, TextAnchor.MiddleCenter);
            statusText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var pillW = Mathf.Min(Mathf.Ceil(statusText.preferredWidth) + 22f, Inner * 0.42f);
            var pill = Ui.Box(_box!, "Status", 11, statusBack).rectTransform;
            Ui.Place(pill, Inner - 14 - pillW, _boxY + 3f, pillW, 22);
            statusText.rectTransform.SetParent(pill, false);
            statusText.horizontalOverflow = HorizontalWrapMode.Wrap;
            Ui.Fit(statusText, 8);
            Ui.Place(statusText.rectTransform, 6, 0, pillW - 12, 22);
            var titleW = Inner - 14 - pillW - 10f - 54f;
            Ui.Fit(Ui.Label(_box!, YarnCatalog.PerkTitle(perk), 16, Palette.Ink, 54, _boxY, titleW, 28, true, TextAnchor.MiddleLeft), 11);
            _boxY += 36f;
            SectionText(YarnCatalog.PerkSentence(perk, power), 14, working ? Palette.Ink : Palette.Ink2, true);
            EndSection();
            if (!owned)
            {
                AddMenuPrimary(L.T("Как получить"), 44).OnClick(() =>
                {
                    if (IsOpen && !progress.HasYarn(yarnId))
                    {
                        app.ShowPopup(new InfoPopup(app, L.T("Как получить"), YarnSource(yarn), menu: true));
                    }
                });
            }

            // Раздел «Уровень мотка»: сколько собрано, как поднять и что даст следующий уровень.
            if (owned)
            {
                BeginSection("", false);
                Ui.Label(_box!, L.F("Уровень {0} из {1}", level, YarnCatalog.MaxLevel), 14, Palette.Ink, 14, _boxY,
                    IsMenu ? Inner - 28f : 140f, 22, true, TextAnchor.MiddleLeft);
                const float segW = 34f;
                var levelSegmentsY = _boxY + (IsMenu ? 25f : 7f);
                for (var i = 0; i < YarnCatalog.MaxLevel; i++)
                {
                    var seg = Ui.Box(_box!, "Level", 4, i < level ? Palette.Primary : Palette.Inactive).rectTransform;
                    var x = IsMenu ? 14f + i * (segW + 4f) : Inner - 10f - (YarnCatalog.MaxLevel - i) * (segW + 4f);
                    Ui.Place(seg, x, levelSegmentsY, segW, 8);
                }

                _boxY += IsMenu ? 41f : 28f;

                // На максимальном уровне — путь к золотой версии: пять золотых делений.
                var golden = progress.IsGolden(yarnId);
                if (level >= YarnCatalog.MaxLevel)
                {
                    var gold = progress.GoldProgress(yarnId);
                    Ui.Label(_box!, golden ? L.T("Золотая версия") : L.F("К золоту {0} из {1}", gold, YarnCatalog.GoldenAfter), 13,
                        golden ? Palette.CoinInk : Palette.Ink2, 14, _boxY, IsMenu ? Inner - 28f : 160f, 20, true, TextAnchor.MiddleLeft);
                    const float goldW = 18f;
                    var goldSegmentsY = _boxY + (IsMenu ? 23f : 6f);
                    for (var i = 0; i < YarnCatalog.GoldenAfter; i++)
                    {
                        var seg = Ui.Box(_box!, "Gold", 4, i < gold ? Palette.Coin : Palette.Inactive).rectTransform;
                        var x = IsMenu ? 14f + i * (goldW + 4f) : Inner - 10f - (YarnCatalog.GoldenAfter - i) * (goldW + 4f);
                        Ui.Place(seg, x, goldSegmentsY, goldW, 8);
                    }

                    _boxY += IsMenu ? 39f : 26f;
                }

                var next = level < YarnCatalog.MaxLevel
                    ? L.F("Ещё такой моток: {0}", YarnCatalog.PerkShort(perk, YarnCatalog.Power(yarnId, level + 1)))
                    : golden
                        ? L.F("Золотой моток: бонус сильнее на 1. Повтор: +{0} {1}", YarnCatalog.DuplicateCoins(yarn.Rarity), YarnCatalog.CoinsWord(YarnCatalog.DuplicateCoins(yarn.Rarity)))
                        : L.F("Повторы копят к золотой версии: особый вид и бонус сильнее на 1 (ещё {0})",
                            YarnCatalog.GoldenAfter - progress.GoldProgress(yarnId));
                SectionText(next, 12, Palette.Ink2, false);
                EndSection();
            }

            if (owned && !active && progress.PerksOpen)
            {
                AddPrimary(L.T("Взять на спицы"), 54).OnClick(() =>
                {
                    progress.SetActiveYarn(yarnId);
                    app.Save();
                    Analytics.Event("yarn_equip", ("source", "card"), ("yarn", yarnId), ("perk", perk.ToString()), ("level", progress.YarnLevel(yarnId)));
                    Sfx.Play(Sound.Unlock, 0.7f);
                    Closed = changed;
                    Close();
                    app.Toast(L.F("«{0}» на спицах: {1}", yarn.Name, YarnCatalog.PerkText(perk, power)));
                });
            }

            Finish(18);
        }

        private static string YarnSource(YarnInfo yarn)
        {
            if (yarn.Seasonal)
            {
                foreach (SeasonTheme theme in System.Enum.GetValues(typeof(SeasonTheme)))
                {
                    if (Season.Step(Season.Steps - 1, theme).Reward.Yarn == yarn.Id)
                    {
                        return L.F("Моток за ступень {0} события «{1}».", Season.Steps - 1, Season.Name(theme));
                    }
                }

                return L.T("Награда «Вязального сезона» своего времени года.");
            }

            return L.T("Моток может выпасть случайно за новую картинку, из сундука или подарка дня. Конкретный моток не гарантирован.");
        }

        private void BuildSwatch(YarnInfo yarn, YarnInfo? compare)
        {
            const float cell = 17f;
            const int columns = 8;
            const float sampleHeight = 36f;
            var panel = Ui.Card(Card, "YarnSwatch", 24f, Cursor, Inner, compare == null ? 67f : 112f, 12f,
                MenuStyle.Surface, MenuStyle.Line, 1f);
            var heading = Ui.Fit(Ui.Label(panel, "", 12f, MenuStyle.Ink, 8f, 3f, Inner - 16f, 23f), 10);
            var cloth = Ui.Place(Ui.Node(panel, "SwatchRows"), (Inner - columns * cell) / 2f, 26f, columns * cell, sampleHeight);
            var fade = cloth.gameObject.AddComponent<CanvasGroup>();
            var stitches = new UnityEngine.UI.Image[2 * columns];
            for (var i = 0; i < stitches.Length; i++)
            {
                var loop = Ui.Image(cloth, "SwatchStitch", null, Color.white);
                Ui.Place(loop.rectTransform, i % columns * cell, (i / columns) * cell, cell + 0.5f, cell + 0.5f);
                stitches[i] = loop;
            }

            var comparing = false;
            Tap? swap = null;
            if (compare != null)
            {
                swap = Ui.TextButton(panel, "", 6f, 65f, Inner - 12f, 44f, MenuStyle.Accent, 12f);
                swap.gameObject.name = "CompareSwatch";
                Ui.Fit(swap.GetComponentInChildren<UnityEngine.UI.Text>(), 10);
            }

            void Apply(YarnInfo item, bool animate)
            {
                heading.text = L.F("Образец · {0}", item.Name);
                var primary = Palette.Hex(item.Hex);
                var accent = Palette.Hex(item.Hex2);
                for (var i = 0; i < stitches.Length; i++)
                {
                    var x = i % columns;
                    var alternate = (x + i / columns * 2) % 3 == 0;
                    var color = item.Look switch
                    {
                        YarnLook.Melange => alternate ? accent : primary,
                        YarnLook.Sparkle => alternate ? Color.Lerp(primary, accent, 0.7f) : primary,
                        YarnLook.Rainbow => Color.Lerp(primary, accent, x / (columns - 1f)),
                        _ => primary
                    };
                    stitches[i].sprite = FieldCraftArt.Stitch ?? Art2.Textile(0, coarse: true, gloss: false);
                    stitches[i].color = color;
                }

                if (swap != null && compare != null)
                {
                    swap.GetComponentInChildren<UnityEngine.UI.Text>().text =
                        L.F("Сравнить с «{0}»", comparing ? yarn.Name : compare.Name);
                }

                Tweens.Kill(fade);
                fade.alpha = 1f;
                if (animate && !Tweens.Calm)
                {
                    Tweens.Fade(fade, 0.7f, 1f, 0.18f);
                }
            }

            Apply(yarn, false);
            if (swap != null && compare != null)
            {
                swap.OnClick(() =>
                {
                    if (!IsOpen)
                    {
                        return;
                    }

                    comparing = !comparing;
                    Apply(comparing ? compare : yarn, true);
                });
            }

            Space(compare == null ? 77f : 122f);
        }

        private RectTransform? _box;
        private float _boxY;
        private float _boxTop;

        /// <summary>Начать раздел: подпись над плашкой и сама плашка; высота считается по содержимому.</summary>
        private void BeginSection(string caption, bool highlight)
        {
            if (caption.Length > 0)
            {
                var label = Ui.Label(Card, caption.ToUpperInvariant(), 11, Palette.Ink3, 30, Cursor - 6f, Inner - 12, 16, true, TextAnchor.MiddleLeft);
                label.rectTransform.SetAsLastSibling();
                Space(14f);
            }

            _boxTop = Cursor;
            _box = Ui.Box(Card, "Section", 16, highlight ? Palette.PrimarySoft : IsMenu ? MenuStyle.Surface : Palette.Surface).rectTransform;
            Ui.Outline(_box, 16, highlight ? Palette.Primary : IsMenu ? MenuStyle.Line : Palette.Line, highlight ? 2f : 1.5f);
            _boxY = 12f;
        }

        /// <summary>Абзац внутри раздела: высота по тексту, ничего не налезает.</summary>
        private void SectionText(string text, float size, Color color, bool bold)
        {
            var label = Ui.Label(_box!, text, size, color, 14, _boxY, Inner - 28, 10, bold, TextAnchor.UpperLeft);
            label.lineSpacing = 0.95f;
            var h = Mathf.Max(size + 4f, label.preferredHeight);
            label.rectTransform.sizeDelta = new Vector2(Inner - 28, h);
            _boxY += h + 6f;
        }

        private void EndSection()
        {
            var h = _boxY + 6f;
            Ui.Place(_box!, 24, _boxTop, Inner, h);
            Space(h + 16f);
        }

        private static Color PerkSoft(YarnPerk perk) => Palette.CoinSoft;

        /// <summary>Значок бонуса: монета — копилка, звезда — золотые петли.</summary>
        public static void PerkIcon(RectTransform parent, YarnPerk perk, float cx, float cy, float size = 20f)
        {
            if (perk == YarnPerk.Coins)
            {
                Ui.Coin(parent, cx, cy, size);
            }
            else
            {
                Ui.Star(parent, true, Palette.CoinShadow, cx, cy, size);
            }
        }
    }

    /// <summary>
    /// Один раз, когда бонусы пряжи открываются: что такое моток «в работе», что он даёт сейчас
    /// и как бонус растёт. Коротко, с карточкой текущего мотка.
    /// </summary>
    public sealed class YarnPerksIntroPopup : Popup
    {
        public YarnPerksIntroPopup(App app)
            : base(app, menu: true)
        {
            var progress = app.Progress;
            var active = progress.ActiveYarn;
            if (active >= 0)
            {
                var yarn = YarnCatalog.All[active];
                var back = Ui.Image(Card, "Back", Art.Circle, Palette.CoinSoft);
                Ui.PlaceCenter(back.rectTransform, CardWidth / 2f, Cursor + 40f, 84, 84);
                var skein = YarnView.Create(Card, yarn, CardWidth / 2f, Cursor + 40f, 64, true);
                Tweens.Scale(skein, 0.5f, 1f, 0.4f, Ease.OutBack);
                Space(94f);
            }
            else
            {
                AddIcon(Icon.Gift, Palette.CoinShadow, Palette.CoinSoft, 72);
            }

            AddTitle(L.T("Бонусы пряжи"), 24);
            AddText(L.T("Моток на спицах теперь помогает в каждом уровне. Повторы поднимают его уровень, и бонус растёт."), 14, 2);
            if (active >= 0)
            {
                var perk = YarnCatalog.PerkOf(active);
                var text = AddText(L.F("«{0}»: {1}", YarnCatalog.All[active].Name, YarnCatalog.PerkText(perk, YarnCatalog.Power(active, progress.YarnLevel(active)))), 15, 1);
                text.color = MenuStyle.Accent;
            }

            AddText(L.T("Сменить моток можно во вкладке «Пряжа»"), 12, 1);
            AddMenuPrimary(L.T("Понятно")).OnClick(Close);
            Finish(8);
        }
    }
}
