using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Enemies
{
    // One of the four hydrants on the plaza. Paulingo puts them there himself when the fight is to be held on it. Shot open
    // it runs for six seconds: every fire within reach goes out, and he does too. Then it has to fill up again.
    public sealed class PaulingoHydrant : MonoBehaviour
    {
        const float Mouth = 0.6f, Out = 0.3f, High = 3.2f, CapFlies = 0.9f, Again = 0.2f;
        static readonly Color Water = new Color(0.62f, 0.86f, 1f, 0.55f), Foam = new Color(0.95f, 0.99f, 1f, 0.75f), Puddle = new Color(0.36f, 0.56f, 0.72f, 0.42f);

        readonly PaulingoWater water = new PaulingoWater();
        PaulingoFire fire;
        Transform cap, fountain, puddle, body;
        Mesh fountainMesh;
        Vector3 capAt;
        float nextPutOut, nextSpray;

        public bool Runs => water.State(Time.time) == WaterState.Open;
        public bool IsReady => water.State(Time.time) == WaterState.Ready;
        public Vector3 Ground => transform.position;
        public Vector3 Aim => transform.position + Vector3.up * 0.8f;

        // Looks to the middle of the plaza.
        public static PaulingoHydrant Create(GameObject model, GameObject capModel, Vector3 ground, Vector3 middle, PaulingoFire fire)
        {
            var go = new GameObject("Hydrant");
            Vector3 way = middle - ground;
            way.y = 0f;
            go.transform.SetPositionAndRotation(ground, way.sqrMagnitude > 0.01f ? Quaternion.LookRotation(way) : Quaternion.identity);
            var hydrant = go.AddComponent<PaulingoHydrant>();
            hydrant.fire = fire;
            hydrant.Build(model, capModel);
            return hydrant;
        }

        void Build(GameObject model, GameObject capModel)
        {
            body = Part(model, "Body");
            if (model == null)
                EnemyAccents.Part(body, "Barrel", PrimitiveType.Cylinder, Vector3.up * 0.5f, new Vector3(0.4f, 0.5f, 0.4f), new Color(0.78f, 0.25f, 0.18f));
            cap = Part(capModel, "Cap");
            capAt = new Vector3(0f, Mouth, Out);
            cap.localPosition = capAt;

            var solid = gameObject.AddComponent<CapsuleCollider>();
            solid.center = Vector3.up * 0.6f;
            solid.height = 1.2f;
            solid.radius = 0.32f;
            var block = gameObject.AddComponent<NavMeshObstacle>();
            block.shape = NavMeshObstacleShape.Capsule;
            block.center = Vector3.up * 0.6f;
            block.height = 1.2f;
            block.radius = 0.4f;
            block.carving = true;

            var made = new PaulingoFlames.Corners(5 * 9, 8 * 5 * 6);
            Jet(made);
            fountainMesh = made.Mesh("Fountain");
            fountain = Shape("Fountain", fountainMesh);
            puddle = new GameObject("Puddle").transform;
            puddle.SetParent(transform, false);
            puddle.localPosition = Vector3.up * 0.011f;
            puddle.gameObject.AddComponent<MeshFilter>().sharedMesh = AbilityFx.Disc;
            var renderer = puddle.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = AbilityFx.Clear(Puddle);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            puddle.gameObject.SetActive(false);
        }

        // A stream that rises out of the mouth, bends over and falls, wider at the end.
        static void Jet(PaulingoFlames.Corners made)
        {
            const int Rings = 9, Around = 5;
            for (int i = 0; i < Rings; i++)
            {
                float t = i / (float)(Rings - 1), wide = Mathf.Lerp(0.09f, 0.55f, t * t);
                var middle = new Vector3(0f, Mouth + High * 4f * t * (1f - t) * 0.6f - Mouth * t, Out + 4.4f * t);
                Color color = Color.Lerp(Water, Foam, t);
                color.a *= 1f - 0.75f * t * t;
                for (int k = 0; k < Around; k++)
                {
                    float a = k * Mathf.PI * 2f / Around;
                    made.Add(middle + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * wide, color);
                }
                if (i == 0)
                    continue;
                for (int k = 0; k < Around; k++)
                {
                    int a = (i - 1) * Around + k, b = (i - 1) * Around + (k + 1) % Around, c = i * Around + k, d = i * Around + (k + 1) % Around;
                    made.Triangle(a, b, d);
                    made.Triangle(a, d, c);
                }
            }
        }

        Transform Shape(string label, Mesh mesh)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            PaulingoFlames.Show(go, mesh);
            go.SetActive(false);
            return go.transform;
        }

        Transform Part(GameObject model, string label)
        {
            Transform made = new GameObject(label).transform;
            made.SetParent(transform, false);
            PaulingoFire.Model(model, made);
            return made;
        }

        public bool Open()
        {
            if (!water.Open(Time.time))
                return false;
            nextPutOut = 0f;
            CombatFx.Splinters(transform.TransformPoint(capAt), DestructibleKind.Wood, new Color(0.9f, 0.9f, 0.88f));
            CombatFx.Shake(0.2f, 0.08f);
            PaulingoFire.Sound("hydrant_burst", "steam_burst", transform.position, 0.8f);
            PaulingoFire.Sound("hydrant_water", "sprinkler", transform.position, 0.8f);
            return true;
        }

        // A new fight: full again.
        public void Fill() => water.Reset();

        void Update()
        {
            float now = Time.time, age = water.Age(now);
            bool runs = Runs;
            cap.gameObject.SetActive(IsReady || age < CapFlies);
            if (IsReady)
                cap.SetLocalPositionAndRotation(capAt, Quaternion.identity);
            else if (age < CapFlies)
                cap.SetLocalPositionAndRotation(capAt + new Vector3(age * 1.6f, 5f * age - 8f * age * age, age * 7f), Quaternion.Euler(age * 700f, age * 300f, 0f));
            // so a full one is told from an empty one: it trembles a little while it fills
            body.localRotation = !IsReady && !runs ? Quaternion.identity : Quaternion.Euler(0f, 0f, runs ? 1.5f * Mathf.Sin(now * 55f) : 0f);

            fountain.gameObject.SetActive(runs);
            puddle.gameObject.SetActive(runs || age < PaulingoMath.WaterSeconds + 2f);
            if (puddle.gameObject.activeSelf)
            {
                float wet = Mathf.Clamp01(age / 0.7f) * Mathf.Clamp01((PaulingoMath.WaterSeconds + 2f - age) / 2f) * PaulingoMath.WaterRadius;
                puddle.localScale = new Vector3(wet, 1f, wet);
            }
            if (!runs)
                return;
            float strong = Mathf.Clamp01(age / 0.25f) * Mathf.Clamp01((PaulingoMath.WaterSeconds - age) / 0.6f);
            fountain.localScale = new Vector3(1f + 0.1f * Mathf.Sin(now * 31f), Mathf.Max(0.05f, strong * (1f + 0.06f * Mathf.Sin(now * 23f))), Mathf.Max(0.05f, strong));
            // it turns to and fro and reaches everything
            fountain.localRotation = Quaternion.Euler(0f, 100f * Mathf.Sin(age * 2.6f), 0f);
            if (now >= nextPutOut)
            {
                nextPutOut = now + Again;
                fire.PutOut(transform.position, PaulingoMath.WaterRadius);
            }
            if (now >= nextSpray)
            {
                nextSpray = now + 0.05f;
                fire.Spray(transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(0.5f, PaulingoMath.WaterRadius) + Vector3.up * 0.3f, Vector3.up * Random.Range(0.4f, 1.2f));
            }
        }

        void OnDestroy()
        {
            if (fountainMesh != null)
                Destroy(fountainMesh);
        }
    }
}
