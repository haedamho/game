// 바다 한 판의 규칙. Unity를 쓰지 않는 순수 C#이라 따로 시험할 수 있다.
// 좌표는 예시 화면(three.js)과 같다: 앞이 -z. 화면에 그릴 때만 z를 뒤집는다.
using System;
using System.Collections.Generic;

namespace Haedamho.Sim
{
    public enum Mode { Sail, Aim, Fly, Wait, Bite, Pull, Caught, Over, Arrive }

    public struct P2
    {
        public float x, z;
        public P2(float x, float z) { this.x = x; this.z = z; }
    }

    public struct Burst
    {
        public float x, y, z, speed;
        public int count;
    }

    public class Reef
    {
        public float x, z = 900f, r = 1f, y = -3f, rot;
        public bool on;
    }

    public class School
    {
        public float t;
        public int n;
    }

    [Serializable]
    public class SeaOptions
    {
        public float maxDur = 100f, dur = 100f, rate = .4f, speed = 1f, boost = .2f, cut = 0f;
        public float reefDamage = 6f, gustDamage = 12f;
        public float gustChance = .035f, reefChance = 0f, schoolChance = .12f, spotDistance = 81f;
        public int rodLevel = 1, spot = 1;

        static float Speed(int boat) { return 1f + .04f * (boat - 1); }
        // 계속 나아갈 때 더 붙는 속도의 한도. 배를 강화할수록 커진다(1레벨 20%, 15레벨 62%)
        static float Boost(int boat) { return .2f + .03f * (boat - 1); }
        /// 다 가속했을 때의 최고 속도. 배 1레벨을 100으로 본다
        public static int TopSpeed(int boat) { return (int)Math.Round(100f * Speed(boat) * (1 + Boost(boat)) / (1 + Boost(1))); }

        // 기획안의 숫자: 최대 내구도 80+20×배 레벨, 권장 내구도 80+40×낚시터
        public static SeaOptions For(int spot, int boat, int rod, float dur)
        {
            float rec = 80 + 40 * spot;
            return new SeaOptions
            {
                spot = spot, rodLevel = rod, maxDur = 80 + 20 * boat, dur = Math.Min(dur, 80 + 20 * boat),
                rate = .4f + .115f * (spot - 1), speed = Speed(boat), boost = Boost(boat), cut = .1f * (boat / 5),
                reefDamage = spot == 1 ? 6f : (float)Math.Round(rec * .08f), gustDamage = (float)Math.Round(rec * .1f),
                gustChance = .03f + .005f * spot, reefChance = spot == 1 ? 0f : .04f + .005f * spot,
                schoolChance = .12f, spotDistance = 81f + 12.2f * (spot - 1)
            };
        }
    }

    public class SeaSim
    {
        public const float GateX = 0f, GateZ = 10f;
        const float Wear = 1;

        // 조작
        public float inX;
        public bool inForward, inAuto;

        // 상태
        public SeaOptions opt;
        public Mode mode;
        public float x, z, yaw, v, yawRate, dur, time, tm;
        public float storm, amp = 1f, ringOpacity = 1f, power, shake;
        public P2 point;
        public P2 bob, bobDir;
        public readonly Reef[] reefs = { new Reef(), new Reef(), new Reef(), new Reef() };
        public School school;
        public float rush;                // 계속 나아가며 붙은 가속 0~1
        public bool big;                  // 이 낚시터에서 가장 높은 등급이 걸렸다
        public bool near, returning, left, held;
        public string msg = "";
        public int reefHits;

        // 돌풍
        public float gust, gustClock;
        public bool anchored;

        // 줄다리기
        public float ten = .5f, dist = 18f, lo = .33f, hi = .75f, offTime, edgeTime;
        float gustTimer, tenV, drift, driftTarget, driftNext, bandPhase, biteAt, msgT, hitT;
        public float cooldown;

        // 이번 출항에서 잡은 것
        public bool tut;                  // 튜토리얼: 암초와 돌풍이 없고 놓치지 않는다
        public Fish current;
        public readonly List<Fish> bag = new List<Fish>();
        public Func<bool, Fish> roll;      // 무엇이 물었는지
        public Action onCast;             // 찌를 던지는 순간
        public Action<Fish> onCatch;      // 잡은 순간
        public readonly List<Burst> bursts = new List<Burst>();

        readonly Random rng;
        float R() { return (float)rng.NextDouble(); }
        static float Hyp(float a, float b) { return (float)Math.Sqrt(a * a + b * b); }
        static float Sin(float a) { return (float)Math.Sin(a); }
        static float Cos(float a) { return (float)Math.Cos(a); }
        static float Ease(float dt, float k) { return 1f - (float)Math.Exp(-dt * k); }
        static float Clamp(float a, float lo, float hi) { return a < lo ? lo : a > hi ? hi : a; }
        public static float Wrap(float a) { return (float)Math.Atan2(Math.Sin(a), Math.Cos(a)); }

        public SeaSim(int seed) { rng = new Random(seed); }

        public void Begin(SeaOptions o)
        {
            opt = o; mode = Mode.Sail; dur = o.dur;
            x = 0; z = 0; yaw = 0; v = 0; yawRate = 0; tm = 0; storm = 0; amp = 1; ringOpacity = 1; power = 0; shake = 0; rush = 0; big = false; homeSet = false;
            inX = 0; inForward = false; inAuto = false; near = false; returning = false; left = false; held = false; msg = ""; msgT = 0; reefHits = 0; hitT = 0;
            gust = 0; gustClock = 9; anchored = false; cooldown = 0; offTime = 0; edgeTime = 0; school = null; current = null;
            bag.Clear(); bursts.Clear();
            gustTimer = NextGust(1);
            if (tut) { gustTimer = 1e9f; point = new P2(-3, -22); foreach (var r in reefs) { r.x = 0; r.z = 900; r.on = false; r.y = -3; } return; }
            PlacePoint(0, 1e9f, 4);
            PlaceReefs(true);
        }

        /// 마을로 안내받는 중에 낚시 포인트에 와 있다
        public bool AtPoint { get { return mode == Mode.Sail && returning && Hyp(point.x - x, point.z - z) < 8.5f; } }
        public float GateDistance { get { return Hyp(x - GateX, z - GateZ); } }
        public P2 Goal { get { return returning ? new P2(GateX, GateZ) : point; } }
        public float GoalDistance { get { var g = Goal; return Hyp(g.x - x, g.z - z); } }
        /// 뱃머리 기준으로 목표가 있는 방향. 왼쪽이 +.
        public float GoalAngle { get { var g = Goal; return Wrap((float)Math.Atan2(-(g.x - x), -(g.z - z)) - yaw); } }
        public bool GustWarning { get { return mode == Mode.Sail && gust > 0 && gustClock < 3 && !anchored; } }
        public bool CanEnter { get { return mode == Mode.Sail && !GustWarning && GateDistance <= 10.5f && (left || returning); } }

        float NextGust(float min)
        {
            return opt.gustChance > 0 ? min - (float)Math.Log(1 - rng.NextDouble()) * 10.5f / opt.gustChance : 1e9f;
        }

        void Say(string t, float s) { msg = t; msgT = s; }
        void Splash(float px, float pz, int n, float s) { bursts.Add(new Burst { x = px, y = 0, z = pz, count = n, speed = s }); }

        // 마을에서 spotDistance±w 떨어지고, 지금 배에서는 a~b 떨어진 곳
        void PlacePoint(float a, float b, float w)
        {
            float best = 1e9f; P2 pick = point;
            for (int k = 0; k < 160; k++)
            {
                float an = (R() - .5f) * 2.2f, d = opt.spotDistance + (R() * 2 - 1) * w;
                float X = Sin(an) * d, Z = GateZ - Cos(an) * d, s = Hyp(X - x, Z - z), e = s < a ? a - s : s > b ? s - b : 0;
                if (e < best) { best = e; pick = new P2(X, Z); }
                if (e == 0) break;
            }
            point = pick;
        }

        bool TryReef(Reef r, bool all, float ux, float uz, float D, P2 g, float s, float l)
        {
            float X = x + ux * D * s - uz * l, Z = z + uz * D * s + ux * l;
            if (!all && Hyp(X - x, Z - z) < 13) return false;
            if (Hyp(X - g.x, Z - g.z) < 9 || Hyp(X - point.x, Z - point.z) < 9 || Hyp(X, Z - GateZ) < 9) return false;
            r.x = X; r.z = Z; r.r = 2; r.on = true; r.y = all ? -.25f : -3f; r.rot = R() * 6;
            return true;
        }

        int ambush = -1; bool ambushTold, homeSet;

        // 가는 길을 먼저 비우고, 확률에 걸리면 길 위에 하나만 놓는다
        void PlaceReefs(bool all)
        {
            var g = Goal; float dx = g.x - x, dz = g.z - z, D = Math.Max(1, Hyp(dx, dz)), ux = dx / D, uz = dz / D;
            ambushTold = false;
            foreach (var r in reefs)
            {
                float px = r.x - x, pz = r.z - z, s = (px * ux + pz * uz) / D, l = Math.Abs(-px * uz + pz * ux);
                bool on = s > -.1f && s < 1.1f && l < 6;
                if (!(all || on || Hyp(px, pz) > 70)) continue;
                bool ok = false;
                for (int k = 0; k < 14 && !ok; k++) ok = TryReef(r, all, ux, uz, D, g, .15f + R() * 1.1f, (R() < .5f ? -1 : 1) * (9 + R() * 15));
                if (!ok && (on || all)) { r.x = 0; r.z = 900; r.on = false; r.y = -3; }
            }
            ambush = -1;
            if (R() < opt.reefChance)
            {
                int b = 0;
                for (int i = 1; i < 4; i++) if (Hyp(reefs[i].x - x, reefs[i].z - z) > Hyp(reefs[b].x - x, reefs[b].z - z)) b = i;
                for (int k = 0; k < 40 && ambush < 0; k++)
                    if (TryReef(reefs[b], all, ux, uz, D, g, k < 9 ? .18f + R() * .68f : .38f + R() * .32f, (R() - .5f) * 3)) ambush = b;
            }
            if (school != null && school.t > 27.9f && !returning) Say("물고기 떼가 나타났어요!", 3);
        }

        // ---------- 조작 ----------
        public void Press()
        {
            if (cooldown > 0) return;
            if (mode == Mode.Sail && gust > 0 && gustClock < 3) { anchored = true; return; }
            switch (mode)
            {
                case Mode.Sail:
                    if (near) { mode = Mode.Aim; power = 0; inForward = false; }
                    else inForward = true;
                    break;
                case Mode.Bite: StartPull(); break;
                case Mode.Pull: held = true; break;
                case Mode.Wait: if (!tut) Lose("너무 일찍 당겼어요", "early"); break;
            }
        }

        public void Release()
        {
            if (mode == Mode.Aim) Cast();
            inForward = false; held = false;
        }

        void Cast()
        {
            float cx = x - Sin(yaw) * v * .22f, cz = z - Cos(yaw) * v * .22f, dx = point.x - cx, dz = point.z - cz, h = Hyp(dx, dz);
            float D = Clamp(h, 7, 9.5f) + (power - .6f) * 1.6f, of = Wrap((float)Math.Atan2(-dx, -dz) - yaw);
            if (Math.Abs(of) > .5f || h < 3) of = 0;
            float best = of, bs = -1;
            foreach (float k in new[] { 0, .25f, -.25f, .5f, -.5f, .8f, -.8f })
            {
                float a = yaw + of + k, m = 9;
                foreach (var r in reefs)
                    foreach (float s in new[] { D, D - 2.6f, D - 4.2f })
                        m = Math.Min(m, Hyp(cx - Sin(a) * s - r.x, cz - Cos(a) * s - r.z));
                if (m > 3.6f) { best = of + k; break; }
                if (m > bs) { bs = m; best = of + k; }
            }
            float A = yaw + best;
            bob = new P2(cx - Sin(A) * D, cz - Cos(A) * D);
            bobDir = new P2(Sin(A), Cos(A));
            mode = Mode.Fly; tm = 0; if (onCast != null) onCast();
        }

        void StartPull()
        {
            mode = Mode.Pull; ten = .45f; tenV = 0; held = true; tm = 0;
            current = roll(school != null); big = !current.S.IsTrash && current.S.grade >= GameRules.GradeHigh(opt.spot);
            bandPhase = R() * 6.283f; offTime = 0; edgeTime = 0;
            drift = driftTarget = NewDrift(); driftNext = 2 + 1.5f * R();
            dist = 2 + 1.7f * (6 + 2 * (current.FightGrade - 1));
            Band();
        }

        float NewDrift() { return (R() < .5f ? -1 : 1) * (.22f + .10f * R()); }

        // 초록 칸: 등급이 높을수록 좁고 빠르고, 낚싯대 레벨이 높을수록 쉽다
        void Band()
        {
            int g = current == null ? 1 : current.FightGrade, L = opt.rodLevel - 1;
            float A = (.055f + .010f * (g - 1)) * (1 - .02f * L) * Math.Min(1, tm / 1.2f), s = (1.2f + .14f * (g - 1)) * (1 - .01f * L);
            float w = (.42f - .013f * (g - 1) + .015f * (opt.rodLevel / 5)) / 2;
            float c = .54f + A * (.72f * Sin(s * tm + bandPhase) + .28f * Sin(s * 1.73f * tm + 1.7f * bandPhase));
            lo = c - w; hi = c + w;
        }

        void Lose(string why, string how) { Track.E("miss", how, "", opt.spot); cooldown = .7f; mode = Mode.Sail; Say(why, 2.4f); current = null; held = false; inForward = false; }

        /// 잡은 물고기 카드를 닫고 다음 포인트로
        public void Next()
        {
            if (mode != Mode.Caught) return;
            mode = Mode.Sail; current = null; homeSet = false; if (tut) { point = new P2(6, -38); return; }
            if (school != null && --school.n > 0) return;
            school = !returning && R() < opt.schoolChance ? new School { t = 28, n = 3 } : null;
            if (school != null) PlacePoint(45, 60, 17); else PlacePoint(22, 52, 17);
            PlaceReefs(false);
        }

        public void ToggleReturn()
        {
            if (mode != Mode.Sail) return;
            returning = !returning;
            // 안내를 바꿀 때마다 암초가 옮겨 다니지 않게, 돌아가는 길의 암초는 포인트마다 한 번만 놓는다
            if (returning && !tut && !homeSet) { homeSet = true; PlaceReefs(false); }
        }

        public void Enter()
        {
            if (!CanEnter) return;
            returning = true; mode = Mode.Arrive; tm = 0; inForward = false; held = false;
        }

        // ---------- 한 걸음 ----------
        public void Step(float dt)
        {
            time += dt; tm += dt;
            bool atSea = mode != Mode.Caught && mode != Mode.Over && mode != Mode.Arrive;
            storm += ((gust > 0 ? 1 : 0) - storm) * Ease(dt, 1.4f); amp = 1 + storm * .95f;

            bool sail = mode == Mode.Sail, go = inForward || (inAuto && !near);
            // 6초 동안 점점 빨라지고, 손을 떼면 금방 풀린다. 붙은 속도는 평소 속도까지 빨리 줄어서 포인트를 지나치지 않는다
            rush = Clamp(rush + (sail && go ? dt / 6 : -dt), 0, 1);
            float cruise = 5.2f * opt.speed / 1.28f, tv = sail && go ? cruise * (1 + opt.boost * rush * rush * (3 - 2 * rush)) : 0;
            // 가속이 붙은 만큼 배도 빨리 닳는다. 그래서 같은 거리를 갈 때 닳는 양은 평소 속도로 갈 때와 같다
            if (atSea) dur -= opt.rate * dt * (1 + Wear * Math.Max(0, v / cruise - 1));
            v += (tv - v) * Ease(dt, tv > 0 ? .85f : !sail ? 4.5f : v > cruise ? 1.6f : .62f);
            yawRate += ((sail ? -inX : 0) * Math.Max(.55f, .18f + .62f * Math.Min(1, v / 3)) - yawRate) * Ease(dt, 2.4f);
            yaw += yawRate * dt; x -= Sin(yaw) * v * dt; z -= Cos(yaw) * v * dt;
            if (GateDistance > 15) left = true;

            near = sail && !returning && Hyp(point.x - x, point.z - z) < 8.5f;
            if (sail && returning && GateDistance < 2.6f) { mode = Mode.Arrive; tm = 0; inForward = false; }
            ringOpacity += ((mode == Mode.Sail || mode == Mode.Aim ? 1 : 0) - ringOpacity) * Ease(dt, 4);

            StepGust(dt, sail);
            StepReefs(dt, sail);
            if (mode == Mode.Aim) power = Math.Min(1, power + dt * .6f);
            if (mode == Mode.Fly && tm > 1.05f)
            {
                mode = Mode.Wait; tm = 0; biteAt = school != null ? 1 + R() * 1.2f : 2.6f + R() * 3; Splash(bob.x, bob.z, 130, 1.6f);
            }
            if (mode == Mode.Wait && tm > biteAt) { mode = Mode.Bite; tm = 0; Splash(bob.x, bob.z, 260, 2.4f); }
            if (tut) dur = Math.Max(dur, Math.Min(40, opt.maxDur * .4f));
            if (mode == Mode.Bite && tm > 1.7f && !tut) Lose("늦게 당겨서 놓쳤어요", "late");
            if (mode == Mode.Pull) StepPull(dt);

            foreach (var r in reefs) if (r.on && r.y < -.26f) r.y = Math.Min(-.25f, r.y + dt * 1.5f);
            if (school != null && mode == Mode.Sail && !near)
            {
                school.t -= dt;
                if (school.t <= 0) { school = null; Say("물고기 떼가 떠났어요", 2.4f); }
            }
            if (atSea && mode != Mode.Caught && dur <= 0) { dur = 0; mode = Mode.Over; tm = 0; held = false; }
            if (cooldown > 0) cooldown -= dt;
            if (msgT > 0) { msgT -= dt; if (msgT <= 0) msg = ""; }
        }

        public float WaitLeft { get { return mode == Mode.Wait ? Math.Max(0, 1 - tm / Math.Max(.1f, biteAt)) : 0; } }

        void StepGust(float dt, bool sail)
        {
            if (sail && gust <= 0)
            {
                gustTimer -= dt;
                if (gustTimer < 0) { gust = 8; gustClock = 0; anchored = false; }
            }
            if (!(gust > 0) || !sail) return;
            float o = gustClock; gustClock += dt; gust -= dt;
            if (o < 3 && gustClock >= 3)
            {
                int d = (int)Math.Round(anchored ? opt.gustDamage * .5f : opt.gustDamage * (1 - opt.cut));
                dur -= d; shake = 1; Say((anchored ? "닻으로 버텼어요 -" : "돌풍을 맞았어요 -") + d, 2.5f);
            }
            if (gust <= 0) gustTimer = NextGust(8);
        }

        void StepReefs(float dt, bool sail)
        {
            if (hitT > 0) hitT -= dt;
            if (shake > 0) shake -= dt;
            if (!sail) return;
            foreach (var r in reefs)
            {
                float d = Hyp(r.x - x, r.z - z);
                if (!r.on || d >= 3.4f) continue;
                float a = (float)Math.Atan2(x - r.x, z - r.z);
                x += Sin(a) * (3.4f - d); z += Cos(a) * (3.4f - d);
                if (hitT <= 0 && v > .6f)
                {
                    int q = (int)Math.Round(opt.reefDamage * (1 - opt.cut));
                    dur -= q; reefHits++; v *= -.25f; rush = 0; shake = 1.3f; hitT = 2; Say("암초에 부딪혔어요 -" + q, 2.5f);
                }
            }
            if (ambush >= 0 && !ambushTold && !near && gust <= 0 && Hyp(reefs[ambush].x - x, reefs[ambush].z - z) < 26 + 4 * Math.Max(0, v - 5))
            {
                ambushTold = true; Say("앞에 암초가 있어요", 2.6f);
            }
        }

        public P2 HookPoint
        {
            get
            {
                if (mode != Mode.Pull) return bob;
                float a = tm * .9f; return new P2(bob.x + Sin(a) * .55f, bob.z + Cos(a * 1.3f) * .35f);
            }
        }

        void StepPull(float dt)
        {
            float hard = .75f + .08f * current.FightGrade;
            float run = hard * Sin(tm * 1.7f) * .26f + hard * Sin(tm * 3.1f) * .16f;
            if (tm >= driftNext) { driftTarget = NewDrift(); driftNext = tm + 2 + 1.5f * R(); }
            drift += (driftTarget - drift) * Math.Min(1, dt * 3);
            tenV += ((held ? 1 : -1) * 1.13f + run + drift - tenV * 2.2f) * dt; ten += tenV * dt;
            Band();
            if (tut) { if (ten < .03f || ten > .97f) tenV *= -.2f; ten = Clamp(ten, .03f, .97f); offTime = 0; }
            bool ok = ten > lo && ten < hi;
            offTime = Math.Max(0, offTime + (ok ? -.5f : 1) * dt);
            if (offTime >= 3.5f) { Lose("초록 칸을 오래 벗어나 놓쳤어요", "zone"); return; }
            if (ok) dist -= dt * 1.7f;
            if (R() < dt * 9) { var h = HookPoint; Splash(h.x, h.z, 90, 2.6f); }
            if (ten <= 0 || ten >= 1) { ten = Clamp(ten, 0, 1); tenV = 0; edgeTime += dt; }
            else edgeTime = Math.Max(0, edgeTime - dt);
            if (edgeTime >= .5f) { Lose(ten <= 0 ? "줄이 느슨해 놓쳤어요" : "줄이 끊어졌어요", ten <= 0 ? "slack" : "snap"); return; }
            if (dist <= 2) { mode = Mode.Caught; tm = 0; held = false; bag.Add(current); if (onCatch != null) onCatch(current); }
        }
    }
}
