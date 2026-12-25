using System.Collections.Generic;
using Dustline.Loot;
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
    // idle / walk / run clips are blended by speed, each in five stances (hands free, pistol carried / aimed, long gun
    // carried / aimed), plus dodge roll, death, searching and a reload layer for the upper body. Walk and run share one
    // phase, and the phase follows the way covered, so the feet stay on the ground while the gait changes.
    // Code adds the rest on top: hips turned to the direction of travel (Footwork), lean, recoil, hit flinch, blinking and
    // the lag of hair, hats and packs. Worn armor is a part of the model as well (GearLooks).
    public class CharacterVisual : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // The model is a bit larger in the game so characters read well from the isometric camera.
        public const float ModelScale = 1.1f;

        // Distance one full walk / run cycle (two steps) covers, in world units: CYCLE_M in tools/blender/char_anim.py.
        // The cycle is played exactly this long, so a standing foot does not slide.
        const float WalkCycleDistance = 0.7241f * ModelScale;
        const float RunCycleDistance = 1.98f * ModelScale;
        const float MaxStepRate = 3.2f;
        // Speed range (world units per second) in which idle fades into walk, and walk into run.
        const float IdleToWalkFrom = 0.08f, IdleToWalkTo = 0.7f;
        const float WalkToRunFrom = 1.3f, WalkToRunTo = 2.9f;
        // Forward lean keyed into the clips (degrees) and the share of it that is left while aiming (GAITS, AIM_LEAN).
        const float WalkLean = 3f, RunLean = 12f, AimLean = 0.35f;
        // From here on the roll is over and the character is getting up: back into the run (ROLL_SPIN_END).
        const float RollOut = 0.8f;
        // The last part of a reload already belongs to the raised weapon.
        const float ReloadOut = 0.9f;
        // The weapon stays up this long after the last shot, so short taps do not make it bob.
        const float AimHold = 0.25f;

        static readonly string[] Gaits = { "Idle", "Walk", "Run" };
        // hands free, pistol carried, pistol aimed, long gun carried, long gun aimed
        static readonly string[] Stances = { "U", "A", "Aim", "L", "LAim" };
        const int StanceCount = 5;
        const int RollInput = 15, DeathInput = 16, SearchInput = 17;
        // body parts that armor can replace
        static readonly string[] Coverable = { "BootL", "BootR", "ToecapL", "ToecapR", "KneepadL", "KneepadR", "ShoulderL", "ShoulderR" };

        Transform character;
        Transform pelvis, spine, chest, head, armL, armR, handHold;
        Animator animator;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationLayerMixerPlayable layers;
        AnimationMixerPlayable reloadMixer;
        AnimationClipPlayable[] playables;
        float[] clipLength;
        readonly AnimationClipPlayable[] reloadClips = new AnimationClipPlayable[2];
        readonly float[] reloadLength = new float[2];
        readonly float[] gait = new float[3];
        readonly float[] stance = new float[StanceCount];
        bool graphReady, reloadReady;

        readonly HashSet<string> extras = new HashSet<string>();
        readonly List<Transform> eyes = new List<Transform>();
        readonly List<Vector3> eyeRestScale = new List<Vector3>();
        readonly List<int> eyeUpAxis = new List<int>();
        readonly Dictionary<string, PartRest> partRest = new Dictionary<string, PartRest>();
        readonly Dictionary<string, GameObject> parts = new Dictionary<string, GameObject>();
        readonly Dictionary<string, GameObject> body = new Dictionary<string, GameObject>();
        // the colors of armor pieces as they come from the model, filled when a piece is worn for the first time
        readonly Dictionary<Renderer, Color[]> gearColors = new Dictionary<Renderer, Color[]>();
        // visible parts that lag behind the movement
        readonly List<(Transform part, Quaternion rest, float amount)> swinging = new List<(Transform, Quaternion, float)>();
        readonly List<Renderer> renderers = new List<Renderer>();
        // all visible parts as one skinned mesh (CharacterBake), rebuilt when the look changes
        SkinnedMeshRenderer baked;
        GameObject weaponInstance;
        Quaternion handHoldBind, handLBind;
        // clips of its own over all of this (bosses), null for everybody else
        CharacterMoves moves;

        // How a switched part hangs on its bone in the bind pose, with the character's axes seen from there.
        struct PartRest
        {
            public Quaternion Rotation;
            public Vector3 Position;
            public Vector3 Forward;     // direction, for turning around it
            public Vector3 Back;        // one metre of the model backwards
        }

        // A worn piece of armor.
        struct Piece
        {
            public string Look;
            public bool Broken;
            // the item's own main color, white for the look as it is
            public Color Own;
        }

        Vector3 lastPosition;
        Vector3 planarVelocity;
        // smoothed world velocity on the ground, and the lean that follows it (x = to the right, y = forward, degrees)
        Vector3 velocity;
        Vector2 tilt;
        float speed;
        Footwork feet;
        float stepWeight;
        Vector3 armLRest, armRRest;
        bool armsShifted;
        float lastYaw, turnLean;
        float nextBlink = 2f, blinkTime;
        Vector2 secondary, secondaryVelocity;

        float idlePhase, gaitPhase;
        float stanceCarry, stanceAim, stanceLong, aimHeld;
        Kick recoil = new Kick(26f), flinch = new Kick(15f);
        float dodgeProgress = -1f;
        float rollTime, rollFade;
        float reloadProgress = -1f;
        float reloadTime, reloadFade;
        bool twoHanded;
        float deathTime;
        bool dead;
        bool searching;
        string gearPack;
        Color gearPackColor = Color.white;
        Piece helmet, vest, boots;
        float searchWeight, searchTime;

        public Transform HandHold => handHold;
        public Transform HandL { get; private set; }

        // how fast it really moves (m/s, smoothed), and whether the feet go backwards or catch up with a turn on the spot (0 to 1)
        public float Speed => speed;
        public bool Backwards => feet.Backwards;
        public float StepWeight => stepWeight;

        // The hat instead of the helmet (the wardrobe, while hats and hair are picked). Takes effect with the next Apply().
        public bool HideHelmet { get; set; }

        // Menus turn the character like on a turntable: the feet go along at once.
        public bool Turntable { get; set; }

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

            pelvis = Find("Pelvis");
            spine = Find("Spine");
            chest = Find("Chest");
            head = Find("Head");
            armL = Find("ArmL");
            armR = Find("ArmR");
            handHold = Find("HandHold");
            // the weapon is aligned to the hand in the bind pose (arm hanging down), the animation then raises it
            handHoldBind = Quaternion.Inverse(transform.rotation) * handHold.rotation;
            HandL = Find("HandL");
            handLBind = Quaternion.Inverse(transform.rotation) * HandL.rotation;
            lastPosition = transform.position;
            lastYaw = transform.eulerAngles.y;

            foreach (Transform t in character.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.StartsWith("Hair_") || n.StartsWith("Hat_") || n.StartsWith("Backpack_") || n.StartsWith("Extra_") || n.StartsWith(GearLooks.Prefix))
                {
                    parts[n] = t.gameObject;
                    partRest[n] = new PartRest
                    {
                        Rotation = t.localRotation,
                        Position = t.localPosition,
                        Forward = t.parent.InverseTransformDirection(transform.forward),
                        Back = t.parent.InverseTransformVector(transform.TransformVector(Vector3.back))
                    };
                }
                else if (System.Array.IndexOf(Coverable, n) >= 0)
                {
                    body[n] = t.gameObject;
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
                // armor gets its materials when it is worn (WearColors): most characters never do
                if (!r.name.StartsWith(GearLooks.Prefix))
                    OwnMaterials(r);
                if (r is SkinnedMeshRenderer skinned)
                    skinned.updateWhenOffscreen = true;
                renderers.Add(r);
            }

            foreach (GameObject part in parts.Values)
                part.SetActive(false);

            BuildGraph(instance);
        }

        static void OwnMaterials(Renderer r)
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
                for (int s = 0; s < StanceCount; s++)
                    // without the long gun clips (old CharacterClips asset) a rifle is held like a pistol
                    AddClip(set, g * StanceCount + s, Gaits[g] + "_" + Stances[s], s >= 3 ? Gaits[g] + "_" + Stances[s - 2] : null);
            AddClip(set, RollInput, "Roll");
            AddClip(set, DeathInput, "Death");
            AddClip(set, SearchInput, "Search");

            // the reload plays on the upper body only, over whatever the legs do
            layers = AnimationLayerMixerPlayable.Create(graph, 2);
            graph.Connect(mixer, 0, layers, 0);
            layers.SetInputWeight(0, 1f);
            AnimationClip reloadPistol = set.Get("Reload_P"), reloadLong = set.Get("Reload_L");
            if (reloadPistol != null && reloadLong != null)
            {
                reloadMixer = AnimationMixerPlayable.Create(graph, 2);
                AddReload(0, reloadPistol);
                AddReload(1, reloadLong);
                graph.Connect(reloadMixer, 0, layers, 1);
                layers.SetLayerMaskFromAvatarMask(1, UpperBody(instance.transform));
                layers.SetInputWeight(1, 0f);
                reloadReady = true;
            }

            var output = AnimationPlayableOutput.Create(graph, "Character", animator);
            output.SetSourcePlayable(layers);
            graph.Play();
            graphReady = true;
        }

        void AddReload(int index, AnimationClip clip)
        {
            AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetSpeed(0.0);
            playable.SetApplyFootIK(false);
            graph.Connect(playable, 0, reloadMixer, index);
            reloadMixer.SetInputWeight(index, 0f);
            reloadClips[index] = playable;
            reloadLength[index] = Mathf.Max(clip.length, 0.01f);
        }

        // The model file stands with slightly bent arms. This is how its hands are turned against arms that hang straight
        // down, the pose the boss clips count from (STAND in tools/blender/render_boss_anim.py, in Unity's axes).
        static readonly Quaternion BentR = new Quaternion(-0.08752f, -0.00476f, 0.04576f, 0.9951f);
        static readonly Quaternion BentL = new Quaternion(-0.08754f, 0.00438f, -0.0415f, 0.99529f);

        // Lays clips of its own over the ordinary ones (bosses). The weapon in the hand is lined up with them: call it after
        // SetWeapon. Null if the animation is missing.
        public CharacterMoves AddMoves(CharacterClipSet set, IReadOnlyList<string> names)
        {
            if (!graphReady || set == null)
                return null;
            moves = new CharacterMoves(graph, layers, 2, UpperBody(character, false), UpperBody(character), set, names);
            if (weaponInstance != null)
                weaponInstance.transform.localRotation = Quaternion.Inverse(handHoldBind) * BentR * handHoldBind * weaponInstance.transform.localRotation;
            return moves;
        }

        // Puts something into the left hand for good. at and turn: where its origin goes and how it is turned while the arm
        // hangs straight down, from the wrist, in metres of the model.
        public void HoldLeft(Transform held, Vector3 at, Quaternion turn)
        {
            held.SetParent(HandL, true);
            Quaternion hanging = Quaternion.Inverse(handLBind) * BentL;
            held.localRotation = hanging * turn;
            held.localPosition = hanging * at * (transform.lossyScale.x / HandL.lossyScale.x);
        }

        // Everything from the spine up, or everything else.
        AvatarMask UpperBody(Transform root, bool upper = true)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            var mask = new AvatarMask { name = "Upper body", transformCount = all.Length };
            for (int i = 0; i < all.Length; i++)
            {
                string path = all[i] == root ? string.Empty : all[i].name;
                for (Transform t = all[i].parent; all[i] != root && t != null && t != root; t = t.parent)
                    path = t.name + "/" + path;
                mask.SetTransformPath(i, path);
                mask.SetTransformActive(i, all[i].IsChildOf(spine) == upper);
            }

            return mask;
        }

        void AddClip(CharacterClipSet set, int index, string clipName, string substitute = null)
        {
            AnimationClip clip = set.Get(clipName);
            if (clip == null && substitute != null)
                clip = set.Get(substitute);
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

        // What is worn as gear: helmet, vest, boots and backpack. Shown with the next Apply(). Null = nothing.
        public void SetGear(Equipment worn)
        {
            helmet = PieceOf(worn, EquipSlot.Head);
            vest = PieceOf(worn, EquipSlot.Body);
            boots = PieceOf(worn, EquipSlot.Feet);
            ItemDefinition pack = worn?.Get(EquipSlot.Backpack);
            gearPack = pack != null ? pack.WornModel : null;
            gearPackColor = pack != null ? pack.WornColor : Color.white;
        }

        static Piece PieceOf(Equipment worn, EquipSlot slot) =>
            worn == null ? default : new Piece { Look = GearLooks.For(worn.Get(slot)), Broken = worn.IsBroken(slot), Own = worn.Get(slot) != null ? worn.Get(slot).WornColor : Color.white };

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
            Piece onHead = HideHelmet ? default : helmet;
            bool covered = !string.IsNullOrEmpty(onHead.Look);
            // hair that would poke through the hat or helmet stays hidden under it
            if (covered ? hair != null && !GearLooks.HelmetHidesHair(onHead.Look, hair.ModelName) : !HairHiddenBy(hair, hat))
                Show(hair);
            if (!covered)
                Show(hat);
            foreach (var pair in body)
                pair.Value.SetActive(!GearLooks.Covers(vest.Look, pair.Key, vest.Broken) && !GearLooks.Covers(boots.Look, pair.Key, boots.Broken));
            Wear(onHead);
            Wear(vest);
            Wear(boots);
            // a backpack is only seen when one is worn as gear (no cosmetic one)
            bool carried = !string.IsNullOrEmpty(gearPack) && parts.ContainsKey(gearPack);
            if (carried)
            {
                parts[gearPack].SetActive(true);
                // it hangs on top of the vest, not inside it
                PartRest rest = partRest[gearPack];
                parts[gearPack].transform.localPosition = rest.Position + rest.Back * GearLooks.PackOffset(vest.Look);
            }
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

            FindSwinging();
            Rebake();
            // keep damage flashes in step with the new colors
            GetComponentInParent<Dustline.Combat.HitFlash>()?.Refresh();
        }

        // Shows a piece of armor. Broken armor gives nothing and looks it: sooty, hanging askew, one shoulder plate gone.
        void Wear(Piece piece)
        {
            if (string.IsNullOrEmpty(piece.Look))
                return;

            foreach (var pair in parts)
            {
                if (!GearLooks.BelongsTo(pair.Key, piece.Look) || piece.Broken && GearLooks.LostWhenBroken(pair.Key))
                    continue;

                pair.Value.SetActive(true);
                PartRest rest = partRest[pair.Key];
                bool askew = piece.Broken && !pair.Key.Contains(GearLooks.BoneSeparator);
                pair.Value.transform.localRotation = askew ? Quaternion.AngleAxis(9f, rest.Forward) * rest.Rotation : rest.Rotation;
                foreach (Renderer r in pair.Value.GetComponentsInChildren<Renderer>(true))
                    WearColors(r, piece);
            }
        }

        void WearColors(Renderer r, Piece piece)
        {
            if (!gearColors.TryGetValue(r, out Color[] colors))
            {
                OwnMaterials(r);
                Material[] own = r.sharedMaterials;
                colors = new Color[own.Length];
                for (int i = 0; i < own.Length; i++)
                    colors[i] = own[i].GetColor(BaseColorId);
                gearColors[r] = colors;
            }

            Material[] materials = r.sharedMaterials;
            var soot = new Color(0.17f, 0.15f, 0.14f);
            for (int i = 0; i < materials.Length; i++)
            {
                Color color = GearLooks.Tint(materials[i].name, colors[i], piece.Own);
                materials[i].SetColor(BaseColorId, piece.Broken ? Color.Lerp(color, soot, 0.6f) : color);
            }
        }

        void FindSwinging()
        {
            swinging.Clear();
            foreach (var pair in parts)
            {
                if (!pair.Value.activeSelf)
                    continue;

                string n = pair.Key;
                float amount = n.StartsWith("Backpack_") || n.StartsWith("Hat_") ? 0.5f : n.StartsWith("Hair_Long") || n.StartsWith("Hair_Bun") ? 1f : 0f;
                if (amount > 0f)
                    swinging.Add((pair.Value.transform, partRest[n].Rotation, amount));
            }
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
        // bothHands: the left hand holds the fore end (long guns, GearLooks.TwoHanded).
        // muzzleModel: a suppressor on the barrel, the shot then leaves at its tip.
        public void SetWeapon(GameObject weaponModel, bool bothHands = false, Mastery.WeaponSkin skin = null, GameObject muzzleModel = null)
        {
            twoHanded = bothHands && weaponModel != null;
            if (weaponInstance != null)
                Destroy(weaponInstance);
            weaponInstance = null;
            Muzzle = null;

            if (weaponModel == null || handHold == null)
                return;

            weaponInstance = Instantiate(weaponModel, handHold);
            // before the bake, which takes over the colors
            Mastery.WeaponSkins.Apply(weaponInstance, skin);
            weaponInstance.SetActive(!searching);
            foreach (Transform t in weaponInstance.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "MuzzlePoint")
                {
                    Muzzle = t;
                    break;
                }
            }

            if (muzzleModel != null && Muzzle != null)
                Muzzle = ScrewOn(muzzleModel, weaponInstance.transform, Muzzle);

            // the gun's parts as one mesh too
            if (Application.isPlaying)
                CharacterBake.Bake(weaponInstance.transform, new List<Renderer>(weaponInstance.GetComponentsInChildren<Renderer>(true)), null);

            Quaternion modelRotation = weaponInstance.transform.localRotation;
            weaponInstance.transform.localPosition = Vector3.zero;
            // In the bind pose the arm hangs down, so the gun points down along the arm. The animation raises the arm and the gun with it.
            weaponInstance.transform.localRotation = Quaternion.Inverse(handHoldBind) * Quaternion.Euler(90f, 0f, 0f) * modelRotation;
        }

        // Both models point their barrel the same way, so only the import turn of the gun has to come off. Returns the new tip.
        static Transform ScrewOn(GameObject model, Transform gun, Transform muzzle)
        {
            Transform part = Instantiate(model, gun).transform;
            Vector3 size = model.transform.localScale, held = gun.localScale;
            part.localPosition = gun.InverseTransformPoint(muzzle.position);
            part.localRotation = Quaternion.Inverse(gun.localRotation) * model.transform.localRotation;
            part.localScale = new Vector3(size.x / Mathf.Max(1e-4f, held.x), size.y / Mathf.Max(1e-4f, held.y), size.z / Mathf.Max(1e-4f, held.z));
            foreach (Collider c in part.GetComponentsInChildren<Collider>(true))
                Destroy(c);
            foreach (Transform t in part.GetComponentsInChildren<Transform>(true))
                if (t.name == "MuzzlePoint")
                    return t;
            return muzzle;
        }

        // ----- Animation -----

        // speed01 is not used for the gait any more: the speed is measured from the movement itself, so the feet never slide.
        // aiming: weapon raised (only matters with armed). armed: a weapon is carried.
        public void Tick(float dt, float speed01, bool aiming, bool armed)
        {
            if (!graphReady || !graph.IsValid())
                return;

            if (dt > 0f)
                Measure(dt);

            float yaw = transform.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) / Mathf.Max(dt, 0.001f);
            lastYaw = yaw;
            if (Turntable)
                feet.Plant(yaw);
            else
                feet.Tick(dt, yaw, velocity);

            // gait weights from the speed; feet that catch up with a turn on the spot take small steps
            float moving = Smooth(IdleToWalkFrom, IdleToWalkTo, speed);
            float run = Smooth(WalkToRunFrom, WalkToRunTo, speed);
            stepWeight = Mathf.MoveTowards(stepWeight, feet.Stepping ? 1f : 0f, dt * 8f);
            float walking = Mathf.Max(moving, 0.45f * stepWeight);
            gait[0] = 1f - walking;
            gait[1] = walking * (1f - run);
            gait[2] = walking * run;
            float stepRate = Mathf.Min(speed / Mathf.Lerp(WalkCycleDistance, RunCycleDistance, run), MaxStepRate);
            if (moving < 0.45f * stepWeight)
                stepRate = 1.8f;
            // every walk starts with the same foot
            gaitPhase = walking > 0f ? Mathf.Repeat(gaitPhase + (feet.Backwards ? -stepRate : stepRate) * dt, 1f) : 0f;
            idlePhase = Mathf.Repeat(idlePhase + dt / clipLength[0], 1f);

            // stance: hands free, weapon carried, weapon raised; each with one or both hands
            aimHeld = armed && aiming ? AimHold : Mathf.Max(0f, aimHeld - dt);
            bool raised = armed && aimHeld > 0f;
            stanceAim = Mathf.MoveTowards(stanceAim, raised ? 1f : 0f, dt * 8f);
            stanceCarry = Mathf.MoveTowards(stanceCarry, armed && !raised ? 1f : 0f, dt * 8f);
            stanceLong = Mathf.MoveTowards(stanceLong, twoHanded ? 1f : 0f, dt * 6f);
            float aim = Smooth(0f, 1f, stanceAim), carry = Smooth(0f, 1f, stanceCarry), both = Smooth(0f, 1f, stanceLong);
            stance[0] = Mathf.Max(0f, 1f - carry - aim);
            stance[1] = carry * (1f - both);
            stance[2] = aim * (1f - both);
            stance[3] = carry * both;
            stance[4] = aim * both;

            // dodge roll and death override the rest
            float deathWeight = 0f;
            if (dead)
            {
                // unscaled: the raid freezes time on the death screen, the fall must still finish
                deathTime += Mathf.Max(dt, Time.unscaledDeltaTime);
                deathWeight = Smooth(0f, 0.16f, deathTime);
            }
            else
            {
                deathTime = 0f;
            }

            // the roll runs with the dodge; when it is on its feet again it melts into the run
            bool rolling = !dead && dodgeProgress >= 0f && dodgeProgress < RollOut;
            if (dodgeProgress >= 0f)
                rollTime = Mathf.Clamp01(dodgeProgress);
            rollFade = Mathf.MoveTowards(rollFade, rolling ? 1f : 0f, dt / (rolling ? 0.06f : 0.16f));
            float rollWeight = Smooth(0f, 1f, rollFade);

            // searching: crouched, rummaging; blends in and out, roll and death win
            searchWeight = Mathf.MoveTowards(searchWeight, searching && !dead && !rolling ? 1f : 0f, dt * 6f);
            searchTime += dt;
            float search = Smooth(0f, 1f, searchWeight);
            float rest = (1f - deathWeight) * (1f - rollWeight) * (1f - search);
            for (int g = 0; g < 3; g++)
            {
                float phase = g == 0 ? idlePhase : gaitPhase;
                for (int s = 0; s < StanceCount; s++)
                {
                    int i = g * StanceCount + s;
                    float weight = gait[g] * stance[s] * rest;
                    mixer.SetInputWeight(i, weight);
                    if (weight > 0.0005f)
                        playables[i].SetTime(phase * clipLength[i]);
                }
            }

            mixer.SetInputWeight(SearchInput, search * (1f - deathWeight) * (1f - rollWeight));
            if (search > 0f)
                playables[SearchInput].SetTime(Mathf.Repeat(searchTime, clipLength[SearchInput]));
            mixer.SetInputWeight(RollInput, rollWeight * (1f - deathWeight));
            if (rollWeight > 0f)
                playables[RollInput].SetTime(rollTime * clipLength[RollInput]);
            mixer.SetInputWeight(DeathInput, deathWeight);
            if (deathWeight > 0f)
                playables[DeathInput].SetTime(Mathf.Min(deathTime, clipLength[DeathInput]));
            float reload = TickReload(dt, armed && !dead && !rolling && !searching) * rest;

            // the clips write the shoulders again, but only where they are keyed
            if (armsShifted && !Limp)
            {
                armL.localPosition = armLRest;
                armR.localPosition = armRRest;
                armsShifted = false;
            }

            moves?.Write(dt);
            if (!Limp)
                graph.Evaluate(0f);

            recoil.Step(dt);
            flinch.Step(dt);
            turnLean = Mathf.Lerp(turnLean, Mathf.Clamp(yawRate * 0.03f, -7f, 7f), 1f - Mathf.Exp(-dt * 8f));
            if (!dead)
                AddMotion(rest, moves != null ? 0f : Mathf.Lerp(WalkLean, RunLean, run) * moving, reload, aim, both);
            moves?.AfterPose?.Invoke(dt);

            AnimateBlink(dt);
            AnimateSecondary(dt, gaitPhase, moving);
        }

        static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

        // The real velocity of the owner, smoothed a little, and the lean that comes from speeding up and braking.
        void Measure(float dt)
        {
            Vector3 world = transform.position;
            planarVelocity = (world - lastPosition) / dt;
            planarVelocity.y = 0f;
            lastPosition = world;
            Vector3 before = velocity;
            velocity = Vector3.Lerp(velocity, Vector3.ClampMagnitude(planarVelocity, 9f), 1f - Mathf.Exp(-dt * 12f));
            speed = velocity.magnitude;
            if (speed < 0.02f)
            {
                velocity = Vector3.zero;
                speed = 0f;
            }

            Vector3 push = transform.InverseTransformDirection((velocity - before) / dt);
            Vector2 want = Vector2.ClampMagnitude(new Vector2(push.x, push.z) * 0.3f, 6f);
            tilt = Vector2.Lerp(tilt, want, 1f - Mathf.Exp(-dt * 9f));
        }

        // Runs the reload layer, returns how much of the upper body it has.
        float TickReload(float dt, bool possible)
        {
            if (!reloadReady)
                return 0f;

            bool on = possible && reloadProgress >= 0f && reloadProgress < ReloadOut;
            if (reloadProgress >= 0f)
                reloadTime = Mathf.Clamp01(reloadProgress);
            reloadFade = Mathf.MoveTowards(reloadFade, on ? 1f : 0f, dt / 0.15f);
            float weight = Smooth(0f, 1f, reloadFade);
            layers.SetInputWeight(1, weight);
            for (int i = 0; i < 2; i++)
            {
                reloadMixer.SetInputWeight(i, (i == 1) == twoHanded ? 1f : 0f);
                reloadClips[i].SetTime(reloadTime * reloadLength[i]);
            }

            return weight;
        }

        // Additions after the clips ran. rest: share of the normal movement (no roll, search or death).
        void AddMotion(float rest, float gaitLean, float reload, float aim, float both)
        {
            Vector3 up = transform.up, right = transform.right, forward = transform.forward;

            // the hips and legs face the way of travel, the upper body keeps looking ahead (all of it while aiming)
            float hips = feet.HipYaw * rest;
            if (Mathf.Abs(hips) > 0.05f)
            {
                pelvis.rotation = Quaternion.AngleAxis(hips, up) * pelvis.rotation;
                float back = Mathf.Lerp(0.75f, 1f, Mathf.Max(aim, reload));
                spine.rotation = Quaternion.AngleAxis(-hips * back, up) * spine.rotation;
                head.rotation = Quaternion.AngleAxis(-hips * (1f - back), up) * head.rotation;
            }

            // The clips lean forward. Going sideways or backwards the lean belongs to that side instead, and the reload
            // layer has none at all.
            float share = Mathf.Lerp(1f, AimLean, aim);
            Vector2 lean = tilt * Mathf.Lerp(1f, 0.3f, aim);
            if (speed > 0f)
            {
                Vector3 way = transform.InverseTransformDirection(velocity) / speed;
                lean += new Vector2(way.x, way.z < 0f ? way.z * 0.5f : way.z) * (gaitLean * share);
                lean.y -= gaitLean * share * (1f - reload);
            }

            lean.x += turnLean * 0.6f;
            lean *= rest;
            spine.rotation = Quaternion.AngleAxis(lean.y, right) * Quaternion.AngleAxis(-lean.x, forward) * spine.rotation;
            // the eyes go into the turn first
            head.rotation = Quaternion.AngleAxis(turnLean * 2f * (1f - aim) * rest, up) * head.rotation;

            if (flinch.Value > 0.001f)
            {
                // a boss hardly notices a single bullet, and his windup stays readable under fire
                float jolt = moves != null ? 0.3f : 1f;
                chest.rotation = Quaternion.AngleAxis(-13f * jolt * flinch.Value, right) * chest.rotation;
                head.rotation = Quaternion.AngleAxis(-6f * jolt * flinch.Value, right) * head.rotation;
            }

            if (recoil.Value > 0.001f)
            {
                // one hand: the arm flips up. Both hands: the gun pushes the shoulders back, so the hands stay on it.
                armR.rotation = Quaternion.AngleAxis(-12f * recoil.Value * (1f - both), right) * armR.rotation;
                chest.rotation = Quaternion.AngleAxis(-2.5f * recoil.Value, right) * chest.rotation;
                armLRest = armL.localPosition;
                armRRest = armR.localPosition;
                armsShifted = true;
                Vector3 push = forward * (-0.05f * recoil.Value * both);
                armL.position += push;
                armR.position += push;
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

            foreach (var (part, partRotation, amount) in swinging)
                part.rotation = Quaternion.AngleAxis(secondary.x * amount * 0.5f, right) * Quaternion.AngleAxis(secondary.y * amount * 0.4f, forward)
                    * part.parent.rotation * partRotation;
        }

        // Kicks the weapon arm back a bit. Call when the weapon fires.
        public void Recoil() => recoil.Punch();

        // A short jolt when the character is hit.
        public void Flinch() => flinch.Punch();

        // 0..1 while the dodge roll runs, negative when not rolling.
        public void SetDodgeProgress(float progress) => dodgeProgress = progress;

        // 0..1 while the weapon is reloaded, negative when not.
        public void SetReloadProgress(float progress) => reloadProgress = progress;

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

        // The clips let go of the bones, CharacterRagdoll moves them. What else belongs to the figure goes on.
        public bool Limp { get; set; }

        // clips of its own (AddMoves)
        public bool HasMoves => moves != null;

        public void SetDead(bool value)
        {
            dead = value;
            if (!value)
                deathTime = 0f;
        }
    }
}
