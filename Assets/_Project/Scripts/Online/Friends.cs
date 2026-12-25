using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dustline.Profile;

namespace Dustline.Online
{
    // The friends of the player: the list as the server last sent it, and what one can do with it. Every action answers
    // with the new list, so the screen never guesses. Rules and limits are the server's (plan 5).
    public sealed class Friends
    {
        public const int MaxFriends = 100, MaxRequests = 20;

        readonly OnlineSession session;

        public FriendsOut List { get; private set; } = new FriendsOut();
        public bool Loaded { get; private set; }
        public int Requests => List.incoming.Count;
        public event Action Changed;

        public Friends(OnlineSession session) => this.session = session;

        // Each returns the code of what went wrong, or null.
        public Task<string> Load() => Do(Rpc.FriendsList, new Nothing());

        public Task<string> Add(string typedCode)
        {
            string code = PlayerCode.Clean(typedCode);
            if (code == null)
                return Task.FromResult(Codes.BadInput);
            return code == session.Hello.playerCode ? Task.FromResult(Codes.Self) : Do(Rpc.FriendAdd, new CodeIn { code = code });
        }

        public Task<string> Answer(string userId, bool accept) => Do(Rpc.FriendAnswer, new UserIn { userId = userId, accept = accept });
        public Task<string> Remove(string userId) => Do(Rpc.FriendRemove, new UserIn { userId = userId });
        public Task<string> Block(string userId) => Do(Rpc.FriendBlock, new UserIn { userId = userId });
        public Task<string> Unblock(string userId) => Do(Rpc.FriendUnblock, new UserIn { userId = userId });

        public bool Has(string userId) => List.friends.Exists(f => f.userId == userId);

        // online first, then by name
        public List<Friend> Sorted()
        {
            var sorted = new List<Friend>(List.friends);
            sorted.Sort((a, b) => a.online != b.online ? (a.online ? -1 : 1) : string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            return sorted;
        }

        async Task<string> Do<T>(string rpc, T data)
        {
            RpcResult<FriendsOut> answer = await session.Send<T, FriendsOut>(rpc, data);
            if (!answer.Ok)
                return answer.Code;
            List = answer.Data;
            Loaded = true;
            Changed?.Invoke();
            return null;
        }
    }
}
