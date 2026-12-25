using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace Dustline.Online
{
    // bug_report. The contract is in Multiplayer/plaene/06-clans-chat.md.
    [Serializable]
    public sealed class BugReportIn
    {
        // made once per report, so a report sent twice arrives once
        public string id = "";
        public string note = "", text = "";
        // JPEG as Base64, may be empty
        public string picture = "";
        public string map = "";
        public bool crash;
        // unix seconds
        public long at;
    }

    // Sends the bug reports to the server, one after the other. A report waits in its own folder (Core.BugReportStore) as
    // two more files until the server has it, so it survives a lost line and a restart. Folders without these files are
    // from before, when the window promised that nothing is sent: they are never touched.
    public sealed class BugUpload
    {
        public const string WaitFile = "upload.json", PictureFile = "upload.jpg";
        public const int MaxText = 40000, MaxPicture = 800000, PictureSide = 1280;
        const float Soon = 5f, AfterFailure = 60f, AfterLimit = 3600f;
        // a line too slow for the picture still gets the words through
        const int TriesWithPicture = 3;

        readonly OnlineSession session;
        readonly string root;
        float nextAt;
        bool sending;
        int failed;

        public BugUpload(OnlineSession session, string root)
        {
            this.session = session;
            this.root = root;
        }

        // Puts a report that was just written in line.
        public static void Queue(string folder, BugReportIn report, byte[] jpg)
        {
            report.id = Guid.NewGuid().ToString();
            report.text = Shorten(report.text);
            report.picture = "";
            if (jpg != null && (jpg.Length + 2) / 3 * 4 <= MaxPicture)
                File.WriteAllBytes(Path.Combine(folder, PictureFile), jpg);
            // last: from now on it counts
            File.WriteAllText(Path.Combine(folder, WaitFile), JsonUtility.ToJson(report));
        }

        public static bool Waits(string folder) => File.Exists(Path.Combine(folder, WaitFile));

        // The facts stand first, the newest errors last: the middle goes.
        public static string Shorten(string text)
        {
            const int head = 8000;
            const string cut = "\n...\n";
            return text.Length <= MaxText ? text : text.Substring(0, head) + cut + text.Substring(text.Length - (MaxText - head - cut.Length));
        }

        // A picture of the wanted size, or null.
        public static byte[] Jpg(Texture2D shot)
        {
            if (shot == null)
                return null;
            float scale = Mathf.Min(1f, (float)PictureSide / Mathf.Max(shot.width, shot.height));
            RenderTexture small = RenderTexture.GetTemporary(Mathf.Max(1, Mathf.RoundToInt(shot.width * scale)), Mathf.Max(1, Mathf.RoundToInt(shot.height * scale)), 0);
            RenderTexture before = RenderTexture.active;
            var copy = new Texture2D(small.width, small.height, TextureFormat.RGB24, false);
            try
            {
                Graphics.Blit(shot, small);
                RenderTexture.active = small;
                copy.ReadPixels(new Rect(0, 0, small.width, small.height), 0, 0);
                copy.Apply(false);
                byte[] jpg = copy.EncodeToJPG(75);
                return (jpg.Length + 2) / 3 * 4 <= MaxPicture ? jpg : copy.EncodeToJPG(40);
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(small);
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        // Call it often, it looks now and then.
        public void Tick(float time)
        {
            if (sending || time < nextAt || !session.IsOnline)
                return;
            nextAt = time + Soon;
            _ = Next(time);
        }

        // Sends the oldest report that waits. True if the server has it now.
        public async Task<bool> Next(float time = 0f)
        {
            if (sending)
                return false;
            sending = true;
            try
            {
                string folder = Oldest();
                if (folder == null)
                    return false;
                string wait = Path.Combine(folder, WaitFile), picture = Path.Combine(folder, PictureFile);
                BugReportIn report = Read(wait);
                if (report == null)
                {
                    Done(wait, picture);
                    return false;
                }
                bool shown = File.Exists(picture) && failed < TriesWithPicture;
                report.picture = shown ? Convert.ToBase64String(File.ReadAllBytes(picture)) : "";

                RpcResult<Nothing> answer = await session.SendQuietly<BugReportIn, Nothing>(Rpc.BugReport, report);
                if (answer.Ok)
                {
                    failed = 0;
                    Done(wait, picture);
                    return true;
                }
                switch (answer.Code)
                {
                    case Codes.TooBig when shown:
                        File.Delete(picture);
                        break;
                    // the server will never take it; the report stays on the device
                    case Codes.TooBig:
                    case Codes.BadInput:
                        Done(wait, picture);
                        break;
                    case Codes.Limit:
                        nextAt = time + AfterLimit;
                        break;
                    default:
                        failed++;
                        nextAt = time + AfterFailure;
                        break;
                }
                return false;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                nextAt = time + AfterFailure;
                return false;
            }
            finally
            {
                sending = false;
            }
        }

        string Oldest()
        {
            if (!Directory.Exists(root))
                return null;
            string[] folders = Directory.GetDirectories(root);
            Array.Sort(folders, string.CompareOrdinal);
            return Array.Find(folders, Waits);
        }

        static BugReportIn Read(string file)
        {
            try
            {
                var report = JsonUtility.FromJson<BugReportIn>(File.ReadAllText(file));
                return report != null && report.id.Length > 0 ? report : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        static void Done(string wait, string picture)
        {
            File.Delete(wait);
            File.Delete(picture);
        }
    }
}
