using System;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // All settings of a mobile game: sound, graphics, controls, gameplay, about and reset.
    public class SettingsWindow : HubWindow
    {
        public override string Title => "Settings";
        public override bool Wide => true;

        // Sliders change values all the time; the page must not rebuild under the finger.
        public override bool RebuildOnChange => false;

        GameSettings S => Ctx.State.Settings;

        public override void Build(VisualElement body)
        {
            var columns = UiKit.Div("columns");
            var left = UiKit.Div("column");
            var right = UiKit.Div("column");
            columns.Add(left);
            columns.Add(right);
            body.Add(columns);

            left.Add(WindowParts.Section("Sound"));
            left.Add(SliderRow("Master volume", S.masterVolume, 0f, 1f, v => S.masterVolume = v, Percent));
            left.Add(SliderRow("Music", S.musicVolume, 0f, 1f, v => S.musicVolume = v, Percent));
            left.Add(SliderRow("Effects", S.sfxVolume, 0f, 1f, v => S.sfxVolume = v, Percent));
            left.Add(SwitchRow("Vibration", S.vibration, v => S.vibration = v));

            left.Add(WindowParts.Section("Graphics"));
            left.Add(ChoiceRow("Quality", new[] { "Low", "Medium", "High" }, S.graphicsQuality, i => S.graphicsQuality = i));
            left.Add(ChoiceRow("Frame rate", new[] { "30 FPS", "60 FPS" }, S.targetFps >= 60 ? 1 : 0, i => S.targetFps = i == 0 ? 30 : 60));
            left.Add(SwitchRow("Screen shake", S.screenShake, v => S.screenShake = v));
            left.Add(SwitchRow("Damage numbers", S.damageNumbers, v => S.damageNumbers = v));

            right.Add(WindowParts.Section("Controls"));
            right.Add(SliderRow("Stick size", S.stickSize, 0.7f, 1.5f, v => S.stickSize = v, v => $"{Mathf.RoundToInt(v * 100f)}%"));
            right.Add(SliderRow("Stick opacity", S.stickOpacity, 0.2f, 1f, v => S.stickOpacity = v, Percent));
            right.Add(SwitchRow("Floating sticks", S.floatingSticks, v => S.floatingSticks = v));
            right.Add(SliderRow("Aim sensitivity", S.aimSensitivity, 0.5f, 2f, v => S.aimSensitivity = v, v => $"{v:0.0}x"));

            right.Add(WindowParts.Section("About"));
            right.Add(UiKit.Text($"Escape Dustline  |  version {Application.version}", "row-sub"));
            right.Add(UiKit.Text("A one-person project by Orhan.", "row-sub"));

            right.Add(WindowParts.Section("Data"));
            var reset = UiKit.Btn("Reset settings", ResetSettings, "btn-small");
            right.Add(reset);
        }

        static string Percent(float v) => $"{Mathf.RoundToInt(v * 100f)}%";

        void Changed() => Ctx.State.NotifySettingsChanged();

        VisualElement SliderRow(string label, float value, float min, float max, Action<float> set, Func<float, string> format)
        {
            var row = UiKit.Div("setting");
            row.Add(UiKit.Text(label, "setting-name"));
            var valueLabel = UiKit.Text(format(value), "setting-value");
            var slider = new Slider(min, max) { value = value };
            slider.AddToClassList("setting-slider");
            slider.RegisterValueChangedCallback(e =>
            {
                set(e.newValue);
                valueLabel.text = format(e.newValue);
                Changed();
            });
            row.Add(slider);
            row.Add(valueLabel);
            return row;
        }

        VisualElement SwitchRow(string label, bool value, Action<bool> set)
        {
            var row = UiKit.Div("setting");
            row.Add(UiKit.Text(label, "setting-name"));
            row.Add(UiKit.Div("spacer"));
            Button toggle = null;
            toggle = UiKit.Btn(value ? "ON" : "OFF", () =>
            {
                bool next = !toggle.ClassListContains("on");
                toggle.EnableInClassList("on", next);
                toggle.text = next ? "ON" : "OFF";
                set(next);
                Changed();
            }, "switch");
            toggle.EnableInClassList("on", value);
            row.Add(toggle);
            return row;
        }

        VisualElement ChoiceRow(string label, string[] options, int selected, Action<int> set)
        {
            var row = UiKit.Div("setting");
            row.Add(UiKit.Text(label, "setting-name"));
            row.Add(UiKit.Div("spacer"));
            var group = UiKit.Div("segments");
            var buttons = new Button[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                buttons[i] = UiKit.Btn(options[i], () =>
                {
                    for (int k = 0; k < buttons.Length; k++)
                        buttons[k].EnableInClassList("selected", k == index);
                    set(index);
                    Changed();
                }, "segment");
                buttons[i].EnableInClassList("selected", i == selected);
                group.Add(buttons[i]);
            }
            row.Add(group);
            return row;
        }

        void ResetSettings()
        {
            S.CopyFrom(new GameSettings());
            Changed();
            Ctx.Host.Rebuild();
            Ctx.Toast("Settings reset");
        }
    }
}
