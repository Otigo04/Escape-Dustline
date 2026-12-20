using System;
using Dustline.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.Cheats
{
    // The cheat menu's "Audio" tab: play every sound of the library (at the player, through the real mix) and see what
    // the sound system is doing. Built with the menu's own style classes.
    public static class CheatAudioTab
    {
        static SoundCategory shown = SoundCategory.Weapons;

        public static void Build(VisualElement body, Action<string> say, Action refresh)
        {
            AudioService service = AudioService.Instance;
            if (service == null || service.Library == null)
            {
                body.Add(Text("No sound library found.", "cheat-hint"));
                return;
            }

            body.Add(Text($"Voices busy: {service.BusyVoices}/{AudioService.VoiceCount}   Effects volume: {AudioService.SfxVolume:0.00}   " +
                           $"Steps: {service.Footsteps.StepsPlayed}   Ground: {service.Footsteps.LastPlayerSurface}", "cheat-hint"));

            var tabs = Row();
            foreach (SoundCategory c in (SoundCategory[])Enum.GetValues(typeof(SoundCategory)))
            {
                SoundCategory captured = c;
                Button b = Btn(c.ToString(), () => { shown = captured; refresh(); }, "cheat-small");
                b.EnableInClassList("cheat-on", c == shown);
                tabs.Add(b);
            }

            body.Add(tabs);

            VisualElement row = Row();
            int inRow = 0;
            foreach (SoundLibrary.Entry e in service.Library.Entries)
            {
                if (e.category != shown)
                    continue;
                SoundLibrary.Entry captured = e;
                row.Add(Btn(e.id, () =>
                {
                    Vector3 at = service.Player != null ? service.Player.position + Vector3.up : Vector3.zero;
                    bool ok = service.Play(captured, at, 1f, 1f, 0f, service.Player == null, false);
                    say($"{captured.id} ({captured.clips.Length} variations){(ok ? "" : " - dropped")}");
                }, "cheat-small"));
                if (++inRow % 4 == 0)
                {
                    body.Add(row);
                    row = Row();
                }
            }

            body.Add(row);
        }

        static VisualElement Row()
        {
            var row = new VisualElement();
            row.AddToClassList("cheat-row");
            return row;
        }

        static Label Text(string text, string cls)
        {
            var label = new Label(text);
            label.AddToClassList(cls);
            return label;
        }

        static Button Btn(string text, Action onClick, string extra)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("cheat-btn");
            button.AddToClassList(extra);
            return button;
        }
    }
}
