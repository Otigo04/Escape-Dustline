using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Core
{
    // Entry point of the game. Later: save game loading, services, splash screen.
    public class BootLoader : MonoBehaviour
    {
        void Start()
        {
            SceneManager.LoadScene(SceneNames.Base);
        }
    }
}
