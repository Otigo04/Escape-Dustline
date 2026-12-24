using Dustline.Audio;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.EditorTools
{
    // Takes the audio listeners out of the scenes, for builds and for play mode. The AudioService has the only one. A second
    // one took over for a frame whenever a map came up, and the sound went past the limiter: a pop.
    sealed class OneListener : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (AudioListener listener in root.GetComponentsInChildren<AudioListener>(true))
                    if (listener.GetComponent<AudioOutput>() == null)
                        Object.DestroyImmediate(listener);
        }
    }
}
