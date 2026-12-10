#nullable enable

using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    /// <summary>Моток из «Корзинки»: однотонный, меланж, с блёстками или радужный. Не найденный — серый с «?».</summary>
    public static class YarnView
    {
        public static RectTransform Create(RectTransform parent, YarnInfo yarn, float cx, float cy, float size, bool owned, bool animate = true)
        {
            var root = Ui.PlaceCenter(Ui.Node(parent, "Yarn" + yarn.Id), cx, cy, size, size);
            if (!owned)
            {
                Ui.Stretch(Ui.Image(root, "Ball", Art2.YarnBall(Palette.Track), Color.white).rectTransform);
                Ui.Label(root, "?", size * 0.45f, Palette.Ink3, 0, 0, size, size);
                return root;
            }

            var main = Palette.Hex(yarn.Hex);
            var second = Palette.Hex(yarn.Hex2);
            var rainbow = yarn.Look == YarnLook.Rainbow;
            var original = rainbow ? Art2.YarnBallRainbow
                : yarn.Look == YarnLook.Melange ? Art2.YarnBallMelange(main, second)
                : Art2.YarnBall(main);
            var sprite = CollectionYarnArt.TryGet(yarn.Id, out var rendered) && rendered != null
                ? rendered
                : ItemIcons.Yarn(main, second, yarn.Look, () => original);
            Ui.Stretch(Ui.Image(root, "Ball", sprite, Color.white).rectTransform);
            if (App.Instance != null && App.Instance.Progress.IsGolden(yarn.Id))
            {
                Gild(root, size);
            }

            // Блёстки, редкая и эпическая пряжа: искры-звёздочки по очереди вспыхивают, поворачиваясь, и гаснут.
            // У редкой их две, голубоватые; у эпической и блестящей — четыре, тёплые или цвета блёсток.
            if (yarn.Look == YarnLook.Sparkle || yarn.Rarity >= Rarity.Rare)
            {
                var all = new[] { (0.2f, 0.22f, 0.3f), (0.84f, 0.3f, 0.24f), (0.68f, 0.86f, 0.26f), (0.3f, 0.74f, 0.18f) };
                var few = yarn.Look != YarnLook.Sparkle && yarn.Rarity == Rarity.Rare;
                var spots = few ? new[] { all[0], all[2] } : all;
                var tint = yarn.Look == YarnLook.Sparkle ? Color.Lerp(second, Color.white, 0.35f)
                    : RarityStyle.Spark(yarn.Rarity);
                for (var i = 0; i < spots.Length; i++)
                {
                    var (x, y, s) = spots[i];
                    var star = Ui.Image(root, "Spark", Art2.Sparkle, tint);
                    Ui.PlaceCenter(star.rectTransform, size * x, size * y, size * s, size * s);
                    var rt = star.rectTransform;
                    var image = star;
                    if (!animate)
                    {
                        image.color = Palette.WithAlpha(tint, 0.65f);
                        continue;
                    }

                    Tweens.Run(rt, 2.2f, t =>
                    {
                        var flash = t < 0.35f ? Ease.Bump(t / 0.35f) : 0f;
                        rt.localScale = Vector3.one * (0.15f + 0.95f * flash);
                        rt.localRotation = Quaternion.Euler(0f, 0f, 90f * t);
                        image.color = Palette.WithAlpha(tint, 0.25f + 0.75f * flash);
                    }, null, null, i * 0.55f, true);
                }
            }

            return root;
        }

        /// <summary>
        /// Свечение редкости за мотком (ставится до мотка, чтобы лечь под него). По практике игр с редкостью эффект
        /// нарастает с ценностью, цвет дублируется камнем и подписью: обычная — без эффекта; необычная — тихое
        /// зелёное сияние; редкая — синее дышащее сияние, волна света раз в несколько секунд и две искры на орбите;
        /// эпическая — фиолетовое сияние, медленные лучи, волна и три искры; легендарная — золото и четыре искры. Без вспышек на весь экран; «Меньше движения» всё останавливает.
        /// </summary>
        /// <param name="lite">
        /// Облегчённо — для сеток, где мотков много (вкладка «Пряжа»): неподвижное сияние, у эпической и легендарной
        /// ещё медленные лучи; без пульса, волны и искр на орбите. Десятки бесконечных анимаций на экране
        /// каждый кадр перестраивают слой интерфейса, а в сетке их всё равно не разглядеть.
        /// </param>
        public static RectTransform? Aura(RectTransform parent, Rarity rarity, float cx, float cy, float size, float delay = 0f, bool lite = false)
        {
            if (rarity == Rarity.Common)
            {
                return null;
            }

            // Необычная — только тихое сияние; редкая — ещё волна и искры; эпическая и легендарная — и лучи.
            var epic = rarity >= Rarity.Epic;
            var legendary = rarity == Rarity.Legendary;
            var quiet = rarity == Rarity.Uncommon;
            var color = RarityStyle.Color(rarity);
            var root = Ui.PlaceCenter(Ui.Node(parent, "Aura"), cx, cy, size, size);

            if (epic)
            {
                var rays = Ui.Image(root, "Rays", Art.Rays, Palette.WithAlpha(color, 0.3f));
                var raysRt = rays.rectTransform;
                Ui.PlaceCenter(raysRt, size / 2f, size / 2f, size * 1.9f, size * 1.9f);
                Tweens.Run(raysRt, 24f, t => raysRt.localRotation = Quaternion.Euler(0f, 0f, -360f * t), null, null, 0f, true);
            }

            // Сияние — ворсистый ореол с рваным краем: два слоя с разным рисунком края медленно крутятся
            // навстречу друг другу, и контур всё время чуть меняется, как пух вокруг мотка. Дышит: чуть растёт и ярчает.
            var baseAlpha = legendary ? 0.5f : epic ? 0.42f : quiet ? 0.24f : 0.34f;
            var halo = Ui.PlaceCenter(Ui.Node(root, "Glow"), size / 2f, size / 2f, size * 1.75f, size * 1.75f);
            var layers = lite ? 1 : 2;
            var fluff = new UnityEngine.UI.Image[layers];
            for (var i = 0; i < layers; i++)
            {
                fluff[i] = Ui.Image(halo, "Fluff", Art.Fluff(i), Palette.WithAlpha(color, baseAlpha * (lite ? 1f : 0.62f)));
                Ui.Stretch(fluff[i].rectTransform);
                fluff[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 70f);
            }

            if (lite)
            {
                return root;
            }

            for (var i = 0; i < layers; i++)
            {
                var layerRt = fluff[i].rectTransform;
                var turn = i == 0 ? 360f : -360f;
                var start = i * 70f;
                Tweens.Run(layerRt, i == 0 ? 30f : 42f, t => layerRt.localRotation = Quaternion.Euler(0f, 0f, start + turn * t), null, null, 0f, true);
            }

            Tweens.Run(halo, 2.6f, t =>
            {
                var b = Ease.Bump(t);
                halo.localScale = Vector3.one * (0.94f + 0.1f * b);
                var a = baseAlpha * 0.62f * (0.8f + 0.3f * b);
                foreach (var layer in fluff)
                {
                    layer.color = Palette.WithAlpha(color, a);
                }
            }, null, null, delay, true);

            // Волна: рваное кольцо ворса расходится от мотка и гаснет («Меньше движения» — без волны: стоячее кольцо лишнее).
            if (quiet)
            {
                return root;
            }

            var wave = Ui.Image(root, "Wave", Art.FluffRing, Palette.WithAlpha(color, 0f));
            wave.enabled = !Tweens.Calm;
            var waveRt = wave.rectTransform;
            Ui.PlaceCenter(waveRt, size / 2f, size / 2f, size * 1.25f, size * 1.25f);
            Tweens.Run(waveRt, epic ? 2.4f : 3.2f, t =>
            {
                var k = Mathf.Clamp01(t / 0.45f);
                waveRt.localScale = Vector3.one * (0.8f + 0.5f * Ease.OutCubic(k));
                waveRt.localRotation = Quaternion.Euler(0f, 0f, 40f * k);
                wave.color = Palette.WithAlpha(color, t < 0.45f ? 0.6f * (1f - k) : 0f);
            }, null, null, delay + 0.4f, true);

            // Искры на орбите: медленно обходят моток и по очереди вспыхивают.
            var orbit = Ui.PlaceCenter(Ui.Node(root, "Orbit"), size / 2f, size / 2f, size, size);
            var count = legendary ? 4 : epic ? 3 : 2;
            var sparkColor = RarityStyle.Spark(rarity);
            for (var i = 0; i < count; i++)
            {
                var angle = i * Mathf.PI * 2f / count + 0.6f;
                var spark = Ui.Image(orbit, "Spark", Art2.Sparkle, sparkColor);
                var sparkRt = spark.rectTransform;
                var s = size * (epic ? 0.24f : 0.2f);
                Ui.PlaceCenter(sparkRt, size / 2f + Mathf.Cos(angle) * size * 0.66f, size / 2f + Mathf.Sin(angle) * size * 0.66f, s, s);
                var image = spark;
                Tweens.Run(sparkRt, 1.9f, t =>
                {
                    var flash = t < 0.4f ? Ease.Bump(t / 0.4f) : 0f;
                    sparkRt.localScale = Vector3.one * (0.2f + 0.9f * flash);
                    image.color = Palette.WithAlpha(sparkColor, 0.2f + 0.8f * flash);
                }, null, null, delay + i * 0.63f, true);
            }

            Tweens.Run(orbit, epic ? 9f : 12f, t => orbit.localRotation = Quaternion.Euler(0f, 0f, 360f * t), null, null, 0f, true);
            return root;
        }

        /// <summary>
        /// Золотая версия мотка (5 повторов на максимальном уровне): тёплое золотое сияние позади, золотое кольцо,
        /// которое мягко пульсирует, и золотая звёздочка-значок сверху справа.
        /// </summary>
        public static void Gild(RectTransform root, float size)
        {
            var gold = Palette.Hex("#F2B630");
            var glow = Ui.Image(root, "GoldGlow", Art.Glow, Palette.WithAlpha(Palette.Hex("#FFC531"), 0.55f));
            Ui.PlaceCenter(glow.rectTransform, size / 2f, size / 2f, size * 1.55f, size * 1.55f);
            glow.transform.SetAsFirstSibling();
            var ring = Ui.Image(root, "GoldRing", Art.Ring, gold);
            var ringRt = ring.rectTransform;
            Ui.PlaceCenter(ringRt, size / 2f, size / 2f, size * 1.12f, size * 1.12f);
            Tweens.Run(ringRt, 2.4f, t => ringRt.localScale = Vector3.one * (1f + 0.04f * Ease.Bump(t)), null, null, 0f, true);
            var star = Ui.Image(root, "GoldStar", Art2.RewardStar(true), Color.white);
            Ui.PlaceCenter(star.rectTransform, size * 0.86f, size * 0.14f, size * 0.36f, size * 0.36f);
        }

        public static Color RarityColor(Rarity rarity) => rarity == Rarity.Common ? Palette.Ink2 : RarityStyle.Ink(rarity);
    }
}
