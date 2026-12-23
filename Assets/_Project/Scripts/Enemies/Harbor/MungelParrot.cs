using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // Captain Peanut on the left shoulder. Shot at, he flies off, offended but whole, circles over the clearing and comes back.
    public sealed class MungelParrot : MonoBehaviour
    {
        // on the shoulder, from the chest bone, in the size of the figure (PARROT in render_boss_anim.py)
        static readonly Vector3 Seat = new Vector3(-0.27f, 0.25f, 0f);
        const float Size = 0.72f, Off = 0.6f, Back = 0.9f, High = 5.2f, Wide = 3.6f;

        Transform chest, figure, wingL, wingR;
        Quaternion restL, restR;
        Vector3 from, middle;
        float left = float.NegativeInfinity, returns = float.NegativeInfinity, again, spoke = float.NegativeInfinity;

        public bool Sits => Time.time >= returns;
        public bool Offended => Time.time < again;
        public Vector3 At => transform.position + Vector3.up * (0.3f * transform.lossyScale.y);

        public static MungelParrot Create(GameObject model, Transform parent)
        {
            var go = new GameObject("Captain Peanut");
            go.transform.SetParent(parent, false);
            var bird = go.AddComponent<MungelParrot>();
            if (model != null)
                PaulingoFire.Model(model, go.transform);
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Anim_WingL")
                    bird.restL = Quaternion.Inverse(go.transform.rotation) * (bird.wingL = t).rotation;
                else if (t.name == "Anim_WingR")
                    bird.restR = Quaternion.Inverse(go.transform.rotation) * (bird.wingR = t).rotation;
            }
            return bird;
        }

        public void SitOn(Transform chestBone, Transform whole)
        {
            chest = chestBone;
            figure = whole;
            transform.localScale = Vector3.one * (Size * whole.lossyScale.x);
        }

        // Beak open, wings up for a moment.
        public void Speaks() => spoke = Time.time;

        // False: he is not there, or has only just come back.
        public bool Shoo()
        {
            if (!Sits || Offended)
                return false;
            again = Time.time + MungelMath.ParrotAgain;
            Fly(MungelMath.ParrotGone);
            CombatFx.Splinters(At, DestructibleKind.Sandbag, new Color(0.9f, 0.25f, 0.2f));
            PaulingoFire.Sound("peanut_squawk", "kestrel_cry", transform.position, 1.7f, 0.7f);
            return true;
        }

        public void Fly(float seconds)
        {
            left = Time.time;
            returns = left + seconds;
            from = transform.position;
            middle = figure != null ? figure.position : from;
        }

        public void Refresh() => again = returns = 0f;

        // The clothes and the clips are done by then.
        void LateUpdate()
        {
            if (chest == null || figure == null)
                return;
            float now = Time.time, away = now - left, home = returns - now;
            Quaternion upright = Quaternion.LookRotation(Vector3.ProjectOnPlane(figure.forward, Vector3.up).sqrMagnitude > 0.001f ? Vector3.ProjectOnPlane(figure.forward, Vector3.up) : Vector3.forward);
            Quaternion lean = chest.rotation * Quaternion.Inverse(PaulingoDress.Turn("Chest"));
            Vector3 seat = chest.position + lean * Seat * figure.lossyScale.x;
            if (home <= 0f)
            {
                float talk = Mathf.Clamp01(1f - (now - spoke) / 0.7f);
                transform.SetPositionAndRotation(seat + Vector3.up * (0.12f * Mathf.Abs(Mathf.Sin(talk * 12f)) * talk), Quaternion.Slerp(upright, lean, 0.4f) * Quaternion.Euler(0f, 14f * Mathf.Sin(now * 0.9f), 0f));
                Flap(talk > 0f ? 60f * Mathf.Abs(Mathf.Sin(now * 22f)) * talk : 0f);
                return;
            }
            float turn = away * 130f;
            Vector3 round = middle + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * Wide + Vector3.up * (High + 0.3f * Mathf.Sin(now * 6f));
            Vector3 at = Vector3.Lerp(from, round, Mathf.SmoothStep(0f, 1f, away / Off));
            Vector3 ahead = Quaternion.Euler(0f, turn + 90f, 0f) * Vector3.forward;
            if (home < Back)
            {
                float t = Mathf.SmoothStep(0f, 1f, 1f - home / Back);
                at = Vector3.Lerp(at, seat, t);
                ahead = Vector3.Slerp(ahead, upright * Vector3.forward, t);
            }
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(ahead));
            Flap(75f + 45f * Mathf.Sin(now * 34f));
        }

        void Flap(float up)
        {
            if (wingL != null)
                wingL.rotation = transform.rotation * Quaternion.Euler(0f, 0f, -up) * restL;
            if (wingR != null)
                wingR.rotation = transform.rotation * Quaternion.Euler(0f, 0f, up) * restR;
        }
    }
}
