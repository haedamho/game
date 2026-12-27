// 발열과 배터리: 그리는 크기와 초당 장수를 정하고, 휴대폰이 뜨거우면 잠시 가볍게 낮춘다.
using UnityEngine;
using UnityEngine.Rendering;
#if !UNITY_WEBGL
using UnityEngine.Rendering.Universal; // 웹용은 받는 양을 줄이려고 URP 없이 만든다
#endif
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Haedamho
{
    public class Power
    {
        const float Every = 5;
        int rate; float scale, wait;
#if !UNITY_WEBGL
        UniversalRenderPipelineAsset urp;
#endif
        /// 휴대폰이 뜨거워서 낮춰 둔 상태
        public bool Hot { get; private set; }
        public int Rate { get { return rate; } }
        public float Scale { get { return scale; } }

        /// 3D 화면만 줄인다. 글자와 단추는 원래 크기로 그려진다. 화면이 작은 기기는 흐려지지 않게 덜 줄인다
        public static float ScaleFor(bool low, int width, int height)
        {
            float side = Mathf.Max(1, Mathf.Min(width, height)); return Mathf.Clamp01(low ? Mathf.Max(.6f, 600 / side) : Mathf.Max(.75f, 780 / side));
        }
        /// 바다는 60장, 마을과 메뉴는 30장. 가볍게에서는 늘 30장
        public static int RateFor(bool low, bool calm) { return low || calm ? 30 : 60; }
        /// 뜨거우면 켜고, 완전히 식어야 끈다. 그 사이에서 왔다 갔다 하지 않게 한다
        public static bool HotNext(bool hot, int heat) { return heat >= 2 || hot && heat > 0; }

        /// 바뀔 때만 적용한다
        public void Set(bool low, bool calm)
        {
            int r = RateFor(low, calm); if (r != rate) { rate = r; if (Web.On) { Application.targetFrameRate = -1; OnDemandRendering.renderFrameInterval = r < 60 ? 2 : 1; } else Application.targetFrameRate = r; } // 웹은 화면 주기에 맞추고, 30장일 때는 한 번씩 건너뛰어 그린다
            float k = ScaleFor(low, Screen.width, Screen.height); if (Mathf.Abs(k - scale) < .001f) return;
            scale = k;
#if !UNITY_WEBGL
            if (urp == null) urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (urp != null) urp.renderScale = k;
#endif
        }

        public void Tick(float dt) { wait -= dt; if (wait > 0) return; wait = Every; Hot = HotNext(Hot, Heat()); }

        /// PC에서 재생을 멈추면 설정 파일을 원래대로 돌려놓는다
        public void Restore()
        {
#if !UNITY_WEBGL
            if (urp != null) urp.renderScale = 1;
#endif
            scale = 0;
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int HaedamHeat();
        static int Heat() { return HaedamHeat(); }
#elif UNITY_ANDROID && !UNITY_EDITOR
        // 안드로이드 10부터 알려 준다. 0 보통, 1 조금, 2 보통보다 뜨거움, 3 이상 심함
        static bool none;
        static int Heat()
        {
            if (none) return 0;
            try
            {
                using (var v = new AndroidJavaClass("android.os.Build$VERSION")) if (v.GetStatic<int>("SDK_INT") < 29) { none = true; return 0; }
                using (var p = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var a = p.GetStatic<AndroidJavaObject>("currentActivity")) using (var m = a.Call<AndroidJavaObject>("getSystemService", "power")) return m.Call<int>("getCurrentThermalStatus");
            }
            catch (System.Exception) { none = true; return 0; }
        }
#else
        static int Heat() { return 0; }
#endif
    }
}
