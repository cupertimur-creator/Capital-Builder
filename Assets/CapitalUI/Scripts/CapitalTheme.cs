using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CapitalBuilder.UI
{
    public static class CapitalTheme
    {
        public static readonly Color Ink = new Color32(21, 27, 24, 255);
        public static readonly Color Panel = new Color32(240, 244, 242, 255);
        public static readonly Color Gold = new Color32(217, 185, 120, 255);
        public static readonly Color Jade = new Color32(32, 184, 117, 255);
        public static readonly Color Forest = new Color32(8, 127, 80, 255);
        public static readonly Color Paper = Color.white;
        public static readonly Color Muted = new Color32(120, 135, 126, 255);
        public static readonly Color Border = Color.Lerp(Panel, Muted, .23f);
        public static readonly Color Mint = Color.Lerp(Paper, Jade, .12f);
        public static Color Alpha(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        static TMP_FontAsset body;
        public static TMP_FontAsset Typeface(bool heading)
        {
            if(body)return body;
            body=Resources.Load<TMP_FontAsset>("CapitalFonts/Manrope");
            var supplement=Resources.Load<TMP_FontAsset>("CapitalFonts/MarketSymbols");
            if(supplement && !body.fallbackFontAssetTable.Contains(supplement))body.fallbackFontAssetTable.Add(supplement);
            return body;
        }

        // All measurements use a top-left origin in design units.
        public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        public static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, float x, float y,
            float w, float h, float size, Color color, bool editorial = false,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, float tracking = 0)
        {
            var t = Box(parent, text, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Typeface(editorial);
            t.fontStyle = editorial ? FontStyles.Bold : FontStyles.Normal;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.characterSpacing = tracking;
            t.richText = false;
            t.raycastTarget = false;
            t.enableWordWrapping = false;
            t.enableAutoSizing=true;
            t.fontSizeMin=Mathf.Min(size,12);
            t.fontSizeMax=size;
            t.overflowMode=TextOverflowModes.Ellipsis;
            t.text = text;
            return t;
        }

        public static Surface Surface(Transform parent, string name, float x, float y, float w,
            float h, Color top, Color bottom, Color edge, float radius = 8)
        {
            var s = Box(parent, name, x, y, w, h).gameObject.AddComponent<Surface>();
            s.Set(top, bottom, edge, radius);
            s.raycastTarget = false;
            return s;
        }

        public static TMP_InputField TextInput(RectTransform parent,string name,string value,float x,float y,float width)
        {
            var surface=Surface(parent,name,x,y,width,42,Panel,Panel,Border,9);
            surface.raycastTarget=true;
            var viewport=Box(surface.transform,"Поле",12,0,width-24,42);
            viewport.gameObject.AddComponent<RectMask2D>();
            var text=Label(viewport,"",0,0,width-24,42,18,Ink);
            var input=surface.gameObject.AddComponent<TMP_InputField>();
            input.textViewport=viewport;
            input.textComponent=text;
            input.targetGraphic=surface;
            input.characterLimit=24;
            input.lineType=TMP_InputField.LineType.SingleLine;
            input.richText=false;
            input.text=value;
            return input;
        }

        public static void Rule(Transform parent, float x, float y, float w, Color tint)
        {
            var image = Box(parent, "Линия", x, y, w, 1).gameObject.AddComponent<Image>();
            image.color = tint;
            image.raycastTarget = false;
        }

        public static RectTransform CardPanel(Transform parent, string name, float x, float y, float w, float h,
            bool dark = false)
        {
            Color fill = dark ? Ink : Paper;
            Color end = dark ? Color.Lerp(Ink, Forest, .25f) : Paper;
            return Surface(parent, name, x, y, w, h, fill, end, dark ? end : Border, 18).rectTransform;
        }

        public static void IconTile(Transform parent, Motif icon, float x, float y, float size, Color fill, Color tint)
        {
            var tile = Surface(parent, icon.ToString(), x, y, size, size, fill, fill, fill, size * .29f);
            CapitalArt.Place(tile.transform, icon, size * .19f, size * .19f, size * .62f, size * .62f, tint);
        }

        public static RawImage GoldCardImage(Transform parent,float x,float y,float width)
        {
            var image=Box(parent,"Золотая карта",x,y,width,width*448/680).gameObject.AddComponent<RawImage>();
            image.texture=Resources.Load<Texture2D>("CapitalGoldCard");
            image.raycastTarget=false;
            return image;
        }

        public static void Metric(Transform parent, string caption, string value, float x, float y,
            float w, float h, bool dark = false)
        {
            var card = CardPanel(parent, caption, x, y, w, h, dark);
            Label(card, caption, 24, 18, w - 48, 28, 17, dark ? Mint : Muted);
            Label(card, value, 24, 54, w - 48, h - 68, 38, dark ? Paper : Ink, true);
        }
    }
}
