// 저장되는 것. JSON으로 그대로 쓰므로 단순한 필드만 둔다.
using System;
using System.Collections.Generic;

namespace Haedamho.Sim
{
    [Serializable]
    public class Fish
    {
        public int n;            // 어종 번호
        public float l;          // 길이 cm
        public int at;           // 잡은 낚시터
        public bool sc, trip, locked;
        public Species S { get { return Species.All[n]; } }
        public int FightGrade { get { return Math.Max(1, S.grade); } }
    }

    [Serializable] public class Tank { public int cap = 10; public List<Fish> f = new List<Fish>(); }

    [Serializable]
    public class QuestItem { public string k; public int p, n, t; public bool got, swapped; }

    [Serializable]
    public class QuestDay { public int d, p; public bool changed, bonus; public List<QuestItem> l = new List<QuestItem>(); }

    /// 오늘 광고로 받은 횟수
    [Serializable] public class AdDay { public int d, fix, keep, bait; }

    [Serializable] public class ShopEvent { public long t = -1; public int n; public int left; }

    [Serializable]
    public class SaveData
    {
        public int version = 1, lv = 1, rod = 1, boat = 1, spot = 1, sel = 1, tk = 0, newSpot = 0, pityRod = 0, pityBoat = 0;
        public int tut;                       // 튜토리얼 단계, 100이면 끝
        public double xp;
        public long gold, last;
        public float dur = 100;
        public int bait = 0;
        public int[] baits = new int[4];
        public float[] dex = new float[65];   // 등록한 어종의 최대 길이, 0이면 없음
        public List<Fish> bag = new List<Fish>();
        public List<Tank> tanks = new List<Tank> { new Tank() };
        public ShopEvent ev = new ShopEvent();
        public QuestDay q = new QuestDay();
        public AdDay ad = new AdDay();
        public bool atSea;                    // 바다에서 앱이 꺼졌는지
    }
}
