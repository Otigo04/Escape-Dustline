using System.Collections.Generic;
using Dustline.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.CameraRig
{
    // While the player is in a building, whatever stands between the camera and that building goes, not only a round hole
    // around him: neighbouring houses as a whole (roof, walls, doors, furniture), trees and sheds become very faint.
    // Of a neighbour a dark floor is left, so his rooms stay a secret, and his shadow, so the light in the room he is in
    // does not jump. Who is in there shows by the same rules as ever (HidesInside).
    public partial class OcclusionFader
    {
        // a tree before the house he is in; fainter than one he walks behind, there can be several in a row
        const float AsideOpacity = 0.1f;
        // no house or tree further away than this can reach into the picture of the house
        const float CoverRange = 30f;

        House standsIn;
        float standsOn;
        int housesThen;
        readonly List<House> aside = new List<House>();
        readonly List<Vector3> viewPoints = new List<Vector3>();
        readonly HashSet<Transform> coverers = new HashSet<Transform>();
        readonly List<Renderer> smoke = new List<Renderer>();

        // Every frame: the building he is in, or null.
        void StandBack(House house)
        {
            if (house != null && !house.PlayerInside)
                house = null;
            float floor = house != null ? FloorUnder(house) : 0f;
            if (house != standsIn || house != null && (floor != standsOn || houses.Count != housesThen))
            {
                standsIn = house;
                standsOn = floor;
                housesThen = houses.Count;
                foreach (House other in aside)
                    ComeBack(other);
                aside.Clear();
                foreach (Renderer r in smoke)
                    if (r != null)
                        r.forceRenderingOff = false;
                smoke.Clear();
                coverers.Clear();
                if (house != null)
                    ClearView();
            }

            // whoever still faded one of these a moment ago gives the shadow mode back with the material
            foreach (House other in aside)
                foreach (HousePart part in other.Parts)
                    if (part.Renderer != null && part.Renderer.shadowCastingMode != ShadowCastingMode.ShadowsOnly)
                        part.Renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        float FloorUnder(House house)
        {
            float ground = GroundOf(house);
            if (house.Storeys == null)
                return ground;
            return ground + Storeys.Height * Mathf.Max(0, Mathf.RoundToInt((target.position.y - Storeys.CentreHeight - ground) / Storeys.Height));
        }

        static void Footprint(House house, out Vector3 centre, out float yaw, out Vector2 size)
        {
            if (house.Cutaway != null)
            {
                centre = house.Cutaway.Center;
                yaw = house.Cutaway.Yaw;
                size = house.Cutaway.Size;
                return;
            }
            Rect r = house.Storeys.Footprint;
            centre = new Vector3(r.center.x, 0f, r.center.y);
            yaw = 0f;
            size = r.size;
        }

        void ClearView()
        {
            Vector3 toCamera = -cam.transform.forward;
            Footprint(standsIn, out Vector3 centre, out float yaw, out Vector2 size);
            centre.y = standsOn;
            ViewCover.Points(centre, yaw, size, viewPoints);
            foreach (House other in houses)
            {
                if (other == standsIn || !other.Alive || other.PlayerInside || other.Bounds.SqrDistance(centre) > CoverRange * CoverRange)
                    continue;
                Footprint(other, out Vector3 at, out float otherYaw, out Vector2 otherSize);
                if (!ViewCover.Hides(at, otherYaw, otherSize, GroundOf(other), other.Bounds.max.y, viewPoints, toCamera))
                    continue;
                Close(other);
                other.Aside = true;
                other.Cover ??= NewShade(at, otherYaw, otherSize, RoomRim, GroundOf(other), TopOf(other), false);
                aside.Add(other);
            }

            // the smoke of a chimney that is no longer there
            foreach (ParticleSystemRenderer r in FindObjectsByType<ParticleSystemRenderer>())
            {
                if (r.forceRenderingOff || !r.name.Contains("Chimney"))
                    continue;
                bool gone = standsIn.Contains(r.transform.position);
                foreach (House other in aside)
                    gone |= other.Contains(r.transform.position);
                if (!gone)
                    continue;
                r.forceRenderingOff = true;
                smoke.Add(r);
            }
            FindCoverers();
        }

        static void ComeBack(House house)
        {
            house.Aside = false;
            Set(house.Cover, 0f, true);
            foreach (HousePart part in house.Parts)
                if (part.Renderer != null)
                    part.Renderer.shadowCastingMode = part.Shadows;
        }

        // The things that are no houses, looked up with the candidates once a second and on the way in.
        void FindCoverers()
        {
            coverers.Clear();
            if (standsIn == null || !standsIn.Alive || viewPoints.Count == 0)
                return;
            Vector3 toCamera = -cam.transform.forward;
            Footprint(standsIn, out Vector3 centre, out float _, out Vector2 _);
            foreach (Renderer r in candidates)
            {
                if (r == null || houseOf.ContainsKey(r) || !groupOf.TryGetValue(r, out Transform group) || coverers.Contains(group))
                    continue;
                Bounds b = r.bounds;
                // what stands in the house itself only goes when it covers the player
                if (b.SqrDistance(centre) > CoverRange * CoverRange || standsIn.Contains(b.center) || houseRoots.Contains(GroupOf(r.transform)))
                    continue;
                bool hides = false;
                if (partBounds.TryGetValue(r, out Bounds[] parts))
                    foreach (Bounds part in parts)
                        hides |= ViewCover.Hides(part, viewPoints, toCamera);
                else
                    hides = ViewCover.Hides(b, viewPoints, toCamera);
                if (hides)
                    coverers.Add(group);
            }
        }
    }
}
