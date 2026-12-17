using Dustline.Save;
using UnityEngine;
using UnityEngine.UI;

namespace Dustline.UI
{
    // Applies the player's stick size and opacity (settings) to the on-screen sticks of the raid.
    public class StickSettingsApplier : MonoBehaviour
    {
        [SerializeField] RectTransform[] sticks;

        void Start()
        {
            var settings = GameSession.Current.Settings;
            foreach (RectTransform stick in sticks)
            {
                if (stick == null)
                    continue;

                stick.localScale = Vector3.one * settings.stickSize;
                foreach (Image image in stick.GetComponentsInChildren<Image>())
                {
                    Color c = image.color;
                    c.a = Mathf.Clamp01(c.a * settings.stickOpacity / 0.8f);
                    image.color = c;
                }
            }
        }
    }
}
