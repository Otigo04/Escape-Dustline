using Dustline.Core;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The gate to the raids: a last look at the loadout, then out you go.
    public class RaidWindow : HubWindow
    {
        public override string Title => "Raid Briefing";
        public override string Speaker => "Gatekeeper";
        public override string Speech => "Out there it is you against the dust. Check your gear. What you carry out is yours, what you leave behind is gone.";

        public override void Build(VisualElement body)
        {
            var equipment = Ctx.State.Equipment;

            body.Add(WindowParts.Section("Your loadout"));
            var slots = UiKit.Div("slot-row");
            foreach (EquipSlot slot in new[] { EquipSlot.Weapon, EquipSlot.Head, EquipSlot.Body, EquipSlot.Feet })
            {
                ItemDefinition item = equipment.Get(slot);
                var card = UiKit.Div("slot");
                card.Add(UiKit.Text(slot.ToString().ToUpperInvariant(), "slot-title"));
                if (item == null)
                {
                    card.AddToClassList("empty");
                    card.Add(UiKit.Text("Empty", "slot-empty"));
                }
                else
                {
                    card.Add(UiKit.ItemIcon(item, "slot-icon"));
                    var name = UiKit.Text(item.DisplayName, "slot-name");
                    name.style.color = RarityColors.Get(item.Rarity);
                    card.Add(name);
                }
                slots.Add(card);
            }
            body.Add(slots);

            var weapon = equipment.Weapon;
            if (weapon == null)
                body.Add(UiKit.Text("No weapon equipped. Open the locker first!", "row-warn"));
            else
                body.Add(UiKit.Text($"Armor absorbs {Mathf.RoundToInt(equipment.DamageReduction * 100f)}% of damage.", "row-sub"));

            body.Add(WindowParts.Section("Rules of the dust"));
            body.Add(WindowParts.Hint("Aim with the right stick. It shoots while you aim.\nReach a green zone to extract and keep your loot.\nIf you go down, the loot you carried is lost. Your gear stays with you."));

            var go = UiKit.Btn("Deploy", () => SceneManager.LoadScene(SceneNames.Raid), "btn-primary", "btn-big");
            go.SetEnabled(weapon != null);
            go.style.marginTop = 24;
            body.Add(go);
        }
    }
}
