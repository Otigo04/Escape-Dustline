using System.Threading.Tasks;

namespace Dustline.Online
{
    // The player deletes the account: the server waits 14 days, until then it can be taken back and the game goes on.
    public sealed class AccountDeletion
    {
        public const int Days = 14;

        readonly OnlineSession session;
        bool told;

        public AccountDeletion(OnlineSession session) => this.session = session;

        // unix seconds, 0: the account stays
        public long At => session.Hello.deleteAt;

        // null when it worked, otherwise the code
        public Task<string> Delete()
        {
            // who just asked for it needs no reminder in this session
            told = true;
            return Send(Rpc.AccountDelete);
        }

        public Task<string> Keep() => Send(Rpc.AccountKeep);

        // True once per start while the account is about to go. The camp opens the window then.
        public bool TakeReminder()
        {
            if (told || !session.IsOnline || At == 0)
                return false;
            told = true;
            return true;
        }

        async Task<string> Send(string rpc)
        {
            RpcResult<DeleteOut> answer = await session.Send<DeleteIn, DeleteOut>(rpc, new DeleteIn { confirm = true });
            if (!answer.Ok)
                return answer.Code;
            session.Hello.deleteAt = answer.Data.deleteAt;
            return null;
        }
    }
}
