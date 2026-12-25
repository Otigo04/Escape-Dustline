using System.Threading.Tasks;
using Dustline.Profile;

namespace Dustline.Online
{
    public enum NameStep { Same, Send, TakeServer }

    // The name of the player on both sides. The player changes it in the game and the server hears of it. The server
    // changes it as well: an admin took a bad one away. Then the game takes the new one and must not send the old one again.
    public static class NameSync
    {
        // synced: the name both sides had last (CloudMark.name), empty when unknown
        public static NameStep Decide(string local, string synced, string server)
        {
            if (local == server)
                return NameStep.Same;
            if (local == synced)
                return string.IsNullOrEmpty(server) ? NameStep.Same : NameStep.TakeServer;
            return NameStep.Send;
        }

        // Brings both sides together. Words for the player when the name in the game changed, else null.
        // Retry: no answer that settles it, ask again later.
        public static async Task<(string words, bool retry)> Run(OnlineSession session, CloudSave cloud, PlayerProfile profile)
        {
            string local = profile.Name;
            switch (Decide(local, cloud.Mark.name, session.Hello.name))
            {
                case NameStep.TakeServer:
                    Settle(session, cloud, profile, session.Hello.name);
                    return ($"Your name is now {profile.Name}", false);
                case NameStep.Send:
                    RpcResult<NameOut> answer = await session.Send<NameIn, NameOut>(Rpc.SetName, new NameIn { name = local });
                    // typed again while the answer was on its way: the next round sends that one
                    bool typed = profile.Name != local;
                    if (answer.Ok)
                    {
                        if (typed)
                            session.Hello.name = local;
                        else
                            Settle(session, cloud, profile, answer.Data.name);
                        return (null, false);
                    }
                    if (answer.Code != Codes.NameRejected)
                        return (null, true);
                    if (typed)
                        return (null, false);
                    // friends go on seeing the last good one, so the player sees it too
                    bool back = session.Hello.name.Length > 0;
                    Settle(session, cloud, profile, back ? session.Hello.name : local, back);
                    return (back ? $"That name is not allowed. You are still {profile.Name}" : "Others cannot see that name. Choose another one", false);
                default:
                    if (cloud.Mark.name != local)
                        cloud.NameSettled(local);
                    return (null, false);
            }
        }

        static void Settle(OnlineSession session, CloudSave cloud, PlayerProfile profile, string name, bool onServer = true)
        {
            profile.Rename(name);
            // as the game writes it, or both sides would differ for ever
            cloud.NameSettled(profile.Name);
            if (onServer)
                session.Hello.name = profile.Name;
        }
    }
}
