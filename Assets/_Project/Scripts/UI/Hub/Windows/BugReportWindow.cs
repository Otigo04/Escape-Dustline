using System;
using Dustline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // "Report a bug": the picture that was just taken, a line to type and a button that saves both on the device and sends
    // them to the server (Online.BugUpload). Without a server they only stay on the device.
    public class BugReportWindow : HubWindow
    {
        const int MaxNote = 300;

        readonly BugReportInfo info;
        Texture2D shot;
        VisualElement preview;
        string text, folder, error;
        bool waits;

        public BugReportWindow(BugReportInfo info, Texture2D shot)
        {
            this.info = info;
            this.shot = shot;
        }

        static bool Sends => Online.OnlineService.Current != null;

        public override string Title => "Report a bug";
        public override bool Wide => true;
        public override bool RebuildOnChange => false;
        // a tap beside the text field puts the keyboard of a phone away, the typed line must survive that
        public override bool ClosesOutside => folder != null;

        public override void OnClose()
        {
            if (preview != null)
                preview.style.backgroundImage = StyleKeyword.None;
            if (shot != null)
                UnityEngine.Object.Destroy(shot);
            shot = null;
        }

        public override void Build(VisualElement body)
        {
            var columns = UiKit.Div("columns");
            var left = UiKit.Div("column");
            var right = UiKit.Div("column");
            columns.Add(left);
            columns.Add(right);
            body.Add(columns);

            left.Add(WindowParts.Section("Picture"));
            preview = null;
            if (shot != null)
            {
                preview = UiKit.Div("report-shot");
                preview.style.backgroundImage = new StyleBackground(shot);
                left.Add(preview);
            }
            else
                left.Add(WindowParts.Hint("No picture this time, the report still helps."));

            if (folder == null)
                BuildForm(right);
            else
                BuildSaved(right);
        }

        void BuildForm(VisualElement parent)
        {
            parent.Add(WindowParts.Section("What went wrong?"));
            var field = new TextField { value = info.Note ?? "", maxLength = MaxNote };
            field.AddToClassList("name-field");
            field.RegisterValueChangedCallback(e => info.Note = e.newValue);
            KeyboardFit.Attach(field);
            // the button beside the line: both stay above the keyboard of a phone
            var line = UiKit.Div("name-row");
            line.Add(field);
            line.Add(UiKit.Btn(Sends ? "Send report" : "Save report", Save, "btn-primary", "plain"));
            parent.Add(line);
            parent.Add(WindowParts.Hint("One line is enough, you can also leave it empty."));
            parent.Add(WindowParts.Hint("The report holds the picture, the map, your position, your quests, the device and the last errors. " +
                                        (Sends ? "All of it is sent to Otigo Games, with your player code." : "It stays on this device, nothing is sent.")));
            if (Sends)
                parent.Add(CrashSwitch());
            if (error != null)
                parent.Add(UiKit.Text(error, "hint", "report-error"));
        }

        void BuildSaved(VisualElement parent)
        {
            parent.Add(WindowParts.Section(Sends && !waits ? "Not sent" : "Thank you!"));
            parent.Add(WindowParts.Hint(!Sends ? "Send the picture and the text to Otigo Games."
                : waits ? "Your report is on its way. Without a connection it goes out later by itself."
                : "The report is saved on this device, but could not be sent."));
            // the folder without the name of the account, testers share pictures of this window too
            parent.Add(UiKit.Text(PathCleaner.Clean(folder, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)), "row-sub", "report-path"));

            var copy = UiKit.Btn("Copy text", null, "btn-accent");
            copy.clicked += () =>
            {
                GUIUtility.systemCopyBuffer = text;
                copy.text = "Copied";
            };
            bool desktop = !Application.isMobilePlatform;
            parent.Add(Row(desktop ? UiKit.Btn("Open folder", () => Application.OpenURL(new Uri(folder).AbsoluteUri), "btn-primary") : null, copy));
        }

        // After a crash nobody is there to press a button.
        VisualElement CrashSwitch()
        {
            var row = UiKit.Div("setting");
            row.Add(UiKit.Text("Send crash reports by itself", "setting-name"));
            row.Add(UiKit.Div("spacer"));
            Profile.GameSettings settings = Ctx.State.Settings;
            Button toggle = null;
            toggle = UiKit.Btn(settings.sendCrashes ? "ON" : "OFF", () =>
            {
                settings.sendCrashes = !settings.sendCrashes;
                toggle.EnableInClassList("on", settings.sendCrashes);
                toggle.text = settings.sendCrashes ? "ON" : "OFF";
                Ctx.State.NotifySettingsChanged();
            }, "switch");
            toggle.name = "crash-switch";
            toggle.EnableInClassList("on", settings.sendCrashes);
            row.Add(toggle);
            return row;
        }

        // Puts the saved report in line for the server.
        bool Queue()
        {
            if (!Sends)
                return false;
            try
            {
                Online.BugUpload.Queue(folder, new Online.BugReportIn
                {
                    note = info.Note ?? "", text = text, map = info.Map ?? "", at = new DateTimeOffset(info.Time).ToUnixTimeSeconds()
                }, Online.BugUpload.Jpg(shot));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Bug report not queued: " + e.Message);
                return false;
            }
        }

        static VisualElement Row(params Button[] buttons)
        {
            var row = UiKit.Div("report-buttons");
            foreach (Button button in buttons)
                if (button != null)
                    row.Add(button);
            return row;
        }

        void Save()
        {
            if (folder != null)
                return;

            text = BugReportText.Build(info);
            try
            {
                folder = BugReportStore.Write(BugReporter.Root, info.Time, text, shot != null ? shot.EncodeToPNG() : null);
                error = null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Bug report not saved: " + e.Message);
                error = "Could not save. Is there enough free space?";
            }

            if (folder != null)
            {
                Prune();
                waits = Queue();
            }
            Ctx.Host.Rebuild();
        }

        // An old report that cannot be deleted (open in another program) is no reason to call the new one failed.
        static void Prune()
        {
            try
            {
                BugReportStore.Prune(BugReporter.Root);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Old bug reports not deleted: " + e.Message);
            }
        }
    }
}
