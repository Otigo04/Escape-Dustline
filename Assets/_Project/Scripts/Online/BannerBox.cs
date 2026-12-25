using System;

namespace Dustline.Online
{
    // Which line of the studio the player has to see. Closed once, a banner stays away, also after a restart.
    public sealed class BannerBox
    {
        public const int MaxText = 90;

        readonly Action<string> remember;
        string closed, id = "", text;
        long until;

        // closed: the id of the last banner the player closed. remember keeps it for the next start.
        public BannerBox(string closed, Action<string> remember)
        {
            this.closed = closed;
            this.remember = remember;
        }

        // The answer of the server to each sign of life. An empty one takes the banner away.
        public void Take(Banner banner)
        {
            string words = (banner?.text ?? "").Replace('\n', ' ').Trim();
            text = words.Length <= MaxText ? words : words.Substring(0, MaxText);
            id = banner?.id ?? "";
            until = banner?.until ?? 0;
        }

        // null: nothing to show
        public string Text(long time) => string.IsNullOrEmpty(text) || time >= until || id == closed ? null : text;

        public void Close()
        {
            closed = id;
            remember(id);
        }
    }
}
