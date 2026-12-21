using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // Small things that move or light up on their own, built at raid start from plain boxes (no extra models):
    // a red warning light blinking on the water tower, a farm wind wheel turning by the field, the torn gate leaf of
    // Sunset Heights creaking in the wind, a flickering neon sign at the pub and the gas station, a van idling behind
    // the supermarket (exhaust, tail lights) and now and then a distant muzzle flash at the edge of the map.
    // No sounds, no colliders, no real lights. Only what the camera sees gets moved.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class SuburbsAmbience : MonoBehaviour
    {
        [SerializeField] Material glowMaterial;
        [SerializeField] Material darkMaterial;

        const float ScreenMargin = -0.25f;

        Camera cam;
        Mesh cube;
        Material beaconOn, signOn, tailOn, flashOn, signPaint;
        Renderer beacon, flash;
        Renderer[] signs, tails;
        Transform rotor, gateLeaf;
        float nextFlash, flashUntil;
        bool lightsOn;

        void Start()
        {
            cam = Camera.main;
            lightsOn = NightLights.On(DayNightCycle.CurrentDarkness);
            if (glowMaterial == null || darkMaterial == null)
                return;

            var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube = probe.GetComponent<MeshFilter>().sharedMesh;
            Destroy(probe);

            beaconOn = Glow(new Color(1f, 0.12f, 0.08f));
            signOn = Glow(new Color(1f, 0.32f, 0.55f));
            tailOn = Glow(new Color(0.9f, 0.08f, 0.06f));
            flashOn = Glow(new Color(1f, 0.9f, 0.55f));
            // the sign boards are painted and lit like everything else; only a thin neon tube on them glows (phone test:
            // the whole board glowed as a flat pink rectangle at night, it read like a bug)
            signPaint = new Material(darkMaterial) { name = "SignPaint" };
            signPaint.SetColor("_BaseColor", new Color(0.46f, 0.2f, 0.3f));

            WaterTowerBeacon();
            WindWheel(new Vector3(-24f, 0f, -77.5f));
            GateLeaf();
            // the pub's sign beside its door (both look north), the price sign between gas station and street
            Vector3 pubDoor = System.Array.Find(SuburbsLayout.Buildings, b => b.Id == "pub").DoorPoint;
            Vector3 gasSign = System.Array.Find(SuburbsLayout.Buildings, b => b.Id == "gas_station").Center + new Vector3(7.5f, 0f, 5.8f);
            Renderer pub = Box(transform, "Pub Sign", pubDoor + new Vector3(2.6f, 2.7f, 0.12f), new Vector3(1.3f, 0.35f, 0.06f), Quaternion.identity, signPaint);
            Renderer gas = Box(transform, "Gas Sign", gasSign + Vector3.up * 3.6f, new Vector3(1.6f, 0.9f, 0.1f), Quaternion.Euler(0f, 30f, 0f), signPaint);
            signs = new[] { Neon(pub, 0.6f), Neon(gas, 0.16f), Neon(gas, 0.16f, -0.3f) };
            Box(transform, "Gas Sign Pole", gasSign + Vector3.up * 1.6f, new Vector3(0.14f, 3.2f, 0.14f), Quaternion.identity, darkMaterial);
            IdleVan();

            flash = Box(transform, "Distant Flash", Vector3.zero, new Vector3(0.7f, 0.7f, 0.7f), Quaternion.identity, flashOn);
            flash.enabled = false;
            nextFlash = Time.time + 12f;
        }

        void OnEnable() => DayNightCycle.DarknessChanged += OnDarkness;

        void OnDisable() => DayNightCycle.DarknessChanged -= OnDarkness;

        void OnDarkness(float darkness) => lightsOn = NightLights.On(darkness);

        void OnDestroy()
        {
            foreach (Material m in new[] { beaconOn, signOn, tailOn, flashOn, signPaint })
                if (m != null)
                    Destroy(m);
        }

        Material Glow(Color color)
        {
            var m = new Material(glowMaterial);
            m.SetColor("_BaseColor", color);
            return m;
        }

        Renderer Box(Transform parent, string name, Vector3 position, Vector3 size, Quaternion rotation, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = cube;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        // a thin neon tube across a sign board (both faces), height as a share of the board, y offset in board units
        Renderer Neon(Renderer board, float height, float y = 0.2f)
        {
            var tube = new GameObject("Neon");
            tube.transform.SetParent(board.transform, false);
            tube.transform.localPosition = new Vector3(0f, y, 0f);
            tube.transform.localScale = new Vector3(0.82f, height, 1.3f);
            tube.AddComponent<MeshFilter>().sharedMesh = cube;
            var r = tube.AddComponent<MeshRenderer>();
            r.sharedMaterial = signPaint;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        // a mast with a red light on top of the highest thing in the village
        void WaterTowerBeacon()
        {
            SuburbsLayout.Building tower = System.Array.Find(SuburbsLayout.Buildings, b => b.Id == "water_tower");
            float top = 9f;
            GameObject model = GameObject.Find("Buildings/water_tower");
            if (model != null)
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                    top = Mathf.Max(top, r.bounds.max.y);
            Vector3 at = tower.Center + Vector3.up * top;
            Box(transform, "Beacon Mast", at + Vector3.up * 0.9f, new Vector3(0.08f, 1.8f, 0.08f), Quaternion.identity, darkMaterial);
            beacon = Box(transform, "Beacon", at + Vector3.up * 1.9f, new Vector3(0.32f, 0.32f, 0.32f), Quaternion.identity, beaconOn);
        }

        // an old farm wind wheel: a mast, a tail vane and eight blades that turn
        void WindWheel(Vector3 foot)
        {
            Box(transform, "Wind Wheel Mast", foot + Vector3.up * 3.5f, new Vector3(0.22f, 7f, 0.22f), Quaternion.identity, darkMaterial);
            var hub = new GameObject("Wind Wheel Rotor").transform;
            hub.SetParent(transform, false);
            hub.position = foot + new Vector3(0f, 7f, -0.35f);
            hub.rotation = Quaternion.Euler(0f, 210f, 0f);
            Box(transform, "Wind Wheel Tail", foot + new Vector3(0f, 7f, 0.9f), new Vector3(0.05f, 0.6f, 1.6f), Quaternion.Euler(0f, 210f, 0f), darkMaterial);
            for (int i = 0; i < 8; i++)
            {
                Quaternion turn = hub.rotation * Quaternion.Euler(0f, 0f, i * 45f);
                Box(hub, "Blade", hub.position + turn * Vector3.up * 0.85f, new Vector3(0.22f, 1.4f, 0.03f), turn * Quaternion.Euler(0f, 18f, 0f), darkMaterial);
            }
            rotor = hub;
        }

        // the torn leaf of the main gate, hanging from its post and swinging a little in the wind
        void GateLeaf()
        {
            SuburbsLayout.FenceOpening gate = System.Array.Find(SuburbsLayout.FenceOpenings, o => o.Gate);
            var hinge = new GameObject("Gate Leaf").transform;
            hinge.SetParent(transform, false);
            hinge.position = new Vector3(gate.XMax, 0f, SuburbsLayout.FenceZ + 0.5f);
            Box(transform, "Gate Post", hinge.position + Vector3.up * 1.2f, new Vector3(0.18f, 2.4f, 0.18f), Quaternion.identity, darkMaterial);
            // the leaf points north (open), bars and frame
            foreach (var (y, h) in new[] { (0.25f, 0.08f), (1.95f, 0.08f), (1.1f, 0.05f) })
                Box(hinge, "Rail", hinge.position + new Vector3(0f, y, 1.25f), new Vector3(0.05f, h, 2.5f), Quaternion.identity, darkMaterial);
            for (float z = 0.1f; z < 2.5f; z += 0.32f)
                Box(hinge, "Bar", hinge.position + new Vector3(0f, 1.1f, z), new Vector3(0.04f, 1.75f, 0.04f), Quaternion.identity, darkMaterial);
            gateLeaf = hinge;
        }

        // a van left running: exhaust at the back, tail lights glowing
        void IdleVan()
        {
            Quaternion turn = Quaternion.Euler(0f, SuburbsDressing.IdleTruckYaw, 0f);
            Vector3 back = SuburbsDressing.IdleTruck + turn * new Vector3(0f, 0f, -2.55f);
            var particle = Resources.Load<Material>("Fx/CampParticle");
            if (particle != null)
                AmbientParticles.Create(transform, "Van Exhaust", back + turn * new Vector3(0.6f, 0.35f, -0.1f), 5f, 1.8f, 0.25f, 0.35f,
                    new Color(0.55f, 0.55f, 0.55f, 0.35f), new Vector3(0.1f, 0.05f, 0.1f), particle, new Vector2(-0.6f, 0f));
            tails = new[]
            {
                Box(transform, "Tail Light", back + turn * new Vector3(-0.8f, 0.9f, 0f), new Vector3(0.18f, 0.22f, 0.04f), turn, tailOn),
                Box(transform, "Tail Light", back + turn * new Vector3(0.8f, 0.9f, 0f), new Vector3(0.18f, 0.22f, 0.04f), turn, tailOn),
            };
        }

        bool Seen(Vector3 p) => RangedEnemy.IsOnScreen(cam, p, ScreenMargin);

        void Update()
        {
            if (cam == null)
                cam = Camera.main;
            if (cube == null)
                return;
            float time = Time.time;

            // blinks all day, bright at night
            beacon.enabled = Mathf.Repeat(time, 1.6f) < 0.45f;

            if (rotor != null && Seen(rotor.position))
                rotor.Rotate(0f, 0f, (40f + Mathf.PerlinNoise(time * 0.2f, 3f) * 80f) * Time.deltaTime, Space.Self);

            if (gateLeaf != null && Seen(gateLeaf.position))
                gateLeaf.rotation = Quaternion.Euler(0f, Mathf.Sin(time * 0.7f) * 9f + Mathf.Sin(time * 1.9f) * 3f, 0f);

            // the neon sputters at night, dark by day
            for (int i = 0; i < signs.Length; i++)
                signs[i].sharedMaterial = lightsOn && LifeMath.Flicker(time * 1.6f, 40 + i) > 0.68f ? signOn : signPaint;

            // the tail lights pulse slowly with the engine
            bool tail = Mathf.Sin(time * 2.2f) > -0.6f;
            foreach (Renderer r in tails)
                r.enabled = tail;

            DistantFlash(time);
        }

        // short muzzle flashes far off at the edge of the map, two or three in a row; only where the camera looks
        void DistantFlash(float time)
        {
            if (flash.enabled && time > flashUntil)
                flash.enabled = false;
            if (time < nextFlash)
                return;

            int burst = (int)(time * 10f) % 3;
            nextFlash = burst > 0 ? time + 0.18f : time + 18f + Mathf.PerlinNoise(time, 1f) * 30f;
            float edge = SuburbsLayout.Half + 6f;
            float a = Mathf.PerlinNoise(time * 0.37f, 9f) * Mathf.PI * 2f;
            var at = new Vector3(Mathf.Clamp(Mathf.Cos(a) * 1.5f, -1f, 1f) * edge, 1.4f, Mathf.Clamp(Mathf.Sin(a) * 1.5f, -1f, 1f) * edge);
            if (!Seen(at))
                return;
            flash.transform.position = at;
            flash.enabled = true;
            flashUntil = time + 0.06f;
        }
    }
}
