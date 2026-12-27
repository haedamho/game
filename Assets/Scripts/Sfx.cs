// 소리: 한 번 나는 소리와 계속 도는 소리. 파일은 Resources/HS (비공개 에셋 저장소)에 있고, 없으면 조용히 넘어간다.
using System.Collections.Generic;
using UnityEngine;

namespace Haedamho
{
    public class Sfx : MonoBehaviour
    {
        class Loop { public AudioSource a; public float want, pitch = 1, v, sent = -1, sentP; public bool music; }
        static Sfx me;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> last = new Dictionary<string, float>();
        readonly Dictionary<string, Loop> loops = new Dictionary<string, Loop>();
        readonly AudioSource[] pool = new AudioSource[10]; int next;

        // 켜고 끄기와 크기(1 작게 ~ 3 크게)를 따로 적어 둬서, 껐다 켜도 고른 크기가 그대로다
        public static bool EffectOn { get { return Prefs.Get("snd", 2) > 0; } set { Put("snd", value ? EffectLevel : 0); } }
        public static bool MusicOn { get { return Prefs.Get("mus", 2) > 0; } set { Put("mus", value ? MusicLevel : 0); } }
        public static int EffectLevel { get { return Level("snd"); } set { Put("sndL", value); if (EffectOn) Put("snd", value); } }
        public static int MusicLevel { get { return Level("mus"); } set { Put("musL", value); if (MusicOn) Put("mus", value); } }
        static int Effect { get { return Prefs.Get("snd", 2); } }
        static int Music { get { return Prefs.Get("mus", 2); } }
        static int Level(string k) { int now = Prefs.Get(k, 2); return Mathf.Clamp(Prefs.Get(k + "L", now > 0 ? now : 2), 1, 3); }
        static void Put(string k, int v) { Prefs.Set(k, v); Prefs.Save(); }
        static readonly float[] Vol = { 0, .3f, .65f, 1 };
        // 배경음악이 묻히지 않게 효과음 전체를 낮춘다. 파도와 엔진처럼 계속 나는 소리는 더 많이 낮춘다
        const float Once = .6f, Steady = .4f;
        /// 자동 점검에서 어떤 소리가 났는지 센다
        public static readonly Dictionary<string, int> Played = new Dictionary<string, int>(); public static readonly List<string> Missing = new List<string>();

        void Awake() { me = this; for (int i = 0; i < pool.Length; i++) { pool[i] = gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; } }

        static AudioClip Clip(string n)
        {
            AudioClip c; if (clips.TryGetValue(n, out c)) return c; c = Resources.Load<AudioClip>("HS/" + n); clips[n] = c; if (c == null) Missing.Add(n); return c;
        }

        public static void Play(string n, float vol = 1, float pitch = 1)
        {
            if (me == null) return; float t = Time.unscaledTime, o; if (last.TryGetValue(n, out o) && t - o < .04f) return; last[n] = t;
            int k; Played.TryGetValue(n, out k); Played[n] = k + 1; float v = vol * Once * Vol[Mathf.Clamp(Effect, 0, 3)]; if (Web.On) { if (v > 0) Web.Sound(n, v); return; } var c = Clip(n); if (c == null || v <= 0) return;
            var a = me.pool[me.next]; me.next = (me.next + 1) % me.pool.Length; a.Stop(); a.clip = c; a.volume = v; a.pitch = pitch; a.Play();
        }

        /// 계속 도는 소리의 크기를 정한다. 0이면 서서히 사라진다.
        public static void Hold(string n, float vol, float pitch = 1, bool music = false)
        {
            if (me == null) return; Loop l; if (!me.loops.TryGetValue(n, out l)) { if (vol <= 0) return; l = new Loop { music = music }; me.loops[n] = l; if (Web.On) { l.want = vol; l.pitch = pitch; return; } l.a = me.gameObject.AddComponent<AudioSource>(); l.a.playOnAwake = false; l.a.loop = true; l.a.volume = 0; l.a.clip = Clip(n); }
            l.want = vol; l.pitch = pitch;
        }

        /// 자동 점검: 계속 도는 소리가 지금 실제로 나고 있는지
        public static bool Sounding(string n) { Loop l; return me != null && me.loops.TryGetValue(n, out l) && l.a != null && l.a.isPlaying && l.a.volume > .001f; }

        void Update()
        {
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            foreach (var p in loops)
            {
                var l = p.Value; float v = l.want * (l.music ? 1 : Steady) * Vol[Mathf.Clamp(l.music ? Music : Effect, 0, 3)];
                if (Web.On)
                {
                    // 소리는 포글이 낸다. 귀에 들릴 만큼 달라졌을 때만 알려 준다
                    l.v = Mathf.MoveTowards(l.v, v, dt * (l.music ? .5f : p.Key == "reel" ? 6 : 1.4f)); if (Mathf.Abs(l.v - l.sent) > .012f || l.v != l.sent && (l.v == 0 || l.v == v) || l.v > 0 && Mathf.Abs(l.pitch - l.sentP) > .02f) { l.sent = l.v; l.sentP = l.pitch; Web.Loop(p.Key, l.v, l.pitch); }
                    continue;
                }
                if (l.a.clip == null) continue;
                l.a.volume = Mathf.MoveTowards(l.a.volume, v, dt * (l.music ? .5f : p.Key == "reel" ? 6 : 1.4f)); l.a.pitch = Mathf.Lerp(l.a.pitch, l.pitch, 1 - Mathf.Exp(-dt * 6));
                if (l.a.volume > .001f) { if (!l.a.isPlaying) l.a.Play(); } else if (l.a.isPlaying) l.a.Pause();
            }
        }
    }

    /// 바다의 상태가 바뀌는 순간을 보고 소리를 낸다. 규칙(SeaSim)은 소리를 모른다.
    public class SeaSound
    {
        readonly Sim.SeaSim s; Sim.Mode mode; int hits; bool gust, hit, anchor, near; float gull = 6, jump;
        public SeaSound(Sim.SeaSim sim) { s = sim; }
        public void Begin() { mode = s.mode; hits = s.reefHits; gust = hit = anchor = near = false; gull = 5; }

        public void Tick(float dt, bool paused)
        {
            bool run = !paused && s.mode != Sim.Mode.Over; float sp = Mathf.Clamp01(Mathf.Abs(s.v) / 6);
            // 음악은 폭풍이 오면 작아지고, 입질과 줄다리기 때는 물러나서 중요한 소리가 들리게 한다. 도감이나 설정을 열어도 이어진다
            var m = s.mode; float song = m == Sim.Mode.Over ? 0 : m == Sim.Mode.Bite || m == Sim.Mode.Pull ? .32f : m == Sim.Mode.Caught ? .40f : .55f; Sfx.Hold("seasong", song * (1 - s.storm * .5f), 1, true);
            Sfx.Hold("sea", .8f - s.storm * .3f); Sfx.Hold("storm", s.storm * 1.1f);
            Sfx.Hold("engine", run && (s.mode == Sim.Mode.Sail || sp > .1f) ? .10f + sp * .42f : 0, .82f + Mathf.Min(1.7f, Mathf.Abs(s.v) / 6) * .5f);
            Sfx.Hold("reel", s.mode == Sim.Mode.Pull && s.held && run ? .9f : 0, .85f + s.ten * .4f); if (paused) return;

            if (s.mode != mode)
            {
                switch (s.mode)
                {
                    case Sim.Mode.Fly: Sfx.Play("cast", .9f); break;
                    case Sim.Mode.Wait: Sfx.Play("plop", .8f); break;
                    case Sim.Mode.Bite: Sfx.Play("bite", .9f); Buzz.Play(Feel.Bite); break;
                    case Sim.Mode.Pull: Sfx.Play("splash", .55f); Buzz.Play(s.big ? Feel.Big : Feel.Hook); break;
                    case Sim.Mode.Caught: Sfx.Play(s.current != null && s.current.S.grade >= 4 ? "catch2" : "catch", .8f); Buzz.Play(s.current != null && s.current.S.grade >= 4 ? Feel.Rare : Feel.Catch); break;
                    case Sim.Mode.Over: Sfx.Play("sink", 1); break;
                    case Sim.Mode.Arrive: Sfx.Play("warp", .8f); break;
                    case Sim.Mode.Sail: if (mode == Sim.Mode.Pull || mode == Sim.Mode.Bite || mode == Sim.Mode.Wait) Sfx.Play(s.msg.Contains("끊어") ? "snap" : "lose", .7f); break;
                }
                mode = s.mode;
            }
            if (s.reefHits > hits) Sfx.Play("crash", 1); hits = s.reefHits;
            bool g = s.gust > 0; if (g && !gust) { anchor = hit = false; Sfx.Play("gust", .9f); } gust = g;
            if (g && s.anchored && !anchor) { anchor = true; Sfx.Play("anchor", .8f); } if (g && !hit && s.gustClock >= 3) { hit = true; Sfx.Play("wave", 1); }
            bool n = s.near && s.mode == Sim.Mode.Sail; if (n && !near && s.msg == "") Sfx.Play("pop", .8f); near = n;
            if (s.school != null && s.mode == Sim.Mode.Sail) { jump -= dt; if (jump <= 0) { jump = Random.Range(1.1f, 2.4f); Sfx.Play("plop", s.GoalDistance < 30 ? .4f : .2f, Random.Range(.9f, 1.25f)); } }
            gull -= dt; if (gull <= 0) { gull = Random.Range(14f, 30f); if (s.storm < .2f) Sfx.Play(Random.value < .5f ? "gull1" : "gull2", Random.Range(.18f, .38f), Random.Range(.92f, 1.08f)); }
        }
    }
}
