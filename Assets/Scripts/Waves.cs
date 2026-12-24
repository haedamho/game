// 자동으로 만든 파일. 셰이더(HaedamWaves.cginc)와 같은 파도 숫자를 쓴다.
using UnityEngine;

namespace Haedamho
{
    public static class Waves
    {
        static readonly float[] W =
        {
            0.85252f, 0.52269f, 0.34000f, 1.36903f, 0.10147f,
            0.36944f, 0.92925f, 0.41990f, 1.52141f, 0.08216f,
            0.92241f, -0.38621f, 0.51858f, 1.69076f, 0.08870f,
            0.26533f, 0.96416f, 0.64044f, 1.87895f, 0.07183f,
            0.92562f, 0.37846f, 0.79095f, 2.08808f, 0.05816f,
            0.99934f, 0.03625f, 0.97682f, 2.32050f, 0.04709f,
            0.10178f, 0.99481f, 1.20637f, 2.57878f, 0.03813f,
        };

        /// 규칙 좌표(앞이 -z)에서의 물 높이
        public static float Height(float x, float z, float t, float amp)
        {
            float h = 0;
            for (int i = 0; i < W.Length; i += 5)
                h += W[i + 4] * 2 * (Mathf.Exp(Mathf.Sin((W[i] * x + W[i + 1] * z) * W[i + 2] - t * W[i + 3]) - 1) - .46f);
            return h * amp;
        }
    }
}
