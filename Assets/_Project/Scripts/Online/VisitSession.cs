using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dustline.BaseBuilding;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Online
{
    // A look at the camp of a friend, as they left it. The game runs on a copy of the own save with the friend's buildings
    // in it, and GameSession gets that copy without a SaveService: nothing of the visit is ever written or sent to the
    // server. The copy goes with the scene (UI.VisitScreen), the next access loads the own save from disk again. The same
    // way as Cheats.ArenaSession.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class VisitSession
    {
        // the friend and their camp, null when the player is at home
        public static BaseOut Host { get; private set; }
        // what the friend wears and looks like
        public static GameState HostState { get; private set; }
        public static bool Active => Host != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Host = null;
            HostState = null;
        }

        // Asks the server for the camp and goes there. The code of what went wrong, or null.
        public static async Task<string> Go(OnlineSession session, string userId)
        {
            RpcResult<BaseOut> answer = await session.Send<UserIn, BaseOut>(Rpc.BaseGet, new UserIn { userId = userId });
            if (!answer.Ok)
                return answer.Code;
            if (!Enter(answer.Data, Resources.Load<ItemCatalog>("ItemCatalog"), Resources.Load<PlaceableCatalog>("PlaceableCatalog"),
                    Resources.Load<CosmeticCatalog>("CosmeticCatalog")))
                return Codes.BadInput;
            Coop.CoopSession.Leave();
            UI.LoadingScreen.Load(Core.SceneNames.Base);
            return null;
        }

        // Switches GameSession to the copy. False if there is nothing to see. No scene change (tested in EditMode).
        public static bool Enter(BaseOut host, ItemCatalog items, PlaceableCatalog placeables, CosmeticCatalog cosmetics)
        {
            SaveData theirs = Read(host);
            if (Active || theirs == null)
                return false;

            GameSession.Flush();
            SaveData copy = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(GameSession.Current.ToSaveData()));
            copy.placed = theirs.placed;
            copy.buildings = theirs.buildings;
            copy.quarters = theirs.quarters;
            // nothing of the own camp stands in theirs
            copy.ownedDecorations.Clear();
            copy.tidyBefore.Clear();
            copy.trophiesHome.Clear();
            copy.stash.Clear();
            copy.quests = new Quests.SavedQuests();
            copy.tutorialDone = true;

            // clothes count as owned, or the wardrobe would take them off again
            Appearance look = theirs.appearance;
            theirs.ownedCosmetics = new List<string> { look.hair, look.hat, look.top, look.pants, look.backpack };
            // a building or item this version does not know is left out
            HostState = GameState.FromSaveData(theirs, items, placeables, null, cosmetics);
            Host = host;
            GameSession.Use(GameState.FromSaveData(copy, items, placeables, null, cosmetics));
            return true;
        }

        static SaveData Read(BaseOut host)
        {
            try
            {
                return host == null || string.IsNullOrEmpty(host.json) ? null : JsonUtility.FromJson<SaveData>(host.json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        // Back to the own camp. The visit ends when its scene goes, so nothing that still runs in it reaches the own save.
        public static void Leave()
        {
            if (Active)
                UI.LoadingScreen.Load(Core.SceneNames.Base);
        }

        // Drops the copy. The next access loads the own save from disk.
        public static void Exit()
        {
            if (!Active)
                return;
            Host = null;
            HostState = null;
            GameSession.Reset();
        }
    }
}
