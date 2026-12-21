using Dustline.Characters;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The game asks for these clips by name. A lost import entry only shows up as a character that stands still.
    public class CharacterClipTests
    {
        static readonly string[] Names =
        {
            "Idle_U", "Idle_A", "Idle_Aim", "Walk_U", "Walk_A", "Walk_Aim", "Run_U", "Run_A", "Run_Aim",
            "Idle_L", "Idle_LAim", "Walk_L", "Walk_LAim", "Run_L", "Run_LAim",
            "Roll", "Death", "Search", "Reload_P", "Reload_L",
        };

        [TestCaseSource(nameof(Names))]
        public void ClipSet_HasTheClip(string clipName)
        {
            var set = Resources.Load<CharacterClipSet>("CharacterClips");
            Assert.IsNotNull(set, "Resources/CharacterClips is missing");
            Assert.IsTrue(set.Get(clipName) != null, $"Clip '{clipName}' is missing: run Dustline > Build Character Clips.");
        }
    }
}
