// 마을 장면: 건물, 사람, 카메라, 강화 연출, 수족관. 좌표는 규칙 좌표(앞이 -z)를 쓰고 그릴 때 뒤집는다.
using System;
using System.Collections.Generic;
using Haedamho.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Haedamho
{
    /// 자세 몇 개 사이를 이어 움직이는 사람
    public class Npc
    {
        public Transform t;
        public string role;
        readonly Mesh mesh, toolMesh;
        Vector3[][] P, N, TP, TN;
        Vector3[] p, n, tp, tn; float look;
        readonly GameObject tool;
        readonly float yaw;
        int pose; float until, rate = 8; bool moving;

        public Npc(string role, Transform parent, Vector3 pos, float yaw, float sun, float lamp, bool withTool)
        {
            this.role = role; this.yaw = yaw; var go = Models.Make("npc_" + role, parent, false, true); t = go.transform; t.localPosition = pos; t.localRotation = Quaternion.Euler(0, -yaw * Mathf.Rad2Deg, 0);
            Light(go, sun, lamp); var f = go.GetComponent<MeshFilter>(); if (f == null) return; mesh = f.sharedMesh;
            if (withTool) { tool = Models.Make("npc_" + role + "_tool", t, false, true); Light(tool, sun, lamp); var tf = tool.GetComponent<MeshFilter>(); if (tf != null) toolMesh = tf.sharedMesh; tool.SetActive(false); }
            Bind();
        }
        /// 자세를 읽어 붙인다. 웹에서는 게임이 켜진 뒤에 받으므로 다 받으면 그때 붙인다
        void Bind()
        {
            if (!Models.Poses("npc_" + role, out P, out N)) return; p = (Vector3[])P[0].Clone(); n = (Vector3[])N[0].Clone(); mesh.MarkDynamic(); mesh.bounds = new Bounds(new Vector3(0, 1, 0), new Vector3(3, 4, 3));
            if (toolMesh != null && Models.Poses("npc_" + role + "_tool", out TP, out TN)) { tp = (Vector3[])TP[0].Clone(); tn = (Vector3[])TN[0].Clone(); toolMesh.bounds = mesh.bounds; }
        }

        // 가게 안 사람은 등불이 가까워 얼굴이 하얗게 날아가므로 햇빛과 등불을 줄여 받는다
        public static void Light(GameObject g, float sun, float lamp) { var r = g.GetComponent<Renderer>(); if (r != null) foreach (var m in r.sharedMaterials) { m.SetFloat("_SunK", sun); m.SetFloat("_LampK", lamp); } }

        // 0 가만히 1 인사 2 들기 3 내려치기 4 기쁨 5 아쉬움
        public void Do(int k, float sec, float speed = 8) { if (P == null || k >= P.Length) return; pose = k; until = sec; rate = speed; moving = true; }
        public void Tool(bool on) { if (tool != null && tool.activeSelf != on) tool.SetActive(on); }

        public void Tick(float dt, float time)
        {
            if (until > 0) { until -= dt; if (until <= 0) { pose = 0; rate = 5; moving = true; } }
            t.localRotation = Quaternion.Euler(0, -yaw * Mathf.Rad2Deg + Mathf.Sin(time * .7f + yaw * 5) * 1.6f, Mathf.Sin(time * .9f + yaw * 3) * .35f);
            if (Web.On && P == null && mesh != null) { look -= dt; if (look <= 0) { look = .5f; Bind(); } }
            if (p == null || !moving) return;
            float k = 1 - Mathf.Exp(-dt * rate), far = Blend(p, n, P[pose], N[pose], k); mesh.vertices = p; mesh.normals = n;
            if (tp != null) { Blend(tp, tn, TP[pose], TN[pose], k); toolMesh.vertices = tp; toolMesh.normals = tn; }
            if (far < 1e-6f) moving = false;
        }
        static float Blend(Vector3[] a, Vector3[] b, Vector3[] A, Vector3[] B, float k)
        {
            float far = 0; for (int i = 0; i < a.Length; i++) { float x = A[i].x - a[i].x, y = A[i].y - a[i].y, z = A[i].z - a[i].z, d = x * x + y * y + z * z; if (d > far) far = d; a[i].x += x * k; a[i].y += y * k; a[i].z += z * k; b[i].x += (B[i].x - b[i].x) * k; b[i].y += (B[i].y - b[i].y) * k; b[i].z += (B[i].z - b[i].z) * k; }
            return far;
        }
        public Vector3 Head { get { return t.TransformPoint(new Vector3(0, 1.72f, 0)); } }
    }

    public class TownView : MonoBehaviour
    {
        struct Cam { public Vector3 p, l; public float fov, up; public Cam(float a, float b, float c, float d, float e, float f, float fov, float up) { p = new Vector3(a, b, c); l = new Vector3(d, e, f); this.fov = fov; this.up = up; } }
        static readonly Dictionary<string, Cam> Cams = new Dictionary<string, Cam>
        {
            { "town", new Cam(0, 9.4f, 24.5f, 0, 4.1f, -5, 54, 40) }, { "shop", new Cam(-2.35f, 2.95f, 1.35f, -3.33f, 2.33f, -2.6f, 50, 180) }, { "smith", new Cam(2.45f, 2.95f, .15f, 3.72f, 2.02f, -4.7f, 52, 152) },
            { "forge", new Cam(2.80f, 2.75f, -.95f, 3.98f, 2.30f, -4.7f, 50, 150) }, { "dock", new Cam(-.62f, 2.62f, 12.15f, .62f, 2.02f, 8.35f, 50, 150) }, { "pier", new Cam(-1.35f, 2.75f, 12.6f, .95f, 1.62f, 6.6f, 50, 162) }
        };
        public static readonly string[] Places = { "shop", "smith", "pier", "aqua" };

        public Camera cam;
        public string place = "town";
        public float open = 1;               // 창이 올라와 있으면 1
        public bool pressed; public string pressedPlace = "";

        Transform root, tank, deep, moor;
        readonly Dictionary<string, Transform> bld = new Dictionary<string, Transform>();
        readonly Dictionary<string, Bounds> box = new Dictionary<string, Bounds>();
        readonly Dictionary<string, float> glow = new Dictionary<string, float>();
        readonly Dictionary<string, Npc> npc = new Dictionary<string, Npc>();
        readonly List<Npc> all = new List<Npc>();
        Mesh[] gulls;
        readonly List<Transform> fires = new List<Transform>(), smokes = new List<Transform>(), birds = new List<Transform>(), swim = new List<Transform>(), bubbles = new List<Transform>();
        readonly List<Fish> swimFish = new List<Fish>();
        readonly List<Material> smokeM = new List<Material>();
        readonly Vector4[] lampP = new Vector4[4], lampC = new Vector4[4];
        static readonly float[,] Fire = { { 2.89f, 2.05f, -6.55f, .23f, .69f }, { 2.85f, 2.05f, -6.53f, .23f, .35f }, { 2.92f, 2.05f, -6.61f, .25f, .49f }, { 2.95f, 2.05f, -6.44f, .26f, .30f }, { 2.71f, 2.05f, -6.62f, .24f, .39f }, { 3.12f, 2.05f, -6.58f, .19f, .30f }, { 2.76f, 2.05f, -6.37f, .16f, .4f }, { 3.22f, 2.05f, -6.35f, .15f, .26f } };

        Vector3 cp, cl; float cf, up, time, shake;
        // 수족관 보기
        float ty = .35f, tpi = .08f, tr = 4.7f, tv, idle, tankOpen = 1; public bool grab;

        // 강화 연출
        class Hammer { public float t; public bool boat; public Forge r; public Action done; }
        Hammer fo; Vector3 anvil; GameObject workRod, workHot, workHull; float heat, flash;
        struct Spark { public Vector3 p, v; public float life, max, size; }
        readonly List<Spark> sparks = new List<Spark>(); Mesh sparkMesh; Material sparkMat; Transform sparkT; const int SparkMax = 160; readonly Vector3[] sparkV = new Vector3[SparkMax * 4];

        static Vector3 U(float x, float y, float z) { return new Vector3(x, y, -z); }
        static Vector3 U(Vector3 v) { return new Vector3(v.x, v.y, -v.z); }
        static float Ease(float dt, float k) { return 1 - Mathf.Exp(-dt * k); }
        static Quaternion RotXYZ(float x, float y, float z) { return Quaternion.AngleAxis(-x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward); }

        public void Build()
        {
            root = new GameObject("마을").transform; root.SetParent(transform, false);
            Baked(Models.Make("town", root));
            AddBld("shop", -3.75f, 1.05f, -4.6f, .24f); AddBld("smith", 3.85f, 1.05f, -5, -.28f); AddBld("aqua", .2f, 3.45f, -14.3f, 0); AddBld("pier", 0, 0, 0, 0);
            // 강화할 때 두드리는 것: 모루 위 낚싯대(달궈진 부분은 따로), 작업대에 걸친 배 이름판
            workRod = Models.Make("work_rod", bld["smith"]); Baked(workRod); Npc.Light(workRod, .3f, .6f); workHot = Models.Make("work_hot", bld["smith"]); Npc.Light(workHot, 0, .3f); workHot.SetActive(false); workHull = Models.Make("work_hull", bld["pier"]); Baked(workHull);
            moor = Models.Make("boat", root).transform;
            AddNpc("vm", -1.25f, 1.05f, -2.4f, .9f, 1, false); AddNpc("vf", -.62f, 1.05f, -2.15f, -1, 1, false); AddNpc("shop", -2.8571f, 1.39f, -2.7183f, .24f, .25f, false, .36f); AddNpc("smith", 4.2789f, 1.09f, -5.1888f, -.28f, .28f, false, .40f); AddNpc("aqua", 2.4f, 3.45f, -10.95f, 0, 1, false); AddNpc("pier", .52f, .97f, 8.35f, -.16f, 1, true);

            var quad = Quad(); for (int i = 0; i < Fire.GetLength(0); i++) { var m = Fx(5); m.SetFloat("_K", i * .37f); var q = Obj("불꽃", quad, m, root); q.position = U(Fire[i, 0], Fire[i, 1], Fire[i, 2]); fires.Add(q); }
            for (int i = 0; i < 8; i++) { var m = Fx(4); smokeM.Add(m); smokes.Add(Obj("연기", quad, m, root)); }
            gulls = Gulls(); for (int i = 0; gulls != null && i < 6; i++) birds.Add(Models.Make("bird", root).transform);
            sparkMesh = Quads(SparkMax); sparkMat = Fx(6); sparkMat.SetColor("_Color", new Color(1, .62f, .2f)); sparkT = Obj("불똥", sparkMesh, sparkMat, root);

            Lamp(0, -3.58f, 3.3f, -3.92f, 6.5f, 0xffc27a, 20, 1.6f); Lamp(1, -3.1f, 3.2f, -1.72f, 3.6f, 0xffd7a6, 7.5f, 1.5f); Lamp(2, 2.99f, 2.4f, -5.61f, 7, 0xff8a3c, 26, 1.5f); Lamp(3, 4.11f, 3.2f, -3.36f, 6, 0xffd9ac, 13, 1.5f);
            root.gameObject.SetActive(false);
        }

        void Baked(GameObject g) { var r = g.GetComponent<Renderer>(); if (r != null) foreach (var m in r.sharedMaterials) m.SetFloat("_Baked", 1); }
        void AddBld(string k, float x, float y, float z, float yaw)
        {
            var g = Models.Make("b_" + k, root); Baked(g); g.transform.position = U(x, y, z); g.transform.rotation = Quaternion.Euler(0, -yaw * Mathf.Rad2Deg, 0); bld[k] = g.transform; glow[k] = 0;
            var r = g.GetComponent<Renderer>(); box[k] = r != null ? r.bounds : new Bounds(g.transform.position, Vector3.one * 3);
        }
        void AddNpc(string k, float x, float y, float z, float yaw, float sun, bool tool, float lamp = 1) { var n = new Npc(k, root, U(x, y, z), yaw, sun, lamp, tool); npc[k] = n; all.Add(n); }
        void Lamp(int i, float x, float y, float z, float dist, int hex, float power, float decay)
        {
            lampP[i] = new Vector4(x, y, z, dist); lampC[i] = new Vector4(Lin((hex >> 16) & 255) * power, Lin((hex >> 8) & 255) * power, Lin(hex & 255) * power, decay);
        }
        static float Lin(int v) { float c = v / 255f; return c <= .04045f ? c / 12.92f : Mathf.Pow((c + .055f) / 1.055f, 2.4f); }

        // ---------- 어디를 보는지 ----------
        public void Go(string where, bool snap)
        {
            bool tankOn = where == "aqua"; if (tankOn && tank == null) BuildTank();
            if (tankOn && place != "aqua") { ty = .35f; tpi = .08f; tr = 4.7f; tv = 0; }
            if (place == "aqua" && !tankOn) snap = true;
            place = where; root.gameObject.SetActive(!tankOn); if (tank != null) tank.gameObject.SetActive(tankOn); Shader.SetGlobalFloat("_HUnder", tankOn ? 1 : 0); Shader.SetGlobalFloat("_HLampOn", tankOn ? 0 : 1);
            if (tankOn) return; if (snap) { var c = Cams[where]; cp = c.p; cl = c.l; cf = c.fov; up = c.up; }
            Shader.SetGlobalVectorArray("_HLampP", lampP); Shader.SetGlobalVectorArray("_HLampC", lampC);
        }
        /// 거의 다 왔는지. 튜토리얼 표시는 카메라가 완전히 멈추기 전에 띄운다
        public bool AlmostThere { get { return place == "aqua" || (cp - Cams[View].p).magnitude < 1.6f; } }
        public bool Settled { get { if (place == "aqua") return true; var c = Cams[View]; return (cp - c.p).magnitude < .15f; } }
        string View { get { return fo != null && fo.t < 2.85f + 3.1f ? (fo.boat ? "dock" : "forge") : place; } }
        public bool Forging { get { return fo != null; } }

        public void Leave() { root.gameObject.SetActive(false); if (tank != null) tank.gameObject.SetActive(false); Shader.SetGlobalFloat("_HLampOn", 0); Shader.SetGlobalFloat("_HUnder", 0); cam.ResetProjectionMatrix(); }

        public void Say(int pose, float sec) { Npc n; if (npc.TryGetValue(place, out n)) n.Do(pose, sec); }
        public Vector3 HeadOnScreen() { Npc n; return npc.TryGetValue(place, out n) ? cam.WorldToScreenPoint(n.Head) : Vector3.zero; }

        /// 건물이 화면에서 차지하는 칸
        public Rect ScreenBox(string k)
        {
            var b = box[k]; float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f; Vector3 e = b.extents, c = b.center;
            for (int i = 0; i < 8; i++) { var p = cam.WorldToScreenPoint(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z)); if (p.z < .1f) continue; x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        // ---------- 매 프레임 ----------
        public void Draw(float dt, float t)
        {
            time = t; if (place == "aqua") { DrawTank(dt); return; }
            var c = Cams[View]; float e = Ease(dt, fo != null ? 6 : 3.6f); cp = Vector3.Lerp(cp, c.p, e); cl = Vector3.Lerp(cl, c.l, e); cf += (c.fov - cf) * e;
            float o = fo != null ? 0 : open, wantUp = place == "town" ? c.up : 24 + (c.up - 24) * o; up += (wantUp - up) * Ease(dt, 9);
            var p = cp; p.x += Mathf.Sin(t * .35f) * .012f; if (shake > 0) { shake -= dt; p.y += Mathf.Sin(t * 95) * shake * .07f; p.x += Mathf.Sin(t * 71) * shake * .05f; }
            // 좁은 화면에서도 마을 양옆이 잘리지 않게
            float fov = cf, asp = cam.aspect; if (place == "town" && asp < .462f) fov = Mathf.Atan(Mathf.Tan(cf * .5f * Mathf.Deg2Rad) * .462f / asp) * 2 * Mathf.Rad2Deg;
            Look(p, cl, fov, up);

            foreach (var k in Places)
            {
                bool on = pressed && pressedPlace == k; float g = glow[k]; g += ((on ? 1 : 0) - g) * Ease(dt, on ? 22 : 10); if (Mathf.Abs(g - glow[k]) > 1e-4f || g > .001f) { glow[k] = g; bld[k].localScale = Vector3.one * (1 - .035f * g * (k == "pier" ? .4f : 1)); var r = bld[k].GetComponent<Renderer>(); if (r != null) foreach (var m in r.sharedMaterials) m.SetFloat("_Glow", .28f * g); }
            }
            float h = Waves.Height(2.15f, 6.6f, t, .42f); moor.position = U(2.15f, .05f + h, 6.6f); moor.rotation = RotXYZ(.02f * Mathf.Sin(t * .8f), 0, .03f * Mathf.Sin(t * 1.1f));
            foreach (var n in all) n.Tick(dt, t);

            Vector3 cw = cam.transform.position;
            for (int i = 0; i < fires.Count; i++) { float q = .8f + .25f * Mathf.Sin(t * (7 + i * .9f) + i * 2) + .12f * Mathf.Sin(t * 17 + i); var f = fires[i]; f.localScale = new Vector3(Fire[i, 3] * 1.5f, Fire[i, 4] * q * 1.25f, 1); f.position = U(Fire[i, 0], Fire[i, 1] + f.localScale.y * .5f - .05f, Fire[i, 2]); Face(f, cw, true); }
            for (int i = 0; i < smokes.Count; i++) { float u = Mathf.Repeat(t * .16f + i / 8f, 1); var s = smokes[i]; s.position = U(5.15f + u * 1.3f + Mathf.Sin(t + i) * .1f, 7 + u * 3.4f, -5.9f); s.localScale = Vector3.one * (.5f + u * 2); smokeM[i].SetFloat("_K", (1 - u) * .45f); Face(s, cw, false); }
            // 갈매기: 몇 번 날갯짓하고 잠깐 날개를 편 채 미끄러진다
            for (int i = 0; i < birds.Count; i++)
            {
                float a = t * .22f + i * 1.7f, R = 7 + i * 2.2f, beat = 2 * Mathf.PI * (3 + i % 3) / 6, ph = Mathf.PI + 6 * Mathf.Min(Mathf.Repeat(t + i * 1.3f, beat + 1.6f + i * .4f), beat); var b = birds[i];
                b.position = U(Mathf.Cos(a) * R, 10 + i * .9f + Mathf.Sin(t * .7f + i), -8 + Mathf.Sin(a) * R * .6f);
                Vector3 go = U(-Mathf.Sin(a), 0, Mathf.Cos(a) * .6f), mid = U(-Mathf.Cos(a), 0, -Mathf.Sin(a)); b.rotation = Quaternion.LookRotation(-go, Vector3.up + mid * .28f);
                b.GetComponent<MeshFilter>().sharedMesh = gulls[(int)(ph / (2 * Mathf.PI) * gulls.Length) % gulls.Length];
            }
            lampC[2].x = Lin(255) * 26 * (1 + .18f * Mathf.Sin(t * 11) * .5f); Shader.SetGlobalVectorArray("_HLampC", lampC);
            StepForge(dt); DrawSparks(dt);
        }

        static void Show(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }
        static void Face(Transform q, Vector3 c, bool upright) { var d = q.position - c; if (upright) d.y = 0; if (d.sqrMagnitude > 1e-4f) q.rotation = Quaternion.LookRotation(d, Vector3.up); }

        // 화면 그림을 위로 밀어 올려서, 아래 창에 가려지지 않게 한다
        void Look(Vector3 p, Vector3 l, float fov, float shift)
        {
            Vector3 a = U(p), b = U(l); cam.transform.position = a; cam.transform.rotation = Quaternion.LookRotation(b - a, Vector3.up); cam.fieldOfView = fov; cam.ResetProjectionMatrix();
            var m = cam.projectionMatrix; m[1, 2] -= 2 * shift / 844f; cam.projectionMatrix = m;
        }

        // ---------- 강화 ----------
        static readonly float[] Blow = { .95f, 1.60f, 2.25f }; const float End = 2.85f;
        public void StartForge(bool boat, Forge r, Action done) { fo = new Hammer { boat = boat, r = r, done = done }; anvil = boat ? U(.40f, 1.98f, 9.08f) : U(4.05f, 2.12f, -4.42f); npc[boat ? "pier" : "smith"].Tool(true); if (!boat) heat = 1; }

        static void Glow(GameObject g, float k) { var r = g.GetComponent<Renderer>(); if (r != null) foreach (var m in r.sharedMaterials) m.SetFloat("_Glow", k); }

        void StepForge(float dt)
        {
            // 칠 때마다 두드리는 물건이 번쩍이고, 달궈진 부분은 끝난 뒤 천천히 식는다
            if (heat > 0 || flash > 0)
            {
                if (fo == null || fo.t > End) heat = Mathf.Max(0, heat - dt * (fo != null && (fo.r == Forge.Fail || fo.r == Forge.Drop) ? 1.6f : .32f)); flash = Mathf.Max(0, flash - dt * 2.6f);
                Show(workHot, heat > .04f); Glow(workHot, heat * (2.2f + flash * 2)); Glow(workRod, flash * .5f); Glow(workHull, flash * .45f);
            }
            if (fo == null) return; var n = npc[fo.boat ? "pier" : "smith"]; float o = fo.t; fo.t += dt; float x = fo.t;
            for (int i = 0; i < 3; i++)
            {
                float b = Blow[i]; if (o < b - .42f && x >= b - .42f) n.Do(2, 1, 13); if (o < b - .10f && x >= b - .10f) n.Do(3, i == 2 ? .5f : 1, 34);
                if (o < b && x >= b) { shake = .16f; flash = 1; Sfx.Play(fo.boat ? "wood" : "hammer", .75f + i * .12f, .94f + i * .06f); Burst(14 + i * 6, 1.8f + i * .25f, 1.6f + i * .2f, .55f, .035f, new Color(1, .62f, .2f)); }
            }
            if (o < End && x >= End)
            {
                bool good = fo.r == Forge.Great || fo.r == Forge.Good; Sfx.Play(fo.r == Forge.Great ? "great" : good ? "good" : fo.r == Forge.Drop ? "drop" : "fail", .9f); Buzz.Play(fo.r == Forge.Great ? Feel.Great : good ? Feel.Good : fo.r == Forge.Drop ? Feel.Drop : Feel.Fail); n.Do(good ? 4 : 5, fo.r == Forge.Great ? 3 : 2.4f); n.Tool(false); if (good) flash = fo.r == Forge.Great ? 2.4f : 1.6f;
                if (fo.r == Forge.Great) Burst(60, 2.2f, 3.2f, 1.5f, .06f, new Color(1, .8f, .3f)); else if (good) Burst(34, 1.3f, 2.2f, 1.1f, .045f, new Color(1, .85f, .55f)); else Burst(6, .7f, .6f, .4f, .03f, new Color(.6f, .2f, .05f));
                if (fo.done != null) fo.done();
            }
            if (x > End + 3.1f) fo = null;
        }
        void Burst(int n, float v, float u, float life, float size, Color c)
        {
            for (int i = 0; i < n && sparks.Count < SparkMax; i++) { float a = UnityEngine.Random.value * 6.283f, r = (.35f + UnityEngine.Random.value * .65f) * v, l = life * (.6f + UnityEngine.Random.value * .6f); sparks.Add(new Spark { p = anvil, v = new Vector3(Mathf.Cos(a) * r, u * (.6f + UnityEngine.Random.value), Mathf.Sin(a) * r * .8f - .3f), life = l, max = l, size = size * (.6f + UnityEngine.Random.value * .8f) }); }
            sparkMat.SetColor("_Color", c);
        }
        void DrawSparks(float dt)
        {
            if (sparks.Count == 0) { if (sparkT.gameObject.activeSelf) sparkT.gameObject.SetActive(false); return; } if (!sparkT.gameObject.activeSelf) sparkT.gameObject.SetActive(true);
            Vector3 r = cam.transform.right, u = cam.transform.up;
            for (int i = sparks.Count - 1; i >= 0; i--) { var q = sparks[i]; q.v.y -= 4.9f * dt; q.p += q.v * dt; q.life -= dt; if (q.life <= 0) { sparks[i] = sparks[sparks.Count - 1]; sparks.RemoveAt(sparks.Count - 1); } else sparks[i] = q; }
            for (int i = 0; i < SparkMax; i++) { int k = i * 4; if (i < sparks.Count) { var q = sparks[i]; float s = q.size * Mathf.Clamp01(q.life / q.max * 1.5f); Vector3 a = r * s, b = u * s; sparkV[k] = q.p - a - b; sparkV[k + 1] = q.p + a - b; sparkV[k + 2] = q.p + a + b; sparkV[k + 3] = q.p - a + b; } else sparkV[k] = sparkV[k + 1] = sparkV[k + 2] = sparkV[k + 3] = Vector3.zero; }
            sparkMesh.vertices = sparkV;
        }

        // ---------- 수족관 ----------
        void BuildTank()
        {
            tank = new GameObject("수족관 안").transform; tank.SetParent(transform, false); Baked(Models.Make("tank", tank)); deep = Obj("깊은 물", Ball(12.5f), new Material(Resources.Load<Shader>("Shaders/HaedamDeep")), tank);
            var q = Quad(); var m = Fx(7); for (int i = 0; i < 30; i++) bubbles.Add(Obj("공기 방울", q, m, tank));
        }
        static float Floor(float x, float z) { return -1.75f + .10f * Mathf.Sin(x * 1.1f + z * .4f) + .09f * Mathf.Sin(z * 1.4f + x * .7f) + .14f * Mathf.Max(0, Mathf.Sqrt(x * x + z * z) - 3) * .5f; }

        public void SetTank(List<Fish> fs)
        {
            if (tank == null) BuildTank(); foreach (var q in swim) Destroy(q.gameObject); swim.Clear(); swimFish.Clear();
            foreach (var f in fs)
            {
                if (swim.Count >= 20) break; var q = Models.Make("fish" + f.n.ToString("00"), tank).transform; float s = Size(f); q.localScale = Vector3.one * (f.S.sit ? s * .55f : s * .82f); swim.Add(q); swimFish.Add(f);
            }
        }
        static float Size(Fish f) { return Mathf.Min(.95f, .26f + Mathf.Pow(f.l / 100, .55f) * .40f); }

        public void Turn(float dx, float dy) { ty -= dx * .0075f; tpi = Mathf.Clamp(tpi + dy * .005f, -.10f, .80f); tv = -dx * .0075f * 60 * .35f; idle = 0; }
        public void Zoom(float k) { tr = Mathf.Clamp(tr * k, 3, 5.1f); }

        void DrawTank(float dt)
        {
            float t = time; idle += dt; if (!grab) { ty += tv * dt; tv *= Mathf.Exp(-dt * 2.6f); } float y = ty + Mathf.Sin(t * .2f) * .03f, cp2 = Mathf.Cos(tpi); tankOpen += (open - tankOpen) * Ease(dt, 10);
            Look(new Vector3(Mathf.Sin(y) * cp2 * tr, -.05f + Mathf.Sin(tpi) * tr, Mathf.Cos(y) * cp2 * tr), new Vector3(0, -.28f - .05f * tankOpen, 0), 50, 20 + 112 * tankOpen); deep.position = Vector3.zero;
            for (int i = 0; i < swim.Count; i++)
            {
                var q = swim[i]; var f = swimFish[i]; float s = Size(f);
                if (f.S.sit) { float a = i * 2.4f + .4f, R = 1 + .5f * (i % 3), x = Mathf.Sin(a) * R, z = Mathf.Cos(a) * R; var mf = q.GetComponent<MeshFilter>(); float h = mf != null && mf.sharedMesh != null ? -mf.sharedMesh.bounds.min.y * q.localScale.y : 0; q.position = U(x, Floor(x, z) + h - .03f, z); q.rotation = RotXYZ(0, a, 0); continue; }
                if (f.n == 59) { float a = t * .08f + i * 2.4f, k = 1 + .05f * Mathf.Sin(t * 2.2f); q.position = U(Mathf.Sin(a) * 1.2f, .15f + .35f * Mathf.Sin(t * .35f + i), Mathf.Cos(a) * 1.2f); q.rotation = RotXYZ(.08f * Mathf.Sin(t * .6f), a, 0); q.localScale = new Vector3(s * .7f * k, s * .7f / k, s * .7f * k); continue; }
                float w = (.25f - .10f * s + .03f * (i % 3)) * (i % 4 == 3 ? -1 : 1), b = t * w + i * 2.4f, r = 1.15f + .42f * (i % 4) * (1 - .75f * Mathf.Clamp01((s - .4f) / .5f)), e = .72f + .2f * (i % 3), dx = Mathf.Cos(b) * r * w, dz = -Mathf.Sin(b) * r * e * w;
                q.position = U(Mathf.Sin(b) * r, -.72f + Mathf.Repeat(i * .618f, 1) * 1.75f + .10f * Mathf.Sin(t * .6f + i), Mathf.Cos(b) * r * e); q.rotation = RotXYZ(0, Mathf.Atan2(dz, -dx) + .09f * Mathf.Sin(t * 5 + i), .05f * Mathf.Sin(t * .7f + i));
            }
            Vector3 cw = cam.transform.position;
            for (int i = 0; i < bubbles.Count; i++) { float f = Mathf.Repeat(i * .371f, 1), u = Mathf.Repeat(t * (.10f + .05f * f) + f, 1); int g = i % 3; float x = g == 0 ? -1.6f : g == 1 ? 1.5f : .3f, z = g == 0 ? -.9f : g == 1 ? -1.4f : -2.2f; bubbles[i].position = U(x + Mathf.Sin(u * 14 + f * 9) * .06f + (f - .5f) * .3f, -1.6f + u * 5, z); bubbles[i].localScale = Vector3.one * (.035f + .05f * f); Face(bubbles[i], cw, false); }
        }

        // ---------- 모양 ----------
        static Material Fx(int kind) { var m = new Material(Resources.Load<Shader>("Shaders/HaedamFx")); m.SetFloat("_Kind", kind); return m; }
        static Transform Obj(string n, Mesh m, Material mt, Transform p)
        {
            var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mt; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return g.transform;
        }
        static Mesh Quad() { var m = new Mesh { name = "판" }; m.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) }; m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateBounds(); return m; }
        // 갈매기 날갯짓 한 바퀴를 미리 만들어 둔다. 점의 uv.x 가 조각 번호(0 몸, 1 2 왼 날개, 3 4 오른 날개)
        static Mesh[] Gulls()
        {
            var go = Models.Make("bird", null, false, true); var mf = go.GetComponent<MeshFilter>(); if (mf == null) { Destroy(go); return null; } var src = mf.sharedMesh; Vector3[] p = src.vertices, n = src.normals; var u = src.uv; var r = new Mesh[24];
            for (int f = 0; f < r.Length; f++)
            {
                float h = f * 2 * Mathf.PI / r.Length, a = 8 + 24 * Mathf.Sin(h), c = a - 10 - 16 * Mathf.Cos(h); var P = new Vector3[p.Length]; var N = new Vector3[p.Length];
                for (int i = 0; i < p.Length; i++)
                {
                    int k = Mathf.RoundToInt(u[i].x); if (k == 0) { P[i] = p[i]; N[i] = n[i]; continue; }
                    float s = k < 3 ? 1 : -1; bool tip = k == 2 || k == 4; Quaternion A = Quaternion.Euler(0, 0, a * s), B = tip ? Quaternion.Euler(0, 0, c * s) : A;
                    P[i] = new Vector3(.055f * s, .04f, -.05f) + (tip ? A * new Vector3(.25f * s, 0, 0) : Vector3.zero) + B * p[i]; N[i] = B * n[i];
                }
                var m = Instantiate(src); m.vertices = P; m.normals = N; m.RecalculateBounds(); m.UploadMeshData(true); r[f] = m;
            }
            Destroy(go); return r;
        }
        static Mesh Quads(int n) { var m = new Mesh { name = "불똥" }; m.MarkDynamic(); var uv = new Vector2[n * 4]; var ix = new int[n * 6]; for (int i = 0; i < n; i++) { int k = i * 4, o = i * 6; uv[k + 1] = new Vector2(1, 0); uv[k + 2] = new Vector2(1, 1); uv[k + 3] = new Vector2(0, 1); ix[o] = k; ix[o + 1] = k + 1; ix[o + 2] = k + 2; ix[o + 3] = k; ix[o + 4] = k + 2; ix[o + 5] = k + 3; } m.vertices = new Vector3[n * 4]; m.uv = uv; m.triangles = ix; m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f); return m; }
        static Mesh Ball(float r)
        {
            const int a = 32, b = 18; var v = new Vector3[(a + 1) * (b + 1)]; var ix = new int[a * b * 6]; int n = 0; for (int j = 0; j <= b; j++) for (int i = 0; i <= a; i++) { float p = i / (float)a * Mathf.PI * 2, q = j / (float)b * Mathf.PI; v[j * (a + 1) + i] = new Vector3(Mathf.Cos(p) * Mathf.Sin(q), Mathf.Cos(q), Mathf.Sin(p) * Mathf.Sin(q)) * r; }
            for (int j = 0; j < b; j++) for (int i = 0; i < a; i++) { int k = j * (a + 1) + i, l = k + a + 1; ix[n++] = k; ix[n++] = l; ix[n++] = k + 1; ix[n++] = l; ix[n++] = l + 1; ix[n++] = k + 1; } var m = new Mesh { name = "깊은 물" }; m.vertices = v; m.triangles = ix; m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f); return m;
        }
    }
}
