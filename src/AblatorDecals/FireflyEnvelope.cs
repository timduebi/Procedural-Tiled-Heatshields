using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AblatorDecals
{
    // 1.13: Firefly (reentry effects) draws every mesh of a part a second time, 5 % larger. On a shielded part that gave hard patches:
    // hull triangles poked through the tiles in places, only the first glow bin of our tiles was drawn, and the 5 % overlapped at
    // every part joint. Firefly takes meshes named atmofx_envelope instead of the part's own: they get the hull itself, lifted to
    // half the tile height. So its shock front and plasma come off one clean surface, and the tile meshes are not drawn a second time.
    // Its glow on the hull is switched off here (GlowMultiplier): under the tiles it must not show, and depth alone does not hide it.
    // Scatterer's temporal anti-aliasing shifts the camera by up to half a pixel in a cycle of 8 frames, Firefly draws without that
    // shift: at 40 m that is centimetres of depth on an inclined face, and whole wings flashed orange for single frames.
    internal static class FireflyEnvelope
    {
        private const string EnvelopeName = "atmofx_envelope";
        private static readonly int GlowMultiplier = Shader.PropertyToID("_GlowMultiplier");
        private static bool? installed;
        public static bool Installed => installed ?? (installed = AssemblyLoader.loadedAssemblies.Any(a => a.name == "Firefly")).Value;

        public static void Add(Part p, float lift, Vector3 belly)
        {
            if (!Installed || p == null || p.FindModelTransform(EnvelopeName) != null) return;
            var hull = p.FindModelComponents<MeshFilter>().Where(m => m.sharedMesh != null && m.gameObject.layer != 1 && m.GetComponent<MeshRenderer>() is MeshRenderer r && r.enabled &&
                m.GetComponentInParent<AblativeDecalTilesMarker>() == null).ToList();
            // the named mesh replaces all of the part's, so all or nothing
            if (p.FindModelComponents<SkinnedMeshRenderer>().Count > 0 || hull.Any(m => !m.sharedMesh.isReadable)) return;
            var noGlow = new MaterialPropertyBlock();
            noGlow.SetFloat(GlowMultiplier, 0);
            Physics.SyncTransforms();
            Transform ship = p.vessel != null ? p.vessel.ReferenceTransform : p.transform;
            Vector3 axis = ship.position, nose = Vector3.ProjectOnPlane(ship.up, belly).normalized, aside = Vector3.Cross(nose, belly);
            // stack ends under a neighbour of the same size, with their bevel
            var ends = p.attachNodes.Where(q => q.attachedPart != null && q.FindOpposingNode() is AttachNode o && o.size >= q.size)
                .Select(q => (at: p.transform.TransformPoint(q.position), dir: p.transform.TransformDirection(q.orientation).normalized)).ToList();
            foreach (MeshFilter m in hull)
            {
                Mesh src = m.sharedMesh;
                Vector3 s = m.transform.lossyScale;
                if (Mathf.Min(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)) < 1e-6f) continue;
                Vector3 inv = new Vector3(1 / s.x, 1 / s.y, 1 / s.z);
                List<Vector3> normals = src.normals.Select(v => Vector3.Scale(v, inv).normalized).ToList();
                if (normals.Count != src.vertexCount) continue;
                List<Vector2> uvs = src.uv.Length == src.vertexCount ? src.uv.ToList() : new List<Vector2>(new Vector2[src.vertexCount]);
                // Firefly takes a named envelope's size as metres: the scale goes into the vertices
                List<Vector3> at = src.vertices.Select(v => Vector3.Scale(v, s)).ToList();
                Quaternion turn = m.transform.rotation;
                Vector3 origin = m.transform.position;
                int[] all = src.triangles;
                var tri = new List<int>(all.Length);
                var lifts = new Dictionary<Vector3, Vector3>();
                // Firefly drops a whole triangle of the shock front when its first corner lies in the airstream shadow of another part, and a wing panel
                // has two of them: one corner beside the deeper hull left a bare rectangle in the wing. In pieces of 0.6 m only the corner itself is
                // left out. Flat undersides only: faces along the airstream give off plasma trails, one per corner whatever its size, so on the sides
                // of a hull the pieces added up to a glaring, ragged band.
                void Cut(int a, int b, int c, Vector3 area)
                {
                    float ab = (at[a] - at[b]).sqrMagnitude, bc = (at[b] - at[c]).sqrMagnitude, ca = (at[c] - at[a]).sqrMagnitude;
                    if (ab < bc || ab < ca) { if (bc >= ca) (a, b, c) = (b, c, a); else (a, b, c) = (c, a, b); }
                    if (Mathf.Max(ab, bc, ca) > 0.6f * 0.6f)
                    {
                        at.Add((at[a] + at[b]) / 2);
                        normals.Add((normals[a] + normals[b]).normalized);
                        uvs.Add((uvs[a] + uvs[b]) / 2);
                        int mid = at.Count - 1;
                        Cut(a, mid, c, area / 2);
                        Cut(mid, b, c, area / 2);
                        return;
                    }
                    float Out(int k) => Mathf.Abs(Vector3.Dot(origin + turn * at[k] - axis, aside)); // the corner furthest from the hull first
                    Lay(new[] { a, b, c }, Out(a) >= Out(b) && Out(a) >= Out(c) ? 0 : Out(b) >= Out(c) ? 1 : 2, area);
                }
                void Lay(int[] k, int first, Vector3 area)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        int v = k[(first + j) % 3];
                        tri.Add(v);
                        lifts.TryGetValue(at[v], out Vector3 sum);
                        lifts[at[v]] = sum + area;
                    }
                }
                for (int i = 0; i + 2 < all.Length; i += 3)
                {
                    Vector3 a = at[all[i]], b = at[all[i + 1]], c = at[all[i + 2]], mid = (a + b + c) / 3;
                    Vector3 area = Vector3.Cross(b - a, c - a), face = turn * (normals[all[i]] + normals[all[i + 1]] + normals[all[i + 2]]).normalized;
                    if (Vector3.Dot(turn * area, face) < 0) area = -area;
                    // Firefly draws the shock front 0.2 m up the airstream: faces against a neighbour part (stack ends, wing roots)
                    // came out of the belly there, as bright lines along every part joint.
                    // ponytail: made once per part, an end laid open by a decoupler gets no shock front of its own.
                    Vector3 w = origin + turn * mid;
                    if (ends.Any(e => Vector3.Dot(face, e.dir) > 0.3f && Mathf.Abs(Vector3.Dot(w - e.at, e.dir)) < 0.05f)) continue;
                    Vector3 side = Vector3.ProjectOnPlane(face, belly);
                    int hidden = new[] { mid, (mid + a * 2) / 3, (mid + b * 2) / 3, (mid + c * 2) / 3 }.Count(q => Covered(p, origin + turn * q, face, side));
                    // a strip under 13 cm (area = length x width) is the bevel of an edge: gone as soon as it touches the neighbour
                    bool strip = area.magnitude < 0.13f * Mathf.Max((a - b).magnitude, (b - c).magnitude, (c - a).magnitude);
                    if (hidden == 4 || hidden > 0 && strip) continue;
                    int[] k = { all[i], all[i + 1], all[i + 2] };
                    if (Vector3.Dot(face, belly) < 0.9f || k.Any(v => Vector3.Dot(turn * normals[v], face) < 0.999f))
                    {
                        Lay(k, area.magnitude < 0.5f ? 0 : FreeCorner(p, belly, nose, origin + turn * a + face * 0.03f, origin + turn * b + face * 0.03f, origin + turn * c + face * 0.03f), area);
                        continue;
                    }
                    for (int j = 0; j < 3; j++) // turned 10 degrees towards the nose: no trails from the pieces down to an angle of attack of 14 degrees either
                    {
                        at.Add(at[k[j]]);
                        normals.Add((normals[k[j]] + Quaternion.Inverse(turn) * nose * 0.176f).normalized);
                        uvs.Add(uvs[k[j]]);
                        k[j] = at.Count - 1;
                    }
                    Cut(k[0], k[1], k[2], area);
                }
                // lifted square to the faces that are left: a wall ends exactly at the part joint. Scaled up, or lifted along the
                // mesh normals, it ran over into the neighbour's and the overlap showed as a line, too.
                var mesh = new Mesh { name = EnvelopeName, indexFormat = at.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : src.indexFormat };
                mesh.vertices = at.Select(v => lifts.TryGetValue(v, out Vector3 sum) ? v + sum.normalized * lift : v).ToArray();
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.triangles = tri.ToArray(); // one submesh: Firefly draws only the first
                // layer 1: KSP's highlighting leaves it out and does not write its own property block over ours
                var go = new GameObject(EnvelopeName) { layer = 1, tag = "Drag_Hidden" };
                go.transform.SetParent(m.transform, false);
                go.transform.localScale = inv;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var draw = go.AddComponent<MeshRenderer>();
                draw.enabled = false; // only Firefly draws it
                draw.SetPropertyBlock(noGlow);
            }
        }

        // The other big faces stay whole, with the corner that lies free first. The airstream of a reentry, 15 to 60 degrees below the nose, is
        // assumed: the envelope is made before the flight.
        private static int FreeCorner(Part p, Vector3 belly, Vector3 nose, params Vector3[] corners)
        {
            int Behind(Vector3 at) => new[] { 15f, 30f, 45f, 60f }.Count(d => Physics.SphereCastAll(at, 0.1f, Quaternion.AngleAxis(d, Vector3.Cross(nose, belly)) * nose, 40f, ~0, QueryTriggerInteraction.Ignore)
                .Any(h => h.distance > 0 && Other(h.collider, p)));
            return Enumerable.Range(0, 3).OrderBy(k => Behind(corners[k])).First();
        }

        private static readonly Collider[] Near = new Collider[64];

        private static readonly RaycastHit[] Hits = new RaycastHit[64];
        private static bool Other(Collider c, Part p) => FlightGlobals.GetPartUpwardsCached(c.gameObject) is Part o && o != p && o.FindModuleImplementing<ModuleAblativeDecal>() == null;

        // the point lies inside another part, or faces one that is at most 6 cm away; a slanted edge (the round nose of a flap or
        // wing panel) also when a part lies at most 25 cm beside it, 3 cm deep in the hull, or 6 cm away on any side (a big flap
        // hangs a little lower than the wing its nose sticks in)
        private static bool Covered(Part p, Vector3 at, Vector3 face, Vector3 side)
        {
            bool edge = side.sqrMagnitude > 0.04f;
            if (edge)
                for (int k = Physics.RaycastNonAlloc(at - face * 0.03f, side.normalized, Hits, 0.25f, ~0, QueryTriggerInteraction.Ignore) - 1; k >= 0; k--)
                    if (Other(Hits[k].collider, p)) return true;
            for (int k = Physics.OverlapSphereNonAlloc(at, 0.06f, Near, ~0, QueryTriggerInteraction.Ignore) - 1; k >= 0; k--)
            {
                if (Near[k] is MeshCollider mc && !mc.convex || !Other(Near[k], p)) continue;
                Vector3 to = Near[k].ClosestPoint(at) - at;
                if (edge || to.sqrMagnitude < 1e-8f || Vector3.Dot(to.normalized, face) > 0.4f) return true;
            }
            return false;
        }

        // Firefly leaves out a whole hull triangle when its first corner lies in the shadow map of the airstream. That map has 512
        // texels for the whole vessel, so inclined surfaces shadow themselves at random. Its tolerance is a share of the camera's
        // depth range (0.3 %): a deeper range is all it needs. Firefly sets it back whenever the vessel changes.
        public static void Deepen(Vessel v)
        {
            if (!Installed || v == null) return;
            string name = "AtmoFxCamera - " + v.name;
            foreach (Camera c in Camera.allCameras)
                if (c.name == name) c.farClipPlane = Mathf.Max(c.farClipPlane, 8 * c.orthographicSize);
        }
    }
}
