using Dustline.Save;
using UnityEngine;

namespace Dustline.Profile
{
    // Puts the player's settings to work: volume, frame rate and graphics quality.
    // Runs after the first scene loaded and again whenever the game state reports a change.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SettingsApplier
    {
        static GameState watched;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            Watch();
            SceneManagerHook();
        }

        static void SceneManagerHook() => UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Watch();

        // Follows the current game state (it is replaced when a new game starts or a save is loaded).
        static void Watch()
        {
            GameState state = GameSession.Current;
            if (state == null)
            {
                // no save loaded yet (a scene opened directly): pick by the device
                GraphicsApplier.Apply(GraphicsLevels.Auto);
                return;
            }

            if (watched != state)
            {
                if (watched != null)
                    watched.Changed -= OnChanged;
                watched = state;
                watched.Changed += OnChanged;
            }

            Apply(state.Settings);
        }

        static void OnChanged()
        {
            if (watched != null)
                Apply(watched.Settings);
        }

        public static void Apply(GameSettings settings)
        {
            if (settings == null)
                return;

            AudioListener.volume = Mathf.Clamp01(settings.masterVolume);
            Dustline.Audio.AudioService.SetSfxVolume(settings.sfxVolume);
            Dustline.Audio.MusicPlayer.SetVolume(settings.musicVolume);
            Application.targetFrameRate = settings.targetFps;

            // Graphics: Auto/Low/Medium/High on the platform's own quality level. (It used to switch quality levels, so
            // "High" on a phone loaded the PC pipeline asset.)
            GraphicsApplier.Apply(settings.graphics);
        }
    }
}
