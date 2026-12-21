using System;
using System.Collections.Generic;
using Dustline.Pass;

namespace Dustline.Mail
{
    // One letter in the camp mailbox: a text, optionally with a gift to claim (coins, crystals, items, cosmetics, the
    // same reward kinds as the season pass). Plain public fields, because JsonUtility only handles those. The same shape
    // comes from the mail files in Resources/Mail today and from a server later.
    [Serializable]
    public class MailMessage
    {
        // unique per letter; a letter with an id that was delivered once is never delivered again
        public string id;
        public string from;
        public string subject;
        public string body;
        // unix seconds; 0 in a file means "when it arrives"
        public long sentUtc;
        // unix seconds after which the letter and its unclaimed gift are gone; 0 = never
        public long expiresUtc;
        // a message to every player (news, maintenance, events), shown with its own tag
        public bool announcement;
        public List<PassReward> attachments = new List<PassReward>();

        // the player's side, saved with the letter
        public bool read;
        public bool claimed;

        public bool HasGift => attachments != null && attachments.Count > 0;
        public bool GiftWaiting => HasGift && !claimed;
    }

    // The mailbox in the save file. Older files lack it: an empty mailbox, the built-in letters arrive once.
    [Serializable]
    public class SavedMail
    {
        public List<MailMessage> inbox = new List<MailMessage>();
        // ids of every letter ever delivered, so a deleted or expired letter does not come back
        public List<string> delivered = new List<string>();
    }

    // A mail file in Resources/Mail: { "mails": [ ... ] }
    [Serializable]
    public class MailFile
    {
        public List<MailMessage> mails = new List<MailMessage>();
    }
}
