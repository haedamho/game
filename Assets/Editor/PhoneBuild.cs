// 휴대폰용으로 만들 때 필요한 것을 붙인다: 안드로이드는 구글 로그인과 광고 도구, 아이폰은 애플 로그인 권한.
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
#endif

namespace Haedamho.EditorTools
{
#if UNITY_ANDROID
    public class AndroidParts : UnityEditor.Android.IPostGenerateGradleAndroidProject
    {
        const string Mark = "// 해담호 도구", TestApp = "ca-app-pub-3940256099942544~3347511713", TestAd = "ca-app-pub-3940256099942544/5224354917", Ns = "http://schemas.android.com/apk/res/android";
        public int callbackOrder { get { return 10; } }
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string f = Path.Combine(path, "build.gradle"), t = File.ReadAllText(f);
            if (!t.Contains(Mark)) { t += "\n" + Mark + "\ndependencies {\n"; foreach (var l in File.ReadAllLines("Assets/Editor/android-libs.txt")) if (l.Trim() != "") t += "    implementation '" + l.Trim() + "'\n"; File.WriteAllText(f, t + "}\n"); }
            string p = Path.Combine(path, "..", "gradle.properties"), g = File.Exists(p) ? File.ReadAllText(p) : "";
            if (!g.Contains("android.useAndroidX")) File.WriteAllText(p, g + "\nandroid.useAndroidX=true\n");
            // 게임이 이름으로 부르는 코드라 줄이기에서 빠지지 않게 한다
            string k = Path.Combine(path, "proguard-unity.txt"); if (File.Exists(k) && !File.ReadAllText(k).Contains("com.ohsang.play.haedamho")) File.AppendAllText(k, "\n-keep class com.ohsang.play.haedamho.** { *; }\n-keep class com.google.android.libraries.identity.googleid.** { *; }\n-keep class androidx.credentials.playservices.** { *; }\n");
            // 광고 ID 자리에는 구글 시험용 값을 넣는다. 스토어용은 서명할 때 같은 길이의 진짜 값으로 바꾼다
            string mf = Path.Combine(path, "src", "main", "AndroidManifest.xml"); var x = new System.Xml.XmlDocument(); x.Load(mf); var app = (System.Xml.XmlElement)x.SelectSingleNode("/manifest/application");
            Meta(x, app, "com.google.android.gms.ads.APPLICATION_ID", TestApp); Meta(x, app, "com.ohsang.play.haedamho.REWARD_AD", TestAd); x.Save(mf);
        }
        static void Meta(System.Xml.XmlDocument x, System.Xml.XmlElement app, string key, string value)
        {
            System.Xml.XmlElement m = null; foreach (System.Xml.XmlNode n in app.ChildNodes) { var e = n as System.Xml.XmlElement; if (e != null && e.GetAttribute("name", Ns) == key) m = e; }
            if (m == null) { m = x.CreateElement("meta-data"); m.SetAttribute("name", Ns, key); app.AppendChild(m); }
            m.SetAttribute("value", Ns, value);
        }
    }

    /// build.bat은 시험용 APK(Make), store.bat은 스토어용 AAB(Store)를 만들고 결과를 Check/build.txt에 적는다.
    /// AAB는 여기서 서명하지 않는다. 업로드 키는 GitHub Secrets에만 있고, 비공개 server 저장소의 "스토어용 서명"이 서명한다
    public static class AndroidApk
    {
        const string Version = "0.1.0"; static string Apk = "Build/haedamho.apk";
        public static void Make() { Run(false); }
        public static void Store() { Apk = "Build/haedamho.aab"; Run(true); }
        static void Run(bool store)
        {
            var say = new System.Text.StringBuilder(); bool ok = false; Directory.CreateDirectory("Check"); Directory.CreateDirectory("Build"); foreach (var f in new[] { "Check/sha1.txt", "Check/store.txt" }) if (File.Exists(f)) File.Delete(f); if (File.Exists(Apk)) File.Delete(Apk);
            try
            {
                if (!HaedamSetup.Ready()) throw new System.Exception("처음 설정을 다시 해야 해요. check.bat을 한 번 실행한 다음 다시 해 주세요.");
                Settings(say, store); var o = new BuildPlayerOptions { scenes = new[] { HaedamSetup.Scene }, locationPathName = Apk, target = BuildTarget.Android, options = BuildOptions.CompressWithLz4 };
                var r = BuildPipeline.BuildPlayer(o); ok = r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
                say.AppendLine("결과 " + r.summary.result + ", 걸린 시간 " + r.summary.totalTime + ", 오류 " + r.summary.totalErrors + ", 경고 " + r.summary.totalWarnings);
                foreach (var s in r.steps) foreach (var m in s.messages) if (m.type == LogType.Error || m.type == LogType.Exception) say.AppendLine("[" + s.name + "] " + m.content);
                if (ok) say.AppendLine("크기 " + new FileInfo(Apk).Length / 1048576 + "MB");
                if (ok && store) { string v = Version + " (" + PlayerSettings.Android.bundleVersionCode + ")"; say.AppendLine("버전 " + v); File.WriteAllText("Check/store.txt", v + "\r\n"); }
                else if (ok) { string sha = Sha1(); say.AppendLine("서명 SHA-1 " + sha); File.WriteAllText("Check/sha1.txt", "SHA-1  " + sha + "\r\n"); }
            }
            catch (System.Exception e) { say.AppendLine("오류 " + e); }
            File.WriteAllText("Check/build.txt", say.ToString()); if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static void Settings(System.Text.StringBuilder say, bool store)
        {
            PlayerSettings.companyName = "오상플레이"; PlayerSettings.productName = "해담호"; PlayerSettings.bundleVersion = Version;
            // 스토어는 같은 번호를 두 번 받지 않는다. 만든 날짜와 시각(연월일시)으로 늘 커지게 한다
            PlayerSettings.Android.bundleVersionCode = store ? int.Parse(System.DateTime.UtcNow.AddHours(9).ToString("yyMMddHH")) : 1;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ohsang.play.haedamho"); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.forceInternetPermission = true; PlayerSettings.Android.useCustomKeystore = false; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            EditorUserBuildSettings.buildAppBundle = store; PlayerSettings.SplashScreen.show = false;
            try
            {
                var icon = Pic("icon"); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive; var all = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind); foreach (var i in all) i.SetTextures(Pic("back"), Pic("front")); PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, all);
            }
            catch (System.Exception e) { say.AppendLine("아이콘을 넣지 못했어요: " + e.Message); }
        }
        static Texture2D Pic(string n) { return AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/" + n + ".png"); }

        // 구글 로그인에 등록할 값. 만들어진 APK의 서명에서 읽는다
        static string Sha1()
        {
            try
            {
                string tools = Path.Combine(UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath, "build-tools"), jar = ""; foreach (var d in Directory.GetDirectories(tools)) { string j = Path.Combine(d, "lib", "apksigner.jar"); if (File.Exists(j)) jar = j; }
                string java = Path.Combine(UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath, "bin", Application.platform == RuntimePlatform.WindowsEditor ? "java.exe" : "java");
                var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(java, "-jar \"" + jar + "\" verify --print-certs \"" + Path.GetFullPath(Apk) + "\"") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true });
                string t = p.StandardOutput.ReadToEnd(); p.WaitForExit(); var m = System.Text.RegularExpressions.Regex.Match(t, "SHA-1 digest: ([0-9a-fA-F]{40})"); if (!m.Success) return "?";
                string h = m.Groups[1].Value.ToUpperInvariant(), o = ""; for (int i = 0; i < 40; i += 2) o += (i > 0 ? ":" : "") + h.Substring(i, 2); return o;
            }
            catch (System.Exception e) { return "? " + e.Message; }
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
