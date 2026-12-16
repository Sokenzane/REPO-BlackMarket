using System.Collections.Generic;
using System.Linq;
using UnityEngine;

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

    /// <summary>Finds a dark corner far from the truck: a level point, backed against a wall, with room for his trunk and tray.</summary>
    internal static class VendorPlacement
    {
        private static int _mask = -1;

        private static int Mask
        {
            get
            {
                if (_mask == -1) _mask = LayerMask.GetMask("Default");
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

            // The far half of the map, in random order: a reason to explore the remote corners.
            var far = usable.Take(Mathf.Max(1, usable.Count / 2)).OrderBy(_ => Random.value).ToList();
            foreach (var p in far.Take(25))
                if (TryAt(p.transform.position, out pos, out yaw)) return true;
            foreach (var p in usable.OrderBy(_ => Random.value).Take(25))
                if (TryAt(p.transform.position, out pos, out yaw)) return true;
            return false;
        }

        private static bool TryAt(Vector3 point, out Vector3 pos, out float yaw)
        {
            pos = Vector3.zero;
            yaw = 0f;
            Vector3 floor = SnapToFloor(point, out bool ok);
            if (!ok) return false;

            // Back against the nearest wall.
            Vector3 eye = floor + Vector3.up * 0.9f;
            float best = float.MaxValue;
            RaycastHit wall = default;
            for (int i = 0; i < 16; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                if (Physics.Raycast(eye, dir, out var hit, 4f, Mask, QueryTriggerInteraction.Ignore)
                    && Mathf.Abs(hit.normal.y) < 0.3f && hit.distance > 0.6f && hit.distance < best)
                {
                    best = hit.distance;
                    wall = hit;
                }
            }

            Vector3 candidate;
            Vector3 facing;
            if (best < float.MaxValue)
            {
                facing = new Vector3(wall.normal.x, 0f, wall.normal.z).normalized;
                candidate = new Vector3(wall.point.x, floor.y, wall.point.z) + facing * 0.5f;
                candidate = SnapToFloor(candidate, out ok);
                if (!ok || Mathf.Abs(candidate.y - floor.y) > 0.5f) return false;
            }
            else
            {
                facing = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                candidate = floor;
            }

            // Room for him (standing height), his trunk and the tray in front.
            if (Physics.CheckCapsule(candidate + Vector3.up * 0.45f, candidate + Vector3.up * 1.6f, 0.3f, Mask, QueryTriggerInteraction.Ignore))
                return false;
            float y = Quaternion.LookRotation(facing).eulerAngles.y;
            Quaternion rot = Quaternion.Euler(0f, y, 0f);
            Vector3 trunk = VendorLayout.Trunk(candidate, y);
            Vector3 tray = VendorLayout.Tray(candidate, y);
            foreach (var p in new[] { trunk, tray, candidate + rot * new Vector3(-0.45f, 0f, 0.7f), candidate + rot * new Vector3(0.45f, 0f, 0.7f) })
            {
                Vector3 f = SnapToFloor(p, out ok);
                if (!ok || Mathf.Abs(f.y - candidate.y) > 0.3f) return false;
            }
            if (Physics.Linecast(candidate + Vector3.up * 0.5f, tray + Vector3.up * 0.5f, Mask, QueryTriggerInteraction.Ignore))
                return false;
            if (Physics.Linecast(candidate + Vector3.up * 1.2f, trunk + Vector3.up * 1.2f, Mask, QueryTriggerInteraction.Ignore))
                return false;
            // the trunk (1 m wide) and the tray need free space
            if (Physics.CheckBox(trunk + Vector3.up * 0.65f, new Vector3(0.5f, 0.5f, 0.2f), rot, Mask, QueryTriggerInteraction.Ignore))
                return false;
            if (Physics.CheckBox(tray + Vector3.up * 0.6f, new Vector3(0.45f, 0.5f, 0.45f), rot, Mask, QueryTriggerInteraction.Ignore))
                return false;

            pos = candidate;
            yaw = y;
            return true;
        }
    }
}
