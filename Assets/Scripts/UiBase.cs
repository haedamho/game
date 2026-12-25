// 화면 칸, 글자, 버튼을 코드로 만드는 도구. 바다 화면과 마을 화면이 같이 쓴다.
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Haedamho
{
    public class UiBase : MonoBehaviour
    {
        protected static readonly Color Dark = new Color32(7, 20, 28, 230), Cream = new Color32(247, 245, 238, 255), Ink = new Color32(16, 48, 61, 255), Gold = new Color32(255, 200, 61, 255), OnGold = new Color32(43, 32, 0, 255),
            Green = new Color32(94, 214, 138, 255), Red = new Color32(255, 107, 87, 255), Sky = new Color32(127, 228, 255, 255), Sub = new Color32(72, 96, 106, 255), Line = new Color32(221, 216, 203, 255), Off = new Color32(213, 209, 194, 255), OffInk = new Color32(92, 102, 106, 255), Soft = new Color32(228, 225, 213, 255), Card = new Color32(235, 232, 220, 255);
        protected static Font font;
        protected static Sprite round, circle, ring, arrowSprite, frameSprite, glowSprite;
        /// 튜토리얼이 가리킬 버튼들
        protected static readonly System.Collections.Generic.Dictionary<string, RectTransform> Marks = new System.Collections.Generic.Dictionary<string, RectTransform>();
        protected static Text Mark(string k, Text button) { Marks[k] = (RectTransform)button.transform.parent; return button; }
        protected static Texture2D thumbs, baitPics;
        protected RectTransform root;
        Rect safe;

        protected void MakeCanvas(string name, int order)
        {
            if (font == null) font = Resources.Load<Font>("Fonts/NanumGothic-Bold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (round == null) { round = RoundSprite(); circle = CircleSprite(); ring = RingSprite(); arrowSprite = ArrowSprite(); frameSprite = Draw(64, (x, y) => { float d = Edge(x, y); return Mathf.Min(d, 5.5f - d); }, new Vector4(24, 24, 24, 24)); glowSprite = Draw(64, (x, y) => { float d = (Edge(x, y) - 12) / 6; return Mathf.Exp(-d * d) * .95f; }, new Vector4(28, 28, 28, 28)); }
            if (thumbs == null) { thumbs = Resources.Load<Texture2D>("HM/thumbs"); baitPics = Resources.Load<Texture2D>("HM/baits"); }
            if (EventSystem.current == null) { var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)); es.transform.SetParent(transform, false); }
            // 스페이스가 마지막에 누른 버튼까지 같이 누르지 않게
            if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;
            var cv = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); cv.transform.SetParent(transform, false);
            var canvas = cv.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(390, 760); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root = Box("안전 영역", (RectTransform)cv.transform, 0, 0, 1, 1); Fill(root);
        }

        protected void FitSafe()
        {
            if (safe == Screen.safeArea) return; safe = Screen.safeArea;
            root.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height); root.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height); root.offsetMin = root.offsetMax = Vector2.zero;
        }

        /// 물고기 작은 그림. dim이면 그림자만 보인다.
        protected RawImage Thumb(Transform p, int n, float x, float y, float w, bool dim = false)
        {
            var r = Box("그림", p, 0, 0, w, w * .65f); Place(r, new Vector2(0, 1), x, y, w, w * .65f); var i = r.gameObject.AddComponent<RawImage>(); i.texture = thumbs; i.raycastTarget = false;
            i.uvRect = new Rect((n % 7) / 7f, 1 - (n / 7 + 1) / 10f, 1 / 7f, 1 / 10f); i.color = dim ? new Color(0, 0, 0, .3f) : Color.white; return i;
        }
        protected RawImage BaitPic(Transform p, int k, Vector2 anchor, float x, float y, float w)
        {
            var r = Box("찌 그림", p, 0, 0, w, w * 4 / 3); Place(r, anchor, x, y, w, w * 4 / 3); var i = r.gameObject.AddComponent<RawImage>(); i.texture = baitPics; i.raycastTarget = false; i.uvRect = new Rect(k * .25f, 0, .25f, 1); return i;
        }

        protected static void Set(Text t, string v) { if (t.text != v) t.text = v; }
        protected static void Show(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }

        protected static RectTransform Box(string n, Transform p, float x, float y, float w, float h) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false); return (RectTransform)g.transform; }
        protected static void Fill(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        // 기준점과 같은 쪽 모서리에서 x, y만큼
        protected static void Place(RectTransform r, Vector2 anchor, float x, float y, float w, float h) { r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); }

        protected RectTransform Panel(string n, Transform p, Vector2 anchor, float x, float y, float w, float h, Color c, float radius = 12)
        {
            var r = Box(n, p, 0, 0, w, h); Place(r, anchor, x, y, w, h); var i = r.gameObject.AddComponent<Image>(); i.sprite = round; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 24f / radius; i.color = c; i.raycastTarget = false; return r;
        }
        protected RectTransform Round(string n, Transform p, Vector2 anchor, float x, float y, float d, Color c)
        {
            var r = Box(n, p, 0, 0, d, d); Place(r, anchor, x, y, d, d); var i = r.gameObject.AddComponent<Image>(); i.sprite = circle; i.color = c; i.raycastTarget = false; return r;
        }
        // 둥근 버튼의 흰 테두리
        protected void Ring(RectTransform p, float d) { var r = Round("테두리", p, Vector2.zero, 0, 0, d, new Color(1, 1, 1, .75f)); r.GetComponent<Image>().sprite = ring; }
        protected Text Label(Transform p, string v, int size, Color c, TextAnchor al, float x, float y, float w, float h)
        {
            var r = Box("글자", p, 0, 0, w, h); Place(r, Vector2.zero, x, y, w, h); var t = r.gameObject.AddComponent<Text>(); t.font = font; t.fontSize = size; t.color = c; t.alignment = al; t.text = v; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
        }
        protected Text Button(string v, Transform p, Vector2 anchor, float x, float y, float w, float h, Color bg, Color fg, int size, UnityEngine.Events.UnityAction go)
        {
            var r = Panel(v.Replace("\n", " "), p, anchor, x, y, w, h, bg); var i = r.GetComponent<Image>(); i.raycastTarget = true; var b = r.gameObject.AddComponent<UnityEngine.UI.Button>(); b.targetGraphic = i; b.onClick.AddListener(delegate { Sfx.Play("tap", .7f); }); b.onClick.AddListener(go);
            return Label(r, v, size, fg, TextAnchor.MiddleCenter, 0, 0, w, h);
        }

        /// 가로줄 세 개짜리 메뉴 단추
        protected GameObject MenuButton(Transform p, Vector2 anchor, float x, float y, float w, float h, Color bg, Color fg, UnityEngine.Events.UnityAction go)
        {
            var g = Button("", p, anchor, x, y, w, h, bg, fg, 14, go).transform.parent.gameObject; g.name = "메뉴";
            for (int i = -1; i < 2; i++) Panel("줄", g.transform, new Vector2(.5f, .5f), 0, i * 6.5f, 20, 2.6f, fg, 1.3f);
            return g;
        }

        static Sprite Draw(int n, Func<float, float, float> inside, Vector4 border)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(inside(x + .5f, y + .5f)) * 255));
            t.SetPixels32(px); t.Apply(false, true); return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, border);
        }
        static float Edge(float x, float y) { float dx = Mathf.Max(24 - x, x - 40, 0), dy = Mathf.Max(24 - y, y - 40, 0); return 24.5f - Mathf.Sqrt(dx * dx + dy * dy); }
        static Sprite RoundSprite() { return Draw(64, (x, y) => { float dx = Mathf.Max(24 - x, x - 40, 0), dy = Mathf.Max(24 - y, y - 40, 0); return 24.5f - Mathf.Sqrt(dx * dx + dy * dy); }, new Vector4(24, 24, 24, 24)); }
        static Sprite CircleSprite() { return Draw(256, (x, y) => 128f - Mathf.Sqrt((x - 128) * (x - 128) + (y - 128) * (y - 128)), Vector4.zero); }
        static Sprite RingSprite() { return Draw(256, (x, y) => { float d = Mathf.Sqrt((x - 128) * (x - 128) + (y - 128) * (y - 128)); return Mathf.Min(128 - d, d - 122.5f); }, Vector4.zero); }
        static Sprite ArrowSprite() { return Draw(64, (x, y) => { float w = (60 - y) * .48f, a = w - Mathf.Abs(x - 32), notch = y - 6 - (24 - Mathf.Abs(x - 32)) * .55f; return Mathf.Min(a, notch); }, Vector4.zero); }
    }
}
