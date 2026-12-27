// 처음 하는 사람을 위한 안내: 마을 → 출항 → 두 마리 낚기 → 귀환 → 팔기 → 수족관 → 낚싯대 강화(실패와 새 낚싯대) → 배 강화 → 선물.
// 지금 눌러야 할 곳만 눌리게 하고 노란 테두리로 보여 준다. 단계 번호는 저장된다(끝나면 100).
using System;
using System.Collections.Generic;
using Haedamho.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Haedamho
{
    public class Tutorial : UiBase
    {
        public const int Done = 100;
        const int Hello = 0, Go = 1, Sell = 2, Put = 3, Gold1 = 4, Rod = 5, Smith = 6, Gold2 = 7, Boat = 8, End = 9, Out = 10, Next = 11, Sail = 12, Pause = 50;

        public class Tip { public string q, h = "", t = "", b = ""; public Action go; public bool sea, up, low, any, xp, end; }
        public Tip Now { get { return now; } }
        public int Step { get { return step; } }
        public bool On { get { return step != Done; } }
        public int Caught;                                // 이번 출항에서 잡은 수
        public Action save, leaveSea, load; public Func<bool> canLoad; GameObject loadB;                      // leaveSea: 바다에서 건너뛰면 마을로
        public Func<bool> inTown, busy;

        GameRules g; SeaSim sim; TownUi ui;
        int step, talk; Tip now; float pause, caughtT, t;
        RectTransform card, edge, glow, dim, xpBar; readonly RectTransform[] wall = new RectTransform[4]; Text hT, tT, bT, skT, xpT, xpL; GameObject btn, skip, xpG; Image edgeI, glowI; string shown = "";

        public void Build(GameRules rules, SeaSim s, TownUi town)
        {
            g = rules; sim = s; ui = town; MakeCanvas("튜토리얼", 5); var cv = root.parent;
            dim = Panel("어둡게", cv, Vector2.zero, 0, 0, 10, 10, new Color(.015f, .055f, .08f, .62f)); Fill(dim); dim.GetComponent<Image>().sprite = null; dim.GetComponent<Image>().raycastTarget = true; dim.SetSiblingIndex(0);
            for (int i = 0; i < 4; i++) { var w = wall[i] = Panel("막음", cv, Vector2.zero, 0, 0, 10, 10, new Color(0, 0, 0, 0)); w.SetSiblingIndex(0); w.GetComponent<Image>().raycastTarget = true; var b = w.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(Any); }
            glow = Panel("빛", cv, Vector2.zero, 0, 0, 10, 10, Gold); glowI = glow.GetComponent<Image>(); glowI.sprite = glowSprite; glowI.pixelsPerUnitMultiplier = 1; edge = Panel("테두리", cv, Vector2.zero, 0, 0, 10, 10, Gold); edgeI = edge.GetComponent<Image>(); edgeI.sprite = frameSprite; edgeI.pixelsPerUnitMultiplier = 1.5f; var rb = edge.gameObject.AddComponent<Button>(); rb.transition = Selectable.Transition.None; rb.onClick.AddListener(Any);

            var x = Panel("경험치 안내", root, new Vector2(.5f, 1), 0, -8, 358, 92, Ink, 16); xpG = x.gameObject; xpT = Label(x, "", 15, Color.white, TextAnchor.MiddleLeft, 16, 58, 326, 24); var xb = Panel("막대", x, Vector2.zero, 16, 42, 326, 12, new Color(1, 1, 1, .25f), 6); xpBar = Panel("찬 만큼", xb, Vector2.zero, 0, 0, 12, 12, Sky, 6); xpL = Label(x, "", 14, Color.white, TextAnchor.MiddleLeft, 16, 12, 326, 22);
            card = Panel("안내 글", root, new Vector2(.5f, 1), 0, -300, 350, 120, Ink, 18); var inn = Panel("바탕", card, Vector2.zero, 0, 0, 10, 10, Cream, 16); Fill(inn); inn.offsetMin = new Vector2(2, 2); inn.offsetMax = new Vector2(-2, -2);
            hT = Label(card, "", 20, Ink, TextAnchor.MiddleLeft, 0, 0, 318, 30); tT = Label(card, "", 16, Ink, TextAnchor.UpperLeft, 0, 0, 318, 60); tT.horizontalOverflow = HorizontalWrapMode.Wrap; tT.lineSpacing = 1.18f;
            bT = Button("다음", card, new Vector2(.5f, 0), 0, 46, 318, 50, Gold, OnGold, 16, Press); btn = bT.transform.parent.gameObject; skT = Button("튜토리얼 건너뛰기", card, new Vector2(1, 0), -6, 2, 140, 42, Cream, Sub, 13, Skip); skip = skT.transform.parent.gameObject; loadB = Button("하던 기록 불러오기", card, new Vector2(0, 0), 6, 2, 146, 42, Cream, Ink, 13, delegate { if (load != null) load(); }).transform.parent.gameObject;
            step = g.s.tut; Hide();
        }

        /// 저장을 처음부터 다시 시작할 때
        public void Reload() { step = g.s.tut; talk = 0; pause = 0; now = null; shown = ""; Hide(); }

        void To(int s) { step = s; g.s.tut = s >= Out ? Done : s; talk = 0; if (save != null) save(); }

        // ---------- 게임에서 알려 주는 일 ----------
        public void Departed() { if (step == Sail) To(Done); Caught = 0; caughtT = 0; mvKey = ""; hidden.Clear(); }
        public void GotFish() { Caught++; caughtT = 0; }
        public void CameHome() { if (step == Go && Caught >= 2) To(Sell); }
        public void Sold() { if (step == Sell) To(Put); }
        public void PutIn() { if (step != Put) return; To(Gold1); step = Pause; pause = 2.6f; ui.CheckShut(true); }
        public void Forged(bool boat) { if (step == Rod && !boat) { g.s.tut = Smith; step = Smith; talk = 0; } else if (step == Boat && boat) { g.s.tut = End; step = End; } if (save != null) save(); }

        // ---------- 지금 보여 줄 안내 ----------
        Tip Make()
        {
            if (step == Done || busy() || ui.Busy || ui.Covered) return null; bool town = inTown(); string v = ui.place; bool T = v == "town"; var X = new Tip { q = "close", t = "이제 마을로 나가요." };
            switch (step)
            {
                case Hello: return new Tip { h = "첫 낚시를 함께해 볼까요?", t = "배를 타고 나가 물고기를 잡고, 팔고, 장비를 강화하는 것까지 알려 드려요. 4분쯤 걸려요.", b = "시작하기", go = delegate { To(Go); } };
                case Go:
                    if (town) return T ? new Tip { q = "town_pier", t = "낚시하러 가려면 선착장에서 배를 타요. 선착장을 눌러 주세요." } : v != "pier" ? X : ui.Tab != 0 ? new Tip { q = "tab0", t = "출항을 눌러 주세요." } : new Tip { q = "depart", t = "처음에는 마을 앞바다로 가요. 출항하기를 눌러 주세요." };
                    return Sea();
                case Sell: if (!HasFish()) { To(g.s.tanks[0].f.Count > 0 ? Gold1 : Go); return null; } return v == "shop" ? (ui.Tab != 0 ? new Tip { q = "tab0", t = "물고기 팔기를 눌러 주세요." } : new Tip { q = "sell", t = "노란 단추에 적힌 만큼 골드를 받아요. 한 마리 팔아 보세요." }) : T ? new Tip { q = "town_shop", t = "잡은 물고기는 상점에서 팔 수 있어요. 상점으로 가 볼까요?" } : X;
                case Put: if (!HasFish()) { To(Gold1); return null; } return v == "aqua" ? (ui.Tab != 0 ? new Tip { q = "tab0", t = "소지품을 눌러 주세요." } : new Tip { q = "move", t = "넣기를 누르면 물고기가 헤엄쳐요. 언제든 다시 꺼낼 수 있어요." }) : T ? new Tip { q = "town_aqua", t = "남은 한 마리는 수족관에 넣어 볼까요?" } : X;
                case Gold1: return new Tip { h = "첫 낚시를 마쳤어요!", t = "보상으로 150골드를 드려요. 대장간에서 낚싯대를 강화할 수 있어요.", b = "150골드 받기", go = delegate { g.s.gold += 150; Sfx.Play("coins", .7f); To(Rod); } };
                case Rod: return v == "smith" ? new Tip { q = "rod", t = "150골드로 낚싯대를 강화해 봐요." } : T ? new Tip { q = "town_smith", t = "낚싯대 강화는 대장간에서 해요." } : X;
                case Smith:
                    return talk == 0 ? new Tip { h = "대장장이", low = true, t = "아이고, 낚싯대가 상해 버렸네! 강화는 확률이라 이렇게 실패할 때도 있다네.", b = "다음", go = delegate { talk = 1; } }
                        : new Tip { h = "대장장이", low = true, t = "자네는 초보자니까 이번엔 내가 봐주겠네. 자, 새 낚싯대를 받게!", b = "새 낚싯대 받기", go = delegate { g.s.rod = Mathf.Max(1, g.s.rod); ui.Redraw(); ui.Toast("새 낚싯대를 받았어요"); Sfx.Play("good", .7f); To(Gold2); } };
                case Gold2: return new Tip { h = "이번에는 배 차례예요", t = "배를 강화하면 바다에서 더 오래 버텨요. 강화할 수 있게 150골드를 드려요.", b = "150골드 받기", go = delegate { g.s.gold += 150; Sfx.Play("coins", .7f); To(Boat); } };
                case Boat: return v == "pier" ? (ui.Tab != 0 ? new Tip { q = "boat", t = "배 강화하기를 눌러 주세요." } : new Tip { q = "tab1", t = "수리와 강화를 눌러 주세요." }) : T ? new Tip { q = "town_pier", t = "배 강화는 선착장에서 해요." } : X;
                case End:
                    return new Tip { h = "이제 혼자서도 할 수 있어요!", end = true, t = "배가 2레벨이 됐어요. 마지막 선물로 새우 찌 5개를 드려요. 바다에서 찌 단추를 누르면 바꿔 쓸 수 있어요.", b = "새우 찌 5개 받기", go = delegate { g.s.baits[1] += 5; g.s.boat = Mathf.Max(2, g.s.boat); g.s.dur = g.MaxDur; Sfx.Play("quest", .8f); To(Out); if (ui.place != "pier") ui.Open("pier"); ui.CheckTab(0); } };
                case Out: return new Tip { h = "자, 이제 물고기를 낚으러 가 볼까요?", q = "open", any = true, end = true, t = "노란 테두리가 지금 갈 수 있는 낚시터예요.", b = "확인", go = delegate { step = Next; } };
                case Next: { int i = GameRules.SpotOf(g.s.lv) + 1; return new Tip { h = GameRules.Josa(GameRules.SpotName[i], "은", "는") + " 아직 못 가요", q = "locked", any = true, end = true, xp = true, t = GameRules.SpotLevel(i) + "레벨부터 갈 수 있는데 지금은 " + g.s.lv + "레벨이에요. 물고기를 잡아 위쪽 경험치를 채우면 레벨이 올라요.", b = "확인", go = delegate { step = Sail; } }; }
                case Sail: return !town ? null : v == "pier" ? new Tip { q = "depart", end = true, t = "첫 목표는 5레벨이에요. 출항하기를 눌러 바다로 나가요!" } : null;
            }
            return null;
        }
        bool HasFish() { foreach (var f in g.s.bag) if (!f.S.IsTrash && !f.locked) return true; return false; }

        Tip Sea()
        {
            switch (sim.mode)
            {
                case Mode.Caught: return caughtT < 1.2f ? null : new Tip { up = true, q = "next", t = Caught < 2 ? "첫 물고기예요! 보관하기를 누르고 한 마리 더 잡아 봐요." : "두 마리째예요! 보관하기를 눌러 주세요." };
                case Mode.Sail:
                    if (Caught >= 2 && !sim.returning) return new Tip { q = "guide", t = "두 마리면 충분해요. 이 칸을 누르면 안내가 마을 워프로 바뀌어요." };
                    if (hidden.Contains(Key())) return null;
                    return new Tip { sea = true, t = sim.returning ? (sim.GateDistance <= 10.5f ? "도착했어요! 마을로 들어가기를 눌러 주세요." : "파란 화살표가 마을 워프예요. 배를 돌려 워프까지 가요.") : sim.near ? "낚시 포인트예요! 찌 던지기를 누르고 있다가 손을 떼면 찌가 날아가요." : Caught > 0 ? "다음 포인트도 노란 화살표를 따라가요." : "노란 화살표가 낚시 포인트예요. 앞으로 가기를 누르고 있으면 나아가고, 왼쪽 동그라미로 방향을 바꿔요." };
                case Mode.Aim: return new Tip { sea = true, t = "손을 떼면 찌가 날아가요. 오래 누를수록 멀리 가요." };
                case Mode.Fly: return new Tip { sea = true, t = "찌가 가라앉을 때까지 기다려요." };
                case Mode.Wait: return new Tip { sea = true, t = "찌가 물속으로 쑥 들어갈 때까지 기다려요." };
                case Mode.Bite: return new Tip { sea = true, t = "물었어요! 지금 당기기를 눌러요." };
                case Mode.Pull: return new Tip { sea = true, t = "누르면 하얀 막대가 오른쪽, 떼면 왼쪽으로 가요. 막대를 초록 칸 안에 두면 물고기가 끌려와요." };
            }
            return null;
        }

        // 배를 움직이기 시작하면 글을 치우고, 8초 넘게 가만히 있으면 다시 보여 준다
        string mvKey = ""; float mvAt, mvLast; readonly HashSet<string> hidden = new HashSet<string>();
        string Key() { return sim.returning ? (sim.GateDistance <= 10.5f ? "in" : "ret") : sim.near ? "near" : "p" + Caught; }
        void Moving()
        {
            if (inTown() || step != Go || sim.mode != Mode.Sail) return; string k = Key(); if (k != mvKey) { mvKey = k; mvAt = mvLast = t; } bool mv = sim.inForward || sim.inAuto || Mathf.Abs(sim.inX) > .01f; if (mv) mvLast = t; if (k == "near" || k == "in") return;
            if (!hidden.Contains(k)) { if (mv && t - mvAt > .7f) hidden.Add(k); } else if (t - mvLast > 8) { hidden.Remove(k); mvAt = t; }
        }

        // ---------- 그리기 ----------
        void Any() { if (now != null && now.any && now.go != null) Press(); }
        public void Press() { var c = now; if (c == null || c.go == null) return; now = null; shown = ""; c.go(); ui.Redraw(); if (save != null) save(); }

        public void Skip()
        {
            Track.E("tut_skip", (step == Pause ? g.s.tut : step).ToString());
            if (step == Rod || step == Boat) g.s.gold = Math.Max(0, g.s.gold - 150); g.s.rod = Mathf.Max(1, g.s.rod); step = Done; g.s.tut = Done; sim.tut = false; Hide(); if (save != null) save();
            if (!inTown()) { if (leaveSea != null) leaveSea(); } else { if (ui.place != "town") ui.Open("town"); ui.CheckShut(false); ui.Redraw(); ui.Toast("튜토리얼을 건너뛰었어요"); }
        }

        void Hide() { Show(card.gameObject, false); Show(edge.gameObject, false); Show(glow.gameObject, false); Show(dim.gameObject, false); Show(xpG, false); foreach (var w in wall) Show(w.gameObject, false); }
        void Wall(int i, float x0, float y0, float x1, float y1) { var w = wall[i]; Show(w.gameObject, x1 > x0 && y1 > y0); w.anchoredPosition = new Vector2(x0, y0); w.sizeDelta = new Vector2(Mathf.Max(0, x1 - x0), Mathf.Max(0, y1 - y0)); }

        public void Tick(float dt)
        {
            FitSafe(); t += dt; if (step == Done) { if (shown != "off") { Hide(); shown = "off"; } return; }
            if (step == Pause) { pause -= dt; if (pause <= 0) { step = g.s.tut; ui.CheckShut(false); } }
            if (sim.mode == Mode.Caught) caughtT += dt; else caughtT = 0; Moving();
            now = step == Pause ? null : Make(); var all = ((RectTransform)root.parent).rect; Rect h = default(Rect); bool hole = now != null && now.q != null && Find(now.q, out h);
            if (now == null || now.q != null && !hole)
            {
                Hide(); shown = ""; if ((inTown() || sim.mode == Mode.Caught) && step != Sail && step != Smith && !ui.Busy && !ui.Covered) Wall(0, 0, 0, all.width, all.height); // 다음 안내가 뜰 때까지 다른 곳을 누르지 않게
                return;
            }
            var c = now; Show(dim.gameObject, !c.sea && !hole); Show(edge.gameObject, hole); Show(glow.gameObject, hole);
            if (hole)
            {
                h = Rect.MinMaxRect(Mathf.Max(2, h.xMin - 5), Mathf.Max(6, h.yMin - 5), Mathf.Min(all.width - 2, h.xMax + 5), h.yMax + 5); Wall(0, 0, h.yMax, all.width, all.height); Wall(1, 0, 0, all.width, h.yMin); Wall(2, 0, h.yMin, h.xMin, h.yMax); Wall(3, h.xMax, h.yMin, all.width, h.yMax);
                float k = .5f + .5f * Mathf.Sin(t * 5); edge.anchoredPosition = new Vector2(h.xMin, h.yMin); edge.sizeDelta = new Vector2(h.width, h.height); float e = 12 + 4 * k; glow.anchoredPosition = new Vector2(h.xMin - e, h.yMin - e); glow.sizeDelta = new Vector2(h.width + e * 2, h.height + e * 2); glowI.color = new Color(1, .80f, .25f, .45f + .5f * k); edgeI.raycastTarget = c.any;
            }
            else foreach (var w in wall) Show(w.gameObject, false);

            // 글 칸
            Show(card.gameObject, true); bool hd = c.h != "", bt = c.b != "", sk = !c.end; if (shown != c.h + c.t) { shown = c.h + c.t; if (!c.sea) Sfx.Play("pop", .6f); }
            Set(hT, c.h); Set(tT, c.t); Set(bT, c.b); Show(hT.gameObject, hd); Show(btn, bt); Show(skip, sk); Show(loadB, step == Hello && canLoad != null && canLoad()); float th = Mathf.Ceil(tT.preferredHeight) + 2, H = 14 + (hd ? 34 : 0) + th + (bt ? 62 : 0) + (sk ? 42 : 14); card.sizeDelta = new Vector2(350, H);
            Place(hT.rectTransform, new Vector2(0, 1), 16, -12, 318, 30); Place(tT.rectTransform, new Vector2(0, 1), 16, -(14 + (hd ? 34 : 0)), 318, th); ((RectTransform)btn.transform).anchoredPosition = new Vector2(0, sk ? 44 : 14); card.GetComponent<Image>().raycastTarget = !c.sea;
            float safeLo = root.anchorMin.y * all.height, rh = root.rect.height;
            if (c.sea) Put0(1, sim.mode == Mode.Bite ? -290 : -190); else if (c.up) Put0(0, 384); else if (hole) { if (h.center.y < all.height * .45f) Put0(0, Mathf.Min(h.yMax + 14 - safeLo, rh - H - (c.xp ? 104 : 4))); else Put0(1, Mathf.Max(-(rh + safeLo - h.yMin + 14), -(rh - H - 4))); } else if (c.low) Put0(0, 40); else Put0(1, -Mathf.Max(60, rh * .36f - 40));
            Show(xpG, c.xp && hole); if (c.xp) { double n = GameRules.Need(g.s.lv); Set(xpT, "Lv." + g.s.lv + "   경험치 " + Math.Floor(g.s.xp).ToString("#,0") + " / " + n.ToString("#,0")); xpBar.sizeDelta = new Vector2(Mathf.Max(12, 326 * Mathf.Clamp01((float)(g.s.xp / n))), 12); Set(xpL, "Lv." + (g.s.lv + 1) + "까지 " + Math.Max(1, Math.Ceiling(n - g.s.xp)).ToString("#,0") + " 남았어요"); }
        }
        void Put0(float a, float py) { card.anchorMin = card.anchorMax = card.pivot = new Vector2(.5f, a); card.anchoredPosition = new Vector2(0, py); }

        // 눌러야 할 버튼이 이 캔버스에서 차지하는 칸
        readonly Vector3[] cs = new Vector3[4];
        bool Find(string q, out Rect r)
        {
            r = default(Rect); bool any = false; float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f; var full = (RectTransform)root.parent;
            foreach (var m in Marks)
            {
                if (m.Key != q && !(q == "open" && m.Key.StartsWith("open"))) continue; if (m.Value == null || !m.Value.gameObject.activeInHierarchy) continue; if (q.StartsWith("town_") && !ui.TownReady) continue;
                m.Value.GetWorldCorners(cs); Vector2 a, b; RectTransformUtility.ScreenPointToLocalPointInRectangle(full, new Vector2(cs[0].x, cs[0].y), null, out a); RectTransformUtility.ScreenPointToLocalPointInRectangle(full, new Vector2(cs[2].x, cs[2].y), null, out b);
                x0 = Mathf.Min(x0, a.x); y0 = Mathf.Min(y0, a.y); x1 = Mathf.Max(x1, b.x); y1 = Mathf.Max(y1, b.y); any = true;
            }
            if (!any) return false; var o = full.rect; r = Rect.MinMaxRect(x0 - o.xMin, y0 - o.yMin, x1 - o.xMin, y1 - o.yMin); return true;
        }
        /// 자동 점검: 노란 칸 가운데의 화면 위치
        public bool Target(out Vector2 p) { Rect r; p = Vector2.zero; if (now == null || now.q == null || !Find(now.q, out r)) return false; float k = root.parent.GetComponent<Canvas>().scaleFactor; p = r.center * k; return true; }
    }
}
