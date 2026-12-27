// 익명 사용 기록: 무엇을 몇 번 했는지만 모아 서버로 보낸다. 저장 내용이나 이름은 보내지 않는다.
// 서버: 비공개 server 저장소 worker/, 보는 곳: report.ohsangplay.com
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Haedamho.Sim;
using UnityEngine;
using UnityEngine.Networking;

namespace Haedamho
{
    public class Stats : MonoBehaviour
    {
        const string Url = "https://api.ohsangplay.com/haedam/api/events", IdKey = "stat.id", QueueKey = "stat.q", DayKey = "stat.day";
        /// Unity 편집기에서는 메뉴로 켰을 때만 보낸다
        public const string PcKey = "stat.pc";
        const int Batch = 50, Most = 300; const float Every = 25, Again = 1800;

        [Serializable] public class Ev { public string e = "", mode = "", game = "", k = ""; public int n = 1; }
        [Serializable] public class Body { public string did = "", plat = "", ver = ""; public List<Ev> ev = new List<Ev>(); }

        GameRules g; string plat, did; List<Ev> list = new List<Ev>(); int sending, tut, errors; float wait = 6, used, play, awayAt = -1; bool dirty, daily;
        /// 화질과 초당 장수
        public Func<bool> low; public Func<float> fps;

        /// 보낼 수 있는 기기가 아니면 null. 자동 점검에서는 부르지 않는다
        public static Stats Begin(GameObject on, GameRules rules)
        {
            string p = Application.platform == RuntimePlatform.Android ? "android" : Application.platform == RuntimePlatform.IPhonePlayer ? "ios" : Application.isEditor && PlayerPrefs.GetInt(PcKey, 0) == 1 ? "pc" : "";
            Track.to = null; if (p == "") return null;
            var s = on.AddComponent<Stats>(); s.plat = p; s.g = rules; s.Ready(); return s;
        }

        void Ready()
        {
            did = PlayerPrefs.GetString(IdKey, ""); bool first = did == ""; if (first) { did = Guid.NewGuid().ToString("N"); PlayerPrefs.SetString(IdKey, did); }
            try { var old = JsonUtility.FromJson<Body>(PlayerPrefs.GetString(QueueKey, "")); if (old != null && old.ev != null) list = old.ev; } catch (Exception) { }
            Track.to = Add; Application.logMessageReceived += OnLog; tut = g.s.tut; if (first && tut == 0) Track.E("tut", "0"); Opened();
        }
        void OnDestroy() { if (Track.to == Add) Track.to = null; Application.logMessageReceived -= OnLog; }

        void Opened()
        {
            Track.E("open", Track.Band(g.s.lv, 1, 5, 10, 15, 20, 25)); used = 0; errors = 0;
            string day = DateTime.UtcNow.AddHours(9).ToString("yyyyMMdd"); daily = PlayerPrefs.GetString(DayKey, "") != day; if (!daily) return;
            PlayerPrefs.SetString(DayKey, day); play = 0; Track.E("st_lv", Track.Band(g.s.lv, 1, 5, 10, 15, 20, 25)); Track.E("st_rod", g.s.rod.ToString()); Track.E("st_boat", g.s.boat.ToString()); Track.E("st_dex", g.DexCount == 0 ? "0" : Track.Band(g.DexCount, 1, 10, 20, 40));
        }

        void Add(string e, string mode, string game, string k, int n)
        {
            dirty = true;
            // 보내는 중인 앞쪽은 건드리지 않고, 같은 기록은 횟수만 올린다
            for (int i = sending; i < list.Count; i++) { var o = list[i]; if (o.e == e && o.mode == mode && o.game == game && o.k == k) { o.n += n; return; } }
            if (list.Count < Most) list.Add(new Ev { e = e, mode = mode, game = game, k = k, n = n });
        }

        void OnLog(string msg, string stack, LogType type) { if (type == LogType.Exception && errors < 5) { errors++; Track.E("client_error"); } }

        void Update()
        {
            float dt = Mathf.Min(.5f, Time.unscaledDeltaTime); used += dt;
            if (g.s.tut != tut) { tut = g.s.tut; Track.E("tut", tut.ToString()); }
            // 하루 한 번, 1분 놀고 난 뒤의 속도를 적는다
            // 바다에서만 잰다(마을과 메뉴는 일부러 30장으로 그린다)
            if (daily && fps != null) { play += dt; float f = play > 60 ? fps() : 0; if (f > 0) { daily = false; Track.E("st_fps", f < 28 ? "lt30" : f < 45 ? "30-44" : f < 55 ? "45-54" : "55+", low != null && low() ? "low" : "high"); } }
            wait -= dt; if (wait <= 0 && sending == 0 && list.Count > 0) StartCoroutine(Send());
        }

        IEnumerator Send()
        {
            sending = Mathf.Min(Batch, list.Count); wait = Every;
            var b = new Body { did = did, plat = plat, ver = Application.version, ev = list.GetRange(0, sending) };
            using (var r = new UnityWebRequest(Url, "POST"))
            {
                var up = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(b))); up.contentType = "text/plain"; r.uploadHandler = up; r.downloadHandler = new DownloadHandlerBuffer(); r.timeout = 12;
                yield return r.SendWebRequest();
                long c = r.responseCode; // 받았거나, 형식이 잘못돼 다시 보내도 소용없으면 지운다
                if (c >= 200 && c < 300 || c == 400 || c == 413) { list.RemoveRange(0, Mathf.Min(sending, list.Count)); dirty = true; if (list.Count > 0) wait = 1; }
                else wait = 120;
            }
            sending = 0; Keep();
        }

        // 꺼져도 다음에 이어서 보낸다
        void Keep() { if (!dirty) return; dirty = false; PlayerPrefs.SetString(QueueKey, list.Count == 0 ? "" : JsonUtility.ToJson(new Body { ev = list })); PlayerPrefs.Save(); }

        void Left() { if (used < 1) return; float m = used / 60; Track.E("session", m < 1 ? "lt1" : m < 3 ? "1-3" : m < 10 ? "3-10" : m < 30 ? "10-30" : "30+"); used = 0; }

        void OnApplicationPause(bool p)
        {
            if (g == null) return;
            if (p) { awayAt = Time.realtimeSinceStartup; Left(); Keep(); if (sending == 0 && list.Count > 0) StartCoroutine(Send()); return; }
            // 30분 넘게 나갔다 오면 새로 켠 것으로 센다
            if (awayAt >= 0 && Time.realtimeSinceStartup - awayAt > Again) Opened(); awayAt = -1; if (wait > 6) wait = 6;
        }
        void OnApplicationQuit() { if (g == null) return; Left(); Keep(); }
    }
}
