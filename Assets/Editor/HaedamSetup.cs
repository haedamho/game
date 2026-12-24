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
        const string ScenePath = "Assets/Scenes/Sea.unity", UrpPath = "Assets/Settings/HaedamURP.asset";

        static HaedamSetup() { EditorApplication.delayCall += delegate { if (!File.Exists(ScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode) Setup(); }; }

        [MenuItem("해담호/처음 설정 다시 하기")]
        public static void Setup()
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
            if (again) { Debug.Log("해담호: 입력 방식을 바꿔서 Unity를 한 번 다시 열어요."); EditorApplication.OpenProject(Directory.GetCurrentDirectory()); return; }
            Debug.Log("해담호: 처음 설정을 마쳤어요. 재생 버튼을 누르면 시작해요.");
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
