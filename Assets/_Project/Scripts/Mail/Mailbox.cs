using System;
using System.Collections.Generic;
using Dustline.Pass;
using UnityEngine;

namespace Dustline.Mail
{
    public enum MailResult
    {
        Ok,
        Unknown,
        NothingToClaim,
        StorageFull,
        Expired,
        GiftWaiting
    }

    // The rules of the mailbox on a SavedMail block: deliver once per id, read, claim the gift, delete, expire.
    // Gifts are paid through IPassRewards (GameStateRewards in the game), so they land exactly like season pass rewards.
    public class Mailbox
    {
        // the oldest read letters without a waiting gift make room above this
        public const int MaxLetters = 60;

        readonly SavedMail save;
        readonly IPassRewards rewards;
        readonly Func<long> now;
        readonly Action changed;

        public Mailbox(SavedMail save, IPassRewards rewards, Func<long> nowUtc, Action changed = null)
        {
            this.save = save ?? new SavedMail();
            this.rewards = rewards;
            now = nowUtc;
            this.changed = changed;
        }

        public SavedMail Save => save;

        // newest first
        public List<MailMessage> Letters
        {
            get
            {
                var list = new List<MailMessage>(save.inbox);
                list.Sort((a, b) => b.sentUtc.CompareTo(a.sentUtc));
                return list;
            }
        }

        public int Unread => Count(m => !m.read);
        public int GiftsWaiting => Count(m => m.GiftWaiting);
        // the number on the mailbox button: letters that are new or still hold a gift
        public int Pending => Count(m => !m.read || m.GiftWaiting);

        public MailMessage Find(string id) => save.inbox.Find(m => m.id == id);

        public bool Expired(MailMessage m) => m.expiresUtc > 0 && now() >= m.expiresUtc;

        // Puts a copy of the letter into the inbox. False if it has no id, was delivered before or is already expired.
        public bool Deliver(MailMessage letter)
        {
            if (letter == null || string.IsNullOrEmpty(letter.id) || save.delivered.Contains(letter.id) || Expired(letter))
                return false;

            MailMessage copy = JsonUtility.FromJson<MailMessage>(JsonUtility.ToJson(letter));
            copy.read = false;
            copy.claimed = false;
            if (copy.sentUtc <= 0)
                copy.sentUtc = now();
            if (copy.attachments == null)
                copy.attachments = new List<PassReward>();

            save.delivered.Add(copy.id);
            save.inbox.Add(copy);
            Trim();
            changed?.Invoke();
            return true;
        }

        public void MarkRead(string id)
        {
            MailMessage m = Find(id);
            if (m == null || m.read)
                return;
            m.read = true;
            changed?.Invoke();
        }

        public MailResult Claim(string id)
        {
            MailMessage m = Find(id);
            if (m == null)
                return MailResult.Unknown;
            if (!m.GiftWaiting)
                return MailResult.NothingToClaim;
            if (Expired(m))
                return MailResult.Expired;
            if (!rewards.CanFit(m.attachments))
                return MailResult.StorageFull;

            // marked before it is paid: paying tells the windows, and nothing may claim it a second time from there
            m.claimed = true;
            m.read = true;
            foreach (PassReward r in m.attachments)
                rewards.Grant(r);
            changed?.Invoke();
            return MailResult.Ok;
        }

        // Claims every gift that fits. Returns how many letters were paid.
        public int ClaimAll()
        {
            int n = 0;
            foreach (MailMessage m in save.inbox.ToArray())
                if (m.GiftWaiting && Claim(m.id) == MailResult.Ok)
                    n++;
            return n;
        }

        // A letter with a waiting gift cannot be deleted (claim first), so nothing is thrown away by a slip.
        public MailResult Delete(string id)
        {
            MailMessage m = Find(id);
            if (m == null)
                return MailResult.Unknown;
            if (m.GiftWaiting && !Expired(m))
                return MailResult.GiftWaiting;
            save.inbox.Remove(m);
            changed?.Invoke();
            return MailResult.Ok;
        }

        // Deletes every read letter without a waiting gift. Returns how many went.
        public int DeleteRead()
        {
            int n = save.inbox.RemoveAll(m => m.read && !m.GiftWaiting);
            if (n > 0)
                changed?.Invoke();
            return n;
        }

        // Removes expired letters (their gifts are gone with them).
        public int Prune()
        {
            int n = save.inbox.RemoveAll(Expired);
            if (n > 0)
                changed?.Invoke();
            return n;
        }

        void Trim()
        {
            while (save.inbox.Count > MaxLetters)
            {
                MailMessage oldest = null;
                foreach (MailMessage m in save.inbox)
                    if (m.read && !m.GiftWaiting && (oldest == null || m.sentUtc < oldest.sentUtc))
                        oldest = m;
                if (oldest == null)
                    return;
                save.inbox.Remove(oldest);
            }
        }

        int Count(Predicate<MailMessage> match)
        {
            int n = 0;
            foreach (MailMessage m in save.inbox)
                if (match(m))
                    n++;
            return n;
        }

        public static string Describe(MailResult result)
        {
            switch (result)
            {
                case MailResult.StorageFull: return "Your storage is full";
                case MailResult.Expired: return "This letter has expired";
                case MailResult.GiftWaiting: return "Claim the gift first";
                case MailResult.NothingToClaim: return "Nothing to claim";
                default: return "Letter not found";
            }
        }
    }
}
