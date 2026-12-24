using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Core
{
    // Entry point of the game: the logo of the studio, then the camp.
    public class BootLoader : MonoBehaviour
    {
        void Start()
        {
            StudioIntro.Play(() =>
            {
                Dustline.UI.LoadingScreen.Load(SceneNames.Base);
                Dustline.Audio.StartSting.Play();
            });
        }
    }
}
