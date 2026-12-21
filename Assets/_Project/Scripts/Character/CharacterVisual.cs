using System.Collections.Generic;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Dustline.Characters
{
    // The look and the animation of a character (player, NPC, enemy, preview).
    // The model comes from Blender (Assets/_Project/Art/Models/Character.fbx, tools/blender/char5.py): chunky rigid parts on a skeleton, plus parts that are switched by name.
    // Hair, hats, backpacks and extras are switched by name, colors come from the materials' names (tools/blender/make_character.py).
    // The movement itself is keyed in Blender (tools/blender/char_anim.py) and played here through a PlayableGraph:
    // idle / walk / run clips are blended by speed, each in three stances (hands free, weapon carried, aiming),
    // plus dodge roll and death. Walk and run share one phase, so the feet stay in step with the ground while the gait changes.
    // Code adds only small things on top: lean into turns, weapon recoil, hit flinch, blinking and the lag of hair, hats and packs.
    public class CharacterVisual : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // The model is a bit larger in the game so characters read well from the isometric camera.
        public const float ModelScale = 1.1f;

        // Distance one full walk / run cycle (two steps) covers, in world units. From the keyed stride (tools/blender/char_anim.py).
        // Character v5 has legs at 75 % of v4, so the keyed stride is 75 % as well (char_anim.configure(0.75)).
        const float WalkCycleDistance = 0.677f * ModelScale;
        const float RunCycleDistance = 1.765f * ModelScale;
        // How much longer than the keyed stride one cycle is played (1 = no sliding).
        const float WalkSlide = 1.4f, RunSlide = 1.25f;
        // Speed range (world units per second) in which idle fades into walk, and walk into run.
        const float IdleToWalkFrom = 0.10f, IdleToWalkTo = 0.50f;
        const float WalkToRunFrom = 2.7f, WalkToRunTo = 3.9f;

        static readonly string[] Gaits = { "Idle", "Walk", "Run" };
        static readonly string[] Stances = { "U", "A", "Aim" };
        const int RollInput = 9, DeathInput = 10, SearchInput = 11;

        Transform character;
        Transform spine, chest, head, armR, handHold;
        Animator animator;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable[] playables;
        float[] clipLength;
        bool graphReady;

        readonly HashSet<string> extras = new HashSet<string>();
        readonly List<Transform> eyes = new List<Transform>();
        readonly List<Vector3> eyeRestScale = new List<Vector3>();
        readonly List<int> eyeUpAxis = new List<int>();
        readonly Dictionary<string, Quaternion> partRest = new Dictionary<string, Quaternion>();
        readonly Dictionary<string, GameObject> parts = new Dictionary<string, GameObject>();
        readonly List<Renderer> renderers = new List<Renderer>();
        // all visible parts as one skinned mesh (CharacterBake), rebuilt when the look changes
        SkinnedMeshRenderer baked;
        GameObject weaponInstance;
        Quaternion handHoldBind;

        Vector3 lastPosition;
        Vector3 planarVelocity;
        float speed;
        float lastYaw, turnLean;
        float nextBlink = 2f, blinkTime;
        Vector2 secondary, secondaryVelocity;

        float idlePhase, gaitPhase;
        float stanceCarry, stanceAim;
        float recoil, flinch;
        float dodgeProgress = -1f;
        float deathTime;
        bool dead;
        bool searching;
        string gearPack;
        Color gearPackColor = Color.white;
        float searchWeight, searchTime;

        public Transform HandHold => handHold;
        // bones for attachments (enemy armor plates, tier marks)
        public Transform Chest => chest;
        public Transform Head => head;

        // The tip of the barrel of the weapon in the hand (empty "MuzzlePoint" in the weapon model), null without a weapon.
        public Transform Muzzle { get; private set; }

        // Roads, paving and building floors are drawn up to 2 cm above the ground everybody walks on (MapFloor.Top): the
        // soles go there, or the feet sink into every floor.
        const float FloorAbove = Dustline.Raid.MapFloor.Top;

        // Instantiates the character model below parent and returns the component.
        public static CharacterVisual Create(GameObject characterModel, Transform parent)
        {
            var holder = new GameObject("Character Visual");
            holder.transform.SetParent(parent, false);
            holder.transform.localScale = Vector3.one * ModelScale;
            // the feet go to the bottom of the owner's CharacterController (which floats by its skin width above the floor);
            // the soles reach 1 cm under the model's zero
            var controller = parent.GetComponentInParent<CharacterController>();
            float feet = controller != null ? controller.center.y - controller.height * 0.5f - controller.skinWidth : 0f;
            holder.transform.localPosition = new Vector3(0f, feet - 0.012f + FloorAbove, 0f);
            var visual = holder.AddComponent<CharacterVisual>();
            visual.Build(characterModel);
            return visual;
        }

        void Build(GameObject model)
        {
            GameObject instance = Instantiate(model, transform);
            instance.name = "Character";
            character = instance.transform;

            spine = Find("Spine");
            chest = Find("Chest");
            head = Find("Head");
            armR = Find("ArmR");
            handHold = Find("HandHold");
            // the weapon is aligned to the hand in the bind pose (arm hanging down), the animation then raises it
            handHoldBind = Quaternion.Inverse(transform.rotation) * handHold.rotation;
            lastPosition = transform.position;
            lastYaw = transform.eulerAngles.y;

            foreach (Transform t in character.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.StartsWith("Hair_") || n.StartsWith("Hat_") || n.StartsWith("Backpack_") || n.StartsWith("Extra_"))
                {
                    parts[n] = t.gameObject;
                    partRest[n] = t.localRotation;
                }
                else if (n.StartsWith("Eye"))
                {
                    eyes.Add(t);
                    eyeRestScale.Add(t.localScale);
                    eyeUpAxis.Add(UpAxis(t));
                }
            }

            // every renderer gets its own material instances so colors can differ per character
            foreach (Renderer r in character.GetComponentsInChildren<Renderer>(true))
            {
                Material[] shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    var m = new Material(shared[i]) { name = shared[i].name };
                    // matte look: no white highlights on hair and clothes
                    if (m.name != "Mat_Glass" && m.HasProperty("_Smoothness"))
                    {
                        m.SetFloat("_Smoothness", 0.08f);
                        m.SetFloat("_SpecularHighlights", 0f);
                        m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    }
                    shared[i] = m;
                }
                r.sharedMaterials = shared;
                if (r is SkinnedMeshRenderer skinned)
                    skinned.updateWhenOffscreen = true;
                renderers.Add(r);
            }

            foreach (GameObject part in parts.Values)
                part.SetActive(false);

            BuildGraph(instance);
        }

        // Which local axis of t points most upwards (the blink squashes the eye along it).
        int UpAxis(Transform t)
        {
            Vector3 up = character.up;
            float x = Mathf.Abs(Vector3.Dot(t.right, up)), y = Mathf.Abs(Vector3.Dot(t.up, up)), z = Mathf.Abs(Vector3.Dot(t.forward, up));
            return x > y && x > z ? 0 : y > z ? 1 : 2;
        }

        void BuildGraph(GameObject instance)
        {
            var set = Resources.Load<CharacterClipSet>("CharacterClips");
            animator = instance.GetComponent<Animator>();
            if (set == null || animator == null)
            {
                Debug.LogError("Character animation is missing: run Dustline > Build Character Clips.", this);
                return;
            }

            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Character " + name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, SearchInput + 1);
            playables = new AnimationClipPlayable[SearchInput + 1];
            clipLength = new float[SearchInput + 1];
            for (int g = 0; g < 3; g++)
                for (int s = 0; s < 3; s++)
                    AddClip(set, g * 3 + s, Gaits[g] + "_" + Stances[s]);
            AddClip(set, RollInput, "Roll");
            AddClip(set, DeathInput, "Death");
            AddClip(set, SearchInput, "Search");

            var output = AnimationPlayableOutput.Create(graph, "Character", animator);
            output.SetSourcePlayable(mixer);
            graph.Play();
            graphReady = true;
        }

        void AddClip(CharacterClipSet set, int index, string clipName)
        {
            AnimationClip clip = set.Get(clipName);
            if (clip == null)
            {
                Debug.LogError($"Character clip '{clipName}' is missing.", this);
                clip = new AnimationClip();
            }

            AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetSpeed(0.0);
            playable.SetApplyFootIK(false);
            graph.Connect(playable, 0, mixer, index);
            mixer.SetInputWeight(index, 0f);
            playables[index] = playable;
            clipLength[index] = Mathf.Max(clip.length, 0.01f);
        }

        void OnDestroy()
        {
            if (graph.IsValid())
                graph.Destroy();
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
            Transform t = FindOptional(n);
            if (t != null)
                return t;

            Debug.LogError($"Character model has no '{n}'.", this);
            return transform;
        }

        // ----- Look -----

        // A carried backpack (the item) replaces the cosmetic one while it is worn. Empty name = none.
        public void SetGearPack(string modelName, Color color)
        {
            gearPack = modelName;
            gearPackColor = color;
        }

        public void Apply(Appearance look, CosmeticCatalog catalog)
        {
            if (look == null)
                look = new Appearance();

            CosmeticDefinition hair = Lookup(catalog, look.hair);
            CosmeticDefinition hat = Lookup(catalog, look.hat);
            CosmeticDefinition top = Lookup(catalog, look.top);
            CosmeticDefinition pants = Lookup(catalog, look.pants);

            foreach (var pair in parts)
                pair.Value.SetActive(false);
            // hair that would poke through the hat stays hidden under it
            if (!HairHiddenBy(hair, hat))
                Show(hair);
            Show(hat);
            // a backpack is only seen when one is worn as gear (no cosmetic one)
            bool carried = !string.IsNullOrEmpty(gearPack) && parts.ContainsKey(gearPack);
            if (carried)
                parts[gearPack].SetActive(true);
            foreach (string extra in extras)
                if (parts.TryGetValue(extra, out GameObject extraPart))
                    extraPart.SetActive(true);

            Color skin = CharacterPalette.Skin(look.skinTone);
            Color hairColor = CharacterPalette.Hair(look.hairColor);
            Color topColor = top != null ? top.Color : new Color(0.55f, 0.57f, 0.6f);
            Color pantsColor = pants != null ? pants.Color : new Color(0.3f, 0.33f, 0.38f);

            foreach (Renderer r in renderers)
            {
                foreach (Material m in r.sharedMaterials)
                {
                    Color? tint = null;
                    switch (m.name)
                    {
                        case "Mat_Skin": tint = skin; break;
                        case "Mat_Top": tint = topColor; break;
                        case "Mat_Pants": tint = pantsColor; break;
                        case "Mat_Hair": tint = hairColor; break;
                        case "Mat_Acc1":
                            if (IsUnder(r.transform, "Hat_") && hat != null) tint = hat.Color;
                            else if (IsUnder(r.transform, "Backpack_") && carried) tint = gearPackColor;
                            break;
                    }

                    if (tint.HasValue)
                        m.SetColor(BaseColorId, tint.Value);
                }
            }

            Rebake();
            // keep damage flashes in step with the new colors
            GetComponentInParent<Dustline.Combat.HitFlash>()?.Refresh();
        }

        // Fifty parts would be fifty draw calls; in the game they are drawn as one skinned mesh. The editor keeps the
        // single parts (previews and portraits render outside Play Mode).
        void Rebake()
        {
            if (Application.isPlaying)
                baked = CharacterBake.Bake(character, renderers, baked);
        }

        // Which hair does not fit under which hat: the spikes of the mohawk and the bun stick out of every hat, the closed
        // hats (helmet, beanie) leave no room for any hair but the long one hanging out behind. Goggles sit on the forehead
        // and leave the hair alone.
        public static bool HairHiddenBy(CosmeticDefinition hair, CosmeticDefinition hat)
        {
            if (hair == null || hat == null || string.IsNullOrEmpty(hair.ModelName) || string.IsNullOrEmpty(hat.ModelName))
                return false;

            string h = hair.ModelName, t = hat.ModelName;
            if (t == "Hat_Goggles")
                return false;

            if (h == "Hair_Mohawk" || h == "Hair_Bun")
                return true;

            return (t == "Hat_Helmet" || t == "Hat_Beanie") && h != "Hair_Long";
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
            Rebake();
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
            Muzzle = null;

            if (weaponModel == null || handHold == null)
                return;

            weaponInstance = Instantiate(weaponModel, handHold);
            weaponInstance.SetActive(!searching);
            foreach (Transform t in weaponInstance.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "MuzzlePoint")
                {
                    Muzzle = t;
                    break;
                }
            }

            // the gun's parts as one mesh too
            if (Application.isPlaying)
                CharacterBake.Bake(weaponInstance.transform, new List<Renderer>(weaponInstance.GetComponentsInChildren<Renderer>(true)), null);

            Quaternion modelRotation = weaponInstance.transform.localRotation;
            weaponInstance.transform.localPosition = Vector3.zero;
            // In the bind pose the arm hangs down, so the gun points down along the arm. The animation raises the arm and the gun with it.
            weaponInstance.transform.localRotation = Quaternion.Inverse(handHoldBind) * Quaternion.Euler(90f, 0f, 0f) * modelRotation;
        }

        // ----- Animation -----

        // speed01 is not used for the gait any more: the speed is measured from the movement itself, so the feet never slide.
        // aiming: weapon raised (only matters with armed). armed: a weapon is carried.
        public void Tick(float dt, float speed01, bool aiming, bool armed)
        {
            if (!graphReady || !graph.IsValid())
                return;

            // real speed of the owner, smoothed a little
            Vector3 world = transform.position;
            planarVelocity = dt > 0f ? (world - lastPosition) / dt : Vector3.zero;
            planarVelocity.y = 0f;
            lastPosition = world;
            float measured = Mathf.Min(planarVelocity.magnitude, 9f);
            speed = Mathf.Lerp(speed, measured, 1f - Mathf.Exp(-dt * 12f));
            if (speed < 0.02f)
                speed = 0f;

            // gait weights from the speed
            float moving = Smooth(IdleToWalkFrom, IdleToWalkTo, speed);
            float run = Smooth(WalkToRunFrom, WalkToRunTo, speed);
            float[] gait = { 1f - moving, moving * (1f - run), moving * run };
            // The legs are short for the speed, so the keyed stride would make 5 to 7 steps per second. The cycle is played
            // slower than the stride asks for: the feet slide a little on the ground, but the gait stays calm.
            float cycleDistance = Mathf.Lerp(WalkCycleDistance * WalkSlide, RunCycleDistance * RunSlide, run);
            float hz = Mathf.Min(speed / cycleDistance, 3.2f);
            gaitPhase = Mathf.Repeat(gaitPhase + hz * dt, 1f);
            idlePhase = Mathf.Repeat(idlePhase + dt / clipLength[0], 1f);

            // stance: hands free, weapon carried, weapon raised
            float wantCarry = armed && !aiming ? 1f : 0f;
            float wantAim = armed && aiming ? 1f : 0f;
            stanceCarry = Mathf.MoveTowards(stanceCarry, wantCarry, dt * 6f);
            stanceAim = Mathf.MoveTowards(stanceAim, wantAim, dt * 6f);
            float[] stance = { Mathf.Max(0f, 1f - stanceCarry - stanceAim), stanceCarry, stanceAim };

            // dodge roll and death override the rest
            float rollWeight = 0f, deathWeight = 0f;
            if (dead)
            {
                // unscaled: the raid freezes time on the death screen, the fall must still finish
                deathTime += Mathf.Max(dt, Time.unscaledDeltaTime);
                deathWeight = Mathf.Clamp01(deathTime / 0.10f);
            }
            else
            {
                deathTime = 0f;
                if (dodgeProgress >= 0f)
                    rollWeight = Mathf.Clamp01(Mathf.Min(dodgeProgress / 0.06f, (1f - dodgeProgress) / 0.06f));
            }

            // searching: crouched, rummaging; blends in and out, roll and death win
            searchWeight = Mathf.MoveTowards(searchWeight, searching && !dead && dodgeProgress < 0f ? 1f : 0f, dt * 6f);
            searchTime += dt;
            float rest = (1f - deathWeight) * (1f - rollWeight) * (1f - searchWeight);
            for (int g = 0; g < 3; g++)
            {
                float phase = g == 0 ? idlePhase : gaitPhase;
                for (int s = 0; s < 3; s++)
                {
                    int i = g * 3 + s;
                    float weight = gait[g] * stance[s] * rest;
                    mixer.SetInputWeight(i, weight);
                    if (weight > 0.0005f)
                        playables[i].SetTime(phase * clipLength[i]);
                }
            }

            mixer.SetInputWeight(SearchInput, searchWeight * (1f - deathWeight) * (1f - rollWeight));
            if (searchWeight > 0f)
                playables[SearchInput].SetTime(Mathf.Repeat(searchTime, clipLength[SearchInput]));
            mixer.SetInputWeight(RollInput, rollWeight * (1f - deathWeight));
            if (rollWeight > 0f)
                playables[RollInput].SetTime(Mathf.Clamp01(dodgeProgress) * clipLength[RollInput]);
            mixer.SetInputWeight(DeathInput, deathWeight);
            if (deathWeight > 0f)
                playables[DeathInput].SetTime(Mathf.Min(deathTime, clipLength[DeathInput]));

            graph.Evaluate(0f);

            recoil = Mathf.MoveTowards(recoil, 0f, dt * 7f);
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 5f);

            float yaw = transform.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) / Mathf.Max(dt, 0.001f);
            lastYaw = yaw;
            turnLean = Mathf.Lerp(turnLean, Mathf.Clamp(yawRate * 0.03f, -7f, 7f), 1f - Mathf.Exp(-dt * 8f));

            AnimateBlink(dt);
            AnimateSecondary(dt, gaitPhase, moving);
        }

        static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

        // Small additions after the clips ran: lean into turns, recoil and flinch.
        void LateUpdate()
        {
            if (!graphReady || dead)
                return;

            Vector3 right = transform.right, forward = transform.forward;
            if (Mathf.Abs(turnLean) > 0.01f)
                spine.rotation = Quaternion.AngleAxis(-turnLean * 0.6f, forward) * spine.rotation;
            if (flinch > 0.001f)
            {
                chest.rotation = Quaternion.AngleAxis(-14f * flinch, right) * chest.rotation;
                head.rotation = Quaternion.AngleAxis(-6f * flinch, right) * head.rotation;
            }

            if (recoil > 0.001f)
            {
                armR.rotation = Quaternion.AngleAxis(-12f * recoil, right) * armR.rotation;
                chest.rotation = Quaternion.AngleAxis(-2.5f * recoil, right) * chest.rotation;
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
                scale[eyeUpAxis[i]] *= 1f - 0.9f * closed;
                eyes[i].localScale = scale;
            }
        }

        // Hair, hats and backpacks lag behind the movement and settle again (spring).
        void AnimateSecondary(float dt, float phase, float moving)
        {
            Vector3 local = transform.InverseTransformDirection(planarVelocity);
            local = Vector3.ClampMagnitude(local, 8f);

            // target tilt: against the movement, plus a small bounce on every step
            float targetPitch = Mathf.Clamp(local.z * 2.0f, -12f, 12f) + Mathf.Sin(phase * Mathf.PI * 4f) * 2f * moving;
            float targetRoll = Mathf.Clamp(-local.x * 2.0f, -10f, 10f);
            secondaryVelocity += (new Vector2(targetPitch, targetRoll) - secondary) * dt * 90f;
            secondaryVelocity *= Mathf.Exp(-dt * 9f);
            secondary += secondaryVelocity * dt;
            Vector3 right = transform.right, forward = transform.forward;

            foreach (var pair in parts)
            {
                if (!pair.Value.activeSelf)
                    continue;

                bool swings = pair.Key.StartsWith("Hair_Long") || pair.Key.StartsWith("Hair_Bun") || pair.Key.StartsWith("Hat_") || pair.Key.StartsWith("Backpack_");
                if (!swings)
                    continue;

                float k = pair.Key.StartsWith("Backpack_") ? 0.5f : pair.Key.StartsWith("Hat_") ? 0.5f : 1f;
                Transform t = pair.Value.transform;
                Quaternion baseRotation = t.parent.rotation * partRest[pair.Key];
                t.rotation = Quaternion.AngleAxis(secondary.x * k * 0.5f, right) * Quaternion.AngleAxis(secondary.y * k * 0.4f, forward) * baseRotation;
            }
        }

        // Kicks the weapon arm back a bit. Call when the weapon fires.
        public void Recoil() => recoil = 1f;

        // A short jolt when the character is hit.
        public void Flinch() => flinch = 1f;

        // 0..1 while the dodge roll runs, negative when not rolling.
        public void SetDodgeProgress(float progress) => dodgeProgress = progress;

        // The character crouches and rummages (container search). The weapon is put out of sight meanwhile.
        public void SetSearching(bool value)
        {
            if (searching == value)
                return;

            searching = value;
            if (value)
                searchTime = 0f;
            if (weaponInstance != null)
                weaponInstance.SetActive(!value);
        }

        public bool IsSearching => searching;

        public void SetDead(bool value)
        {
            dead = value;
            if (!value)
                deathTime = 0f;
        }
    }
}
