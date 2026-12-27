// 자동 점검: 게임을 스스로 진행하면서 화면을 찍고 오류, 글자 배치, 속도를 적는다. 앱에는 들어가지 않는다.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Haedamho.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Haedamho
{
    public class AutoCheck : MonoBehaviour
    {
        public const string Key = "haedam_check";
        const string Dir = "Check/";
        readonly StringBuilder report = new StringBuilder();
        readonly Dictionary<string, int> logs = new Dictionary<string, int>();
        SeaSim s;
        int shot;

        /// 점검용 저장. 실제 저장 파일은 건드리지 않는다.
        public static SaveData Demo()
        {
            var d = new SaveData { tut = 100, lv = 17, xp = 4200, gold = 48250, rod = 7, boat = 8, dur = 171, spot = 1, sel = 4, bait = 1 }; d.baits = new[] { 0, 12, 4, 0 };
            foreach (int i in new[] { 0, 1, 2, 3, 5, 8, 9, 12, 14, 20, 27, 60, 62 }) { var q = Species.All[i]; d.dex[i] = q.min + (q.max - q.min) * .7f; }
            foreach (int i in new[] { 30, 22, 15, 9, 8, 6, 3, 2, 1, 61, 60 }) { var q = Species.All[i]; d.bag.Add(new Fish { n = i, l = q.IsTrash ? 1 : Mathf.Round((q.min + (q.max - q.min) * .55f) * 5) / 5, at = 3, locked = i == 22 }); }
            foreach (int i in new[] { 0, 3, 8, 12, 14, 20, 27, 33 }) { var q = Species.All[i]; d.tanks[0].f.Add(new Fish { n = i, l = q.min + (q.max - q.min) * .6f, at = 1 }); }
            return d;
        }

        void OnEnable() { Application.logMessageReceived += OnLog; }
        void OnDisable() { Application.logMessageReceived -= OnLog; }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Log || stack.Contains("UnityEditor.Search")) return;
            string k = type + ": " + msg + "\n    " + stack.Split('\n')[0]; int n; logs.TryGetValue(k, out n); logs[k] = n + 1;
        }

        static string On(string n) { return Sfx.Sounding(n) ? "남" : "안 남"; }
        IEnumerator Start()
        {
            UnityEditor.SessionState.EraseBool(Key);
            Directory.CreateDirectory(Dir); foreach (var f in Directory.GetFiles(Dir, "*.png")) File.Delete(f); File.Delete(Dir + "done.txt");
            Application.runInBackground = true; var g = GameMain.Me; g.bot = true; s = g.Sim;
            Line("Unity " + Application.unityVersion + ", " + SystemInfo.graphicsDeviceName + ", " + SystemInfo.graphicsDeviceType);
            Line("화면 " + Screen.width + "x" + Screen.height + ", 색 공간 " + QualitySettings.activeColorSpace + ", 그리기 방식 " + (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null ? "기본" : UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name));
            foreach (var n in new[] { "HaedamSea", "HaedamSky", "HaedamModel", "HaedamFx", "HaedamDeep" })
            {
                var sh = Resources.Load<Shader>("Shaders/" + n);
                Line("셰이더 " + n + ": " + (sh == null ? "없음" : !sh.isSupported ? "지원 안 됨" : UnityEditor.ShaderUtil.ShaderHasError(sh) ? "오류" : "정상"));
            }
            yield return new WaitForSecondsRealtime(3);

            // 튜토리얼을 처음부터 끝까지
            var ui = g.Ui; var R = g.Rules; yield return Teach(g);
            // 여기서부터는 17레벨 시험용 저장으로
            var demo = Demo(); foreach (var f in typeof(SaveData).GetFields()) f.SetValue(R.s, f.GetValue(demo)); g.Tutor.Reload(); s.tut = false; g.ToTownNow(); yield return Wait(1.5f);

            // 마을
            yield return Snap("마을"); if (g.Town.Forging) Line("!! 강화 중");
            foreach (var k in TownView.Places) { var b = g.Town.ScreenBox(k); Line("   " + k + " 칸 " + b.x.ToString("0") + "," + b.y.ToString("0") + " " + b.width.ToString("0") + "x" + b.height.ToString("0")); }
            foreach (var q in new[] { "shop,.35,.5,상점", "smith,.6,.5,대장간", "pier,.5,.45,선착장", "aqua,.5,.6,수족관", "pier,.93,.35,선착장" }) { var w = q.Split(','); var b = g.Town.ScreenBox(w[0]); PointAt(new Vector2(b.x + b.width * float.Parse(w[1], System.Globalization.CultureInfo.InvariantCulture), b.y + b.height * float.Parse(w[2], System.Globalization.CultureInfo.InvariantCulture)), w[3]); }
            ui.Open("shop"); yield return Wait(3); yield return Snap("상점 팔기"); long g0 = R.s.gold; int c0 = R.s.bag.Count; yield return Tap("G", 0); yield return Wait(.6f); Line("   한 마리 팔기: 골드 +" + (R.s.gold - g0) + ", 소지품 " + c0 + " → " + R.s.bag.Count); ui.CheckTab(1); yield return Wait(.5f); yield return Snap("상점 찌"); int sq = R.s.baits[2]; yield return Watch("광고 보기", "시험 광고"); Line("   광고로 오징어 찌 " + sq + " → " + R.s.baits[2]);
            ui.Open("town"); yield return Wait(1.5f); ui.Open("smith"); yield return Wait(3); yield return Snap("대장간"); int r0 = R.s.rod; ui.CheckHit(false); yield return Wait(.75f); yield return Snap("강화 들기"); yield return Wait(.27f); yield return Snap("강화 치기"); yield return Wait(2.6f); yield return Snap("강화 결과"); yield return Until(delegate { return !ui.Busy; }, 8); Line("   낚싯대 " + r0 + " → " + R.s.rod + "레벨");
            ui.Open("town"); yield return Wait(1.5f); ui.Open("pier"); yield return Wait(3); yield return Snap("선착장 출항"); ui.CheckTab(1); yield return Wait(.5f); R.s.dur = R.MaxDur * .4f; ui.Redraw(); yield return Wait(.3f); yield return Snap("선착장 수리와 강화"); float d0 = R.s.dur; yield return Watch("광고 보고 30%", ""); Line("   광고로 배 수리 " + d0.ToString("0") + " → " + R.s.dur.ToString("0")); ui.CheckHit(true); yield return Wait(3.9f); yield return Snap("배 강화 결과"); yield return Until(delegate { return !ui.Busy; }, 8);
            ui.Open("town"); yield return Wait(1); ui.Open("aqua"); yield return Wait(1.5f); yield return Snap("수족관"); ui.CheckShut(true); yield return Wait(1.2f); yield return Snap("수족관 넓게 보기"); ui.Open("town"); yield return Wait(1);
            ui.OpenMenu(); yield return Wait(.3f); yield return Snap("메뉴"); ui.CheckClose(); ui.OpenSet(); yield return Wait(.3f); yield return Snap("설정");
            // 로그인과 기록 보관(PC 시험 서버). 다른 휴대폰의 기록과 엇갈리게 해서 고르는 창까지 본다
            Press("Google로 로그인"); yield return Wait(.6f); yield return Snap("로그인한 설정"); Line("   로그인 " + (g.Account.In ? "됨" : "!! 안 됨") + ", 서버 기록 " + g.Pc.box.rev + "번째"); ui.CheckClose(); long gold = R.s.gold; string mine = JsonUtility.ToJson(R.s);
            g.Pc.Put(mine, "other", new Cloud.Sum { lv = 21, gold = 88000, dex = 34, rod = 9, boat = 11 }); R.s.gold += 5; yield return Until(delegate { return g.Account.Clash != null; }, 45); yield return Wait(.4f); yield return Snap("기록 고르기"); g.Account.Choose(true); yield return Wait(.8f); Line("   보관된 기록으로 " + (R.s.gold == gold && g.Account.Clash == null && !ui.Covered ? "바뀜" : "!! 안 바뀜 " + R.s.gold)); yield return Snap("기록을 불러온 마을");
            ui.OpenDex(); yield return Wait(.4f); yield return Snap("도감"); ui.CheckClose(); ui.OpenQuest(); yield return Wait(.4f); yield return Snap("의뢰"); R.Swap(0); ui.OpenQuest(); yield return Wait(.3f); yield return Watch("광고 보고", ""); yield return Snap("의뢰를 광고로 바꾼 뒤"); ui.CheckClose();
            R.announce = 4; ui.Arrive(); yield return Wait(.4f); yield return Snap("새 낚시터 안내"); ui.CheckClose(); R.s.sel = 1; R.s.dur = R.MaxDur;

            // 실제로 나가서 한 번 몰고, 낚고, 돌아온다
            ui.depart(); yield return Until(delegate { return !g.InTown; }, 5); yield return Wait(1); yield return Snap("출발");
            // 소리 스위치가 정말 소리를 멈추는지. 점검이 끝나면 원래 설정으로 돌려놓는다
            bool fx = Sfx.EffectOn, mu = Sfx.MusicOn; Sfx.EffectOn = Sfx.MusicOn = true; yield return Wait(1.5f); Line("소리 모두 켬: 바다 음악 " + On("seasong") + ", 마을 음악 " + On("music") + ", 파도 " + On("sea"));
            Sfx.MusicOn = false; yield return Wait(1.5f); Line("음악만 끔: 바다 음악 " + On("seasong") + ", 파도 " + On("sea")); Sfx.MusicOn = true; Sfx.EffectOn = false; yield return Wait(1.5f); Line("효과음만 끔: 바다 음악 " + On("seasong") + ", 파도 " + On("sea")); Sfx.EffectOn = fx; Sfx.MusicOn = mu;
            s.Press(); yield return new WaitForSecondsRealtime(2.5f); yield return Snap("앞으로 가기");
            Line("2.5초 전진한 뒤 속도 " + s.v.ToString("0.00") + ", 이동 " + Mathf.Sqrt(s.x * s.x + s.z * s.z).ToString("0.0") + "m");
            yield return Sail(delegate { return s.near; }, 60); s.Release(); yield return Snap("포인트 도착");
            s.Press(); yield return new WaitForSecondsRealtime(1); yield return Snap("던지는 힘"); s.Release();
            yield return new WaitForSecondsRealtime(.5f); yield return Snap("찌 날아감");
            yield return Until(delegate { return s.mode == Mode.Wait && s.tm > .9f; }, 5); yield return Snap("기다리기");
            yield return Until(delegate { return s.mode == Mode.Bite && s.tm > .15f; }, 10); yield return Snap("입질");
            s.Press(); float t = 0; bool a = false, moved = false, bigShot = false;
            while (s.mode == Mode.Pull && t < 90)
            {
                t += Mathf.Min(.1f, Time.unscaledDeltaTime); bool want = s.ten < (s.lo + s.hi) / 2; if (want != s.held) { if (want) s.Press(); else s.Release(); }
                if (!bigShot && t > .3f) { bigShot = true; s.big = true; yield return Snap("대어 알림"); s.big = false; }
                if (!a && t > 2) { a = true; yield return Snap("줄다리기"); }
                if (!moved && t > 5) { moved = true; yield return Snap("줄다리기 뒤쪽"); }
                yield return null;
            }
            Line("줄다리기 " + t.ToString("0.0") + "초, 결과 " + s.mode);
            if (s.mode == Mode.Caught) { yield return new WaitForSecondsRealtime(1.5f); yield return Snap("잡은 물고기"); var big = Species.All[43]; s.current = new Fish { n = 43, l = big.max, at = 1, trip = true }; yield return Wait(.3f); yield return Snap("낚은 개복치"); s.Next(); ui.OpenMenu(); yield return Wait(.3f); yield return Snap("바다에서 메뉴"); ui.CheckClose(); ui.OpenDex(); yield return Wait(.4f); yield return Snap("바다에서 도감"); ui.CheckClose(); }

            // 물고기 떼, 암초, 돌풍
            s.school = new School { t = 25, n = 3 }; s.point = new P2(s.x - Mathf.Sin(s.yaw) * 14, s.z - Mathf.Cos(s.yaw) * 14);
            yield return new WaitForSecondsRealtime(1.2f); yield return Snap("물고기 떼"); s.school = null;
            var r = s.reefs[0]; r.x = s.x - Mathf.Sin(s.yaw + .25f) * 13; r.z = s.z - Mathf.Cos(s.yaw + .25f) * 13; r.r = 2; r.on = true; r.y = -.25f; yield return new WaitForSecondsRealtime(.4f); yield return Snap("암초"); r.x = 0; r.z = 900; r.on = false;
            s.point = new P2(s.x - Mathf.Sin(s.yaw) * 30, s.z - Mathf.Cos(s.yaw) * 30);
            s.gust = 8; s.gustClock = 0; s.anchored = false; yield return new WaitForSecondsRealtime(1.6f); yield return Snap("돌풍 예고"); s.Press();
            yield return Until(delegate { return s.gustClock > 3.3f; }, 5); yield return Snap("돌풍 맞음"); s.gust = 0; yield return new WaitForSecondsRealtime(3);

            // 귀환
            if (!s.returning) s.ToggleReturn(); yield return new WaitForSecondsRealtime(.5f); yield return Snap("귀환 시작"); s.ToggleReturn(); yield return new WaitForSecondsRealtime(.5f); yield return Snap("다시 낚시 포인트 안내"); s.ToggleReturn();
            yield return Sail(delegate { return s.CanEnter; }, 90); s.Release(); yield return Snap("마을 앞"); s.Enter(); yield return Until(delegate { return g.InTown; }, 6); yield return Wait(1); yield return Snap("마을에 돌아옴");
            R.s.sel = 3; ui.depart(); yield return Until(delegate { return !g.InTown; }, 5); yield return Wait(1.5f); yield return Snap("안개 만"); ui.CheckClose();
            R.s.bag.Add(new Fish { n = 3, l = 20, at = 3, trip = true }); R.s.bag.Add(new Fish { n = 8, l = 30, at = 3, trip = true }); int b0 = R.s.bag.Count;
            s.dur = .3f; yield return new WaitForSecondsRealtime(2.5f); yield return Snap("침몰"); yield return Watch("지키기", ""); yield return Snap("침몰 뒤 물고기 지킴"); Line("   물고기 " + b0 + " → " + R.s.bag.Count + "마리");

            // 속도
            s.Begin(SeaOptions.For(1, 1, 1, 100)); GameMain.Me.View.Snap(); GameMain.Me.hold = true; Application.targetFrameRate = -1; bool low = GameMain.Me.View.Low;
            foreach (bool l in new[] { false, true, false, true })
            {
                GameMain.Me.View.Low = l; yield return new WaitForSecondsRealtime(3); int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup; yield return new WaitForSecondsRealtime(4);
                Line("PC 속도(화질 " + (l ? "가볍게" : "높게") + "): 초당 " + ((Time.frameCount - f0) / (Time.realtimeSinceStartup - t0)).ToString("0") + "장");
            }
            GameMain.Me.View.Low = low; Application.targetFrameRate = GameMain.Me.Heat.Rate; GameMain.Me.hold = false;
            var sb = new StringBuilder("난 소리:"); foreach (var e in Sfx.Played) sb.Append(" " + e.Key + "x" + e.Value); Line(sb.ToString()); var vb = new StringBuilder("난 진동:"); foreach (var e in Buzz.Played) vb.Append(" " + e.Key + "x" + e.Value); Line(vb.ToString()); Line("없는 소리 파일: " + (Sfx.Missing.Count == 0 ? "없음" : string.Join(", ", Sfx.Missing.ToArray())));
            Line(""); Line("오류와 경고 " + logs.Count + "종류"); foreach (var e in logs) Line("- " + e.Value + "번 " + e.Key);
            File.WriteAllText(Dir + "report.txt", report.ToString(), Encoding.UTF8); File.WriteAllText(Dir + "done.txt", "끝");
            Debug.Log("해담호: 자동 점검을 마쳤어요."); UnityEditor.EditorApplication.isPlaying = false;
        }

        // 튜토리얼 안내대로만 누른다. 진짜 누르기처럼 그 자리에서 맨 위에 있는 것을 누른다.
        IEnumerator Teach(GameMain g)
        {
            var T = g.Tutor; string prev = ""; var seen = new HashSet<string>(); float t = 0, same = 0; int stuck = 0;
            while (T.On && t < 400)
            {
                float dt = Mathf.Min(.1f, Time.unscaledDeltaTime); t += dt; same += dt; var n = T.Now; string key = n == null ? "" : n.h + n.t + n.q; if (key != prev) { prev = key; same = 0; }
                if (!g.InTown)
                {
                    float a = s.GoalAngle; g.botX = n == null || s.returning ? (a > .05f ? -1 : a < -.05f ? 1 : 0) : 0;
                    if (s.mode == Mode.Sail && n != null && n.q != null) { s.Release(); } else if (s.mode == Mode.Sail) { if (s.CanEnter && s.returning) { if (same > 1) s.Enter(); } else if (s.near ? same > 1.2f : !s.inForward && same > 1) s.Press(); }
                    else if (s.mode == Mode.Aim) { if (s.power > .5f) s.Release(); } else if (s.mode == Mode.Bite) { if (s.tm > 1) s.Press(); }
                    else if (s.mode == Mode.Pull) { bool want = s.ten < (s.lo + s.hi) / 2; if (want != s.held) { if (want) s.Press(); else s.Release(); } }
                }
                if (n != null && same > .5f && seen.Add(key)) yield return Snap("튜토리얼 " + T.Step + ": " + (n.h != "" ? n.h : n.t));
                if (n != null && (n.b != "" || n.q != null) && same > .9f)
                {
                    same = 0; Vector2 p; if (n.b != "") { T.Press(); }
                    else if (T.Target(out p))
                    {
                        var hits = new List<RaycastResult>(); var e = new PointerEventData(EventSystem.current) { position = p }; EventSystem.current.RaycastAll(e, hits); var b = hits.Count > 0 ? hits[0].gameObject.GetComponentInParent<Button>() : null;
                        if (b == null) Line("!! 튜토리얼에서 안 눌림: " + n.t + " → " + (hits.Count > 0 ? hits[0].gameObject.name : "없음")); else b.onClick.Invoke();
                    }
                    if (++stuck > 60) { Line("!! 튜토리얼이 멈춤: " + T.Step + " " + n.t); break; }
                }
                yield return null;
            }
            g.botX = 0; Line("튜토리얼 " + t.ToString("0") + "초, 단계 " + T.Step + ", 골드 " + g.Rules.s.gold + ", 낚싯대 " + g.Rules.s.rod + ", 배 " + g.Rules.s.boat + ", 새우 찌 " + g.Rules.s.baits[1]); if (T.On) T.Skip(); yield return Wait(1);
        }

        static WaitForSecondsRealtime Wait(float t) { return new WaitForSecondsRealtime(t); }

        // 글자가 tail로 끝나는 i번째 버튼을 진짜 누르기처럼 누른다
        IEnumerator Tap(string tail, int i)
        {
            foreach (var b in Object.FindObjectsByType<Button>()) { var t = b.GetComponentInChildren<Text>(); if (t == null || !t.text.EndsWith(tail) || !b.transform.IsChildOf(GameMain.Me.Ui.Root)) continue; if (i-- > 0) continue; b.onClick.Invoke(); yield break; }
            Line("!! 버튼을 못 찾음: " + tail);
        }

        // 광고 단추를 누르고 시험 광고를 끝까지 본다
        IEnumerator Watch(string button, string snap)
        {
            TestAd.Seconds = .5f; Press(button); yield return Wait(.2f);
            // 하던 의뢰는 "정말 바꾸기"로 한 번 더 묻는다
            if (!Ads.Busy && button == "광고 보고") { Press("정말 바꾸기"); yield return Wait(.2f); }
            if (!Ads.Busy) { Line("!! 광고가 안 열림: " + button); yield break; }
            if (snap != "") yield return Snap(snap); yield return Wait(.8f); Press("보상 받기"); yield return Wait(.6f); if (Ads.Busy) Line("!! 광고가 안 닫힘: " + button);
        }
        void Press(string has) { foreach (var b in Object.FindObjectsByType<Button>()) { var t = b.GetComponentInChildren<Text>(); if (t != null && t.text.Contains(has)) { b.onClick.Invoke(); return; } } Line("!! 버튼을 못 찾음: " + has); }

        // 화면의 한 점을 눌렀을 때 무엇이 눌리는지
        void PointAt(Vector2 p, string want)
        {
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = p }, hits); string got = hits.Count == 0 ? "없음" : hits[0].gameObject.name; Line("   " + p.x.ToString("0") + "," + p.y.ToString("0") + " 누르면 " + got + (got == want ? "" : "  !! " + want + "이어야 함"));
        }

        void Line(string v) { report.AppendLine(v); File.WriteAllText(Dir + "report.txt", report.ToString(), Encoding.UTF8); }

        IEnumerator Until(System.Func<bool> ok, float max) { float t = 0; while (!ok() && t < max) { t += Mathf.Min(.1f, Time.unscaledDeltaTime); yield return null; } if (t >= max) Line("!! 기다린 상태가 오지 않음, 지금 " + s.mode); }

        IEnumerator Sail(System.Func<bool> ok, float max)
        {
            float t = 0;
            while (!ok() && t < max)
            {
                t += Mathf.Min(.1f, Time.unscaledDeltaTime); float a = s.GoalAngle; GameMain.Me.botX = a > .05f ? -1 : a < -.05f ? 1 : 0;
                if (s.mode == Mode.Sail) { if (s.GustWarning) s.Press(); else if (!s.inForward) s.Press(); }
                yield return null;
            }
            GameMain.Me.botX = 0; if (t >= max) Line("!! 목표에 가지 못함, 남은 거리 " + s.GoalDistance.ToString("0"));
        }

        IEnumerator Snap(string name)
        {
            yield return null; yield return new WaitForEndOfFrame();
            string file = (++shot).ToString("00") + ".png"; ScreenCapture.CaptureScreenshot(Dir + file);
            Line(file + " " + name + " | " + (GameMain.Me.InTown ? "마을 " + GameMain.Me.Ui.place : s.mode.ToString()) + ", 초당 " + GameMain.Me.Fps.ToString("0") + "장(최대 " + GameMain.Me.Heat.Rate + ")"); Layout();
            yield return null; yield return null;
        }

        // 화면 밖으로 나가거나, 칸보다 긴 글자, 서로 겹친 칸, 눌리지 않는 버튼
        void Layout()
        {
            var c = new Vector3[4]; var panels = new List<KeyValuePair<string, Rect>>();
            foreach (var tx in Object.FindObjectsByType<Text>())
            {
                if (tx.text == "") continue; float w = tx.preferredWidth, h = tx.preferredHeight; var r = tx.rectTransform.rect;
                if (tx.horizontalOverflow == HorizontalWrapMode.Wrap ? h > r.height + 3 : w > r.width + 1 || h > r.height + 3) Line("   글자가 칸보다 큼: \"" + tx.text.Replace("\n", "/") + "\" " + w.ToString("0") + "x" + h.ToString("0") + " > " + r.width.ToString("0") + "x" + r.height.ToString("0"));
            }
            foreach (var im in Object.FindObjectsByType<Image>())
            {
                var p = im.transform.parent; if (p == null || p.name != "안전 영역" || im.name == "돌려 보기" || GameMain.Me.Ui.Busy && im.name == "창" || im.color.a < .02f) continue;
                im.rectTransform.GetWorldCorners(c); var r = Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
                if (r.xMin < -1 || r.yMin < -1 && im.name != "창" || r.xMax > Screen.width + 1 || r.yMax > Screen.height + 1) Line("   화면 밖: " + im.name);
                foreach (var o in panels) if (o.Value.Overlaps(r)) Line("   겹침: " + o.Key + " / " + im.name);
                panels.Add(new KeyValuePair<string, Rect>(im.name, r));
                if (!im.raycastTarget || EventSystem.current == null) continue;
                var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = r.center }, hits);
                if (hits.Count == 0 || !hits[0].gameObject.transform.IsChildOf(im.transform)) Line("   안 눌림: " + im.name);
            }
        }
    }
}
#endif
