// PC에서 로그인과 기록 보관을 시험할 때 진짜 서버 대신 쓴다. 인터넷으로 아무것도 보내지 않는다.
using System;
using Haedamho.Sim;
using UnityEngine;

namespace Haedamho
{
    public class PcServer
    {
        const string Keep = "pc.server";
        [Serializable] public class Box { public bool on; public int rev; public long at; public string dev = "", data = ""; public Cloud.Sum sum = new Cloud.Sum(); }
        [Serializable] class Req { public int @base; public string data = "", dev = ""; public Cloud.Sum sum; public bool force; }
        [Serializable] class Res { public string key = "", provider = "google", error = ""; public bool isNew; public Cloud.Info save; public int rev; public long at; }
        public Box box; readonly bool stay;

        /// stay가 참이면 껐다 켜도 남는다
        public PcServer(bool stay) { this.stay = stay; try { box = stay ? JsonUtility.FromJson<Box>(PlayerPrefs.GetString(Keep, "")) : null; } catch (Exception) { } if (box == null) box = new Box(); }
        static long Now { get { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); } }
        Cloud.Info Info(bool full) { return box.rev == 0 ? null : new Cloud.Info { rev = box.rev, at = box.at, sum = box.sum, data = full ? box.data : "" }; }
        static string J(object o) { return JsonUtility.ToJson(o); }

        public void Call(string method, string path, string key, string body, Action<long, string> done)
        {
            if (path.StartsWith("/api/auth/") && !path.EndsWith("logout")) { bool n = !box.on; box.on = true; Save(); done(200, J(new Res { key = "pc", isNew = n, save = Info(false) })); return; }
            if (!box.on || key != "pc") { done(401, "{}"); return; }
            if (method == "GET") { done(200, J(new Res { save = Info(true) })); return; }
            if (method == "DELETE") { box = new Box(); Save(); done(204, ""); return; }
            if (method == "POST") { done(204, ""); return; }
            var q = JsonUtility.FromJson<Req>(body); if (box.rev > 0 && q.@base != box.rev && !(q.dev == box.dev && q.@base == box.rev - 1) && !q.force) { done(409, J(new Res { save = Info(false) })); return; }
            Put(q.data, q.dev, q.sum); done(200, J(new Res { rev = box.rev, at = box.at }));
        }
        public void Put(string data, string dev, Cloud.Sum sum) { box.on = true; box.rev++; box.at = Now; box.data = data; box.dev = dev; box.sum = sum; Save(); }
        void Save() { if (!stay) return; PlayerPrefs.SetString(Keep, J(box)); PlayerPrefs.Save(); }
    }
}
