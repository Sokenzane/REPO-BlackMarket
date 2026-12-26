using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace BlackMarket
{
    /// <summary>World positions of the props around the vendor (his frame is in Model.Layout: he faces +Z).</summary>
    internal static class VendorLayout
    {
        public static Vector3 TrayLocal => VendorVisual.U(Model.Layout.Tray);
        public static Vector3 TrunkLocal => VendorVisual.U(Model.Layout.Trunk);
        public static float TrayRadius => Model.Layout.TrayRadius;

        public static Vector3 Tray(Vector3 pos, float yaw) => pos + Quaternion.Euler(0f, yaw, 0f) * TrayLocal;
        public static Vector3 Trunk(Vector3 pos, float yaw) => pos + Quaternion.Euler(0f, yaw, 0f) * TrunkLocal;
    }

    /// <summary>
    /// Finds a corner or a recess far from the truck: back against a wall, another wall at his side, away from the
    /// routes between the level points, from the passages between modules and from doors.
    /// </summary>
    internal static class VendorPlacement
    {
        private const float EyeHeight = 1.2f;      // above most furniture: what is hit here is a wall or tall enough to pass for one
        private const float WallSearch = 7f;
        private const float BackGap = 0.5f;
        private const float LanternSideGap = 0.95f; // his lantern pole sticks out on his left
        private const float TrunkSideGap = 0.7f;

        private sealed class Spot
        {
            public Vector3 Pos;
            public float Yaw;
            public bool Far;
            public int Tier;      // 0 best .. 3 last resort
            public float Score;
            public float PathDistance;
        }

        /// <summary>The routes players and monsters follow: segments between connected level points, and the open passages between modules.</summary>
        private sealed class Routes
        {
            public readonly List<(Vector3 a, Vector3 b)> Segments = new List<(Vector3, Vector3)>();
            public readonly List<Vector3> Passages = new List<Vector3>();
        }

        private static int _mask = -1, _propMask, _hingeMask;

        private static int Mask
        {
            get
            {
                if (_mask == -1)
                {
                    _mask = LayerMask.GetMask("Default");
                    _propMask = LayerMask.GetMask("PhysGrabObject", "PhysGrabObjectCart", "PhysGrabObjectHinge", "StaticGrabObject");
                    _hingeMask = LayerMask.GetMask("PhysGrabObjectHinge");
                }
                return _mask;
            }
        }

        public static Vector3 SnapToFloor(Vector3 p, out bool ok)
        {
            ok = Physics.Raycast(p + Vector3.up * 1.0f, Vector3.down, out var hit, 3f, Mask, QueryTriggerInteraction.Ignore)
                 && hit.normal.y > 0.7f;
            return ok ? hit.point : p;
        }

        public static bool TryFindSpot(out Vector3 pos, out float yaw)
        {
            pos = Vector3.zero;
            yaw = 0f;
            var points = SemiFunc.LevelPointsGetAll();
            if (points == null || points.Count == 0) return false;

            Vector3 truck = LevelGenerator.Instance.LevelPathTruck != null
                ? LevelGenerator.Instance.LevelPathTruck.transform.position
                : Vector3.zero;
            var extractions = new List<Vector3>();
            try
            {
                foreach (var e in RoundDirector.instance.extractionPointList)
                    if (e != null) extractions.Add(e.transform.position);
            }
            catch { }

            var usable = points
                .Where(p => p != null && !p.Truck && (p.Room == null || (!p.Room.Truck && !p.Room.Extraction)))
                .Where(p => extractions.All(e => Vector3.Distance(e, p.transform.position) > 8f))
                .OrderByDescending(p => Vector3.Distance(p.transform.position, truck))
                .ToList();
            if (usable.Count == 0) return false;

            Doors.Find();
            var routes = FindRoutes(points);
            var spots = new List<Spot>();
            int farCount = Mathf.Max(1, usable.Count / 2);
            for (int i = 0; i < usable.Count; i++)
                Collect(usable[i].transform.position, i < farCount, routes, extractions, spots);

            // The far half of the map first (a reason to explore the remote corners), but a real corner closer to the
            // truck beats a plain wall far away.
            var best = Pick(spots, s => s.Far && s.Tier == 0) ?? Pick(spots, s => s.Far && s.Tier == 1)
                ?? Pick(spots, s => s.Tier == 0) ?? Pick(spots, s => s.Tier == 1)
                ?? Pick(spots, s => s.Tier == 2) ?? Pick(spots, s => s.Tier == 3);
            if (best == null) return false;
            pos = best.Pos;
            yaw = best.Yaw;
            Plugin.Log.LogInfo($"Vendor spot: {(best.Tier <= 1 ? "corner" : "along a wall")} (tier {best.Tier}), " +
                $"{best.PathDistance:0.0} m from the nearest route, {spots.Count(s => s.Tier <= 1)} corner(s) among {spots.Count} spot(s).");
            return true;
        }

        /// <summary>One of the better spots of the group, at random, so he does not always stand in the same place.</summary>
        private static Spot Pick(List<Spot> spots, System.Func<Spot, bool> group)
        {
            var list = spots.Where(group).OrderByDescending(s => s.Score).ToList();
            if (list.Count == 0) return null;
            return list[Random.Range(0, Mathf.Min(list.Count, Mathf.Max(4, list.Count / 2)))];
        }

        private static Routes FindRoutes(List<LevelPoint> points)
        {
            var routes = new Routes();
            foreach (var p in points)
            {
                if (p == null) continue;
                Vector3 a = p.transform.position;
                bool passage = false;
                if (p.ConnectedPoints != null)
                {
                    foreach (var other in p.ConnectedPoints)
                    {
                        if (other == null) continue;
                        routes.Segments.Add((a, other.transform.position));
                        passage |= p.ModuleConnect && other.ModuleConnect;
                    }
                }
                if (passage) routes.Passages.Add(a); // unconnected module exits are walled off: fine places for him
            }
            return routes;
        }

        /// <summary>Every spot seen from this level point: the corners at both ends of each wall, then the wall itself.</summary>
        private static void Collect(Vector3 point, bool far, Routes routes, List<Vector3> extractions, List<Spot> spots)
        {
            Vector3 floor = SnapToFloor(point, out bool ok);
            if (!ok) return;
            Vector3 eye = floor + Vector3.up * EyeHeight;
            for (int i = 0; i < 16; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                if (!HitWall(eye, dir, WallSearch, out var wall)) continue;
                Vector3 facing = Flat(wall.normal);
                Vector3 right = Vector3.Cross(Vector3.up, facing); // his right hand side
                Vector3 atWall = new Vector3(wall.point.x, floor.y, wall.point.z) + facing * BackGap;

                foreach (float side in new[] { -1f, 1f })
                {
                    if (!HitWall(atWall + Vector3.up * EyeHeight, right * side, WallSearch, out var corner)) continue;
                    if (Vector3.Dot(Flat(corner.normal), right * side) > -0.7f) continue; // a slanted wall is no corner
                    float gap = side < 0f ? LanternSideGap : TrunkSideGap;
                    TryAdd(atWall + right * (side * (corner.distance - gap)), facing, floor, far, routes, extractions, spots);
                }
                TryAdd(atWall, facing, floor, far, routes, extractions, spots);
            }
        }

        private static void TryAdd(Vector3 candidate, Vector3 facing, Vector3 from, bool far, Routes routes, List<Vector3> extractions, List<Spot> spots)
        {
            candidate = SnapToFloor(candidate, out bool ok);
            if (!ok || Mathf.Abs(candidate.y - from.y) > 0.5f) return;
            float yaw = Quaternion.LookRotation(facing).eulerAngles.y;
            foreach (var s in spots)
            {
                if ((s.Pos - candidate).sqrMagnitude > 0.25f || Mathf.Abs(Mathf.DeltaAngle(s.Yaw, yaw)) > 30f) continue;
                s.Far |= far;
                return; // same place, seen from another point
            }
            if (extractions.Any(e => Vector3.Distance(e, candidate) < 6f)) return;
            if (!HasRoom(candidate, yaw)) return;
            // From his back to the far side of his trunk, lantern included.
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            if (Doors.Hit(candidate + turn * new Vector3(-0.1f, 0f, 0.3f), turn, new Vector3(0.7f, 1f, 0.6f))) return;

            Vector3 right = Vector3.Cross(Vector3.up, facing);
            Vector3 chest = candidate + Vector3.up * EyeHeight;

            // A solid wall behind his whole width, not a door frame or a pillar.
            foreach (float x in new[] { -0.4f, 0f, 0.4f })
                if (!HitWall(chest + right * x, -facing, 0.95f, out _)) return;

            bool left = SideClosed(chest, facing, -right, LanternSideGap + 0.4f);
            bool rightSide = SideClosed(chest, facing, right, TrunkSideGap + 0.4f);

            Vector3 trunk = VendorLayout.Trunk(candidate, yaw);
            Vector3 tray = VendorLayout.Tray(candidate, yaw);
            float body = Mathf.Min(RouteDistance(candidate, routes), RouteDistance(trunk, routes));
            float front = RouteDistance(tray, routes);
            float passage = routes.Passages.Count == 0 ? 99f : routes.Passages.Min(p => FlatDistance(p, trunk, 3f));
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            bool door = Physics.CheckBox(candidate + rot * new Vector3(0f, 1f, 1f), new Vector3(1.1f, 0.8f, 1.3f), rot, _hingeMask, QueryTriggerInteraction.Ignore);
            bool cluttered = Physics.CheckBox(candidate + rot * new Vector3(0f, 0.9f, 0.9f), new Vector3(0.6f, 0.7f, 1.0f), rot, _propMask, QueryTriggerInteraction.Ignore);
            bool reachable = Reachable(from, candidate + facing * 2.1f);

            bool corner = left || rightSide;
            bool clear = !door && !cluttered && reachable;
            int tier = 3;
            if (corner && clear && body >= 1.6f && front >= 1f && passage >= 3f) tier = 0;
            else if (corner && clear && body >= 1.1f && front >= 0.5f && passage >= 2.2f) tier = 1;
            else if (clear && body >= 1.4f && front >= 0.8f && passage >= 2.5f) tier = 2;

            // Prefers tight recesses, then distance from the traffic.
            int closed = 0;
            Vector3 middle = trunk + Vector3.up * EyeHeight;
            for (int i = 0; i < 12; i++)
                if (HitWall(middle, Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward, 2.5f, out _)) closed++;
            float score = closed / 12f * 2f + Mathf.Min(body, 4f) / 4f * 2f + (left && rightSide ? 0.7f : 0f) - (clear ? 0f : 2f);

            spots.Add(new Spot { Pos = candidate, Yaw = yaw, Far = far, Tier = tier, Score = score, PathDistance = Mathf.Min(body, front) });
        }

        /// <summary>Room for him (standing height), his trunk and the tray in front, on level ground.</summary>
        private static bool HasRoom(Vector3 candidate, float yaw)
        {
            if (Physics.CheckCapsule(candidate + Vector3.up * 0.45f, candidate + Vector3.up * 1.6f, 0.3f, Mask, QueryTriggerInteraction.Ignore))
                return false;
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 trunk = VendorLayout.Trunk(candidate, yaw);
            Vector3 tray = VendorLayout.Tray(candidate, yaw);
            foreach (var p in new[] { trunk, tray, candidate + rot * new Vector3(-0.45f, 0f, 0.7f), candidate + rot * new Vector3(0.45f, 0f, 0.7f) })
            {
                Vector3 f = SnapToFloor(p, out bool ok);
                if (!ok || Mathf.Abs(f.y - candidate.y) > 0.3f) return false;
            }
            if (Physics.Linecast(candidate + Vector3.up * 0.5f, tray + Vector3.up * 0.5f, Mask, QueryTriggerInteraction.Ignore))
                return false;
            if (Physics.Linecast(candidate + Vector3.up * 1.2f, trunk + Vector3.up * 1.2f, Mask, QueryTriggerInteraction.Ignore))
                return false;
            // the trunk (1 m wide) and the tray need free space
            if (Physics.CheckBox(trunk + Vector3.up * 0.65f, new Vector3(0.5f, 0.5f, 0.2f), rot, Mask, QueryTriggerInteraction.Ignore))
                return false;
            return !Physics.CheckBox(tray + Vector3.up * 0.6f, new Vector3(0.45f, 0.5f, 0.45f), rot, Mask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>A wall on this side, next to him and next to his trunk.</summary>
        private static bool SideClosed(Vector3 chest, Vector3 facing, Vector3 side, float reach) =>
            HitWall(chest + facing * 0.1f, side, reach, out _) && HitWall(chest + facing * 0.75f, side, reach, out _);

        private static bool Reachable(Vector3 from, Vector3 customer)
        {
            if (!NavMesh.SamplePosition(from, out var a, 1.5f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(customer, out var b, 1f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        private static bool HitWall(Vector3 from, Vector3 dir, float distance, out RaycastHit hit) =>
            Physics.Raycast(from, dir, out hit, distance, Mask, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.normal.y) < 0.3f;

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

        private static float RouteDistance(Vector3 p, Routes routes)
        {
            float best = 99f;
            foreach (var (a, b) in routes.Segments)
            {
                Vector3 ab = new Vector3(b.x - a.x, 0f, b.z - a.z);
                float len = ab.sqrMagnitude;
                float t = len < 0.0001f ? 0f : Mathf.Clamp01(((p.x - a.x) * ab.x + (p.z - a.z) * ab.z) / len);
                best = Mathf.Min(best, FlatDistance(a + (b - a) * t, p, 2.5f));
            }
            return best;
        }

        /// <summary>Distance on the floor plan; another storey does not count.</summary>
        private static float FlatDistance(Vector3 a, Vector3 b, float storey)
        {
            if (Mathf.Abs(a.y - b.y) > storey) return 99f;
            float x = a.x - b.x, z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }
    }
}
