using System;
using Dustline.Economy;
using Dustline.Mail;
using Dustline.Pass;
using Dustline.Save;

namespace Dustline.Store
{
    // Hands out what was bought. Everything goes into the same save file together with the transaction id.
    public static class StoreGoods
    {
        // A one-time offer is given once per save, whatever transaction it comes with (a restore can bring a new id).
        public static bool Knows(GameState state, string transactionId, StoreOffer offer) =>
            state.StoreSave.Knows(transactionId) || (offer.OneTime && state.StoreSave.Owns(offer.Sku));

        // restored: bought earlier, on another save or phone. Skin, outfit and title come back; crystals, crates and items
        // were handed out then, giving them again would make every new game a free bundle.
        public static void Book(GameState state, string transactionId, StoreOffer offer, bool restored = false)
        {
            if (offer == null || string.IsNullOrEmpty(transactionId) || Knows(state, transactionId, offer))
                return;

            int crystals = restored ? 0 : offer.CrystalTotal;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            state.StoreSave.purchases.Add(new SavedPurchase
            {
                transactionId = transactionId, sku = offer.Sku, crystals = crystals, restored = restored, at = now
            });
            if (crystals > 0)
                state.Wallet.Add(Currency.Crystals, crystals);
            if (offer is StoreBundle bundle)
            {
                GivePermanent(state, bundle);
                if (!restored)
                    GiveOnce(state, bundle, transactionId, now);
            }
            state.NotifyStatsChanged();
        }

        // Paid goods that found no room: they wait in the mailbox instead of being lost.
        public static void SendRest(GameState state, string from, string itemId, int count)
        {
            var letter = new MailMessage
            {
                id = "rest." + Guid.NewGuid().ToString("N"), from = from, subject = from + ": no room",
                body = "Your storage was full. Claim it whenever you have room, this letter does not expire."
            };
            letter.attachments.Add(new PassReward { kind = "ITEM", id = itemId, count = count });
            new Mailbox(state.MailSave, null, () => DateTimeOffset.UtcNow.ToUnixTimeSeconds(), state.NotifyStatsChanged).Deliver(letter);
        }

        static void GivePermanent(GameState state, StoreBundle bundle)
        {
            if (bundle.Skin != null && !state.StoreSave.OwnsSkin(bundle.Skin))
                state.StoreSave.skins.Add(bundle.Skin);
            // the list the quest, codex and mastery titles are in
            if (bundle.PlayerTitle != null && !state.QuestsSave.titles.Contains(bundle.PlayerTitle))
                state.QuestsSave.titles.Add(bundle.PlayerTitle);
            foreach (string id in bundle.Outfit)
                state.Wardrobe.GrantBought(id);
        }

        static void GiveOnce(GameState state, StoreBundle bundle, string transactionId, long now)
        {
            foreach (BundlePart crate in bundle.Crates)
                state.StoreSave.AddCrates(crate.Id, crate.Count);

            // only delivers, so it needs no way to pay gifts
            var mailbox = new Mailbox(state.MailSave, null, () => now);
            for (int i = 0; i < bundle.Parcels.Length; i++)
            {
                BundleParcel parcel = bundle.Parcels[i];
                var letter = new MailMessage
                {
                    id = $"store.{transactionId}.{i}", from = "Dustline Shop", subject = parcel.Subject,
                    body = "Thank you for your purchase! Claim it whenever you have room in your storage, this letter does not expire."
                };
                foreach (BundlePart part in parcel.Items)
                    letter.attachments.Add(new PassReward { kind = "ITEM", id = part.Id, count = part.Count });
                mailbox.Deliver(letter);
            }
        }
    }
}
