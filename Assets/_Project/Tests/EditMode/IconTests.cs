using System;
using System.Linq;
using Dustline.Enemies;
using Dustline.Profile;
using Dustline.Quests;
using Dustline.Raid;
using Dustline.Store;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Every picture the code asks for by name is there.
    public class IconTests
    {
        static void Exists(string icon) => Assert.IsNotNull(Resources.Load<Sprite>("Icons/" + icon), icon);

        [TestCase(typeof(ValeriaEvent))]
        [TestCase(typeof(SuburbsEvent))]
        [TestCase(typeof(HarvestEvent))]
        [TestCase(typeof(IndustrialEvent))]
        [TestCase(typeof(DepotEvent))]
        [TestCase(typeof(QuarryEvent))]
        [TestCase(typeof(HarborEvent))]
        [TestCase(typeof(OldTownEvent))]
        [TestCase(typeof(ForestEvent))]
        [TestCase(typeof(CheckpointEvent))]
        [TestCase(typeof(MineEvent))]
        public void EveryMapEvent_HasAPicture(Type events)
        {
            foreach (Enum kind in Enum.GetValues(events))
            {
                Assert.IsTrue(EventIcons.Has(kind), kind.ToString());
                Exists(EventIcons.Of(kind));
            }
        }

        [Test]
        public void EveryQuestKind_HasAPicture_AndOnlyHandInAndDeliverShareOne()
        {
            foreach (string kind in QuestKinds.All)
                Exists(QuestsView.Icon(kind));
            Assert.AreEqual(QuestKinds.All.Length - 1, QuestKinds.All.Select(QuestsView.Icon).Distinct().Count());
        }

        [Test]
        public void EveryBoss_HasItsOwnFace_InCodexAndQuests()
        {
            var bosses = UnityEditor.AssetDatabase.FindAssets("t:EnemyDefinition").Select(UnityEditor.AssetDatabase.GUIDToAssetPath)
                .Select(UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>).Where(e => e.Rank == EnemyRank.Boss).ToList();
            Assert.IsNotEmpty(bosses);
            foreach (EnemyDefinition boss in bosses)
            {
                Assert.AreNotEqual("quest_boss", UiKit.BossIcon(boss.name), boss.name);
                Exists(UiKit.BossIcon(boss.name));
            }
            Assert.AreEqual(bosses.Count, bosses.Select(b => UiKit.BossIcon(b.name)).Distinct().Count());
            Assert.AreEqual("boss_foreman", UiKit.BossIcon("the_foreman"));
            Assert.AreEqual("quest_boss", UiKit.BossIcon(""));
        }

        [Test]
        public void CrystalPacksSkillsAndCases_HaveAPicture()
        {
            foreach (CrystalPack pack in CrystalPacks.All)
                Exists(pack.Icon);
            foreach (SkillTree.Node node in SkillTree.Nodes)
                Assert.IsNotNull(UiKit.UiIcon(node.Icon), node.Icon);
            foreach (Perk perk in Perks.All)
                Exists(perk.Icon);
            foreach (string icon in new[] { "ui_keyring", "ui_learn", "case_junk", "case_ammo", "case_medical" })
                Exists(icon);
        }
    }
}
