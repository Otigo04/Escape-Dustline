using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Lineman's own body instead of the ordinary one (tools/blender/lineman/make_lineman.py, one pivot per bone): climbing
    // harness, welding mask, the cable drum on his back. The slit of the mask glows.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(EnemyAvatar))]
    public sealed class LinemanOutfit : MonoBehaviour
    {
        [SerializeField] GameObject body;

        // the slit from the head bone in the axes of the figure (SLIT in make_lineman.py)
        static readonly Vector3 SlitAt = new Vector3(0f, 0.128f, 0.196f);

        CharacterVisual visual;

        public Vector3 Muzzle => visual != null && visual.Muzzle != null ? visual.Muzzle.position : transform.position + transform.forward * (0.75f * transform.lossyScale.z);

        // Start: the avatar makes the figure in its Awake and moves it in the first Update.
        void Start()
        {
            visual = GetComponent<EnemyAvatar>().Visual;
            if (visual == null || body == null)
                return;
            Dictionary<string, Transform> bones = PaulingoDress.Undress(visual);
            PaulingoDress.Wear(visual, bones, body);
            visual.SetExtras();
            if (bones.TryGetValue("Head", out Transform head))
            {
                Transform figure = visual.transform;
                Quaternion stand = figure.rotation * PaulingoDress.Turn("Head");
                Transform slit = EnemyAccents.Part(figure, "Glow Slit", PrimitiveType.Cube, Vector3.zero, new Vector3(0.15f, 0.034f, 0.016f), AbilityFx.Current, true);
                slit.SetPositionAndRotation(head.position + stand * SlitAt * figure.lossyScale.y, stand);
                slit.SetParent(head, true);
            }
            GetComponent<HitFlash>()?.Refresh();
        }
    }
}
