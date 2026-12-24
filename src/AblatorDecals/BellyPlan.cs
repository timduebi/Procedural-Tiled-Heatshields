using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AblatorDecals
{
    internal static class BellyDirection
    {
        // 1.13: gear points away from the fuselage towards the landing side. Ignore
        // the fore/aft offset and use a fitted cockpit to disambiguate a rolled craft.
        // Neither of them on an upright rocket: one long side (front), like Starship. Its underside would be the engine end.
        internal static Vector3 FromGear(Vector3 nose, Vector3 cockpit, Vector3 front, Vector3 wheelSum, int wheels)
        {
            Vector3 gear = Vector3.ProjectOnPlane(wheelSum, nose);
            if (cockpit.sqrMagnitude > .5f)
                return wheels > 0 && Vector3.Dot(gear, cockpit) < -.5f * wheels ? -cockpit : cockpit;
            if (wheels >= 2 && gear.sqrMagnitude > .16f * wheels * wheels) return gear.normalized;
            return Mathf.Abs(nose.y) > .7f ? front : Vector3.down;
        }
    }

#if !ABLATORDECALS_PURE
    public partial class ModuleAblativeDecal
    {
        internal static bool FittedCockpit(Part p) => CoverPlanes(p) != null;
        internal static bool AlreadyHandled(Part p) => Glued(p) || Capping(p);
        // 1.13: what a shield on this side of the hull covers besides it: flaps on flaps, intakes, a shielded port, folding gear. Not what
        // stands on the far side (OnFarSide, GearOnDecalSide). ponytail: a preset with a wrap of 150 deg and more tiles that too, it is not counted
        internal static List<Part> TiledWith(Part host, Vector3 side)
        {
            bool Away(Part c) => c.attachMode == AttachModes.SRF_ATTACH && c.srfAttachNode != null &&
                Vector3.Dot(-c.partTransform.TransformDirection(c.srfAttachNode.orientation).normalized, side) < -0.3f;
            var list = new List<Part> { host };
            for (int i = 0; i < list.Count; i++)
                list.AddRange(Seated(list[i]).Where(c => Glued(c) || FoldingGear(c)).Concat(list[i].children.Where(c => i == 0 && c != null && Capping(c))).Where(c => !list.Contains(c) && !Away(c)).ToList());
            list.RemoveAt(0);
            return list;
        }
        // 1.13: the part whose shield tiles this flap, fin or intake: where it sits, through flaps on flaps
        internal static Part ShieldHost(Part p)
        {
            for (int i = 0; i < 20 && p != null && AlreadyHandled(p); i++) p = Seat(p);
            return p;
        }
    }

    // 1.13: on-demand editor scan. Sample the exposed lower skin of each hull part from
    // outside the craft. A small battery or a landing wheel must not hide an entire tank.
    internal sealed class BellyPlan
    {
        internal sealed class Target
        {
            internal Part Host;
            internal Vector3 Point;
            internal Vector3 Normal;    // the side the shield is put on, outward
            internal string Label;
            internal int With;          // number of flaps, intakes and gear its shield covers as well
            internal string Tip;        // and their names
            internal bool Include = true;
            internal bool Around;       // a fin below the belly: tiled on both sides
        }

        private sealed class Hull
        {
            internal Part Part;
            internal Bounds Bounds;
            internal Collider[] Colliders;
        }

        internal readonly List<Target> Targets = new List<Target>();
        internal int Covered;
        internal readonly Vector3 Direction;
        internal readonly AvailablePart Decal;
        internal readonly bool Available;
        private readonly Vector3 centre;

        internal BellyPlan(List<Part> ship, int mode)
        {
            Decal = PartLoader.getPartInfoByName("ablativeDecal");
            Available = Decal?.partPrefab != null && (ResearchAndDevelopment.IsExperimentalPart(Decal) ||
                ResearchAndDevelopment.PartTechAvailable(Decal) && ResearchAndDevelopment.PartModelPurchased(Decal));
            if (ship.Count == 0 || !Available) return;
            Part command = ship.Find(p => p != null && ModuleAblativeDecal.FittedCockpit(p));
            Part stageRoot = command ?? ship.Find(p => p != null && PartPredictor.Traits(p).IsCommand) ?? EditorLogic.RootPart;
            List<Part> stage = StageParts(ship, stageRoot);
            Vector3 nose = (command ?? EditorLogic.RootPart).transform.up;
            centre = (command ?? EditorLogic.RootPart).transform.position;
            Vector3 wheels = Vector3.zero;
            int n = 0;
            var hulls = new List<Hull>();
            foreach (Part p in stage)
            {
                if (p == null || p.partInfo == null || p is CompoundPart || p.FindModuleImplementing<ModuleAblativeDecal>() != null) continue;
                if (p.FindModuleImplementing<ModuleWheelBase>() != null)
                {
                    if (p.parent != null)
                    {
                        Vector3 offset = p.srfAttachNode == null ? p.transform.position - p.parent.transform.position :
                            -p.transform.TransformDirection(p.srfAttachNode.orientation);
                        wheels += Vector3.ProjectOnPlane(offset, nose).normalized;
                        n++;
                    }
                    continue;
                }
                if (!Candidate(p)) continue;
                // Part.Awake marks the primary collider as a trigger in the editor.
                // Exclude airlocks and ladders, never the hull itself.
                Collider[] solid = p.FindModelComponents<Collider>().Where(c => c != null && c.enabled &&
                    c.gameObject.activeInHierarchy && c.tag != "Airlock" && c.tag != "Ladder" &&
                    c.GetComponentInParent<AblativeDecalTilesMarker>() == null).ToArray();
                if (solid.Length == 0) continue;
                Bounds b = solid[0].bounds;
                for (int i = 1; i < solid.Length; ++i) b.Encapsulate(solid[i].bounds);
                hulls.Add(new Hull { Part = p, Bounds = b, Colliders = solid });
            }
            Direction = mode == 1 ? Vector3.down : BellyDirection.FromGear(nose,
                command != null ? command.transform.forward : Vector3.zero, EditorLogic.RootPart.transform.forward, wheels, n);
            if (mode == 2) Direction = -Direction;
            var glued = new List<Hull>();
            foreach (Hull hull in hulls)
            {
                // A vertical stabilizer can still expose a narrow end face to the
                // rays. Its broad lifting surfaces are not on the belly. 1.13: unless it hangs below: there both sides stand in the hot flow
                if (Upright(hull.Part) && !Hangs(hull, hulls)) continue;
                if (HasShield(hull.Part)) { ++Covered; continue; }
                if (ModuleAblativeDecal.AlreadyHandled(hull.Part)) { glued.Add(hull); continue; }
                AddTarget(hull, hulls);
            }
            Mirror(hulls.Except(glued));
            // 1.13: a fin or flap on a hull that gets no shield (hidden, an engine, a vertical fin) gets one of its own
            foreach (Hull hull in glued)
            {
                Part host = ModuleAblativeDecal.ShieldHost(hull.Part);
                if (host != null && (HasShield(host) || Targets.Exists(t => t.Host == host))) continue;
                AddTarget(hull, hulls);
            }
            Mirror(glued);
            foreach (Target t in Targets)
            {
                List<Part> with = ModuleAblativeDecal.TiledWith(t.Host, t.Around ? Vector3.zero : t.Normal);
                if (with.Count == 0) { t.Tip = t.Label; continue; }
                t.Tip = t.Label + " + " + string.Join(", ", with.GroupBy(p => p.partInfo.title).Select(g => g.Count() > 1 ? g.Count() + "x " + g.Key : g.Key));
                t.With = with.Count;
            }
            Transform rt = EditorLogic.RootPart != null ? EditorLogic.RootPart.transform : null;
            if (rt != null && Targets.Count > 1)
                Targets.Sort((a, b) =>
                {
                    Vector3 pa = rt.InverseTransformPoint(a.Host.transform.position);
                    Vector3 pb = rt.InverseTransformPoint(b.Host.transform.position);
                    int fy = Mathf.Abs(pa.y - pb.y) > 0.2f ? pb.y.CompareTo(pa.y) : 0;
                    return fy != 0 ? fy : pa.x.CompareTo(pb.x);
                });
        }

        internal static bool HasFlatRoot(Part p) => PartPredictor.IsWing(p) && !p.attachRules.stack;
        private bool Upright(Part p) => HasFlatRoot(p) && Mathf.Abs(Vector3.Dot(Direction, p.transform.forward)) < .32f;

        // 1.13: a fin whose middle lies clearly below that of the hull or wing it stands on (through fins on fins)
        private bool Hangs(Hull fin, List<Hull> hulls)
        {
            Part on = fin.Part.parent;
            while (on != null && Upright(on)) on = on.parent;
            if (on == null) return false;
            Vector3 middle = hulls.Find(h => h.Part == on)?.Bounds.center ?? on.transform.position, e = fin.Bounds.extents;
            float reach = Mathf.Abs(e.x * Direction.x) + Mathf.Abs(e.y * Direction.y) + Mathf.Abs(e.z * Direction.z);
            return Vector3.Dot(fin.Bounds.center - middle, Direction) > .25f * reach;
        }

        private void AddTarget(Hull hull, List<Hull> hulls)
        {
            if (Anchor(hull, hulls, out Vector3 point, out Vector3 normal))
                Targets.Add(new Target { Host = hull.Part, Point = point, Normal = normal, Label = hull.Part.partInfo.title, Around = Upright(hull.Part) });
        }

        // 1.13: both sides alike. A mirrored part is a turned one, no exact mirror image: the lip of an upper wing layer was found on one side only
        private void Mirror(IEnumerable<Hull> hulls)
        {
            foreach (Hull hull in hulls)
            {
                Part p = hull.Part;
                if (p.symMethod != SymmetryMethod.Mirror || HasShield(p) || Targets.Exists(t => t.Host == p)) continue;
                Target twin = Targets.Find(t => p.symmetryCounterparts.Contains(t.Host));
                if (twin == null) continue;
                Vector3 across = (p.transform.position - twin.Host.transform.position).normalized;
                Vector3 point = twin.Point + across * Vector3.Dot(p.transform.position + twin.Host.transform.position - 2 * twin.Point, across);
                Vector3 normal = Vector3.Reflect(twin.Normal, across), from = twin.Around ? normal : Direction;
                foreach (Collider c in hull.Colliders)
                    if (c.Raycast(new Ray(point + from, -from), out RaycastHit h, 1.1f)) { point = h.point; break; }
                Targets.Add(new Target { Host = p, Point = point, Normal = normal, Label = twin.Label, Around = twin.Around });
            }
        }

        private static bool HasShield(Part p) => p.children.Exists(c => c != null && c.FindModuleImplementing<ModuleAblativeDecal>() != null);

        private static bool IsDecoupler(Part p) =>
            p.FindModuleImplementing<ModuleDecouple>() != null ||
            p.FindModuleImplementing<ModuleAnchoredDecoupler>() != null;

        // 1.13: stay within the orbiter/command stage so a booster stack beneath a
        // shuttle decoupler neither gets tiled nor hides the orbiter's belly.
        private static List<Part> StageParts(List<Part> ship, Part start)
        {
            if (start == null) return ship;
            var seen = new HashSet<Part>();
            var queue = new Queue<Part>();
            if (seen.Add(start)) queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Part cur = queue.Dequeue();
                if (cur.parent != null && !IsDecoupler(cur.parent) && seen.Add(cur.parent)) queue.Enqueue(cur.parent);
                foreach (Part c in cur.children)
                    if (c != null && !IsDecoupler(c) && seen.Add(c)) queue.Enqueue(c);
            }
            var result = new List<Part>(seen.Count);
            foreach (Part p in ship) if (seen.Contains(p)) result.Add(p);
            return result;
        }

        private static bool Candidate(Part p)
        {
            if (!p.attachRules.allowSrfAttach ||
                p.FindModuleImplementing<ModuleEngines>() != null || IsDecoupler(p) ||
                p.FindModuleImplementing<ModuleProceduralFairing>() != null ||
                p.FindModuleImplementing<LaunchClamp>() != null) return false;
            PartTraits t = PartPredictor.Traits(p);
            if (t.IsDocking && t.StackNodes < 2 || t.IsIntake && t.StackNodes == 0) return false;
            // 1.13: no robotics, seats, girders or beams, and glued on only what is a hull of its own: two ends, or one with something on it (a pod
            // made of a tail cone and an intake)
            if (p.FindModuleImplementing<Expansions.Serenity.BaseServo>() != null || p.FindModuleImplementing<KerbalSeat>() != null) return false;
            if (p.attachMode == AttachModes.SRF_ATTACH && !t.IsLifting && !t.IsCargoBay && t.Crew == 0 && t.StackNodes < 2 && p.attachNodes.TrueForAll(a => a.attachedPart == null)) return false;
            if (p.partInfo.category == PartCategories.Structural && !t.IsLifting && Width(p) < .7f) return false;
            return t.IsCommand || t.IsCargoBay || t.Crew > 0 || t.IsLifting || t.StackNodes >= 2 ||
                p.partInfo.category == PartCategories.FuelTank || p.partInfo.category == PartCategories.Structural ||
                t.IsAeroCategory && t.StackNodes > 0;
        }

        // the middle one of the part's own three measurements: a beam is long and thin, a panel wide (Part.prefabSize is not the real size)
        private static float Width(Part p)
        {
            var b = new Bounds();
            foreach (MeshFilter f in p.FindModelComponents<MeshFilter>())
            {
                if (f.sharedMesh == null || f.GetComponentInParent<AblativeDecalTilesMarker>() != null) continue;
                Matrix4x4 m = p.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                Bounds s = f.sharedMesh.bounds;
                for (int i = 0; i < 8; ++i)
                    b.Encapsulate(m.MultiplyPoint3x4(s.center + Vector3.Scale(s.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
            }
            Vector3 d = b.size;
            return d.x + d.y + d.z - Mathf.Max(d.x, d.y, d.z) - Mathf.Min(d.x, d.y, d.z);
        }

        private bool Anchor(Hull own, List<Hull> hulls, out Vector3 point, out Vector3 normal)
        {
            // where the part is looked at from: below, a fin below the belly from its outer side
            Vector3 flat = own.Part.transform.forward, dir = !Upright(own.Part) ? Direction : Vector3.Dot(own.Bounds.center - centre, flat) < 0 ? -flat : flat;
            Vector3 x = Vector3.Cross(dir, Mathf.Abs(Vector3.Dot(dir, Vector3.forward)) > .95f ? Vector3.up : Vector3.forward).normalized;
            Vector3 y = Vector3.Cross(x, dir);
            // 1.13: on a fin that leans more than 30 deg the shield lies flat on its lower side. Turned straight down it stood almost on edge
            // and the whole fin became a leading edge. Flatter wings keep the common direction, so their patterns line up.
            normal = dir;
            float lean = Vector3.Dot(flat, dir);
            bool leaning = HasFlatRoot(own.Part) && Mathf.Abs(lean) < .866f;
            if (leaning) normal = lean < 0 ? -flat : flat;
            Vector3 e = own.Bounds.extents;
            float Radius(Vector3 axis) => Mathf.Abs(e.x * axis.x) + Mathf.Abs(e.y * axis.y) + Mathf.Abs(e.z * axis.z);
            x *= Radius(x);
            y *= Radius(y);
            float depth = Radius(dir) + .15f;
            float best = 0;
            point = default;
            // a wing under another one shows a lip of a few cm only: a second, finer look where the first finds nothing
            for (int n = 3; n <= 12 && best <= 0; n += 9)
            for (int i = -n; i <= n; ++i)
            for (int j = -n; j <= n; ++j)
            {
                var ray = new Ray(own.Bounds.center + dir * depth + (i * x + j * y) * (.87f / n), -dir);
                float distance = depth * 2;
                RaycastHit hit = default;
                foreach (Collider c in own.Colliders)
                    if (c.Raycast(ray, out RaycastHit h, distance)) { hit = h; distance = h.distance; }
                if (hit.collider == null) continue;
                float alignment = Vector3.Dot(hit.normal, dir);
                float score = alignment - .2f * (i * i + j * j) / (n * n);
                if (leaning && Vector3.Dot(hit.normal, normal) < .8f) continue;
                if (alignment < .32f || score <= best || Hidden(own, hulls, hit.point, dir)) continue;
                best = score;
                point = hit.point;
            }
            return best > 0;
        }

        private static bool Hidden(Hull own, List<Hull> all, Vector3 point, Vector3 dir)
        {
            var ray = new Ray(point + dir * 500f, -dir);
            foreach (Hull other in all)
            {
                if (own == other || !other.Bounds.IntersectRay(ray, out float t) || t >= 499.99f) continue;
                foreach (Collider collider in other.Colliders)
                    if (collider.Raycast(ray, out _, 499.99f)) return true;
            }
            return false;
        }

        internal void Fit(Part shield)
        {
            if (Targets.Exists(t => t.Around && t.Host == shield.parent)) shield.FindModuleImplementing<ModuleAblativeDecal>().maxWrap = 180f;
        }

        // Use the editor's part prefab, attach node, child and ship lists. Unity runs
        // Part.Start on the next frame, just as for a part dragged from the catalogue.
        internal List<Part> Attach(ShipConstruct ship)
        {
            var added = new List<Part>();
            foreach (Target target in Targets)
            {
                Part parent = target.Host;
                if (!target.Include || parent == null || !ship.Contains(parent) || HasShield(parent)) continue;
                Part p = UnityEngine.Object.Instantiate(Decal.partPrefab);
                p.name = Decal.name;
                p.partInfo = Decal;
                p.gameObject.SetActive(true);
                p.persistentId = FlightGlobals.CheckPartpersistentId(p.persistentId, p, false, true);
                p.InitializeModules();
                p.flagURL = ship.missionFlag;
                p.attachMode = AttachModes.SRF_ATTACH;
                p.isAttached = true;
                p.setParent(parent);
                p.transform.SetParent(parent.transform, true);
                Vector3 up = EditorLogic.RootPart.transform.up;
                if (Mathf.Abs(Vector3.Dot(up, target.Normal)) > .98f) up = EditorLogic.RootPart.transform.forward;
                p.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(up, target.Normal), -target.Normal);
                p.transform.position = target.Point - p.transform.TransformVector(p.srfAttachNode.position);
                p.srfAttachNode.attachedPart = parent;
                p.attPos0 = p.transform.localPosition;
                p.attRotation0 = p.transform.localRotation;
                p.attRotation = Quaternion.identity;
                ship.Add(p);
                if (FlightGlobals.fetch != null) FlightGlobals.PersistentLoadedPartIds[p.persistentId] = p;
                p.onAttach(parent);
                foreach (PartModule module in p.Modules) module.enabled = true;
                Fit(p);
                added.Add(p);
            }
            foreach (Part p in added)
            {
                p.symMethod = p.parent.symMethod;
                foreach (Part q in added)
                    if (p != q && p.parent.symmetryCounterparts.Contains(q.parent)) p.symmetryCounterparts.Add(q);
            }
            return added;
        }
    }
#endif
}
