using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Player;
using Dustline.Quests;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Work for a quest (QuestActions): in the place a button shows what there is to do, "Place", "Read", "Hack". Pressed, the
    // character kneels down and works for 15 seconds, then it counts. Walking, aiming, dodging, healing, a hit or the button
    // itself (now "Cancel") breaks it off, nothing is used up. Without the item the button is grey and says what is missing.
    // Sits where SEARCH sits, one row higher while SEARCH or a door shows there. Created by RaidInventoryScreen.
    public class QuestInteraction : MonoBehaviour
    {
        RaidInventoryScreen screen;
        RaidManager manager;
        ContainerInteraction containers;
        DoorInteraction doors;
        PlayerController controller;
        PlayerWeapon weapon;
        PlayerHealer healer;
        DodgeAbility dodge;
        PlayerAvatar avatar;
        Health health;

        Button prompt;
        VisualElement icon;
        Label title, action;
        VisualElement fill;

        readonly QuestActionRun run = new QuestActionRun();
        QuestRaidDirector.Job job, shown;
        bool visible, cancelShown, hit, working;
        float nextRustle;

        public bool Working => run.Running;

        public void Init(RaidInventoryScreen owner, RaidManager raid, ContainerInteraction search, DoorInteraction doorButton)
        {
            screen = owner;
            manager = raid;
            containers = search;
            search.Quests = this;
            doors = doorButton;
            health = raid.Player;
            if (health != null)
            {
                controller = health.GetComponent<PlayerController>();
                weapon = health.GetComponent<PlayerWeapon>();
                dodge = health.GetComponent<DodgeAbility>();
                avatar = health.GetComponent<PlayerAvatar>();
                health.Damaged += OnDamaged;
            }
            BuildUi(owner.Safe);
        }

        void OnDestroy()
        {
            if (health != null)
                health.Damaged -= OnDamaged;
        }

        void BuildUi(VisualElement safe)
        {
            prompt = new Button(Press) { name = "quest-prompt" };
            prompt.AddToClassList("quest-act");
            // how far the work is: the button fills up from the left
            fill = UiKit.Div("quest-act-fill");
            fill.pickingMode = PickingMode.Ignore;
            prompt.Add(fill);
            icon = UiKit.Div("quest-act-icon");
            icon.pickingMode = PickingMode.Ignore;
            var text = UiKit.Div("quest-act-text");
            text.pickingMode = PickingMode.Ignore;
            title = UiKit.Text("", "quest-act-title");
            action = UiKit.Text("", "quest-act-action");
            text.Add(title);
            text.Add(action);
            prompt.Add(icon);
            prompt.Add(text);
            prompt.style.right = RaidHudLayout.PromptRight;
            prompt.style.bottom = RaidHudLayout.PromptBottom;
            prompt.style.width = RaidHudLayout.ActionWidth;
            prompt.style.height = RaidHudLayout.ActionHeight;
            safe.Add(prompt);
        }

        // After ContainerInteraction.Update, which decides first.
        void LateUpdate()
        {
            if (prompt == null || manager == null || health == null)
                return;
            QuestRaidDirector director = QuestRaidDirector.Current;
            if (director == null || manager.Result != null || health.IsDead)
            {
                End(false);
                Show(default, false);
                return;
            }

            if (run.Running)
                Work(director);
            if (!run.Running)
            {
                bool away = containers.Fighting || containers.Searching || doors.Turning || screen.WindowOpen || screen.Hud != null && screen.Hud.ChoiceOpen;
                job = away ? default : director.JobHere();
            }
            // hits before the button do not count
            hit = false;

            bool other = !run.Running && (containers.Busy || doors.Showing);
            Show(job, run.Running);
            prompt.style.bottom = other ? RaidHudLayout.ActionLifted : RaidHudLayout.PromptBottom;
            if (screen.Hud != null)
                screen.Hud.ExtractRoom = visible && other ? RaidHudLayout.ExtractAboveAction : visible ? RaidHudLayout.ExtractAboveSoleAction : 0f;

            // the key belongs to SEARCH and the doors first
            Keyboard keyboard = Keyboard.current;
            if (visible && !other && keyboard != null && keyboard.eKey.wasPressedThisFrame)
                Press();
        }

        void Show(QuestRaidDirector.Job next, bool cancel)
        {
            bool was = visible;
            visible = next.Exists;
            if (was != visible)
                prompt.EnableInClassList("visible", visible);
            if (!visible || was && cancel == cancelShown && next.Same(shown))
            {
                shown = next;
                return;
            }
            shown = next;
            cancelShown = cancel;

            string thing = Capital(next.Thing);
            if (next.Ready)
            {
                title.text = thing;
                action.text = cancel ? "Cancel" : next.Verb.Button;
            }
            else
            {
                title.text = "You need";
                action.text = next.Item == null ? "?" : (next.Left > 1 ? next.Left + "x " : "") + next.Item.DisplayName;
            }
            Sprite picture = next.Item != null ? next.Item.Icon : null;
            icon.style.backgroundImage = new StyleBackground(picture != null ? picture : UiKit.UiIcon("act_search"));
            prompt.EnableInClassList("missing", !next.Ready);
            if (!cancel)
                fill.style.width = 0f;
            if (!cancel)
                UiKit.Bump(prompt);
        }

        // "the gate switch" -> "The gate switch"
        static string Capital(string text) => string.IsNullOrEmpty(text) ? "" : char.ToUpperInvariant(text[0]) + text.Substring(1);

        void Press()
        {
            if (run.Running)
            {
                if (run.CanCancel)
                    End(true);
                return;
            }
            if (!visible || !job.Exists || screen.WindowOpen || containers.Searching || doors.Turning || Disturbed())
                return;
            if (!job.Ready)
            {
                if (job.Item != null)
                    screen.Toast("You do not carry " + job.Item.DisplayName);
                UiKit.Bump(prompt);
                return;
            }

            run.Start();
            hit = false;
            nextRustle = 0f;
            if (avatar != null && avatar.Visual != null)
                avatar.Visual.SetSearching(true);
            working = true;
        }

        void Work(QuestRaidDirector director)
        {
            // face the place, unless the player stands in the middle of it
            Vector3 to = job.At - health.transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.4f)
                health.transform.rotation = Quaternion.RotateTowards(health.transform.rotation, Quaternion.LookRotation(to, Vector3.up), 540f * Time.deltaTime);

            switch (run.Tick(Time.deltaTime, hit || Disturbed(), director.CanDo(job)))
            {
                case QuestActionRun.Step.Broken:
                    End(true);
                    return;
                case QuestActionRun.Step.Done:
                    End(false);
                    director.Finish(job);
                    return;
            }

            fill.style.width = Length.Percent(run.Progress * 100f);
            title.text = $"{job.Verb.Doing}  {Mathf.CeilToInt(run.SecondsLeft)}s";
            if (Time.time >= nextRustle)
            {
                nextRustle = Time.time + 0.9f;
                CombatFx.Rustle(health.transform.position);
            }
        }

        bool Disturbed()
        {
            // the healer comes with the first raid frame
            if (healer == null)
                healer = health.GetComponent<PlayerHealer>();
            return controller != null && controller.MoveDirection.sqrMagnitude > 0.25f || weapon != null && weapon.IsAiming ||
                   dodge != null && dodge.IsDodging || healer != null && healer.IsHealing;
        }

        void OnDamaged(Health who, DamageInfo info) => hit = true;

        void End(bool tell)
        {
            if (!working)
                return;
            working = false;
            run.Stop();
            // a heal kneels as well and stands up by itself
            if (avatar != null && avatar.Visual != null && !(healer != null && healer.IsHealing))
                avatar.Visual.SetSearching(false);
            if (tell)
                screen.Toast("Interrupted");
        }
    }
}
