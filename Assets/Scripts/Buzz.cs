// 진동: 입질, 잡았을 때, 강화 결과. 설정에서 끌 수 있다.
using System.Collections.Generic;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Haedamho
{
    // 번호는 HaedamBuzz.mm, Buzz.java와 같다
    public enum Feel { Bite = 0, Hook = 1, Catch = 2, Rare = 3, Great = 4, Good = 5, Fail = 6, Drop = 7, Big = 8 }

    public static class Buzz
    {
        public static bool On { get { return Prefs.Get("vib", 1) > 0; } set { Prefs.Set("vib", value ? 1 : 0); Prefs.Save(); } }
        /// 자동 점검에서 어떤 진동이 났는지 센다. PC에서는 세기만 한다
        public static readonly Dictionary<Feel, int> Played = new Dictionary<Feel, int>();

        public static void Play(Feel f)
        {
            if (!On) return; int k; Played.TryGetValue(f, out k); Played[f] = k + 1; if (Web.On) { Web.Feel((int)f); return; }
#if UNITY_IOS && !UNITY_EDITOR
            HaedamBuzz((int)f);
#elif UNITY_ANDROID && !UNITY_EDITOR
            try { using (var p = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var a = p.GetStatic<AndroidJavaObject>("currentActivity")) using (var c = new AndroidJavaClass("com.ohsang.play.haedamho.Buzz")) c.CallStatic("play", a, (int)f); }
            catch (System.Exception e) { Debug.LogWarning("해담호: 진동을 울리지 못했어요. " + e.Message); }
#endif
        }
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void HaedamBuzz(int kind);
#endif
    }
}
