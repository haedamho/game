// 해담호: 마을에서 시작해 바다로 나가고, 낚고, 돌아온다.
using System;
using Haedamho.Sim;
using UnityEngine;

namespace Haedamho
{
    public class GameMain : MonoBehaviour
    {
        static GameMain me;
        // 자동 점검에서만 쓴다
        public static GameMain Me { get { return me; } }
        public SeaSim Sim { get { return sim; } }
        public SeaView View { get { return view; } }
        public TownView Town { get { return town; } }
        public TownUi Ui { get { return ui; } }
        public GameRules Rules { get { return rules; } }
        public bool InTown { get { return inTown; } }
        public Power Heat { get { return power; } }
        public bool bot; public float botX; public float Fps { get { return fps; } }
        /// 자동 점검이 속도를 잴 때 화질과 장수를 직접 정한다
        public bool hold;

        GameRules rules;
        SeaSim sim;
        SeaView view;
        TownView town;
        Hud hud;
        TownUi ui;
        Tutorial tutor;
        SeaSound sound;
        Cloud cloud; public Cloud Account { get { return cloud; } } [System.NonSerialized] public PcServer Pc;
        public Tutorial Tutor { get { return tutor; } }
        bool auto, picked, keyHeld, inTown = true, ended;
        readonly Power power = new Power(); bool lowPick;   // 고른 화질. 뜨거우면 고른 것과 상관없이 가볍게 그린다
        float fps = 60, slow, still, clock, townTick, trip;

        // 어느 장면에서 재생을 눌러도 게임이 시작된다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (me == null) new GameObject("해담호").AddComponent<GameMain>(); }

        void Awake()
        {
            if (me != null && me != this) { Destroy(gameObject); return; }
            me = this; bool check = false; Web.Use();
#if UNITY_EDITOR
            check = UnityEditor.SessionState.GetBool(AutoCheck.Key, false);
#endif
            Store.Off = check;
            QualitySettings.vSyncCount = 0; Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Shader.SetGlobalFloat("_HExposure", 1);

            foreach (var c in Camera.allCameras) c.gameObject.SetActive(false);
            var cg = new GameObject("카메라"); cg.transform.SetParent(transform, false); var cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.7f, .78f, .85f); cam.nearClipPlane = .1f; cam.farClipPlane = 4000; cam.fieldOfView = 56; cam.allowHDR = false;

            var data = Store.Load();
#if UNITY_EDITOR
            if (check) data = new SaveData();
#endif
            rules = new GameRules(data, new System.Random(), delegate { return DateTime.Now; }); rules.Resume(); rules.TownTick();
            if (!check) { var st = Stats.Begin(gameObject, rules); if (st != null) { st.low = delegate { return view.Low; }; st.fps = delegate { return inTown || ui.DexOpen ? 0 : fps; }; } }
            sim = new SeaSim(Environment.TickCount); sim.roll = delegate(bool sch) { return sim.tut ? rules.TrialRoll() : rules.Roll(sch); }; sim.onCast = delegate { rules.UseBait(); }; sim.onCatch = Caught; sim.Begin(rules.Sea());
            view = new GameObject("바다 장면").AddComponent<SeaView>(); view.transform.SetParent(transform, false); view.cam = cam;
            picked = Prefs.Has("low"); view.Low = lowPick = Prefs.Get("low", Web.Low ? 1 : 0) == 1; power.Set(view.Low, true); view.Build(sim);
            town = new GameObject("마을 장면").AddComponent<TownView>(); town.transform.SetParent(transform, false); town.cam = cam; town.Build();

            var au = new GameObject("소리"); au.transform.SetParent(transform, false); au.AddComponent<Sfx>(); sound = new SeaSound(sim);
            hud = new GameObject("바다 글자").AddComponent<Hud>(); hud.transform.SetParent(transform, false); hud.Build(sim, rules);
            hud.press = delegate { sim.Press(); }; hud.release = delegate { sim.Release(); }; hud.home = delegate { sim.ToggleReturn(); }; hud.enter = delegate { sim.Enter(); };
            hud.next = delegate { sim.Next(); }; hud.auto = delegate { auto = !auto; }; hud.menu = delegate { sim.Release(); ui.OpenMenu(); };
            hud.free = delegate { var f = sim.current; if (f == null) return; bool junk = f.S.IsTrash; int xp = (int)rules.FreeXp(f), up = rules.Free(f); if (up < 0) return; sim.Next(); Sfx.Play("plop", .8f); if (up > 0) { hud.levelT = 3.4f; Sfx.Play("level", .8f); } hud.flash = junk ? "버렸어요" : GameRules.Josa(f.S.name, "을", "를") + " 놓아줬어요 · 경험치 +" + xp; hud.flashT = 2; Save(); };
            hud.register = delegate { if (sim.current != null && rules.Register(sim.current.n, sim.current) == 0) { hud.registered = true; Sfx.Play("stamp", .8f); Save(); } };
            hud.keep = delegate { Ads.Show("keep", delegate(bool ok) { if (!ok || rules.AdKeep() == 0) return; hud.sunkKept = true; Sfx.Play("good", .7f); Store.Save(rules.s); }, delegate(string t) { ui.Toast(t, 2.8f); }); };
            hud.sunkOk = delegate { if (Ads.Busy) return; rules.LeaveSunk(); ui.Fade(delegate { ToTown(""); }); };
            Action swap = delegate { picked = true; lowPick = !lowPick; Prefs.Set("low", lowPick ? 1 : 0); Prefs.Save(); };

            ui = new GameObject("마을 글자").AddComponent<TownUi>(); ui.transform.SetParent(transform, false); ui.Build(rules, town);
            ui.save = Save; ui.depart = delegate { if (!Web.Has("man")) { Web.Want("man"); ui.Toast("바다를 불러오고 있어요. 잠시 뒤에 다시 눌러 주세요", 2.6f); return; } ui.Fade(ToSea); }; ui.go = GoPlace; ui.quality = swap; ui.qualityName = delegate { return (lowPick ? "가볍게" : "높게") + (power.Hot && !lowPick ? " 뜨거워서 낮춤" : " 초당 " + Mathf.RoundToInt(fps) + "장"); };
            tutor = new GameObject("튜토리얼 글자").AddComponent<Tutorial>(); tutor.transform.SetParent(transform, false); tutor.inTown = delegate { return inTown; }; tutor.busy = delegate { return ui.Fading || ended && !inTown; }; tutor.save = Save; tutor.Build(rules, sim, ui);
            tutor.leaveSea = delegate { ended = true; ui.Fade(delegate { rules.s.dur = sim.dur; rules.Resume(); ToTown("튜토리얼을 건너뛰었어요"); }); }; ui.onSell = tutor.Sold; ui.onPut = tutor.PutIn; ui.onForge = tutor.Forged;
            Ads.player = null; Ads.ready = null; if (Application.isEditor) TestAd.Use(transform); else PhoneAds.Use(transform);
            // 포글에서는 저장과 로그인을 포글이 맡는다
            if (Web.On) Web.onPause = delegate { if (!inTown) sim.Release(); Save(); }; else Accounts(check);
            ToTown(""); ui.Lift(); Web.Playable();
#if UNITY_EDITOR
            if (check) gameObject.AddComponent<AutoCheck>();
#endif
        }

        void Accounts(bool check)
        {
            cloud = gameObject.AddComponent<Cloud>(); cloud.canLogin = Login.Can; cloud.openLogin = Login.Open;
            if (Application.isEditor) { Pc = new PcServer(!check); cloud.http = Pc.Call; cloud.canLogin = delegate { return true; }; cloud.openLogin = delegate(string by, Action<string, string, string> d) { d("pc", "", ""); }; }
            cloud.say = delegate(string t) { ui.Toast(t, 3); }; cloud.changed = ui.AccountChanged; cloud.safe = delegate { return inTown && !ui.Busy && !ui.Fading && !ended; }; cloud.replaced = delegate { ui.CheckClose(); tutor.Reload(); ui.Open("town"); ui.Arrive(); town.SetTank(rules.Tank.f); sim.Begin(rules.Sea()); ui.Redraw(); }; ui.cloud = cloud;
            tutor.canLoad = delegate { return !cloud.In && (cloud.canLogin("google") || cloud.canLogin("apple")); }; tutor.load = delegate { ui.OpenSet(); }; cloud.Begin(rules, check ? "chk" : "acc"); if (check) cloud.Forget();
            if (!Application.isEditor) cloud.http("GET", "/api/ids", "", "", delegate(long c, string t) { if (c == 200 && AppIds.Take(t)) ui.AccountChanged(); });
        }

        void Save() { if (rules.s.atSea) rules.s.dur = sim.dur; Store.Save(rules.s); }

        void Caught(Fish f)
        {
            hud.registered = false; hud.levelT = rules.Take(f) > 0 ? 3.4f : 0; if (hud.levelT > 0) Sfx.Play("level", .8f); tutor.GotFish(); Save();
        }

        void GoPlace(string where) { bool cut = where == "aqua" || town.place == "aqua"; view.SetTown(true, where != "aqua", 1); town.Go(where, false); if (cut) ui.Lift(); }

        void ToTown(string note)
        {
            inTown = true; auto = false; hud.ShowAll(false); ui.Show(true); view.SetTown(true, true, 1); town.Go("town", true); tutor.CameHome(); ui.Arrive(); if (note != "") ui.Toast(note, 3); Save();
        }

        /// 자동 점검에서만 쓴다
        public void ToTownNow() { ended = false; ToTown(""); }

        void ToSea()
        {
            rules.TownTick(); rules.Depart(); tutor.Departed(); sim.tut = tutor.On; inTown = false; ended = false; auto = false; hud.registered = false; hud.levelT = 0; ui.Show(false); town.Leave(); view.SetTown(false, true, rules.s.spot);
            trip = 0; Track.E("game_start", rules.s.bait.ToString(), sim.tut ? "tut" : "play", rules.s.spot); sim.Begin(rules.Sea()); view.Snap(); sound.Begin(); hud.ShowAll(true); Save();
        }

        void Update()
        {
            if (Web.Paused) return;
            float raw = Time.unscaledDeltaTime, dt = Mathf.Min(.05f, raw); clock += dt;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape) && !Ads.Busy) ui.Back();
#endif
            if (inTown) TownStep(dt); else SeaStep(dt);
            ui.tut = hud.tut = tutor.On && tutor.Step < 9; hud.tut &= sim.tut; hud.tutHome = tutor.Caught >= 2; tutor.Tick(dt); ui.Always(dt);

            if (raw > 0) fps += (1 / raw - fps) * .05f;
            // 화질을 직접 고르지 않았고 오래 느리면 가벼운 화질로 바꾼다
            still += raw; slow = fps < power.Rate * .67f && still > 3 ? slow + raw : 0;
            if (!bot && !picked && !lowPick && slow > 3) lowPick = true;
            if (!hold) { power.Tick(raw); bool lo = lowPick || power.Hot; if (view.Low != lo) view.Low = lo; int was = power.Rate; power.Set(lo, inTown || ui.DexOpen); if (power.Rate != was) { fps = power.Rate; still = slow = 0; } }
        }

        void TownStep(float dt)
        {
            townTick += dt; if (townTick > 5) { townTick = 0; float d = rules.s.dur; rules.TownTick(); if (rules.s.dur != d) { ui.Redraw(); Save(); } }
            town.Draw(dt, clock); view.DrawTown(clock); ui.Tick(dt); TownSound(dt);
        }

        float gull = 5;
        void TownSound(float dt)
        {
            string p = ui.place; bool under = p == "aqua"; Sfx.Hold("sea", under ? 0 : p == "pier" ? .55f : p == "town" ? .4f : .18f); Sfx.Hold("under", under ? .9f : 0); Sfx.Hold("fire", p == "smith" ? .8f : p == "town" ? .06f : 0);
            Sfx.Hold("storm", 0); Sfx.Hold("engine", 0); Sfx.Hold("reel", 0); Sfx.Hold("music", under ? .42f : ui.Busy ? .30f : .52f, 1, true); Sfx.Hold("seasong", 0, 1, true);
            gull -= dt; if (gull <= 0) { gull = UnityEngine.Random.Range(11f, 26f); if (p == "town" || p == "pier") Sfx.Play(UnityEngine.Random.value < .5f ? "gull1" : "gull2", UnityEngine.Random.Range(.15f, .32f), UnityEngine.Random.Range(.92f, 1.08f)); }
        }

        void SeaStep(float dt)
        {
            if (!ended) trip += dt;
            float kx = 0; bool key = false, hold = ui.DexOpen || ui.Fading;
#if ENABLE_LEGACY_INPUT_MANAGER
            kx = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1 : 0);
            key = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
#endif
            if (hold) key = false;
            if (key && !keyHeld) { if (sim.mode == Mode.Caught && sim.tm > .5f) sim.Next(); else sim.Press(); }
            if (!key && keyHeld) sim.Release();
            keyHeld = key;

            sim.inX = bot ? botX : kx != 0 ? kx : hud.stick.value; sim.inAuto = auto;
            // 도감을 보는 동안 바다는 멈춘다. 느린 기기에서도 규칙은 같은 간격으로 움직인다
            if (!ui.DexOpen && !Ads.Busy) { int n = Mathf.Max(1, Mathf.CeilToInt(dt / (1 / 60f) - .01f)); for (int i = 0; i < n; i++) sim.Step(dt / n); view.Draw(dt); }

            if (!ended && sim.mode == Mode.Arrive) { ended = true; Track.E("game_end", Bag(rules.tripList.Count), sim.tut ? "tut" : "play", rules.s.spot); Track.E("trip_time", Track.Minutes(trip), "home", rules.s.spot); rules.s.dur = sim.dur; string note = rules.Home(sim.reefHits); Store.Save(rules.s); ui.Fade(delegate { ToTown(note != "" ? note : "마을에 돌아왔어요"); }); }
            if (!ended && sim.mode == Mode.Over) { ended = true; hud.sunkKept = false; hud.sunkSafe = rules.s.lv <= 5; rules.Sink(out hud.sunkFish, out hud.sunkXp); Track.E("sink", Bag(hud.sunkFish), "", rules.s.spot); Track.E("trip_time", Track.Minutes(trip), "sink", rules.s.spot); Store.Save(rules.s); }
            sound.Tick(dt, ui.DexOpen); Sfx.Hold("music", 0, 1, true); Sfx.Hold("under", 0); Sfx.Hold("fire", 0);
            hud.Refresh(auto, fps, view.Low);
        }

        void OnDestroy() { if (me == this) power.Restore(); }

        static string Bag(int n) { return n == 0 ? "0" : Track.Band(n, 1, 3, 6, 11); }

        void OnApplicationPause(bool p) { if (!p || rules == null) return; if (!inTown) sim.Release(); Save(); }
        void OnApplicationQuit() { if (rules != null) Save(); }
    }
}
