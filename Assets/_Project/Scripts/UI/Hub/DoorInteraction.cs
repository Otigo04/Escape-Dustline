using Dustline.Audio;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The locked doors of a raid (Raid.LockedDoor): near one a hint tells which key it needs, with the picture of the key. Who
    // has it on the ring, in the backpack or in the safe container gets the button "Unlock"; the key turns for a moment, then
    // the door swings open. Walking off, aiming or being hit breaks it off, the key keeps its use. Sits at the place of the
    // SEARCH button, which goes first. Created by RaidInventoryScreen.
    public class DoorInteraction : MonoBehaviour
    {
        // wider than SEARCH: the name of the key has to fit. It grows to the left, there is nothing.
        const float Width = 560f;

        RaidInventoryScreen screen;
        RaidManager manager;
        ContainerInteraction containers;
        ItemCatalog items;
        KeyRing ring;
        PlayerController controller;
        PlayerWeapon weapon;
        Health health;

        Button prompt;
        VisualElement icon;
        Label title, action;
        VisualElement box, fill;
        Label boxLabel;

        // the hint stands where the SEARCH button stands, the HUD makes room for it
        public bool Showing => shown != null;
        public bool Turning => turning != null;

        LockedDoor nearest, shown, turning;
        KeyPlace key, shownKey;
        float elapsed;

        public void Init(RaidInventoryScreen owner, RaidManager raid, ContainerInteraction search)
        {
            screen = owner;
            manager = raid;
            containers = search;
            search.Doors = this;
            items = Resources.Load<ItemCatalog>("ItemCatalog");
            ring = GameSession.Current.Keys;
            health = raid.Player;
            controller = health != null ? health.GetComponent<PlayerController>() : null;
            weapon = health != null ? health.GetComponent<PlayerWeapon>() : null;
            if (health != null)
                health.Damaged += OnDamaged;
            BuildUi(owner.Safe);
        }

        void OnDestroy()
        {
            if (health != null)
                health.Damaged -= OnDamaged;
        }

        void BuildUi(VisualElement safe)
        {
            prompt = new Button(Interact) { name = "door-prompt" };
            prompt.AddToClassList("interact");
            prompt.AddToClassList("raid-interact");
            icon = UiKit.Div("interact-icon");
            icon.pickingMode = PickingMode.Ignore;
            var text = UiKit.Div("interact-text");
            text.pickingMode = PickingMode.Ignore;
            title = UiKit.Text("", "interact-title");
            action = UiKit.Text("", "interact-action");
            text.Add(title);
            text.Add(action);
            prompt.Add(icon);
            prompt.Add(text);
            prompt.style.right = RaidHudLayout.PromptRight;
            prompt.style.bottom = RaidHudLayout.PromptBottom;
            prompt.style.width = Width;
            prompt.style.height = RaidHudLayout.PromptHeight;
            safe.Add(prompt);

            box = UiKit.Div("search-box");
            box.pickingMode = PickingMode.Ignore;
            boxLabel = UiKit.Text("", "search-label");
            var track = UiKit.Div("bar-track", "tall");
            fill = UiKit.Div("bar-fill", "search-fill");
            track.Add(fill);
            box.Add(boxLabel);
            box.Add(track);
            box.style.display = DisplayStyle.None;
            safe.Add(box);
        }

        // After ContainerInteraction.Update, which decides first.
        void LateUpdate()
        {
            if (prompt == null || manager == null || health == null)
                return;
            if (manager.Result != null || health.IsDead)
            {
                BreakOff(false);
                Show(null);
                return;
            }
            if (turning != null)
            {
                Turn();
                return;
            }

            nearest = LockedDoor.Active.Count == 0 || containers.Fighting || containers.Busy || screen.WindowOpen || screen.Hud != null && screen.Hud.ChoiceOpen ? null : FindNearest();
            Show(nearest);
            Keyboard keyboard = Keyboard.current;
            if (nearest != null && keyboard != null && keyboard.eKey.wasPressedThisFrame)
                Interact();
        }

        LockedDoor FindNearest()
        {
            LockedDoor best = null;
            Vector3 feet = Feet();
            float bestSqr = float.MaxValue;
            for (int i = 0; i < LockedDoor.Active.Count; i++)
            {
                LockedDoor door = LockedDoor.Active[i];
                if (!door.IsLocked || !LockRules.Near(door.Place, feet, LockRules.HintWithin))
                    continue;
                float sqr = (door.Place - feet).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = door;
                }
            }
            return best;
        }

        Vector3 Feet()
        {
            Vector3 at = health.transform.position;
            at.y = World.Storeys.Feet(health.transform);
            return at;
        }

        void Show(LockedDoor door)
        {
            if (door != null)
                key = LockRules.Find(door.Room.Key, ring, manager.PlayerInventory.Inventory, manager.Safe);
            if (door == shown && (door == null || key == shownKey))
                return;
            shown = door;
            shownKey = key;
            prompt.EnableInClassList("visible", door != null);
            if (door == null)
                return;

            title.text = LockRules.Title(door.Room, key);
            action.text = LockRules.Action(door.Room, key);
            bool have = key != KeyPlace.None;
            // the name of a key is long, "Unlock" is a button
            action.style.fontSize = have ? 42f : 30f;
            Sprite picture = items != null && items.TryGet(door.Room.Key, out ItemDefinition item) ? item.Icon : null;
            icon.style.backgroundImage = new StyleBackground(picture != null ? picture : UiKit.UiIcon("ui_lock"));
            prompt.style.unityBackgroundImageTintColor = have ? Color.white : new Color(0.62f, 0.62f, 0.66f);
            UiKit.Bump(prompt);
        }

        void Interact()
        {
            if (nearest == null || turning != null || screen.WindowOpen)
                return;
            if (key == KeyPlace.None)
            {
                Sfx.Play("door_locked", nearest.Place + Vector3.up);
                screen.Toast("Locked. You need the " + nearest.Room.KeyName);
                UiKit.Bump(prompt);
                return;
            }

            turning = nearest;
            elapsed = 0f;
            Show(null);
            boxLabel.text = turning.Room.KeyName;
            fill.style.width = Length.Percent(0f);
            box.style.display = DisplayStyle.Flex;
            Sfx.Play("key_unlock", turning.Place + Vector3.up);
        }

        void Turn()
        {
            Vector3 to = turning.Place - health.transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                health.transform.rotation = Quaternion.RotateTowards(health.transform.rotation, Quaternion.LookRotation(to, Vector3.up), 540f * Time.deltaTime);

            bool moved = controller != null && controller.MoveDirection.sqrMagnitude > 0.25f, aiming = weapon != null && weapon.IsAiming;
            if (moved || aiming || !LockRules.Near(turning.Place, Feet(), LockRules.BreakOffBeyond))
            {
                BreakOff(true);
                return;
            }

            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / LockRules.UnlockSeconds);
            fill.style.width = Length.Percent(progress * 100f);
            turning.Turn(progress);
            if (progress >= 1f)
                Finish();
        }

        void Finish()
        {
            LockedDoor door = turning;
            turning = null;
            box.style.display = DisplayStyle.None;
            // gone in the meantime (nothing takes it away today)
            if (!LockRules.Unlock(door.Room.Key, ring, manager.PlayerInventory.Inventory, manager.Safe))
            {
                door.Turn(0f);
                return;
            }
            door.Unlock();
            int left = ring.UsesLeft(door.Room.Key);
            screen.Toast(left > 0 ? $"{door.Room.KeyName}: {left} {UiKit.Plural(left, "use", "uses")} left" : $"{door.Room.KeyName} broke off in the lock");
        }

        void OnDamaged(Health who, DamageInfo info) => BreakOff(true);

        void BreakOff(bool tell)
        {
            if (turning == null)
                return;
            turning.Turn(0f);
            turning = null;
            box.style.display = DisplayStyle.None;
            if (tell)
                screen.Toast("Unlocking interrupted");
        }
    }
}
