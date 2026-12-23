using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dustline.Enemies
{
    // What The Dschungelmungel and his plants do to the player's feet: a slide on a peel, a pull on a vine, a hug, a second in
    // Old Gertrude's mouth and the way out of it. Moves the CharacterController, so walls stop him whatever was planned. Every
    // one of them ends by itself after a fixed time, and everything is given back when this is switched off.
    [RequireComponent(typeof(CharacterController))]
    public sealed class MungelHold : MonoBehaviour, IInvulnerable
    {
        public enum Mode { None, Slide, Pull, Hug, Chewed, Spat }

        // longer than anything planned: nobody is held for good
        const float Longest = 3f, Reach = 0.35f, Flick = 0.6f;

        readonly List<Renderer> hidden = new List<Renderer>();
        CharacterController body;
        PlayerController player;
        DodgeAbility dodge;
        Health health;
        InputAction press;
        Vector3 way, to, lastStick;
        float start, seconds, high, height;
        bool wasDodging;

        public Mode Now { get; private set; }
        public int Struggles { get; private set; }

        // in her mouth, and on the way out, nothing else gets at him
        public bool IsInvulnerable => Now == Mode.Chewed || Now == Mode.Spat;

        public static bool Has(Health victim) => victim != null && victim.TryGetComponent(out MungelHold hold) && hold.Now != Mode.None;

        // Null: there is no player to hold, or something has him already.
        static MungelHold Take(Health victim, Mode mode, float seconds)
        {
            if (victim == null || victim.IsDead || !victim.TryGetComponent(out PlayerController player) || !victim.TryGetComponent(out CharacterController body) || !body.enabled)
                return null;
            if (!victim.TryGetComponent(out MungelHold hold))
                hold = victim.gameObject.AddComponent<MungelHold>();
            // one of his own may follow the other, a boat or a crane goes first
            if (player.Carried && hold.Now == Mode.None)
                return null;
            hold.LetGo();
            hold.body = body;
            hold.player = player;
            hold.health = victim;
            victim.TryGetComponent(out hold.dodge);
            hold.Begin(mode, seconds);
            return hold;
        }

        public static bool Slide(Health victim, Vector3 way, float metres, float seconds)
        {
            MungelHold hold = Take(victim, Mode.Slide, seconds);
            if (hold == null)
                return false;
            hold.way = way.normalized * metres;
            return true;
        }

        public static MungelHold Pull(Health victim, Vector3 to, float seconds)
        {
            MungelHold hold = Take(victim, Mode.Pull, seconds);
            if (hold != null)
                hold.way = Flat(to - victim.transform.position);
            return hold;
        }

        public static MungelHold Hug(Health victim, float seconds)
        {
            MungelHold hold = Take(victim, Mode.Hug, seconds);
            if (hold != null)
                hold.to = victim.transform.position;
            return hold;
        }

        public static MungelHold Chew(Health victim, float seconds)
        {
            MungelHold hold = Take(victim, Mode.Chewed, seconds);
            if (hold != null)
                hold.Vanish();
            return hold;
        }

        public static bool Spit(Health victim, Vector3 to, float seconds, float height)
        {
            MungelHold hold = Take(victim, Mode.Spat, seconds);
            if (hold == null)
                return false;
            hold.way = Flat(to - victim.transform.position);
            hold.height = height;
            return true;
        }

        void Begin(Mode mode, float duration)
        {
            Now = mode;
            seconds = Mathf.Min(duration, Longest);
            start = Time.time;
            high = height = 0f;
            Struggles = 0;
            lastStick = Vector3.zero;
            enabled = true;
            player.Carried = true;
            if (mode != Mode.Hug)
                return;
            // a roll would carry him out of the arms: the button means struggling now
            wasDodging = dodge != null && dodge.enabled;
            if (wasDodging)
                dodge.enabled = false;
            if (press == null)
            {
                press = new InputAction("Struggle", InputActionType.Button);
                press.AddBinding("<Keyboard>/space");
                press.AddBinding("<Gamepad>/buttonSouth");
            }
            press.Enable();
            if (dodge != null)
            {
                dodge.Pressed -= CountPress;
                dodge.Pressed += CountPress;
            }
        }

        void CountPress() => Struggles++;

        // Where the arms are that hold him.
        public void Hold(Vector3 at) => to = at;

        void Update()
        {
            if (Now == Mode.None)
            {
                enabled = false;
                return;
            }
            float now = Time.time, dt = Time.deltaTime, age = now - start;
            if (health.IsDead || !body.enabled || age >= seconds)
            {
                Drop();
                LetGo();
                return;
            }
            float gone = Mathf.Clamp01(age / seconds), before = Mathf.Clamp01((age - dt) / seconds);
            switch (Now)
            {
                case Mode.Slide:
                    // fast at first
                    body.Move(way * (Slow(gone) - Slow(before)) + Vector3.down * (2f * dt));
                    break;
                case Mode.Pull:
                    body.Move(way * (gone * gone - before * before) + Vector3.down * (2f * dt));
                    break;
                case Mode.Spat:
                    body.Move(way * (gone - before) + Vector3.up * Lift(height * 4f * gone * (1f - gone)));
                    break;
                case Mode.Hug:
                    body.Move(Vector3.ClampMagnitude(Flat(to - transform.position), 8f * dt) + Vector3.up * Lift(Mathf.MoveTowards(high, Reach, 2f * dt)));
                    Struggle();
                    break;
            }
        }

        static float Slow(float t) => 1f - (1f - t) * (1f - t);

        // The button (the one on the screen comes in through CountPress), or the stick thrown to another side.
        void Struggle()
        {
            if (press != null && press.WasPressedThisFrame())
                Struggles++;
            Vector3 stick = player.MoveDirection;
            if (stick.magnitude < Flick)
                return;
            if (lastStick != Vector3.zero && Vector3.Angle(stick, lastStick) > 80f)
                Struggles++;
            if (lastStick == Vector3.zero || Vector3.Angle(stick, lastStick) > 80f)
                lastStick = stick;
        }

        float Lift(float now)
        {
            float step = now - high;
            high = now;
            return step;
        }

        // Back to the height he was taken from.
        void Drop()
        {
            if (high > 0f && body != null && body.enabled)
                body.Move(Vector3.up * Lift(0f));
        }

        void Vanish()
        {
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
            {
                if (part.forceRenderingOff)
                    continue;
                part.forceRenderingOff = true;
                hidden.Add(part);
            }
        }

        public void LetGo()
        {
            if (Now == Mode.None)
                return;
            Now = Mode.None;
            foreach (Renderer part in hidden)
                if (part != null)
                    part.forceRenderingOff = false;
            hidden.Clear();
            press?.Disable();
            if (dodge != null)
                dodge.Pressed -= CountPress;
            if (wasDodging && dodge != null)
                dodge.enabled = true;
            wasDodging = false;
            if (player != null)
                player.Carried = false;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void OnDisable()
        {
            Drop();
            LetGo();
        }

        void OnDestroy() => press?.Dispose();
    }
}
