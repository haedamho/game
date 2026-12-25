// 사용 기록을 남길 곳에서 부르는 창구. 받는 쪽(Stats)이 없으면 아무 일도 하지 않는다.
using System;

namespace Haedamho.Sim
{
    public static class Track
    {
        /// 이름, 방식, 낚시터, 값, 횟수
        public static Action<string, string, string, string, int> to;
        public static void E(string e, string k = "", string mode = "", int spot = 0, int n = 1) { if (to != null && n > 0) to(e, mode, spot > 0 ? spot.ToString() : "", k, n); }

        /// 값이 어느 구간인지. 예: Band(4, 1, 3, 6, 11) → "3-5"
        public static string Band(int v, params int[] from)
        {
            for (int i = from.Length - 1; i >= 0; i--)
                if (v >= from[i]) return i == from.Length - 1 ? from[i] + "+" : from[i + 1] - 1 == from[i] ? from[i].ToString() : from[i] + "-" + (from[i + 1] - 1);
            return "0";
        }
        public static string Minutes(float sec) { float m = sec / 60; return m < 1 ? "lt1" : m < 3 ? "1-3" : m < 5 ? "3-5" : m < 10 ? "5-10" : "10+"; }
    }
}
