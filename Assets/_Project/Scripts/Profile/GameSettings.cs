using System;
using UnityEngine;

namespace Dustline.Profile
{
    // Player settings, saved with the game. Public fields so JsonUtility can store them.
    [Serializable]
    public class GameSettings
    {
        public float masterVolume = 1f;
        public float musicVolume = 0.7f;
        public float sfxVolume = 0.7f;
        public bool vibration = true;

        // Old field (0 Low, 1 Medium = default, 2 High), only read once to fill `graphics`.
        public int graphicsQuality = 1;

        // Graphics level: -1 Auto (picked by the device), 0 Low, 1 Medium, 2 High. Missing in old saves = GraphicsUnset,
        // Clamp turns it into Auto (or the old Low/High if the player had picked one).
        public int graphics = GraphicsUnset;
        public const int GraphicsUnset = -2;
        public int targetFps = 60;

        // Touch controls.
        public float stickSize = 1f;
        public float stickOpacity = 0.8f;
        public bool floatingSticks = false;
        public float aimSensitivity = 1f;

        // How far the view is zoomed out (half its height in meters): in the raid, and walking through the camp (0 = never changed).
        public float raidView = CameraRig.RaidView.Normal;
        public float campView;

        public bool screenShake = true;
        public bool damageNumbers = true;
        // off: no clan chat at all, not even the red dot
        public bool clanChat = true;
        // reports about a crash go to the server without a question
        public bool sendCrashes = false;

        public static readonly int[] AllowedFps = { 30, 60 };

        // Forces every value into its valid range. Call after loading and after the UI changed something.
        public void Clamp()
        {
            masterVolume = Mathf.Clamp01(masterVolume);
            musicVolume = Mathf.Clamp01(musicVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
            graphicsQuality = Mathf.Clamp(graphicsQuality, 0, 2);
            if (graphics == GraphicsUnset)
                graphics = graphicsQuality == 1 ? GraphicsLevels.Auto : graphicsQuality;
            graphics = Mathf.Clamp(graphics, GraphicsLevels.Auto, 2);
            targetFps = Array.IndexOf(AllowedFps, targetFps) >= 0 ? targetFps : 60;
            stickSize = Mathf.Clamp(stickSize, 0.7f, 1.5f);
            stickOpacity = Mathf.Clamp(stickOpacity, 0.2f, 1f);
            aimSensitivity = Mathf.Clamp(aimSensitivity, 0.5f, 2f);
            // up to what the best scope allows; what counts in a raid is the scope worn there
            raidView = Mathf.Clamp(raidView, CameraRig.RaidView.Closest, CameraRig.RaidView.Limit(0.5f));
            campView = Mathf.Clamp(campView, 0f, 40f);
        }

        public GameSettings Copy() => (GameSettings)MemberwiseClone();

        public void CopyFrom(GameSettings other)
        {
            if (other == null)
                return;

            masterVolume = other.masterVolume;
            musicVolume = other.musicVolume;
            sfxVolume = other.sfxVolume;
            vibration = other.vibration;
            clanChat = other.clanChat;
            sendCrashes = other.sendCrashes;
            graphicsQuality = other.graphicsQuality;
            graphics = other.graphics;
            targetFps = other.targetFps;
            stickSize = other.stickSize;
            stickOpacity = other.stickOpacity;
            floatingSticks = other.floatingSticks;
            aimSensitivity = other.aimSensitivity;
            raidView = other.raidView;
            campView = other.campView;
            screenShake = other.screenShake;
            damageNumbers = other.damageNumbers;
            Clamp();
        }
    }
}
