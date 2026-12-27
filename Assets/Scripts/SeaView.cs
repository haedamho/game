// 규칙(SeaSim)의 상태를 화면으로 그린다. 규칙 좌표의 z를 뒤집어 Unity 좌표로 바꾼다.
using System.Collections.Generic;
using Haedamho.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Haedamho
{
    public class SeaView : MonoBehaviour
    {
        const int DropMax = 700, RainMax = 500;
        const float DropHalf = .0065f;

        public Camera cam;
        SeaSim s;
        Transform sky, sea, boat, man, rod, bob, islands, beam, gate, gateWater, fish;
        readonly Transform[] rocks = new Transform[4], jump = new Transform[4];
        readonly bool[] jumped = new bool[4];
        LineRenderer line;
        Material beamMat, waterMat, rainMat;
        Mesh dropMesh, rainMesh;
        Transform rain;
        readonly Vector4[] uFish = new Vector4[3], uReef = new Vector4[4];
        readonly Vector3[] linePts = new Vector3[25];

        struct Drop { public Vector3 p, v; public float life; }
        readonly List<Drop> drops = new List<Drop>(DropMax);
        readonly Vector3[] dropV = new Vector3[DropMax * 4];
        readonly Vector3[] rainSeed = new Vector3[RainMax], rainV = new Vector3[RainMax * 2];

        float by, rx, rz, close, camYaw, rodX = -.72f, gateK = .45f;
        Vector3 camPos, camLook;
        int fishModel = -1; float fishUp; bool fishLate;
        bool low;

        static readonly int IdTime = Shader.PropertyToID("_HTime"), IdStorm = Shader.PropertyToID("_HStorm"), IdAmp = Shader.PropertyToID("_HAmp"),
            IdWake = Shader.PropertyToID("_HWake"), IdRingO = Shader.PropertyToID("_HRingO"), IdExp = Shader.PropertyToID("_HExposure"), IdRip = Shader.PropertyToID("_HRip"),
            IdBoat = Shader.PropertyToID("_HBoat"), IdRing = Shader.PropertyToID("_HRing"), IdFish = Shader.PropertyToID("_HFish"), IdFishO = Shader.PropertyToID("_HFishO"),
            IdReef = Shader.PropertyToID("_HReef"), IdK = Shader.PropertyToID("_K"), IdColor = Shader.PropertyToID("_Color");

        public bool Low
        {
            get { return low; }
            set { low = value; if (value) Shader.EnableKeyword("HAEDAM_LOW"); else Shader.DisableKeyword("HAEDAM_LOW"); }
        }

        static Vector3 U(float x, float y, float z) { return new Vector3(x, y, -z); }
        // three.js 회전(라디안) -> Unity
        static Quaternion RotXYZ(float x, float y, float z)
        {
            return Quaternion.AngleAxis(-x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);
        }
        static float Ease(float dt, float k) { return 1 - Mathf.Exp(-dt * k); }

        public void Build(SeaSim sim)
        {
            s = sim;
            var sun = new Vector3(.33f, .36f, -.87f).normalized;
            Shader.SetGlobalVector("_HSun", sun);
            Shader.SetGlobalVector("_HDeep", new Vector3(.004f, .060f, .078f));
            Shader.SetGlobalVector("_HLit", new Vector3(.012f, .150f, .160f));
            Shader.SetGlobalFloat("_HFogK", .0021f);

            sky = Obj("하늘", SphereMesh(3000, 32, 20), Mat("HaedamSky"));
            sea = Obj("바다", SeaMesh(), Mat("HaedamSea"));
            islands = Models.Make("isl", transform, true).transform;
            boat = Models.Make("boat", transform).transform;
            man = Models.Make("man", boat).transform; man.localPosition = U(0, .10f, .05f);
            rod = Models.Make("rod", man).transform; rod.localPosition = U(.17f, 1.13f, -.38f);
            bob = Models.Make("bob", transform).transform; bob.localScale = Vector3.one * 1.15f;
            for (int i = 0; i < 4; i++) rocks[i] = Models.Make("rock" + i, transform).transform;
            for (int i = 0; i < 4; i++) { jump[i] = Models.Make("fish02", transform).transform; jump[i].localScale = Vector3.one * .5f; jump[i].gameObject.SetActive(false); }

            gate = Models.Make("gate", transform).transform;
            waterMat = Fx(3); gateWater = Obj("워프 물막", DiscMesh(3.3f, 48), waterMat); gateWater.SetParent(gate, false);
            gateWater.localPosition = U(0, .5f, 0); gateWater.localScale = new Vector3(1, 1.1f, 1);

            beamMat = Fx(2); beam = Obj("포인트 빛기둥", BeamMesh(48), beamMat);

            line = new GameObject("낚싯줄").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            var lm = Fx(0); lm.SetColor(IdColor, new Color(.96f, .97f, .96f, .85f));
            line.sharedMaterial = lm; line.positionCount = linePts.Length; line.useWorldSpace = true; line.shadowCastingMode = ShadowCastingMode.Off;
            line.startWidth = .010f; line.endWidth = .012f;

            dropMesh = QuadMesh(DropMax); Obj("물방울", dropMesh, Fx(1));
            var r = new System.Random(8);
            for (int i = 0; i < RainMax; i++) rainSeed[i] = new Vector3((float)r.NextDouble() * 24 - 12, (float)r.NextDouble() * 12, (float)r.NextDouble() * 24 - 10);
            rainMesh = new Mesh { name = "비" }; rainMesh.MarkDynamic(); rainMesh.vertices = rainV;
            var li = new int[RainMax * 2]; for (int i = 0; i < li.Length; i++) li[i] = i;
            rainMesh.SetIndices(li, MeshTopology.Lines, 0); rainMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
            rainMat = Fx(0); rain = Obj("비", rainMesh, rainMat);
            Snap();
        }

        static readonly Vector3 SeaSun = new Vector3(.33f, .36f, -.87f), TownSun = new Vector3(.55f, .62f, .56f);
        static readonly Vector3[] Deep = { new Vector3(.004f, .060f, .078f), new Vector3(.003f, .046f, .070f), new Vector3(.010f, .050f, .058f), new Vector3(.003f, .036f, .062f) }, Lit = { new Vector3(.012f, .150f, .160f), new Vector3(.009f, .115f, .135f), new Vector3(.020f, .100f, .105f), new Vector3(.007f, .088f, .112f) };

        /// 마을에서는 바다와 하늘만 남긴다. water가 거짓이면 그것도 끈다(수족관).
        public void SetTown(bool town, bool water, int spot)
        {
            foreach (Transform c in transform) if (c != sky && c != sea) c.gameObject.SetActive(!town);
            sky.gameObject.SetActive(water); sea.gameObject.SetActive(water); int t = town ? 0 : (spot - 1) % 4;
            Shader.SetGlobalVector("_HSun", (town ? TownSun : SeaSun).normalized); Shader.SetGlobalVector("_HDeep", town ? new Vector3(.003f, .040f, .078f) : Deep[t]); Shader.SetGlobalVector("_HLit", town ? new Vector3(.008f, .100f, .160f) : Lit[t]); Shader.SetGlobalFloat("_HFogK", t == 2 ? .0125f : .0021f);
            if (!town) { cam.ResetProjectionMatrix(); fishModel = -1; if (fish != null) { Destroy(fish.gameObject); fish = null; } return; }
            Shader.SetGlobalFloat("_HClose", 0); Shader.SetGlobalFloat(IdStorm, 0); Shader.SetGlobalFloat(IdAmp, .42f); Shader.SetGlobalFloat(IdWake, 0); Shader.SetGlobalFloat(IdRingO, 0); Shader.SetGlobalFloat(IdExp, 1); Shader.SetGlobalVector(IdRip, Vector4.zero); Shader.SetGlobalVector(IdFishO, Vector4.zero); Shader.SetGlobalVector(IdBoat, new Vector4(2.15f, 6.6f, 0, 0));
            for (int i = 0; i < 4; i++) uReef[i] = new Vector4(0, 900, 1, 0); Shader.SetGlobalVectorArray(IdReef, uReef);
        }
        public void DrawTown(float t) { Shader.SetGlobalFloat(IdTime, t); var p = cam.transform.position; sky.position = p; sea.position = new Vector3(p.x, 0, p.z); }

        public void Snap() { camYaw = s.yaw; close = 0; drops.Clear(); s.bursts.Clear(); Draw(0, true); }

        static Material Mat(string shader) { return new Material(Resources.Load<Shader>("Shaders/" + shader)); }
        static Material Fx(int kind) { var m = Mat("HaedamFx"); m.SetFloat("_Kind", kind); return m; }

        Transform Obj(string n, Mesh m, Material mt)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mt; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return g.transform;
        }

        // ---------- 매 프레임 ----------
        public void Draw(float dt, bool snap = false)
        {
            float t = s.time, amp = s.amp, c = Mathf.Cos(s.yaw), sn = Mathf.Sin(s.yaw);
            Shader.SetGlobalFloat(IdTime, t); Shader.SetGlobalFloat(IdStorm, s.storm); Shader.SetGlobalFloat(IdAmp, amp);
            Shader.SetGlobalFloat(IdExp, 1 - s.storm * .12f);

            DrawBoat(dt, snap, t, amp, c, sn);
            DrawLine(dt, snap, t, amp);
            DrawWaterMarks(t);
            DrawThings(dt, t);
            DrawDrops(dt);
            DrawCamera(dt, snap, t, amp, c, sn);
            DrawFish();
            DrawRain(t);
        }

        void DrawBoat(float dt, bool snap, float t, float amp, float c, float sn)
        {
            float f = At(0, -1.7f, c, sn, t, amp), k = At(0, 1.6f, c, sn, t, amp), l = At(-.75f, 0, c, sn, t, amp), r = At(.75f, 0, c, sn, t, amp);
            float y = (f + k + l + r) / 4 + .05f, px = Mathf.Atan2(f - k, 3.3f) * .75f + s.v * .012f;
            float pz = Mathf.Atan2(r - l, 1.5f) * .55f + s.yawRate * .16f * (s.v / 5) + s.storm * Mathf.Sin(t * 1.3f) * .10f;
            float e = snap ? 1 : Ease(dt, 7);
            by += (y - by) * e; rx += (px - rx) * e; rz += (pz - rz) * e;
            boat.position = U(s.x, by, s.z);
            boat.rotation = Quaternion.Euler(-rx * Mathf.Rad2Deg, -s.yaw * Mathf.Rad2Deg, rz * Mathf.Rad2Deg);
            man.localRotation = RotXYZ(-rx * .6f, 0, -rz * .6f);
            Shader.SetGlobalVector(IdBoat, new Vector4(s.x, s.z, s.yaw, 0));
            Shader.SetGlobalFloat(IdWake, Mathf.Clamp(s.v / 4.6f, 0, 1.1f));

            float want = s.mode == Mode.Aim ? -.72f + s.power * .95f : s.mode == Mode.Fly ? -.72f - .5f * Mathf.Exp(-s.tm * 3) : s.mode == Mode.Pull ? -.45f + .25f * s.ten : -.72f;
            rodX += (want - rodX) * (snap ? 1 : Ease(dt, 9));
            rod.localRotation = RotXYZ(rodX, 0, -.36f);
        }

        float At(float lx, float lz, float c, float sn, float t, float amp) { return Waves.Height(s.x + c * lx + sn * lz, s.z - sn * lx + c * lz, t, amp); }

        bool LineOut { get { return s.mode == Mode.Fly || s.mode == Mode.Wait || s.mode == Mode.Bite || s.mode == Mode.Pull; } }

        void DrawLine(float dt, bool snap, float t, float amp)
        {
            bool on = LineOut, closeUp = on && (s.mode != Mode.Fly || s.tm > .35f);
            close += ((closeUp ? 1 : 0) - close) * (snap ? 1 : Ease(dt, 2.6f));
            if (bob.gameObject.activeSelf != on) bob.gameObject.SetActive(on);
            line.enabled = on;
            if (!on) return;
            Vector3 tip = rod.TransformPoint(U(0, 2.7f, -.30f)), p; var h = s.HookPoint; float tm = s.tm;
            if (s.mode == Mode.Fly)
            {
                float u = Mathf.Min(1, tm);
                p = Vector3.Lerp(tip, U(s.bob.x, 0, s.bob.z), u); p.y = tip.y * (1 - u) + Mathf.Sin(u * Mathf.PI) * 2.2f;
            }
            else
            {
                float wy = Waves.Height(h.x, h.z, t, amp);
                if (s.mode == Mode.Pull) wy += -.17f + .07f * Mathf.Sin(tm * 9) + .05f * Mathf.Sin(tm * 23);
                else if (s.mode == Mode.Bite) wy += -.035f - .17f - .07f * Mathf.Sin(tm * 16);
                else wy += -.035f + .012f * Mathf.Sin(t * 3);
                p = U(h.x, wy, h.z);
            }
            bob.position = p;
            bob.rotation = s.mode == Mode.Pull ? RotXYZ(.45f * Mathf.Sin(tm * 5), 0, .06f * Mathf.Sin(t * 1.7f)) : s.mode == Mode.Bite ? RotXYZ(.32f, 0, .36f) : RotXYZ(.05f * Mathf.Sin(t * 1.3f), 0, .06f * Mathf.Sin(t * 1.7f));
            Vector3 end = bob.TransformPoint(new Vector3(0, .36f, 0)); float sag = s.mode == Mode.Pull ? .05f : s.mode == Mode.Bite ? .25f : .8f;
            for (int i = 0; i < linePts.Length; i++)
            {
                float u = i / (linePts.Length - 1f); linePts[i] = Vector3.Lerp(tip, end, u); linePts[i].y -= Mathf.Sin(u * Mathf.PI) * sag;
            }
            line.SetPositions(linePts);
            // 가까워도 굵어지지 않게, 화면에서 늘 가는 줄로
            Vector3 cp = cam.transform.position; float px = 2 * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) / 844f * 1.2f;
            line.startWidth = px * Mathf.Max(.3f, Vector3.Distance(cp, tip)); line.endWidth = px * Mathf.Max(.3f, Vector3.Distance(cp, end));
        }

        void DrawWaterMarks(float t)
        {
            bool cl = s.mode == Mode.Wait || s.mode == Mode.Bite || s.mode == Mode.Pull; var h = s.HookPoint; Vector4 o = Vector4.zero;
            Shader.SetGlobalVector(IdRip, new Vector4(h.x, h.z, cl ? (s.mode == Mode.Wait ? .35f : 1.1f) : 0, 0));
            if (cl)
            {
                float q = s.WaitLeft, a = 2.5f + s.tm * .35f;
                if (s.mode == Mode.Pull) { uFish[0] = new Vector4(h.x - .2f, h.z + .35f, 2.7f + Mathf.Sin(s.tm * 2) * .5f, 1.55f); o.x = .95f; }
                else { uFish[0] = new Vector4(s.bob.x + Mathf.Cos(a) * (.18f + q * 1.5f), s.bob.z + .38f + Mathf.Sin(a) * (.2f + q * 1.1f), a - 1.6f + q, .80f); o.x = .55f + .4f * (1 - q); }
                uFish[1] = new Vector4(s.bob.x + .62f, s.bob.z - .7f + Mathf.Sin(t * .4f) * .3f, .4f, .6f); o.y = .4f; uFish[2] = new Vector4(0, 999, 0, 1);
            }
            else for (int i = 0; i < 3; i++)
            {
                float g = t * .25f + i * 2.1f; uFish[i] = new Vector4(s.point.x + Mathf.Cos(g) * (1.3f + i * .7f), s.point.z + Mathf.Sin(g) * (1 + i * .5f), g + 1.57f, 1.25f - i * .22f); o[i] = .8f;
            }
            Shader.SetGlobalVectorArray(IdFish, uFish); Shader.SetGlobalVector(IdFishO, o);
            for (int i = 0; i < 4; i++)
            {
                var r = s.reefs[i]; uReef[i] = new Vector4(r.x, r.z, r.r, r.on ? 1 : 0);
                if (rocks[i].gameObject.activeSelf != r.on) rocks[i].gameObject.SetActive(r.on);
                rocks[i].position = U(r.x, r.y, r.z); rocks[i].rotation = Quaternion.Euler(0, -r.rot * Mathf.Rad2Deg, 0);
            }
            Shader.SetGlobalVectorArray(IdReef, uReef);
            Shader.SetGlobalVector(IdRing, new Vector4(s.point.x, s.point.z, 4.2f, 0)); Shader.SetGlobalFloat(IdRingO, s.ringOpacity);
        }

        void DrawThings(float dt, float t)
        {
            float dp = Mathf.Sqrt((s.point.x - s.x) * (s.point.x - s.x) + (s.point.z - s.z) * (s.point.z - s.z));
            float k = s.ringOpacity * (s.mode == Mode.Aim ? .35f : .50f + .45f * Mathf.Clamp01((dp - 7) / 14));
            beam.gameObject.SetActive(k > .01f); beamMat.SetFloat(IdK, k);
            beam.position = U(s.point.x, -.12f, s.point.z); beam.localScale = new Vector3(4.2f, 1.7f + Mathf.Min(4.5f, dp * .075f), 4.2f);

            gateK += ((s.returning ? 1 : .45f) - gateK) * Mathf.Min(1, dt * 3); waterMat.SetFloat(IdK, gateK);
            gate.position = U(SeaSim.GateX, .25f * Waves.Height(SeaSim.GateX, SeaSim.GateZ, t, 1), SeaSim.GateZ);

            // 물고기 떼: 포인트에서 뛰어오른다
            bool on = s.school != null && s.mode == Mode.Sail;
            for (int i = 0; i < 4; i++)
            {
                float q = t * .62f + i * .27f, n = Mathf.Floor(q), p = q - n, a = n * 2.4f + i * 1.7f, r = 1.1f + ((n * 7 + i * 3) % 5) * .45f; bool vis = on && p < .52f;
                if (jump[i].gameObject.activeSelf != vis) jump[i].gameObject.SetActive(vis);
                if (!vis) { jumped[i] = false; continue; }
                float u = p / .52f, d = a * 1.3f, x = s.point.x + Mathf.Cos(a) * r + Mathf.Cos(d) * (u - .5f) * 1.9f, z = s.point.z + Mathf.Sin(a) * r + Mathf.Sin(d) * (u - .5f) * 1.9f;
                jump[i].position = U(x, 4 * u * (1 - u) * 1.15f - .05f, z); jump[i].rotation = RotXYZ(0, Mathf.PI - d, 0) * RotXYZ(0, 0, -(1 - 2 * u) * 1.05f);
                if (!jumped[i]) { jumped[i] = true; s.bursts.Add(new Burst { x = x, y = .05f, z = z, count = 26, speed = 1.5f }); }
            }
        }

        void DrawDrops(float dt)
        {
            foreach (var b in s.bursts)
                for (int i = 0; i < b.count && drops.Count < DropMax; i++)
                {
                    float a = Random.value * 6.283f, r = Random.value;
                    drops.Add(new Drop { p = U(b.x + Mathf.Cos(a) * .1f, b.y, b.z + Mathf.Sin(a) * .1f), v = new Vector3(Mathf.Cos(a) * r * b.speed * .5f, b.speed * (.5f + Random.value * .7f), Mathf.Sin(a) * r * b.speed * .5f), life = 1 });
                }
            s.bursts.Clear();
            Vector3 right = cam.transform.right * DropHalf, up = cam.transform.up * DropHalf;
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i]; d.v.y -= 6.5f * dt; d.p += d.v * dt; d.life -= dt * .8f;
                if (d.life <= 0 || d.p.y < -.15f) { drops[i] = drops[drops.Count - 1]; drops.RemoveAt(drops.Count - 1); }
                else drops[i] = d;
            }
            for (int i = 0; i < DropMax; i++)
            {
                int k = i * 4;
                if (i < drops.Count) { var p = drops[i].p; dropV[k] = p - right - up; dropV[k + 1] = p + right - up; dropV[k + 2] = p + right + up; dropV[k + 3] = p - right + up; }
                else dropV[k] = dropV[k + 1] = dropV[k + 2] = dropV[k + 3] = Vector3.zero;
            }
            dropMesh.vertices = dropV;
        }

        void DrawCamera(float dt, bool snap, float t, float amp, float c, float sn)
        {
            camYaw = snap ? s.yaw : camYaw + (s.yaw - camYaw) * Ease(dt, 2.2f);
            float ca = Mathf.Cos(camYaw), sa = Mathf.Sin(camYaw), cd = 6.7f + s.v * .13f; bool pull = s.mode == Mode.Pull; var h = s.HookPoint;
            Vector3 w1 = new Vector3(s.x + sa * cd, 3.05f + by * .4f, s.z + ca * cd), l1 = new Vector3(s.x - sa * 3.2f, -.35f, s.z - ca * 3.2f);
            Vector3 dir = new Vector3(s.bobDir.x, 0, s.bobDir.z), hp = new Vector3(h.x, 0, h.z), w2 = hp + dir * (pull ? 3.6f : 2.35f), l2 = hp - dir * .25f;
            w2.y = pull ? 1.7f : 1.18f; l2.y = .10f;
            float q = close * close * (3 - 2 * close), w = Mathf.Sin(Mathf.PI * q);
            camPos = Vector3.Lerp(w1, w2, q); camLook = Vector3.Lerp(l1, l2, q);
            camPos.y += 2.2f * w; camPos.x -= ca * w; camPos.z += sa * w;
            if (q > .6f) camPos.y = Mathf.Max(camPos.y, Waves.Height(camPos.x, camPos.z, t, amp) + .85f);
            if (s.shake > 0) { float j = s.shake * .10f; camPos.x += Mathf.Sin(t * 47) * j; camPos.y += Mathf.Sin(t * 61) * j; }
            Vector3 up = U(camPos.x, camPos.y, camPos.z), ul = U(camLook.x, camLook.y, camLook.z);
            cam.transform.position = up; cam.transform.rotation = Quaternion.LookRotation(ul - up, Vector3.up); cam.fieldOfView = 56 - 14 * q; Shader.SetGlobalFloat("_HClose", q);
            sky.position = up; sea.position = new Vector3(up.x, 0, up.z); islands.position = U(s.x * .985f, 0, s.z * .985f);
        }

        void DrawFish()
        {
            bool on = s.mode == Mode.Caught && s.current != null;
            if (on && (fishModel != s.current.n || fishLate && Web.Has("fish" + fishModel.ToString("00"))))
            {
                if (fish != null) Destroy(fish.gameObject);
                fishModel = s.current.n; fishLate = !Web.Has("fish" + fishModel.ToString("00")); fish = Models.Make("fish" + fishModel.ToString("00"), transform).transform;
                // 개복치처럼 키가 큰 것은 줄이고 조금 올려서 주인공을 가리지 않게 한다
                var mf = fish.GetComponent<MeshFilter>(); float tall = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.size.y : 1, size = Mathf.Min(.64f, 1.2f / Mathf.Max(.1f, tall)); fish.localScale = Vector3.one * size; fishUp = size < .64f ? .08f : 0;
            }
            if (fish == null) return;
            fish.gameObject.SetActive(on);
            if (!on) return;
            float k = Mathf.Min(1, s.tm * 1.6f);
            fish.position = cam.transform.TransformPoint(new Vector3(-.06f, .92f + fishUp - .5f * (1 - k), 3.4f));
            fish.rotation = cam.transform.rotation * RotXYZ(0, .30f + Mathf.Sin(s.tm * .8f) * .12f, 0) * RotXYZ(0, 0, .10f);
        }

        void DrawRain(float t)
        {
            bool on = s.storm > .03f;
            if (rain.gameObject.activeSelf != on) rain.gameObject.SetActive(on);
            if (!on) return;
            rainMat.SetColor(IdColor, new Color(.77f, .82f, .85f, s.storm * .42f)); Vector3 c = cam.transform.position;
            for (int i = 0; i < RainMax; i++)
            {
                var q = rainSeed[i]; float y = Mathf.Repeat(q.y - t * 13, 12) - 5;
                rainV[i * 2] = new Vector3(c.x + q.x, c.y + y, c.z + q.z); rainV[i * 2 + 1] = new Vector3(c.x + q.x + .12f, c.y + y + .42f, c.z + q.z);
            }
            rainMesh.vertices = rainV;
        }

        // ---------- 모양 ----------
        static Mesh Finish(Mesh m, Vector3[] v, Vector2[] uv, int[] ix)
        {
            m.vertices = v; if (uv != null) m.uv = uv; m.triangles = ix; m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); return m;
        }

        static Mesh SeaMesh()
        {
            const int R = 190, A = 170; var v = new Vector3[(R + 1) * A]; var ix = new int[R * A * 6]; int n = 0;
            for (int i = 0; i <= R; i++)
            {
                float r = i < 1 ? 0 : .25f * i + Mathf.Pow(i / (float)R, 5) * 2500;
                for (int j = 0; j < A; j++) { float a = j / (float)A * Mathf.PI * 2; v[i * A + j] = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); }
            }
            for (int i = 0; i < R; i++) for (int j = 0; j < A; j++)
            {
                int a = i * A + j, b = i * A + (j + 1) % A; ix[n++] = a; ix[n++] = b; ix[n++] = a + A; ix[n++] = b; ix[n++] = b + A; ix[n++] = a + A;
            }
            return Finish(new Mesh { name = "바다" }, v, null, ix);
        }

        static Mesh SphereMesh(float r, int nu, int nv)
        {
            var v = new Vector3[(nu + 1) * (nv + 1)]; var ix = new int[nu * nv * 6]; int n = 0;
            for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++)
            {
                float a = i / (float)nu * Mathf.PI * 2, b = j / (float)nv * Mathf.PI; v[j * (nu + 1) + i] = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b)) * r;
            }
            for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int a = j * (nu + 1) + i, b = a + nu + 1; ix[n++] = a; ix[n++] = b; ix[n++] = a + 1; ix[n++] = b; ix[n++] = b + 1; ix[n++] = a + 1; }
            return Finish(new Mesh { name = "하늘" }, v, null, ix);
        }

        static Mesh DiscMesh(float r, int n)
        {
            var v = new Vector3[n + 2]; var uv = new Vector2[n + 2]; var ix = new int[n * 3]; uv[0] = Vector2.one * .5f;
            for (int i = 0; i <= n; i++) { float a = i / (float)n * Mathf.PI * 2; v[i + 1] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0); uv[i + 1] = new Vector2(Mathf.Cos(a) * .5f + .5f, Mathf.Sin(a) * .5f + .5f); }
            for (int i = 0; i < n; i++) { ix[i * 3] = 0; ix[i * 3 + 1] = i + 1; ix[i * 3 + 2] = i + 2; }
            return Finish(new Mesh { name = "물막" }, v, uv, ix);
        }

        static Mesh BeamMesh(int n)
        {
            var v = new Vector3[(n + 1) * 2]; var uv = new Vector2[v.Length]; var ix = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, a = u * Mathf.PI * 2; for (int k = 0; k < 2; k++) { v[i * 2 + k] = new Vector3(Mathf.Cos(a), k, Mathf.Sin(a)); uv[i * 2 + k] = new Vector2(u, k); }
                if (i < n) { int o = i * 6, q = i * 2; ix[o] = q; ix[o + 1] = q + 1; ix[o + 2] = q + 2; ix[o + 3] = q + 1; ix[o + 4] = q + 3; ix[o + 5] = q + 2; }
            }
            return Finish(new Mesh { name = "빛기둥" }, v, uv, ix);
        }

        static Mesh QuadMesh(int n)
        {
            var m = new Mesh { name = "물방울" }; m.MarkDynamic(); var uv = new Vector2[n * 4]; var ix = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                int k = i * 4, o = i * 6; uv[k + 1] = new Vector2(1, 0); uv[k + 2] = new Vector2(1, 1); uv[k + 3] = new Vector2(0, 1);
                ix[o] = k; ix[o + 1] = k + 1; ix[o + 2] = k + 2; ix[o + 3] = k; ix[o + 4] = k + 2; ix[o + 5] = k + 3;
            }
            return Finish(m, new Vector3[n * 4], uv, ix);
        }
    }
}
