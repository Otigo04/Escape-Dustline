using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // A boss off the ground (on a rope, under a balloon): the figure is up there, he himself stays on the floor below it, so
    // storeys and leash go on as always. His body is switched off meanwhile: nobody bumps into it, no bullet stops at it.
    public sealed class BossFlight
    {
        readonly RangedEnemy self;
        readonly CharacterController body;
        readonly System.Action<float> lift;
        Vector3 from, to;
        float start, seconds, high;

        public BossFlight(RangedEnemy owner, System.Action<float> lifts)
        {
            self = owner;
            lift = lifts;
            owner.TryGetComponent(out body);
        }

        public bool Aloft { get; private set; }
        public bool Falling { get; private set; }
        // of the floor he took off from
        public float Floor { get; private set; }
        public float Height => high;

        public void TakeOff()
        {
            Aloft = true;
            Falling = false;
            Floor = AbilityFx.GroundUnder(self.transform).y;
            self.KeepsTrack = true;
            if (body != null)
                body.enabled = false;
        }

        // His middle when he stands on the floor there.
        public Vector3 Middle(Vector3 ground) => new Vector3(ground.x, Floor + Storeys.CentreHeight * self.transform.lossyScale.y, ground.z);

        public void Fly(Vector3 middle, float height)
        {
            high = height;
            self.AbilityFly(middle);
            lift(height);
        }

        // Down to the next free floor.
        public void Fall(float inSeconds)
        {
            Falling = true;
            start = Time.time;
            seconds = Mathf.Max(0.01f, inSeconds);
            from = to = self.transform.position;
            if (Storeys.Sample(new Vector3(from.x, Floor + 0.1f, from.z), Floor, 4f, out Vector3 free))
                to = Middle(free);
        }

        // True in the frame he is down.
        public bool TickFall()
        {
            float gone = Mathf.Clamp01((Time.time - start) / seconds);
            self.AbilityFly(Vector3.Lerp(from, to, gone));
            lift(high * (1f - gone * gone));
            if (gone < 1f)
                return false;
            Land();
            return true;
        }

        // Back on the ground at once, however it came to it.
        public void Land()
        {
            if (!Aloft)
                return;
            if (!Falling)
                Fall(0f);
            Aloft = Falling = false;
            high = 0f;
            lift(0f);
            self.AbilityFly(to);
            self.KeepsTrack = false;
            if (body != null)
                body.enabled = true;
        }
    }

    // Circles that something comes down in, called one after the other while he goes on.
    public sealed class BossDrops
    {
        struct Drop
        {
            public GroundMark Mark;
            public Vector3 At;
            public float Lands;
            public bool On;
        }

        readonly Drop[] drops;
        readonly Color color;
        readonly float radius, warn;
        int next;

        public BossDrops(int most, Color shown, float wide, float warning)
        {
            drops = new Drop[most];
            color = shown;
            radius = wide;
            warn = warning;
        }

        public void Call(Vector3 ground)
        {
            ref Drop d = ref drops[next++ % drops.Length];
            d.Mark ??= GroundMark.Disc(color);
            d.At = ground;
            d.Lands = Time.time + warn;
            d.On = true;
        }

        public void Tick(System.Action<Vector3> landed)
        {
            for (int i = 0; i < drops.Length; i++)
            {
                if (!drops[i].On)
                    continue;
                float left = drops[i].Lands - Time.time;
                drops[i].Mark.ShowDisc(drops[i].At, radius, 1f - left / warn);
                if (left > 0f)
                    continue;
                drops[i].On = false;
                drops[i].Mark.Hide();
                landed(drops[i].At);
            }
        }

        public void Clear()
        {
            for (int i = 0; i < drops.Length; i++)
            {
                drops[i].On = false;
                drops[i].Mark?.Hide();
            }
        }

        public void Destroy()
        {
            foreach (Drop d in drops)
                d.Mark?.Destroy();
        }
    }
}
