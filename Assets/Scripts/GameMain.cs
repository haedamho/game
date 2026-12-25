// 해담호 첫 시험판: 1낚시터 바다에서 배를 몰고, 낚고, 돌아온다.
using Haedamho.Sim;
using UnityEngine;

namespace Haedamho
{
    public class GameMain : MonoBehaviour
    {
        static GameMain me;
        // 자동 점검에서만 쓴다
        public static GameMain Me { get { return me; } }
        public SeaSim Sim { get { return sim; } }
        public SeaView View { get { return view; } }
        public bool bot; public float botX; public float Fps { get { return fps; } }

        SeaSim sim;
        SeaView view;
        Hud hud;
        bool auto, picked, keyHeld;
        float fps = 60, slow, still;

        // 어느 장면에서 재생을 눌러도 게임이 시작된다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (me == null) new GameObject("해담호").AddComponent<GameMain>(); }

        void Awake()
        {
            if (me != null && me != this) { Destroy(gameObject); return; }
            me = this;
            Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0; Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Shader.SetGlobalFloat("_HExposure", 1);

            foreach (var c in Camera.allCameras) c.gameObject.SetActive(false);
            var cg = new GameObject("카메라"); cg.transform.SetParent(transform, false); var cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.7f, .78f, .85f); cam.nearClipPlane = .1f; cam.farClipPlane = 4000; cam.fieldOfView = 56; cam.allowHDR = false;

            sim = new SeaSim(System.Environment.TickCount); sim.Begin(SeaOptions.For(1, 1, 1, 100));
            view = new GameObject("바다 장면").AddComponent<SeaView>(); view.transform.SetParent(transform, false); view.cam = cam;
            picked = PlayerPrefs.HasKey("low"); view.Low = PlayerPrefs.GetInt("low", 0) == 1; view.Build(sim);

            hud = new GameObject("화면").AddComponent<Hud>(); hud.transform.SetParent(transform, false); hud.Build(sim);
            hud.press = delegate { sim.Press(); }; hud.release = delegate { sim.Release(); }; hud.home = delegate { sim.ToggleReturn(); }; hud.enter = delegate { sim.Enter(); };
            hud.next = delegate { sim.Next(); }; hud.auto = delegate { auto = !auto; };
            hud.quality = delegate { picked = true; view.Low = !view.Low; PlayerPrefs.SetInt("low", view.Low ? 1 : 0); PlayerPrefs.Save(); };
            
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(AutoCheck.Key, false)) gameObject.AddComponent<AutoCheck>();
#endif
            hud.restart = delegate { auto = false; sim.Begin(SeaOptions.For(1, 1, 1, 100)); view.Snap(); };
        }

        void Update()
        {
            float raw = Time.unscaledDeltaTime, dt = Mathf.Min(.05f, raw);
            float kx = 0; bool key = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            kx = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1 : 0);
            key = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
#endif
            if (key && !keyHeld) { if (sim.mode == Mode.Caught && sim.tm > .5f) sim.Next(); else sim.Press(); }
            if (!key && keyHeld) sim.Release();
            keyHeld = key;

            sim.inX = bot ? botX : kx != 0 ? kx : hud.stick.value; sim.inAuto = auto;
            // 느린 기기에서도 규칙은 같은 간격으로 움직인다
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / (1 / 60f) - .01f)); for (int i = 0; i < n; i++) sim.Step(dt / n);
            view.Draw(dt);

            if (raw > 0) fps += (1 / raw - fps) * .05f;
            // 화질을 직접 고르지 않았고 오래 느리면 가벼운 화질로 바꾼다
            still += raw; slow = fps < 40 && still > 3 ? slow + raw : 0;
            if (!bot && !picked && !view.Low && slow > 3) view.Low = true;
            hud.Refresh(auto, fps, view.Low);
        }

        void OnApplicationPause(bool p) { if (p && sim != null) sim.Release(); }
    }
}
