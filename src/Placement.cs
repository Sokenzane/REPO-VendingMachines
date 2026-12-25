using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace VendingMachines
{
    /// <summary>
    /// Picks where machines go: empty valuable spots (Medium and bigger) away from the truck, with floor under
    /// them, a wall behind and room in front, then backs the cabinet against the wall.
    /// </summary>
    internal static class Placement
    {
        internal static readonly Vector3 Half = new Vector3(.53f, .95f, .41f);
        static int Solid => LayerMask.GetMask("Default");
        static int Blocking => Solid | SemiFunc.LayerMaskGetPhysGrabObject().value | LayerMask.GetMask("Player", "Enemy", "PhysGrabObject", "StaticGrabObject");

        public static List<(Vector3 pos, float yaw)> Find(int want)
        {
            var result = new List<(Vector3, float)>();
            if (!LevelGenerator.Instance.LevelPathTruck) return result;
            var truck = LevelGenerator.Instance.LevelPathTruck.transform.position;
            var candidates = new List<Vector3>();
            foreach (var v in Object.FindObjectsByType<ValuableVolume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (v && v.VolumeType >= ValuableVolume.Type.Medium) candidates.Add(v.transform.position);
            // Path points as a backup (room middles), pushed to the side later by the wall search.
            foreach (var p in LevelGenerator.Instance.LevelPathPoints)
                if (p && !p.inStartRoom && !(p.Room && p.Room.Truck)) candidates.Add(p.transform.position);
            Doors.Find();
            candidates = candidates.OrderBy(_ => Random.value).ToList();
            foreach (var c in candidates)
            {
                if (result.Count >= want) break;
                if (Vector3.Distance(c, truck) < 17f) continue;
                if (Try(c, truck, result, out var pos, out var yaw)) result.Add((pos, yaw));
            }
            return result;
        }

        // Try all nearby walls. Open rooms often have several equally long
        // sight lines, so looking opposite just the longest ray misses good spots.
        static bool Try(Vector3 near, Vector3 truck, List<(Vector3, float)> placed, out Vector3 pos, out float yaw)
        {
            pos = default; yaw = 0;
            if (!Physics.Raycast(near + Vector3.up * .6f, Vector3.down, out var floor, 2.5f, Solid, QueryTriggerInteraction.Ignore)) return false;
            if (floor.normal.y < .9f) return false;
            var origin = floor.point + Vector3.up;
            for (int i = 0; i < 16; i++)
            {
                var dir = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward;
                if (!Physics.Raycast(origin, dir, out var wall, 3f, Solid, QueryTriggerInteraction.Ignore) ||
                    Mathf.Abs(wall.normal.y) > .12f) continue;
                var normal = Vector3.ProjectOnPlane(wall.normal, Vector3.up).normalized;
                var spot = wall.point + normal * (Half.z + .06f);
                spot.y = floor.point.y;
                if (Vector3.Distance(spot, truck) < 20f || placed.Any(r => Vector3.Distance(r.Item1, spot) < 15f)) continue;
                // A low prop (including a safe) cannot stand in for a wall.
                if (!Physics.Raycast(spot + Vector3.up * 1.72f, -normal, out var top, .64f, Solid, QueryTriggerInteraction.Ignore) ||
                    Vector3.Dot(top.normal, normal) < .94f) continue;
                var rot = Quaternion.LookRotation(normal);
                if (!Fits(spot, rot)) continue;
                if (Doors.Hit(spot, rot, Half)) continue;
                pos = spot;
                yaw = rot.eulerAngles.y;
                return true;
            }
            return false;
        }

        static bool Fits(Vector3 spot, Quaternion rot)
        {
            if (Physics.CheckBox(spot + Vector3.up * (Half.y + .06f), Half, rot, Blocking, QueryTriggerInteraction.Ignore)) return false;
            // Floor under all four feet.
            foreach (var c in new[] { new Vector3(-.46f, 0, -.32f), new Vector3(.46f, 0, -.32f), new Vector3(-.46f, 0, .32f), new Vector3(.46f, 0, .32f) })
                if (!Physics.Raycast(spot + rot * c + Vector3.up * .12f, Vector3.down, .18f, Solid, QueryTriggerInteraction.Ignore)) return false;
            // Players can stand in front of the buttons.
            var front = spot + rot * Vector3.forward * 1.1f;
            if (!NavMesh.SamplePosition(front, out _, .62f, NavMesh.AllAreas)) return false;
            if (Physics.CheckBox(front + Vector3.up * .94f, new Vector3(.48f, .87f, .55f), rot, Blocking, QueryTriggerInteraction.Ignore)) return false;
            return true;
        }

        /// <summary>Dev: where the player is. Once dead, the floor under the ghost or spectator camera, because the avatar stays where it died.</summary>
        internal static Vector3 Viewer(PlayerAvatar me)
        {
            if (!me.isDisabled && !me.deadSet || !Camera.main) return me.transform.position;
            var eye = Camera.main.transform.position;
            return Physics.Raycast(eye, Vector3.down, out var floor, 5f, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore) ? floor.point : eye;
        }

        /// <summary>Dev: in front of the player, facing them, wall or not.</summary>
        public static bool InFrontOf(PlayerAvatar me, out Vector3 pos, out float yaw)
        {
            var cam = Camera.main ? Camera.main.transform : me.transform;
            var flat = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            var near = Viewer(me) + flat * 1.8f;
            pos = default; yaw = 0;
            if (!Physics.Raycast(near + Vector3.up, Vector3.down, out var floor, 3f, Solid, QueryTriggerInteraction.Ignore)) return false;
            pos = floor.point;
            yaw = Quaternion.LookRotation(-flat).eulerAngles.y;
            return true;
        }
    }
}
