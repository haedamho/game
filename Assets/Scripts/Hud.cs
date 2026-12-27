// 화면 위 글자와 버튼. 예시 화면(가로 390 기준)과 같은 배치.
using System;
using Haedamho.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Haedamho
{
    public class Hud : UiBase
    {
        public Stick stick;
        public Action press, release, home, enter, next, free, sunkOk, keep, auto, menu, register;
        public string flash = ""; public float flashT;      // 잠깐 뜨는 글
        public float levelT;                                 // 레벨업 표시가 남은 시간
        public bool tut;                                     // 튜토리얼 중에는 단추를 줄인다
        public bool tutHome;                                 // 튜토리얼에서 마을로 안내를 바꿀 차례
        public bool registered;                              // 방금 도감에 등록했는지
        public int sunkFish, sunkXp; public bool sunkSafe, sunkKept; GameObject keepB; Text keepT;

        SeaSim s; GameRules g;
        Text placeT, baitT, lvlT, cGrade, cLen, cXp, cLv, cPay, cDex, cQuest; RectTransform cBar; GameObject baitB, menuB, regB, lvl; RawImage baitP; int baitShown = -1;
        RectTransform durFill, tenBand, tenMark, powFill, arrow;
        GameObject big, freeB; RectTransform bigR, nextR; Text bigT, nextT, freeT; Fish asked;   // asked: 놓아줄지 한 번 더 물은 대어
        GameObject bagG, distG, top, guide, tension, bite, warn, msg, tip, auton, act, gauge, card, end, enterB, hereB, swapG;
        Text durT, bagT, guideT, tenT, distT, warnT, msgT, tipT, autoT, actT, cardT, endT, endS;
        Image durI, actI, actE, autoI, arrowI, riskI;

        public void Build(SeaSim sim, GameRules rules)
        {
            s = sim; g = rules;
            MakeCanvas("바다 화면", 0);

            // 위: 내구도 / 잡은 수, 찌, 메뉴 / 어디로 안내할지
            top = Panel("위", root, new Vector2(.5f, 1), 0, -12, 358, 54, Dark).gameObject;
            placeT = Label(top.transform, "", 14, Color.white, TextAnchor.MiddleLeft, 14, 26, 220, 20);
            durT = Label(top.transform, "", 14, Color.white, TextAnchor.MiddleRight, 224, 26, 120, 20);
            var bar = Panel("막대", top.transform, new Vector2(0, 0), 14, 10, 330, 9, new Color(1, 1, 1, .25f), 4.5f);
            durI = Panel("남은 내구도", bar, new Vector2(0, 0), 0, 0, 330, 9, Green, 4.5f).GetComponent<Image>(); durFill = (RectTransform)durI.transform;
            var bagP = Panel("잡은 수", root, new Vector2(0, 1), 16, -74, 60, 44, Dark); bagT = Label(bagP, "", 14, Color.white, TextAnchor.MiddleCenter, 0, 0, 60, 44); bagG = bagP.gameObject;
            baitT = Button("찌", root, new Vector2(0, 1), 82, -74, 112, 44, Dark, Color.white, 13, delegate { if (!g.NextBait()) { flash = "찌는 상점에서 살 수 있어요"; flashT = 2.2f; } }); baitB = baitT.transform.parent.gameObject; baitT.rectTransform.anchoredPosition = new Vector2(32, 0); baitT.rectTransform.sizeDelta = new Vector2(76, 44); baitT.alignment = TextAnchor.MiddleLeft;
            baitP = BaitPic(baitB.transform, 0, new Vector2(0, .5f), 5, 0, 26);
            menuB = MenuButton(root, new Vector2(1, 1), -16, -74, 52, 44, Dark, Color.white, delegate { if (menu != null) menu(); });

            // 찌처럼 누를 때마다 낚시 포인트와 마을 워프가 번갈아 바뀐다
            guideT = Button("안내", root, new Vector2(0, 1), 16, -126, 250, 44, Dark, Color.white, 14, delegate { if (home == null || tut && (!tutHome || s.returning)) return; home(); if (tut) return; flash = s.returning ? "마을 워프로 안내할게요" : s.school != null ? "물고기 떼로 안내할게요" : "낚시 포인트로 안내할게요"; flashT = 1.6f; }); guide = guideT.transform.parent.gameObject; Mark("guide", guideT); guideT.alignment = TextAnchor.MiddleLeft; guideT.rectTransform.anchoredPosition = new Vector2(42, 0); guideT.rectTransform.sizeDelta = new Vector2(150, 44);
            swapG = Panel("바꾸기", guide.transform, new Vector2(1, .5f), -8, 0, 52, 28, new Color(1, 1, 1, .16f), 9).gameObject; Label(swapG.transform, "바꾸기", 12, Color.white, TextAnchor.MiddleCenter, 0, 0, 52, 28);
            var ar = new GameObject("화살표", typeof(RectTransform), typeof(Image)); ar.transform.SetParent(guide.transform, false); arrow = (RectTransform)ar.transform; arrowI = ar.GetComponent<Image>(); arrowI.sprite = arrowSprite; arrowI.raycastTarget = false;
            arrow.anchorMin = arrow.anchorMax = new Vector2(0, .5f); arrow.anchoredPosition = new Vector2(22, 0); arrow.sizeDelta = new Vector2(22, 22);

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
            bigR = Panel("대어", root, new Vector2(.5f, 1), 0, -240, 216, 76, Gold, 24); bigR.pivot = new Vector2(.5f, .5f); big = bigR.gameObject; bigT = Label(big.transform, "대어!", 40, new Color32(150, 30, 20, 255), TextAnchor.MiddleCenter, 0, 0, 216, 76);
            warn = Panel("돌풍", root, new Vector2(.5f, 1), 0, -200, 270, 74, Dark, 16).gameObject; warnT = Label(warn.transform, "", 22, Color.white, TextAnchor.MiddleCenter, 0, 32, 270, 34);
            Label(warn.transform, "제때 닻을 내리면 피해가 절반이에요", 13, Color.white, TextAnchor.MiddleCenter, 0, 10, 270, 20);
            msg = Panel("알림", root, new Vector2(.5f, 1), 0, -206, 320, 44, new Color32(7, 20, 28, 244)).gameObject; msgT = Label(msg.transform, "", 16, Color.white, TextAnchor.MiddleCenter, 0, 0, 320, 44);
            tip = Panel("도움말", root, new Vector2(.5f, 0), 0, 196, 320, 34, new Color32(7, 20, 28, 218), 10).gameObject; tipT = Label(tip.transform, "", 13, Color.white, TextAnchor.MiddleCenter, 0, 0, 320, 34);

            // 아래: 조이스틱, 자동 전진, 큰 버튼
            var st = Round("조이스틱", root, new Vector2(0, 0), 24, 40, 128, new Color32(7, 20, 28, 178)); st.GetComponent<Image>().raycastTarget = true; stick = st.gameObject.AddComponent<Stick>();
            var kn = Round("손잡이", st, new Vector2(.5f, .5f), 0, 0, 56, Cream); kn.anchorMin = kn.anchorMax = kn.pivot = new Vector2(.5f, .5f); kn.anchoredPosition = Vector2.zero; stick.knob = kn;
            autoT = Button("자동 전진\n꺼짐", root, new Vector2(0, 0), 161, 76, 84, 56, Dark, Color.white, 14, delegate { if (auto != null) auto(); }); auton = autoT.transform.parent.gameObject; autoI = auton.GetComponent<Image>();
            var a = Round("큰 버튼", root, new Vector2(1, 0), -20, 44, 116, Dark); a.GetComponent<Image>().raycastTarget = true; act = a.gameObject; actI = a.GetComponent<Image>(); actT = Label(a, "", 18, Color.white, TextAnchor.MiddleCenter, 0, 0, 116, 116);
            var hb = act.AddComponent<HoldButton>(); hb.down = delegate { if (press != null) press(); }; hb.up = delegate { if (release != null) release(); };
            enterB = Button("마을로 들어가기", root, new Vector2(1, 0), -16, 176, 134, 44, Color.white, Ink, 14, delegate { if (enter != null) enter(); }).transform.parent.gameObject;
            hereB = Button("여기서 낚시하기", root, new Vector2(1, 0), -16, 176, 134, 44, Color.white, Ink, 14, delegate { if (home != null) home(); }).transform.parent.gameObject;
            gauge = Panel("던지는 힘", root, new Vector2(1, 0), -146, 48, 16, 108, Dark, 8).gameObject; powFill = Panel("힘", gauge.transform, new Vector2(0, 0), 3, 3, 10, 0, Gold, 5); Ring(st, 128); Ring(a, 116); actE = a.Find("테두리").GetComponent<Image>();

            // 레벨업, 잡은 물고기, 침몰
            lvl = Panel("레벨업", root, new Vector2(.5f, 1), 0, -200, 230, 56, Gold, 18).gameObject; lvlT = Label(lvl.transform, "", 21, OnGold, TextAnchor.MiddleCenter, 0, 0, 230, 56);
            var c = Panel("잡은 물고기", root, new Vector2(.5f, 0), 0, 24, 358, 344, Cream, 20); card = c.gameObject;
            cGrade = Label(c, "", 13, new Color32(138, 92, 0, 255), TextAnchor.MiddleLeft, 20, 304, 200, 22); cardT = Label(c, "", 24, Ink, TextAnchor.MiddleLeft, 20, 270, 230, 34); cLen = Label(c, "", 17, Ink, TextAnchor.MiddleRight, 218, 270, 120, 34);
            regB = Button("도감에 등록하기 (이 물고기를 써요)", c, Vector2.zero, 20, 220, 318, 42, Color.white, Ink, 14, delegate { if (register != null) register(); }).transform.parent.gameObject;
            Label(c, "경험치", 14, Sub, TextAnchor.MiddleLeft, 20, 188, 120, 22); cXp = Label(c, "", 14, Ink, TextAnchor.MiddleRight, 138, 188, 200, 22);
            cLv = Label(c, "", 12, Sub, TextAnchor.MiddleLeft, 20, 166, 60, 18); var xb = Panel("경험치 막대", c, Vector2.zero, 74, 171, 264, 8, Line, 4); cBar = Panel("경험치", xb, Vector2.zero, 0, 0, 10, 8, Ink, 4);
            Label(c, "팔면 받는 골드", 14, Sub, TextAnchor.MiddleLeft, 20, 138, 140, 22); cPay = Label(c, "", 14, Ink, TextAnchor.MiddleRight, 138, 138, 200, 22);
            Label(c, "도감", 14, Sub, TextAnchor.MiddleLeft, 20, 112, 120, 22); cDex = Label(c, "", 14, Ink, TextAnchor.MiddleRight, 138, 112, 200, 22);
            cQuest = Label(c, "", 12, new Color32(138, 92, 0, 255), TextAnchor.MiddleLeft, 20, 86, 318, 20);
            nextT = Mark("next", Button("보관하기", c, Vector2.zero, 20, 20, 200, 52, Gold, OnGold, 16, delegate { asked = null; if (next != null) next(); })); nextR = (RectTransform)nextT.transform.parent;
            freeT = Button("놓아주기", c, Vector2.zero, 230, 20, 108, 52, Soft, Ink, 15, delegate { if (s.current == null) return; if (s.big && asked != s.current) { asked = s.current; return; } asked = null; if (free != null) free(); }); freeB = freeT.transform.parent.gameObject;
            var ed = Panel("끝", root, new Vector2(.5f, .5f), 0, 0, 330, 236, Cream, 22); end = ed.gameObject; endT = Label(ed, "배가 가라앉았어요", 23, Ink, TextAnchor.MiddleCenter, 0, 178, 330, 40); endS = Label(ed, "", 15, Ink, TextAnchor.UpperCenter, 20, 84, 290, 88); endS.horizontalOverflow = HorizontalWrapMode.Wrap;
            Button("마을로 돌아가기", ed, new Vector2(.5f, 0), 0, 20, 290, 50, Ink, Color.white, 16, delegate { if (sunkOk != null) sunkOk(); });
            keepT = Button("광고 보고 물고기 지키기", ed, new Vector2(.5f, 0), 0, 80, 290, 50, Gold, OnGold, 16, delegate { if (keep != null) keep(); }); keepB = keepT.transform.parent.gameObject;
        }

        int Trip { get { int n = 0; foreach (var f in g.s.bag) if (f.trip) n++; return n; } }
        public void ShowAll(bool on) { root.gameObject.SetActive(on); }

        public void Refresh(bool autoOn, float fps, bool low)
        {
            FitSafe();
            if (flashT > 0) flashT -= Time.unscaledDeltaTime; if (levelT > 0) levelT -= Time.unscaledDeltaTime;
            bool sail = s.mode == Mode.Sail, w = s.GustWarning, caught = s.mode == Mode.Caught, over = s.mode == Mode.Over, play = !caught && !over && s.mode != Mode.Arrive;
            float q = Mathf.Clamp01(s.dur / s.opt.maxDur);
            Set(durT, Mathf.CeilToInt(s.dur) + " / " + Mathf.RoundToInt(s.opt.maxDur)); durFill.sizeDelta = new Vector2(330 * q, 9); durI.color = q < .25f ? Red : q < .5f ? Gold : Green;
            Set(placeT, s.opt.spot + ". " + GameRules.SpotName[s.opt.spot] + " · 배 내구도"); Set(bagT, Trip + "마리");
            int bk = g.s.bait; Set(baitT, GameRules.BaitName[bk] + (bk > 0 ? " " + g.s.baits[bk] : "")); if (bk != baitShown) { baitShown = bk; baitP.uvRect = new Rect(bk * .25f, 0, .25f, 1); }
            bool gd = sail && !w && !(tut && s.near && !tutHome); Show(guide, gd); Show(swapG, !tut || tutHome && !s.returning);
            if (gd)
            {
                arrow.localRotation = Quaternion.Euler(0, 0, s.GoalAngle * Mathf.Rad2Deg); arrowI.color = s.returning ? Sky : s.school != null ? new Color32(255, 157, 77, 255) : (Color)Gold;
                Set(guideT, (s.returning ? "마을 워프 " : s.school != null ? "물고기 떼 " : "낚시 포인트 ") + Mathf.RoundToInt(s.GoalDistance) + "m" + (s.school != null && !s.returning ? " · " + Mathf.CeilToInt(s.school.t) + "초" : ""));
            }
            bool pull = s.mode == Mode.Pull; Show(tension, pull); Show(distG, pull); Show(bagG, play && !pull); Show(baitB, play && !pull && !tut); Show(menuB, play && !pull); Show(top, play);
            if (s.mode == Mode.Pull)
            {
                tenBand.anchoredPosition = new Vector2(326 * s.lo, 0); tenBand.sizeDelta = new Vector2(326 * (s.hi - s.lo), 20); tenMark.anchoredPosition = new Vector2(326 * Mathf.Clamp(s.ten, .01f, .99f), -6);
                bool risk = s.edgeTime > 0 || s.offTime > 2; riskI.color = risk ? new Color32(120, 30, 22, 225) : s.offTime > .8f ? new Color32(110, 74, 16, 215) : (Color32)Dark;
                Set(tenT, s.offTime > 2 ? "놓치기 직전이에요" : s.offTime > .8f ? "벗어났어요" : s.ten < s.lo ? "느슨해요" : s.ten > s.hi ? "너무 팽팽해요" : "좋아요"); Set(distT, Mathf.CeilToInt(s.dist) + "m");
            }
            Show(bite, s.mode == Mode.Bite);
            // 대어: 걸린 순간 톡 튀어나와 1.8초 동안 보인다
            bool bg = s.mode == Mode.Pull && s.big && s.tm < 1.8f; Show(big, bg); if (bg) bigR.localScale = Vector3.one * (s.tm < .12f ? .5f + s.tm / .12f * .7f : 1 + .2f * Mathf.Exp(-(s.tm - .12f) * 9) + .03f * Mathf.Sin(s.tm * 14));
             Show(warn, w); if (w) Set(warnT, "돌풍 " + Mathf.Max(1, Mathf.CeilToInt(3 - s.gustClock)) + "초 전");
            string ms = s.msg != "" ? s.msg : flashT > 0 ? flash : ""; Show(msg, play && !w && ms != "" && levelT <= 0); if (ms != "") Set(msgT, ms);
            Show(lvl, (caught || sail) && levelT > 0); if (levelT > 0) Set(lvlT, g.s.lv + "레벨이 됐어요!");
            string t = !play || w ? "" : sail ? (s.near && s.school != null ? "물고기 떼예요! " + s.school.n + "마리까지 금방 물어요" : "")
                : s.mode == Mode.Aim ? "손을 떼면 날아가요" : s.mode == Mode.Wait ? "찌가 가라앉을 때까지 기다리세요" : s.mode == Mode.Pull ? "누르면 오른쪽, 떼면 왼쪽 · 초록 칸을 따라가세요" : "";
            bool aim = s.mode == Mode.Aim; bool tp = !tut && t != "" && !(s.CanEnter && !s.near) && !s.AtPoint; Show(tip, tp); Set(tipT, t); if (tp) { var tr = (RectTransform)tip.transform; tr.sizeDelta = new Vector2(tipT.preferredWidth + 30, 34); tipT.rectTransform.sizeDelta = tr.sizeDelta; } Show(gauge, aim); if (aim) powFill.sizeDelta = new Vector2(10, 102 * s.power);
            Show(stick.gameObject, sail || aim); Show(auton, sail && !w); Set(autoT, autoOn ? "자동 전진\n켜짐" : "자동 전진\n꺼짐"); autoI.color = autoOn ? Gold : Dark; autoT.color = autoOn ? new Color32(43, 32, 0, 255) : (Color32)Color.white;
            Show(act, play); Show(enterB, s.CanEnter && !s.near && (!tut || s.returning)); Show(hereB, s.AtPoint && !w && !tut && !s.CanEnter);
            Set(actT, w ? "닻\n내리기" : sail ? (s.near ? "찌\n던지기" : "앞으로\n가기") : aim ? "떼면\n던지기" : s.mode == Mode.Bite ? "지금\n당기기" : s.mode == Mode.Wait || s.mode == Mode.Fly ? "기다리기" : "당기기");
            bool hot = w || (sail && s.near) || aim || s.mode == Mode.Bite || s.mode == Mode.Pull; actI.color = hot ? Gold : Dark; actE.color = hot ? Color.white : new Color(1, 1, 1, .75f); actT.color = hot ? new Color32(43, 32, 0, 255) : (Color32)Color.white;
            Show(card, caught && s.tm > .5f);
            if (caught && s.current != null)
            {
                var f = s.current; var b = f.S; Set(cGrade, b.IsTrash ? "쓰레기" : b.grade + "등급 " + GameRules.GradeName[b.grade]); Set(cardT, b.name); Set(cLen, b.IsTrash ? "" : f.l.ToString("0.0") + "cm");
                bool has = g.s.dex[f.n] > 0; Show(regB, !has && !registered); Set(cXp, "+" + ((int)g.XpOf(f)).ToString("#,0")); double nd = GameRules.Need(g.s.lv); Set(cLv, "Lv." + g.s.lv); cBar.sizeDelta = new Vector2(Mathf.Max(8, 264 * Mathf.Clamp01((float)(g.s.xp / nd))), 8);
                int us; double p = g.SellSum(new[] { f }, out us); Set(cPay, registered ? "도감에 넣었어요" : p.ToString("#,0") + (us > 0 ? " (이벤트 2배)" : "")); Set(cDex, registered ? "방금 등록했어요" : has ? "등록했어요" : "아직 없어요"); Set(cQuest, g.QuestLine(f));
                // 보관하기가 기본. 튜토리얼이거나 도감에 넣어서 남은 물고기가 없으면 큰 단추 하나만 둔다
                bool fr = !tut && !registered; Show(freeB, fr); float nw = fr ? 200 : 318; nextR.sizeDelta = new Vector2(nw, 52); nextT.rectTransform.sizeDelta = new Vector2(nw, 52); Set(nextT, registered ? "계속 낚시" : "보관하기"); Set(freeT, asked == f ? "정말요?" : b.IsTrash ? "버리기" : "놓아주기\n경험치 +" + (int)g.FreeXp(f));
            }
            Show(end, over && s.tm > .8f);
            // 광고로 물고기를 지킬 수 있으면 창을 키워 단추 자리를 만든다
            bool offer = over && Ads.On && !tut && !sunkKept && g.CanKeep; Show(keepB, offer); float up = offer ? 60 : 0; ((RectTransform)end.transform).sizeDelta = new Vector2(330, 236 + up); endT.rectTransform.anchoredPosition = new Vector2(0, 178 + up); endS.rectTransform.anchoredPosition = new Vector2(20, 84 + up); if (offer) Set(keepT, Ads.By + " 물고기 " + sunkFish + "마리 지키기");
            if (over && sunkKept) Set(endS, "물고기 " + sunkFish + "마리를 모두 지켰어요! 마을에 가면 소지품에 있어요." + (sunkXp > 0 ? " 경험치는 " + sunkXp.ToString("#,0") + "을 잃었어요." : ""));
            else if (over) Set(endS, sunkSafe ? (sunkFish > 0 ? "이번에 잡은 " + sunkFish + "마리를 놓쳤어요. " : "") + "5레벨까지는 초보자 보호로 경험치는 그대로이고, 배는 말끔히 고쳐 드려요." : (sunkFish > 0 ? "이번에 잡은 " + sunkFish + "마리를 놓치고 " : "") + "경험치 " + sunkXp.ToString("#,0") + "을 잃었어요.");
        }
    }
}
