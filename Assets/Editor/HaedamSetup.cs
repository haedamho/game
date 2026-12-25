// 프로젝트를 처음 열면 한 번만 필요한 설정을 한다. 메뉴: 해담호
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Haedamho.EditorTools
{
    [InitializeOnLoad]
    public static class HaedamSetup
    {
        const string ScenePath = "Assets/Scenes/Sea.unity", UrpPath = "Assets/Settings/HaedamURP.asset", FlagPath = "Check/run.flag";

        static HaedamSetup() { EditorApplication.delayCall += delegate { if (EditorApplication.isPlayingOrWillChangePlaymode) return; if (!File.Exists(ScenePath) && !Setup()) return; if (File.Exists(FlagPath)) { File.Delete(FlagPath); RunCheck(); } }; }

        [MenuItem("해담호/처음 설정 다시 하기")]
        static void SetupMenu() { Setup(); }

        // Unity를 다시 여는 중이면 false
        static bool Setup()
        {
            Directory.CreateDirectory("Assets/Scenes"); Directory.CreateDirectory("Assets/Settings"); AssetDatabase.Refresh();
            PlayerSettings.companyName = "오상플레이"; PlayerSettings.productName = "해담호"; PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ohsang.play.haedamho");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.ohsang.play.haedamho");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            try { SetupUrp(); }
            catch (System.Exception e) { Debug.LogWarning("해담호: URP 자동 설정을 건너뛰었어요. 게임은 기본 방식으로도 돌아가요. " + e.Message); }

            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("해담호").AddComponent<GameMain>();
            EditorSceneManager.SaveScene(sc, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            bool again = UseLegacyInput();
            AssetDatabase.SaveAssets();
            if (again) { Debug.Log("해담호: 입력 방식을 바꿔서 Unity를 한 번 다시 열어요."); EditorApplication.OpenProject(Directory.GetCurrentDirectory()); return false; }
            Debug.Log("해담호: 처음 설정을 마쳤어요. 재생 버튼을 누르면 시작해요.");
            return true;
        }

        // 터치와 키보드를 기본 입력 방식으로 받는다. 바꿨으면 true
        static bool UseLegacyInput()
        {
            var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (all == null || all.Length == 0) return false;
            var so = new SerializedObject(all[0]); var p = so.FindProperty("activeInputHandler");
            if (p == null || p.intValue != 1) return false;
            p.intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); return true;
        }

        static void SetupUrp()
        {
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath);
            if (a == null)
            {
                a = UniversalRenderPipelineAsset.Create(); AssetDatabase.CreateAsset(a, UrpPath);
                a.LoadBuiltinRendererData();
            }
            a.msaaSampleCount = 4; a.supportsHDR = false; a.supportsCameraDepthTexture = false; a.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(a);
            GraphicsSettings.defaultRenderPipeline = a;
        }

        // 게임을 스스로 진행하면서 화면, 오류, 속도를 Check 폴더에 저장한다
        [MenuItem("해담호/저장 지우고 처음부터 하기")]
        static void ClearSave()
        {
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("해담호", "먼저 재생을 멈춰 주세요.", "확인"); return; }
            if (!EditorUtility.DisplayDialog("해담호", "이 PC의 게임 저장을 지우고 튜토리얼부터 다시 할까요?", "지우기", "취소")) return;
            foreach (var n in new[] { "save.json", "save.json.old", "save.json.new" }) { string p = System.IO.Path.Combine(Application.persistentDataPath, n); if (System.IO.File.Exists(p)) System.IO.File.Delete(p); }
            Debug.Log("해담호: 저장을 지웠어요. 재생하면 튜토리얼부터 시작해요.");
        }

        // PC에서 재생할 때도 사용 기록을 보낸다(리포트 사이트에서 "PC 시험"으로 따로 보인다). 평소에는 꺼 둔다
        const string PcStat = "해담호/PC에서도 사용 기록 보내기";
        [MenuItem(PcStat)]
        static void PcStats() { PlayerPrefs.SetInt(Stats.PcKey, 1 - PlayerPrefs.GetInt(Stats.PcKey, 0)); PlayerPrefs.Save(); }
        [MenuItem(PcStat, true)]
        static bool PcStatsMark() { Menu.SetChecked(PcStat, PlayerPrefs.GetInt(Stats.PcKey, 0) == 1); return !EditorApplication.isPlaying; }

        [MenuItem("해담호/자동 점검")]
        public static void RunCheck()
        {
            Directory.CreateDirectory("Check");
            EditorSceneManager.OpenScene(ScenePath);
            PlayModeWindow.SetCustomRenderingResolution(780, 1688, "해담호 점검");
            SessionState.SetBool(AutoCheck.Key, true);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("해담호/안드로이드 시험용 APK 만들기")]
        public static void BuildApk()
        {
            if (!File.Exists(ScenePath)) Setup();
            Directory.CreateDirectory("Build"); EditorUserBuildSettings.buildAppBundle = false;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = "Build/haedamho.apk", target = BuildTarget.Android, options = BuildOptions.None });
            if (r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorUtility.RevealInFinder("Build/haedamho.apk");
            else Debug.LogError("해담호: APK를 만들지 못했어요. 위쪽의 빨간 오류를 확인하세요.");
        }
    }
}
