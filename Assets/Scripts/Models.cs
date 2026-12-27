// 예시 화면에서 뽑은 모델(.bytes)을 읽는다. 파일은 비공개 assets 저장소에 있다.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Haedamho
{
    public static class Models
    {
        static readonly Dictionary<string, KeyValuePair<Mesh, Material[]>> cache = new Dictionary<string, KeyValuePair<Mesh, Material[]>>();
        static Shader shader;

        public static GameObject Make(string name, Transform parent, bool flat = false, bool keep = false)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            if (!cache.ContainsKey(name) && !Web.Has(name)) { Web.Want(name); var w = go.AddComponent<LateModel>(); w.model = name; w.flat = flat; return go; } // 웹: 받는 중이면 나중에 입힌다
            Dress(go, name, flat, keep); return go;
        }

        public static void Dress(GameObject go, string name, bool flat, bool keep)
        {
            KeyValuePair<Mesh, Material[]> m;
            if (!cache.TryGetValue(name, out m) || m.Key == null) cache[name] = m = Load(name, flat, keep);
            if (m.Key == null) return;
            go.AddComponent<MeshFilter>().sharedMesh = m.Key;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = m.Value;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // 웹에서는 모델과 그림이 게임 파일 밖에 있다
        static byte[] Raw(string name) { if (Web.On) return Web.Bytes(name); var t = Resources.Load<TextAsset>("HM/" + name); return t == null ? null : t.bytes; }
        static readonly Dictionary<string, Texture2D> texs = new Dictionary<string, Texture2D>();
        public static Texture2D Tex(string name)
        {
            if (!Web.On) return Resources.Load<Texture2D>("HM/" + name); Texture2D t; if (texs.TryGetValue(name, out t) && t != null) return t; var b = Web.Bytes(name); if (b == null) return null;
            t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = name }; t.LoadImage(b, true); return texs[name] = t;
        }

        static KeyValuePair<Mesh, Material[]> Load(string name, bool flat, bool keep)
        {
            byte[] b = Raw(name);
            if (b == null)
            {
                Debug.LogError("모델이 없어요: " + name + " (Assets/Art 폴더에 assets 저장소가 있는지 확인하세요)");
                return default(KeyValuePair<Mesh, Material[]>);
            }
            if (shader == null) shader = Resources.Load<Shader>("Shaders/HaedamModel");
            bool two = b[3] == (byte)'2'; int o = 4, parts = BitConverter.ToInt32(b, o); o += 4;
            var P = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var M = new List<Vector4>(); var C = new List<Color32>();
            var tris = new List<int[]>(); var mats = new List<Material>();
            for (int k = 0; k < parts; k++)
            {
                int tl = b[o++]; string tex = Encoding.UTF8.GetString(b, o, tl); o += tl;
                bool cut = b[o++] != 0; int nv = BitConverter.ToInt32(b, o), ni = BitConverter.ToInt32(b, o + 4); o += 8;
                Vector3 lo = V3(b, o), sz = V3(b, o + 12) / 65535f; o += 24;
                int first = P.Count;
                for (int i = 0; i < nv; i++, o += 6)
                    P.Add(new Vector3(lo.x + BitConverter.ToUInt16(b, o) * sz.x, lo.y + BitConverter.ToUInt16(b, o + 2) * sz.y, lo.z + BitConverter.ToUInt16(b, o + 4) * sz.z));
                for (int i = 0; i < nv; i++, o += 3) N.Add(new Vector3((sbyte)b[o] / 127f, (sbyte)b[o + 1] / 127f, (sbyte)b[o + 2] / 127f));
                for (int i = 0; i < nv; i++, o += 8) U.Add(new Vector2(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4)));
                for (int i = 0; i < nv; i++, o += 4) C.Add(new Color32(b[o], b[o + 1], b[o + 2], b[o + 3]));
                if (two) for (int i = 0; i < nv; i++, o += 4) M.Add(new Vector4(b[o] / 255f, b[o + 1] / 255f, b[o + 2] / 255f, b[o + 3] / 255f));
                else for (int i = 0; i < nv; i++, o += 2) M.Add(new Vector4(b[o] / 255f, b[o + 1] / 255f, 1, 0));
                var ix = new int[ni]; bool wide = nv > 65535;
                for (int i = 0; i < ni; i++, o += wide ? 4 : 2) ix[i] = first + (wide ? BitConverter.ToInt32(b, o) : BitConverter.ToUInt16(b, o));
                tris.Add(ix);
                var mt = new Material(shader) { name = name + k };
                if (tl > 0) mt.SetTexture("_MainTex", Tex(tex));
                mt.SetFloat("_Cut", cut ? 1 : 0);
                mt.SetFloat("_Flat", flat ? 1 : 0);
                mats.Add(mt);
            }
            var mesh = new Mesh { name = name };
            if (P.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(P); mesh.SetNormals(N); mesh.SetUVs(0, U); mesh.SetUVs(1, M); mesh.SetColors(C);
            mesh.subMeshCount = tris.Count;
            for (int i = 0; i < tris.Count; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateBounds();
            if (!keep) mesh.UploadMeshData(true);
            return new KeyValuePair<Mesh, Material[]>(mesh, mats.ToArray());
        }

        /// 사람의 자세들. 점 순서는 모델과 같다.
        public static bool Poses(string name, out Vector3[][] P, out Vector3[][] N)
        {
            P = N = null; var b = Raw(name + "_pose"); if (b == null) return false; int k = BitConverter.ToInt32(b, 4), nv = BitConverter.ToInt32(b, 8), o = 12; Vector3 lo = V3(b, o), sz = V3(b, o + 12) / 65535f; o += 24; P = new Vector3[k][]; N = new Vector3[k][];
            for (int q = 0; q < k; q++)
            {
                var p = P[q] = new Vector3[nv]; var n = N[q] = new Vector3[nv];
                for (int i = 0; i < nv; i++, o += 6) p[i] = new Vector3(lo.x + BitConverter.ToUInt16(b, o) * sz.x, lo.y + BitConverter.ToUInt16(b, o + 2) * sz.y, lo.z + BitConverter.ToUInt16(b, o + 4) * sz.z);
                for (int i = 0; i < nv; i++, o += 3) n[i] = new Vector3((sbyte)b[o] / 127f, (sbyte)b[o + 1] / 127f, (sbyte)b[o + 2] / 127f);
            }
            return true;
        }

        static Vector3 V3(byte[] b, int o)
        {
            return new Vector3(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4), BitConverter.ToSingle(b, o + 8));
        }
    }
}
