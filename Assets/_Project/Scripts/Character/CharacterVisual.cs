using System.Collections.Generic;
using Dustline.Profile;
using UnityEngine;

namespace Dustline.Characters
{
    // The look and the animation of a character (player, NPC, preview).
    // The model comes from Blender (Assets/_Project/Art/Models/Character.fbx): joints are empties, hair, hats and
    // backpacks are switched by name, colors come from the materials' names (see tools/blender/make_character.py).
    // Animation is done in code: idle breathing, walk cycle, aiming, recoil, dodge roll, falling over.
    public class CharacterVisual : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // Poses in degrees around the local x axis (the left-right axis).
        // The model is a bit larger in the game so characters read well from the isometric camera.
        public const float ModelScale = 1.2f;

        Transform pivot;
        Transform character;
        Transform pelvis, spine, head, armL, armR, legL, legR, handHold;
        Transform kneeLJoint, kneeRJoint, elbowLJoint, elbowRJoint;
        Quaternion pelvisRest, spineRest, headRest, armLRest, armRRest, legLRest, legRRest;
        Quaternion kneeLRest, kneeRRest, elbowLRest, elbowRRest;
        readonly List<Transform> eyes = new List<Transform>();
        readonly List<Vector3> eyeRestScale = new List<Vector3>();
        readonly Dictionary<string, Quaternion> partRest = new Dictionary<string, Quaternion>();
        Vector2 secondary, secondaryVelocity;
        Vector3 lastPosition;
        float lastYaw, turnLean, flinch, time, nextBlink = 2f, blinkTime;
        Vector3 pelvisRestPos;

        readonly Dictionary<string, GameObject> parts = new Dictionary<string, GameObject>();
        readonly List<Renderer> renderers = new List<Renderer>();
        GameObject weaponInstance;

        float walkBlend;
        float walkPhase;
        float aimBlend;
        float recoil;
        float breathe;
        float dodgeProgress = -1f;
        float fall;
        bool dead;

        public Transform HandHold => handHold;

        // Instantiates the character model below parent and returns the component.
        public static CharacterVisual Create(GameObject characterModel, Transform parent)
        {
            var holder = new GameObject("Character Visual");
            holder.transform.SetParent(parent, false);
            holder.transform.localScale = Vector3.one * ModelScale;
            var visual = holder.AddComponent<CharacterVisual>();
            visual.Build(characterModel);
            return visual;
        }

        void Build(GameObject model)
        {
            // pivot sits at the body's middle so rolling and falling look right
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = new Vector3(0f, 0.8f, 0f);

            GameObject instance = Instantiate(model, pivot);
            instance.name = "Character";
            character = instance.transform;
            character.localPosition = new Vector3(0f, -0.8f, 0f);

            pelvis = Find("Pelvis");
            spine = Find("Spine");
            head = Find("Head");
            armL = Find("ArmL");
            armR = Find("ArmR");
            legL = Find("LegL");
            legR = Find("LegR");
            handHold = Find("HandHold");
            kneeLJoint = FindOptional("KneeL"); kneeRJoint = FindOptional("KneeR");
            elbowLJoint = FindOptional("ElbowL"); elbowRJoint = FindOptional("ElbowR");
            if (kneeLJoint != null) kneeLRest = kneeLJoint.localRotation;
            if (kneeRJoint != null) kneeRRest = kneeRJoint.localRotation;
            if (elbowLJoint != null) elbowLRest = elbowLJoint.localRotation;
            if (elbowRJoint != null) elbowRRest = elbowRJoint.localRotation;
            lastPosition = transform.position;
            lastYaw = transform.eulerAngles.y;

            pelvisRest = pelvis.localRotation; pelvisRestPos = pelvis.localPosition;
            spineRest = spine.localRotation; headRest = head.localRotation;
            armLRest = armL.localRotation; armRRest = armR.localRotation;
            legLRest = legL.localRotation; legRRest = legR.localRotation;

            foreach (Transform t in character.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.StartsWith("Hair_") || n.StartsWith("Hat_") || n.StartsWith("Backpack_"))
                {
                    parts[n] = t.gameObject;
                    partRest[n] = t.localRotation;
                }
                else if (n == "Eye")
                {
                    eyes.Add(t);
                    eyeRestScale.Add(t.localScale);
                }
            }

            // every renderer gets its own material instance so colors can differ per character
            foreach (Renderer r in character.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = new Material(r.sharedMaterial) { name = r.sharedMaterial.name };
                // matte look: no white highlights on hair and clothes
                if (r.sharedMaterial.name != "Mat_Glass" && r.sharedMaterial.HasProperty("_Smoothness"))
                {
                    r.sharedMaterial.SetFloat("_Smoothness", 0.08f);
                    r.sharedMaterial.SetFloat("_SpecularHighlights", 0f);
                    r.sharedMaterial.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                }
                renderers.Add(r);
            }

            foreach (GameObject part in parts.Values)
                part.SetActive(false);
        }

        Transform FindOptional(string n)
        {
            foreach (Transform t in character.GetComponentsInChildren<Transform>(true))
                if (t.name == n)
                    return t;
            return null;
        }

        Transform Find(string n)
        {
            foreach (Transform t in character.GetComponentsInChildren<Transform>(true))
                if (t.name == n)
                    return t;

            Debug.LogError($"Character model has no '{n}'.", this);
            return transform;
        }

        // ----- Look -----

        public void Apply(Appearance look, CosmeticCatalog catalog)
        {
            if (look == null)
                look = new Appearance();

            CosmeticDefinition hair = Lookup(catalog, look.hair);
            CosmeticDefinition hat = Lookup(catalog, look.hat);
            CosmeticDefinition top = Lookup(catalog, look.top);
            CosmeticDefinition pants = Lookup(catalog, look.pants);
            CosmeticDefinition pack = Lookup(catalog, look.backpack);

            foreach (var pair in parts)
                pair.Value.SetActive(false);
            Show(hair); Show(hat); Show(pack);

            Color skin = CharacterPalette.Skin(look.skinTone);
            Color hairColor = CharacterPalette.Hair(look.hairColor);
            Color topColor = top != null ? top.Color : new Color(0.55f, 0.57f, 0.6f);
            Color pantsColor = pants != null ? pants.Color : new Color(0.3f, 0.33f, 0.38f);

            foreach (Renderer r in renderers)
            {
                string material = r.sharedMaterial.name;
                Color? tint = null;
                switch (material)
                {
                    case "Mat_Skin": tint = skin; break;
                    case "Mat_Top": tint = topColor; break;
                    case "Mat_Pants": tint = pantsColor; break;
                    case "Mat_Hair": tint = hairColor; break;
                    case "Mat_Acc1":
                        if (IsUnder(r.transform, "Hat_") && hat != null) tint = hat.Color;
                        else if (IsUnder(r.transform, "Backpack_") && pack != null) tint = pack.Color;
                        break;
                }

                if (tint.HasValue)
                    r.sharedMaterial.SetColor(BaseColorId, tint.Value);
            }

            // keep damage flashes in step with the new colors
            GetComponentInParent<Dustline.Combat.HitFlash>()?.Refresh();
        }

        CosmeticDefinition Lookup(CosmeticCatalog catalog, string id)
        {
            if (catalog == null || string.IsNullOrEmpty(id))
                return null;
            return catalog.TryGet(id, out CosmeticDefinition c) ? c : null;
        }

        void Show(CosmeticDefinition c)
        {
            if (c != null && !string.IsNullOrEmpty(c.ModelName) && parts.TryGetValue(c.ModelName, out GameObject part))
                part.SetActive(true);
        }

        static bool IsUnder(Transform t, string prefix)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith(prefix))
                    return true;
            return false;
        }

        // Puts a weapon model (item world model) into the right hand. Null removes it.
        public void SetWeapon(GameObject weaponModel)
        {
            if (weaponInstance != null)
                Destroy(weaponInstance);
            weaponInstance = null;

            if (weaponModel == null || handHold == null)
                return;

            weaponInstance = Instantiate(weaponModel, handHold);
            Quaternion modelRotation = weaponInstance.transform.localRotation;
            weaponInstance.transform.localPosition = Vector3.zero;
            // At rest the arm hangs down, so the gun points down along the arm. Raising the arm brings it forward.
            weaponInstance.transform.rotation = character.parent.rotation * Quaternion.Euler(90f, 0f, 0f) * modelRotation;
        }

        // ----- Animation -----

        // Joint axes (the model keeps Blender's frame): x = swing forward/back, y = roll sideways, z = turn around the vertical.
        // speed01: 0 standing, 1 full run speed.
        public void Tick(float dt, float speed01, bool aiming, bool armed)
        {
            if (pelvis == null)
                return;

            time += dt;
            walkBlend = Mathf.MoveTowards(walkBlend, Mathf.Clamp01(speed01), dt * 7f);
            walkPhase += dt * (6.5f + 4.5f * walkBlend) * (walkBlend > 0.02f ? 1f : 0f);
            aimBlend = Mathf.MoveTowards(aimBlend, aiming ? 1f : 0f, dt * 9f);
            recoil = Mathf.MoveTowards(recoil, 0f, dt * 7f);
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 5f);
            breathe += dt * 2.1f;

            float idle = 1f - walkBlend;
            float s = Mathf.Sin(walkPhase);
            float c = Mathf.Cos(walkPhase);

            // lean into turns (from how fast the owner rotates) and into the run direction
            float yaw = transform.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) / Mathf.Max(dt, 0.001f);
            lastYaw = yaw;
            turnLean = Mathf.Lerp(turnLean, Mathf.Clamp(yawRate * 0.04f, -9f, 9f), dt * 8f);

            // body: bounce twice per cycle, sway sideways, small squash on each footfall
            float bounce = Mathf.Abs(c) * 0.05f * walkBlend;
            float sway = s * 0.014f * walkBlend;
            float breath = Mathf.Sin(breathe) * 0.008f * idle;
            float shift = Mathf.Sin(time * 0.7f) * 0.012f * idle;
            pelvis.localPosition = pelvisRestPos + new Vector3(sway + shift, 0f, bounce + breath - flinch * 0.02f);
            pelvis.localRotation = pelvisRest * Quaternion.Euler(0f, -s * 2.5f * walkBlend + shift * 40f, s * 7f * walkBlend);

            float aimBack = aimBlend * 4f;
            float lean = 9f * walkBlend;
            float twist = -s * 8f * walkBlend * (1f - aimBlend * 0.7f);
            spine.localRotation = spineRest * Quaternion.Euler(-lean + aimBack - recoil * 5f + flinch * 14f + Mathf.Sin(breathe) * 0.9f * idle,
                turnLean * 0.5f + s * 1.5f * walkBlend, twist);
            head.localRotation = headRest * Quaternion.Euler(lean * 0.45f - aimBack * 0.6f - flinch * 6f + Mathf.Sin(time * 0.9f) * 1.2f * idle,
                -turnLean * 0.3f, s * 3.5f * walkBlend - twist * 0.8f + Mathf.Sin(time * 0.43f) * 5f * idle * (1f - aimBlend));

            // legs: hip swing, knee lifts while the leg swings forward, wider stance when aiming
            float hip = 44f * walkBlend;
            float stance = aimBlend * 7f;
            float rollL = stance + Mathf.Max(0f, s) * 3f * walkBlend;
            float rollR = -stance - Mathf.Max(0f, -s) * 3f * walkBlend;
            float kneeBase = 4f + aimBlend * 8f;
            legL.localRotation = legLRest * Quaternion.Euler(s * hip - aimBlend * 6f, rollL, 0f);
            legR.localRotation = legRRest * Quaternion.Euler(-s * hip + aimBlend * 8f, rollR, 0f);
            float kneeL = kneeBase + Mathf.Max(0f, -c) * 62f * walkBlend + Mathf.Max(0f, c) * 8f * walkBlend;
            float kneeR = kneeBase + Mathf.Max(0f, c) * 62f * walkBlend + Mathf.Max(0f, -c) * 8f * walkBlend;
            if (kneeLJoint != null) kneeLJoint.localRotation = kneeLRest * Quaternion.Euler(kneeL, 0f, 0f);
            if (kneeRJoint != null) kneeRJoint.localRotation = kneeRRest * Quaternion.Euler(kneeR, 0f, 0f);

            // arms: opposite to the legs, elbows bend on the forward swing; weapon arm raises when aiming
            float armSwing = 40f * walkBlend;
            float armedDamp = armed ? 0.2f : 1f;
            float shoulderL = -s * armSwing * (armed ? 0.35f : 1f);
            float shoulderR = s * armSwing * armedDamp;
            float rightBase = armed ? Mathf.Lerp(-34f, -90f, aimBlend) : 0f;
            float leftBase = armed ? Mathf.Lerp(-30f, -84f, aimBlend) : 0f;
            float idleSwing = Mathf.Sin(breathe * 0.9f) * 2.5f * idle;
            armR.localRotation = armRRest * Quaternion.Euler(rightBase + shoulderR + recoil * 16f + idleSwing, -5f * aimBlend, 0f);
            armL.localRotation = armLRest * Quaternion.Euler(leftBase + shoulderL - idleSwing, 5f * aimBlend, armed ? -aimBlend * 14f : 0f);
            float elbowL = -(10f + Mathf.Max(0f, -s) * 40f * walkBlend) - (armed ? 28f + aimBlend * 18f : 0f);
            float elbowR = -(10f + Mathf.Max(0f, s) * 40f * walkBlend * armedDamp) - (armed ? 14f * (1f - aimBlend) : 0f) + recoil * 10f;
            if (elbowLJoint != null) elbowLJoint.localRotation = elbowLRest * Quaternion.Euler(elbowL, 0f, 0f);
            if (elbowRJoint != null) elbowRJoint.localRotation = elbowRRest * Quaternion.Euler(elbowR, 0f, 0f);

            AnimateBlink(dt);
            AnimateSecondary(dt, s, c);

            // roll, fall and squash use the pivot
            float squash = 1f - Mathf.Abs(c) * 0.025f * walkBlend + Mathf.Sin(breathe) * 0.006f * idle;
            if (dead)
            {
                fall = Mathf.MoveTowards(fall, 1f, dt * 2.2f);
                pivot.localRotation = Quaternion.Euler(-90f * fall, 0f, 0f);
                pivot.localPosition = new Vector3(0f, Mathf.Lerp(0.8f, 0.25f, fall), 0f);
                pivot.localScale = Vector3.one;
                if (kneeLJoint != null) kneeLJoint.localRotation = kneeLRest * Quaternion.Euler(20f * fall, 0f, 0f);
                legL.localRotation = legLRest * Quaternion.Euler(0f, 12f * fall, 0f);
                legR.localRotation = legRRest * Quaternion.Euler(0f, -10f * fall, 0f);
                armL.localRotation = armLRest * Quaternion.Euler(0f, 40f * fall, 0f);
                armR.localRotation = armRRest * Quaternion.Euler(0f, -40f * fall, 0f);
            }
            else if (dodgeProgress >= 0f)
            {
                float tuck = Mathf.Sin(dodgeProgress * Mathf.PI);
                pivot.localRotation = Quaternion.Euler(360f * Mathf.SmoothStep(0f, 1f, dodgeProgress), 0f, 0f);
                pivot.localPosition = new Vector3(0f, 0.8f - 0.25f * tuck, 0f);
                pivot.localScale = Vector3.one;
                legL.localRotation = legLRest * Quaternion.Euler(-75f * tuck, 0f, 0f);
                legR.localRotation = legRRest * Quaternion.Euler(-75f * tuck, 0f, 0f);
                if (kneeLJoint != null) kneeLJoint.localRotation = kneeLRest * Quaternion.Euler(110f * tuck, 0f, 0f);
                if (kneeRJoint != null) kneeRJoint.localRotation = kneeRRest * Quaternion.Euler(110f * tuck, 0f, 0f);
                armL.localRotation = armLRest * Quaternion.Euler(-70f * tuck, 0f, 0f);
                armR.localRotation = armRRest * Quaternion.Euler(-70f * tuck, 0f, 0f);
                if (elbowLJoint != null) elbowLJoint.localRotation = elbowLRest * Quaternion.Euler(-95f * tuck, 0f, 0f);
                if (elbowRJoint != null) elbowRJoint.localRotation = elbowRRest * Quaternion.Euler(-95f * tuck, 0f, 0f);
                spine.localRotation = spineRest * Quaternion.Euler(-30f * tuck, 0f, 0f);
            }
            else
            {
                pivot.localRotation = Quaternion.identity;
                pivot.localPosition = new Vector3(0f, 0.8f, 0f);
                // squash and stretch around the feet
                pivot.localScale = new Vector3(1f / Mathf.Sqrt(squash), squash, 1f / Mathf.Sqrt(squash));
                pivot.localPosition = new Vector3(0f, 0.8f - 0.8f * (1f - squash), 0f);
            }
        }

        // Blinks now and then.
        void AnimateBlink(float dt)
        {
            if (eyes.Count == 0)
                return;

            nextBlink -= dt;
            if (nextBlink <= 0f)
            {
                blinkTime = 0.14f;
                nextBlink = Random.Range(2.2f, 5.5f);
            }

            float closed = 0f;
            if (blinkTime > 0f)
            {
                blinkTime -= dt;
                closed = Mathf.Sin(Mathf.Clamp01(1f - blinkTime / 0.14f) * Mathf.PI);
            }

            for (int i = 0; i < eyes.Count; i++)
            {
                Vector3 scale = eyeRestScale[i];
                scale.z *= 1f - 0.9f * closed;
                eyes[i].localScale = scale;
            }
        }

        // Hair, hats and backpacks lag behind the movement and settle again (spring).
        void AnimateSecondary(float dt, float s, float c)
        {
            Vector3 position = transform.position;
            Vector3 velocity = dt > 0f ? (position - lastPosition) / dt : Vector3.zero;
            lastPosition = position;
            Vector3 local = transform.InverseTransformDirection(velocity);
            local = Vector3.ClampMagnitude(local, 8f);

            // target tilt: against the movement, plus a bounce on every step
            float targetPitch = Mathf.Clamp(local.z * 2.2f, -14f, 14f) + c * 3f * walkBlend;
            float targetRoll = Mathf.Clamp(-local.x * 2.2f, -12f, 12f);
            secondaryVelocity += (new Vector2(targetPitch, targetRoll) - secondary) * dt * 90f;
            secondaryVelocity *= Mathf.Exp(-dt * 9f);
            secondary += secondaryVelocity * dt;

            foreach (var pair in parts)
            {
                if (!pair.Value.activeSelf)
                    continue;

                float k = pair.Key.StartsWith("Backpack_") ? 0.5f : pair.Key.StartsWith("Hat_") ? 0.6f : 1f;
                Quaternion rest = partRest[pair.Key];
                pair.Value.transform.localRotation = rest * Quaternion.Euler(secondary.x * k * 0.5f, secondary.y * k * 0.4f, 0f);
            }
        }

        // Kicks the weapon arm back a bit. Call when the weapon fires.
        public void Recoil() => recoil = 1f;

        // A short jolt when the character is hit.
        public void Flinch() => flinch = 1f;

        // 0..1 while the dodge roll runs, negative when not rolling.
        public void SetDodgeProgress(float progress) => dodgeProgress = progress;

        public void SetDead(bool value)
        {
            dead = value;
            if (!value)
                fall = 0f;
        }

        public Transform Pivot => pivot;
    }
}
