namespace Dustline.Online
{
    // What the player reads about the connection and about codes of the server.
    public static class OnlineText
    {
        public static string Title(OnlineState state)
        {
            switch (state)
            {
                case OnlineState.UpdateRequired: return "UPDATE NEEDED";
                case OnlineState.Maintenance: return "BACK SOON";
                case OnlineState.Banned: return "ACCOUNT CLOSED";
                case OnlineState.OtherDevice: return "PLAYING ELSEWHERE";
                case OnlineState.Offline: return "NO CONNECTION";
                default: return "CONNECTING";
            }
        }

        public static string Words(OnlineState state, string maintenance = "")
        {
            switch (state)
            {
                case OnlineState.UpdateRequired: return "This version is too old. Update Dustline to play on. Nothing is lost.";
                case OnlineState.Maintenance: return string.IsNullOrEmpty(maintenance) ? "The server is being looked after." : maintenance;
                case OnlineState.Banned: return "This account cannot play any more. Write to us if you think that is wrong.";
                case OnlineState.OtherDevice: return "Your account was opened on another device. Only one can play at a time.";
                case OnlineState.Offline: return "Dustline needs the internet. Your progress on this device is safe.";
                default: return "Looking for the camp...";
            }
        }

        // A code of the server, for a toast.
        public static string Of(string code)
        {
            switch (code)
            {
                case Codes.NoConnection: return "No connection";
                case Codes.BadInput: return "That is no player code. It looks like #K7M2XP";
                case Codes.Self: return "That is your own code";
                case Codes.NotFound: return "Nobody has this code";
                case Codes.Already: return "Already asked, or already friends";
                case Codes.Blocked: return "You blocked this player";
                case Codes.Full: return "The list is full";
                case Codes.NameRejected: return "This name does not work, try another";
                default: return "That did not work";
            }
        }
    }
}
