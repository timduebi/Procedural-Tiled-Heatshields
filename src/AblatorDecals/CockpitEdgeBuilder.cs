using UnityEngine;

namespace AblatorDecals
{
    // 1.12.2 cockpit edge style helpers (pure; compiled into the mod, tools/Preview and tests/SelfCheck).
    // Mk3 "Shuttle RCC": RCC strip only along the tile / white-hull line of the cover mask (REGION loops, non-cut PLANEs),
    // never on the stack cut, keep-out holes (windows/RCS/hatches) or the hull's own mesh borders.
    // Mk1/Mk2 RCC caps: unrolled about the part axis (no triplanar seams, no per-triangle wrap squeeze).
    public static class CockpitEdgeBuilder
    {
        public const float MinWidth = 0.06f, MaxWidth = 0.25f;
        public const float PanelLength = 0.80f;   // RCC panel pitch along the edge, snapped per chain (whole panels only)
        public const float RimEdge = 0.06f;       // subdivision along the strip's rounded rim lip so the bevel arch stays round

        // an open edge sample of the kept cover on the true outer mask contour (union of clip planes and regions, never on a
        // cut plane and never on an internal region seam lying inside another region of the union)
        public static bool IsRccEdge(Vector3 mid, Vector4[] cuts, Vector4[] clipPlanes, CoverRegion[] regions, float tol = 0.01f)
        {
            if (cuts != null)
                foreach (Vector4 c in cuts)
                    if (Mathf.Abs(c.x * mid.x + c.y * mid.y + c.z * mid.z + c.w) < 0.005f) return false;
            float unionDist = float.MaxValue;
            if (clipPlanes != null)
                foreach (Vector4 c in clipPlanes)
                    unionDist = Mathf.Min(unionDist, c.x * mid.x + c.y * mid.y + c.z * mid.z + c.w);
            if (regions != null)
                foreach (CoverRegion r in regions)
                    unionDist = Mathf.Min(unionDist, TileBuilder.RegionDist(r, mid, out _));
            return unionDist < float.MaxValue * 0.5f && Mathf.Abs(unionDist) <= tol;
        }

        // U repeat that fits a whole number of panels into the chain; 1.12.4: a stub chain (under a quarter panel, e.g. the 1..5 cm
        // pieces at the Mk3 nose-insert corners) keeps the plain panel, else one whole panel squeezed into 1 cm smeared its seams
        public static float SnapRepeat(float chainLength, float panel = PanelLength) =>
            chainLength < 0.25f * panel ? panel : chainLength / Mathf.Max(1f, Mathf.Round(chainLength / panel));

        public struct CapFrame { public Vector3 Axis, Center, E1, E2; public float InvMeters; }

        // angle 0 under the decal (belly); the +-pi seam lands dorsally, which every cover keeps free
        public static CapFrame MakeCapFrame(Vector3 axis, Vector3 center, Vector3 decalN, float tileMeters)
        {
            axis = axis.sqrMagnitude > 0.5f ? axis.normalized : (Mathf.Abs(decalN.y) < 0.9f ? Vector3.up : Vector3.forward);
            Vector3 belly = decalN - axis * Vector3.Dot(decalN, axis);
            if (belly.sqrMagnitude < 1e-6f) belly = Vector3.Cross(axis, Mathf.Abs(axis.x) < 0.9f ? Vector3.right : Vector3.forward);
            Vector3 e1 = belly.normalized;
            return new CapFrame { Axis = axis, Center = center, E1 = e1, E2 = Vector3.Cross(axis, e1), InvMeters = 1f / Mathf.Max(tileMeters, 1e-3f) };
        }

        public static float Theta(in CapFrame f, Vector3 p)
        {
            Vector3 d = p - f.Center;
            return Mathf.Atan2(Vector3.Dot(d, f.E2), Vector3.Dot(d, f.E1));
        }

        // faces within 45 deg of the axis (nose/rim caps): planar across the axis; else U = angle x local radius, V = axial m.
        // thetaRef = Theta(centroid) of the triangle: all three vertices unwrap to the same side (true 2*pi wrap, not +-1).
        public static Vector2 CapUv(in CapFrame f, Vector3 p, Vector3 faceN, float thetaRef)
        {
            Vector3 d = p - f.Center;
            float x = Vector3.Dot(d, f.E1), z = Vector3.Dot(d, f.E2), y = Vector3.Dot(d, f.Axis);
            if (Mathf.Abs(Vector3.Dot(faceN, f.Axis)) > 0.7071f) return new Vector2(z, x) * f.InvMeters;
            float th = thetaRef + Mathf.DeltaAngle(thetaRef * Mathf.Rad2Deg, Mathf.Atan2(z, x) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            return new Vector2(th * Mathf.Sqrt(x * x + z * z), y) * f.InvMeters;
        }
    }
}
