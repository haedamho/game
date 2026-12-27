// 포글(웹)에서 돌 때만 쓰는 연결: 저장, 모델 파일, 소리, 진동, 선장 패스. 휴대폰과 PC에서는 아무 일도 하지 않는다.
using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Haedamho
{
    public class Web : MonoBehaviour
    {
        // 페이지가 이 이름으로 답을 보낸다
        const string Name = "HaedamWeb";
#if UNITY_WEBGL && !UNITY_EDITOR
        public static readonly bool On = true;
        [DllImport("__Internal")] static extern string HaedamStart();
        [DllImport("__Internal")] static extern void HaedamSave(string save, string set);
        [DllImport("__Internal")] static extern int HaedamSize(string name);
        [DllImport("__Internal")] static extern void HaedamRead(string name, byte[] to, int len);
        [DllImport("__Internal")] static extern void HaedamWant(string name);
        [DllImport("__Internal")] static extern void HaedamSound(string name, float vol);
        [DllImport("__Internal")] static extern void HaedamLoop(string name, float vol, float pitch);
        [DllImport("__Internal")] static extern void HaedamFeel(int kind);
        [DllImport("__Internal")] static extern int HaedamPass();
        [DllImport("__Internal")] static extern void HaedamOffer(string place);
        [DllImport("__Internal")] static extern void HaedamPlayable();
#else
        public static readonly bool On = false;
        static string HaedamStart() { return ""; }
        static void HaedamSave(string save, string set) { }
        static int HaedamSize(string name) { return -1; }
        static void HaedamRead(string name, byte[] to, int len) { }
        static void HaedamWant(string name) { }
        static void HaedamSound(string name, float vol) { }
        static void HaedamLoop(string name, float vol, float pitch) { }
        static void HaedamFeel(int kind) { }
        static int HaedamPass() { return 0; }
        static void HaedamOffer(string place) { }
        static void HaedamPlayable() { }
#endif
        [Serializable] class First { public string save = "", set = ""; public bool low; }
        static First first; static Web me; static Action<bool> answer; static string lastSave = "";

        /// 탭이 가려졌거나 포글이 멈추라고 한 동안
        public static bool Paused { get; private set; }
        /// 멈출 때 한 번 부른다
        public static Action onPause;

        static First Begin
        {
            get
            {
                if (first != null) return first; try { first = JsonUtility.FromJson<First>(HaedamStart()); } catch (Exception e) { Debug.LogWarning("해담호: 처음 정보를 읽지 못했어요. " + e.Message); }
                if (first == null) first = new First(); return first;
            }
        }
        public static void Use() { if (!On) return; me = new GameObject(Name).AddComponent<Web>(); DontDestroyOnLoad(me.gameObject); }

        // ---------- 저장 ----------
        public static string LoadSave() { return Begin.save; }
        public static string LoadSet() { return Begin.set; }
        /// 화면이 작은 메모리의 기기라서 처음부터 가볍게 그리는 게 나은지
        public static bool Low { get { return On && Begin.low; } }
        /// save가 null이면 설정만 바뀐 것
        public static void Save(string save) { if (!On) return; if (save != null) lastSave = save; HaedamSave(lastSave, Prefs.Text()); }

        // ---------- 파일 ----------
        static readonly HashSet<string> got = new HashSet<string>();
        /// 이 모델(과 그림)을 다 받았는지
        public static bool Has(string name) { return !On || got.Contains(name) || HaedamSize(name) > 0; }
        /// 먼저 받아 달라고 한다
        public static void Want(string name) { if (On) HaedamWant(name); }
        public static byte[] Bytes(string name)
        {
            if (!On) return null; int n = HaedamSize(name); if (n <= 0) return null; var b = new byte[n]; HaedamRead(name, b, n); got.Add(name); return b;
        }

        // ---------- 소리와 진동 ----------
        public static void Sound(string name, float vol) { HaedamSound(name, vol); }
        public static void Loop(string name, float vol, float pitch) { HaedamLoop(name, vol, pitch); }
        public static void Feel(int kind) { HaedamFeel(kind); }

        // ---------- 선장 패스 ----------
        /// 지금 살 수 있는지
        public static bool Sale { get { return On && (HaedamPass() & 1) != 0; } }
        public static bool Owned { get { return On && (HaedamPass() & 2) != 0; } }
        /// 패스 안내 창을 연다. 사면 true
        public static void Offer(string place, Action<bool> done) { answer = done; HaedamOffer(place); }

        public static void Playable() { if (On) HaedamPlayable(); }

        // 페이지에서 부른다
        void OnPass(string v) { var a = answer; answer = null; if (a != null) a(v == "1"); }
        void OnLife(string v) { bool p = v == "0"; if (p && !Paused && onPause != null) onPause(); Paused = p; }
    }

    /// 설정값(소리 크기, 진동, 화질). 휴대폰에서는 PlayerPrefs, 웹에서는 게임 저장과 함께 포글 계정에 둔다
    public static class Prefs
    {
        static Dictionary<string, int> box;
        static Dictionary<string, int> Box
        {
            get
            {
                if (box != null) return box; box = new Dictionary<string, int>(); int v;
                foreach (var p in (Web.LoadSet() ?? "").Split(';')) { int i = p.IndexOf('='); if (i > 0 && int.TryParse(p.Substring(i + 1), out v)) box[p.Substring(0, i)] = v; } return box;
            }
        }
        public static string Text() { var l = new List<string>(); foreach (var p in Box) l.Add(p.Key + "=" + p.Value); return string.Join(";", l.ToArray()); }
        public static int Get(string k, int none) { if (!Web.On) return PlayerPrefs.GetInt(k, none); int v; return Box.TryGetValue(k, out v) ? v : none; }
        public static bool Has(string k) { return Web.On ? Box.ContainsKey(k) : PlayerPrefs.HasKey(k); }
        public static void Set(string k, int v) { if (Web.On) Box[k] = v; else PlayerPrefs.SetInt(k, v); }
        public static void Save() { if (Web.On) Web.Save(null); else PlayerPrefs.Save(); }
    }

    /// 아직 다 받지 못한 모델의 자리. 받으면 그때 모습이 생긴다
    public class LateModel : MonoBehaviour
    {
        public string model; public bool flat; float wait;
        void Update() { wait -= Time.unscaledDeltaTime; if (wait > 0) return; wait = .2f; if (!Web.Has(model)) return; Models.Dress(gameObject, model, flat, false); Destroy(this); }
    }
}
