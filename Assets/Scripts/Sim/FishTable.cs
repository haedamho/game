// 1낚시터 시험판에 나오는 물고기. 이름·등급·길이는 기획안과 같다.
using System;
using System.Collections.Generic;

namespace Haedamho.Sim
{
    public class Catch
    {
        public string name;
        public int grade, model;
        public float length;
    }

    public static class FishTable
    {
        struct F { public string n; public int g, a, b, only; }

        static F Mk(string n, int g, int a, int b, int only = 0) { return new F { n = n, g = g, a = a, b = b, only = only }; }

        // 순서가 모델 파일 번호(fish00~)와 같다
        static readonly F[] All =
        {
            Mk("멸치", 1, 5, 15), Mk("망둑어", 1, 8, 25), Mk("정어리", 1, 10, 25), Mk("전갱이", 1, 12, 40), Mk("전어", 1, 12, 30), Mk("학꽁치", 1, 15, 40, 1),
            Mk("볼락", 2, 12, 35), Mk("노래미", 2, 15, 40), Mk("가자미", 2, 15, 45), Mk("우럭", 2, 18, 50), Mk("고등어", 2, 20, 50), Mk("숭어", 2, 25, 80),
            Mk("벵에돔", 3, 18, 55), Mk("감성돔", 3, 20, 65), Mk("광어", 3, 30, 100), Mk("농어", 3, 30, 100), Mk("삼치", 3, 40, 100), Mk("갈치", 3, 50, 150)
        };

        public static readonly string[] GradeName = { "", "흔함", "보통", "고급" };
        static readonly double[] Spot1 = { 75, 22, 3 };

        public static Catch Roll(int spot, int rod, bool school, Random r)
        {
            double m = (1 + .01 * (rod - 1)) * (school ? 1.3 : 1), sum = 0; var w = new double[3];
            for (int i = 0; i < 3; i++) sum += w[i] = Spot1[i] * Math.Pow(m, i);
            double q = r.NextDouble() * sum; int g = 1;
            for (int i = 0; i < 3; i++) { q -= w[i]; if (q <= 0) { g = i + 1; break; } }
            var own = new List<int>(); var common = new List<int>();
            for (int i = 0; i < All.Length; i++) if (All[i].g == g) { if (All[i].only == 0) common.Add(i); else if (All[i].only == spot) own.Add(i); }
            var pool = own.Count > 0 && r.NextDouble() < .25 ? own : common;
            int k = pool[r.Next(pool.Count)]; var f = All[k];
            double e = 1 / (.7 + .04 * (rod - 1)), len = f.a + (f.b - f.a) * Math.Pow(r.NextDouble(), e);
            return new Catch { name = f.n, grade = g, model = k, length = (float)(Math.Round(len * 5) / 5) };
        }
    }
}
