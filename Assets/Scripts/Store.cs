// 저장: 기기 안의 파일 하나. 임시 파일에 다 쓴 뒤 바꿔치기해서, 쓰다가 꺼져도 예전 저장이 남는다.
using System;
using System.IO;
using System.Text;
using Haedamho.Sim;
using UnityEngine;

namespace Haedamho
{
    public static class Store
    {
        /// 참이면 파일을 읽지도 쓰지도 않는다(자동 점검)
        public static bool Off;
        static string Path0 { get { return Path.Combine(Application.persistentDataPath, "save.json"); } }

        public static SaveData Load()
        {
            if (Off) return new SaveData(); if (Web.On) return Parse(Web.LoadSave()) ?? new SaveData();
            foreach (var p in new[] { Path0, Path0 + ".old" })
            {
                try { if (!File.Exists(p)) continue; var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(p, Encoding.UTF8)); if (d != null && d.version > 0) { Clean(d); return d; } }
                catch (Exception e) { Debug.LogWarning("해담호: 저장을 읽지 못했어요. " + e.Message); try { File.Copy(p, p + ".bad", true); } catch (Exception) { } }
            }
            return new SaveData();
        }

        /// 서버에서 받은 글을 저장으로. 읽을 수 없으면 null
        public static SaveData Parse(string json)
        {
            try { var d = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<SaveData>(json); if (d == null || d.version <= 0) return null; Clean(d); return d; } catch (Exception) { return null; }
        }
        /// 서버 기록으로 바꾸기 전에 이 휴대폰의 기록을 따로 남긴다
        public static void KeepOld(SaveData d) { if (Off) return; try { File.WriteAllText(Path0 + ".before", JsonUtility.ToJson(d), Encoding.UTF8); } catch (Exception e) { Debug.LogWarning("해담호: 예전 기록을 남기지 못했어요. " + e.Message); } }

        // 없는 어종 번호 때문에 멈추지 않게
        static void Clean(SaveData d)
        {
            int n = Species.All.Length; Predicate<Fish> bad = f => f == null || f.n < 0 || f.n >= n || float.IsNaN(f.l) || f.l < 0;
            if (d.bag != null) d.bag.RemoveAll(bad); if (d.tanks != null) foreach (var t in d.tanks) { if (t.f == null) t.f = new System.Collections.Generic.List<Fish>(); t.f.RemoveAll(bad); }
        }

        public static void Save(SaveData d)
        {
            if (Off) return; if (Web.On) { Web.Save(JsonUtility.ToJson(d)); return; }
            try { string p = Path0, tmp = p + ".new"; File.WriteAllText(tmp, JsonUtility.ToJson(d), Encoding.UTF8); if (File.Exists(p)) { File.Copy(p, p + ".old", true); File.Delete(p); } File.Move(tmp, p); }
            catch (Exception e) { Debug.LogWarning("해담호: 저장하지 못했어요. " + e.Message); }
        }
    }
}
