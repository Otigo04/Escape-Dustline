using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace Dustline.EditorTools
{
    // Android copies the data of an app to the Google account of the player by itself (Auto Backup), so a new phone or a
    // new installation gets the save back. It gives up when an app has more than 25 MB, and the pictures of the bug reports
    // can be more than that. So only the save files go along. The rules are written into every exported project.
    public sealed class AndroidBackupRules : IPostGenerateGradleAndroidProject
    {
        const string Android = "http://schemas.android.com/apk/res/android";
        const string OldName = "dustline_backup", NewName = "dustline_backup_12";
        // the save folder is "external", without a memory for apps it is "file" (Application.persistentDataPath)
        static readonly string[] Domains = { "external", "file" };
        static readonly string[] Paths = { "save.json", "save.bak", "SaveBackups" };

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string xml = Path.Combine(path, "src/main/res/xml");
            Directory.CreateDirectory(xml);
            // up to Android 11, and the newer form
            File.WriteAllText(Path.Combine(xml, OldName + ".xml"), $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<full-backup-content>\n{Includes("    ")}</full-backup-content>\n");
            File.WriteAllText(Path.Combine(xml, NewName + ".xml"), "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<data-extraction-rules>\n" +
                $"    <cloud-backup>\n{Includes("        ")}    </cloud-backup>\n    <device-transfer>\n{Includes("        ")}    </device-transfer>\n</data-extraction-rules>\n");

            string file = Path.Combine(path, "src/main/AndroidManifest.xml");
            var manifest = new XmlDocument();
            manifest.Load(file);
            SetRules(manifest);
            manifest.Save(file);
        }

        static string Includes(string indent)
        {
            string text = "";
            foreach (string domain in Domains)
                foreach (string path in Paths)
                    text += $"{indent}<include domain=\"{domain}\" path=\"{path}\" />\n";
            return text;
        }

        public static void SetRules(XmlDocument manifest)
        {
            var application = (XmlElement)manifest.SelectSingleNode("/manifest/application");
            if (application == null)
            {
                application = manifest.CreateElement("application");
                manifest.DocumentElement.AppendChild(application);
            }
            Set(application, "allowBackup", "true");
            Set(application, "fullBackupContent", "@xml/" + OldName);
            Set(application, "dataExtractionRules", "@xml/" + NewName);
        }

        static void Set(XmlElement element, string name, string value)
        {
            XmlAttribute attribute = element.OwnerDocument.CreateAttribute("android", name, Android);
            attribute.Value = value;
            element.SetAttributeNode(attribute);
        }
    }
}
