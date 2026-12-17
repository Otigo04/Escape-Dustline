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
        const float ArmForward = -90f;
        const float ArmReady = -28f;
        const float WalkSwing = 38f;

        Transform pivot;
        Transform character;
        Transform pelvis, spine, head, armL, armR, legL, legR, handHold;
        Quaternion pelvisRest, spineRest, headRest, armLRest, armRRest, legLRest, legRRest;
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

            pelvisRest = pelvis.localRotation; pelvisRestPos = pelvis.localPosition;
            spineRest = spine.localRotation; headRest = head.localRotation;
            armLRest = armL.localRotation; armRRest = armR.localRotation;
            legLRest = legL.localRotation; legRRest = legR.localRotation;

            foreach (Transform t in character.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.StartsWith("Hair_") || n.StartsWith("Hat_") || n.StartsWith("Backpack_"))
                    parts[n] = t.gameObject;
            }

            // every renderer gets its own material instance so colors can differ per character
            foreach (Renderer r in character.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = new Material(r.sharedMaterial) { name = r.sharedMaterial.name };
                renderers.Add(r);
            }

            foreach (GameObject part in parts.Values)
                part.SetActive(false);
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

        // speed01: 0 standing, 1 full run speed.
        public void Tick(float dt, float speed01, bool aiming, bool armed)
        {
            if (pelvis == null)
                return;

            walkBlend = Mathf.MoveTowards(walkBlend, Mathf.Clamp01(speed01), dt * 8f);
            walkPhase += dt * (5.5f + 5f * walkBlend);
            aimBlend = Mathf.MoveTowards(aimBlend, aiming ? 1f : 0f, dt * 9f);
            recoil = Mathf.MoveTowards(recoil, 0f, dt * 9f);
            breathe += dt * 2f;

            float swing = Mathf.Sin(walkPhase) * WalkSwing * walkBlend;
            float bounce = Mathf.Abs(Mathf.Cos(walkPhase)) * 0.045f * walkBlend;
            float breath = Mathf.Sin(breathe) * 0.012f * (1f - walkBlend);

            pelvis.localPosition = pelvisRestPos + new Vector3(0f, 0f, bounce + breath);
            pelvis.localRotation = pelvisRest * Quaternion.Euler(0f, 0f, Mathf.Sin(walkPhase) * 3f * walkBlend);
            legL.localRotation = legLRest * Quaternion.Euler(swing, 0f, 0f);
            legR.localRotation = legRRest * Quaternion.Euler(-swing, 0f, 0f);

            float lean = 6f * walkBlend;
            spine.localRotation = spineRest * Quaternion.Euler(-lean - recoil * 4f, 0f, 0f);
            head.localRotation = headRest * Quaternion.Euler(lean * 0.5f + Mathf.Sin(breathe * 0.7f) * 1.5f, 0f, 0f);

            // arms: swing while walking, weapon arm raises when aiming
            float armSwingL = -swing * 0.8f;
            float armSwingR = swing * 0.8f * (armed ? 0.25f : 1f);
            float rightBase = armed ? Mathf.Lerp(ArmReady, ArmForward, aimBlend) : 0f;
            float leftBase = armed ? Mathf.Lerp(ArmReady * 0.6f, ArmForward * 0.85f, aimBlend) : 0f;
            armR.localRotation = armRRest * Quaternion.Euler(rightBase + armSwingR + recoil * 14f, 0f, 0f);
            armL.localRotation = armLRest * Quaternion.Euler(leftBase + armSwingL * (armed ? 0.3f : 1f), 0f, armed ? -aimBlend * 8f : 0f);

            // roll and fall use the pivot
            if (dead)
            {
                fall = Mathf.MoveTowards(fall, 1f, dt * 2.2f);
                pivot.localRotation = Quaternion.Euler(-90f * fall, 0f, 0f);
                pivot.localPosition = new Vector3(0f, Mathf.Lerp(0.8f, 0.25f, fall), 0f);
            }
            else if (dodgeProgress >= 0f)
            {
                pivot.localRotation = Quaternion.Euler(360f * Mathf.SmoothStep(0f, 1f, dodgeProgress), 0f, 0f);
                pivot.localPosition = new Vector3(0f, 0.8f - 0.2f * Mathf.Sin(dodgeProgress * Mathf.PI), 0f);
            }
            else
            {
                pivot.localRotation = Quaternion.identity;
                pivot.localPosition = new Vector3(0f, 0.8f, 0f);
            }
        }

        // Kicks the weapon arm back a bit. Call when the weapon fires.
        public void Recoil() => recoil = 1f;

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
