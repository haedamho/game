// 포글에 올릴 웹용 만들기. pogl.bat이 부른다. 모델, 그림, 소리는 넣지 않고 코드와 셰이더, 글꼴만 만든다.
#if UNITY_WEBGL
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Haedamho.EditorTools
{
    public static class WebBuild
    {
        const string Out = "Out", Report = "web.txt", Done = "web-done.txt";
        public static void Make()
        {
            var say = new System.Text.StringBuilder(); bool ok = false;
            try
            {
                Phone.Clear("Check/" + Report, "Check/" + Done); if (Directory.Exists(Out)) Directory.Delete(Out, true); Phone.Settings();
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; PlayerSettings.WebGL.decompressionFallback = false; PlayerSettings.WebGL.nameFilesAsHashes = false; PlayerSettings.WebGL.dataCaching = false;
                PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.threadsSupport = false; PlayerSettings.WebGL.template = "APPLICATION:Minimal"; PlayerSettings.runInBackground = false;
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium); PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
                Quiet(); Fast(say); ok = Phone.Build(BuildTarget.WebGL, Out, BuildOptions.None, say);
                if (ok) { foreach (var f in Directory.GetFiles(Out, "*", SearchOption.AllDirectories)) say.AppendLine(f.Replace('\\', '/') + " " + new FileInfo(f).Length); File.WriteAllText("Check/" + Done, Phone.Version + "\r\n"); }
            }
            catch (System.Exception e) { ok = false; say.AppendLine("오류 " + e); }
            Phone.End("Check/" + Report, say, ok);
        }
        // 포글에서는 소리를 포글이 내므로 Unity의 소리 장치는 끈다. 이 설정은 따로 베낀 Build/web에서만 바뀐다
        static void Quiet() { var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset"); if (all == null || all.Length == 0) return; var so = new SerializedObject(all[0]); var p = so.FindProperty("m_DisableAudio"); if (p == null) return; p.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); }
        // 실행 속도 위주로 만든다. Unity 판마다 자리가 달라서 이름으로 찾고, 없으면 기본값으로 간다
        static void Fast(System.Text.StringBuilder say)
        {
            try
            {
                foreach (var a in System.AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = a.GetType("UnityEditor.WebGL.UserBuildSettings"); var p = t == null ? null : t.GetProperty("codeOptimization"); if (p == null) continue;
                    p.SetValue(null, System.Enum.Parse(p.PropertyType, "RuntimeSpeed"), null); say.AppendLine("실행 속도 위주로 만들어요"); return;
                }
                say.AppendLine("속도 설정을 찾지 못해서 기본값으로 만들어요");
            }
            catch (System.Exception e) { say.AppendLine("속도 설정을 건너뛰었어요: " + e.Message); }
        }
    }
}
#endif
