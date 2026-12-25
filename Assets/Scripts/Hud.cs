// 화면 위 글자와 버튼. 예시 화면(가로 390 기준)과 같은 배치.
using System;
using Haedamho.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Haedamho
{
    public class Hud : MonoBehaviour
    {
        static readonly Color Dark = new Color32(7, 20, 28, 230), Cream = new Color32(244, 241, 232, 255), Ink = new Color32(16, 48, 61, 255), Gold = new Color32(255, 200, 61, 255),
            Green = new Color32(94, 214, 138, 255), Red = new Color32(255, 107, 87, 255), Sky = new Color32(127, 228, 255, 255);

        public Stick stick;
        public Action press, release, home, enter, next, restart, auto, quality;

        SeaSim s;
        Font font;
        Sprite round, circle, ring, arrowSprite;
        RectTransform root, durFill, tenBand, tenMark, powFill, arrow;
        GameObject bagG, distG, top, guide, tension, bite, warn, msg, tip, auton, act, gauge, card, end, enterB, title;
        Text durT, bagT, homeT, guideT, tenT, distT, warnT, msgT, tipT, autoT, actT, cardT, cardS, endT, endS, fpsT, qualT;
        Image durI, actI, actE, autoI, arrowI, riskI;
        Rect safe;

        public void Build(SeaSim sim)
        {
            s = sim;
            font = Resources.Load<Font>("Fonts/NanumGothic-Bold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            round = RoundSprite(); circle = CircleSprite(); ring = RingSprite(); arrowSprite = ArrowSprite();

            if (EventSystem.current == null) { var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)); es.transform.SetParent(transform, false); }
            // 스페이스가 마지막에 누른 버튼까지 같이 누르지 않게
            if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;
            var cv = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); cv.transform.SetParent(transform, false);
            var canvas = cv.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(390, 760); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root = Box("안전 영역", (RectTransform)cv.transform, 0, 0, 1, 1); Fill(root);

            // 위: 내구도 / 잡은 수, 화질, 귀환
            top = Panel("위", root, new Vector2(.5f, 1), 0, -12, 358, 54, Dark).gameObject;
            Label(top.transform, "1. 마을 앞바다 · 배 내구도", 14, Color.white, TextAnchor.MiddleLeft, 14, 26, 220, 20);
            durT = Label(top.transform, "", 14, Color.white, TextAnchor.MiddleRight, 224, 26, 120, 20);
            var bar = Panel("막대", top.transform, new Vector2(0, 0), 14, 10, 330, 9, new Color(1, 1, 1, .25f), 4.5f);
            durI = Panel("남은 내구도", bar, new Vector2(0, 0), 0, 0, 330, 9, Green, 4.5f).GetComponent<Image>(); durFill = (RectTransform)durI.transform;
            var bagP = Panel("잡은 수", root, new Vector2(0, 1), 16, -74, 60, 44, Dark); bagT = Label(bagP, "", 14, Color.white, TextAnchor.MiddleCenter, 0, 0, 60, 44); bagG = bagP.gameObject;
            homeT = Button("귀환", root, new Vector2(1, 1), -16, -74, 80, 44, Cream, Ink, 14, delegate { if (home != null) home(); });
            qualT = Button("화질", root, new Vector2(0, 1), 84, -74, 100, 44, Dark, Color.white, 13, delegate { if (quality != null) quality(); });
            fpsT = Label(root, "", 12, Color.white, TextAnchor.MiddleLeft, 0, 0, 70, 44); Place(fpsT.rectTransform, new Vector2(0, 1), 194, -74, 70, 44); fpsT.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .7f);

            guide = Panel("안내", root, new Vector2(0, 1), 16, -126, 190, 38, Dark).gameObject;
            var ar = new GameObject("화살표", typeof(RectTransform), typeof(Image)); ar.transform.SetParent(guide.transform, false); arrow = (RectTransform)ar.transform; arrowI = ar.GetComponent<Image>(); arrowI.sprite = arrowSprite; arrowI.raycastTarget = false;
            arrow.anchorMin = arrow.anchorMax = new Vector2(0, .5f); arrow.anchoredPosition = new Vector2(22, 0); arrow.sizeDelta = new Vector2(22, 22);
            guideT = Label(guide.transform, "", 14, Color.white, TextAnchor.MiddleLeft, 42, 0, 140, 38);

            // 줄다리기
            tension = Panel("줄다리기", root, new Vector2(.5f, 1), 0, -74, 358, 92, Dark, 14).gameObject;
            riskI = tension.GetComponent<Image>();
            Label(tension.transform, "줄 장력", 14, Color.white, TextAnchor.MiddleLeft, 16, 62, 120, 22);
            tenT = Label(tension.transform, "", 14, Color.white, TextAnchor.MiddleRight, 142, 62, 200, 22);
            var track = Panel("줄", tension.transform, new Vector2(0, 0), 16, 28, 326, 20, new Color(1, 1, 1, .18f), 8);
            tenBand = Panel("초록 칸", track, new Vector2(0, 0), 0, 0, 100, 20, Green, 5); tenMark = Panel("바늘", track, new Vector2(0, 0), 0, -6, 6, 32, Color.white, 3);
            tenMark.pivot = new Vector2(.5f, 0);
            Label(tension.transform, "느슨하면 놓침", 12, new Color(1, 1, 1, .8f), TextAnchor.MiddleLeft, 16, 5, 120, 18); Label(tension.transform, "팽팽하면 끊김", 12, new Color(1, 1, 1, .8f), TextAnchor.MiddleRight, 222, 5, 120, 18);

            distG = Panel("거리", root, new Vector2(0, 0), 16, 44, 130, 76, Dark, 14).gameObject; Label(distG.transform, "배까지 남은 거리", 13, Color.white, TextAnchor.MiddleLeft, 14, 46, 110, 20); distT = Label(distG.transform, "", 26, Color.white, TextAnchor.MiddleLeft, 14, 10, 110, 34);
            bite = Round("입질", root, new Vector2(.5f, 1), 0, -200, 68, Gold).gameObject; Label(bite.transform, "!", 42, new Color32(150, 30, 20, 255), TextAnchor.MiddleCenter, 0, 0, 68, 68);
            warn = Panel("돌풍", root, new Vector2(.5f, 1), 0, -200, 270, 74, Dark, 16).gameObject; warnT = Label(warn.transform, "", 22, Color.white, TextAnchor.MiddleCenter, 0, 32, 270, 34);
            Label(warn.transform, "제때 닻을 내리면 피해가 절반이에요", 13, Color.white, TextAnchor.MiddleCenter, 0, 10, 270, 20);
            msg = Panel("알림", root, new Vector2(.5f, 1), 0, -206, 270, 44, new Color32(7, 20, 28, 244)).gameObject; msgT = Label(msg.transform, "", 16, Color.white, TextAnchor.MiddleCenter, 0, 0, 270, 44);
            tip = Panel("도움말", root, new Vector2(.5f, 0), 0, 196, 320, 34, new Color32(7, 20, 28, 218), 10).gameObject; tipT = Label(tip.transform, "", 13, Color.white, TextAnchor.MiddleCenter, 0, 0, 320, 34);

            // 아래: 조이스틱, 자동 전진, 큰 버튼
            var st = Round("조이스틱", root, new Vector2(0, 0), 24, 40, 128, new Color32(7, 20, 28, 178)); st.GetComponent<Image>().raycastTarget = true; stick = st.gameObject.AddComponent<Stick>();
            var kn = Round("손잡이", st, new Vector2(.5f, .5f), 0, 0, 56, Cream); kn.anchorMin = kn.anchorMax = kn.pivot = new Vector2(.5f, .5f); kn.anchoredPosition = Vector2.zero; stick.knob = kn;
            autoT = Button("자동 전진\n꺼짐", root, new Vector2(0, 0), 161, 76, 84, 56, Dark, Color.white, 14, delegate { if (auto != null) auto(); }); auton = autoT.transform.parent.gameObject; autoI = auton.GetComponent<Image>();
            var a = Round("큰 버튼", root, new Vector2(1, 0), -20, 44, 116, Dark); a.GetComponent<Image>().raycastTarget = true; act = a.gameObject; actI = a.GetComponent<Image>(); actT = Label(a, "", 18, Color.white, TextAnchor.MiddleCenter, 0, 0, 116, 116);
            var hb = act.AddComponent<HoldButton>(); hb.down = delegate { if (press != null) press(); }; hb.up = delegate { if (release != null) release(); };
            enterB = Button("마을로 들어가기", root, new Vector2(1, 0), -16, 176, 134, 44, Color.white, Ink, 14, delegate { if (enter != null) enter(); }).transform.parent.gameObject;
            gauge = Panel("던지는 힘", root, new Vector2(1, 0), -146, 48, 16, 108, Dark, 8).gameObject; powFill = Panel("힘", gauge.transform, new Vector2(0, 0), 3, 3, 10, 0, Gold, 5); Ring(st, 128); Ring(a, 116); actE = a.Find("테두리").GetComponent<Image>();

            // 잡은 물고기, 끝난 화면
            card = Panel("잡은 물고기", root, new Vector2(.5f, 0), 0, 40, 340, 170, Cream, 20).gameObject; cardT = Label(card.transform, "", 24, Ink, TextAnchor.MiddleCenter, 0, 112, 340, 36); cardS = Label(card.transform, "", 15, Ink, TextAnchor.MiddleCenter, 0, 84, 340, 24);
            Button("계속 낚시하기", card.transform, new Vector2(.5f, 0), 0, 18, 300, 50, Ink, Color.white, 16, delegate { if (next != null) next(); });
            end = Panel("끝", root, new Vector2(.5f, .5f), 0, 0, 330, 300, Cream, 22).gameObject; endT = Label(end.transform, "", 24, Ink, TextAnchor.MiddleCenter, 0, 238, 330, 40); endS = Label(end.transform, "", 15, Ink, TextAnchor.UpperCenter, 15, 84, 300, 146);
            Button("다시 출항하기", end.transform, new Vector2(.5f, 0), 0, 20, 290, 50, Ink, Color.white, 16, delegate { if (restart != null) restart(); });
            end.GetComponent<RectTransform>().pivot = new Vector2(.5f, .5f);
        }

        public void Refresh(bool autoOn, float fps, bool low)
        {
            if (safe != Screen.safeArea) { safe = Screen.safeArea; root.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height); root.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height); root.offsetMin = root.offsetMax = Vector2.zero; }
            bool sail = s.mode == Mode.Sail, w = s.GustWarning, caught = s.mode == Mode.Caught, over = s.mode == Mode.Over || s.mode == Mode.Arrive, play = !caught && !over;
            float q = Mathf.Clamp01(s.dur / s.opt.maxDur);
            Set(durT, Mathf.CeilToInt(s.dur) + " / " + Mathf.RoundToInt(s.opt.maxDur)); durFill.sizeDelta = new Vector2(330 * q, 9); durI.color = q < .25f ? Red : q < .5f ? Gold : Green;
            Set(bagT, s.bag.Count + "마리"); Set(fpsT, "초당 " + Mathf.RoundToInt(fps) + "장"); Set(qualT, low ? "화질 가볍게" : "화질 높게");
            Show(homeT.transform.parent.gameObject, sail); Set(homeT, s.returning ? "귀환 취소" : "귀환");
            bool g = sail && !w && !s.near; Show(guide, g);
            if (g)
            {
                arrow.localRotation = Quaternion.Euler(0, 0, s.GoalAngle * Mathf.Rad2Deg); arrowI.color = s.returning ? Sky : s.school != null ? new Color32(255, 157, 77, 255) : (Color)Gold;
                Set(guideT, (s.returning ? "마을 워프 " : s.school != null ? "물고기 떼 " : "낚시 포인트 ") + Mathf.RoundToInt(s.GoalDistance) + "m" + (s.school != null && !s.returning ? " · " + Mathf.CeilToInt(s.school.t) + "초" : ""));
            }
            bool pull = s.mode == Mode.Pull; Show(tension, pull); Show(distG, pull); Show(bagG, play && !pull); Show(qualT.transform.parent.gameObject, play && !pull); Show(fpsT.gameObject, play && !pull); Show(top, play);
            if (s.mode == Mode.Pull)
            {
                tenBand.anchoredPosition = new Vector2(326 * s.lo, 0); tenBand.sizeDelta = new Vector2(326 * (s.hi - s.lo), 20); tenMark.anchoredPosition = new Vector2(326 * Mathf.Clamp(s.ten, .01f, .99f), -6);
                bool risk = s.edgeTime > 0 || s.offTime > 2; riskI.color = risk ? new Color32(120, 30, 22, 225) : s.offTime > .8f ? new Color32(110, 74, 16, 215) : (Color32)Dark;
                Set(tenT, s.offTime > 2 ? "놓치기 직전이에요" : s.offTime > .8f ? "벗어났어요" : s.ten < s.lo ? "느슨해요" : s.ten > s.hi ? "너무 팽팽해요" : "좋아요"); Set(distT, Mathf.CeilToInt(s.dist) + "m");
            }
            Show(bite, s.mode == Mode.Bite); Show(warn, w); if (w) Set(warnT, "돌풍 " + Mathf.Max(1, Mathf.CeilToInt(3 - s.gustClock)) + "초 전");
            Show(msg, play && !w && s.msg != ""); if (s.msg != "") Set(msgT, s.msg);
            string t = !play || w ? "" : sail ? (s.near ? (s.school != null ? "물고기 떼예요! " + s.school.n + "마리까지 금방 물어요" : "물고기가 보여요") : s.returning ? "워프 10m 안에서 마을로 들어갈 수 있어요" : autoOn ? "방향만 조종하세요" : "누르고 있으면 계속 나아가요")
                : s.mode == Mode.Aim ? "손을 떼면 날아가요" : s.mode == Mode.Wait ? "찌가 가라앉을 때까지 기다리세요" : s.mode == Mode.Pull ? "누르면 오른쪽, 떼면 왼쪽 · 초록 칸을 따라가세요" : "";
            bool aim = s.mode == Mode.Aim; bool tp = t != "" && !(s.CanEnter && !s.near); Show(tip, tp); Set(tipT, t); if (tp) { var tr = (RectTransform)tip.transform; tr.sizeDelta = new Vector2(tipT.preferredWidth + 30, 34); tipT.rectTransform.sizeDelta = tr.sizeDelta; } Show(gauge, aim); if (aim) powFill.sizeDelta = new Vector2(10, 102 * s.power);
            Show(stick.gameObject, sail || aim); Show(auton, sail && !w); Set(autoT, autoOn ? "자동 전진\n켜짐" : "자동 전진\n꺼짐"); autoI.color = autoOn ? Gold : Dark; autoT.color = autoOn ? new Color32(43, 32, 0, 255) : (Color32)Color.white;
            Show(act, play); Show(enterB, s.CanEnter && !s.near);
            Set(actT, w ? "닻\n내리기" : sail ? (s.near ? "찌\n던지기" : "앞으로\n가기") : aim ? "떼면\n던지기" : s.mode == Mode.Bite ? "지금\n당기기" : s.mode == Mode.Wait || s.mode == Mode.Fly ? "기다리기" : "당기기");
            bool hot = w || (sail && s.near) || aim || s.mode == Mode.Bite || s.mode == Mode.Pull; actI.color = hot ? Gold : Dark; actE.color = hot ? Color.white : new Color(1, 1, 1, .75f); actT.color = hot ? new Color32(43, 32, 0, 255) : (Color32)Color.white;
            Show(card, caught && s.tm > .5f); if (caught && s.current != null) { Set(cardT, s.current.name); Set(cardS, s.current.grade + "등급 " + FishTable.GradeName[s.current.grade] + " · " + s.current.length.ToString("0.0") + "cm"); }
            Show(end, over && s.tm > .6f);
            if (over)
            {
                Set(endT, s.mode == Mode.Over ? "배가 침몰했어요" : "마을에 돌아왔어요"); string l = "";
                if (s.mode == Mode.Over) l = "이번에 잡은 " + s.bag.Count + "마리를 잃었어요";
                else { l = "이번에 잡은 물고기 " + s.bag.Count + "마리"; for (int i = 0; i < Mathf.Min(6, s.bag.Count); i++) l += "\n" + s.bag[i].name + " " + s.bag[i].length.ToString("0.0") + "cm"; if (s.bag.Count > 6) l += "\n그 밖에 " + (s.bag.Count - 6) + "마리"; }
                Set(endS, l);
            }
        }

        static void Set(Text t, string v) { if (t.text != v) t.text = v; }
        static void Show(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }

        static RectTransform Box(string n, Transform p, float x, float y, float w, float h) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false); return (RectTransform)g.transform; }
        static void Fill(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        // 기준점과 같은 쪽 모서리에서 x, y만큼
        static void Place(RectTransform r, Vector2 anchor, float x, float y, float w, float h) { r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); }

        RectTransform Panel(string n, Transform p, Vector2 anchor, float x, float y, float w, float h, Color c, float radius = 12)
        {
            var r = Box(n, p, 0, 0, w, h); Place(r, anchor, x, y, w, h); var i = r.gameObject.AddComponent<Image>(); i.sprite = round; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 24f / radius; i.color = c; i.raycastTarget = false; return r;
        }
        RectTransform Round(string n, Transform p, Vector2 anchor, float x, float y, float d, Color c)
        {
            var r = Box(n, p, 0, 0, d, d); Place(r, anchor, x, y, d, d); var i = r.gameObject.AddComponent<Image>(); i.sprite = circle; i.color = c; i.raycastTarget = false; return r;
        }
        // 둥근 버튼의 흰 테두리
        void Ring(RectTransform p, float d) { var r = Round("테두리", p, Vector2.zero, 0, 0, d, new Color(1, 1, 1, .75f)); r.GetComponent<Image>().sprite = ring; }
        Text Label(Transform p, string v, int size, Color c, TextAnchor al, float x, float y, float w, float h)
        {
            var r = Box("글자", p, 0, 0, w, h); Place(r, Vector2.zero, x, y, w, h); var t = r.gameObject.AddComponent<Text>(); t.font = font; t.fontSize = size; t.color = c; t.alignment = al; t.text = v; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
        }
        Text Button(string v, Transform p, Vector2 anchor, float x, float y, float w, float h, Color bg, Color fg, int size, UnityEngine.Events.UnityAction go)
        {
            var r = Panel(v.Replace("\n", " "), p, anchor, x, y, w, h, bg); var i = r.GetComponent<Image>(); i.raycastTarget = true; var b = r.gameObject.AddComponent<UnityEngine.UI.Button>(); b.targetGraphic = i; b.onClick.AddListener(go);
            return Label(r, v, size, fg, TextAnchor.MiddleCenter, 0, 0, w, h);
        }

        static Sprite Draw(int n, Func<float, float, float> inside, Vector4 border)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(inside(x + .5f, y + .5f)) * 255));
            t.SetPixels32(px); t.Apply(false, true); return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, border);
        }
        static Sprite RoundSprite() { return Draw(64, (x, y) => { float dx = Mathf.Max(24 - x, x - 40, 0), dy = Mathf.Max(24 - y, y - 40, 0); return 24.5f - Mathf.Sqrt(dx * dx + dy * dy); }, new Vector4(24, 24, 24, 24)); }
        static Sprite CircleSprite() { return Draw(256, (x, y) => 128f - Mathf.Sqrt((x - 128) * (x - 128) + (y - 128) * (y - 128)), Vector4.zero); }
        static Sprite RingSprite() { return Draw(256, (x, y) => { float d = Mathf.Sqrt((x - 128) * (x - 128) + (y - 128) * (y - 128)); return Mathf.Min(128 - d, d - 122.5f); }, Vector4.zero); }
        static Sprite ArrowSprite() { return Draw(64, (x, y) => { float w = (60 - y) * .48f, a = w - Mathf.Abs(x - 32), notch = y - 6 - (24 - Mathf.Abs(x - 32)) * .55f; return Mathf.Min(a, notch); }, Vector4.zero); }
    }
}
