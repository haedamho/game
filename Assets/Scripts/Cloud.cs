// 로그인한 사람의 기록을 서버에 보관한다. 로그인은 안 해도 되고, 게임은 늘 휴대폰의 저장으로 돌아간다.
// 서버: 비공개 server 저장소 worker/. 이름과 이메일은 보내지도 받지도 않는다.
using System;
using System.Collections;
using System.Text;
using Haedamho.Sim;
using UnityEngine;
using UnityEngine.Networking;

namespace Haedamho
{
    public class Cloud : MonoBehaviour
    {
        const string Url = "https://api.ohsangplay.com/haedam"; string KeyK, ByK, RevK, SigK, AtK, DevK;
        const float Every = 30, Retry = 90, Awake = 300;

        [Serializable] public class Sum { public int lv = 1, dex, rod = 1, boat = 1; public long gold; }
        [Serializable] public class Info { public int rev; public long at; public Sum sum = new Sum(); public string data = ""; }
        [Serializable] class Out { public int @base; public string data = "", dev = ""; public Sum sum; public bool force; }
        [Serializable] class Tok { public string token = "", code = ""; }
        [Serializable] class Ans { public string key = "", provider = "", error = ""; public bool isNew; public Info save; public int rev; public long at; }

        /// 방법, 주소, 열쇠, 내용 → 답 번호와 글. 0이면 인터넷이 안 된 것
        public delegate void Http(string method, string path, string key, string body, Action<long, string> done);
        public Http http;
        /// 어떤 로그인을 쓸 수 있는지, 로그인 창 열기
        public Func<string, bool> canLogin; public Action<string, Action<string, string, string>> openLogin;
        public Action<string> say; public Action changed, replaced; public Func<bool> safe;                // 지금 기록을 바꿔도 되는 때(마을)

        GameRules g; bool sending; float wait = 3, awayAt = -1; bool look;
        public bool In { get { return g != null && PlayerPrefs.GetString(KeyK, "") != ""; } }
        public string By { get { return PlayerPrefs.GetString(ByK, ""); } }
        public bool Busy { get; private set; }
        /// 다른 휴대폰의 기록과 엇갈려서 사람이 골라야 한다
        public Info Clash { get; private set; }
        public long SavedAt { get { long v; return long.TryParse(PlayerPrefs.GetString(AtK, ""), out v) ? v : 0; } }
        int Rev { get { return PlayerPrefs.GetInt(RevK, 0); } }
        string Key { get { return PlayerPrefs.GetString(KeyK, ""); } }
        string Dev { get { string d = PlayerPrefs.GetString(DevK, ""); if (d == "") { d = Guid.NewGuid().ToString("N"); PlayerPrefs.SetString(DevK, d); } return d; } }

        /// name은 로그인 정보를 적어 두는 이름. 자동 점검은 다른 이름을 써서 내 로그인을 건드리지 않는다
        public void Begin(GameRules rules, string name = "acc") { g = rules; KeyK = name + ".key"; ByK = name + ".by"; RevK = name + ".rev"; SigK = name + ".sig"; AtK = name + ".at"; DevK = name + ".dev"; if (http == null) http = Web; look = In; }

        public Sum Mine() { return new Sum { lv = g.s.lv, gold = g.s.gold, dex = g.DexCount, rod = g.s.rod, boat = g.s.boat }; }

        /// 놀아서 달라진 것만 본다. 켜 두기만 해도 바뀌는 시각과 내구도는 넣지 않는다
        string Sig()
        {
            var s = g.s; int tank = 0; foreach (var t in s.tanks) tank += t.cap * 100 + t.f.Count; int q = 0; foreach (var x in s.q.l) q += x.t * 4 + (x.got ? 1 : 0) + (x.swapped ? 2 : 0);
            return s.tut + "|" + s.lv + "|" + Math.Floor(s.xp) + "|" + s.gold + "|" + s.rod + "|" + s.boat + "|" + s.bag.Count + "|" + tank + "|" + g.DexCount + "|" + string.Join(",", s.baits) + "|" + s.q.d + ":" + q + "|" + s.pityRod + ":" + s.pityBoat;
        }
        bool Dirty { get { return Sig() != PlayerPrefs.GetString(SigK, ""); } }
        /// 아직 제대로 시작하지 않은 기록이라 서버 것으로 바로 바꿔도 되는지
        bool Fresh { get { return g.s.tut < Tutorial.Done && g.s.lv <= 1; } }

        // ---------- 로그인 ----------
        public void SignIn(string by)
        {
            if (Busy || In) return; Busy = true; Changed();
            openLogin(by, delegate(string token, string code, string err)
            {
                if (string.IsNullOrEmpty(token)) { if (err != "cancel") { Track.E("login", "fail", by); Tell("로그인하지 못했어요. 잠시 뒤에 다시 해 주세요"); } Done(); return; }
                http("POST", "/api/auth/" + by, "", JsonUtility.ToJson(new Tok { token = token, code = code ?? "" }), delegate(long c, string t)
                {
                    var a = Read(t); if (c != 200 || a == null || a.key == "") { Track.E("login", "fail", by); Tell(c == 0 ? "인터넷 연결을 확인해 주세요" : a != null && a.error != "" ? a.error : "로그인하지 못했어요. 잠시 뒤에 다시 해 주세요"); Done(); return; }
                    PlayerPrefs.SetString(KeyK, a.key); PlayerPrefs.SetString(ByK, by); Mark(0, "", 0); Track.E("login", a.isNew ? "new" : "back", by);
                    if (!Has(a.save)) { Tell("로그인했어요. 이제 기록을 보관해 드려요"); Done(); Push(false); }
                    else if (Fresh) Pull();
                    else { Clash = a.save; Done(); }
                });
            });
        }
        static bool Has(Info i) { return i != null && i.rev > 0; }

        /// 엇갈렸을 때 고르기. server가 참이면 서버 기록으로 바꾸고, 아니면 이 휴대폰 기록으로 덮는다
        public void Choose(bool server)
        {
            if (Clash == null || Busy) return; Busy = true; Changed();
            if (server) { Clash = null; Pull(); return; }
            Clash = null; Track.E("cloud", "keep"); Busy = false; Push(true); Changed();
        }

        void Pull()
        {
            Busy = true; Changed(); http("GET", "/api/save", Key, "", delegate(long c, string t)
            {
                var a = Read(t); if (Out401(c)) return; SaveData d = null; if (c == 200 && a != null && Has(a.save)) d = Store.Parse(a.save.data);
                if (d == null) { Tell("보관된 기록을 받지 못했어요. 잠시 뒤에 다시 할게요"); look = true; wait = Retry; Done(); return; }
                if (!safe()) { look = true; wait = 5; Done(); return; } // 받는 사이에 출항했으면 돌아와서 다시 본다
                Take(d, a.save); Done();
            });
        }
        void Take(SaveData d, Info i)
        {
            Store.KeepOld(g.s); g.Load(d); Mark(i.rev, Sig(), i.at); Store.Save(g.s); Track.E("cloud", "pull"); if (replaced != null) replaced(); Tell("보관된 기록을 불러왔어요");
        }

        // ---------- 올리기 ----------
        void Push(bool force)
        {
            if (sending || !In) return; sending = true; wait = Every; string sig = Sig();
            http("PUT", "/api/save", Key, JsonUtility.ToJson(new Out { @base = Rev, data = JsonUtility.ToJson(g.s), dev = Dev, sum = Mine(), force = force }), delegate(long c, string t)
            {
                sending = false; if (Out401(c)) return; var a = Read(t);
                if (c == 200 && a != null) { Mark(a.rev, sig, a.at); Changed(); }
                else if (c == 409 && a != null && Has(a.save)) { Clash = a.save; Track.E("cloud", "clash"); Changed(); }
                else wait = Retry;
            });
        }
        /// 켰을 때와 오래 나갔다 왔을 때, 다른 휴대폰에서 더 한 기록이 있는지 본다
        void Look()
        {
            look = false; sending = true; http("GET", "/api/save", Key, "", delegate(long c, string t)
            {
                sending = false; if (Out401(c)) return; var a = Read(t); if (c != 200 || a == null) { look = true; wait = Retry; return; }
                if (!Has(a.save)) { PlayerPrefs.SetString(SigK, ""); PlayerPrefs.SetInt(RevK, 0); return; }
                if (a.save.rev <= Rev) return;
                if (!Dirty && !safe()) { look = true; wait = 5; return; } if (!Dirty) { var d = Store.Parse(a.save.data); if (d != null) { Take(d, a.save); return; } }
                Clash = a.save; Track.E("cloud", "clash"); Changed();
            });
        }

        void Update() { Tick(Mathf.Min(.5f, Time.unscaledDeltaTime)); }
        public void Tick(float dt)
        {
            if (g == null || !In || Busy || sending || Clash != null) return; wait -= dt; if (wait > 0) return;
            if (look) { if (safe()) Look(); return; } if (Dirty) Push(false); else wait = 3;
        }
        void OnApplicationPause(bool p)
        {
            if (g == null || !In) return; if (p) { awayAt = Time.realtimeSinceStartup; if (!Busy && Clash == null && !look && Dirty) Push(false); return; }
            if (awayAt >= 0 && Time.realtimeSinceStartup - awayAt > Awake) { look = true; wait = 0; } awayAt = -1;
        }

        // ---------- 나가기 ----------
        public void SignOut()
        {
            if (Busy || !In) return; string k = Key; Busy = true; Changed(); Action bye = delegate { http("POST", "/api/auth/logout", k, "", delegate { }); Forget(); Tell("로그아웃했어요. 이 휴대폰의 기록은 그대로예요"); Done(); };
            // 나가기 전에 마지막 기록을 올린다
            if (Clash != null || !Dirty || look) { bye(); return; }
            http("PUT", "/api/save", k, JsonUtility.ToJson(new Out { @base = Rev, data = JsonUtility.ToJson(g.s), dev = Dev, sum = Mine() }), delegate { bye(); });
        }
        public void Remove()
        {
            if (Busy || !In) return; Busy = true; Changed(); http("DELETE", "/api/account", Key, "", delegate(long c, string t)
            {
                if (c == 204 || c == 200) { Track.E("account_del"); Forget(); Tell("계정을 지웠어요. 이 휴대폰의 기록은 그대로예요"); Done(); return; }
                if (Out401(c)) return; Tell(c == 0 ? "인터넷 연결을 확인해 주세요" : "계정을 지우지 못했어요. 잠시 뒤에 다시 해 주세요"); Done();
            });
        }
        bool Out401(long c) { if (c != 401) return false; if (In) { Forget(); Tell("로그인이 풀렸어요. 설정에서 다시 로그인해 주세요"); } Done(); return true; }
        /// 이 휴대폰에서만 로그인 정보를 지운다
        public void Forget() { Clash = null; look = false; PlayerPrefs.DeleteKey(KeyK); PlayerPrefs.DeleteKey(ByK); Mark(0, "", 0); }
        void Mark(int rev, string sig, long at) { PlayerPrefs.SetInt(RevK, rev); PlayerPrefs.SetString(SigK, sig); PlayerPrefs.SetString(AtK, at.ToString()); PlayerPrefs.Save(); }
        void Done() { Busy = false; Changed(); }
        void Changed() { if (changed != null) changed(); }
        void Tell(string t) { if (say != null) say(t); }
        static Ans Read(string t) { try { return string.IsNullOrEmpty(t) ? null : JsonUtility.FromJson<Ans>(t); } catch (Exception) { return null; } }

        void Web(string method, string path, string key, string body, Action<long, string> done) { StartCoroutine(Send(method, path, key, body, done)); }
        IEnumerator Send(string method, string path, string key, string body, Action<long, string> done)
        {
            using (var r = new UnityWebRequest(Url + path, method))
            {
                r.downloadHandler = new DownloadHandlerBuffer(); r.timeout = 20; if (key != "") r.SetRequestHeader("Authorization", "Bearer " + key);
                if (body != "") { var up = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)); up.contentType = "application/json"; r.uploadHandler = up; }
                yield return r.SendWebRequest(); long c = r.responseCode; string t = r.downloadHandler.text; done(c, t);
            }
        }
    }
}
