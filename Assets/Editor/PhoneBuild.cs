// 휴대폰용으로 만들 때 로그인에 필요한 것을 붙인다: 안드로이드는 구글 로그인 도구, 아이폰은 애플 로그인 권한.
using System.IO;
using UnityEditor;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
#endif

namespace Haedamho.EditorTools
{
#if UNITY_ANDROID
    public class AndroidLogin : UnityEditor.Android.IPostGenerateGradleAndroidProject
    {
        const string Mark = "// 해담호 로그인";
        public int callbackOrder { get { return 10; } }
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string f = Path.Combine(path, "build.gradle"), t = File.ReadAllText(f);
            if (!t.Contains(Mark)) File.WriteAllText(f, t + "\n" + Mark + "\ndependencies {\n    implementation 'androidx.credentials:credentials:1.6.0'\n    implementation 'androidx.credentials:credentials-play-services-auth:1.6.0'\n    implementation 'com.google.android.libraries.identity.googleid:googleid:1.1.1'\n}\n");
            string p = Path.Combine(path, "..", "gradle.properties"), g = File.Exists(p) ? File.ReadAllText(p) : "";
            if (!g.Contains("android.useAndroidX")) File.WriteAllText(p, g + "\nandroid.useAndroidX=true\n");
            // 게임이 이름으로 부르는 코드라 줄이기에서 빠지지 않게 한다
            string k = Path.Combine(path, "proguard-unity.txt"); if (File.Exists(k) && !File.ReadAllText(k).Contains("com.ohsang.play.haedamho")) File.AppendAllText(k, "\n-keep class com.ohsang.play.haedamho.** { *; }\n-keep class com.google.android.libraries.identity.googleid.** { *; }\n-keep class androidx.credentials.playservices.** { *; }\n");
        }
    }
#endif
#if UNITY_IOS
    public static class AppleLogin
    {
        [PostProcessBuild(100)]
        public static void After(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return; string f = PBXProject.GetPBXProjectPath(path); var p = new PBXProject(); p.ReadFromFile(f);
            p.AddFrameworkToProject(p.GetUnityFrameworkTargetGuid(), "AuthenticationServices.framework", false); string main = p.GetUnityMainTargetGuid(); p.WriteToFile(f);
            var c = new ProjectCapabilityManager(f, "haedamho.entitlements", null, main); c.AddSignInWithApple(); c.WriteToFile();
        }
    }
#endif
}
