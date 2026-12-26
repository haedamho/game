// 구글과 애플 로그인 창을 연다. 안드로이드는 구글, 아이폰은 애플과 구글.
// 로그인에 쓰는 ID는 저장소에 없다. 스토어용은 빌드할 때 Resources/ids.json으로 들어오고, 없으면 우리 서버에서 받아 온다.
using System;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Haedamho
{
    [Serializable]
    public class AppIds
    {
        public string googleWeb = "", googleIos = "", admobApp = "", admobReward = "";
        static AppIds me;
        public static AppIds Me { get { if (me == null) { var t = Resources.Load<TextAsset>("ids"); try { me = t == null ? null : JsonUtility.FromJson<AppIds>(t.text); } catch (Exception) { } if (me == null) me = new AppIds(); if (me.googleWeb == "") me.googleWeb = PlayerPrefs.GetString("ids.web", ""); if (me.googleIos == "") me.googleIos = PlayerPrefs.GetString("ids.ios", ""); } return me; } }
        [Serializable] class Got { public string googleWeb = "", googleIos = ""; }
        /// 서버에서 받은 ID를 쓰고 기억해 둔다. 바뀌었으면 true
        public static bool Take(string json)
        {
            Got g; try { g = JsonUtility.FromJson<Got>(json); } catch (Exception) { return false; } if (g == null) return false; var m = Me; bool ch = false;
            if (!string.IsNullOrEmpty(g.googleWeb) && g.googleWeb != m.googleWeb) { m.googleWeb = g.googleWeb; PlayerPrefs.SetString("ids.web", g.googleWeb); ch = true; }
            if (!string.IsNullOrEmpty(g.googleIos) && g.googleIos != m.googleIos) { m.googleIos = g.googleIos; PlayerPrefs.SetString("ids.ios", g.googleIos); ch = true; }
            return ch;
        }
    }

    public class Login : MonoBehaviour
    {
        // 휴대폰 쪽 코드가 이 이름으로 답을 보낸다
        const string Name = "HaedamLogin"; static Login me; Action<string, string, string> done; string verifier = "", state = "";

        public static bool Can(string by)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return by == "google" && AppIds.Me.googleWeb != "";
#elif UNITY_IOS && !UNITY_EDITOR
            return by == "apple" || by == "google" && AppIds.Me.googleIos != "";
#else
            return false;
#endif
        }

        /// 답: 토큰, 애플 확인 번호, 오류("cancel"이면 사람이 닫음)
        public static void Open(string by, Action<string, string, string> done)
        {
            if (me == null) { var go = new GameObject(Name); DontDestroyOnLoad(go); me = go.AddComponent<Login>(); } me.done = done;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using (var p = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var a = p.GetStatic<AndroidJavaObject>("currentActivity")) using (var c = new AndroidJavaClass("com.ohsang.play.haedamho.GoogleLogin")) c.CallStatic("open", a, AppIds.Me.googleWeb, Name); }
            catch (Exception e) { Debug.LogWarning("해담호: 구글 로그인을 열지 못했어요. " + e.Message); me.End("", "", "open"); }
#elif UNITY_IOS && !UNITY_EDITOR
            if (by == "apple") HaedamAppleLogin(Name); else me.GoogleWeb();
#else
            me.End("", "", "none");
#endif
        }
        void End(string token, string code, string err) { var d = done; done = null; if (d != null) d(token, code, err); }

        // 휴대폰 쪽에서 부른다. 애플은 "토큰 줄바꿈 확인 번호"
        void OnToken(string v) { var p = v.Split('\n'); End(p[0], p.Length > 1 ? p[1] : "", ""); }
        void OnFail(string v) { if (v != "cancel") Debug.LogWarning("해담호: 로그인 실패 " + v); End("", "", v); }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void HaedamAppleLogin(string obj);
        [DllImport("__Internal")] static extern void HaedamWebLogin(string obj, string url, string scheme);
        // 아이폰의 구글 로그인: 사파리 창에서 로그인하고 앱으로 돌아온다
        void GoogleWeb()
        {
            verifier = Code(); state = Code(); string scheme = Scheme();
            string url = "https://accounts.google.com/o/oauth2/v2/auth?response_type=code&scope=openid&prompt=select_account&client_id=" + Uri.EscapeDataString(AppIds.Me.googleIos) + "&redirect_uri=" + Uri.EscapeDataString(scheme + ":/oauth2redirect") + "&state=" + state + "&code_challenge_method=S256&code_challenge=" + Challenge(verifier);
            HaedamWebLogin(Name, url, scheme);
        }
#endif
        static string Scheme() { string id = AppIds.Me.googleIos; int i = id.IndexOf(".apps.googleusercontent.com", StringComparison.Ordinal); return "com.googleusercontent.apps." + (i > 0 ? id.Substring(0, i) : id); }
        void OnUrl(string url)
        {
            string code = Query(url, "code"); if (code == "" || Query(url, "state") != state || state == "") { OnFail(Query(url, "error") == "access_denied" ? "cancel" : "url"); return; }
            StartCoroutine(Exchange(code));
        }
        [Serializable] class Tok { public string id_token = ""; }
        IEnumerator Exchange(string code)
        {
            var f = new WWWForm(); f.AddField("client_id", AppIds.Me.googleIos); f.AddField("code", code); f.AddField("code_verifier", verifier); f.AddField("grant_type", "authorization_code"); f.AddField("redirect_uri", Scheme() + ":/oauth2redirect"); verifier = state = "";
            using (var r = UnityWebRequest.Post("https://oauth2.googleapis.com/token", f))
            {
                r.timeout = 20; yield return r.SendWebRequest(); Tok t = null; try { if (r.responseCode == 200) t = JsonUtility.FromJson<Tok>(r.downloadHandler.text); } catch (Exception) { }
                if (t == null || t.id_token == "") OnFail("exchange " + r.responseCode); else End(t.id_token, "", "");
            }
        }
        public static string Query(string url, string k)
        {
            int q = url.IndexOf('?'); if (q < 0) return ""; int h = url.IndexOf('#', q); if (h > 0) url = url.Substring(0, h);
            foreach (var p in url.Substring(q + 1).Split('&')) { int e = p.IndexOf('='); if (e > 0 && p.Substring(0, e) == k) return Uri.UnescapeDataString(p.Substring(e + 1).Replace("+", " ")); } return "";
        }
        static string Url64(byte[] b) { return Convert.ToBase64String(b).Replace('+', '-').Replace('/', '_').TrimEnd('='); }
        public static string Code() { var b = new byte[32]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return Url64(b); }
        public static string Challenge(string v) { using (var s = SHA256.Create()) return Url64(s.ComputeHash(Encoding.ASCII.GetBytes(v))); }
    }
}
