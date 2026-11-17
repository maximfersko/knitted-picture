#nullable enable

using UnityEngine;
using UnityEngine.UI;

namespace KnittedPicture.Game
{
    /// <summary>Лён, бумага и тёмный акцент для мастерской и её окон.</summary>
    public static class MenuStyle
    {
        public static readonly Color Linen = Palette.Hex("#EDE6D8");
        public static readonly Color Paper = Palette.Hex("#FAF4E8");
        public static readonly Color Surface = Palette.Hex("#F1EADD");
        public static readonly Color Line = Palette.Hex("#D5CCBA");
        public static readonly Color Ink = Palette.Hex("#273D36");
        public static readonly Color Quiet = Palette.Hex("#526458");
        public static readonly Color Accent = Palette.Hex("#36594D");
        public static readonly Color AccentShadow = Palette.Hex("#29453C");
        public static readonly Color Dim = new Color(0.12f, 0.17f, 0.15f, 0.58f);

        /// <summary>Тихая ткань на всю ширину колонки, без перехвата касаний.</summary>
        public static void Backdrop(RectTransform root, Color? tint = null)
        {
            var background = Ui.Image(root, "MenuLinen", null, tint ?? Linen);
            Ui.Stretch(background.rectTransform);
            background.rectTransform.SetAsFirstSibling();

            var grain = Ui.Stretch(Ui.Node(background.rectTransform, "Grain")).gameObject.AddComponent<RawImage>();
            grain.texture = Art2.Linen;
            grain.uvRect = new Rect(0f, 0f, Mathf.Max(1f, root.rect.width / 40f), Mathf.Max(1f, root.rect.height / 40f));
            grain.color = new Color(1f, 1f, 1f, 0.2f);
            grain.raycastTarget = false;
        }

        /// <summary>Главное действие мастерской с матовой поверхностью и читаемой подписью.</summary>
        public static Tap PrimaryButton(RectTransform parent, string text, float x, float y, float width, float height)
        {
            var button = Ui.Card(parent, "Button", x, y, width, height, 9f, Accent, AccentShadow, 3f, true);
            Ui.Fit(Ui.Label(button, text, 22f, Color.white, 8f, 0f, width - 16f, height), 13);
            var tap = button.gameObject.AddComponent<Tap>();
            tap.Sound = Sound.Needles;
            return tap;
        }

        /// <summary>Тонкий разделитель между строками.</summary>
        public static void Rule(RectTransform parent, float x, float y, float width)
        {
            Ui.Place(Ui.Image(parent, "Rule", null, Line).rectTransform, x, y, width, 1f);
        }
    }
}
