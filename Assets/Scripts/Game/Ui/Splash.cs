#nullable enable

using UnityEngine;
using UnityEngine.UI;

namespace KnittedPicture.Game
{
    /// <summary>Северное сияние в пяльцах проявляется по рядам поверх первого экрана.</summary>
    public static class Splash
    {
        private const string Brand = "Knitglow";

        public static (RectTransform Root, float Duration) Show(RectTransform canvas, RectTransform safeFrame)
        {
            var root = Ui.Layer(Ui.Stretch(Ui.Node(canvas, "Splash")), true);
            var group = Ui.Group(root);
            MenuStyle.Backdrop(root);
            Ui.Stretch(Ui.Image(root, "InputShield", null, Color.clear, true).rectTransform);

            var composition = Ui.Node(root, "Knitglow");
            composition.anchorMin = composition.anchorMax = Vector2.zero;
            composition.pivot = new Vector2(0.5f, 0.5f);
            const float diameter = 244f;
            const float hoopWidth = diameter * 384f / 314f;
            const float hoopHeight = diameter * 400f / 314f;
            composition.sizeDelta = new Vector2(344f, hoopHeight + 82f);
            var cx = composition.sizeDelta.x / 2f;
            var cy = hoopHeight * 0.53f;

            var shadow = Ui.Image(composition, "Shadow", Art.Glow, Palette.WithAlpha(MenuStyle.Ink, 0.28f));
            Ui.PlaceCenter(shadow.rectTransform, cx + 3f, cy + diameter * 0.48f, hoopWidth, diameter * 0.23f);
            var cloth = Ui.Image(composition, "Cloth", Art.Circle, Color.white);
            var clothRoot = Ui.PlaceCenter(cloth.rectTransform, cx, cy, diameter, diameter);
            cloth.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var linen = Ui.Stretch(Ui.Node(clothRoot, "Canvas")).gameObject.AddComponent<RawImage>();
            linen.texture = Art2.Linen;
            linen.uvRect = new Rect(0f, 0f, 6f, 6f);
            linen.color = MenuStyle.Surface;
            linen.raycastTarget = false;

            var texture = Art2.Texture(SplashRaster.Landscape(), 0f);
            var work = Ui.Node(clothRoot, "Landscape").gameObject.AddComponent<RawImage>();
            work.texture = texture;
            work.raycastTarget = false;

            var glint = Ui.Image(clothRoot, "Light", Art.Glow, Color.clear);
            var glintRoot = Ui.PlaceCenter(glint.rectTransform, -diameter, diameter / 2f, diameter * 0.4f, diameter * 1.5f);
            glintRoot.localRotation = Quaternion.Euler(0f, 0f, -20f);
            var hoop = Ui.Image(composition, "Hoop", Art2.Hoop, Color.white);
            Ui.PlaceCenter(hoop.rectTransform, cx, cy - hoopHeight * 0.03f, hoopWidth, hoopHeight);

            var title = Ui.Fit(Ui.Label(composition, Brand, 36f, MenuStyle.Ink, 0f, hoopHeight + 20f,
                composition.sizeDelta.x, 52f), 24);
            var titleGroup = Ui.Group(title.rectTransform);
            var calm = Tweens.Calm;
            var duration = calm ? 0.55f : 1.5f;
            var shownRows = -1;

            void Render(float time)
            {
                var safeSize = safeFrame.rect.size;
                composition.anchoredPosition = safeFrame.anchoredPosition + safeSize / 2f;
                var scale = Mathf.Min(1f, Mathf.Min((safeSize.x - 16f) / composition.sizeDelta.x,
                    (safeSize.y - 16f) / composition.sizeDelta.y));
                composition.localScale = Vector3.one * Mathf.Max(0.01f, scale);

                var visible = calm ? SplashRaster.Side : Mathf.Clamp(Mathf.FloorToInt((time - 0.04f) * SplashRaster.Side / 0.77f), 0, SplashRaster.Side);
                if (visible != shownRows)
                {
                    shownRows = visible;
                    var fraction = visible / (float)SplashRaster.Side;
                    work.uvRect = new Rect(0f, 0f, 1f, fraction);
                    Ui.Place(work.rectTransform, 0f, diameter * (1f - fraction), diameter, diameter * fraction);
                }

                if (!calm)
                {
                    var light = Mathf.Clamp01((time - 0.83f) / 0.31f);
                    glintRoot.anchoredPosition = new Vector2(Mathf.Lerp(-0.32f, 1.32f, light) * diameter, -diameter / 2f);
                    glint.color = Palette.WithAlpha(MenuStyle.Paper, 0.28f * Mathf.Sin(light * Mathf.PI));
                }

                titleGroup.alpha = calm ? 1f : Ease.OutCubic(Mathf.Clamp01((time - 0.67f) / 0.26f));
                var fadeStart = calm ? 0.30f : 1.19f;
                group.alpha = 1f - Ease.InOutCubic(Mathf.Clamp01((time - fadeStart) / (duration - fadeStart)));
            }

            Render(0f);
            Tweens.Run(root, duration, t =>
            {
                if (root.GetSiblingIndex() != canvas.childCount - 1)
                {
                    root.SetAsLastSibling();
                }

                Render(t * duration);
            }, null, () =>
            {
                group.blocksRaycasts = false;
                UnityEngine.Object.Destroy(texture);
                UnityEngine.Object.Destroy(root.gameObject);
            });
            return (root, duration);
        }
    }
}
