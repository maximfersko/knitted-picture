#nullable enable

using UnityEngine;
using UnityEngine.UI;

namespace KnittedPicture.Game
{
    /// <summary>
    /// Строит интерфейс кодом. Координаты — от левого верхнего угла родителя, в точках макета (ширина экрана 390).
    /// </summary>
    public static class Ui
    {
        private static Font? _font;
        private static Font? _regular;
        private static bool _custom;

        /// <summary>
        /// Округлый Nunito (OFL, лицензия рядом в Resources/Fonts): Main.ttf — ExtraBold для заголовков и
        /// кнопок, Regular.ttf — SemiBold для подписей. Начертания настоящие, поэтому FontStyle.Bold
        /// поверх не включаем: синтетический жирный у Unity расплывается. Нет файлов — встроенный шрифт.
        /// </summary>
        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.Load<Font>("Fonts/Main");
                    _custom = _font != null;
                    if (_font == null)
                    {
                        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    }
                }

                return _font;
            }
        }

        private static Font RegularFont
        {
            get
            {
                if (_regular == null)
                {
                    _regular = Resources.Load<Font>("Fonts/Regular");
                    if (_regular == null)
                    {
                        _regular = Font;
                    }
                }

                return _regular;
            }
        }

        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Поставить элемент: x, y — левый верхний угол в родителе.</summary>
        public static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Поставить элемент по центру: cx, cy — центр в координатах родителя.</summary>
        public static RectTransform PlaceCenter(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>
        /// Свой вложенный Canvas у слоя: uGUI пересобирает геометрию целиком того Canvas, где что-то сдвинулось
        /// или перекрасилось. Подвижное (картинка, поле, станок, эффекты, окна) — в своих слоях, и летящая
        /// нитка пересобирает только слой эффектов, а не весь экран. Порядок отрисовки прежний (без overrideSorting).
        /// input — слою нужны нажатия: у вложенного Canvas свой GraphicRaycaster.
        /// </summary>
        public static RectTransform Layer(RectTransform rt, bool input)
        {
            if (rt.GetComponent<Canvas>() == null)
            {
                rt.gameObject.AddComponent<Canvas>();
                if (input)
                {
                    rt.gameObject.AddComponent<GraphicRaycaster>();
                }
            }

            return rt;
        }

        /// <summary>
        /// Слой для того, что анимируется без конца (пульс кнопки, кольца, лучи): иначе его Canvas пересобирался бы
        /// каждый кадр, пока экран открыт. Внутри области с обрезкой (RectMask2D) не трогаем — обрезка
        /// считается в пространстве её Canvas. Нажатия сохраняются, если внутри есть кликабельное.
        /// </summary>
        public static void LoopLayer(Object owner)
        {
            var rt = owner switch
            {
                RectTransform r => r,
                Component c => c.transform as RectTransform,
                GameObject go => go.transform as RectTransform,
                _ => null,
            };
            if (rt == null || rt.GetComponent<Canvas>() != null || rt.GetComponentInParent<RectMask2D>() != null)
            {
                return;
            }

            var input = rt.GetComponentInChildren<Tap>(true) != null;
            if (!input)
            {
                foreach (var graphic in rt.GetComponentsInChildren<Graphic>(true))
                {
                    if (graphic.raycastTarget)
                    {
                        input = true;
                        break;
                    }
                }
            }

            Layer(rt, input);
        }

        /// <summary>Растянуть на весь родитель.</summary>
        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Image(RectTransform parent, string name, Sprite? sprite, Color color, bool raycast = false)
        {
            var rt = Node(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            if (sprite != null && ItemIcons.IsItem(sprite)) { image.preserveAspect = true; }
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        /// <summary>Объём плашки.</summary>
        public enum Relief
        {
            /// <summary>Плоская: тени, подложки, нитки, стрелки, вуали.</summary>
            Flat,

            /// <summary>Выпуклая «подушка»: кнопки, плашки, бирки, строки списков.</summary>
            Raised,

            /// <summary>Глянцевый «леденец»: заполнения полосок.</summary>
            Glossy,

            /// <summary>Вдавленная: дорожки полосок, слоты, лоток станка, переключатели, ячейки.</summary>
            Inset,
        }

        /// <summary>
        /// Объём по роли плашки — в одном месте на всю игру, а не в каждом экране: имя говорит, что это.
        /// Неизвестное имя — плоская (так новые подложки и тени не станут случайно выпуклыми).
        /// </summary>
        public static Relief ReliefOf(string name)
        {
            if (name.EndsWith("Track", System.StringComparison.Ordinal))
            {
                return Relief.Inset;
            }

            switch (name)
            {
                case "Slot": case "Loom": case "Tabs": case "Switch": case "Preview": case "Mat": case "Inside": case "Tile":
                case "Yarn": case "Segment":
                    return Relief.Inset;
                case "Fill": case "Heat":
                    return Relief.Glossy;
                case "Face": case "Back": case "Chip": case "Count": case "Claim": case "Reward": case "Rarity": case "Status":
                case "State": case "Mission": case "StarRow": case "Row": case "Section": case "Group": case "Shelf": case "ShelfLip":
                case "More": case "Active": case "Indicator": case "Part": case "Level": case "Dot": case "Visible": case "Glow":
                    return Relief.Raised;
                default:
                    return Relief.Flat;
            }
        }

        /// <summary>Скруглённая плашка; объём — по роли (<see cref="ReliefOf"/>).</summary>
        public static Image Box(RectTransform parent, string name, float radius, Color color, bool raycast = false)
        {
            var relief = ReliefOf(name);
            var sprite = relief switch
            {
                Relief.Raised => Art.SoftCard(radius),
                Relief.Inset => Art.InsetBox(radius),
                Relief.Glossy => Art.GlossBox(radius),
                _ => Art.RoundRect(radius),
            };
            var image = Image(parent, name, sprite, color, raycast);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = Art.Density;
            if (relief == Relief.Glossy)
            {
                // Блик — дочерний слой: тянется вместе с заполнением, не перекрашивается его цветом.
                var gloss = Image(image.rectTransform, "Gloss", Art.GlossOverlay(radius), Color.white);
                gloss.type = UnityEngine.UI.Image.Type.Sliced;
                gloss.pixelsPerUnitMultiplier = Art.Density;
                Stretch(gloss.rectTransform);
            }

            return image;
        }

        /// <summary>Плашка с плотной тенью снизу, как у карточек в макетах.</summary>
        public static RectTransform Card(RectTransform parent, string name, float x, float y, float w, float h,
            float radius, Color color, Color shadow, float shadowOffset = 3f, bool raycast = false)
        {
            var root = Place(Node(parent, name), x, y, w, h);
            if (shadowOffset > 0 && shadow == Palette.CardShadow)
            {
                // Белые карточки — на мягкой размытой тени цвета фона, а не на плотной «подошве»:
                // легче и современнее. У цветных кнопок «подошва» остаётся: она показывает, что их нажимают.
                var blur = Mathf.Clamp(Mathf.Min(w, h) * 0.2f, 4f, 12f);
                var soft = Image(root, "Shadow", Art.SoftShadow(radius, blur), Palette.SoftShadow);
                soft.type = UnityEngine.UI.Image.Type.Sliced;
                soft.pixelsPerUnitMultiplier = Art.Density;
                Place(soft.rectTransform, -blur, shadowOffset + 1f - blur * 0.6f, w + 2f * blur, h + 2f * blur);
            }
            else if (shadowOffset > 0)
            {
                var back = Box(root, "Shadow", radius, shadow);
                Place(back.rectTransform, 0, shadowOffset, w, h);
            }

            var face = Image(root, "Face", Art.SoftCard(radius), color, raycast);
            face.type = UnityEngine.UI.Image.Type.Sliced;
            face.pixelsPerUnitMultiplier = Art.Density;
            Place(face.rectTransform, 0, 0, w, h);

            // Отдельный контур белым карточкам больше не нужен: у самой плашки (SoftCard) резкая кромка,
            // а второй контур поверх давал двойной край.

            return root;
        }

        /// <summary>
        /// Блик сверху: глянцевая полоса с чётким нижним краем по верхней половине кнопки — свет падает сверху,
        /// кнопка выпуклая, а край блика делает её форму резкой (прежний полупрозрачный прямоугольник её размывал).
        /// </summary>
        public static Image Shine(RectTransform parent, float w, float h, float radius)
        {
            var shine = Image(parent, "Shine", Art.GlossOverlay(radius), Color.white);
            shine.type = UnityEngine.UI.Image.Type.Sliced;
            shine.pixelsPerUnitMultiplier = Art.Density;
            Place(shine.rectTransform, 0f, 0f, w, h);
            return shine;
        }

        /// <summary>Контур поверх элемента (растянут на весь родитель).</summary>
        public static Image Outline(RectTransform parent, float radius, Color color, float stroke)
        {
            var outline = Image(parent, "Outline", Art.RoundRectOutline(radius, stroke), color);
            outline.type = UnityEngine.UI.Image.Type.Sliced;
            outline.pixelsPerUnitMultiplier = Art.Density;
            Stretch(outline.rectTransform);
            return outline;
        }

        /// <summary>
        /// Единая шкала текста: мелкие цифры 11, подписи 13, основной текст 16, заголовки 20.
        /// Крупные заголовки (от 23) остаются как есть. Раньше на экранах было больше десятка
        /// разных размеров — интерфейс выглядел неровным. Ui.Fit дальше может уменьшить строку, если не влезает.
        /// </summary>
        public static int TypeSize(float size) =>
            size < 12f ? 11 : size < 14.5f ? 13 : size < 17.5f ? 16 : size < 23f ? 20 : Mathf.RoundToInt(size);

        /// <summary>
        /// «Крупный текст» (настройки удобства): мелкий текст (меньше 20) на ~20% крупнее там, где помещается.
        /// Через автоподбор размера: не влезает — ужимается обратно до обычного, раскладка не ломается.
        /// </summary>
        public static bool LargeText { get; set; }

        public static Text Label(RectTransform parent, string text, float size, Color color, bool bold = true,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var rt = Node(parent, "Text");
            var label = rt.gameObject.AddComponent<Text>();
            label.font = Font;
            if (!bold && _custom)
            {
                label.font = RegularFont;
            }

            label.text = text;
            label.fontSize = TypeSize(size);
            label.fontStyle = bold && !_custom ? FontStyle.Bold : FontStyle.Normal;
            label.color = color;
            label.alignment = anchor;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.supportRichText = false;
            if (LargeText && label.fontSize < 20)
            {
                var normal = label.fontSize;
                label.fontSize = Mathf.RoundToInt(normal * 1.2f);
                label.resizeTextForBestFit = true;
                label.resizeTextMaxSize = label.fontSize;
                label.resizeTextMinSize = normal;
            }

            Emboss(label);
            return label;
        }

        /// <summary>
        /// Тиснение крупного текста (заголовки, кнопки): тёмный — со светлой кромкой снизу, будто вдавлен;
        /// светлый — с мягкой тенью, будто выпуклый. Мелкий текст не трогаем: тень удваивает вершины.
        /// </summary>
        /// <summary>
        /// Светлый текст (на цветных кнопках, бейджах, плашках) — с тонкой тёмной тенью вниз: буквы отделяются
        /// от фона и выглядят чётче. Тёмному тексту тень не нужна: белая подложка под ним (как было раньше)
        /// давала двоящийся, размытый край.
        /// </summary>
        private static void Emboss(Text label)
        {
            var c = label.color;
            var light = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f > 0.6f;
            if (!light)
            {
                return;
            }

            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.06f, 0.09f, 0.13f, label.fontSize >= 20 ? 0.3f : 0.24f);
            shadow.effectDistance = new Vector2(0f, label.fontSize >= 20 ? -1.5f : -1f);
        }

        /// <summary>
        /// Единый отказ: цель коротко мотает «головой» (при «Меньше движения» тише, см. Tweens.Shake), глухой звук,
        /// лёгкий толчок и, если есть текст, тост с причиной. Так «нельзя» выглядит и звучит одинаково везде.
        /// </summary>
        public static void Deny(RectTransform? target, string? text, float shake = 5f)
        {
            if (target != null)
            {
                Tweens.Shake(target, shake, 0.28f);
            }

            Sfx.Play(Sound.Deny, 0.5f);
            Haptics.Play(Haptic.Soft);
            if (!string.IsNullOrEmpty(text))
            {
                App.Instance?.Toast(text!);
            }
        }

        /// <summary>
        /// Не дать тексту вылезти за свою рамку: шрифт уменьшается (до minSize), пока строка не влезет.
        /// Для названий и подписей, длина которых заранее неизвестна.
        /// </summary>
        public static Text Fit(Text label, int minSize)
        {
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = label.fontSize;
            label.resizeTextMinSize = Mathf.Min(minSize, label.fontSize);
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        /// <summary>
        /// Кнопка «i» в кружке: по тапу — короткая справка. Подробности не загромождают экран.
        /// Зона касания не меньше 44×44 pt (для крупного значка size + 14), видимый кружок остаётся своего размера.
        /// </summary>
        public static Tap InfoButton(RectTransform parent, float cx, float cy, string title, string text, float size = 26f, bool menu = false)
        {
            var zone = Mathf.Max(44f, size + 14f);
            var root = PlaceCenter(Node(parent, "Info"), cx, cy, zone, zone);
            var hit = Image(root, "Hit", null, Color.clear, true);
            Stretch(hit.rectTransform);
            var circle = Image(root, "Back", Art.Circle, menu ? MenuStyle.Surface : Palette.Surface);
            PlaceCenter(circle.rectTransform, zone / 2f, zone / 2f, size, size);
            Outline(circle.rectTransform, size / 2f, menu ? MenuStyle.Line : Palette.Line, 1.5f);
            IconImage(root, Icon.Info, menu ? MenuStyle.Quiet : Palette.Ink2, zone / 2f, zone / 2f, size * 0.7f);
            var tap = root.gameObject.AddComponent<Tap>();
            tap.OnClick(() =>
            {
                var app = App.Instance;
                if (app != null)
                {
                    app.ShowPopup(new InfoPopup(app, title, text, menu: menu));
                }
            });
            return tap;
        }

        public static Text Label(RectTransform parent, string text, float size, Color color, float x, float y, float w, float h,
            bool bold = true, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var label = Label(parent, text, size, color, bold, anchor);
            Place(label.rectTransform, x, y, w, h);
            return label;
        }

        /// <summary>С какого размера предметный спрайт читается: меньше — остаётся моно-знак.</summary>
        public const float PhysicalIconMin = 24f;

        /// <summary>Замок в справке и окнах — только от 32 точек; на поле и в метках он моно-знак.</summary>
        public const float PhysicalLockMin = 32f;

        /// <summary>Звезда проще значка: от 22 точек форма уже читается, 20 и меньше остаются микро-знаком.</summary>
        public const float PhysicalStarMin = 22f;

        /// <summary>
        /// Значок по перечислению. По умолчанию — моно-знак в заданном цвете, поэтому состояния, редкость
        /// и заливка сохраняются. Объёмный предметный спрайт берётся только по явному <paramref name="physical"/>
        /// и не мельче порога: цветной спрайт на 8–20 точках теряет детали, а тонирование съедает состояние.
        /// </summary>
        public static Image IconImage(RectTransform parent, Icon icon, Color color, float cx, float cy, float size,
            bool physical = false)
        {
            var threshold = icon == Icon.Lock ? PhysicalLockMin : PhysicalIconMin;
            Sprite? item = null;
            var useItem = physical && size >= threshold && ItemIcons.TryGet(icon, out item);
            var image = Image(parent, "Icon" + icon, useItem ? item : Art.Icon(icon),
                useItem ? Palette.WithAlpha(Color.white, color.a) : color);
            PlaceCenter(image.rectTransform, cx, cy, size, size);
            return image;
        }

        /// <summary>
        /// Звезда состояния по единому правилу: полученная — объёмный спрайт, пустая — моно-знак.
        /// Микро-звёзды до <see cref="PhysicalStarMin"/> точек остаются моно, иначе на них не видно формы.
        /// </summary>
        public static Image Star(RectTransform parent, bool earned, Color color, float cx, float cy, float size)
        {
            var physical = earned && size >= PhysicalStarMin;
            var image = Image(parent, "Star", physical ? Art2.RewardStar(true) : Art.Icon(Icon.Star),
                physical ? Palette.WithAlpha(Color.white, color.a) : color);
            PlaceCenter(image.rectTransform, cx, cy, size, size);
            return image;
        }

        /// <summary>
        /// Замок закрытого состояния. Всегда моно-знак: рядом есть подложка, подпись или силуэт,
        /// поэтому «закрыто» читается без опоры только на цвет. Объёмный замок — только явным
        /// <see cref="IconImage"/> с physical от 32 точек в справке и окнах.
        /// </summary>
        public static Image Lock(RectTransform parent, Color color, float cx, float cy, float size) =>
            IconImage(parent, Icon.Lock, color, cx, cy, size);

        /// <summary>Монетка: жёлтый круг с ободком.</summary>
        public static RectTransform Coin(RectTransform parent, float cx, float cy, float size)
        {
            // Детальная монета: золото с ободом и выпуклым клубком.
            var root = PlaceCenter(Node(parent, "Coin"), cx, cy, size, size);
            Stretch(Image(root, "Face", Art2.Coin, Color.white).rectTransform);
            return root;
        }

        /// <summary>Большая кнопка с «клавишной» тенью.</summary>
        public static Tap Button(RectTransform parent, string text, float x, float y, float w, float h,
            Color color, Color shadow, Color textColor, float fontSize = 20f)
        {
            var radius = Mathf.Min(22f, h / 2f);
            var root = Card(parent, "Button", x, y, w, h, radius, color, shadow, 5f, true);
            // Блик сверху: кнопка выпуклая, как будто свет падает сверху.
            Shine(root, w, h, radius);
            var label = Label(root, text, fontSize, textColor);
            Place(label.rectTransform, 0, 0, w, h);
            var tap = root.gameObject.AddComponent<Tap>();
            tap.Sound = Sound.Needles;
            return tap;
        }

        /// <summary>
        /// Блик по кнопке: раз в period секунд по ней наискось проходит мягкая световая полоса — подсказывает,
        /// куда нажать, не мигая. Полоса в своей обрезке (RectMask2D на отдельном слое), подошва кнопки не режется.
        /// </summary>
        public static void Sheen(RectTransform button, float w, float h, float period = 3.6f, float delay = 1f)
        {
            if (Tweens.Calm)
            {
                return;
            }

            var clip = Stretch(Node(button, "Sheen"));
            clip.gameObject.AddComponent<RectMask2D>();

            // Под подписью: блик скользит по кнопке, а не по буквам.
            var text = button.GetComponentInChildren<Text>();
            if (text != null && text.transform.parent == button)
            {
                clip.SetSiblingIndex(text.transform.GetSiblingIndex());
            }

            var band = Image(clip, "Band", Art.Glow, new Color(1f, 1f, 1f, 0.42f));
            var rt = band.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(h * 0.7f, h * 2.4f);
            rt.localRotation = Quaternion.Euler(0f, 0f, -22f);
            rt.anchoredPosition = new Vector2(-h, 0f);
            Tweens.Run(rt, period, t =>
            {
                // Пробег занимает первые 0,7 с, остальное время полоса ждёт за левым краем.
                var run = Mathf.Clamp01(t * period / 0.7f);
                rt.anchoredPosition = new Vector2(Mathf.Lerp(-h, w + h, Ease.InOutCubic(run)), 0f);
            }, null, null, delay, true);
        }

        /// <summary>Кнопка без фона: вторичное действие, не навязывается.</summary>
        public static Tap TextButton(RectTransform parent, string text, float x, float y, float w, float h,
            Color textColor, float fontSize = 15f, Icon? icon = null)
        {
            var root = Place(Node(parent, "TextButton"), x, y, w, h);
            var hit = Image(root, "Hit", null, Color.clear, true);
            Stretch(hit.rectTransform);
            var label = Label(root, text, fontSize, textColor);
            Place(label.rectTransform, icon != null ? 14 : 0, 0, w, h);
            if (icon != null)
            {
                var width = label.preferredWidth;
                IconImage(root, icon.Value, textColor, w / 2f - width / 2f - 4f, h / 2f, 18);
            }

            return root.gameObject.AddComponent<Tap>();
        }

        /// <summary>Круглая белая кнопка с иконкой (пауза, настройки, назад).</summary>
        /// <param name="onCard">Кнопка лежит на белой карточке или окне: тогда она залита светло-серым
        /// и без тени, иначе белый круг сливается с белым фоном.</param>
        public static Tap RoundButton(RectTransform parent, Icon icon, float x, float y, float size = 44f, bool onCard = false, bool menu = false)
        {
            var root = Place(Node(parent, "Round" + icon), x, y, size, size);
            if (!onCard && !menu)
            {
                // Мягкая тень, как у карточек: жёсткий серый круг со сдвигом вниз выглядел второй кнопкой.
                var blur = Mathf.Clamp(size * 0.18f, 4f, 9f);
                var shadow = Image(root, "Shadow", Art.SoftShadow(size / 2f, blur), Palette.SoftShadow);
                shadow.type = UnityEngine.UI.Image.Type.Sliced;
                shadow.pixelsPerUnitMultiplier = Art.Density;
                Place(shadow.rectTransform, -blur, 2f - blur * 0.6f, size + 2f * blur, size + 2f * blur);
            }

            var face = Image(root, "Face", Art.SoftDisc, menu ? MenuStyle.Surface : onCard ? Palette.ButtonFill : Palette.Card, true);
            Place(face.rectTransform, 0, 0, size, size);
            IconImage(root, icon, menu ? MenuStyle.Ink : Palette.Ink, size / 2f, size / 2f, size * 0.45f);
            return root.gameObject.AddComponent<Tap>();
        }

        /// <summary>
        /// Пилюля с монетами. widthFor — сумма, под число цифр которой считается ширина (по умолчанию coins): когда счётчик
        /// будет расти (награда, удвоение), пилюля сразу широкая, и её левый край не уезжает вместе с цифрами.
        /// </summary>
        public static Text CoinPill(RectTransform parent, int coins, float rightX, float y, int? widthFor = null, bool menu = false)
        {
            // Ширина — по числу цифр: монета и число стоят рядом, без пустоты справа.
            var digits = Mathf.Max(3, Mathf.Max(coins, widthFor ?? coins).ToString().Length);
            var w = 12f + 26f + 6f + digits * 10f + 12f;
            var root = Card(parent, "Coins", rightX - w, y, w, 44, 22, menu ? MenuStyle.Paper : Palette.Card, Palette.CardShadow, menu ? 0f : 2f);
            Coin(root, 25, 22, 26);
            // Монеты, которые ещё летят в счётчик, прибавятся по прилёту (см. App.FlyCoins).
            var app = App.Instance;
            var shown = app != null ? coins - app.CoinsInFlight : coins;
            var label = Label(root, shown.ToString(), 17, menu ? MenuStyle.Ink : Palette.Ink, 44, 0, w - 50, 44, true, TextAnchor.MiddleLeft);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (app != null)
            {
                app.CoinCounter = label;
            }

            return label;
        }

        /// <summary>Полоса прогресса: фон и заливка, возвращает заливку.</summary>
        public static RectTransform ProgressBar(RectTransform parent, float x, float y, float w, float h, float value, Color fill, Color? trackColor = null)
        {
            var track = Box(parent, "Track", h / 2f, trackColor ?? Palette.Track);
            Place(track.rectTransform, x, y, w, h);
            var bar = Box(track.rectTransform, "Fill", h / 2f, fill);
            Place(bar.rectTransform, 0, 0, Mathf.Max(h, w * Mathf.Clamp01(value)), h);
            bar.enabled = value > 0.001f;
            return bar.rectTransform;
        }

        /// <summary>
        /// Вертикальная прокрутка: окно x, y, w, h и содержимое внутри него.
        /// Высоту содержимого задаёт вызывающий: content.sizeDelta = (w, высота).
        /// </summary>
        public static RectTransform Scroll(RectTransform parent, float x, float y, float w, float h)
        {
            var viewport = Place(Node(parent, "Scroll"), x, y, w, h);
            var hit = Image(viewport, "Hit", null, Color.clear, true);
            Stretch(hit.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Place(Node(viewport, "Content"), 0, 0, w, h);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;
            scroll.scrollSensitivity = 24f;
            return content;
        }

        /// <summary>
        /// Красная точка-счётчик в углу кнопки: «здесь что-то ждёт».
        /// popIn = false: сразу на месте, без выпрыгивания (при смене вкладки панель и значки не прыгают заново);
        /// «биение» остаётся.
        /// </summary>
        public static RectTransform Badge(RectTransform parent, float cx, float cy, int count, bool popIn = true)
        {
            var size = count > 9 ? 26f : 22f;
            var root = PlaceCenter(Node(parent, "Badge"), cx, cy, size, 22f);
            Stretch(Box(root, "Back", 11, Palette.Danger).rectTransform);
            var label = Label(root, count > 0 ? count.ToString() : "!", 13, Color.white);
            Stretch(label.rectTransform);
            // Выпрыгивает, а потом «бьётся» двумя ударами с паузой: заметно, но не мельтешит, как ровный пульс.
            void Beat() => Tweens.Run(root, 2.2f, t => root.localScale = Vector3.one * (1f + 0.16f * Ease.Heartbeat(t)), null, null, 0f, true);
            if (popIn)
            {
                Tweens.Scale(root, 0f, 1f, 0.4f, Ease.OutBack, Beat, 0.25f);
            }
            else
            {
                Beat();
            }

            return root;
        }

        /// <summary>
        /// Число в подписи «набегает» от показанного сейчас до to (монеты, счётчики). Формат — с {0}.
        /// Новое значение отменяет недобежавшее старое. «Меньше движения» — сразу итог.
        /// </summary>
        public static void RollTo(Text label, int to, float duration = 0.35f, string format = "{0}", float delay = 0f)
        {
            Tweens.Kill(label);
            var digits = new System.Text.StringBuilder();
            foreach (var ch in label.text)
            {
                if (char.IsDigit(ch))
                {
                    digits.Append(ch);
                }
                else if (digits.Length > 0)
                {
                    break;
                }
            }

            if (Tweens.Calm || !int.TryParse(digits.ToString(), out var from) || from == to)
            {
                label.text = string.Format(format, to);
                return;
            }

            Tweens.Count(label, from, to, duration, delay, format);
        }

        /// <summary>
        /// CanvasGroup элемента, а нет — новая. Не через «??»: в редакторе отсутствующий компонент приходит
        /// «поддельным null», и ?? вернул бы его вместо новой группы.
        /// </summary>
        public static CanvasGroup Group(Component target)
        {
            var group = target.GetComponent<CanvasGroup>();
            return group != null ? group : target.gameObject.AddComponent<CanvasGroup>();
        }

        /// <summary>Мировая позиция центра элемента — для анимаций перелёта между панелями.</summary>
        public static Vector3 WorldCenter(RectTransform rt)
        {
            rt.GetWorldCorners(Corners);
            return (Corners[0] + Corners[2]) / 2f;
        }

        /// <summary>Общий буфер углов для <see cref="WorldCenter"/>: зовётся на каждую петлю, свой массив каждый раз — мусор.</summary>
        private static readonly Vector3[] Corners = new Vector3[4];

        public static void Clear(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                Object.Destroy(parent.GetChild(i).gameObject);
            }
        }
    }
}
