#nullable enable

using KnittedPicture.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KnittedPicture.Game
{
    /// <summary>
    /// Клубок на экране: шарик пряжи, число петель, значки узелка, замка, ключа, связки,
    /// льда и толстой нити. Радужный — в полоску. Закрытые клубки (не впереди) приглушены,
    /// лишние (их цвет в картинке уже довязан) — отмечены галочкой.
    /// </summary>
    public sealed class SpoolView
    {
        private readonly Image _ball;
        private readonly Image _iceMaskImage;
        private readonly Mask _iceMask;
        private readonly Image _rainbowSheen;
        private bool _rainbowLive;
        private readonly Text _question;
        private readonly RectTransform _badge;
        private readonly Text _badgeText;
        private readonly RectTransform _knot;
        private readonly Text _knotText;
        private readonly RectTransform _lock;
        private readonly RectTransform _key;
        private readonly Image _linkRing;
        private readonly Image _thickRing;
        private readonly RectTransform _ice;
        private readonly Text _iceText;
        private readonly Image _iceCracks;
        private int _iceStart;
        private readonly Image _iceDot;
        private System.Func<Sprite>? _plain;
        private bool _fieldArtEligible;
        private bool _fabric;
        private Color _tint;
        private int _initialLoops = 1;
        private readonly RectTransform _double;
        private readonly RectTransform _surplus;
        private readonly RectTransform _foreign;
        private readonly RectTransform _synergy;
        private Image? _activityBadge;
        private Image? _activityIcon;
        private bool? _activityWaiting;
        private readonly CanvasGroup _group;
        public int ShownIce { get; private set; }

        private SpoolView(RectTransform root, float size)
        {
            Root = root;
            Size = size;
            _group = root.gameObject.AddComponent<CanvasGroup>();

            _linkRing = Ui.Image(root, "LinkRing", Art.Ring, Palette.Link);
            Ui.PlaceCenter(_linkRing.rectTransform, size / 2f, size / 2f, size + 10, size + 10);

            // Толстая нить: второй виток вокруг клубка.
            _thickRing = Ui.Image(root, "ThickRing", Art.Ring, Color.white);
            Ui.PlaceCenter(_thickRing.rectTransform, size / 2f, size / 2f, size + 8, size + 8);

            // Мягкая графитовая тень под клубком: он лежит на поле, а не висит.
            var shadow = Ui.Image(root, "Shadow", Art2.BallShadow, Color.white);
            Ui.PlaceCenter(shadow.rectTransform, size * 0.54f, size * 0.98f, size * 0.95f, size * 0.3f);

            // Детальный клубок: спрайт шире шара (ворс, завиток), шар — по центру клетки.
            var art = size / Art2.BallFill;
            var shift = art / BallRaster.Size;
            _iceMaskImage = Ui.Image(root, "IceMask", Art2.IceMask, Color.white);
            Ui.PlaceCenter(_iceMaskImage.rectTransform, size / 2f, size / 2f, size * 1.04f, size * 1.04f);
            _iceMaskImage.raycastTarget = false;
            _iceMask = _iceMaskImage.gameObject.AddComponent<Mask>();
            _iceMask.showMaskGraphic = false;
            _iceMask.enabled = false;
            _iceMaskImage.enabled = false;
            _ball = Ui.Image(_iceMaskImage.rectTransform, "Ball", Art2.Ball(Color.white), Color.white, true);
            Ui.PlaceCenter(_ball.rectTransform, size * 0.52f - (BallRaster.Cx - BallRaster.Size / 2f) * shift,
                size * 0.52f + (BallRaster.Cy - BallRaster.Size / 2f) * shift, art, art);
            _rainbowSheen = Ui.Image(root, "RainbowSheen", Art.Glow, Color.clear);
            Ui.PlaceCenter(_rainbowSheen.rectTransform, size * 0.3f, size * 0.35f, size * 0.34f, size * 0.5f);

            _question = Ui.Label(root, "?", size * 0.5f, Palette.Ink, 0, 0, size, size);

            _lock = Ui.PlaceCenter(Ui.Node(root, "Lock"), size / 2f, size / 2f, size * 0.62f, size * 0.62f);
            Ui.Stretch(Ui.Image(_lock, "Back", Art.Circle, Palette.WithAlpha(Palette.Ink, 0.8f)).rectTransform);
            Ui.Lock(_lock, Color.white, size * 0.31f, size * 0.31f, size * 0.38f);

            _ice = Ui.PlaceCenter(Ui.Node(root, "Ice"), size / 2f, size / 2f, size * 1.04f, size * 1.04f);
            _ice.gameObject.SetActive(false);
            _iceCracks = Ui.Image(_ice, "Cracks", Art2.Ice(0), Color.white);
            Ui.Stretch(_iceCracks.rectTransform);
            Ui.IconImage(_ice, Icon.Snowflake, Palette.Hex("#3D8FD1"), size * 0.52f, size * 0.36f, size * 0.42f);
            _iceText = Ui.Label(_ice, "", size * 0.3f, Palette.Hex("#1F5F96"), 0, size * 0.56f, size * 1.04f, size * 0.4f);

            // Цвет клубка подо льдом: точка в углу, чтобы было видно, петли какого цвета его растопят.
            var dot = size * 0.3f;
            var dotRing = Ui.Image(_ice, "DotRing", Art.Circle, Color.white);
            Ui.PlaceCenter(dotRing.rectTransform, size * 0.86f, size * 0.18f, dot + 4f, dot + 4f);
            _iceDot = Ui.Image(_ice, "Dot", Art.Circle, Color.white);
            Ui.PlaceCenter(_iceDot.rectTransform, size * 0.86f, size * 0.18f, dot, dot);

            var badgeH = Mathf.Round(size * 0.42f);
            // Число петель — на бумажной бирке, привязанной ниточкой к клубку.
            var tagH = badgeH * 1.1f;
            var tagW = tagH * 1.8f;
            _badge = Ui.Place(Ui.Node(root, "Badge"), size + badgeH * 0.2f - tagW, size - tagH * 0.75f, tagW, tagH);
            Ui.Stretch(Ui.Image(_badge, "Back", Art2.Tag, Palette.Hex("#FFFDF7")).rectTransform);
            _badgeText = Ui.Label(_badge, "", badgeH * 0.6f, Palette.Ink);
            Ui.Place(_badgeText.rectTransform, tagW * Art2.TagTextFrom, 0, tagW * (0.97f - Art2.TagTextFrom), tagH);

            _knot = Ui.Place(Ui.Node(root, "Knot"), -badgeH * 0.3f, -badgeH * 0.3f, badgeH * 1.25f, badgeH);
            Ui.Stretch(Ui.Box(_knot, "Back", badgeH / 2f, Palette.Danger).rectTransform);
            Ui.IconImage(_knot, Icon.Knot, Color.white, badgeH * 0.42f, badgeH / 2f, badgeH * 0.7f);
            _knotText = Ui.Label(_knot, "", badgeH * 0.55f, Color.white, badgeH * 0.62f, 0, badgeH * 0.6f, badgeH);

            _key = Ui.Place(Ui.Node(root, "Key"), size - badgeH * 0.8f, -badgeH * 0.3f, badgeH, badgeH);
            Ui.Stretch(Ui.Image(_key, "Back", Art.Circle, Palette.Coin).rectTransform);
            Ui.IconImage(_key, Icon.Key, Palette.Ink, badgeH / 2f, badgeH / 2f, badgeH * 0.7f);

            _surplus = Ui.Place(Ui.Node(root, "Surplus"), -badgeH * 0.2f, size - badgeH * 0.8f, badgeH, badgeH);
            Ui.Stretch(Ui.Image(_surplus, "Back", Art.Circle, Palette.Primary).rectTransform);
            Ui.IconImage(_surplus, Icon.Check, Color.white, badgeH / 2f, badgeH / 2f, badgeH * 0.7f);

            // Толстый клубок займёт два места: метка «×2» слева внизу.
            _double = Ui.Place(Ui.Node(root, "Double"), -badgeH * 0.3f, size - badgeH * 0.8f, badgeH * 1.25f, badgeH);
            Ui.Stretch(Ui.Box(_double, "Back", badgeH / 2f, Palette.Ink).rectTransform);
            var twice = Ui.Label(_double, "×2", badgeH * 0.55f, Color.white);
            Ui.Stretch(twice.rectTransform);

            _foreign = Ui.Place(Ui.Node(root, "Foreign"), -badgeH * 0.2f, size - badgeH * 0.8f, badgeH, badgeH);
            Ui.Stretch(Ui.Image(_foreign, "Back", Art.Circle, Palette.Danger).rectTransform);
            Ui.IconImage(_foreign, Icon.Clock, Color.white, badgeH / 2f, badgeH / 2f, badgeH * 0.62f);
            _synergy = Ui.Place(Ui.Node(root, "Synergy"), -badgeH * 0.3f, -badgeH * 0.3f, badgeH * 1.25f, badgeH);
            Ui.Stretch(Ui.Box(_synergy, "Back", badgeH / 2f, Palette.Primary).rectTransform);
            Ui.Label(_synergy, "+1", badgeH * 0.55f, Color.white);
            _synergy.gameObject.SetActive(false);
        }

        public RectTransform Root { get; }

        public float Size { get; }

        /// <summary>
        /// Нажимаемая зона клубка. Клубок отзывается мягким «подушечным» откликом (<see cref="KnittedPicture.Game.Tap.Squishy"/>),
        /// в отличие от кнопок интерфейса, у которых пресс 0.96 без отскока.
        /// </summary>
        public Tap Tap
        {
            get
            {
                if (Root.TryGetComponent<Tap>(out var tap))
                {
                    return tap;
                }

                tap = Root.gameObject.AddComponent<Tap>();
                tap.Squishy = true;
                return tap;
            }
        }

        public static SpoolView Create(RectTransform parent, float size)
        {
            var root = Ui.Node(parent, "Spool");
            root.sizeDelta = new Vector2(size, size);
            return new SpoolView(root, size);
        }

        /// <summary>
        /// Показать клубок. front — передний в колонке (полностью яркий);
        /// surplus — его цвет в картинке уже довязан, клубок лишний.
        /// </summary>
        public void Bind(Spool spool, Color color, bool front, bool surplus = false, bool foreign = false)
        {
            _initialLoops = Mathf.Max(1, spool.Loops);
            var visible = spool.IsColorVisible;
            var rainbow = spool.Rainbow;
            var thick = spool.Thick;

            // Спрайт берём заново, а не храним: невидимые клубки Art2.Trim может выгрузить.
            _plain = () => !visible ? Art2.Ball(Palette.Hidden) : rainbow ? Art2.RainbowBall : Art2.Ball(color, false, thick);
            _fieldArtEligible = visible && !rainbow && !thick && !foreign;
            _fabric = foreign;
            _ball.color = Color.white;
            _ball.rectTransform.localScale = Vector3.one;
            _tint = color;
            SetRainbowSheen(visible && rainbow && front);
            _question.gameObject.SetActive(!visible);

            _thickRing.gameObject.SetActive(spool.Thick);
            _thickRing.color = visible && !spool.Rainbow ? Color.Lerp(color, Palette.Ink, 0.25f) : Palette.Ink3;

            SetIce(spool.Ice);
            ApplyBallArt();
            _ice.gameObject.SetActive(spool.Ice > 0);
            _iceDot.color = visible ? color : Palette.Hidden;
            _surplus.gameObject.SetActive(surplus && visible);
            _foreign.gameObject.SetActive(foreign);
            _double.gameObject.SetActive(spool.Thick && !surplus && !foreign);

            // Число петель — только у тех, кого можно взять сейчас: задние ряды без цифр, меньше шума.
            _badge.gameObject.SetActive(visible && front);
            _badgeText.text = spool.Loops.ToString();

            _knot.gameObject.SetActive(spool.Knots > 0);
            _knotText.text = spool.Knots > 1 ? spool.Knots.ToString() : string.Empty;

            _lock.gameObject.SetActive(spool.Locked);
            _key.gameObject.SetActive(spool.IsKey);
            _linkRing.gameObject.SetActive(spool.Link != 0);
            _linkRing.color = Palette.WithAlpha(Palette.LinkPair(spool.Link), 0.48f);

            _group.alpha = front ? surplus ? 0.75f : 1f : 0.5f;
            SetLoomActivity(null);
        }

        /// <summary>Оба партнёра и два свободных места определяют яркость кольца связки.</summary>
        public void SetLinkReady(bool ready)
        {
            _linkRing.color = Palette.WithAlpha(_linkRing.color, ready ? 1f : 0.48f);
        }

        /// <summary>Лёд с числом петель до оттаивания; 0 — льда нет.</summary>
        public void SetIce(int ice)
        {
            _iceMaskImage.enabled = ice > 0;
            _iceMask.enabled = ice > 0;
            if (ice == ShownIce)
            {
                return;
            }
            var cracked = ice > 0 && ShownIce > ice;
            Tweens.Kill(_ice, 33);
            _ice.localScale = Vector3.one;
            _iceMaskImage.rectTransform.localScale = Vector3.one;
            _iceText.color = Palette.Hex("#1F5F96");
            if (ice > ShownIce)
            {
                _iceStart = Mathf.Max(_iceStart, ice);
            }
            ShownIce = ice;
            ApplyBallArt();
            var stage = _iceStart > 0 ? Mathf.Clamp(Mathf.FloorToInt(3f * (_iceStart - ice) / _iceStart), 0, 3) : 0;
            _iceCracks.sprite = Art2.Ice(stage);
            _ice.gameObject.SetActive(ice > 0);
            _iceText.text = ice.ToString();
            if (cracked)
            {
                Tweens.Run(_ice, 0.15f, t =>
                {
                    _ice.localScale = Tweens.Calm ? Vector3.one : Vector3.one * (0.95f + 0.05f * Ease.OutCubic(t));
                    _iceMaskImage.rectTransform.localScale = _ice.localScale;
                    _iceText.color = Color.Lerp(Color.white, Palette.Hex("#1F5F96"), t);
                }, done: () => { _ice.localScale = Vector3.one; _iceMaskImage.rectTransform.localScale = Vector3.one; }, channel: 33);
            }
        }

        /// <summary>Сохраняет начальный запас льда при пересоздании вида, чтобы стадии трещин не сбрасывались.</summary>
        public void SetIceOrigin(int ice) => _iceStart = Mathf.Max(_iceStart, ice);

        /// <summary>Чужая пряжа на поле: тесьма цвета ткани; значок часов появляется только на станке.</summary>
        public void SetFabric(bool fabric)
        {
            _fabric = fabric;
            ApplyBallArt();
        }

        /// <summary>Меняет только изображение и его рамку; масштаб расхода и зона нажатия сохраняются.</summary>
        private void ApplyBallArt()
        {
            if (_plain == null) { return; }
            Sprite? sprite = null;
            var rendered = !_fabric && _fieldArtEligible && ShownIce == 0 && FieldYarnArt.TryGet(_tint, out sprite);
            if (rendered)
            {
                _ball.sprite = sprite;
                var art = Size / FieldYarnArt.BodyFill;
                Ui.PlaceCenter(_ball.rectTransform, Size * 0.52f,
                    Size * 0.52f + (0.5f - FieldYarnArt.BodyCenterY) * art, art, art);
            }
            else
            {
                _ball.sprite = _fabric ? Art2.CanvasBall(Palette.Fabric(_tint)) : _plain();
                var art = Size / Art2.BallFill;
                var shift = art / BallRaster.Size;
                Ui.PlaceCenter(_ball.rectTransform, Size * 0.52f - (BallRaster.Cx - BallRaster.Size / 2f) * shift,
                    Size * 0.52f + (BallRaster.Cy - BallRaster.Size / 2f) * shift, art, art);
            }
            _ball.color = Color.white;
        }

        /// <summary>Метку «×2» на станке не показываем: там толстый клубок и так стоит на двух местах.</summary>
        public void HideDouble()
        {
            _double.gameObject.SetActive(false);
        }

        /// <summary>Статичная метка в стороне от счётчика; null — клубок вне обычной работы станка.</summary>
        internal void SetLoomActivity(bool? waiting)
        {
            if (_activityWaiting == waiting)
            {
                return;
            }

            _activityWaiting = waiting;
            if (waiting == null)
            {
                if (_activityBadge != null) { _activityBadge.gameObject.SetActive(false); }
                return;
            }

            var size = Mathf.Clamp(Size * 0.32f, 13f, 18f);
            if (_activityBadge == null)
            {
                var badge = Ui.Image(Root, "LoomActivity", Art.Circle, Palette.Surface);
                Ui.PlaceCenter(badge.rectTransform, Size * 0.085f + 2f, Size * 0.78f, size, size);
                _activityIcon = Ui.IconImage(badge.rectTransform, Icon.Pause, Palette.Ink,
                    size / 2f, size / 2f, size * 0.76f);
                _activityBadge = badge;
            }

            var paused = waiting.Value;
            _activityBadge.gameObject.SetActive(true);
            _activityBadge.color = paused ? MenuStyle.Surface : MenuStyle.Accent;
            _activityIcon!.sprite = Art.Icon(paused ? Icon.Pause : Icon.Stitch);
            _activityIcon.color = paused ? MenuStyle.Ink : Color.white;
        }

        public void SetLoops(int loops)
        {
            _badgeText.text = loops.ToString();
            SetConsumption(loops);
        }

        private void SetConsumption(int loops)
        {
            var remaining = Mathf.Clamp01((float)loops / _initialLoops);
            _ball.rectTransform.localScale = Vector3.one *
                (ShownIce > 0 ? 1f : Mathf.Lerp(0.82f, 1f, Mathf.Sqrt(remaining)));
        }

        /// <summary>На станке: обратный отсчёт распускания или дополнительная петля за соседство.</summary>
        public void SetLoomState(Spool spool, bool foreign, bool synergy)
        {
            _badgeText.text = (foreign ? LoomGame.ForeignLifetime - spool.UnravelSteps : spool.Loops).ToString();
            _synergy.gameObject.SetActive(synergy);
            if (foreign)
            {
                _ball.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.42f,
                    Mathf.Clamp01((float)spool.UnravelSteps / LoomGame.ForeignLifetime));
            }
            else
            {
                SetConsumption(spool.Loops);
            }
        }

        /// <summary>Редкий цветной блик на радуге проходит по волокнам; остальные клубки остаются неподвижны.</summary>
        private void SetRainbowSheen(bool enabled)
        {
            if (_rainbowLive == enabled)
            {
                return;
            }
            _rainbowLive = enabled;
            Tweens.Kill(_rainbowSheen, 34);
            _rainbowSheen.color = Color.clear;
            if (!enabled)
            {
                return;
            }
            Tweens.Run(_rainbowSheen, 3.4f, t =>
            {
                var sweep = Mathf.Clamp01(t / 0.28f);
                _rainbowSheen.rectTransform.anchoredPosition = new Vector2(Size * Mathf.Lerp(0.2f, 0.8f, sweep), -Size * 0.35f);
                _rainbowSheen.color = Palette.WithAlpha(Color.Lerp(Palette.Coin, Palette.Link, sweep),
                    Tweens.Calm ? 0f : Mathf.Sin(sweep * Mathf.PI) * 0.55f);
            }, loop: true, channel: 34);
        }

        /// <summary>
        /// Задний ряд поля — спокойнее: без узелков, замков, «×2» и галочки, пока клубок не вышел вперёд.
        /// Цвет, «?» и кольцо связки остаются: по ним видно, что ждёт дальше.
        /// </summary>
        public void Quiet()
        {
            _knot.gameObject.SetActive(false);
            _lock.gameObject.SetActive(false);
            _double.gameObject.SetActive(false);
            _surplus.gameObject.SetActive(false);
        }

        public void HideBadges()
        {
            _badge.gameObject.SetActive(false);
            _knot.gameObject.SetActive(false);
            _lock.gameObject.SetActive(false);
            _key.gameObject.SetActive(false);
            _linkRing.gameObject.SetActive(false);
            Tweens.Kill(_ice, 33);
            _ice.gameObject.SetActive(false);
            _ice.localScale = Vector3.one;
            _iceText.color = Palette.Hex("#1F5F96");
            _iceMask.enabled = false;
            _iceMaskImage.enabled = false;
            _iceMaskImage.rectTransform.localScale = Vector3.one;
            _surplus.gameObject.SetActive(false);
            _foreign.gameObject.SetActive(false);
            _double.gameObject.SetActive(false);
        }
    }
}
