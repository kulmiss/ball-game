using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace BallGame
{
    /// <summary>Building blocks for the screens, in the style of the page mockups. Sizes are for a 390 wide screen.</summary>
    public static class UiKit
    {
        public static readonly Color Ink = Hex(0x3A1407), Cream = Hex(0xFFF6E0), Gold = Hex(0xFFC421), Green = Hex(0x1F8A3D), Red = Hex(0xD3222A), Blue = Hex(0x1766C2), Teal = Hex(0x0A7A75), Purple = Hex(0x6A2494), Sand = Hex(0xFFEAC2), Tan = Hex(0xD9B98A), Clear = new Color(0, 0, 0, 0);
        static Font _head, _body; public static Action Click = () => { };
        static readonly Dictionary<string, Texture2D> _tex = new Dictionary<string, Texture2D>();
        public static Color Hex(int c) => UnityBridge.Rgb(c);
        public static Texture2D Tex(string n) { if (!_tex.TryGetValue(n, out var t)) _tex[n] = t = Resources.Load<Texture2D>("Art/" + n); return t; }
        /// <summary>The text colour that can be read on this background.</summary>
        public static Color InkOn(Color c) => c.r * .3f + c.g * .59f + c.b * .11f < .4f ? Cream : Ink;
        static Color Shade(Color c) => c == Gold ? Hex(0xC47A00) : c == Cream || c == Color.white ? Tan : Color.Lerp(c, Ink, .5f);

        public static VisualElement Box(VisualElement parent = null, bool row = false) { var e = new VisualElement(); e.style.flexDirection = row ? FlexDirection.Row : FlexDirection.Column; e.style.flexShrink = 0; parent?.Add(e); return e; }
        public static T Pad<T>(this T e, float v, float h) where T : VisualElement { e.style.paddingTop = e.style.paddingBottom = v; e.style.paddingLeft = e.style.paddingRight = h; return e; }
        public static T Gap<T>(this T e, float top) where T : VisualElement { e.style.marginTop = top; return e; }
        public static T Size<T>(this T e, float w, float h) where T : VisualElement { if (w >= 0) e.style.width = w; if (h >= 0) e.style.height = h; return e; }
        public static T Bg<T>(this T e, Color c) where T : VisualElement { e.style.backgroundColor = c; return e; }
        public static T Round<T>(this T e, float r) where T : VisualElement { e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; return e; }
        public static T Border<T>(this T e, float w, Color c) where T : VisualElement { e.style.borderTopWidth = e.style.borderBottomWidth = e.style.borderLeftWidth = e.style.borderRightWidth = w; e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = c; return e; }
        public static T Fill<T>(this T e) where T : VisualElement { e.style.position = Position.Absolute; e.style.left = e.style.right = e.style.top = e.style.bottom = 0; return e; }
        public static T At<T>(this T e, float l, float t, float r, float b) where T : VisualElement { e.style.position = Position.Absolute; if (!float.IsNaN(l)) e.style.left = l; if (!float.IsNaN(t)) e.style.top = t; if (!float.IsNaN(r)) e.style.right = r; if (!float.IsNaN(b)) e.style.bottom = b; return e; }
        public static T Center<T>(this T e) where T : VisualElement { e.style.alignItems = Align.Center; e.style.justifyContent = Justify.Center; return e; }
        public static T Grow<T>(this T e) where T : VisualElement { e.style.flexGrow = 1; e.style.flexShrink = 1; e.style.flexBasis = 0; return e; }

        public static Label Text(VisualElement p, string s, float size, Color c, bool head = false)
        {
            if (_head == null) { _head = Resources.Load<Font>("Fonts/LilitaOne-Regular"); _body = Resources.Load<Font>("Fonts/Baloo2-Bold"); }
            var l = new Label(s) { pickingMode = PickingMode.Ignore }; l.style.unityFontDefinition = FontDefinition.FromFont(head ? _head : _body); l.style.unityFontStyleAndWeight = FontStyle.Normal; l.style.fontSize = size; l.style.color = c; l.style.unityTextAlign = TextAnchor.MiddleCenter; l.style.whiteSpace = WhiteSpace.Normal; l.Pad(0, 0); l.style.marginTop = l.style.marginBottom = l.style.marginLeft = l.style.marginRight = 0; l.style.flexShrink = 1; p?.Add(l); return l;
        }
        /// <summary>White text with a dark outline, for use over the 3D scene.</summary>
        public static Label Title(VisualElement p, string s, float size) { var l = Text(p, s, size, Color.white, true); l.style.unityTextOutlineColor = Ink; l.style.unityTextOutlineWidth = Mathf.Max(.6f, size * .035f); l.style.textShadow = new TextShadow { offset = new Vector2(0, size * .07f), blurRadius = 0, color = new Color(Ink.r, Ink.g, Ink.b, .6f) }; return l; }
        public static VisualElement Pic(VisualElement p, string tex, float w, float h = -1, Color? tint = null)
        { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.Size(w, h < 0 ? w : h); e.style.flexShrink = 0; e.style.backgroundImage = Tex(tex);
#if UNITY_2022_2_OR_NEWER
          e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain); e.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat); e.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center); e.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
#else
          e.style.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
#endif
          if (tint is Color c) e.style.unityBackgroundImageTintColor = c; p?.Add(e); return e; }
        /// <summary>Lets a picture fill all of its place, even if some of it is cut off.</summary>
        public static void Cover(VisualElement e)
        {
#if UNITY_2022_2_OR_NEWER
            e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
#else
            e.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
#endif
        }
        /// <summary>Shows the upper part of a covering picture instead of its middle, so that wide screens do not cut off the name.</summary>
        public static void TopOf(VisualElement e, float skip)
        {
#if UNITY_2022_2_OR_NEWER
            e.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top, -skip);
#endif
        }
        public static VisualElement Icon(VisualElement p, string n, float s, Color c) => Pic(p, "Icons/" + n, s, s, c);

        /// <summary>A chunky button. Fill it through the returned element.</summary>
        public static VisualElement Btn(VisualElement p, Color c, float h, Action click, float radius = 18)
        {
            var b = Box(p, true); b.Bg(c).Border(3, Ink).Round(radius).Center(); b.style.minHeight = h; b.style.overflow = Overflow.Hidden; b.Pad(4, 12); b.style.paddingBottom = 10;
            var lip = new VisualElement { pickingMode = PickingMode.Ignore }.Bg(Shade(c)).At(0, float.NaN, 0, 0).Size(-1, 6); b.Add(lip); if (h >= 44) { var shine = new VisualElement { pickingMode = PickingMode.Ignore }.Bg(new Color(1, 1, 1, c == Cream ? .75f : .24f)).At(5, 4, 5, float.NaN).Size(-1, Mathf.Round(h * .3f)).Round(radius * .55f); b.Add(shine); } bool on = false;
            b.RegisterCallback<PointerDownEvent>(e => { on = true; b.style.translate = new Translate(0, 3, 0); e.StopPropagation(); }); b.RegisterCallback<PointerLeaveEvent>(e => { on = false; b.style.translate = new Translate(0, 0, 0); }); b.RegisterCallback<PointerCancelEvent>(e => { on = false; b.style.translate = new Translate(0, 0, 0); });
            b.RegisterCallback<PointerUpEvent>(e => { b.style.translate = new Translate(0, 0, 0); e.StopPropagation(); if (!on || !b.enabledInHierarchy) return; on = false; Click(); click?.Invoke(); }); return b;
        }
        public static VisualElement Btn(VisualElement p, Color c, float h, string text, float size, Action click, string icon = null, string sub = null)
        {
            var b = Btn(p, c, h, click); var ink = c == Gold || c == Cream || c == Color.white ? Ink : Color.white; if (icon != null) Icon(b, icon, size * 1.15f, ink).style.marginRight = 8;
            if (sub == null) Text(b, text, size, ink, true); else { var v = Box(b); v.style.flexShrink = 1; Text(v, text, size, ink, true).style.unityTextAlign = TextAnchor.MiddleLeft; Text(v, sub, 13, ink).style.unityTextAlign = TextAnchor.MiddleLeft; } return b;
        }
        public static VisualElement Square(VisualElement p, string icon, Action click) { var b = Btn(p, Cream, 50, click, 16); b.Size(50, 50).Pad(0, 0); b.style.paddingBottom = 5; Icon(b, icon, 24, Ink); return b; }
        public static Label CoinPill(VisualElement p, int n) { var b = Box(p, true).Bg(Ink).Round(22).Size(-1, 44); b.style.alignItems = Align.Center; b.style.paddingLeft = 5; b.style.paddingRight = 14; Pic(b, "coin", 34).style.marginRight = 6; return Text(b, n.ToString("N0"), 20, Color.white, true); }
        /// <summary>A cream card with the triangle pattern along its top.</summary>
        public static VisualElement Card(VisualElement p, out VisualElement body)
        { var c = Box(p).Bg(Cream).Border(4, Ink).Round(28); c.style.overflow = Overflow.Hidden; Strip(c); body = Box(c).Pad(16, 18); return c; }
        public static void Strip(VisualElement p) { var s = new VisualElement { pickingMode = PickingMode.Ignore }.Size(-1, 16).Bg(Teal); s.style.backgroundImage = Tex("strip"); s.style.flexShrink = 0; p.Add(s); }
        /// <summary>Slowly grows and shrinks, to draw the eye.</summary>
        public static void Pulse(VisualElement e, float by = .035f, float speed = 3.2f) { float t = 0; e.schedule.Execute(x => { t += x.deltaTime / 1000f; float k = 1 + by * Mathf.Sin(t * speed); e.style.scale = new Scale(new Vector3(k, k, 1)); }).Every(16); }
        /// <summary>Comes in from a side with a small bounce, after a wait in seconds.</summary>
        public static T Arrive<T>(this T e, float dx, float dy, float wait = 0) where T : VisualElement
        {
            float t = -wait; void Put() { float q = Mathf.Clamp01(t / .42f) - 1, k = 1 + 2.4f * q * q * q + 1.4f * q * q; e.style.translate = new Translate(dx * (1 - k), dy * (1 - k), 0); e.style.opacity = Mathf.Clamp01(t / .12f); }
            Put(); e.schedule.Execute(x => { t += Mathf.Min(50, x.deltaTime) / 1000f; Put(); }).Every(16).Until(() => t >= .42f); return e;
        }
        /// <summary>Three big stars on the winning screen. They land one after the other.</summary>
        public static void BigStars(VisualElement p, int n, float s, Action<int> land)
        {
            var r = Box(p, true); r.pickingMode = PickingMode.Ignore; r.style.justifyContent = Justify.Center;
            for (int i = 0; i < 3; i++)
            {
                int k = i; float z = i == 1 ? s * 1.25f : s; var hold = Box(r).Size(z, z); hold.pickingMode = PickingMode.Ignore; hold.style.marginTop = i == 1 ? 0 : s * .3f; Icon(hold, "star", z, new Color(Ink.r, Ink.g, Ink.b, .55f)).At(0, 0, NAN, NAN); if (i >= n) continue;
                var back = Icon(hold, "star", z, Hex(0xC47A00)).At(0, 3, NAN, NAN); var star = Icon(hold, "star", z * .9f, Hex(0xFFC421)).At(z * .05f, z * .04f, NAN, NAN); back.style.opacity = star.style.opacity = 0; float t = -.35f - i * .32f; bool hit = false;
                hold.schedule.Execute(x => { t += Mathf.Min(50, x.deltaTime) / 1000f; if (t < 0) return; float q = Mathf.Clamp01(t / .26f), g = q < 1 ? 2.6f - 1.6f * q * q : 1 + .16f * Mathf.Exp(-(t - .26f) * 9) * Mathf.Cos((t - .26f) * 26); back.style.opacity = star.style.opacity = q; hold.style.scale = new Scale(new Vector3(g, g, 1)); if (q >= 1 && !hit) { hit = true; land?.Invoke(k); } }).Every(16).Until(() => t > .9f);
            }
        }
        const float NAN = float.NaN;
        /// <summary>A number that counts up.</summary>
        public static void CountUp(Label l, int to, string before = "+", float time = .8f, float wait = .3f) { float t = -wait; l.text = before + "0"; l.schedule.Execute(x => { t += Mathf.Min(50, x.deltaTime) / 1000f; float q = Mathf.Clamp01(t / time); l.text = before + Mathf.RoundToInt(to * (1 - (1 - q) * (1 - q))).ToString("N0"); }).Every(16).Until(() => t >= time); }
        /// <summary>A title in two colours: the last word is gold.</summary>
        public static VisualElement Logo(VisualElement p, string s, float size)
        {
            var r = Box(p, true); r.pickingMode = PickingMode.Ignore; r.style.flexWrap = Wrap.Wrap; r.style.justifyContent = Justify.Center; var w = s.Split(' '); for (int i = 0; i < w.Length; i++) { bool small = w[i].Length < 3; var l = Title(r, w[i], small ? size * .62f : size); l.style.marginLeft = l.style.marginRight = size * .11f; if (small) l.style.alignSelf = Align.Center; if (i > 0 && i == w.Length - 1) l.style.color = Gold; l.style.unityTextOutlineWidth = Mathf.Max(1, size * .05f); l.Arrive(0, -90, .08f * i); } return r;
        }
        public static void Stars(VisualElement p, int n, float s) { var r = Box(p, true); r.style.justifyContent = Justify.Center; for (int i = 0; i < 3; i++) Icon(r, "star", s, i < n ? Hex(0xFFB31A) : Tan); }
        public static VisualElement Bar(VisualElement p, float w, out VisualElement fill) { var b = Box(p).Size(w, 16).Bg(Cream).Border(3, Ink).Round(9); b.style.overflow = Overflow.Hidden; fill = Box(b).Bg(Gold).Size(0, 10); return b; }
        public static VisualElement Switch(VisualElement p, bool on, Action<bool> set)
        { var t = Box(p).Size(62, 36).Round(18).Border(3, Ink); var k = Box(t).Size(24, 24).Round(12).Bg(Cream).Border(2, Ink).At(0, 3, float.NaN, float.NaN); void Show() { t.Bg(on ? Green : Hex(0xB99B70)); k.style.left = on ? 29 : 3; } Show(); t.RegisterCallback<ClickEvent>(_ => { on = !on; Show(); set(on); Click(); }); return t; }
    }
}
