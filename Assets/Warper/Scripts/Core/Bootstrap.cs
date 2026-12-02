using UnityEngine;
using Warper.Audio;
using Warper.Guide;
using Warper.UI;
using Warper.VR;
using Warper.World;

namespace Warper.Core
{
    /// <summary>
    /// Entry point. The Main scene only contains this component; everything else is built at runtime.
    /// If a scene without it is played, it creates itself.
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        static bool started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (started || FindFirstObjectByType<Bootstrap>() != null) return;
            new GameObject("Warper Bootstrap").AddComponent<Bootstrap>();
        }

        void Awake()
        {
            if (started) { Destroy(gameObject); return; }
            started = true;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 90;
            QualitySettings.vSyncCount = 0;

            Journal.Load();
            Net.BackendClient.Init();
            Sky.Init();
            AudioHub.Create(transform);
            Rig.Create();
            AIGuide.Create();
            InfoCard.Create();
            Hud.Create();
            TemporalAnchor.Create();
            Director.Create();
        }

        void OnDestroy() { if (started && GetComponent<Bootstrap>() == this) started = false; }
    }
}
