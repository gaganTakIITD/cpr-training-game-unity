using UnityEngine;

namespace CPRGame
{
    [DefaultExecutionOrder(-1000)]
    public class CPRGameBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBuildOnPlay()
        {
            if (CPRSceneFactory.SceneIsComplete)
                return;

            CPRSceneFactory.BuildComplete();
        }
    }
}
