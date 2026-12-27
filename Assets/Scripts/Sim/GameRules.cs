// 마을 규칙: 경험치, 판매, 찌, 강화, 수리, 수족관, 도감, 의뢰. Unity를 쓰지 않아 따로 시험할 수 있다.
// 숫자는 기획안과 예시 화면을 따른다. 첫 버전: 낚시터 6곳, 유저 30레벨, 장비 15레벨.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Haedamho.Sim
{
    public enum Forge { Great, Good, Fail, Drop, NoGold, Max }

    public class GameRules
    {
        public const int MaxLevel = 30, MaxGear = 15, Spots = 6, AllSpots = 10, DexSize = 60;
        static readonly double[] XC = { 0, .5, .7, .8, 1, 1.2, 1.3, 1.6, 2 }, GC = { 0, .6, .9, 1.3, 2.2, 3.2, 4, 5.5, 8 };
        public static readonly string[] GradeName = { "쓰레기", "흔함", "보통", "고급", "희귀", "영웅", "전설", "신화", "태고" };
        static readonly int[] UP = { 0, 150, 300, 1200, 2000, 4000, 6000, 9000, 12000, 17000, 23000, 28000, 37000, 44000, 58000 };
        static readonly int[] RP = { 0, 10, 20, 25, 35, 45, 55, 70, 80, 105, 130, 155, 180, 220, 270, 310 };
        static readonly int[] TK = { 500, 1000, 2000, 6000, 9000, 13000, 30000, 45000, 60000, 100000, 140000, 180000, 300000, 400000, 500000 };
        static readonly int[] QPay = { 0, 60, 100, 170, 250, 400, 560 };
        public static readonly string[] SpotName = { "", "마을 앞바다", "갯바위 섬", "안개 만", "먼바다", "산호 바다", "난파선 해역", "폭풍 해역", "빙하 바다", "심해 협곡", "전설의 바다" };
        // 낚시터마다 나오는 등급과 확률(%)
        static readonly int[] FirstGrade = { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5 };
        static readonly double[][] PB = { null, new[] { 75, 22, 3.0 }, new[] { 50, 36, 12.5, 1.5 }, new[] { 70, 25, 5.0 }, new[] { 50, 36, 12.5, 1.5 }, new[] { 70, 25, 5.0 }, new[] { 50, 36, 12.5, 1.5 }, new[] { 70, 25, 5.0 }, new[] { 50, 36, 12.5, 1.5 }, new[] { 70, 25, 5.0 }, new[] { 50, 36, 13.5, .5 } };
        public static readonly string[] BaitName = { "기본 찌", "새우 찌", "오징어 찌", "황금 찌" };
        public static readonly string[] BaitInfo = { "언제나 무제한으로 쓸 수 있어요", "높은 등급이 조금 더 잘 나와요", "높은 등급이 더 잘 나와요", "도감용. 쓸수록 손해예요" };
        static readonly double[] BaitUp = { 1, 1.1, 1.2, 1.35 };
        public static readonly int[] BaitPrice = { 0, 3, 15, 60 };
        public const int GoldBaitLevel = 15;

        public SaveData s { get; private set; }
        readonly Random rng;
        readonly Func<DateTime> now;
        public readonly List<Fish> tripList = new List<Fish>();
        int usedBait;

        public GameRules(SaveData save, Random r, Func<DateTime> clock) { s = save; rng = r; now = clock; if (s.last == 0) s.last = Ms(); Fix(); }

        /// 서버에 보관한 기록으로 통째로 바꾼다. 마을에 있을 때만 부른다
        public void Load(SaveData save) { s = save; if (s.last == 0) s.last = Ms(); tripList.Clear(); lostFish.Clear(); announce = 0; questsOpened = false; notice = ""; Fix(); Resume(); TownTick(); }

        long Ms() { return (long)(now().ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds; }

        // 예전 저장이나 손상된 저장을 안전한 범위로. 튜토리얼이 없던 때의 저장은 튜토리얼을 마친 것으로 본다
        void Fix()
        {
            s.lv = Clamp(s.lv, 1, MaxLevel); s.rod = Clamp(s.rod, 1, MaxGear); s.boat = Clamp(s.boat, 1, MaxGear); s.spot = Clamp(s.spot, 1, Spots); s.sel = Clamp(s.sel, 1, SpotOf(s.lv));
            if (s.baits == null || s.baits.Length != 4) s.baits = new int[4];
            if (s.dex == null || s.dex.Length != Species.All.Length) { var d = new float[Species.All.Length]; if (s.dex != null) Array.Copy(s.dex, d, Math.Min(d.Length, s.dex.Length)); s.dex = d; }
            if (s.bag == null) s.bag = new List<Fish>(); if (s.tanks == null || s.tanks.Count == 0) s.tanks = new List<Tank> { new Tank() };
            s.tk = Clamp(s.tk, 0, s.tanks.Count - 1); if (s.ev == null) s.ev = new ShopEvent(); if (s.q == null) s.q = new QuestDay();
            if (s.tut == 0 && (s.lv > 1 || s.xp > 0 || s.gold > 0 || s.bag.Count > 0)) s.tut = 100;
            if (s.gold < 0) s.gold = 0; if (float.IsNaN(s.dur)) s.dur = MaxDur; s.dur = Math.Max(0, Math.Min(MaxDur, s.dur)); s.bait = Clamp(s.bait, 0, 3);
        }

        static int Clamp(int v, int a, int b) { return v < a ? a : v > b ? b : v; }

        // ---------- 기본 ----------
        public float MaxDur { get { return 80 + 20 * s.boat; } }
        public int DexCount { get { int c = 0; for (int i = 0; i < DexSize; i++) if (s.dex[i] > 0) c++; return c; } }
        public double Bonus { get { return 1 + .002 * DexCount; } }
        public static int SpotLevel(int i) { return i == 1 ? 1 : (i - 1) * 5; }
        public static int SpotOf(int lv) { int p = 1; for (int i = 2; i <= Spots; i++) if (lv >= (i - 1) * 5) p = i; return p; }
        public static double Need(int l) { return Math.Round(50 * Math.Pow(l, 1.83) / 10, MidpointRounding.AwayFromZero) * 10; }
        public static int GradeLow(int spot) { return FirstGrade[spot]; }
        public static int GradeHigh(int spot) { return FirstGrade[spot] + PB[spot].Length - 1; }
        static double Chance(int spot, int g) { int i = g - FirstGrade[spot]; return i >= 0 && i < PB[spot].Length ? PB[spot][i] : 0; }
        public double Price(Fish f) { var b = f.S; return b.IsTrash ? 1 : Math.Floor(f.l * GC[b.grade] * b.price * Bonus + 1e-6); }
        public double XpOf(Fish f) { var b = f.S; return b.IsTrash ? 1 : f.l * XC[b.grade] * b.price * Bonus; }

        // ---------- 바다 ----------
        public SeaOptions Sea() { return SeaOptions.For(s.spot, s.boat, s.rod, s.dur); }

        public void Depart() { s.spot = s.sel; if (s.newSpot == s.sel) s.newSpot = 0; tripList.Clear(); s.atSea = true; }

        /// 찌를 던질 때 고른 찌를 하나 쓴다
        public void UseBait() { usedBait = s.bait; if (s.bait > 0) { s.baits[s.bait]--; if (s.baits[s.bait] <= 0) { s.baits[s.bait] = 0; s.bait = 0; } } }

        public bool NextBait() { int a = s.bait; for (int i = 1; i <= 4; i++) { int k = (a + i) % 4; if (k == 0 || s.baits[k] > 0) { s.bait = k; break; } } return s.bait != a; }

        public Fish Roll(bool school)
        {
            double m = (1 + .01 * (s.rod - 1)) * BaitUp[usedBait] * (school ? 1.3 : 1); var pb = PB[s.spot]; var w = new double[pb.Length]; double sum = 0;
            for (int i = 0; i < w.Length; i++) sum += w[i] = pb[i] * Math.Pow(m, i);
            double r = rng.NextDouble() * sum; int g = FirstGrade[s.spot]; for (int i = 0; i < w.Length; i++) { r -= w[i]; if (r <= 0) { g = FirstGrade[s.spot] + i; break; } }
            var own = new List<int>(); var com = new List<int>(); var sea = new List<int>();
            for (int i = 0; i < Species.All.Length; i++) { var b = Species.All[i]; if (b.grade != g || b.IsTrash) continue; if (b.IsSea) sea.Add(i); else if (b.only == 0) com.Add(i); else if (b.only == s.spot) own.Add(i); }
            var pool = own.Count > 0 && rng.NextDouble() < .25 ? own : com; double q = rng.NextDouble(); int n = pool[rng.Next(pool.Count)];
            if (q > .75 && sea.Count > 0) n = sea[rng.Next(sea.Count)];
            bool allTrash = true; for (int i = DexSize; i < Species.All.Length; i++) if (s.dex[i] <= 0) allTrash = false;
            if (!school && q > (allTrash ? .93 : .9)) n = DexSize + rng.Next(Species.All.Length - DexSize);
            var f = Species.All[n]; double k = 1 / (.7 + .04 * (s.rod - 1)), l = f.min + (f.max - f.min) * Math.Pow(rng.NextDouble(), k);
            return new Fish { n = n, l = f.IsTrash ? 1 : (float)(Math.Round(l * 5) / 5), at = s.spot, sc = school, trip = true };
        }

        /// 잡은 것을 챙긴다. 오른 레벨 수를 돌려준다.
        public int Take(Fish f)
        {
            s.bag.Insert(0, f); tripList.Add(f); if (s.dex[f.n] > 0 && s.dex[f.n] < f.l) s.dex[f.n] = f.l;
            Track.E("catch", "g" + (f.S.IsTrash ? 0 : f.S.grade), "b" + usedBait, s.spot); return Gain(XpOf(f));
        }
        /// 경험치를 더하고 오른 레벨 수를 돌려준다
        int Gain(double xp)
        {
            s.xp += xp; int l0 = s.lv, p0 = SpotOf(l0);
            while (s.lv < MaxLevel && s.xp >= Need(s.lv)) { s.xp -= Need(s.lv); s.lv++; }
            if (s.lv >= MaxLevel) s.xp = Math.Min(s.xp, Need(MaxLevel));
            int p = SpotOf(s.lv); if (p > p0) { s.newSpot = p; announce = p; questsOpened = l0 < 5; }
            for (int l = l0 + 1; l <= s.lv; l++) Track.E("level", l.ToString());
            return s.lv - l0;
        }
        /// 놓아주면 더 받는 경험치: 잡았을 때의 30%. 쓰레기는 없다
        public double FreeXp(Fish f) { return f.S.IsTrash ? 0 : Math.Max(1, Math.Floor(XpOf(f) * .3)); }
        /// 놓아주기: 소지품에서 빼고 경험치를 더 준다. 의뢰에는 잡은 것으로 남는다. 오른 레벨 수, 없으면 -1
        public int Free(Fish f) { return s.bag.Remove(f) ? Gain(FreeXp(f)) : -1; }

        /// 마을에서 알려 줄 새 낚시터(0이면 없음)
        public int announce; public bool questsOpened;

        public string Home(int reefHits)
        {
            int done = CountQuests(reefHits); foreach (var f in s.bag) f.trip = false; tripList.Clear(); s.last = Ms(); s.atSea = false;
            return done > 0 ? "의뢰 " + done + "개를 끝냈어요! 보상을 받으세요" : "";
        }

        /// 침몰. 이번에 잡은 물고기와 경험치 10%를 잃고 배는 30%. 5레벨까지는 경험치를 지키고 배를 고쳐 준다.
        public void Sink(out int lost, out int xp)
        {
            bool nb = s.lv <= 5; lostFish = s.bag.Where(f => f.trip).ToList(); lost = lostFish.Count; xp = nb ? 0 : (int)(s.xp * .1); if (!nb) s.xp = Math.Floor(s.xp * .9);
            s.bag.RemoveAll(f => f.trip); tripList.Clear(); s.dur = nb ? MaxDur : MaxDur * .3f; s.last = Ms(); s.atSea = false;
        }

        // ---------- 광고 보상 ----------
        public const int AdFixMost = 3, AdKeepMost = 1, AdBaitMost = 2, AdBaitCount = 5, AdBaitKind = 2; const float AdFix = .3f;
        /// 방금 침몰해서 잃은 물고기. 마을로 돌아가면 비운다
        List<Fish> lostFish = new List<Fish>();
        AdDay Ad { get { if (s.ad == null || s.ad.d != Day) s.ad = new AdDay { d = Day }; return s.ad; } }
        public int AdFixLeft { get { return Math.Max(0, AdFixMost - Ad.fix); } }
        public int AdBaitLeft { get { return Math.Max(0, AdBaitMost - Ad.bait); } }
        public bool CanAdFix { get { return RepairCost > 0 && AdFixLeft > 0; } }
        public bool CanKeep { get { return lostFish.Count > 0 && Ad.keep < AdKeepMost; } }
        /// 배를 최대 내구도의 30%만큼 고친다
        public bool AdRepair() { if (!CanAdFix) return false; Ad.fix++; s.dur = Math.Min(MaxDur, s.dur + MaxDur * AdFix); return true; }
        public bool AdBait() { if (AdBaitLeft <= 0) return false; Ad.bait++; s.baits[AdBaitKind] += AdBaitCount; return true; }
        /// 침몰로 잃은 물고기를 되찾는다. 의뢰에는 세지 않는다. 되찾은 마리 수를 돌려준다
        public int AdKeep() { if (!CanKeep) return 0; Ad.keep++; int n = lostFish.Count; foreach (var f in lostFish) f.trip = false; s.bag.InsertRange(0, lostFish); lostFish.Clear(); return n; }
        public void LeaveSunk() { lostFish.Clear(); }

        /// 바다에서 앱이 꺼졌으면 다음에 켤 때 마을에서 시작한다. 잡은 것은 지킨다.
        public void Resume() { if (!s.atSea) return; foreach (var f in s.bag) f.trip = false; s.last = Ms(); s.atSea = false; }

        /// 마을에 있는 동안 5분마다 5%씩 저절로 찬다
        public void TownTick()
        {
            long t = Ms(); if (t < s.last) s.last = t; long n = (t - s.last) / 300000; if (n <= 0) return;
            s.last += n * 300000; s.dur = Math.Min(MaxDur, s.dur + MaxDur * .05f * Math.Min(n, 20));
        }

        // ---------- 상점 ----------
        public ShopEvent Event()
        {
            long t = Ms() / 1800000; if (s.ev.t == t) return s.ev;
            int p = SpotOf(s.lv), top = Math.Min(Spots, p + 2); var near = new List<int>(); var far = new List<int>();
            for (int i = 0; i < Species.All.Length; i++)
            {
                var f = Species.All[i]; if (!f.IsFish) continue; int d = f.grade - FirstGrade[p];
                if ((d == 0 || d == 1) && (f.only == 0 || f.only <= p)) { near.Add(i); continue; }
                bool ok; int lv; BestSpot(i, out ok, out lv); if (ok) continue;
                for (int k = p + 1; k <= top; k++) if (f.only > 0 ? f.only == k : Chance(k, f.grade) >= 12) { far.Add(i); break; }
            }
            ulong h = (ulong)t * 2654435761UL % 4294967296UL; h = (h ^ (h >> 13)) & 0xffffffffUL; var l = far.Count > 0 && h % 100 < 30 ? far : near;
            s.ev = new ShopEvent { t = t, n = l[(int)(h / 100 % (ulong)l.Count)], left = 10 }; return s.ev;
        }
        public int EventSeconds { get { return (int)(1800 - Ms() / 1000 % 1800); } }

        /// 이 물고기가 잘 잡히는 낚시터
        public int BestSpot(int n, out bool open, out int lv)
        {
            var f = Species.All[n]; int p = SpotOf(s.lv), b = 0; double bp = 0;
            for (int i = 1; i <= AllSpots; i++)
            {
                double w = f.only > 0 && f.only != i ? 0 : Chance(i, f.grade); bool good = f.only > 0 ? w > 0 : w >= 12;
                if (i <= p) { if (good && w >= bp) { b = i; bp = w; } } else if (b == 0 && good) { b = i; break; }
            }
            open = b > 0 && b <= p; lv = SpotLevel(Math.Max(1, b)); return b;
        }

        public double SellSum(IList<Fish> fs, out int used)
        {
            var e = Event(); int k = e.left; double sum = 0; used = 0;
            foreach (var f in fs) { bool on = f.n == e.n && k > 0; if (on) { k--; used++; } sum += Price(f) * (on ? 2 : 1); }
            return sum;
        }
        public List<Fish> Quick() { return s.bag.Where(f => f.S.grade < 3 && !f.locked && s.dex[f.n] > 0).ToList(); }
        public double Sell(IList<Fish> fs, out int used)
        {
            var l = fs.Where(f => !f.locked && s.bag.Contains(f)).ToList(); double v = SellSum(l, out used); if (l.Count == 0) return 0;
            Event().left -= used; foreach (var f in l) s.bag.Remove(f); s.gold += (long)v; AddQuest("sell", l.Count(f => !f.S.IsTrash)); return v;
        }
        public bool BuyBait(int k, int n)
        {
            long c = (long)BaitPrice[k] * n; if (k <= 0 || n <= 0 || (k == 3 && s.lv < GoldBaitLevel) || s.gold < c) return false; s.gold -= c; s.baits[k] += n; Track.E("bait_buy", k.ToString(), "", 0, n); return true;
        }

        // ---------- 강화와 수리 ----------
        public int UpCost(bool boat) { int l = boat ? s.boat : s.rod; return l >= MaxGear ? 0 : UP[l]; }
        public double UpChance(bool boat) { int t = (boat ? s.boat : s.rod) + 1; return Math.Min(1, (t <= 5 ? 1 : t <= 10 ? .9 : .8) + .1 * (boat ? s.pityBoat : s.pityRod)); }
        public double DropChance(bool boat) { return Math.Max(0, (boat ? s.boat : s.rod) - 9) / 100.0; }

        /// 튜토리얼 강화: 낚싯대는 반드시 상하고(대장장이가 새것을 준다) 배는 반드시 성공한다
        public Forge TrialUpgrade(bool boat, out int from, out int to)
        {
            from = 1; to = boat ? 2 : 0; s.gold = Math.Max(0, s.gold - UP[1]); if (boat) { s.boat = Math.Max(2, s.boat); s.dur = Math.Min(MaxDur, s.dur + 20); } return boat ? Forge.Good : Forge.Drop;
        }
        /// 튜토리얼에서 잡는 물고기: 팔고 수족관에 넣어 볼 수 있게 쓰레기는 나오지 않는다
        public Fish TrialRoll() { for (int i = 0; i < 200; i++) { var f = Roll(false); if (f.S.IsFish && f.S.grade <= 2) return f; } return new Fish { n = 2, l = 15, at = s.spot, trip = true }; }

        public Forge Upgrade(bool boat, out int from, out int to)
        {
            from = to = boat ? s.boat : s.rod; if (from >= MaxGear) return Forge.Max; int c = UP[from]; if (s.gold < c) return Forge.NoGold; s.gold -= c;
            var r = rng.NextDouble() < UpChance(boat) ? (rng.NextDouble() < .1 ? Forge.Great : Forge.Good) : rng.NextDouble() < DropChance(boat) ? Forge.Drop : Forge.Fail;
            to = r == Forge.Great ? Math.Min(MaxGear, from + 2) : r == Forge.Good ? from + 1 : r == Forge.Drop ? Math.Max(1, from - 1) : from; bool bad = r == Forge.Fail || r == Forge.Drop;
            if (boat) { s.boat = to; s.pityBoat = bad ? s.pityBoat + 1 : 0; s.dur = Math.Min(MaxDur, s.dur + 20 * Math.Max(0, to - from)); }
            else { s.rod = to; s.pityRod = bad ? s.pityRod + 1 : 0; }
            Track.E("forge", r == Forge.Great ? "great" : r == Forge.Good ? "good" : r == Forge.Drop ? "drop" : "fail", boat ? "boat" : "rod"); return r;
        }
        public int RepairCost { get { float miss = MaxDur - s.dur; return miss <= .01f ? 0 : (int)Math.Ceiling(miss / MaxDur * RP[s.boat]); } }
        public bool Repair() { int c = RepairCost; if (c <= 0 || s.gold < c) return false; s.gold -= c; s.dur = MaxDur; Track.E("repair"); return true; }

        // ---------- 수족관과 도감 ----------
        public Tank Tank { get { return s.tanks[s.tk]; } }
        public bool LastTank { get { return s.tk == s.tanks.Count - 1; } }
        int TankStep { get { var t = Tank; return (s.tanks.Count - 1) * 3 + (t.cap >= 20 ? 3 : t.cap >= 15 ? 2 : 1); } }
        public bool TankMax { get { return LastTank && TankStep >= TK.Length; } }
        public int TankCost { get { return TankStep < TK.Length ? TK[TankStep] : 0; } }
        /// 0 됨, 1 쓰레기, 2 꽉 참, 3 없음
        public int PutTank(Fish f) { if (!s.bag.Contains(f)) return 3; if (f.S.IsTrash) return 1; if (Tank.f.Count >= Tank.cap) return 2; s.bag.Remove(f); f.trip = false; Tank.f.Add(f); AddQuest("tank", 1); Track.E("tank_put"); return 0; }
        public bool OutTank(Fish f) { if (!Tank.f.Remove(f)) return false; s.bag.Add(f); return true; }
        public bool GrowTank() { if (!LastTank || TankMax || s.gold < TankCost) return false; s.gold -= TankCost; if (Tank.cap < 20) Tank.cap += 5; else { s.tanks.Add(new Tank()); s.tk++; } Track.E("tank_grow"); return true; }

        /// 가장 작은 한 마리를 써서 등록한다. 0 됨, 1 이미 있음, 2 없음, 3 잠김
        public int Register(int n, Fish use = null)
        {
            if (s.dex[n] > 0) return 1; var m = s.bag.Where(f => f.n == n).ToList(); if (m.Count == 0) return 2;
            var c = use != null && m.Contains(use) ? use : m.Where(f => !f.locked).OrderBy(f => f.l).FirstOrDefault(); if (c == null) return 3;
            s.dex[n] = c.l; s.bag.Remove(c); Track.E("dex_new"); return 0;
        }

        // ---------- 매일 의뢰 ----------
        static readonly string[][] Groups = { new[] { "now", "mid", "big", "trip", "sea" }, new[] { "low", "only", "sch", "reef" }, new[] { "trash", "sell", "tank" } };
        static readonly Dictionary<string, int> QN = new Dictionary<string, int> { { "now", 12 }, { "mid", 4 }, { "big", 2 }, { "trip", 7 }, { "sea", 2 }, { "low", 5 }, { "only", 1 }, { "sch", 3 }, { "reef", 1 }, { "trash", 1 }, { "sell", 10 }, { "tank", 1 } };
        public bool HasQuests { get { return s.lv >= 5; } }
        int Day { get { var d = now(); return d.Year * 10000 + d.Month * 100 + d.Day; } }
        QuestItem NewQuest(string k, int p) { return new QuestItem { k = k, p = k == "low" ? 1 + rng.Next(Math.Max(1, p - 1)) : k == "only" ? (p == 2 ? 1 : p < 6 ? 2 : 5) : p, n = QN[k] }; }

        /// 오늘의 의뢰. 바뀌는 순간 못 받은 보상이 있으면 late에 적어 준다. 바다에 있는 동안은 바뀌지 않는다.
        public QuestDay Quests(out string late)
        {
            late = ""; if (!HasQuests) return null; if (s.q.d == Day && s.q.l.Count == 3) return s.q; if (s.atSea) return s.q.l.Count == 3 ? s.q : null;
            if (s.q.l.Count == 3 && !s.q.bonus)
            {
                int n = s.q.l.Count(q => q.t >= q.n && !q.got); bool all = s.q.l.All(q => q.t >= q.n); long p = n * QuestPay;
                if (n > 0 || all) { s.gold += p; if (all) s.baits[1] += 5; late = "어제 의뢰 보상 " + (p > 0 ? p.ToString("#,0") + "골드" : "") + (p > 0 && all ? "와 " : "") + (all ? "새우 찌 5개" : "") + "를 받았어요"; }
            }
            int sp = SpotOf(s.lv); s.q = new QuestDay { d = Day, p = sp }; foreach (var g in Groups) s.q.l.Add(NewQuest(g[rng.Next(g.Length)], sp)); return s.q;
        }
        public long QuestPay { get { return QPay[Clamp(s.q.p, 1, Spots)]; } }

        static bool Sees(QuestItem q, Fish f)
        {
            var b = f.S;
            switch (q.k)
            {
                case "now": case "low": return b.IsFish && f.at == q.p;
                case "mid": return !b.IsTrash && f.at == q.p && b.grade >= FirstGrade[q.p] + 1;
                case "big": return b.IsFish && f.l >= b.min + (b.max - b.min) * .8f;
                case "sea": return b.IsSea;
                case "only": return b.only == q.p;
                case "sch": return f.sc;
                case "trash": return b.IsTrash;
                default: return false;
            }
        }
        int Count(QuestItem q, int reefHits) { if (q.k == "trip") return tripList.Count; if (q.k == "reef") return tripList.Count >= 5 && reefHits == 0 && s.spot > 1 ? 1 : 0; return tripList.Count(f => Sees(q, f)); }
        int CountQuests(int reefHits)
        {
            if (s.q.l.Count != 3) return 0; int d = 0;
            foreach (var q in s.q.l) { if (q.t >= q.n) continue; int c = Count(q, reefHits); q.t = q.k == "trip" ? (c >= q.n ? q.n : 0) : Math.Min(q.n, q.t + c); if (q.t >= q.n) d++; }
            return d;
        }
        /// 방금 끝난 의뢰가 있으면 알림 글
        public string notice = "";
        void AddQuest(string k, int n)
        {
            string x; var Q = Quests(out x); if (Q == null) return; foreach (var q in Q.l) if (q.k == k && q.t < q.n) { q.t = Math.Min(q.n, q.t + n); if (q.t >= q.n) notice = "의뢰를 끝냈어요! 보상을 받으세요"; }
        }
        /// 잡은 물고기가 어떤 의뢰에 들어가는지
        public string QuestLine(Fish f)
        {
            if (!HasQuests || s.q.l.Count != 3) return ""; var q = s.q.l.FirstOrDefault(x => x.t < x.n && (x.k == "trip" || Sees(x, f))); if (q == null) return "";
            return QuestText(q)[0] + " " + Math.Min(q.n, (q.k == "trip" ? 0 : q.t) + Count(q, 0)) + " / " + q.n;
        }
        public bool Claim(QuestItem q) { if (q.got || q.t < q.n) return false; q.got = true; s.gold += QuestPay; Track.E("quest", "one"); return true; }
        public bool CanBonus { get { return s.q.l.Count == 3 && !s.q.bonus && s.q.l.All(q => q.got); } }
        public bool ClaimBonus() { if (!CanBonus) return false; s.q.bonus = true; s.baits[1] += 5; Track.E("quest", "bonus"); return true; }
        /// 의뢰마다 하루에 한 번 바꾼다. 첫 번째는 무료이고 그다음부터는 광고를 본다.
        public bool CanSwap(QuestItem q) { return !q.swapped && q.t < q.n; }
        public bool SwapNeedsAd { get { return s.q.changed; } }
        public bool Swap(int i) { var q = s.q.l[i]; if (!CanSwap(q)) return false; var g = Groups[i].Where(k => k != q.k).ToArray(); s.q.l[i] = NewQuest(g[rng.Next(g.Length)], s.q.p); s.q.l[i].swapped = true; s.q.changed = true; Track.E("quest_swap"); return true; }
        public bool QuestReward { get { return s.q.l.Count == 3 && (s.q.l.Any(q => q.t >= q.n && !q.got) || CanBonus); } }

        public static string[] QuestText(QuestItem q)
        {
            string S = SpotName[q.p];
            switch (q.k)
            {
                case "now": return new[] { S + "에서 물고기 12마리 잡기", "해조류와 쓰레기는 세지 않아요" };
                case "mid": return new[] { S + "에서 " + (FirstGrade[q.p] + 1) + "등급 이상 4마리 잡기", "해조류와 해양생물도 세요" };
                case "big": return new[] { "큰 물고기 2마리 잡기", "어종마다 가장 긴 쪽 20%만 세요" };
                case "trip": return new[] { "한 번 출항에 7마리 잡고 돌아오기", "출항할 때마다 처음부터 세요" };
                case "sea": return new[] { "해조류나 해양생물 2마리 잡기", "어느 낚시터든 괜찮아요" };
                case "low": return new[] { S + "에서 물고기 5마리 잡기", q.p + "낚시터예요" };
                case "only": return new[] { S + " 전용 어종 1마리 잡기", (q.p == 1 ? "학꽁치" : q.p == 2 ? "쏨뱅이" : "파랑비늘돔") + " · " + q.p + "낚시터에서만 잡혀요" };
                case "sch": return new[] { "물고기 떼에서 3마리 잡기", "물고기가 뛰어오르는 포인트예요" };
                case "reef": return new[] { "암초에 부딪히지 않고 돌아오기", "2낚시터부터, 5마리 이상 잡아야 해요" };
                case "trash": return new[] { "바다에서 쓰레기 1개 건지기", "어느 낚시터든 괜찮아요" };
                case "sell": return new[] { "상점에 물고기 10마리 팔기", "해조류와 해양생물도 세고, 쓰레기는 빼요" };
                default: return new[] { "수족관에 물고기 1마리 넣기", "넣었다가 다시 꺼내도 괜찮아요" };
            }
        }

        /// 받침에 따라 이/가, 을/를 등을 붙인다
        public static string Josa(string w, string a, string b) { int c = w[w.Length - 1] - 44032; bool jong = c >= 0 && c < 11172 && c % 28 != 0; if (a == "으로" && c >= 0 && c % 28 == 8) jong = false; return w + (jong ? a : b); }
    }
}
