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
    /// 두 스토어가 같이 쓰는 설정과, GitHub로 보낼 꾸러미 만들기
    public static class Phone
    {
        public const string Id = "com.ohsang.play.haedamho", Version = "1.0.0"; const int Piece = 40 << 20;
        /// 스토어에 보일 번호는 server 저장소가 1, 2, 3 순서로 매긴다(아이폰 1.0.0만 이 번호를 그대로 쓴다). 여기서는 연월일시와 10분 자리(261228004 = 12월 28일 00시 40분대)로 만들고, 10분 안에 또 만들면 지난 번호보다 1 크게 한다
        public static string Number()
        {
            var t = System.DateTime.UtcNow.AddHours(9); int n = int.Parse(t.ToString("yyMMddHH")) * 10 + t.Minute / 10, old; const string f = "Build/number.txt";
            if (File.Exists(f) && int.TryParse(File.ReadAllText(f).Trim(), out old) && old >= n) n = old + 1;
            Directory.CreateDirectory("Build"); File.WriteAllText(f, n.ToString()); return n.ToString();
        }
        public static Texture2D Pic(string n) { return AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/" + n + ".png"); }
        public static void Settings()
        {
            PlayerSettings.companyName = "오상플레이"; PlayerSettings.productName = "해담호"; PlayerSettings.bundleVersion = Version; PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait; PlayerSettings.SplashScreen.show = false; PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Pic("icon") }, IconKind.Any);
        }
        /// 만든 결과를 글로 남긴다. 성공이면 true
        public static bool Build(BuildTarget target, string path, BuildOptions options, System.Text.StringBuilder say)
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { HaedamSetup.Scene }, locationPathName = path, target = target, options = options });
            say.AppendLine("결과 " + r.summary.result + ", 걸린 시간 " + r.summary.totalTime + ", 오류 " + r.summary.totalErrors + ", 경고 " + r.summary.totalWarnings);
            foreach (var s in r.steps) foreach (var m in s.messages) if (m.type == LogType.Error || m.type == LogType.Exception) say.AppendLine("[" + s.name + "] " + m.content);
            return r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
        }
        /// 파일 하나를 40MB씩 나눠 Build/send/<이름>에 담는다. store.bat이 이 폴더를 비공개 server 저장소의 inbox-<이름> 가지로 올리면 GitHub가 서명해서 스토어로 보낸다
        public static void Pack(string name, string file, string version)
        {
            string dir = "Build/send/" + name; if (Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir)) File.Delete(f); Directory.CreateDirectory(dir + "/.github/workflows");
            using (var s = File.OpenRead(file)) { var b = new byte[Piece]; int n, i = 0; while ((n = Fill(s, b)) > 0) using (var o = File.Create(dir + "/part." + (i++).ToString("000"))) o.Write(b, 0, n); }
            string sum; using (var s = File.OpenRead(file)) using (var h = System.Security.Cryptography.SHA256.Create()) sum = System.BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
            File.WriteAllText(dir + "/sum.txt", sum + "\n"); File.WriteAllText(dir + "/version.txt", version + "\n"); File.Copy("Assets/Editor/store-go.txt", dir + "/.github/workflows/go.yml", true);
        }
        static int Fill(Stream s, byte[] b) { int n = 0, k; while (n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0) n += k; return n; }
        /// 폴더를 zip 하나로 묶는다. 맥에서 풀리게 경로는 / 로 적는다
        public static void Zip(string folder, string file)
        {
            if (File.Exists(file)) File.Delete(file); string root = Path.GetFullPath(folder).TrimEnd('/', '\\') + "/";
            using (var o = File.Create(file)) using (var z = new System.IO.Compression.ZipArchive(o, System.IO.Compression.ZipArchiveMode.Create))
                foreach (var f in Directory.GetFiles(root, "*", SearchOption.AllDirectories)) using (var e = z.CreateEntry(Path.GetFullPath(f).Substring(root.Length).Replace('\\', '/'), System.IO.Compression.CompressionLevel.Fastest).Open()) using (var s = File.OpenRead(f)) s.CopyTo(e);
        }
        public static void Clear(params string[] files) { Directory.CreateDirectory("Check"); Directory.CreateDirectory("Build"); foreach (var f in files) if (File.Exists(f)) File.Delete(f); if (!HaedamSetup.Ready()) throw new System.Exception("처음 설정을 다시 해야 해요. check.bat을 한 번 실행한 다음 다시 해 주세요."); }
        public static void End(string report, System.Text.StringBuilder say, bool ok) { File.WriteAllText(report, say.ToString()); if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1); }
    }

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
            Meta(x, app, "com.google.android.gms.ads.APPLICATION_ID", TestApp); Meta(x, app, "com.ohsang.play.haedamho.REWARD_AD", TestAd);
            // 진동을 쓰려면 매니페스트에 적어야 한다. 사람에게 묻는 창은 뜨지 않는다
            const string Vib = "android.permission.VIBRATE"; bool has = false; foreach (System.Xml.XmlElement e in x.GetElementsByTagName("uses-permission")) has |= e.GetAttribute("name", Ns) == Vib;
            if (!has) { var e = x.CreateElement("uses-permission"); e.SetAttribute("name", Ns, Vib); x.DocumentElement.InsertBefore(e, app); }
            x.Save(mf);
        }
        static void Meta(System.Xml.XmlDocument x, System.Xml.XmlElement app, string key, string value)
        {
            System.Xml.XmlElement m = null; foreach (System.Xml.XmlNode n in app.ChildNodes) { var e = n as System.Xml.XmlElement; if (e != null && e.GetAttribute("name", Ns) == key) m = e; }
            if (m == null) { m = x.CreateElement("meta-data"); m.SetAttribute("name", Ns, key); app.AppendChild(m); }
            m.SetAttribute("value", Ns, value);
        }
    }

    /// build.bat은 휴대폰에 바로 까는 APK(Make), store.bat은 Play에 올릴 AAB(Store)를 만든다.
    /// AAB는 여기서 서명하지 않는다. 업로드 키는 GitHub Secrets에만 있고, 비공개 server 저장소의 "스토어로 보내기"가 서명한다
    public static class AndroidApk
    {
        static string Apk = "Build/haedamho.apk";
        public static void Make() { Run(false); }
        public static void Store() { Apk = "Build/haedamho.aab"; Run(true); }
        static void Run(bool store)
        {
            var say = new System.Text.StringBuilder(); bool ok = false;
            try
            {
                Phone.Clear("Check/sha1.txt", "Check/store-android.txt", Apk); string v = "1"; Settings(say, store, 1);
                ok = Phone.Build(BuildTarget.Android, Apk, BuildOptions.CompressWithLz4, say); if (ok) say.AppendLine("크기 " + new FileInfo(Apk).Length / 1048576 + "MB");
                if (ok && store) { v = Phone.Version; say.AppendLine("버전 " + v + " (버전 코드는 보낼 때 1, 2, 3 순서로 매겨요)"); Phone.Pack("android", Apk, v); File.WriteAllText("Check/store-android.txt", v + "\r\n"); }
                else if (ok) { string sha = Sha1(); say.AppendLine("서명 SHA-1 " + sha); File.WriteAllText("Check/sha1.txt", "SHA-1  " + sha + "\r\n"); }
            }
            catch (System.Exception e) { ok = false; say.AppendLine("오류 " + e); }
            Phone.End("Check/build.txt", say, ok);
        }

        static void Settings(System.Text.StringBuilder say, bool store, int number)
        {
            Phone.Settings(); PlayerSettings.Android.bundleVersionCode = number;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Phone.Id); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.forceInternetPermission = true; PlayerSettings.Android.useCustomKeystore = false; EditorUserBuildSettings.buildAppBundle = store;
            try { var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive; var all = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind); foreach (var i in all) i.SetTextures(Phone.Pic("back"), Phone.Pic("front")); PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, all); }
            catch (System.Exception e) { say.AppendLine("아이콘을 넣지 못했어요: " + e.Message); }
        }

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
    /// store.bat이 부른다: 아이폰용 Xcode 프로젝트를 만들어 묶는다. 앱으로 만들고 서명하는 일은 GitHub의 맥에서 한다
    public static class IosXcode
    {
        const string Dir = "Build/ios", Pack = "Build/ios.zip";
        public static void Store()
        {
            var say = new System.Text.StringBuilder(); bool ok = false;
            try
            {
                Phone.Clear("Check/store-ios.txt", Pack); if (Directory.Exists(Dir)) Directory.Delete(Dir, true); string n = Phone.Number(), v = Phone.Version + " (" + n + ")"; Phone.Settings();
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, Phone.Id); PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP); PlayerSettings.iOS.buildNumber = n;
                PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly; PlayerSettings.iOS.targetOSVersionString = "15.0"; PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK; PlayerSettings.iOS.appleEnableAutomaticSigning = true;
                ok = Phone.Build(BuildTarget.iOS, Dir, BuildOptions.None, say);
                if (ok) { Phone.Zip(Dir, Pack); say.AppendLine("버전 " + v + ", 묶음 " + new FileInfo(Pack).Length / 1048576 + "MB"); Phone.Pack("ios", Pack, v); File.Delete(Pack); File.WriteAllText("Check/store-ios.txt", v + "\r\n"); }
            }
            catch (System.Exception e) { ok = false; say.AppendLine("오류 " + e); }
            Phone.End("Check/build-ios.txt", say, ok);
        }
    }
    public static class AppleLogin
    {
        [PostProcessBuild(100)]
        public static void After(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return; string f = PBXProject.GetPBXProjectPath(path); var p = new PBXProject(); p.ReadFromFile(f);
            p.AddFrameworkToProject(p.GetUnityFrameworkTargetGuid(), "AuthenticationServices.framework", false); p.AddFrameworkToProject(p.GetUnityFrameworkTargetGuid(), "CoreHaptics.framework", false); string main = p.GetUnityMainTargetGuid(); p.WriteToFile(f);
            var c = new ProjectCapabilityManager(f, "haedamho.entitlements", null, main); c.AddSignInWithApple(); c.WriteToFile();
            // 암호 수출 질문을 건너뛴다(보통의 https만 쓴다)
            string i = Path.Combine(path, "Info.plist"); var d = new PlistDocument(); d.ReadFromFile(i); d.root.SetBoolean("ITSAppUsesNonExemptEncryption", false); d.root.SetString("CFBundleDevelopmentRegion", "ko"); d.WriteToFile(i);
        }
    }
#endif
}
