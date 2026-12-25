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

        void OnEnable() { Application.logMessageReceived += OnLog; }
        void OnDisable() { Application.logMessageReceived -= OnLog; }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Log || stack.Contains("UnityEditor.Search")) return;
            string k = type + ": " + msg + "\n    " + stack.Split('\n')[0]; int n; logs.TryGetValue(k, out n); logs[k] = n + 1;
        }

        IEnumerator Start()
        {
            UnityEditor.SessionState.EraseBool(Key);
            Directory.CreateDirectory(Dir); foreach (var f in Directory.GetFiles(Dir, "*.png")) File.Delete(f); File.Delete(Dir + "done.txt");
            Application.runInBackground = true; var g = GameMain.Me; g.bot = true; s = g.Sim;
            Line("Unity " + Application.unityVersion + ", " + SystemInfo.graphicsDeviceName + ", " + SystemInfo.graphicsDeviceType);
            Line("화면 " + Screen.width + "x" + Screen.height + ", 색 공간 " + QualitySettings.activeColorSpace + ", 그리기 방식 " + (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null ? "기본" : UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name));
            foreach (var n in new[] { "HaedamSea", "HaedamSky", "HaedamModel", "HaedamFx" })
            {
                var sh = Resources.Load<Shader>("Shaders/" + n);
                Line("셰이더 " + n + ": " + (sh == null ? "없음" : !sh.isSupported ? "지원 안 됨" : UnityEditor.ShaderUtil.ShaderHasError(sh) ? "오류" : "정상"));
            }
            yield return new WaitForSecondsRealtime(3);

            // 실제로 한 번 몰고, 낚고, 돌아온다
            yield return Snap("출발");
            s.Press(); yield return new WaitForSecondsRealtime(2.5f); yield return Snap("앞으로 가기");
            Line("2.5초 전진한 뒤 속도 " + s.v.ToString("0.00") + ", 이동 " + Mathf.Sqrt(s.x * s.x + s.z * s.z).ToString("0.0") + "m");
            yield return Sail(delegate { return s.near; }, 60); s.Release(); yield return Snap("포인트 도착");
            s.Press(); yield return new WaitForSecondsRealtime(1); yield return Snap("던지는 힘"); s.Release();
            yield return new WaitForSecondsRealtime(.5f); yield return Snap("찌 날아감");
            yield return Until(delegate { return s.mode == Mode.Wait && s.tm > .9f; }, 5); yield return Snap("기다리기");
            yield return Until(delegate { return s.mode == Mode.Bite && s.tm > .15f; }, 10); yield return Snap("입질");
            s.Press(); float t = 0; bool a = false, moved = false;
            while (s.mode == Mode.Pull && t < 90)
            {
                t += Mathf.Min(.1f, Time.unscaledDeltaTime); bool want = s.ten < (s.lo + s.hi) / 2; if (want != s.held) { if (want) s.Press(); else s.Release(); }
                if (!a && t > 2) { a = true; yield return Snap("줄다리기"); }
                if (!moved && t > 5) { moved = true; yield return Snap("줄다리기 뒤쪽"); }
                yield return null;
            }
            Line("줄다리기 " + t.ToString("0.0") + "초, 결과 " + s.mode);
            if (s.mode == Mode.Caught) { yield return new WaitForSecondsRealtime(1.5f); yield return Snap("잡은 물고기"); s.Next(); }

            // 물고기 떼, 암초, 돌풍
            s.school = new School { t = 25, n = 3 }; s.point = new P2(s.x - Mathf.Sin(s.yaw) * 14, s.z - Mathf.Cos(s.yaw) * 14);
            yield return new WaitForSecondsRealtime(1.2f); yield return Snap("물고기 떼"); s.school = null;
            var r = s.reefs[0]; r.x = s.x - Mathf.Sin(s.yaw + .25f) * 13; r.z = s.z - Mathf.Cos(s.yaw + .25f) * 13; r.r = 2; r.on = true; r.y = -.25f; yield return new WaitForSecondsRealtime(.4f); yield return Snap("암초"); r.x = 0; r.z = 900; r.on = false;
            s.point = new P2(s.x - Mathf.Sin(s.yaw) * 30, s.z - Mathf.Cos(s.yaw) * 30);
            s.gust = 8; s.gustClock = 0; s.anchored = false; yield return new WaitForSecondsRealtime(1.6f); yield return Snap("돌풍 예고"); s.Press();
            yield return Until(delegate { return s.gustClock > 3.3f; }, 5); yield return Snap("돌풍 맞음"); s.gust = 0; yield return new WaitForSecondsRealtime(3);

            // 귀환
            if (!s.returning) s.ToggleReturn(); yield return new WaitForSecondsRealtime(.5f); yield return Snap("귀환 시작");
            yield return Sail(delegate { return s.CanEnter; }, 90); s.Release(); yield return Snap("마을 앞"); s.Enter(); yield return new WaitForSecondsRealtime(1.2f); yield return Snap("도착");
            s.Begin(SeaOptions.For(1, 1, 1, 100)); GameMain.Me.View.Snap(); s.dur = .3f; yield return new WaitForSecondsRealtime(2.5f); yield return Snap("침몰");

            // 속도
            s.Begin(SeaOptions.For(1, 1, 1, 100)); GameMain.Me.View.Snap(); Application.targetFrameRate = -1; bool low = GameMain.Me.View.Low;
            foreach (bool l in new[] { false, true, false, true })
            {
                GameMain.Me.View.Low = l; yield return new WaitForSecondsRealtime(3); int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup; yield return new WaitForSecondsRealtime(4);
                Line("PC 속도(화질 " + (l ? "가볍게" : "높게") + "): 초당 " + ((Time.frameCount - f0) / (Time.realtimeSinceStartup - t0)).ToString("0") + "장");
            }
            GameMain.Me.View.Low = low; Application.targetFrameRate = 60;
            Line(""); Line("오류와 경고 " + logs.Count + "종류"); foreach (var e in logs) Line("- " + e.Value + "번 " + e.Key);
            File.WriteAllText(Dir + "report.txt", report.ToString(), Encoding.UTF8); File.WriteAllText(Dir + "done.txt", "끝");
            Debug.Log("해담호: 자동 점검을 마쳤어요."); UnityEditor.EditorApplication.isPlaying = false;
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
            Line(file + " " + name + " | " + s.mode + ", 초당 " + GameMain.Me.Fps.ToString("0") + "장"); Layout();
            yield return null; yield return null;
        }

        // 화면 밖으로 나가거나, 칸보다 긴 글자, 서로 겹친 칸, 눌리지 않는 버튼
        void Layout()
        {
            var c = new Vector3[4]; var panels = new List<KeyValuePair<string, Rect>>();
            foreach (var tx in Object.FindObjectsByType<Text>())
            {
                if (tx.text == "") continue; float w = tx.preferredWidth, h = tx.preferredHeight; var r = tx.rectTransform.rect;
                if (w > r.width + 1 || h > r.height + 3) Line("   글자가 칸보다 큼: \"" + tx.text.Replace("\n", "/") + "\" " + w.ToString("0") + "x" + h.ToString("0") + " > " + r.width.ToString("0") + "x" + r.height.ToString("0"));
            }
            foreach (var im in Object.FindObjectsByType<Image>())
            {
                var p = im.transform.parent; if (p == null || p.name != "안전 영역") continue;
                im.rectTransform.GetWorldCorners(c); var r = Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
                if (r.xMin < -1 || r.yMin < -1 || r.xMax > Screen.width + 1 || r.yMax > Screen.height + 1) Line("   화면 밖: " + im.name);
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
