#nullable enable

using System;
using KnittedPicture.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KnittedPicture.Game
{
    /// <summary>
    /// Вязаная шкатулка: корпус, крышка на «петлях» сзади, золотая застёжка и мягкая тень.
    /// Позади — тихое свечение и лучи, они появляются, только когда сундук готов или открыт.
    /// Все движения медленные и мягкие: сундук дышит, покачивается и плавно приоткрывается.
    /// </summary>
    public sealed class ChestView
    {
        private readonly RectTransform _pose;
        private readonly ChestModelPreview _preview;
        private readonly Image _glow;
        private readonly Image _rays;
        private readonly float _scale;
        private bool _breathing;
        private bool _shining;

        private ChestView(RectTransform root, RectTransform pose, ChestModelPreview preview, Image glow, Image rays, float scale)
        {
            Root = root;
            _pose = pose;
            _preview = preview;
            _glow = glow;
            _rays = rays;
            _scale = scale;
        }

        public RectTransform Root { get; }

        /// <summary>Мировая точка «изнутри сундука»: отсюда вылетают награды.</summary>
        public Vector3 Mouth => _preview.Mouth;

        /// <summary>Показ исходного объёмного сундука на прозрачном фоне.</summary>
        public static ChestView Create(RectTransform parent, float cx, float cy, float width, Rarity rarity)
        {
            var scale = width / Art.ChestBodySize.x;
            var height = width * 0.94f;
            var root = Ui.PlaceCenter(Ui.Node(parent, "Chest"), cx, cy, width * 1.1f, height);
            var rays = Ui.Image(root, "Rays", Art.Rays, Palette.WithAlpha(Palette.CoinSoft, 0f));
            Ui.PlaceCenter(rays.rectTransform, width * 0.55f, height * 0.42f, width * 2.4f, width * 2.4f);
            var glowColor = rarity >= Rarity.Rare ? RarityStyle.Color(rarity) : Palette.Coin;
            var glow = Ui.Image(root, "Glow", Art.Glow, Palette.WithAlpha(glowColor, 0f));
            Ui.PlaceCenter(glow.rectTransform, width * 0.55f, height * 0.42f, width * 1.9f, width * 1.9f);
            var pose = Ui.PlaceCenter(Ui.Node(root, "Pose"), width * 0.55f, height * 0.5f, width * 1.1f, height);
            var raw = pose.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            var preview = pose.gameObject.AddComponent<ChestModelPreview>();
            preview.Configure(width < 190f);
            return new ChestView(root, pose, preview, glow, rays, scale);
        }

        /// <summary>Тихое «дыхание» и лёгкое покачивание: сундук ждёт.</summary>
        public void Breathe()
        {
            _breathing = true;
            var pose = _pose;
            Tweens.Run(pose, 2.6f, t =>
            {
                if (!_breathing)
                {
                    return;
                }

                var wave = Mathf.Sin(t * Mathf.PI * 2f);
                pose.localRotation = Quaternion.Euler(0f, 0f, wave * 1.2f);
            }, null, null, 0f, true, 41);
        }

        /// <summary>Сундук готов: под ним мягко светится, лучи медленно вращаются.</summary>
        public void Shine(float glow = 0.35f, float rays = 0.0f)
        {
            var glowImage = _glow;
            var raysImage = _rays;
            var startGlow = glowImage.color.a;
            var startRays = raysImage.color.a;
            Tweens.Kill(glowImage);
            Tweens.Run(glowImage, 0.8f, t =>
            {
                glowImage.color = Palette.WithAlpha(glowImage.color, Mathf.Lerp(startGlow, glow, t));
                raysImage.color = Palette.WithAlpha(raysImage.color, Mathf.Lerp(startRays, rays, t));
            }, Ease.OutCubic);
            if (_shining)
            {
                return;
            }

            _shining = true;
            var rt = raysImage.rectTransform;
            Tweens.Run(rt, 60f, t => rt.localRotation = Quaternion.Euler(0, 0, -360f * t), null, null, 0f, true);
            var grt = glowImage.rectTransform;
            Tweens.Run(grt, 3.2f, t => grt.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * Mathf.PI * 2f)), null, null, 0f, true);
        }

        /// <summary>Плавно открывает застёжку и крышку, не двигая корпус сундука.</summary>
        public bool Open(Action opened)
        {
            _breathing = false;
            Tweens.Kill(_pose, 41);
            _pose.localRotation = Quaternion.identity;
            Sfx.Play(Sound.Unlock, 0.8f);
            Shine(0.6f, Tweens.Calm ? 0f : 0.16f);
            return _preview.Open(opened);
        }

        public bool FinishOpen()
        {
            if (!_preview.FinishOpen())
            {
                return false;
            }

            _breathing = false;
            Tweens.Kill(_pose, 41);
            _pose.localRotation = Quaternion.identity;
            Shine(0.6f, Tweens.Calm ? 0f : 0.16f);
            return true;
        }

        /// <summary>Пыль и пушинки пряжи медленно поднимаются из сундука и тают.</summary>
        public void Fluff(RectTransform layer, Color[] colors, int count)
        {
            if (Tweens.Calm)
            {
                return;
            }

            var from = Mouth;
            var unit = layer.lossyScale.x;
            for (var i = 0; i < count; i++)
            {
                var dot = Ui.Image(layer, "Fluff", Art.Circle, colors[i % colors.Length]);
                var rt = dot.rectTransform;
                var size = UnityEngine.Random.Range(5f, 11f);
                rt.sizeDelta = new Vector2(size, size);
                var start = from + new Vector3(UnityEngine.Random.Range(-60f, 60f) * unit * _scale, 0, 0);
                var drift = UnityEngine.Random.Range(-40f, 40f) * unit;
                var rise = UnityEngine.Random.Range(90f, 170f) * unit;
                var delay = i * 0.06f;
                rt.position = start;
                dot.color = Palette.WithAlpha(dot.color, 0f);
                var color = colors[i % colors.Length];
                Tweens.Run(rt, UnityEngine.Random.Range(1.4f, 2.2f), t =>
                {
                    rt.position = start + new Vector3(drift * t + Mathf.Sin(t * 6f + i) * 6f * unit, rise * t, 0);
                    dot.color = Palette.WithAlpha(color, 0.85f * Ease.Bump(t));
                }, Ease.OutCubic, () => UnityEngine.Object.Destroy(dot.gameObject), delay);
            }
        }
    }
}
