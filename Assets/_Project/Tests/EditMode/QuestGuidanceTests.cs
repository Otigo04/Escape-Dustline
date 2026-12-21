using System.Collections.Generic;
using Dustline.Quests;
using NUnit.Framework;

namespace Dustline.Tests
{
    // The player has to know where a quest leads: the objective line names the place of a quest item.
    public class QuestGuidanceTests
    {
        static QuestPack Pack() => new QuestPack
        {
            places = new List<QuestPlace> { new QuestPlace { id = "v_tent", map = "valeria", name = "the Warlord's tent" } }
        };

        static QuestObjective Fetch(params string[] places) => new QuestObjective
        {
            kind = QuestKinds.Fetch, item = "q_dispatch", maps = new List<string> { "valeria" }, places = new List<string>(places)
        };

        [Test]
        public void Fetch_WithOnePlace_SaysWhere()
        {
            string text = QuestText.Objective(Fetch("v_tent"), Pack(), id => "Foreman's dispatch");
            StringAssert.Contains("Find Foreman's dispatch at the Warlord's tent and extract", text);
        }

        [Test]
        public void Fetch_WithoutOrManyPlaces_StaysGeneral()
        {
            StringAssert.StartsWith("Find Foreman's dispatch and extract", QuestText.Objective(Fetch(), Pack(), id => "Foreman's dispatch"));
            StringAssert.StartsWith("Find Foreman's dispatch and extract", QuestText.Objective(Fetch("v_tent", "v_other"), Pack(), id => "Foreman's dispatch"));
        }
    }
}
