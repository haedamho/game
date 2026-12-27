// 마을 화면: 위쪽 정보, 건물 누르기, 상점·대장간·선착장·수족관 창, 도감, 오늘의 의뢰.
// 바뀔 때마다 창 안쪽을 다시 만든다(매 프레임이 아니다).
using System;
using System.Collections.Generic;
using System.Linq;
using Haedamho.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Haedamho
{
    public class DragArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<Vector2> drag; public Action<bool> grab; public Action<float> pinch; float last;
        public void OnPointerDown(PointerEventData e) { last = 0; if (grab != null) grab(true); }
        public void OnPointerUp(PointerEventData e) { last = 0; if (grab != null) grab(false); }
        public void OnDrag(PointerEventData e)
        {
            if (Input.touchCount > 1) { float d = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position); if (last > 5 && d > 5 && pinch != null) pinch(last / d); last = d; return; }
            last = 0; float k = 390f / Mathf.Max(1, Screen.width); if (drag != null) drag(e.delta * k);
        }
    }

    public class TownUi : UiBase
    {
        public Action depart, save, onSell, onPut, quality; public Action<bool> onForge; public Func<string> qualityName;
        public bool tut;                     // 튜토리얼 중
        public int Tab { get { return tab; } }
        public bool TownReady { get { return place == "town" && view.AlmostThere; } }
        /// 도감, 의뢰, 설정, 메뉴, 알림 창이 떠 있는지
        public bool Covered { get { return dexG.activeSelf || questG.activeSelf || setG.activeSelf || cardG.activeSelf || menuG.activeSelf || accG.activeSelf; } }
        public Action<string> go;            // 마을 안에서 자리를 옮긴다
        public Action dexClosed;
        public string place = "town";
        public bool DexOpen { get { return dexG != null && (dexG.activeSelf || setG.activeSelf || menuG.activeSelf || accG.activeSelf); } }
        public bool Busy { get { return forging; } }

        GameRules g; TownView view;
        RectTransform sheet, content, foot, tabs;
        ScrollRect scroll; GameObject bar, hits, dragG, dexG, questG, cardG, bubble, toastG, questB, dot, closeB, resultG, menuBtn, setG, menuG, accG;
        Text lvT, goldT, titleT, bubbleT, toastT, questT, chevT, resT, resS; RectTransform xpBar; Image resI;
        readonly Dictionary<string, RectTransform> hit = new Dictionary<string, RectTransform>();
        int tab, dexGrade = 1, eventSec = -1; bool shut, forging, dirty = true, busyTap; float bubT, toastLeft, sheetY, resLeft, soldAt = -9; string bubWait; int bubPose; float y; Canvas cv; QuestItem warnQ; Image veil; float veilA; bool veilOn; Action veilGo;

        static readonly Dictionary<string, float> SheetH = new Dictionary<string, float> { { "shop", 528 }, { "smith", 470 }, { "pier", 506 }, { "aqua", 476 } };
        static readonly Dictionary<string, string> Title = new Dictionary<string, string> { { "shop", "상점" }, { "smith", "대장간" }, { "pier", "선착장" }, { "aqua", "수족관" } };
        static string N(double v) { return Math.Floor(v).ToString("#,0"); }

        public void Build(GameRules rules, TownView v)
        {
            g = rules; view = v; MakeCanvas("마을 화면", 1); cv = root.parent.GetComponent<Canvas>();
            // 수족관을 돌려 보는 바닥
            var da = Panel("돌려 보기", root, Vector2.zero, 0, 0, 10, 10, new Color(0, 0, 0, 0)); Fill(da); da.GetComponent<Image>().raycastTarget = true; dragG = da.gameObject;
            var d = dragG.AddComponent<DragArea>(); d.drag = delegate(Vector2 q) { view.Turn(q.x, -q.y); }; d.grab = delegate(bool on) { view.grab = on; }; d.pinch = delegate(float k) { view.Zoom(k); };
            // 건물 누르는 칸
            hits = Box("건물", root, 0, 0, 1, 1).gameObject; Fill((RectTransform)hits.transform);
            foreach (var k in TownView.Places)
            {
                string key = k; var q = Panel(Title[k], hits.transform, Vector2.zero, 0, 0, 100, 100, new Color(0, 0, 0, 0)); q.GetComponent<Image>().raycastTarget = true; hit[k] = q; Marks["town_" + k] = q;
                var h = q.gameObject.AddComponent<HoldButton>(); h.down = delegate { view.pressed = true; view.pressedPlace = key; }; h.up = delegate { view.pressed = false; };
                var b = q.gameObject.AddComponent<Button>(); b.targetGraphic = q.GetComponent<Image>(); b.onClick.AddListener(delegate { if (!busyTap) { Sfx.Play("tap", .7f); Open(key); } });
            }

            hit["shop"].SetAsLastSibling(); hit["smith"].SetAsLastSibling();

            bar = Box("위", root, 0, 0, 1, 1).gameObject; Fill((RectTransform)bar.transform);
            var lv = Panel("레벨", bar.transform, new Vector2(0, 1), 16, -12, 90, 44, Dark); lvT = Label(lv, "", 15, Color.white, TextAnchor.MiddleLeft, 14, 16, 70, 22); var xb = Panel("경험치", lv, Vector2.zero, 14, 9, 62, 5, new Color(1, 1, 1, .3f), 2.5f); xpBar = Panel("찬 만큼", xb, Vector2.zero, 0, 0, 5, 5, Gold, 2.5f);
            var gd = Panel("골드", bar.transform, new Vector2(0, 1), 112, -12, 118, 44, Dark); Round("동전", gd, new Vector2(0, .5f), 13, 0, 15, Gold); goldT = Label(gd, "", 15, Color.white, TextAnchor.MiddleLeft, 35, 0, 80, 44);
            menuBtn = MenuButton(bar.transform, new Vector2(1, 1), -16, -12, 52, 44, Cream, Ink, delegate { OpenMenu(); });
            closeB = Mark("close", Button("X", bar.transform, new Vector2(1, 1), -16, -12, 44, 44, Cream, Ink, 18, delegate { Open("town"); })).transform.parent.gameObject;
            questT = Button("의뢰", bar.transform, new Vector2(0, 1), 16, -64, 122, 44, Cream, Ink, 14, delegate { OpenQuest(); }); questB = questT.transform.parent.gameObject; dot = Round("받을 보상", questB.transform, new Vector2(1, 1), 4, 4, 14, Red).gameObject;
            bubble = Panel("말풍선", root, new Vector2(0, 1), 14, -70, 214, 60, Color.white, 16).gameObject; bubbleT = Label(bubble.transform, "", 14, Ink, TextAnchor.MiddleLeft, 14, 0, 188, 60); bubbleT.horizontalOverflow = HorizontalWrapMode.Wrap;
            var tail = Round("꼬리", bubble.transform, new Vector2(1, .5f), 0, 0, 14, Color.white); tail.pivot = new Vector2(.5f, .5f); tail.anchoredPosition = new Vector2(4, 0); tail.localRotation = Quaternion.Euler(0, 0, -90); tail.GetComponent<Image>().sprite = arrowSprite;

            sheet = Panel("창", root, new Vector2(.5f, 0), 0, 0, 390, 528, Cream, 24); sheet.GetComponent<Image>().raycastTarget = true; Panel("아래 여백", sheet, new Vector2(.5f, 0), 0, -90, 390, 130, Cream, 1).GetComponent<Image>().sprite = null; Panel("손잡이", sheet, new Vector2(.5f, 1), 0, -8, 44, 5, Off, 2.5f);
            titleT = Label(sheet, "", 20, Ink, TextAnchor.MiddleLeft, 0, 0, 300, 44); Place(titleT.rectTransform, new Vector2(0, 1), 20, -16, 300, 44);
            chevT = Button("내리기", sheet, new Vector2(1, 1), -12, -16, 72, 44, Cream, Sub, 13, delegate { if (forging) return; shut = !shut; bubble.SetActive(false); bubT = 0; });
            tabs = Panel("고르기", sheet, new Vector2(.5f, 1), 0, -64, 358, 50, Soft, 14);
            var vp = Box("목록 칸", sheet, 0, 0, 1, 1); vp.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0); vp.gameObject.AddComponent<RectMask2D>(); scroll = vp.gameObject.AddComponent<ScrollRect>(); content = Box("목록", vp, 0, 0, 1, 1); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1); scroll.content = content; scroll.viewport = vp; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
            foot = Box("아래", sheet, 0, 0, 1, 1);

            var rs = Panel("강화 결과", root, new Vector2(.5f, 0), 0, 140, 300, 92, Gold, 20); resultG = rs.gameObject; resI = rs.GetComponent<Image>(); resT = Label(rs, "", 25, OnGold, TextAnchor.MiddleCenter, 0, 40, 300, 38); resS = Label(rs, "", 14, OnGold, TextAnchor.MiddleCenter, 0, 14, 300, 22);
            dexG = Full("도감 창"); questG = Full("의뢰 창"); setG = Full("설정 창"); setG.SetActive(false); accG = Full("계정 창"); accG.GetComponent<Image>().color = new Color(.03f, .08f, .11f, .7f); accG.SetActive(false); menuG = Full("메뉴 바탕"); menuG.GetComponent<Image>().color = new Color(.03f, .08f, .11f, .45f); menuG.AddComponent<Button>().onClick.AddListener(delegate { Sfx.Play("tap", .7f); menuG.SetActive(false); }); menuG.SetActive(false); cardG = Full("알림 창"); cardG.GetComponent<Image>().color = new Color(.03f, .08f, .11f, .72f);
            var ts = Panel("알림", root.parent, new Vector2(.5f, 1), 0, -150, 330, 42, new Color32(7, 20, 28, 244)); toastG = ts.gameObject; toastT = Label(ts, "", 14, Color.white, TextAnchor.MiddleCenter, 0, 0, 330, 42);
            veil = Full("가림막").GetComponent<Image>(); veil.color = new Color(.02f, .07f, .10f, 0); veil.gameObject.SetActive(false);
            dexG.SetActive(false); questG.SetActive(false); cardG.SetActive(false); resultG.SetActive(false); toastG.SetActive(false); bubble.SetActive(false);
        }

        GameObject Full(string n) { var r = Panel(n, root.parent, Vector2.zero, 0, 0, 10, 10, Cream, 1); Fill(r); r.GetComponent<Image>().sprite = null; r.GetComponent<Image>().raycastTarget = true; return r.gameObject; }

        // ---------- 오가기 ----------
        public void Show(bool on) { root.gameObject.SetActive(on); if (!on) { bubWait = null; toastLeft = 0; toastG.SetActive(false); accG.SetActive(false); setG.SetActive(false); menuG.SetActive(false); questG.SetActive(false); cardG.SetActive(false); dexG.SetActive(false); view.pressed = false; bubble.SetActive(false); bubT = 0; } }

        public void Open(string where)
        {
            if (forging) return; if (place == where && where != "town") return; if (where == "aqua" && !Web.Has("tank")) { Web.Want("tank"); Toast("수족관을 불러오고 있어요. 잠시 뒤에 다시 눌러 주세요", 2.6f); return; } place = where; tab = 0; shut = false; dirty = true; warnQ = null; bubble.SetActive(false); bubT = 0; bubWait = null; content.anchoredPosition = Vector2.zero;
            if (where != "town") { toastLeft = 0; toastG.SetActive(false); }
            if (where != "town") Sfx.Play("open", .8f); else Sfx.Play("close", .8f);
            if (where == "aqua") view.SetTank(g.Tank.f); if (go != null) go(where); sheetY = SheetH.ContainsKey(where) ? SheetH[where] : 0; Greet();
        }
        public void Redraw() { dirty = true; }
        public void Arrive() { AccountChanged(); place = "town"; dirty = true; shut = false; tab = 0; string late; g.Quests(out late); if (late != "") Toast(late, 3.4f); if (g.announce > 0) NewSpot(); }

        void Greet()
        {
            var s = g.s; if (place == "shop") Talk(s.bag.Count == 0 ? "빈손이네요? 찌라도 구경하고 가요." : Pick("어서 와요! 오늘은 뭘 잡아 왔어요?", "왔어요? 싱싱한 녀석으로 보여 줘요.", "마침 잘 왔어요. 비싸게 쳐줄게요!"), 1);
            if (place == "smith") Talk(s.rod >= GameRules.MaxGear ? "더 손볼 데가 없는 낚싯대군. 훌륭해." : Pick("왔나? 낚싯대 이리 줘 보게.", "불이 딱 좋게 달았어. 해 볼 텐가?", "오늘은 왠지 느낌이 좋은데."), 1);
            if (place == "pier") Talk(s.dur < g.MaxDur * .35f ? "배가 많이 상했군. 고치고 나가게." : Pick("바람이 좋군. 어디로 가 볼 텐가?", "어서 오게! 배는 준비됐네.", "오늘 바다는 잔잔하네. 다녀오게."), 1);
        }
        static string Pick(params string[] a) { return a[Random.Range(0, a.Length)]; }

        void Talk(string t, int pose) { if (place == "aqua" || place == "town") { Toast(t); return; } bubWait = t; bubPose = pose; }
        public void Toast(string t, float sec = 2.2f)
        {
            var tr = (RectTransform)toastG.transform; bool full = dexG.activeSelf || questG.activeSelf || setG.activeSelf; Place(tr, new Vector2(.5f, full ? 0 : 1), 0, full ? 70 : -150, 330, 42); // 도감과 의뢰 글을 가리지 않게 아래로
            toastT.text = t; toastLeft = sec; toastG.SetActive(true);
        }
        void Changed() { dirty = true; if (save != null) save(); }

        // 건물끼리 화면에서 겹치는 부분을 나눈다. 가운데 선착장 간판과 묶어 둔 배는 선착장으로 친다.
        Rect Zone(string k)
        {
            var b = view.ScreenBox(k); float w = b.width, l = b.xMin, r = b.xMax; if (k == "shop") r -= w * .15f; if (k == "smith") l += w * .08f; if (k == "pier") r += w * .25f; return Rect.MinMaxRect(l, b.yMin, r, b.yMax);
        }

        /// 화면을 어둡게 덮은 뒤 go를 하고 다시 밝힌다
        public void Fade(Action go) { if (veilGo != null) return; veilGo = go; veilOn = true; veil.gameObject.SetActive(true); }
        public bool Fading { get { return veilGo != null; } }
        public void Lift() { veilA = 1; veil.gameObject.SetActive(true); }

        /// 바다에서도 계속 도는 것: 가림막과 알림
        public void Always(float dt)
        {
            if (veil.gameObject.activeSelf) { veilA = Mathf.MoveTowards(veilA, veilOn ? 1 : 0, Mathf.Min(dt, .05f) * 4.5f); veil.color = new Color(.02f, .07f, .10f, veilA); if (veilOn && veilA >= 1) { veilOn = false; var f = veilGo; veilGo = null; if (f != null) f(); } else if (!veilOn && veilA <= 0) veil.gameObject.SetActive(false); }
            if (toastLeft > 0) { toastLeft -= dt; if (toastLeft <= 0) toastG.SetActive(false); }
            if (g.notice != "") { Toast(g.notice, 2.6f); g.notice = ""; }
        }
        /// 뒤로 가기. 처리했으면 참
        public bool Back() { if (forging || veilGo != null) return true; if (accG.activeSelf) { if (cloud == null || cloud.Clash == null) accG.SetActive(false); return true; } if (dexG.activeSelf) { CloseDex(); return true; } if (setG.activeSelf) { setG.SetActive(false); return true; } if (menuG.activeSelf) { menuG.SetActive(false); return true; } if (cardG.activeSelf) { cardG.SetActive(false); return true; } if (questG.activeSelf) { questG.SetActive(false); return true; } if (root.gameObject.activeSelf && place != "town") { Open("town"); return true; } return false; }

        // ---------- 매 프레임 ----------
        public void Tick(float dt)
        {
            FitSafe(); var s = g.s; bool town = place == "town", inside = !town; busyTap = accG.activeSelf || setG.activeSelf || menuG.activeSelf || dexG.activeSelf || questG.activeSelf || cardG.activeSelf;
            Set(lvT, "Lv." + s.lv); xpBar.sizeDelta = new Vector2(Mathf.Max(5, 62 * Mathf.Clamp01((float)(s.xp / GameRules.Need(s.lv)))), 5); Set(goldT, N(s.gold));
            Show(closeB, inside && !forging); Show(menuBtn, !forging); ((RectTransform)menuBtn.transform).anchoredPosition = new Vector2(inside ? -68 : -16, -12); Show(questB, town); Show(dragG, place == "aqua"); Show(hits, town);
            if (town)
            {
                Set(questT, g.HasQuests && s.q.l.Count == 3 ? "의뢰 " + s.q.l.Count(q => q.t >= q.n) + " / 3" : "의뢰 Lv.5부터"); Show(dot, g.HasQuests && g.QuestReward); float k = 1 / cv.scaleFactor;
                foreach (var p in hit) { var b = Zone(p.Key); Vector2 o = new Vector2(root.rect.xMin, root.rect.yMin), a; RectTransformUtility.ScreenPointToLocalPointInRectangle(root, new Vector2(b.xMin, b.yMin), null, out a); p.Value.anchoredPosition = a - o; p.Value.sizeDelta = new Vector2(b.width * k, b.height * k); }
            }
            Show(sheet.gameObject, inside);
            if (inside)
            {
                float h = Mathf.Min(SheetH[place], root.rect.height - 220), want = forging ? h + 20 : shut ? h - 64 : 0; if (Mathf.Abs(sheet.sizeDelta.y - h) > .5f) { sheet.sizeDelta = new Vector2(390, h); dirty = true; } sheetY += (want - sheetY) * (1 - Mathf.Exp(-dt * 12)); sheet.anchoredPosition = new Vector2(0, -sheetY); view.open = 1 - Mathf.Clamp01(sheetY / Mathf.Max(1, h - 64)); Set(chevT, shut ? "올리기" : "내리기"); bool body = sheetY < h - 72; Show(scroll.gameObject, body); Show(foot.gameObject, body); if (!body) Show(tabs.gameObject, false); else if (place != "smith") Show(tabs.gameObject, true);
                if (place == "shop" && tab == 0 || place == "pier" && tab == 0) { int e = g.EventSeconds; if (e != eventSec) { bool turn = e > eventSec; eventSec = e; if (turn) dirty = true; else if (evTime != null) Set(evTime, EvLeft()); } }
                if (dirty) { dirty = false; Rebuild(); }
            }
            if (bubWait != null && view.Settled) { Set(bubbleT, bubWait); float w = Mathf.Min(214, bubbleT.preferredWidth + 28); bubbleT.rectTransform.sizeDelta = new Vector2(w - 26, 60); float bh = Mathf.Max(40, bubbleT.preferredHeight + 22); var br = (RectTransform)bubble.transform; br.sizeDelta = new Vector2(w, bh); bubbleT.rectTransform.sizeDelta = new Vector2(w - 26, bh); bubble.SetActive(true); bubT = Mathf.Max(2.6f, 1.4f + bubWait.Length * .095f); if (bubPose > 0) view.Say(bubPose, Mathf.Min(2.4f, bubT)); bubWait = null; }
            if (bubT > 0) { bubT -= dt; if (bubT <= 0) bubble.SetActive(false); }
            if (resLeft > 0) { resLeft -= dt; if (resLeft <= 0) { resultG.SetActive(false); forging = false; dirty = true; } }
        }

        // ---------- 창 안쪽 ----------
        Text evTime;
        string EvLeft() { var e = g.Event(); int t = g.EventSeconds; return e.left + " / 10마리 남음 · " + t / 60 + ":" + (t % 60).ToString("00") + " 뒤 바뀌어요"; }
        static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i).gameObject; c.SetActive(false); Destroy(c); } }

        // 목록 위에서부터 아래로 쌓는다
        RectTransform Row(float h, Color c, float radius = 12) { var r = Panel("줄", content, new Vector2(.5f, 1), 0, -y, 358, h, c, radius); y += h; return r; }
        Text T(Transform p, string v, int size, Color c, float x, float top, float w, float h, TextAnchor al = TextAnchor.MiddleLeft) { var t = Label(p, v, size, c, al, 0, 0, w, h); Place(t.rectTransform, new Vector2(0, 1), x, -top, w, h); return t; }
        Text B(Transform p, string v, float x, float top, float w, float h, Color bg, Color fg, int size, UnityEngine.Events.UnityAction go) { return Button(v, p, new Vector2(0, 1), x, -top, w, h, bg, fg, size, go); }
        void Rule(Transform p, float h) { Panel("금", p, new Vector2(.5f, 0), 0, 0, 358, 1, Line, 1); }

        void Rebuild()
        {
            Clear(content); Clear(foot); Clear(tabs); evTime = null; y = 0; string[] tb = place == "shop" ? new[] { "물고기 팔기", "찌 사기" } : place == "pier" ? new[] { "출항", "수리와 강화" } : place == "aqua" ? new[] { "소지품 " + g.s.bag.Count + "마리", "수족관 안 " + g.Tank.f.Count + "마리" } : null;
            tabs.gameObject.SetActive(tb != null); if (tb != null) for (int i = 0; i < 2; i++) { int k = i; Mark("tab" + i, B(tabs, tb[i], 4 + i * 176, 4, 174, 42, tab == i ? Color.white : Soft, Ink, 14, delegate { if (tab == k) return; tab = k; dirty = true; content.anchoredPosition = Vector2.zero; })); }
            Set(titleT, place == "aqua" ? "수족관 " + (g.s.tk + 1) + " · " + g.Tank.f.Count + " / " + g.Tank.cap + "칸" : Title[place]);
            float ft = place == "shop" ? (tab == 0 ? 96 : 0) : place == "smith" ? 72 : place == "pier" ? (tab == 0 ? 126 : 72) : 72;
            foot.anchorMin = foot.anchorMax = foot.pivot = new Vector2(.5f, 0); foot.anchoredPosition = Vector2.zero; foot.sizeDelta = new Vector2(358, ft); if (ft > 0) Panel("금", foot, new Vector2(.5f, 1), 0, 0, 390, 1, Line, 1);
            var vp = (RectTransform)scroll.transform; vp.anchorMin = Vector2.zero; vp.anchorMax = Vector2.one; vp.offsetMin = new Vector2(16, ft + 2); vp.offsetMax = new Vector2(-16, tb != null ? -122 : -62);
            if (place == "shop") { if (tab == 0) SellTab(); else BaitTab(); } else if (place == "smith") SmithTab(); else if (place == "pier") { if (tab == 0) SpotTab(); else FixTab(); } else TankTab();
            content.sizeDelta = new Vector2(0, y + 12);
        }

        Text Wide(string v, bool on, UnityEngine.Events.UnityAction go) { return Button(v, foot, new Vector2(.5f, 0), 0, 14, 358, 50, on ? Gold : Off, on ? OnGold : OffInk, 16, go); }
        string FishSub(Fish f) { return f.S.IsTrash ? (g.s.dex[f.n] > 0 ? "쓰레기" : "도감에 없음 · 쓰레기") : (g.s.dex[f.n] > 0 ? f.S.grade + "등급" : "도감에 없음") + " · " + f.l.ToString("0.0") + "cm"; }
        const int Limit = 60;
        void More(int n) { if (n > Limit) T(Row(36, Cream), "그 밖에 " + (n - Limit) + "마리가 더 있어요", 13, Sub, 0, 0, 358, 36, TextAnchor.MiddleCenter); }
        void NoGold(double miss, string who) { Track.E("no_gold", who); Sfx.Play("lose", .5f); Talk(N(miss) + "골드 " + (who == "shop" ? "모자라요. 물고기 팔 것 없어요?" : who == "pier" ? "모자라는군. 더 벌어 오게." : who == "smith" ? "모자라네. 골드부터 모아 오게." : "모자라요. 조금만 더 모아 주세요!"), 1); }

        void SellTab()
        {
            var s = g.s; var e = g.Event(); var ef = Species.All[e.n];
            if (tut) { }
            else if (e.left > 0)
            {
                bool ok; int lv, at = g.BestSpot(e.n, out ok, out lv); var r = Row(94, Gold, 14); Thumb(r, e.n, 8, -27, 60); T(r, "이벤트 · " + ef.name + " 2배", 15, OnGold, 78, 8, 270, 20);
                T(r, ef.grade + "등급 · 크기에 따라 " + N(2 * g.Price(new Fish { n = e.n, l = ef.min })) + "~" + N(2 * g.Price(new Fish { n = e.n, l = ef.max })) + "골드", 13, OnGold, 78, 30, 270, 18); T(r, at + "낚시터 " + GameRules.SpotName[at] + (ok ? "에서 잘 잡혀요" : " · " + lv + "레벨부터 갈 수 있어요"), 12, OnGold, 78, 50, 270, 17); evTime = T(r, EvLeft(), 12, OnGold, 78, 68, 270, 17);
            }
            else T(Row(44, Soft), "이번 이벤트는 다 찼어요. 곧 바뀌어요.", 13, Sub, 14, 0, 330, 44);
            y += 6; if (s.bag.Count == 0) T(Row(110, Cream), "팔 물고기가 없어요.\n바다에서 잡아 오면 여기서 팔 수 있어요.", 14, Sub, 0, 0, 358, 110, TextAnchor.MiddleCenter);
            bool first = true;
            foreach (var x in s.bag.Take(Limit))
            {
                var f = x; var r = Row(66, Cream); Rule(r, 1); Thumb(r, f.n, 0, -13, 62); T(r, f.S.name, 15, Ink, 74, 12, 150, 22); T(r, FishSub(f), 12, Sub, 74, 35, 160, 18);
                B(r, f.locked ? "잠김" : "잠금", 226, 11, 46, 44, f.locked ? Ink : Soft, f.locked ? Color.white : Ink, 13, delegate { f.locked = !f.locked; Changed(); }); int u; double p = g.SellSum(new[] { f }, out u); var sb = B(r, N(p) + "G", 280, 11, 78, 44, Gold, OnGold, 14, delegate { SellOne(f); }); if (first && !f.S.IsTrash && !f.locked) { first = false; Mark("sell", sb); }
            }
            More(s.bag.Count); var q = g.Quick(); int us; double sum = g.SellSum(q, out us); T(foot, "잠근 물고기와 도감에 없는 물고기는 빠져요.", 12, Sub, 0, 8, 358, 18);
            Wide(q.Count > 0 ? "1~2등급 " + q.Count + "마리 한꺼번에 팔기 · " + N(sum) + "골드" : "한꺼번에 팔 물고기가 없어요", q.Count > 0, delegate { var l = g.Quick(); if (l.Count == 0 || Time.unscaledTime - soldAt < .4f) return; soldAt = Time.unscaledTime; int a; double v = g.Sell(l, out a); Track.E("sell", "", "all", 0, l.Count); Sfx.Play("coins", .8f); Talk("한꺼번에 " + l.Count + "마리! 모두 " + N(v) + "골드예요.", 1); Changed(); }).fontSize = 14;
        }
        void SellOne(Fish f)
        {
            if (Time.unscaledTime - soldAt < .3f) return; if (f.locked) { Talk("그건 잠가 둔 물고기예요. 먼저 풀어 줘요.", 1); return; } soldAt = Time.unscaledTime; int u; double p = g.Sell(new[] { f }, out u); Track.E("sell", "", "one"); string n = f.S.name; int gr = f.S.grade; Sfx.Play(p >= 300 || u > 0 ? "coins" : "coin", .8f);
            Talk(f.S.IsTrash ? "바다를 깨끗하게 해 줘서 고마워요! 1골드 드릴게요." : u > 0 ? "찾던 " + GameRules.Josa(n, "이네요", "네요") + "! 두 배로 " + N(p) + "골드 드릴게요!" : gr >= 5 ? "세상에, " + n + "! " + N(p) + "골드 드릴게요!" : gr == 4 ? "우와, 귀한 " + GameRules.Josa(n, "이네요", "네요") + "! " + N(p) + "골드요!" : Pick("싱싱하네요! " + N(p) + "골드 드릴게요.", "좋은 " + GameRules.Josa(n, "이네요", "네요") + ". " + N(p) + "골드예요.", "고마워요! " + N(p) + "골드 받아요."), gr >= 4 || u > 0 ? 1 : 0); Changed(); if (onSell != null) onSell();
        }

        void BaitTab()
        {
            if (Ads.On && !tut)
            {
                int left = g.AdBaitLeft; var a = Row(66, Soft, 14); T(a, GameRules.BaitName[GameRules.AdBaitKind] + " " + GameRules.AdBaitCount + (Web.On ? "개 패스로 받기" : "개 무료로 받기"), 15, Ink, 14, 12, 210, 22); T(a, left > 0 ? "오늘 " + left + "번 남았어요" : "오늘은 다 받았어요. 내일 또 와요", 12, Sub, 14, 35, 210, 18); y += 4;
                if (left > 0) B(a, Web.On ? "받기" : "광고 보기", 246, 11, 100, 44, Gold, OnGold, 14, delegate { Ads.Show("bait", delegate(bool ok) { if (!ok || !g.AdBait()) return; Sfx.Play("coins", .7f); Talk(GameRules.BaitName[GameRules.AdBaitKind] + " " + GameRules.AdBaitCount + "개요! 큰 놈 노려 봐요.", 1); Changed(); }, NoAd); });
            }
            for (int i = 0; i < 4; i++)
            {
                int k = i; bool lk = k == 3 && g.s.lv < GameRules.GoldBaitLevel; var r = Row(104, Cream); Rule(r, 1); BaitPic(r, k, new Vector2(0, 1), 0, -8, 62); T(r, GameRules.BaitName[k], 15, Ink, 74, 20, 170, 22); T(r, lk ? "15레벨부터 살 수 있어요" : GameRules.BaitInfo[k], 12, Sub, 74, 43, 170, 18); T(r, k == 0 ? "무제한" : g.s.baits[k] + "개 있음", 13, Ink, 74, 63, 150, 18); if (k == 0 || lk) continue;
                B(r, "1개 " + GameRules.BaitPrice[k] + "G", 258, 8, 100, 40, Soft, Ink, 13, delegate { Buy(k, 1); }); B(r, "10개 " + GameRules.BaitPrice[k] * 10 + "G", 258, 54, 100, 40, Gold, OnGold, 13, delegate { Buy(k, 10); });
            }
            T(Row(50, Cream), "바다에서 찌 단추를 누르면 바꿔 쓸 수 있어요.", 12, Sub, 0, 0, 358, 44, TextAnchor.MiddleCenter);
        }
        void Buy(int k, int n) { long c = (long)GameRules.BaitPrice[k] * n; if (!g.BuyBait(k, n)) { NoGold(c - g.s.gold, "shop"); return; } Sfx.Play("coin", .7f); Talk(k == 3 ? "번쩍번쩍하죠? 아껴서 써요!" : k == 1 ? "새우 찌 " + n + "개요! 물고기가 좋아할 거예요." : "오징어 찌 " + n + "개요! 큰 놈 노려 봐요.", 1); Changed(); }

        void Info(string k, string v) { var r = Row(38, Cream); Rule(r, 1); T(r, k, 14, Ink, 0, 0, 200, 38); T(r, v, 14, Ink, 158, 0, 200, 38, TextAnchor.MiddleRight); }
        void Note(string v) { y += 8; var r = Row(62, Soft); var t = T(r, v, 12, Sub, 14, 0, 330, 62); t.horizontalOverflow = HorizontalWrapMode.Wrap; }
        string Warn(bool boat)
        {
            int l = boat ? g.s.boat : g.s.rod; if (l >= GameRules.MaxGear) return "더 강화할 수 없어요."; bool sure = g.UpChance(boat) >= 1; string a = sure ? "이번 강화는 실패하지 않아요. " : "", b = l == GameRules.MaxGear - 1 ? "이번에 성공하면 최고 레벨이에요." : "성공 중 10%는 대성공으로 2레벨 올라요."; return a + b + (sure ? "" : l < 10 ? " 실패하면 쓴 골드는 사라져요. 10레벨 전에는 레벨이 내려가지 않아요." : " 실패하면 쓴 골드는 사라지고, " + (l - 9) + "% 확률로 1레벨 내려가요.");
        }

        void SmithTab()
        {
            int l = g.s.rod; bool m = l >= GameRules.MaxGear; T(Row(34, Cream), m ? "낚싯대 15레벨 (최고)" : "낚싯대 " + l + " → " + (l + 1) + "레벨", 16, Ink, 0, 0, 358, 34);
            Info("높은 등급 확률 배율", (1 + .01 * (l - 1)).ToString("0.00") + "배" + (m ? "" : " → " + (1 + .01 * l).ToString("0.00") + "배")); Info("큰 물고기", "조금 더 자주"); Info("초록 칸 움직임", 100 - 2 * (l - 1) + "%" + (m ? "" : " → " + (100 - 2 * l) + "%")); Info("줄 장력 구간", m ? "가장 넓어요" : (l / 5 + 1) * 5 + "레벨에 넓어져요"); Info("성공 확률", m ? "-" : tut ? "시험 강화" : Mathf.RoundToInt((float)g.UpChance(false) * 100) + "%"); Note(tut ? "강화는 확률이에요. 실패하면 쓴 골드는 사라져요." : Warn(false));
            int c = g.UpCost(false); Mark("rod", Wide(m ? "최고 레벨이에요" : "낚싯대 강화하기 · " + N(c) + "골드", !m && g.s.gold >= c, delegate { Hit(false); }));
        }

        void Hit(bool boat)
        {
            if (forging) return; int c = g.UpCost(boat), a, b; if (c == 0) return; if (g.s.gold < c) { NoGold(c - g.s.gold, boat ? "pier" : "smith"); return; }
            var r = tut ? g.TrialUpgrade(boat, out a, out b) : g.Upgrade(boat, out a, out b); if (tut && onForge != null) onForge(boat); if (save != null) save(); forging = true; bubble.SetActive(false); bubWait = null; Talk(boat ? Pick("좋아, 손 좀 봐 주지!", "어디, 널빤지부터 덧대 볼까.", "세 번이면 충분하지!") : Pick("좋아, 물러서 있게!", "자, 간다!", "집중! 세 번이면 충분해."), 0);
            // 두드리는 동안 무엇을 몇 레벨로 올리는지 보여 준다
            resT.text = boat ? "배 강화 중" : "낚싯대 강화 중"; resS.text = a + " → " + (a + 1) + "레벨 도전"; resI.color = Dark; resT.color = resS.color = Color.white; resultG.SetActive(true); resLeft = 0;
            view.StartForge(boat, r, delegate
            {
                string n = boat ? "배 " : "낚싯대 "; bool bad = r == Forge.Fail || r == Forge.Drop; resT.text = r == Forge.Great ? "대성공!" : r == Forge.Good ? "강화 성공!" : r == Forge.Drop ? "레벨 하락" : "강화 실패"; resS.text = r == Forge.Fail ? "레벨은 그대로 · 다음 확률 +10%p" : n + a + " → " + b + "레벨" + (r == Forge.Drop && !tut ? " · 다음 확률 +10%p" : "");
                resI.color = r == Forge.Great ? Gold : r == Forge.Good ? Cream : r == Forge.Drop ? (Color)new Color32(125, 29, 18, 255) : new Color32(30, 26, 25, 245); resT.color = resS.color = bad ? (Color)new Color32(249, 227, 220, 255) : OnGold; resultG.SetActive(true); resLeft = 3; bubWait = null;
                Talk(r == Forge.Great ? (boat ? "하하! 두 단계나 튼튼해졌군!" : "하하! 한 번에 두 단계나 올랐어!") : r == Forge.Good ? (boat ? Pick("좋아, 한결 튼튼해졌군.", "이제 큰 파도도 거뜬하겠어.") : Pick("좋아, 아주 잘 나왔어!", "이 정도면 큰 놈도 문제없지.")) : r == Forge.Drop ? (boat ? "큰일이군, 멀쩡한 곳까지 상했어. 정말 미안하네." : "아이고, 낚싯대가 상해 버렸어. 정말 미안하네.") : (boat ? "이런, 널빤지가 갈라졌군. 미안하네." : "이런, 불이 너무 셌군. 미안하네."), 0);
            });
        }

        void SpotTab()
        {
            var s = g.s; int top = GameRules.SpotOf(s.lv); var order = Enumerable.Range(1, GameRules.AllSpots).OrderBy(i => i <= top ? -i : 100 + i);
            foreach (int i in order)
            {
                int k = i; bool soon = i > GameRules.Spots, ok = i <= top, on = s.sel == i; int lv = GameRules.SpotLevel(i); if (on) { var bd = Panel("테두리", content, new Vector2(.5f, 1), 0, -y, 358, 66, Ink, 14); }
                var r = Panel("낚시터", content, new Vector2(.5f, 1), 0, -y - (on ? 2 : 0), on ? 354 : 358, on ? 62 : 66, on ? Color.white : ok ? Card : Soft, on ? 12.5f : 14); y += 74; float o = on ? -2 : 0; Color c = ok ? Ink : OffInk; bool q = g.HasQuests && s.q.l.Any(x => x.t < x.n && x.p == k && (x.k == "now" || x.k == "mid" || x.k == "low" || x.k == "only"));
                T(r, i + ". " + GameRules.SpotName[i], 15, c, 16 + o, 11 + o, 220, 22); T(r, GameRules.GradeLow(i) + "~" + GameRules.GradeHigh(i) + "등급 · 1초에 내구도 " + (.4f + .115f * (i - 1)).ToString("0.00") + (q ? " · 의뢰 있음" : ""), 12, ok ? Sub : OffInk, 16 + o, 35 + o, 250, 18); T(r, ok ? (i == s.newSpot ? "새로 열림" : on ? "선택함" : "") : soon ? "준비 중" : "Lv." + lv + "부터", 13, c, 240 + o, 0 + o, 104, 66, TextAnchor.MiddleRight);
                Marks[ok ? "open" + i : i == top + 1 ? "locked" : "far" + i] = r;
                var im = r.GetComponent<Image>(); im.raycastTarget = true; var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = im; b.onClick.AddListener(delegate { if (soon) { Talk("거긴 아직 뱃길이 안 열렸네. 조금만 기다리게.", 1); return; } if (!ok) { Talk("거긴 아직 위험하네. " + lv + "레벨이 되면 가게.", 1); return; } s.sel = k; Sfx.Play("tap", .7f); Changed(); });
            }
            var e = g.Event(); if (e.left > 0) { bool op; int l2, at = g.BestSpot(e.n, out op, out l2); T(foot, "상점 이벤트: " + GameRules.Josa(Species.All[e.n].name, "을", "를") + " 2배에 사요 · " + at + "낚시터" + (op ? "" : "(" + l2 + "레벨부터)"), 12, Ink, 0, 8, 358, 18); }
            bool lowD = s.dur < g.MaxDur * .35f; T(foot, "배 내구도 " + Mathf.FloorToInt(s.dur) + " / " + g.MaxDur + (s.lv <= 5 && !lowD ? " · 초보자 보호: 침몰해도 배·경험치 그대로" : lowD ? " · 낮아요. 먼저 수리하는 게 좋아요" : ""), 12, lowD ? (Color)new Color32(156, 31, 16, 255) : Sub, 0, 30, 358, 18);
            Mark("depart", Wide(GameRules.Josa(GameRules.SpotName[s.sel], "으로", "로") + " 출항하기", true, delegate { if (depart != null) depart(); }));
        }

        void NoAd(string t) { Toast(t, 2.8f); }

        void FixTab()
        {
            var s = g.s; float max = g.MaxDur; int rc = g.RepairCost; var r = Row(58, Cream); T(r, "내구도", 15, Ink, 0, 6, 80, 22); T(r, Mathf.FloorToInt(s.dur) + " / " + max, 15, Ink, 60, 6, 132, 22, TextAnchor.MiddleRight); var b = Panel("막대", r, new Vector2(0, 1), 0, -36, 192, 10, Line, 5); Panel("남은", b, Vector2.zero, 0, 0, Mathf.Max(10, 192 * s.dur / max), 10, new Color32(46, 139, 87, 255), 5);
            B(r, rc > 0 ? "모두 수리 · " + N(rc) + "골드" : "수리할 곳이 없어요", 206, 6, 152, 46, rc > 0 ? Gold : Off, rc > 0 ? OnGold : OffInk, 13, delegate { if (g.RepairCost <= 0) return; int c0 = g.RepairCost; if (!g.Repair()) { NoGold(c0 - g.s.gold, "pier"); return; } Sfx.Play("repair", .8f); Talk("말끔히 고쳤네! 새 배 같군.", 1); Changed(); });
            if (Ads.On && !tut && rc > 0)
            {
                int left = g.AdFixLeft; if (left > 0) B(Row(50, Cream), Ads.By + " 30% 수리 · 오늘 " + left + "번 남음", 0, 2, 358, 44, Soft, Ink, 14, delegate { Ads.Show("repair", delegate(bool ok) { if (!ok || !g.AdRepair()) return; Sfx.Play("repair", .8f); Talk("급한 데는 손봤네! 한결 낫지?", 1); Changed(); }, NoAd); });
                else T(Row(26, Cream), "오늘 " + Ads.Word + " 수리는 다 썼어요.", 12, Sub, 0, 0, 358, 22);
            }
            T(Row(26, Cream), "마을에 있으면 5분마다 5%씩 저절로 차요.", 12, Sub, 0, 0, 358, 22); y += 6; int l = s.boat; bool m = l >= GameRules.MaxGear; T(Row(34, Cream), m ? "배 15레벨 (최고)" : "배 강화 " + l + " → " + (l + 1) + "레벨", 16, Ink, 0, 0, 358, 34);
            Info("최대 내구도", max + (m ? "" : " → " + (max + 20))); Info("최고 속도", SeaOptions.TopSpeed(l) + "%" + (m ? "" : " → " + SeaOptions.TopSpeed(l + 1) + "%")); Info("사고 피해 감소", 10 * (l / 5) + "%" + (m ? "" : " → " + 10 * ((l + 1) / 5) + "%")); Info("성공 확률", m ? "-" : Mathf.RoundToInt((float)g.UpChance(true) * 100) + "%"); Note(Warn(true));
            int c = g.UpCost(true); Mark("boat", Wide(m ? "최고 레벨이에요" : "배 강화하기 · " + N(c) + "골드", !m && s.gold >= c, delegate { Hit(true); }));
        }

        void TankTab()
        {
            var tk = g.Tank; var l = tab == 0 ? g.s.bag : tk.f; if (l.Count == 0) T(Row(110, Cream), tab == 0 ? "넣을 물고기가 없어요." : "아직 비어 있어요.\n소지품에서 물고기를 넣어 보세요.", 14, Sub, 0, 0, 358, 110, TextAnchor.MiddleCenter);
            bool one = true;
            foreach (var x in l.Take(Limit))
            {
                var f = x; var r = Row(64, Cream); Rule(r, 1); Thumb(r, f.n, 0, -12, 62); T(r, f.S.name, 15, Ink, 74, 11, 180, 22); T(r, FishSub(f), 12, Sub, 74, 34, 180, 18); bool put = tab == 0;
                var mb = B(r, put ? "넣기" : "꺼내기", 284, 10, 74, 44, put ? Gold : Soft, put ? OnGold : Ink, 14, delegate
                {
                    if (put) { int e = g.PutTank(f); Toast(e == 1 ? "쓰레기는 수족관에 넣을 수 없어요" : e == 2 ? "자리가 꽉 찼어요. 넓히거나 꺼내 주세요" : GameRules.Josa(f.S.name, "이", "가") + " 새 식구가 됐어요!"); if (e != 0) return; } else { g.OutTank(f); Toast(GameRules.Josa(f.S.name, "을", "를") + " 소지품에 넣었어요"); }
                    Sfx.Play("plop", .8f); view.SetTank(g.Tank.f); Changed(); if (put && onPut != null) onPut();
                });
                if (put && one && !f.S.IsTrash) { one = false; Mark("move", mb); }
            }
            More(l.Count); int c = g.TankCost; bool last = g.LastTank, many = g.s.tanks.Count > 1; string v = g.TankMax ? "수족관을 모두 넓혔어요" : tk.cap < 20 ? tk.cap + 5 + "칸으로 늘리기 · " + N(c) + "골드" : "새 수족관 사기 · " + N(c) + "골드"; if (!last) v = "마지막 수족관에서 넓힐 수 있어요"; bool can = last && !g.TankMax && g.s.gold >= c;
            Button(v, foot, new Vector2(0, 0), 0, 14, many ? 250 : 358, 50, can ? Gold : Off, can ? OnGold : OffInk, 14, delegate { if (!g.LastTank || g.TankMax) return; bool grow = g.Tank.cap < 20; int c0 = g.TankCost; if (!g.GrowTank()) { NoGold(c0 - g.s.gold, "aqua"); return; } Toast(grow ? g.Tank.cap + "칸으로 넓어졌어요!" : "새 수족관이에요! 마음껏 채워 보세요."); view.SetTank(g.Tank.f); Changed(); });
            if (many) Button("다음 수족관", foot, new Vector2(1, 0), 0, 14, 100, 50, Ink, Color.white, 13, delegate { g.s.tk = (g.s.tk + 1) % g.s.tanks.Count; view.SetTank(g.Tank.f); content.anchoredPosition = Vector2.zero; Changed(); });
        }

        // ---------- 도감 ----------
        RectTransform Inner(GameObject f, string title, UnityEngine.Events.UnityAction close)
        {
            Clear(f.transform); var r = Box("안쪽", f.transform, 0, 0, 1, 1); r.anchorMin = new Vector2(.5f, root.anchorMin.y); r.anchorMax = new Vector2(.5f, root.anchorMax.y); r.pivot = new Vector2(.5f, .5f); r.offsetMin = new Vector2(-195, 0); r.offsetMax = new Vector2(195, 0);
            T(r, title, 22, Ink, 20, 14, 280, 40); Button("X", r, new Vector2(1, 1), -16, -12, 44, 44, Soft, Ink, 18, close); return r;
        }
        public void OpenDex() { if (forging) return; dexG.SetActive(true); DrawDex(); }
        void CloseDex() { dexG.SetActive(false); dirty = true; if (dexClosed != null) dexClosed(); }
        void DrawDex()
        {
            var s = g.s; int dn = g.DexCount; var r = Inner(dexG, "도감 " + dn + " / " + GameRules.DexSize, CloseDex); T(r, "모은 만큼 경험치와 판매가가 " + (dn * .2f).ToString("0.0") + "% 올라요.", 13, Sub, 20, 54, 350, 20);
            for (int i = 0; i < 9; i++) { int k = (i + 1) % 9; bool on = dexGrade == k; B(r, k == 0 ? "쓰레기" : k.ToString(), 16 + i * 38.5f, 82, k == 0 ? 50 : 34, 42, on ? Ink : Soft, on ? Color.white : Ink, k == 0 ? 12 : 15, delegate { dexGrade = k; DrawDex(); }); }
            var l = Enumerable.Range(0, Species.All.Length).Where(i => dexGrade == 0 ? Species.All[i].IsTrash : Species.All[i].grade == dexGrade && !Species.All[i].IsTrash).ToList(); T(r, (dexGrade == 0 ? "쓰레기" : dexGrade + "등급 " + GameRules.GradeName[dexGrade]) + " · " + l.Count(i => s.dex[i] > 0) + " / " + l.Count + (dexGrade == 0 ? " · 다 모으면 쓰레기가 덜 나와요" : ""), 14, Ink, 20, 132, 350, 24);
            for (int i = 0; i < l.Count; i++)
            {
                int n = l[i]; var f = Species.All[n]; bool has = s.dex[n] > 0, b = s.bag.Any(x => x.n == n); var c = Panel("칸", r, new Vector2(0, 1), 16 + i % 3 * 121, -164 - i / 3 * 134, 116, 126, has ? Color.white : b ? (Color)new Color32(255, 240, 196, 255) : Card, 14); Thumb(c, n, 11, -8, 94, !has && !b); T(c, has || b ? f.name : "???", 13, Ink, 0, 72, 116, 20, TextAnchor.MiddleCenter);
                if (!has && b) B(c, "등록", 18, 93, 80, 28, Gold, OnGold, 13, delegate { int e = g.Register(n); if (e == 3) Toast("잠근 물고기예요. 상점에서 먼저 풀어 주세요"); else if (e == 0) { Sfx.Play("stamp", .8f); if (save != null) save(); DrawDex(); } }); else T(c, f.IsTrash ? (has ? "등록했어요" : "아직 못 건짐") : has ? "최대 " + s.dex[n].ToString("0.0") + "cm" : f.only > 0 ? f.only + "낚시터 전용" : f.IsSea ? "해양생물" : "아직 못 잡음", 11, Sub, 0, 95, 116, 18, TextAnchor.MiddleCenter);
            }
        }

        // ---------- 오늘의 의뢰 ----------
        public void OpenQuest() { warnQ = null; questG.SetActive(true); DrawQuest(); }
        void DrawQuest()
        {
            string late; var Q = g.Quests(out late); if (late != "") Toast(late, 3.4f); var r = Inner(questG, "오늘의 의뢰", delegate { questG.SetActive(false); }); if (Q == null) { T(r, "의뢰는 5레벨부터 받을 수 있어요.\n날마다 의뢰 3개가 오고, 끝내면 골드를 받아요.", 15, Ink, 20, 120, 350, 60, TextAnchor.UpperLeft); return; }
            var d = DateTime.Now; int m = 1440 - d.Hour * 60 - d.Minute; T(r, m / 60 + "시간 " + m % 60 + "분 뒤 바뀌어요 · 마을에 돌아오면 세요", 13, Sub, 20, 54, 350, 20);
            for (int i = 0; i < 3; i++)
            {
                int k = i; var q = Q.l[i]; var x = GameRules.QuestText(q); bool dn = q.t >= q.n, w = warnQ == q; var c = Panel("의뢰", r, new Vector2(.5f, 1), 0, -84 - i * 142, 358, 134, q.got ? Soft : dn ? (Color)new Color32(255, 240, 196, 255) : Color.white, 16);
                T(c, new[] { "낚시", "도전", "생활" }[i], 13, new Color32(138, 92, 0, 255), 16, 10, 100, 20); T(c, N(g.QuestPay) + "골드", 14, Ink, 222, 10, 120, 20, TextAnchor.MiddleRight); T(c, x[0], 15, Ink, 16, 32, 326, 24); T(c, w ? "바꾸면 지금까지 한 " + q.t + " / " + q.n + "이 사라져요" : x[1], 12, w ? (Color)new Color32(156, 31, 16, 255) : Sub, 16, 56, 326, 18); var b = Panel("막대", c, new Vector2(0, 1), 16, -88, 206, 7, Off, 3.5f); if (q.t > 0) Panel("한 만큼", b, Vector2.zero, 0, 0, 206f * q.t / q.n, 7, Ink, 3.5f); T(c, q.t + " / " + q.n, 13, Ink, 16, 100, 120, 20);
                if (q.got) T(c, "받았어요", 14, Sub, 242, 82, 100, 40, TextAnchor.MiddleCenter); else if (dn) B(c, "보상 받기", 242, 82, 100, 42, Gold, OnGold, 14, delegate { if (g.Claim(q)) { Sfx.Play("coins", .8f); Toast("+" + N(g.QuestPay) + "골드를 받았어요"); if (save != null) save(); DrawQuest(); } }); else if (g.CanSwap(q) && (!g.SwapNeedsAd || Ads.On)) B(c, g.SwapNeedsAd ? (w ? Ads.By + "\n정말 바꾸기" : Ads.By + "\n바꾸기") : w ? "정말 바꾸기" : "바꾸기", 242, 82, 100, 42, Soft, Ink, g.SwapNeedsAd ? 13 : 14, delegate { if (q.t > 0 && warnQ != q) { warnQ = q; DrawQuest(); return; } warnQ = null; Action go = delegate { if (g.s.q.l[k] == q && g.Swap(k)) { Toast("의뢰를 바꿨어요"); if (save != null) save(); } DrawQuest(); }; if (g.SwapNeedsAd) Ads.Show("quest", delegate(bool ok) { if (ok) go(); else DrawQuest(); }, NoAd); else go(); });
            }
            var bn = Panel("모두 끝내면", r, new Vector2(.5f, 1), 0, -512, 358, 66, Ink, 16); T(bn, "셋 다 끝내면 새우 찌 5개", 15, Color.white, 16, 11, 220, 22); T(bn, Q.bonus ? "오늘 보상을 모두 받았어요" : "보상을 받은 의뢰 " + Q.l.Count(q => q.got) + " / 3", 12, new Color(1, 1, 1, .85f), 16, 36, 220, 18); if (g.CanBonus) B(bn, "받기", 262, 11, 80, 44, Gold, OnGold, 14, delegate { if (g.ClaimBonus()) { Sfx.Play("quest", .9f); Toast("새우 찌 5개를 받았어요"); if (save != null) save(); DrawQuest(); } });
            T(r, !Q.changed ? "하루에 의뢰 하나를 무료로 바꿀 수 있어요." : Ads.On && Q.l.Any(q => g.CanSwap(q)) ? "나머지 의뢰는 " + (Web.On ? "패스로" : "광고를 보고") + " 한 번씩 바꿀 수 있어요." : "오늘은 의뢰를 바꿨어요. 내일 다시 바꿀 수 있어요.", 12, Sub, 20, 588, 350, 20);
        }

        // ---------- 설정 ----------
        public void OpenSet() { if (forging) return; setG.SetActive(true); DrawSet(); }
        void DrawSet()
        {
            var r = Inner(setG, "설정", delegate { setG.SetActive(false); }); string[] lv = { "", "작게", "보통", "크게" };
            for (int j = 0; j < 2; j++)
            {
                bool mus = j == 1, on = mus ? Sfx.MusicOn : Sfx.EffectOn; int now = mus ? Sfx.MusicLevel : Sfx.EffectLevel; var c = Panel(mus ? "배경음악" : "효과음", r, new Vector2(.5f, 1), 0, -64 - j * 132, 358, 124, Color.white, 16);
                T(c, mus ? "배경음악" : "효과음", 17, Ink, 16, 10, 200, 26); T(c, mus ? "마을과 바다에서 흘러요" : "바다, 배, 낚시, 단추 소리", 12, Sub, 16, 36, 220, 20);
                Switch(c, on, delegate { if (mus) Sfx.MusicOn = !on; else Sfx.EffectOn = !on; if (!mus && !on) Sfx.Play("coin", .8f); DrawSet(); });
                for (int i = 1; i < 4; i++) { int k = i; bool me = on && now == i; B(c, lv[i], 12 + (i - 1) * 113, 68, 108, 44, me ? Ink : Soft, me ? Color.white : on ? Ink : OffInk, 14, delegate { if (mus) { Sfx.MusicLevel = k; Sfx.MusicOn = true; } else { Sfx.EffectLevel = k; Sfx.EffectOn = true; Sfx.Play("coin", .8f); } DrawSet(); }); }
            }
            var z = Panel("진동", r, new Vector2(.5f, 1), 0, -328, 358, 62, Color.white, 16); T(z, "진동", 17, Ink, 16, 8, 200, 26); T(z, "입질, 잡았을 때, 강화 결과", 12, Sub, 16, 34, 220, 20);
            Switch(z, Buzz.On, delegate { Buzz.On = !Buzz.On; Buzz.Play(Feel.Good); DrawSet(); });
            var v = Panel("화질", r, new Vector2(.5f, 1), 0, -398, 358, 124, Color.white, 16); string q = qualityName != null ? qualityName() : ""; int cut = q.IndexOf(' ');
            T(v, "화질", 17, Ink, 16, 10, 100, 26); T(v, "느리거나 뜨거우면 가볍게로 바꿔 보세요", 12, Sub, 16, 36, 220, 20); T(v, cut > 0 ? "지금 " + q.Substring(cut + 1) : "", 12, Sub, 222, 14, 120, 20, TextAnchor.MiddleRight);
            for (int i = 0; i < 2; i++) { bool lo = i == 1, on = q.StartsWith("가볍게") == lo; B(v, lo ? "가볍게" : "높게", 12 + i * 169, 68, 165, 44, on ? Ink : Soft, on ? Color.white : Ink, 14, delegate { if (!on && quality != null) quality(); DrawSet(); }); }
            if (cloud != null) DrawAccount(r); if (cloud == null || !cloud.In) T(r, Web.On ? "기록은 포글 계정에 저장돼요. 로그인하면 다른 기기에서도 이어져요." : "로그인하지 않고 앱을 지우면 기록이 사라질 수 있어요.", 12, Sub, 20, Web.On ? 536 : 660, 350, 20);
        }
        // ---------- 로그인과 기록 보관 ----------
        public Cloud cloud;
        static string ByName(string by) { return by == "apple" ? "Apple" : "구글"; }
        static string Ago(long at)
        {
            if (at <= 0) return "아직 보관하지 않았어요"; double m = (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - at) / 60000.0; return m < 1 ? "방금 보관했어요" : m < 60 ? (int)m + "분 전에 보관했어요" : m < 1440 ? (int)(m / 60) + "시간 전에 보관했어요" : (int)(m / 1440) + "일 전에 보관했어요";
        }
        void DrawAccount(RectTransform r)
        {
            var c = Panel("기록 보관", r, new Vector2(.5f, 1), 0, -530, 358, 124, Color.white, 16); bool here = root.gameObject.activeSelf, g0 = cloud.canLogin("google"), a0 = cloud.canLogin("apple");
            if (cloud.In)
            {
                T(c, ByName(cloud.By) + "로 로그인했어요", 17, Ink, 16, 10, 320, 26); T(c, cloud.Busy ? "잠시만 기다려 주세요" : cloud.Clash != null ? "기록을 골라 주세요" : Ago(cloud.SavedAt), 12, Sub, 16, 36, 320, 20); if (cloud.Busy) return;
                B(c, "로그아웃", 12, 68, 165, 44, Soft, Ink, 14, delegate { Ask("로그아웃할까요?", "이 휴대폰의 기록은 그대로 남고, 보관된 기록도 지워지지 않아요.", "로그아웃", false, delegate { cloud.SignOut(); }); });
                B(c, "계정 지우기", 181, 68, 165, 44, Soft, Bad, 14, delegate { Ask("계정을 지울까요?", "서버에 보관한 기록이 바로 지워지고 되살릴 수 없어요. 휴대폰의 기록은 남아요.", "계정 지우기", true, delegate { cloud.Remove(); }); });
                return;
            }
            T(c, "기록 보관", 17, Ink, 16, 10, 200, 26); T(c, "로그인하면 휴대폰을 바꿔도 이어서 할 수 있어요", 12, Sub, 16, 36, 330, 20);
            if (cloud.Busy) { T(c, "로그인하고 있어요", 14, Sub, 0, 68, 358, 44, TextAnchor.MiddleCenter); return; }
            if (!g0 && !a0) { T(c, "로그인을 준비하고 있어요", 14, Sub, 0, 68, 358, 44, TextAnchor.MiddleCenter); return; }
            if (!here) { T(c, "로그인은 마을에서 할 수 있어요", 14, Sub, 0, 68, 358, 44, TextAnchor.MiddleCenter); return; }
            float w = g0 && a0 ? 165 : 334; if (a0) B(c, "Apple로 로그인", 12, 68, w, 44, Color.black, Color.white, 15, delegate { cloud.SignIn("apple"); }); if (g0) B(c, "Google로 로그인", a0 ? 181 : 12, 68, w, 44, Soft, Ink, 15, delegate { cloud.SignIn("google"); });
        }
        static readonly Color Bad = new Color32(156, 31, 16, 255);
        void Ask(string h, string t, string yes, bool bad, Action go)
        {
            accG.SetActive(true); Clear(accG.transform); var c = Panel("묻기", accG.transform, new Vector2(.5f, .5f), 0, 0, 330, 262, Cream, 22); T(c, h, 21, Ink, 0, 24, 330, 34, TextAnchor.MiddleCenter); var x = T(c, t, 15, Ink, 24, 66, 282, 66, TextAnchor.UpperCenter); x.horizontalOverflow = HorizontalWrapMode.Wrap;
            B(c, yes, 20, 142, 290, 50, bad ? (Color)new Color32(125, 29, 18, 255) : Ink, Color.white, 16, delegate { accG.SetActive(false); go(); }); B(c, "그만두기", 20, 200, 290, 44, Soft, Ink, 14, delegate { accG.SetActive(false); });
        }
        /// 로그인 상태가 바뀌었을 때. 두 기록이 엇갈렸으면 마을에서 고르게 한다
        public void AccountChanged()
        {
            if (cloud == null) return; if (setG.activeSelf) DrawSet(); if (cloud.Clash == null || cloud.Busy || !root.gameObject.activeSelf || forging || tut) return; accG.SetActive(true); DrawClash();
        }
        void DrawClash()
        {
            Clear(accG.transform); var c = Panel("고르기", accG.transform, new Vector2(.5f, .5f), 0, 0, 350, 410, Cream, 22); T(c, "어느 기록으로 이어 할까요?", 20, Ink, 0, 20, 350, 34, TextAnchor.MiddleCenter); T(c, "고르지 않은 기록은 더 이어 할 수 없어요.", 13, Sub, 0, 54, 350, 20, TextAnchor.MiddleCenter);
            var s = cloud.Clash.sum; if (s == null) s = new Cloud.Sum(); var m = cloud.Mine(); One(c, 88, "보관된 기록", DateTimeOffset.FromUnixTimeMilliseconds(cloud.Clash.at).ToLocalTime().ToString("M월 d일 HH:mm"), s, true); One(c, 242, "이 휴대폰의 기록", "지금 하던 것", m, false);
        }
        void One(RectTransform p, float top, string name, string when, Cloud.Sum s, bool server)
        {
            var c = Panel(name, p, new Vector2(.5f, 1), 0, -top, 322, 146, Color.white, 16); T(c, name, 16, Ink, 16, 10, 170, 24); T(c, when, 12, Sub, 176, 10, 130, 24, TextAnchor.MiddleRight); T(c, "Lv." + s.lv + "  ·  " + N(s.gold) + "골드", 15, Ink, 16, 38, 290, 22); T(c, "도감 " + s.dex + "  ·  낚싯대 " + s.rod + "레벨  ·  배 " + s.boat + "레벨", 13, Sub, 16, 61, 290, 20);
            B(c, "이 기록으로 하기", 12, 92, 298, 44, server ? Gold : Soft, server ? OnGold : Ink, 14, delegate { accG.SetActive(false); cloud.Choose(server); });
        }

        // 켜고 끄는 스위치. 누르는 칸은 보이는 것보다 넓다
        void Switch(Transform p, bool on, UnityEngine.Events.UnityAction go)
        {
            var b = (RectTransform)B(p, "", 232, 8, 118, 50, new Color(0, 0, 0, 0), Ink, 13, go).transform.parent; T(b, on ? "켜짐" : "꺼짐", 14, on ? Ink : OffInk, 0, 10, 50, 30, TextAnchor.MiddleRight);
            var k = Panel("스위치", b, new Vector2(0, 1), 58, -10, 52, 30, on ? (Color)new Color32(31, 138, 91, 255) : Off, 15); Round("손잡이", k, new Vector2(0, .5f), on ? 25 : 3, 0, 24, Color.white);
        }

        // ---------- 메뉴 ----------
        public void OpenMenu() { if (forging) return; Sfx.Play("open", .5f); menuG.SetActive(true); DrawMenu(); }
        void DrawMenu()
        {
            Clear(menuG.transform); var r = Box("안쪽", menuG.transform, 0, 0, 1, 1); r.anchorMin = new Vector2(.5f, root.anchorMin.y); r.anchorMax = new Vector2(.5f, root.anchorMax.y); r.pivot = new Vector2(.5f, .5f); r.offsetMin = new Vector2(-195, 0); r.offsetMax = new Vector2(195, 0);
            bool town = root.gameObject.activeSelf; var name = new List<string> { "도감" }; var sub = new List<string> { g.DexCount + " / " + GameRules.DexSize };
            if (town) { name.Add("오늘의 의뢰"); sub.Add(g.HasQuests ? "" : "Lv.5부터"); } if (Web.On && Ads.On && !tut) { name.Add("선장 패스"); sub.Add(Web.Owned ? "쓰는 중" : ""); } name.Add("설정"); sub.Add(""); int n = name.Count;
            // 마을과 바다에서 메뉴 단추 바로 아래에 펼친다
            var c = Panel("메뉴 판", r, new Vector2(1, 1), -16, town ? -64 : -126, 214, n * 54 + 12, Cream, 16); c.GetComponent<Image>().raycastTarget = true;
            for (int i = 0; i < n; i++)
            {
                string k = name[i]; var b = B(c, "", 6, 6 + i * 54, 202, 54, new Color(1, 1, 1, 0), Ink, 16, delegate { menuG.SetActive(false); if (k == "도감") OpenDex(); else if (k == "설정") OpenSet(); else if (k == "선장 패스") Ads.Pass("menu", delegate { dirty = true; }); else OpenQuest(); }).transform.parent; b.name = k;
                T(b, k, 16, Ink, 14, 0, 110, 54); if (sub[i] != "") T(b, sub[i], 13, Sub, 98, 0, 90, 54, TextAnchor.MiddleRight); if (k == "오늘의 의뢰" && g.HasQuests && g.QuestReward) Round("받을 보상", b, new Vector2(1, .5f), -16, 0, 12, Red); if (i > 0) Panel("금", b, new Vector2(.5f, 1), 0, 0, 178, 1, Line, 1);
            }
        }

        // ---------- 새 낚시터 안내 ----------
        void NewSpot()
        {
            int i = g.announce; bool q = g.questsOpened; g.announce = 0; g.questsOpened = false; g.s.sel = i; string n = GameRules.SpotName[i];
            Notice(GameRules.Josa(n, "이", "가") + " 열렸어요!", GameRules.SpotLevel(i) + "레벨이 되어 새 낚시터에 갈 수 있어요. " + GameRules.GradeLow(i) + "~" + GameRules.GradeHigh(i) + "등급 물고기가 살고 있어요.", q ? "다음" : "가 보기", q ? null : "나중에 가기", delegate { cardG.SetActive(false); if (q) Notice("매일 의뢰가 열렸어요!", "날마다 의뢰 3개가 와요. 끝내면 골드를 받고, 셋 다 끝내면 새우 찌 5개도 받아요.", "의뢰 보기", "나중에 보기", delegate { cardG.SetActive(false); OpenQuest(); }); else Open("pier"); });
        }
        void Notice(string h, string t, string a, string b, UnityEngine.Events.UnityAction go)
        {
            Sfx.Play("level", .7f); cardG.SetActive(true); Clear(cardG.transform); var c = Panel("안내", cardG.transform, new Vector2(.5f, .5f), 0, 0, 330, b != null ? 262 : 210, Cream, 22); T(c, h, 21, Ink, 0, 24, 330, 34, TextAnchor.MiddleCenter); var x = T(c, t, 15, Ink, 24, 66, 282, 66, TextAnchor.UpperCenter); x.horizontalOverflow = HorizontalWrapMode.Wrap; B(c, a, 20, 142, 290, 50, Gold, OnGold, 16, go); if (b != null) B(c, b, 20, 200, 290, 44, Soft, Ink, 14, delegate { cardG.SetActive(false); });
        }

        // 자동 점검에서 쓴다
        public void CheckTab(int i) { tab = i; dirty = true; } public void CheckShut(bool v) { shut = v; } public void CheckHit(bool boat) { Hit(boat); } public void CheckClose() { accG.SetActive(false); menuG.SetActive(false); setG.SetActive(false); questG.SetActive(false); dexG.SetActive(false); cardG.SetActive(false); }
        public Transform Root { get { return root; } } public Transform DexRoot { get { return dexG.transform; } } public Transform QuestRoot { get { return questG.transform; } }
    }
}
