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
        public const float ModelScale = 1.1f;

        // Height of the pelvis in model units: the pivot for rolling and falling.
        const float PivotY = 0.77f;

        // Longest half step of the walk cycle (model units).
        const float MaxHalfStride = 0.30f;
        // share of the walk cycle a foot spends on the ground
        const float StanceShare = 0.58f;

        Transform pivot;
        Transform character;
        Transform pelvis, spine, head, armL, armR, legL, legR, handHold;
        Transform kneeLJoint, kneeRJoint, elbowLJoint, elbowRJoint, footLJoint, footRJoint;
        Quaternion pelvisRest, spineRest, headRest, armLRest, armRRest, legLRest, legRRest;
        Quaternion kneeLRest, kneeRRest, elbowLRest, elbowRRest, footLRest, footRRest;
        float thighLength = 0.32f, shinLength = 0.29f;
        float cadence;
        Vector3 planarVelocity;
        readonly HashSet<string> extras = new HashSet<string>();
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
            pivot.localPosition = new Vector3(0f, PivotY, 0f);

            GameObject instance = Instantiate(model, pivot);
            instance.name = "Character";
            character = instance.transform;
            character.localPosition = new Vector3(0f, -PivotY, 0f);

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
            footLJoint = FindOptional("FootL"); footRJoint = FindOptional("FootR");
            if (footLJoint != null) footLRest = footLJoint.localRotation;
            if (footRJoint != null) footRRest = footRJoint.localRotation;
            if (kneeLJoint != null && footLJoint != null)
            {
                thighLength = kneeLJoint.localPosition.magnitude;
                shinLength = footLJoint.localPosition.magnitude;
            }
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
                if (n.StartsWith("Hair_") || n.StartsWith("Hat_") || n.StartsWith("Backpack_") || n.StartsWith("Extra_"))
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
            foreach (string extra in extras)
                if (parts.TryGetValue(extra, out GameObject extraPart))
                    extraPart.SetActive(true);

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

        // Extra clothes and props for NPCs ("Extra_Beard", "Extra_Apron" ...). They stay on through Apply().
        public void SetExtras(params string[] names)
        {
            extras.Clear();
            foreach (string n in names)
                extras.Add(n);
            foreach (var pair in parts)
                if (pair.Key.StartsWith("Extra_"))
                    pair.Value.SetActive(extras.Contains(pair.Key));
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
            // exponential easing: starts and stops without a visible corner
            walkBlend = Mathf.Lerp(walkBlend, Mathf.Clamp01(speed01), 1f - Mathf.Exp(-dt * 9f));
            if (Mathf.Abs(walkBlend - Mathf.Clamp01(speed01)) < 0.003f)
                walkBlend = Mathf.Clamp01(speed01);
            // real speed of the owner: the legs follow it, so the feet do not slide much
            Vector3 world = transform.position;
            planarVelocity = dt > 0f ? (world - lastPosition) / dt : Vector3.zero;
            planarVelocity.y = 0f;
            lastPosition = world;
            float vModel = Mathf.Min(planarVelocity.magnitude, 9f) / ModelScale;
            float wantedCadence = Mathf.Clamp(1.25f + 0.32f * vModel, 1.25f, 2.6f);
            cadence = cadence <= 0f ? wantedCadence : Mathf.Lerp(cadence, wantedCadence, 1f - Mathf.Exp(-dt * 5f));
            // stance lasts longer than the swing (a walk, not a hop): the stance foot moves back at body speed
            float halfStride = Mathf.Clamp(vModel * StanceShare / (2f * cadence), 0.05f, MaxHalfStride);
            walkPhase += dt * cadence * Mathf.PI * 2f * Mathf.Clamp01(walkBlend * 5f);
            aimBlend = Mathf.MoveTowards(aimBlend, aiming ? 1f : 0f, dt * 9f);
            recoil = Mathf.MoveTowards(recoil, 0f, dt * 7f);
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 5f);
            breathe += dt * 2.1f;

            float idle = 1f - walkBlend;
            // s: how far the left leg is behind (like a sine), c: weight on the left foot, both from the walk phase
            float s = -Mathf.Cos(walkPhase);
            float c = Mathf.Sin(walkPhase);

            // lean into turns (from how fast the owner rotates) and into the run direction
            float yaw = transform.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) / Mathf.Max(dt, 0.001f);
            lastYaw = yaw;
            turnLean = Mathf.Lerp(turnLean, Mathf.Clamp(yawRate * 0.04f, -9f, 9f), dt * 8f);

            // legs: two-bone IK keeps the feet on the ground while the hips move
            float stanceTotal = thighLength + shinLength;
            float unitL = Mathf.Repeat(walkPhase / (Mathf.PI * 2f), 1f);
            float unitR = Mathf.Repeat(walkPhase / (Mathf.PI * 2f) + 0.5f, 1f);
            LegTarget(unitL, halfStride, out float fL, out float liftL, out float toeL, out bool stanceL);
            LegTarget(unitR, halfStride, out float fR, out float liftR, out float toeR, out bool stanceR);
            // the hip has to be as low as the farthest reaching foot on the ground needs (continuous at the hand-over)
            float stanceF = Mathf.Max(stanceL ? Mathf.Abs(fL) : 0f, stanceR ? Mathf.Abs(fR) : 0f);
            float reach = stanceTotal * 0.985f;
            float walkDip = -(stanceTotal - Mathf.Sqrt(Mathf.Max(reach * reach - stanceF * stanceF, 0.04f))) * 0.85f - 0.012f;
            float standDip = -0.055f * aimBlend;
            float dip = Mathf.Lerp(standDip, walkDip, walkBlend);

            // body: sway towards the standing foot, small breathing and weight shift when idle
            float sway = c * 0.018f * walkBlend;
            float breath = Mathf.Sin(breathe) * 0.008f * idle;
            float shift = Mathf.Sin(time * 0.7f) * 0.012f * idle;
            pelvis.localPosition = pelvisRestPos + new Vector3(sway + shift, 0f, dip + breath - flinch * 0.02f);
            pelvis.localRotation = pelvisRest * Quaternion.Euler(0f, -s * 2.5f * walkBlend + shift * 40f, s * 7f * walkBlend);

            float standL = 0.10f * aimBlend, standR = -0.12f * aimBlend;
            float targetFL = Mathf.Lerp(standL, fL, walkBlend), targetFR = Mathf.Lerp(standR, fR, walkBlend);
            float stance = aimBlend * 7f;
            SolveLeg(legL, kneeLJoint, footLJoint, legLRest, kneeLRest, footLRest, targetFL, stanceTotal + dip - liftL * walkBlend, stance, toeL * walkBlend);
            SolveLeg(legR, kneeRJoint, footRJoint, legRRest, kneeRRest, footRRest, targetFR, stanceTotal + dip - liftR * walkBlend, -stance, toeR * walkBlend);

            float aimBack = aimBlend * 4f;
            float lean = 9f * walkBlend;
            float twist = -s * 8f * walkBlend * (1f - aimBlend * 0.7f);
            spine.localRotation = spineRest * Quaternion.Euler(-lean + aimBack - recoil * 5f + flinch * 14f + Mathf.Sin(breathe) * 0.9f * idle,
                turnLean * 0.5f + s * 1.5f * walkBlend, twist);
            head.localRotation = headRest * Quaternion.Euler(lean * 0.45f - aimBack * 0.6f - flinch * 6f + Mathf.Sin(time * 0.9f) * 1.2f * idle,
                -turnLean * 0.3f, s * 3.5f * walkBlend - twist * 0.8f + Mathf.Sin(time * 0.43f) * 5f * idle * (1f - aimBlend));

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
            float elbowL = -(10f + (0.5f - 0.5f * s) * 34f * walkBlend) - (armed ? 28f + aimBlend * 18f : 0f);
            float elbowR = -(10f + (0.5f + 0.5f * s) * 34f * walkBlend * armedDamp) - (armed ? 14f * (1f - aimBlend) : 0f) + recoil * 10f;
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
                pivot.localPosition = new Vector3(0f, Mathf.Lerp(PivotY, 0.25f, fall), 0f);
                pivot.localScale = Vector3.one;
                if (kneeLJoint != null) kneeLJoint.localRotation = kneeLRest * Quaternion.Euler(20f * fall, 0f, 0f);
                RestFeet();
                legL.localRotation = legLRest * Quaternion.Euler(0f, 12f * fall, 0f);
                legR.localRotation = legRRest * Quaternion.Euler(0f, -10f * fall, 0f);
                armL.localRotation = armLRest * Quaternion.Euler(0f, 40f * fall, 0f);
                armR.localRotation = armRRest * Quaternion.Euler(0f, -40f * fall, 0f);
            }
            else if (dodgeProgress >= 0f)
            {
                float tuck = Mathf.Sin(dodgeProgress * Mathf.PI);
                pivot.localRotation = Quaternion.Euler(360f * Mathf.SmoothStep(0f, 1f, dodgeProgress), 0f, 0f);
                pivot.localPosition = new Vector3(0f, PivotY - 0.25f * tuck, 0f);
                pivot.localScale = Vector3.one;
                legL.localRotation = legLRest * Quaternion.Euler(-75f * tuck, 0f, 0f);
                legR.localRotation = legRRest * Quaternion.Euler(-75f * tuck, 0f, 0f);
                if (kneeLJoint != null) kneeLJoint.localRotation = kneeLRest * Quaternion.Euler(110f * tuck, 0f, 0f);
                if (kneeRJoint != null) kneeRJoint.localRotation = kneeRRest * Quaternion.Euler(110f * tuck, 0f, 0f);
                RestFeet();
                armL.localRotation = armLRest * Quaternion.Euler(-70f * tuck, 0f, 0f);
                armR.localRotation = armRRest * Quaternion.Euler(-70f * tuck, 0f, 0f);
                if (elbowLJoint != null) elbowLJoint.localRotation = elbowLRest * Quaternion.Euler(-95f * tuck, 0f, 0f);
                if (elbowRJoint != null) elbowRJoint.localRotation = elbowRRest * Quaternion.Euler(-95f * tuck, 0f, 0f);
                spine.localRotation = spineRest * Quaternion.Euler(-30f * tuck, 0f, 0f);
            }
            else
            {
                pivot.localRotation = Quaternion.identity;
                pivot.localPosition = new Vector3(0f, PivotY, 0f);
                // squash and stretch around the feet
                pivot.localScale = new Vector3(1f / Mathf.Sqrt(squash), squash, 1f / Mathf.Sqrt(squash));
                pivot.localPosition = new Vector3(0f, PivotY - PivotY * (1f - squash), 0f);
            }
        }

        void RestFeet()
        {
            if (footLJoint != null) footLJoint.localRotation = footLRest;
            if (footRJoint != null) footRJoint.localRotation = footRRest;
        }

        // Where one foot should be: forward distance from the hip (f), height above the ground (lift) and toe angle.
        // The first half of the cycle is the stance (foot slides back on the ground), the second half the swing.
        static void LegTarget(float unit, float stride, out float f, out float lift, out float toe, out bool stance)
        {
            if (unit < StanceShare)
            {
                float t = unit / StanceShare;
                f = stride * (1f - 2f * t);
                lift = 0f;
                stance = true;
                // heel strike (toe up) settles flat, then the heel rises for the push-off
                float settle = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.2f));
                float push = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.55f) / 0.45f));
                toe = Mathf.Lerp(-14f, 0f, settle) + 28f * push;
            }
            else
            {
                float t = (unit - StanceShare) / (1f - StanceShare);
                // Hermite curve: leaves the ground moving back at stance speed, swings forward, lands moving back again,
                // so the foot never jerks at lift-off or heel strike
                float m = -2f * stride * (1f - StanceShare) / StanceShare;
                float t2 = t * t, t3 = t2 * t;
                f = (2f * t3 - 3f * t2 + 1f) * -stride + (t3 - 2f * t2 + t) * m + (-2f * t3 + 3f * t2) * stride + (t3 - t2) * m;
                lift = (0.07f + 0.12f * stride) * Mathf.Sin(t * Mathf.PI);
                stance = false;
                toe = Mathf.Lerp(28f, -14f, Mathf.SmoothStep(0f, 1f, t));
            }
        }

        // Two-bone IK in the leg's plane. f: foot position forward of the hip, d: distance down to the ankle.
        void SolveLeg(Transform leg, Transform knee, Transform foot, Quaternion legRest, Quaternion kneeRest, Quaternion footRest,
            float f, float d, float roll, float toe)
        {
            float l1 = thighLength, l2 = shinLength;
            float distance = Mathf.Sqrt(f * f + d * d);
            float clamped = Mathf.Clamp(distance, Mathf.Abs(l1 - l2) + 0.02f, (l1 + l2) * 0.998f);
            float interior = Mathf.Acos(Mathf.Clamp((l1 * l1 + l2 * l2 - clamped * clamped) / (2f * l1 * l2), -1f, 1f));
            float beta = Mathf.Acos(Mathf.Clamp((l1 * l1 + clamped * clamped - l2 * l2) / (2f * l1 * clamped), -1f, 1f));
            float alpha = Mathf.Atan2(-f, d);
            float hip = (alpha - beta) * Mathf.Rad2Deg;
            float kneeBend = (Mathf.PI - interior) * Mathf.Rad2Deg;

            leg.localRotation = legRest * Quaternion.Euler(hip, roll, 0f);
            if (knee != null) knee.localRotation = kneeRest * Quaternion.Euler(kneeBend, 0f, 0f);
            // keep the sole level with the ground, tilted only by the toe angle
            if (foot != null) foot.localRotation = footRest * Quaternion.Euler(-(hip + kneeBend) + toe, 0f, 0f);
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
            Vector3 local = transform.InverseTransformDirection(planarVelocity);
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
