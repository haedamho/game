// 보상 광고를 여는 창구. 끝까지 봤을 때만 done(true)로 알려 준다.
// PC에서는 시험 광고 화면이, 휴대폰에서는 구글 광고가 나온다(안드로이드 RewardAd.java, 아이폰 HaedamAds.mm).
using System;
using System.Runtime.InteropServices;
using Haedamho.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Haedamho
{
    public static class Ads
    {
        /// 휴대폰용 광고 도구를 붙이면 여기에 연결한다. 끝까지 봤으면 true, 닫았으면 false, 광고가 없으면 null
        public static Action<Action<bool?>> player;
        /// 광고를 미리 받아 두었는지. 아니면 잠깐 기다려야 한다고 알려 준다
        public static Func<bool> ready;
        /// 지금 광고 단추를 보여도 되는지
        public static bool On { get { return Web.On ? Web.Owned || Web.Sale : player != null; } }
        /// 광고가 떠 있는 동안 다른 단추를 막는다
        public static bool Busy { get; private set; }

        /// 포글에서는 광고 대신 선장 패스로 같은 도움을 받는다
        public static string By { get { return Web.On ? "패스로" : "광고 보고"; } }
        public static string Word { get { return Web.On ? "패스" : "광고"; } }
        /// 패스가 있으면 바로, 없으면 안내 창을 열고 사면 이어서 준다
        public static void Pass(string place, Action<bool> done) { if (Busy) return; if (Web.Owned && place != "menu") { done(true); return; } Busy = true; Web.Offer(place, delegate(bool ok) { Busy = false; done(ok); }); }

        /// place: repair 배 수리, quest 의뢰 바꾸기, keep 물고기 지키기, bait 무료 찌
        public static void Show(string place, Action<bool> done, Action<string> say)
        {
            if (Web.On) { Pass(place, done); return; }
            if (Busy || player == null) return; if (ready != null && !ready() && say != null) say("광고를 불러오고 있어요"); Busy = true; AudioListener.pause = true; bool ended = false;
            player(delegate(bool? seen)
            {
                if (ended) return; ended = true; Busy = false; AudioListener.pause = false; Track.E("ad", seen == null ? "none" : seen.Value ? "done" : "skip", place);
                if (seen == null) { if (say != null) say("지금은 볼 수 있는 광고가 없어요. 잠시 뒤에 다시 눌러 주세요"); } else if (!seen.Value && say != null) say("광고를 끝까지 봐야 받을 수 있어요");
                done(seen == true);
            });
        }
    }

    /// 휴대폰의 진짜 광고. 광고 ID가 안 들어간 빌드는 구글이 정해 둔 시험용 광고만 나온다(돈이 오가지 않는다)
    public class PhoneAds : MonoBehaviour
    {
        const string Name = "HaedamAds"; Action<bool?> done; bool loaded, shown; float wait;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int HaedamAdInit(string target);
        [DllImport("__Internal")] static extern void HaedamAdShow();
        [DllImport("__Internal")] static extern void HaedamAdCancel();
#endif
        public static void Use(Transform parent)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var a = new GameObject(Name).AddComponent<PhoneAds>(); a.transform.SetParent(parent, false); string unit = AppIds.Me.admobReward; // 비어 있으면 앱 설정(매니페스트)에 적힌 ID를 쓴다
            try { using (var p = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var act = p.GetStatic<AndroidJavaObject>("currentActivity")) using (var c = new AndroidJavaClass("com.ohsang.play.haedamho.RewardAd")) c.CallStatic("init", act, unit, Name); Ads.player = a.Open; Ads.ready = delegate { return a.loaded; }; }
            catch (Exception e) { Debug.LogWarning("해담호: 광고를 준비하지 못했어요. " + e.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            var a = new GameObject(Name).AddComponent<PhoneAds>(); a.transform.SetParent(parent, false);
            if (HaedamAdInit(Name) == 1) { Ads.player = a.Open; Ads.ready = delegate { return a.loaded; }; } // 광고 도구나 ID가 없는 빌드면 단추를 보이지 않는다
#endif
        }
        void Call(string f)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using (var c = new AndroidJavaClass("com.ohsang.play.haedamho.RewardAd")) c.CallStatic(f); } catch (Exception) { End(null); }
#elif UNITY_IOS && !UNITY_EDITOR
            if (f == "show") HaedamAdShow(); else HaedamAdCancel();
#endif
        }
        void Open(Action<bool?> d) { done = d; shown = false; wait = 8; Call("show"); }
        // 못 받으면 8초 뒤에 그만두고, 나중에 갑자기 뜨지 않게 취소한다
        void Update() { if (done == null || shown) return; wait -= Mathf.Min(.1f, Time.unscaledDeltaTime); if (wait <= 0) { Call("cancel"); End(null); } }
        void End(bool? v) { var d = done; done = null; if (d != null) d(v); }
        // 휴대폰 쪽에서 부른다
        void OnAd(string v) { if (v == "ready") loaded = true; else if (v == "shown") { loaded = false; shown = true; } else { loaded = false; if (v == "done") End(true); else if (v == "skip") End(false); else End(null); } }
    }

    /// PC에서 광고 대신 뜨는 시험 화면
    public class TestAd : UiBase
    {
        /// 몇 초 봐야 보상을 받는지
        public static float Seconds = 3;
        Text left, close; float t; Action<bool?> done;

        public static void Use(Transform parent)
        {
            var a = new GameObject("시험 광고").AddComponent<TestAd>(); a.transform.SetParent(parent, false); a.Build(); Ads.player = a.Open;
        }
        void Build()
        {
            MakeCanvas("시험 광고 화면", 20); var bg = Panel("바탕", root.parent, Vector2.zero, 0, 0, 10, 10, new Color32(20, 26, 32, 255), 1); Fill(bg); bg.GetComponent<Image>().raycastTarget = true;
            var mid = new Vector2(.5f, .5f); var c = Panel("광고 자리", bg, mid, 0, 20, 300, 250, Cream, 20); Label(c, "시험 광고", 26, Ink, TextAnchor.MiddleCenter, 0, 130, 300, 40); Label(c, "휴대폰에서는 여기에\n진짜 광고가 나와요", 15, Sub, TextAnchor.MiddleCenter, 0, 70, 300, 50);
            left = Label(c, "", 15, Ink, TextAnchor.MiddleCenter, 0, 24, 300, 30); close = Button("닫기", bg, mid, 0, -160, 200, 50, Gold, OnGold, 16, Close); root.parent.gameObject.SetActive(false);
        }
        void Open(Action<bool?> d) { done = d; t = Seconds; root.parent.gameObject.SetActive(true); Tick(0); }
        void Update() { if (done != null) Tick(Mathf.Min(.1f, Time.unscaledDeltaTime)); }
        public void Tick(float dt) { t = Mathf.Max(0, t - dt); Set(left, t > 0 ? Mathf.CeilToInt(t) + "초 뒤에 보상을 받아요" : "다 봤어요!"); Set(close, t > 0 ? "보상 없이 닫기" : "보상 받기"); }
        public void Close() { if (done == null) return; var d = done; done = null; root.parent.gameObject.SetActive(false); d(t <= 0); }
    }
}
