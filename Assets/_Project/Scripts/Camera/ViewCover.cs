using System.Collections.Generic;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.CameraRig
{
    // What stands between the camera and the house the player is in. The camera never turns, so this is a matter of the two
    // houses alone and not of where he walks: nothing comes and goes while he is in there.
    public static class ViewCover
    {
        // points of the storey this far apart; low over the floor and as high as the furniture
        const float Step = 1.5f, Low = 0.15f, High = 1.8f;
        // roofs hang over the walls
        public const float Eaves = 0.5f;

        // The points of a storey that have to be seen. centre lies on its floor.
        public static void Points(Vector3 centre, float yaw, Vector2 size, List<Vector3> into)
        {
            into.Clear();
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            int nx = Mathf.Max(2, Mathf.CeilToInt(size.x / Step) + 1), nz = Mathf.Max(2, Mathf.CeilToInt(size.y / Step) + 1);
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    Vector3 at = centre + turn * new Vector3((x / (nx - 1f) - 0.5f) * (size.x - 0.4f), Low, (z / (nz - 1f) - 0.5f) * (size.y - 0.4f));
                    into.Add(at);
                    into.Add(at + Vector3.up * (High - Low));
                }
        }

        // Does a house (its footprint turned by yaw, from the ground up to top) hide one of the points? toCamera: the way
        // back from the picture to the camera.
        public static bool Hides(Vector3 centre, float yaw, Vector2 size, float ground, float top, List<Vector3> points, Vector3 toCamera)
        {
            Quaternion back = Quaternion.Euler(0f, -yaw, 0f);
            var box = new Bounds(new Vector3(0f, (ground + top) * 0.5f, 0f), new Vector3(size.x + Eaves * 2f, top - ground, size.y + Eaves * 2f));
            var from = new Vector3(centre.x, 0f, centre.z);
            Vector3 way = back * toCamera;
            for (int i = 0; i < points.Count; i++)
            {
                // a neighbour whose eaves reach over the wall hides nothing by that
                if (CutawayMath.Inside(centre, yaw, size, points[i], Eaves))
                    continue;
                if (box.IntersectRay(new Ray(back * (points[i] - from), way)))
                    return true;
            }
            return false;
        }

        public static bool Hides(Bounds box, List<Vector3> points, Vector3 toCamera)
        {
            for (int i = 0; i < points.Count; i++)
                if (box.IntersectRay(new Ray(points[i], toCamera)))
                    return true;
            return false;
        }
    }
}
