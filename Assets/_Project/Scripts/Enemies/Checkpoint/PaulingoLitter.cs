using System.Collections.Generic;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // Small things on the plaza that are only to be looked at: footprints of a man nobody sees, coins out of his sack.
    public sealed class PaulingoLitter : MonoBehaviour
    {
        const float PrintEvery = 0.75f, PrintStays = 1.6f, CoinFlies = 0.55f, CoinStays = 3.5f;
        const int Prints = 16, Coins = 9;
        static readonly Color Ink = new Color(0.08f, 0.07f, 0.1f, 0.7f), Gold = new Color(1f, 0.78f, 0.24f);

        sealed class Coin
        {
            public Transform Model;
            public Vector3 From, To;
            public float Since;
        }

        readonly List<Transform> prints = new List<Transform>();
        readonly List<float> printed = new List<float>();
        readonly List<Coin> coins = new List<Coin>();
        Vector3 last;
        int next;
        bool left;

        public static PaulingoLitter Create() => new GameObject("Paulingo Litter").AddComponent<PaulingoLitter>();

        public void Begin(Vector3 ground) => last = ground;

        // Call while he walks unseen.
        public void Step(Vector3 ground)
        {
            Vector3 way = ground - last;
            way.y = 0f;
            if (way.magnitude < PrintEvery)
                return;
            way.Normalize();
            last = ground;
            left = !left;
            if (prints.Count < Prints)
            {
                var go = new GameObject("Print");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = AbilityFx.Disc;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = AbilityFx.Clear(Ink);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                prints.Add(go.transform);
                printed.Add(0f);
                next = prints.Count - 1;
            }
            else
            {
                next = (next + 1) % Prints;
            }
            var aside = new Vector3(way.z, 0f, -way.x);
            prints[next].SetPositionAndRotation(ground + aside * (left ? -0.2f : 0.2f) + Vector3.up * 0.052f, Quaternion.LookRotation(way));
            prints[next].gameObject.SetActive(true);
            printed[next] = Time.time;
        }

        public void Spill(Vector3 ground, Vector3 way)
        {
            for (int i = 0; i < Coins; i++)
            {
                if (coins.Count <= i)
                {
                    Transform made = EnemyAccents.Part(transform, "Coin", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.2f, 0.015f, 0.2f), Gold);
                    coins.Add(new Coin { Model = made });
                }
                Coin coin = coins[i];
                coin.From = ground + way * 1.6f + Vector3.up * 0.9f;
                coin.To = ground + Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * way * Random.Range(2f, 3.6f) + Vector3.up * (0.03f + 0.002f * i);
                coin.Since = Time.time;
                coin.Model.gameObject.SetActive(true);
            }
        }

        void Update()
        {
            float now = Time.time;
            for (int i = 0; i < prints.Count; i++)
            {
                if (!prints[i].gameObject.activeSelf)
                    continue;
                float age = now - printed[i];
                float k = Mathf.Clamp01((PrintStays - age) / 0.6f);
                prints[i].localScale = new Vector3(0.13f * k, 1f, 0.24f * k);
                if (age >= PrintStays)
                    prints[i].gameObject.SetActive(false);
            }
            foreach (Coin coin in coins)
            {
                if (!coin.Model.gameObject.activeSelf)
                    continue;
                float age = now - coin.Since, t = Mathf.Clamp01(age / CoinFlies);
                Vector3 p = Vector3.Lerp(coin.From, coin.To, t);
                p.y += 3f * t * (1f - t);
                coin.Model.SetPositionAndRotation(p, t < 1f ? Quaternion.Euler(age * 900f, age * 500f, 0f) : Quaternion.identity);
                if (age >= CoinStays)
                    coin.Model.gameObject.SetActive(false);
            }
        }
    }
}
