using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Core
{
    // Entry point of the game: the logo of the studio, then the camp.
    public class BootLoader : MonoBehaviour
    {
        // Before any sound: once the limiter ran on the audio thread, the clean-up of the memory holds that thread for good.
        void Awake()
        {
            Dustline.Audio.AudioOutput.Direct = true;
#if UNITY_EDITOR
            // the editor keeps the thread of the last play mode
            AudioSettings.Reset(AudioSettings.GetConfiguration());
#endif
        }

        void Start()
        {
            StudioIntro.Play(() =>
            {
                // asking for the state loads the save file
                if (Dustline.Save.GameSession.Current != null && Dustline.Save.GameSession.UpdateRequired)
                {
                    Dustline.UI.UpdateScreen.Show();
                    return;
                }
                Dustline.UI.LoadingScreen.Load(SceneNames.Base);
                Dustline.Audio.StartSting.Play();
            });
        }
    }
}
