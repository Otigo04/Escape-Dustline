using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // What the clothes of the three bosses of Signal Mountain share: an own body with one pivot per bone instead of the
    // ordinary figure (tools/blender/signalboss), something in the left hand, glowing parts on the head.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(EnemyAvatar))]
    public abstract class SignalOutfit : MonoBehaviour
    {
        [SerializeField] GameObject body;

        // grip of the left hand from the wrist, as in BossAnimator
        static readonly Vector3 PalmL = new Vector3(-0.003f, -0.05f, 0.012f);

        Renderer[] hiddenParts;
        protected CharacterVisual Visual { get; private set; }

        public Vector3 Muzzle => Visual != null && Visual.Muzzle != null ? Visual.Muzzle.position : transform.position + transform.forward * (0.75f * transform.lossyScale.z);

        // Start: the avatar makes the figure in its Awake and moves it in the first Update.
        void Start()
        {
            Visual = GetComponent<EnemyAvatar>().Visual;
            if (Visual == null || body == null)
                return;
            Dictionary<string, Transform> bones = PaulingoDress.Undress(Visual);
            PaulingoDress.Wear(Visual, bones, body);
            Visual.SetExtras();
            Dress(bones);
            GetComponent<HitFlash>()?.Refresh();
        }

        protected abstract void Dress(Dictionary<string, Transform> bones);

        // A glowing part on the head, from its bone in the axes of the figure, in metres of the model.
        protected Renderer Glow(Dictionary<string, Transform> bones, PrimitiveType shape, Vector3 at, Vector3 size, Color color)
        {
            if (!bones.TryGetValue("Head", out Transform head))
                return null;
            Transform figure = Visual.transform;
            Quaternion stand = figure.rotation * PaulingoDress.Turn("Head");
            Transform part = EnemyAccents.Part(figure, "Glow", shape, Vector3.zero, size, color, true);
            part.SetPositionAndRotation(head.position + stand * at * figure.lossyScale.y, stand);
            part.SetParent(head, true);
            return part.GetComponent<Renderer>();
        }

        // A model in the left hand, upright. One draw call, without its colliders.
        protected Transform InLeft(GameObject model, string named)
        {
            if (model == null)
                return null;
            Transform holder = Copy(model, named, Visual.transform);
            Visual.HoldLeft(holder, PalmL, Quaternion.identity);
            return holder;
        }

        protected static Transform Copy(GameObject model, string named, Transform parent)
        {
            Transform holder = new GameObject(named).transform;
            holder.SetParent(parent, false);
            GameObject copy = Instantiate(model, holder);
            foreach (Collider c in copy.GetComponentsInChildren<Collider>())
                Destroy(c);
            CharacterBake.Bake(holder, new List<Renderer>(copy.GetComponentsInChildren<Renderer>(true)), null);
            return holder;
        }

        public void Hide(bool hide)
        {
            if (TryGetComponent(out EnemyHealthBar bar))
                bar.Hidden = hide;
            if (Visual == null)
                return;
            if (hide)
                hiddenParts = Visual.GetComponentsInChildren<Renderer>(true);
            if (hiddenParts == null)
                return;
            foreach (Renderer r in hiddenParts)
                if (r != null)
                    r.forceRenderingOff = hide;
        }
    }
}
