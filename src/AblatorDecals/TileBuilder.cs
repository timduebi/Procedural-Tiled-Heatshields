using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AblatorDecals
{
    public enum UvMode { Atlas, Window, Across }

    public class TileSettings            // plain data, safe to copy to a worker thread
    {
        public TileShape Shape = TileShape.Hex;
        public float TileSize = 0.2f;     // lattice pitch incl. joint: hex flat-to-flat, square/brick edge length
        public float AngleDeg;            // pattern rotation about the decal normal
        public float Gap = 0.004f;        // joint width
        public float Thickness = 0.04f;
        public float Width = 2, Height = 2;   // footprint seen along the decal normal
        public float MaxWrapDeg = 120;
        public bool StraightBorder;       // false: whole tiles at the footprint border
        public float TileLoss;            // 0..0.2, fraction of tiles left out (cosmetic)
        public float SurfaceOffset = 0.003f;
        public float BevelWidth = 0.006f, BevelDepth = 0.005f;
        public float CornerBendDeg = 35, FaceBendDeg = 60, CurvatureFactor = 1;
        public UvMode UvMode = UvMode.Window;
        public int AtlasCols = 4, AtlasRows = 4;
        public bool AtlasRandomRotation;
        public float TextureScale = 2;    // m per repeat (Window/Across; 0 with Across = stretch over footprint)
        public float TextureAspect = 1;   // texture height / width
        public int MaxTiles = 60000, MaxBins = 12;
        public float BinAngleDeg = 20;
        public float ColliderPatchSize = 3; public int MaxColliders = 64; // only to be clicked, see ModuleAblativeDecal.ClickLayer; 0: none
        public int Seed;                  // per-decal salt for all random choices
        public bool Unrolled = true;      // true: Width/Height measured along the surface (like a sticker); false: seen along the decal normal
        public bool[] SeparateOwner;      // per owner id (optional): true = moving body (control surface flap); tiles never cross its border
        public Vector4[] ClipPlanes;      // optional, decal space: keep where dot(xyz, p) + w <= 0 for at least one plane (removed: where all
                                          // planes are > 0, a convex cap such as a canopy); tiles cut straight on the plane (cockpit cover)
        public Vector4[] CutPlanes;       // optional, decal space: keep only where dot(xyz, p) + w <= 0 for every plane (cockpit cover: the
                                          // stack face at the back, which MaxWrap 180 would reach); cut like ClipPlanes
        public Vector3[] Occupied;        // optional, decal space: points on tiles of older decals; new tiles must not cover them (no stacking)
        public Vector3[] KeepOut;         // optional, decal space, groups of 4: box centre, then its three half-axis vectors (orthogonal,
                                          // length = half size). No tile reaches into a box; tiles are cut straight at its faces (RCS
                                          // nozzles, hatches; DESIGN-v10 G4)
        public Dictionary<int, Vector3[]> KeepOutLoops; // 1.13, optional, by the box's number: a window's own outline (LoopBox): inside the
                                          // box only what lies in this flat, convex loop, seen along the box's third axis, is kept free
        public Vector3[][] Addons;        // 1.13, optional, decal space: triangle soup (3 points each) of every accessory sitting on the covered
                                          // hull (lamp, battery, RCS block ...); tiles are cut round it where it is lower than they are (Foot)
        public CoverRegion[] Regions;     // optional, decal space: kept like ClipPlanes (the union of both); tiles cut straight on the loop
                                          // edges (cockpit mask, DESIGN-v11 G2/G3)
        public RingLayout Rings;          // 1.13 (capsule covers), optional: the tiles are laid out for the part's round shape, see SeedRings
        public bool[] Obstacle;           // optional, per owner id: never tiled, only in the way; tiles are cut where they meet it (DESIGN-v11
                                          // overlay). Main build: the attached objects with an overlay of their own (the cover ends at
                                          // their foot); overlay build: the part they sit on
        public bool Overlay;              // overlay build (DESIGN-v11, see TileBuilder.BuildOverlay): every owner that is no obstacle is
                                          // tiled all over; Width/Height, MaxWrap and clip/cut planes are ignored
        public bool[] PassUnder;          // main build, per owner id (optional): an obstacle the cover runs on under (retracted landing gear);
                                          // under any other obstacle (inside its volume) the cover is cut at the obstacle's outline
        public bool[] WrapOwner;          // overlay, per owner id (optional): only faces within MaxWrapDeg of WrapN (the main decal's normal in
        public Vector3 WrapN;             // the object's space) are tiled, as a line on the hull like the main cover (cargo bay doors and
                                          // ramps follow the main decal's Max wrap; CutPlanes, e.g. its height cut, apply in overlays too)
        public bool[] Inward;             // overlay, per owner id (optional): faces turned towards the origin are no skin (cargo bay doors
                                          // and ramps, origin = the bay's middle: their inner side looks into the bay)
        public float FlatWrapDeg;         // 1.13: a flap's two broad faces end at this angle like the wing's or fin's (0: at MaxWrapDeg)
        public bool OwnEnds;              // 1.13: Skin of a RoundTank: nothing is stacked on its ends, they are covered too
        public bool GearSkin;             // gear triangles were visibility-tested in the retracted pose
        public bool IntakeSkin;           // preserve the open duct along the lip of a radial intake
        public bool LimitedTank;
        public Vector3 TankAxis, TankCenter; // in decal space, for the side-wall joint bed
        // 1.13: whole tanks, cones and noses with the decal on their side: the wrap limit is measured round this axis (zero: by the bare normals)
        internal Vector3 WrapAxis(Vector3 n) => Wing || Overlay || ClipPlanes != null || Regions != null || CeramicSideDeg > 0 || TankAxis.sqrMagnitude < 0.5f ||
            Math.Abs(Vector3.Dot(TankAxis.normalized, n)) > 0.7f ? Vector3.zero : TankAxis.normalized;
        public bool SmoothAxisLock;       // 1.9.1 smooth hull: the walker frame keeps its seed angle to TankAxis (no transport drift)
        public bool WingEdge;             // exposed wing bevel and a return strip on the opposite deck
        public bool Wing;                 // 1.13: whole wing, with or without RCC: its edge faces are tiled by WingEdges.cs, not by the lattice
        public bool SealHull;             // visual-only backing for complete, intact covers
        public bool FillHull;             // close gaps on continuous whole-part hulls and cockpit masks
        public bool Skin;                 // overlay (gear, intakes, fins, flaps, shielded port base): no tiles but one closed shell, the visible skin lifted by
                                          // the thickness, the tile pattern projected onto it (joints only in the texture; see RunSkin)
        public bool CeramicAxis;          // 1.9 (pods): the CeramicSideDeg rule against the part axis (TankAxis) even with a PLANE/REGION mask
        public float CeramicSideDeg;      // > 0 (cockpit covers): smooth untiled black ceramic shell on the nose tip and both sides/chines (|dot(n, decalN)| <= sin(deg))
        public Vector4[] CeramicPlanes;   // cap on the positive side, including the clipped portion of a crossing hull face
                                          // (Mk1 nose tip; whole faces, so on a lofted hull the tiles end on the next vertex ring past the plane)
        public bool CarbonBorder;         // 1.12.1: Space Shuttle RCC / Carbon-Composite border along open-air edges & steep rims
        public float CarbonBorderWidth = 0.16f; // m, width of the smooth carbon border strip (0.16 m Square RCC, 0.12 m Hex carbon)
        public float EdgeRccWidth;        // 1.12.2 (cover edgeRccWidth): handcrafted RCC strip along the cover's mask line only (Mk3 Shuttle RCC)
        public Vector3[] NeighborPos;     // optional, decal space: nearby triangles of abutting ship parts / neighboring heatshields
        public int[] NeighborTri;         // edges abutting these parts are suppressed (no RCC on internal multi-piece wing seams)
        public int[] NeighborOwner;       // optional, per neighbor triangle: which part it belongs to (InsideNeighbor needs one part all round)
        public Vector3[] StackHull;       // 1.13, optional, decal space: hull triangles (3 points each) of the next parts where they meet this one
    }

    // 1.13: the outline of an accessory on the hull where it lies lower than the tile tops, as a convex prism along the hull normal
    public class Foot
    {
        public Vector3 C; public float R; // bounding sphere
        public Vector4[] Planes;          // inside: dot(xyz, p) + w <= 0 for all; the sides first, the last two are the caps
        public bool Contains(Vector3 p)
        {
            if ((p - C).sqrMagnitude > R * R) return false;
            foreach (Vector4 q in Planes) if (q.x * p.x + q.y * p.y + q.z * p.z + q.w > 0) return false;
            return true;
        }
    }

    // 1.13: the layout of a capsule cover, decal space: rings round the axis, whole tiles on every flat side of the hull, whole rows between
    // two heights, the tiles as much smaller further up as the cone is. Every tile keeps its shape and its neighbours: no seam, no torn row.
    // Plain data.
    public class RingLayout
    {
        public Vector3 Center, Axis, Zero; // a point on the axis, the unit axis, azimuth 0
        public int Facets = 24;            // flat sides all round, an edge between two at azimuth 0
    }

    // A kept region of a cockpit cover (DESIGN-v11 G2/G3): closed loops drawn on a chart plane and reaching through the part along
    // the chart normal A x B, e.g. the dark panels of the Mk3 cockpit texture seen from above. Plain data.
    public class CoverRegion
    {
        public Vector3 O, A, B;           // chart origin and axes (unit, orthogonal)
        public Vector2[][] Loops;         // closed loops in chart coordinates (m); inside = inside an odd number of loops (holes allowed)
        public Vector4[] Domain;          // the region applies only where dot(xyz, p) + w <= 0 for all of these (one side of the part)
    }

    public class PartTiles               // tiles lying on one owner (SurfaceHit.Owner)
    {
        public int Owner;
        public Vector3[] Vertices, Normals; public Vector2[] Uvs;   // decal part local space
        public int[][] BinTriangles;      // one submesh per glow bin (tile tops, bevels, walls)
        public Vector3[] BinNormals;      // unit, area-weighted mean normal per bin
        public float[] BinAreas;
        public int[] JointTriangles, BackTriangles;
        public int[][] CarbonBinTriangles = new int[0][]; // 1.12.1: RCC carbon border submeshes (per glow bin)
        public Vector3[] CarbonBinNormals = new Vector3[0];
        public float[] CarbonBinAreas = new float[0];
        public Vector3[] TileAreaVectors; // tile normal * covered area, one per tile (thermal)
        public Vector3[] GlowNormals;     // 1.13: flight only, see GlowSheet
        public float CoveredArea;
    }

    public class TileResult
    {
        public bool OnSurface;            // false: nothing found near the origin
        public int TileCount, PartialCount; public bool HitTileLimit;
        public bool Border;               // 1.13: some RCC of its border was drawn (a tip is RCC without one too)
        public float CoveredArea;
        public PartTiles[] Parts;         // only owners that got tiles
        public TileBuilder.Box[] Colliders;   // thin boxes over tile patches, decal space
        public List<Foot> Feet = new List<Foot>(); // accessories the tiles were cut round
        public Vector3[] HullPoints;          // 1.13, pre-made covers only: spots of the hull it was made on (CoverMesh.Fits)
    }

    // One drawn tile, for tests and the preview only (Build overload with an outline list).
    public class TileOutline
    {
        public int A, B, Owner;
        public bool Partial, Virtual, Strip;
        public Vector3 Center, N, TopPoint;   // surface point under the tile, tile normal, a point of the top plane
        public Vector3[] Outline;             // outer edge (below the bevel) in the tile plane
        public Vector3[] Joint;               // joint sheet polygon, null for partial tiles
        public Vector3[] Hull;                // outline dropped onto the hull
        public float Area;
        public float MaxGap;                  // largest air gap under the tile bottom beyond SurfaceOffset where the cover ends
        public float MaxSag;                  // the same over all edges (curvature under inner tiles; neighbours hide it)
    }

    // Lays rigid flat tiles onto a surface (DESIGN.md section 2).
    // Layout: flood fill over the tile lattice; every tile reaches its neighbours by walking along the surface, so tiles
    // keep their size on curved hulls and any connected shape is filled. Walking stops at tight bends, the end of the
    // surface and Max wrap; neighbours across such an edge become "virtual" tiles clipped against it. Candidates closer
    // than 0.6 tile to an existing tile on the same side are dropped (stops endless laps around closed hulls and stacking).
    // Cells: each tile is cut from the actual positions of its neighbours (convex clipping of half-planes), so tiles stay
    // regular on planes and cylinders and get individually trimmed on doubly curved hulls with a constant joint.
    // Everything is in one coordinate space (the decal part's local space). Pure managed math, see tests/SelfCheck.
    public partial class TileBuilder
    {
        // shaders of meshes that are no hull: flares, masks, glass; 1.13: Waterfall plumes ("Waterfall/Additive (Dynamic)" ...)
        public static readonly string[] SkipShaders = { "DepthMask", "Particles", "Transparent", "Translucent", "FX", "Waterfall" };

        public struct Box
        {
            public Vector3 Center, Forward, Up, Size; // Size along (Cross(Up, Forward), Up, Forward) like Quaternion.LookRotation
            public int Owner;                         // body index (0 = main part)
            public Vector3[] Hull;                    // 1.12.3: convex prism over the patch's real tile outlines (ColliderHull.Prism),
                                                      // null = box only (pre-made covers baked before 1.12.3)
        }

        private struct Walker
        {
            public Vector3 P, N, U, F;  // position, smoothed normal, u direction, face normal under P
            public Vector3 N1, N2, N3, N4; // normals of the last steps (sliding window for the bend test)
            public float D1, D2, D3, D4;   // distance walked since each of them, 0 = unused
        }

        // edge tags: >= 0 pattern edge with neighbours, else
        // Where flood fronts meet, a tile reaches at most this far (in tile pitches) towards a foreign tile, see Cell.
        private const float SeamReach = 1.7f, SeamGrow = 1.6f;
        // Faces meeting at more than this are separate faces (a crease); below it one curved face.
        private const float CreaseDeg = 20;
        // Strip tiles: faces flat within PlanarDeg, at least MinStrip wide and narrower than 0.9 tile (fillets of small
        // facets don't qualify, tiles stay draped over them).
        private const float PlanarDeg = 8, MinStrip = 0.03f;
        // Smallest partial piece kept (fraction of a cell): slivers next to a crease would otherwise leave holes.
        private const float MinPiece = 0.004f, EmptyGrow = 1.5f, KeepOutGrow = 2.7f;
        // 1.13 crease remainders (see Remainder): at least this deep (in tile pitches) they become a cut tile of their own
        private const float CreasePiece = 0.3f;
        private const int TagShared = -7;    // only inside Remainder: its edge to the tile it belongs to
        private const int TagStrip = -5;     // strip edge along its crease: wall, starts no strip
        private const int TagStripSide = -6; // strip edge to the next strip along the crease: a normal joint
        private const int TagBorder = -1, TagForeign = -2, TagFootprint = -3, TagCut = -4;

        private struct Half
        {
            public Vector2 N;
            public float HTile, HMid, Raw; // tile edge, cell midline (clamped), unclamped midline
            public int Tag;
            public Tile Other;             // foreign tile
        }

        private class Tile
        {
            public int A, B;
            public bool Virtual, Floods, Lost, Dead, Strip;
            public bool[] StripCut;        // per outline segment: a strip lies beyond this cut
            public Vector2 SA, SB, SE, SO; // strip: crease ends, crease direction, across the face
            public Tile Parent;            // strip: the tile cut at its crease, segments K0..K1-1 of its outline
            public int K0, K1;
            public Walker W;
            public Vector3 C, N, U, V;     // lattice centre and walker frame
            public Vector3 F;              // real face normal under the walker point (smoothing leans into edges)
            public float Edge;             // expected height of the outer tile edge above C (Prefit)
            public List<Half> Halves;
            public List<Tile>[] EdgeOwners;
            public float MidArea;
            public int State;              // 0 not drawn, 1 full, 2 partial
            public Vector2[] O;            // outline, 2D in (U, V) around C
            public int[] Tags;             // tag of segment O[k] -> O[k+1]
            public Vector2[][] Seg2;       // sample points per segment (from O[k], excluding O[k+1])
            public Vector3[][] SegHull;    // their dropped hull points
            public Vector3 TileN, Hit;
            public float Htop, Area;
            public int Owner, Bin;
            public Vector3 HP, HF;         // home face: hull point and real face normal under C (crease cells, see Cell)
            public bool[] Crease;          // per pattern edge: the cell ends on a crease line (mitred past it onto the far face)
            public int Body = -1;          // owner under C; with SeparateOwner the tile never leaves it
            public int Region;             // flood it came from: 0 main, > 0 an own start on a body the main flood missed
            public bool GapCut;            // second placement: border samples hovering more than gapLimit are cut
            public float Worst;            // largest gap of the last placement at edges the gap cut may trim
            public Vector3 GapN;
            public float GapMin;           // lowest hull height (along GapN, from C) a border sample may have
            public List<SurfaceIndex.ShellTri> Shell; // nose cap: hull triangles too curved for tiles, drawn conformal (see CapShell)
            public int SplitOther = -1;    // separate body its cell reached over (gets a twin piece there, see Twins)
            public Vector2[] O0; public int[] Tags0; // the cell before placing cut it
            public bool Filler;            // 1.6 filler pseudo tile (see Fill): lower, cell pictures per piece
            public List<(int e, Vector2 n, float h)> Cross; // 1.13: edges to a neighbour beyond a crease, with the crease line (q . n <= h)
            public float Size = 1;         // 1.13: of its cell in a capsule's layout (SeedRings), the picture goes with it
            public bool Merged;            // 1.13: outline with a small crease remainder of the neighbour's cell added (not convex)
            public bool AtRim;             // 1.13: outline cut along the crease to the edge of a wing (CutAtRims)
            public bool DrawnFull => State == 1 && !Lost;
            public bool Drawn => State > 0 && !Lost;
        }

        private class Acc
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<List<int>> Bins = new List<List<int>>();
            public readonly List<Vector3> BinSum = new List<Vector3>();
            public readonly List<float> BinArea = new List<float>();
            public readonly List<int> Joint = new List<int>(), Back = new List<int>();
            public readonly List<List<int>> CarbonBins = new List<List<int>>();
            public readonly List<Vector3> CarbonBinSum = new List<Vector3>();
            public readonly List<float> CarbonBinArea = new List<float>();
            public readonly List<Vector3> AreaVecs = new List<Vector3>();
            public float Covered;
        }

        private readonly SurfaceIndex surface;
        private readonly TileSettings S;
        private readonly TilePattern pat;
        private readonly Vector3 origin, decalN, decalU, decalV;
        private readonly float vSign, step, s, eps, hashCell;
        private readonly float cosWrap, cosCorner, cosFace, cosCrease, cosPlanar, cosBound, minBendRadius, dropHeight, depthLimit, gapLimit;
        private readonly List<Tile> tiles = new List<Tile>();
        private readonly Dictionary<long, Tile> tileAt = new Dictionary<long, Tile>();
        private readonly Dictionary<long, List<Tile>> hash = new Dictionary<long, List<Tile>>();
        private readonly List<Tile> near = new List<Tile>();
        private readonly Dictionary<long, bool> stripFace = new Dictionary<long, bool>(), broadFace = new Dictionary<long, bool>(), edgeFace = new Dictionary<long, bool>();
        private readonly HashSet<int> edgeTris = new HashSet<int>(); // the hull faces left to the strips somewhere: all there is to close at the end (Fill)
        private readonly Dictionary<long, List<Vector3>> occupied = new Dictionary<long, List<Vector3>>(); // S.Occupied by hash cell
        private HashSet<Tile> empty;                    // sites that came out empty, see Regrow
        private readonly Dictionary<Tile, Tile> slivers = new Dictionary<Tile, Tile>(); // left to the tiles next to them (null: to all), see Slivers
        private HashSet<int> shellTris;                 // hull triangles under the nose cap: no tile lands there
        private HashSet<int> partialCaps;
        // 1.12.1: Space Shuttle RCC / Carbon-Composite border state
        private struct BorderSeg
        {
            public Vector3 A, B, Out, N;
            public float U0, U1;
            public int Chain;
            public bool OntoSteep;  // 1.12.3: the strip runs on over the steep RCC band here (no rounded lip down to the hull)
            public Vector3 SteepN;  // that band's face normal: junction vertices of both sides are lifted along N + SteepN (no step)
            public bool Smoothed;   // 1.12.3: moved by SmoothBorderStairs (only there the strip, tiles and joint band stop at the line)
            public float Cover;     // 1.13: area (m2) of the connected piece of the cover it borders, see OutsideBorder
        }
        private bool carbonBorderActive, edgeMode, frontU, wingReturn;
        private readonly Dictionary<int, (Vector4[] at, bool hidden)> bevelCuts = new Dictionary<int, (Vector4[], bool)>(); // transitions, state before the first
        private float carbonW, carbonGridCell;
        private readonly List<Vector3> bandEnds = new List<Vector3>(); // 1.13: where the strip stops at a wing or an intake: round, the tiles beside it are cut straight
        private bool deepHull;                          // 1.13: a whole part that is no plate (wing, fin, flap), see DeepHull
        private readonly HashSet<Tile> seams = new HashSet<Tile>(); // 1.13: tiles where two fronts of the lattice met (hull behind an intake): the triangles between them
        private Dictionary<int, float> chainRepeat;    // 1.12.2 edge mode: U repeat per chain (whole RCC panels)
        private Dictionary<int, float> chainEnd;       // 1.12.4 edge mode: U at each chain's last end (null otherwise)
        private SurfaceIndex neighborIndex, besideIndex; // 1.13 besideIndex: without what lies past a stack joint, see AbutsNeighbor
        private HashSet<int> carbonSteepTris;
        private readonly HashSet<int> knife = new HashSet<int>(); // KnifeBevels
        private List<BorderSeg> openBorderSegs;
        private Dictionary<long, List<int>> carbonSegGrid;
        private readonly HashSet<int> ownBodies = new HashSet<int>(); // bodies with their own flood: no tile crosses their border
        private int region, regionBody = -1;            // the flood running now and the body it keeps to (-1 any)
        private readonly List<int> regionBodies = new List<int> { -1 }; // body of each region
        private int BodyOf(int r) => regionBodies[r];
        private int TileBody(Tile t) => t.Region > 0 ? regionBodies[t.Region] : t.Body; // main-flood tiles: body set in FloodMissedBodies
        private bool hitLimit;
        private int startBody = -1;                     // body under the decal origin
        private int live;
        private bool[] wrapIn;                          // per hull triangle: within Max wrap (SurfaceIndex.WrapMask)
        private bool[] wrapCut;                         // 1.13: faces whose wrap limit is final, see TrimWrapSlivers
        private bool InWrap(SurfaceHit h) => wrapIn[h.Triangle];
        private Vector4[] cuts;
        private bool axisLock;                          // S.SmoothAxisLock with a usable axis, see Lock
        private float axisAngle;                        // seed frame u against the tank axis in the tangent plane
        // Unrolled footprint (measured along the hull). Cockpit cover and "whole part" pass 2 x the farthest hull point as "no
        // limit", but around a wide part (Mk3: belly, side, top) the way along the hull is longer: up to pi / 2 times that for
        // convex parts (half a perimeter <= pi / 2 x diameter), so there the footprint is stretched by pi / 2.
        private readonly float footW, footH;                         // S.CutPlanes, each turned so the start lies on its kept side (see Run)

        public static TileResult Build(SurfaceIndex surface, TileSettings s, Vector3 origin, Vector3 n, Vector3 u, Vector3 v) =>
            Build(surface, s, origin, n, u, v, null);

        public static TileResult Build(SurfaceIndex surface, TileSettings s, Vector3 origin, Vector3 n, Vector3 u, Vector3 v,
            List<TileOutline> outlines)
        {
            TileResult r = new TileBuilder(surface, s, origin, n, u, v).Run(outlines);
            if (r.OnSurface && !s.Overlay) CutOut(r, Feet(surface, s), surface);
            return r;
        }

        private TileBuilder(SurfaceIndex surface, TileSettings settings, Vector3 origin, Vector3 n, Vector3 u, Vector3 v)
        {
            this.surface = surface;
            S = settings;
            s = Math.Max(settings.TileSize, 0.01f);
            pat = new TilePattern(settings.Shape, s, settings.AngleDeg);
            this.origin = origin;
            decalN = n; decalU = u; decalV = v;
            vSign = Vector3.Dot(Vector3.Cross(u, n), v) >= 0 ? 1 : -1;
            step = Mathf.Min(s * 0.25f, 0.1f);
            eps = Math.Max(S.Gap / 4, 0.0005f);
            hashCell = SeamReach * s; // >= largest query radius, so the 27 surrounding cells suffice
            if (settings.Occupied != null)
                foreach (Vector3 q in settings.Occupied)
                {
                    HashCell(q, out int x, out int y, out int z);
                    long key = HashKey(x, y, z);
                    if (!occupied.TryGetValue(key, out List<Vector3> list)) occupied[key] = list = new List<Vector3>();
                    list.Add(q);
                }
            float foot = Cockpit ? Mathf.PI / 2 : 1;
            footW = S.Width * foot;
            footH = S.Height * foot;
            cosWrap = Mathf.Cos(S.MaxWrapDeg * Mathf.Deg2Rad);
            if (rings) surface = RingHull(surface); // 1.13
            // DESIGN-v10 G1/G2: the wrap limit is a line on the hull (face normals, creases within 20 deg of it snap), the same for
            // every pattern; tiles are cut on it like on any edge of the surface
            // DESIGN-v11: obstacles are never walked on nor landed on (tiles end at them); an overlay takes every other face
            bool[] ownerWrap = null;
            if (!S.Overlay) this.surface = surface = surface.SplitAtWrap(n, S.MaxWrapDeg, 25, 20, out wrapIn, out wrapCut, S.WrapAxis(n));
            else if (S.WrapOwner != null)
            {
                // 1.13: the doors of a round service bay end on the same line as its frame, not on the next facet edge
                // (unless the hull there is flat, well inside its largest radius: the walls of a Mk3 bay are covered whole as on the fuselages)
                float r = 0, round = 0, flat = 0;
                for (int pass = 0; pass < 2 && S.TankAxis != Vector3.zero && Math.Abs(Vector3.Dot(S.WrapN.normalized, S.TankAxis)) < 0.3f && S.MaxWrapDeg < 150; pass++)
                    for (int k = 0; k < surface.TriangleSlots; k++)
                    {
                        if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fn, out int o) || o >= S.WrapOwner.Length || !S.WrapOwner[o]) continue;
                        if (pass == 0) { r = Math.Max(r, Vector3.ProjectOnPlane(a - S.TankCenter, S.TankAxis).magnitude); continue; }
                        float d = Vector3.Dot(a - S.TankCenter, fn), area = Vector3.Cross(b - a, c - a).magnitude;
                        if (Math.Abs(Vector3.Angle(fn, S.WrapN) - S.MaxWrapDeg) > 20) continue;
                        if (d > 0.95f * r) round += area;
                        else if (d > 0.7f * r) flat += area;
                    }
                bool line = round > flat;
                ownerWrap = surface.WrapMask(S.WrapN.normalized, S.MaxWrapDeg + (line ? 30 : 0), 25, 20);
                if (S.FlatWrapDeg > 0 && S.FlatWrapDeg < S.MaxWrapDeg) FlatFaces(ownerWrap);
                if (line)
                {
                    Vector3 w = S.WrapN.normalized;
                    cuts = new[] { new Vector4(-w.x, -w.y, -w.z, Vector3.Dot(w, S.TankCenter) + r * cosWrap) };
                }
            }
            if (S.Overlay) wrapIn = new bool[surface.TriangleSlots];
            for (int k = 0; k < wrapIn.Length; k++)
                if (surface.Triangle(k, out _, out _, out _, out _, out int o))
                    wrapIn[k] = S.Overlay ? !Obstacle(o) && (ownerWrap == null || o >= S.WrapOwner.Length || !S.WrapOwner[o] || ownerWrap[k]) : wrapIn[k] && !Obstacle(o);
            // 1.9 whole part: pockets in a cut-off end face (Mk2 end recesses, docking collars) are cavities, not hull: a face within
            // 35 cm inside a stack cut that faces out along it (recessed end floor), or within 15 cm that faces out half way
            // (chamfered pocket walls) or whose normal runs into the part's own hull within 1 m (pocket walls), stays bare
            if (!S.Overlay && !HasClip && S.CeramicSideDeg <= 0 && S.CutPlanes != null && S.CutPlanes.Length > 0)
            {
                // 1.13: the cover height's plane (faces away from the decal, across the stack) is no end: the hull goes on beyond it, and
                // the rule made the upper border ragged from 85 % on. How far the hull reaches out at each end: a flat adapter's cone
                // flares out beyond that, the next part does not hide it (it stayed bare)
                // 1.13: struts and inner walls of an open adapter lie within the wrap limit too; tiled, they tore the row at its foot and
                // bent the RCC strip where they meet the hull: a face is inside when no ray of a fan gets out beside the stack
                var ends = new List<(Vector4 cp, float r)>();
                Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
                bool Inner(Vector3 q, Vector3 n0, bool fan = true)
                {
                    Vector3 a = Mathf.Abs(Vector3.Dot(decalU, n0)) < 0.9f ? Tangent(decalU, n0) : Tangent(decalV, n0), b = Vector3.Cross(n0, a);
                    bool own = !fan, glued = false; // a step behind the closed Mk3 ramp sees the ramp and the hull, the skin under a glued part only that part
                    foreach (Vector3 d in fan ? new[] { n0, n0 * 0.6428f + a * 0.766f, n0 * 0.6428f - a * 0.766f, n0 * 0.6428f + b * 0.766f, n0 * 0.6428f - b * 0.766f } : new[] { n0 })
                    {
                        float reach = float.MaxValue; // to the side of the hull's box
                        for (int i = 0; i < 3; i++)
                            if (Mathf.Abs(d[i]) > 1e-4f) reach = Math.Min(reach, ((d[i] > 0 ? hi[i] : lo[i]) - q[i]) / d[i]);
                        if (surface.Raycast(q + n0 * 0.01f, d, reach, -1.01f, out SurfaceHit hw, false))
                        {
                            if (Obstacle(hw.Owner)) glued = true; else own = true;
                            continue;
                        }
                        bool end = false;
                        foreach (var (cp, r) in ends)
                        {
                            float along = cp.x * d.x + cp.y * d.y + cp.z * d.z;
                            end |= along > 1e-3f && Out(cp, q - d * ((cp.x * q.x + cp.y * q.y + cp.z * q.z + cp.w) / along)) < r - 0.1f;
                        }
                        if (!end) return false;
                    }
                    return own || !glued;
                }
                float Out(Vector4 cp, Vector3 q) => S.TankAxis == Vector3.zero ? 0 : Vector3.ProjectOnPlane(q - S.TankCenter, new Vector3(cp.x, cp.y, cp.z)).magnitude;
                foreach (Vector4 cp in S.CutPlanes)
                {
                    var cn = new Vector3(cp.x, cp.y, cp.z);
                    if (S.TankAxis != Vector3.zero && Math.Abs(Vector3.Dot(cn, S.TankAxis)) < 0.5f && Vector3.Dot(cn, decalN) < -0.999f) continue;
                    float r = -1;
                    for (int k = 0; k < wrapIn.Length; k++)
                        if (surface.Triangle(k, out Vector3 ta, out Vector3 tb, out Vector3 tc, out _, out int o) && !Obstacle(o))
                            foreach (Vector3 q in new[] { ta, tb, tc })
                            {
                                if (Vector3.Dot(cn, q) + cp.w > -0.02f) r = Math.Max(r, Out(cp, q));
                                lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q);
                            }
                    ends.Add((cp, r < 0 ? float.MaxValue : r + 0.1f));
                }
                for (int k = 0; k < wrapIn.Length; k++)
                {
                    if (!wrapIn[k] || !surface.Triangle(k, out Vector3 ta, out Vector3 tb, out Vector3 tc, out Vector3 tn, out _)) continue;
                    Vector3 tm = (ta + tb + tc) / 3;
                    bool nearCut = false, endFace = false;
                    foreach (var (cp, r) in ends)
                    {
                        float d = cp.x * tm.x + cp.y * tm.y + cp.z * tm.z + cp.w;
                        float along = cp.x * tn.x + cp.y * tn.y + cp.z * tn.z;
                        if ((d > -0.35f && along > 0.85f || d > -0.15f && along > 0.5f) && // recessed floor, chamfered pocket walls
                            (along > 0.95f || Math.Max(Out(cp, ta), Math.Max(Out(cp, tb), Out(cp, tc))) < r)) endFace = true;
                        if (d > -0.15f) nearCut = true;
                    }
                    if (endFace) { wrapIn[k] = false; continue; }
                    if (nearCut && surface.Raycast(tm + tn * 0.01f, tn, 1.0f, -1.01f, out SurfaceHit cav, false) && !Obstacle(cav.Owner)) wrapIn[k] = false;
                    // 1.13: a big face is inside only if something stands over its corners too: a hatch cover 3 cm off the middle of the
                    // Mk3 crew cabin's belly took the whole 3.8 m long facet out of the cover
                    else if (S.TankAxis != Vector3.zero && Inner(tm, tn) && Inner(Vector3.Lerp(tm, ta, 0.7f), tn, false) && Inner(Vector3.Lerp(tm, tb, 0.7f), tn, false) && Inner(Vector3.Lerp(tm, tc, 0.7f), tn, false)) wrapIn[k] = false;
                }
                // 1.13: a ledge that looks up but lies below the wrap line, covered hull all round (the groove between the Mk1 intake and its
                // fuselage), is inside the cover: it stayed white, with patches of RCC along it
                if (S.TankAxis != Vector3.zero && !S.Skin && S.MaxWrapDeg > 75 && S.MaxWrapDeg < 150)
                {
                    long VKey(Vector3 p) => HashKey(Mathf.RoundToInt(p.x * 1000f), Mathf.RoundToInt(p.y * 1000f), Mathf.RoundToInt(p.z * 1000f));
                    float High(Vector3 p) => Vector3.Dot(p - S.TankCenter, decalN);
                    float r = 0;
                    for (int k = 0; k < wrapIn.Length; k++)
                        if (wrapIn[k] && surface.Triangle(k, out Vector3 a, out _, out _, out _, out _)) r = Math.Max(r, High(a));
                    (long, long)[] Edges(Vector3 a, Vector3 b, Vector3 c)
                    {
                        long ka = VKey(a), kb = VKey(b), kc = VKey(c);
                        return new[] { ka < kb ? (ka, kb) : (kb, ka), kb < kc ? (kb, kc) : (kc, kb), kc < ka ? (kc, ka) : (ka, kc) };
                    }
                    var ledge = new Dictionary<int, (long, long)[]>();
                    for (int k = 0; k < wrapIn.Length; k++)
                        if (!wrapIn[k] && surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fn, out int o) && !Obstacle(o) && Vector3.Dot(fn, decalN) > -0.8f &&
                            Math.Min(High(a), Math.Min(High(b), High(c))) > r * cosWrap + 0.05f && !Inner((a + b + c) / 3, fn)) ledge[k] = Edges(a, b, c);
                    var edges = new Dictionary<(long, long), List<int>>();
                    for (int k = 0; k < wrapIn.Length && ledge.Count > 0; k++)
                        if (surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out _, out int o) && !Obstacle(o))
                            foreach (var e in Edges(a, b, c))
                            {
                                if (!edges.TryGetValue(e, out var l)) edges[e] = l = new List<int>(2);
                                l.Add(k);
                            }
                    var seen = new HashSet<int>();
                    foreach (int k0 in ledge.Keys)
                    {
                        if (!seen.Add(k0)) continue;
                        var piece = new List<int> { k0 };
                        bool closed = true, touches = false;
                        for (int i = 0; i < piece.Count; i++)
                            foreach (var e in ledge[piece[i]])
                                foreach (int j in edges[e])
                                    if (ledge.ContainsKey(j)) { if (seen.Add(j)) piece.Add(j); }
                                    else if (wrapIn[j]) touches = true;
                                    else if (surface.Triangle(j, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fn, out _) && !Inner((a + b + c) / 3, fn)) closed = false;
                        if (closed && touches) foreach (int k in piece) wrapIn[k] = true;
                    }
                }
            }
            // 1.13: a cockpit cover's stack cut lies on the end face itself: that face took a few tiles and RCC of its own, stubs
            // standing 27 mm out at the back
            else if (!S.Overlay && HasClip && S.CutPlanes != null)
                for (int k = 0; k < wrapIn.Length; k++)
                    if (wrapIn[k] && surface.Triangle(k, out Vector3 ta, out Vector3 tb, out Vector3 tc, out Vector3 tn, out _))
                        foreach (Vector4 cp in S.CutPlanes)
                            if (Vector3.Dot(new Vector3(cp.x, cp.y, cp.z), tn) > 0.7f && Math.Min(PlaneDistance(cp, ta), Math.Min(PlaneDistance(cp, tb), PlaneDistance(cp, tc))) > -0.01f)
                                wrapIn[k] = false;
            if (!S.Overlay) TrimWrapSlivers();
            cosCorner = Mathf.Cos(S.CornerBendDeg * Mathf.Deg2Rad);
            cosFace = Mathf.Cos(S.FaceBendDeg * Mathf.Deg2Rad);
            cosCrease = Mathf.Cos(CreaseDeg * Mathf.Deg2Rad);
            cosPlanar = Mathf.Cos(PlanarDeg * Mathf.Deg2Rad);
            cosBound = Mathf.Cos(15 * Mathf.Deg2Rad);
            // smoothing turns a sharp corner into a bend of radius ~1.3 * SmoothRadius; stay above that
            minBendRadius = Math.Max(S.CurvatureFactor * s, 2.5f * surface.SmoothRadius);
            dropHeight = Math.Max(0.6f * s, 0.05f) + S.Thickness;
            depthLimit = 0.25f * s;
            // DESIGN-v7 Â§4: a tile bottom may hover at most this far above the hull (beyond SurfaceOffset) at the border
            gapLimit = Math.Max(0.003f, 0.05f * s);
        }

        // 1.12.3 / 1.12.4: sliver faces, protruding two-bare-edge ears, and disconnected near-wrap islands on the wrap line are
        // dropped. Lofted adapters (Mk3 to 3.75 m) have long thin triangles and alternating diagonals between broad facets; their
        // in-between normals passed the wrap test while adjacent facets did not, producing tapering spikes or disconnected beaks
        // poking into the bare white side.
        private void TrimWrapSlivers()
        {
            var edges = new Dictionary<(long, long), List<int>>();
            long VKey(Vector3 p) => HashKey(Mathf.RoundToInt(p.x * 1000f), Mathf.RoundToInt(p.y * 1000f), Mathf.RoundToInt(p.z * 1000f));
            (long, long) EKey(long p, long q) => p < q ? (p, q) : (q, p);
            for (int k = 0; k < wrapIn.Length; k++)
            {
                if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out _, out _)) continue;
                long ka = VKey(a), kb = VKey(b), kc = VKey(c);
                foreach (var e in new[] { EKey(ka, kb), EKey(kb, kc), EKey(kc, ka) })
                {
                    if (!edges.TryGetValue(e, out var l)) edges[e] = l = new List<int>(2);
                    l.Add(k);
                }
            }
            bool clipWrap = S.MaxWrapDeg < 170f;
            float cosNearWrap = Mathf.Cos(Math.Max(0f, S.MaxWrapDeg - 14f) * Mathf.Deg2Rad);
            float cosSmooth = Mathf.Cos(25f * Mathf.Deg2Rad);
            var drop = new List<int>();
            for (int pass = 0; pass < 4; pass++)
            {
                drop.Clear();
                for (int k = 0; k < wrapIn.Length; k++)
                {
                    if (!wrapIn[k] || wrapCut[k] || !surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fn, out _)) continue;
                    float longest = Mathf.Sqrt(Math.Max((b - a).sqrMagnitude, Math.Max((c - b).sqrMagnitude, (a - c).sqrMagnitude)));
                    if (longest < 1e-6f) continue;
                    float height = Vector3.Cross(b - a, c - a).magnitude / longest;
                    float dotN = Vector3.Dot(fn, decalN);
                    bool nearWrap = clipWrap && dotN < cosNearWrap;
                    bool isTinySliver = height < 0.25f * s && (nearWrap || !S.Wing); // 1.13: narrow facets round a wing's tip are its edge, not spikes
                    bool isLoftSliver = nearWrap && height < 0.65f * s && longest > 3.5f * height;
                    long ka = VKey(a), kb = VKey(b), kc = VKey(c);
                    int bareEdges = 0;
                    // 1.13: a sliver lies along the border with a long side. The 4 cm strip between belly and flank of the Mk3 crew cabin
                    // touches bare hull (the end faces) with its short sides only: it went, and left a slit with RCC along both its sides
                    // Likewise an ear pokes out over smooth hull with two sides; at the end of a flat Mk3 wall one of them is the end's edge
                    // (half the wall of the long tank went, along the diagonal of its mesh)
                    int smoothBare = 0;
                    bool longBare = false;
                    foreach (var (e, len) in new[] { (EKey(ka, kb), (b - a).magnitude), (EKey(kb, kc), (c - b).magnitude), (EKey(kc, ka), (a - c).magnitude) })
                    {
                        bool edgeBare = false, edgeSmooth = false;
                        foreach (int j in edges[e])
                        {
                            if (j == k || wrapIn[j] || !surface.Triangle(j, out _, out _, out _, out Vector3 fnj, out int oj) || Obstacle(oj)) continue;
                            edgeBare = true;
                            edgeSmooth |= Vector3.Dot(fn, fnj) >= cosSmooth;
                        }
                        if (edgeSmooth) smoothBare++;
                        if (edgeBare) { bareEdges++; longBare |= len > 0.5f * longest; }
                    }
                    if (bareEdges == 0) continue;
                    bool isSpikeEar = nearWrap && smoothBare >= 2 && (height < 1.5f * s || longest > 2.5f * height);
                    if ((isTinySliver || isLoftSliver) && longBare || isSpikeEar) drop.Add(k);
                }
                if (drop.Count == 0) break;
                foreach (int k in drop) wrapIn[k] = false;
            }
            if (!clipWrap) return;
            // Drop disconnected near-wrap islands (edge-connected wrapIn components whose every triangle sits near the wrap cutoff).
            var comp = new int[wrapIn.Length];
            for (int k = 0; k < comp.Length; k++) comp[k] = k;
            int Find(int x) { while (comp[x] != x) { comp[x] = comp[comp[x]]; x = comp[x]; } return x; }
            foreach (var list in edges.Values)
            {
                int first = -1;
                foreach (int k in list)
                {
                    if (!wrapIn[k]) continue;
                    if (first < 0) first = k;
                    else { int rf = Find(first), rk = Find(k); if (rf != rk) comp[rk] = rf; }
                }
            }
            var compMaxDot = new Dictionary<int, float>();
            for (int k = 0; k < wrapIn.Length; k++)
            {
                if (!wrapIn[k] || !surface.Triangle(k, out _, out _, out _, out Vector3 fn, out _)) continue;
                int r = Find(k);
                float d = Vector3.Dot(fn, decalN);
                compMaxDot[r] = compMaxDot.TryGetValue(r, out float cur) ? Math.Max(cur, d) : d;
            }
            for (int k = 0; k < wrapIn.Length; k++)
                if (wrapIn[k] && compMaxDot.TryGetValue(Find(k), out float md) && md < cosNearWrap) wrapIn[k] = false;
        }

        // Owner ids: with SeparateOwner, tiles never lie on two bodies of which one moves on its own (control surface flap).
        private bool Separate(int owner) => S.SeparateOwner != null && owner >= 0 && owner < S.SeparateOwner.Length && S.SeparateOwner[owner];
        private bool Obstacle(int owner) => S.Obstacle != null && owner >= 0 && owner < S.Obstacle.Length && S.Obstacle[owner];
        private bool Split(int a, int b) => a != b && a >= 0 && b >= 0 && (Separate(a) || Separate(b) || ownBodies.Contains(a) || ownBodies.Contains(b));

        private TileResult Run(List<TileOutline> outlines)
        {
            var result = new TileResult { Parts = new PartTiles[0], Colliders = new Box[0] };
            if (S.Overlay) return RunOverlay(result, outlines);
            if (!surface.Closest(origin, Mathf.Max(0.5f, s), decalN, 0f, out SurfaceHit h0) || !Inside(h0.P, 0)) return result;
            Vector3 u0 = Tangent(decalU, h0.N);
            if (u0 == Vector3.zero) return result;
            // 1.13: the decal sits on the part's own closed door: no hull there, the caller starts from the nearest one. With an RCC border
            // one scrap of tile over the door frame counted as a cover: the ring in front of the Mk3 cargo ramp stayed dark
            if (Obstacle(h0.Owner)) return result;
            result.OnSurface = true;
            // DESIGN-v10 G5: a cut plane with the decal's own spot beyond it points the wrong way (Mk2/Mk3 cargo bays are stacked
            // by inward nodes "top2"/"bottom2"; along their orientation the plane removed the whole bay): turned round
            if (S.CutPlanes != null)
            {
                cuts = (Vector4[])S.CutPlanes.Clone();
                for (int i = 0; i < cuts.Length; i++)
                    if (Vector3.Dot(new Vector3(cuts[i].x, cuts[i].y, cuts[i].z), h0.P) + cuts[i].w > 0) cuts[i] = -cuts[i];
            }
            CutAtWindowRow();
            if (S.Skin) return RunSkin(result, outlines);
            FindNoses(h0.Owner);
            FindEdges();
            PrepareCarbonBorder();
            if (rings) RingBorder(); // 1.13
            // 1.9.1: decal right on a window, hatch, or carbon border strip: start from the nearest hull
            // point outside every keep-out/carbon border instead of giving up
            // 1.13: or on the moving surface of a tail fin or canard: no flood ever ran over the fixed deck beside it
            // 1.13: or on the very tip of a nose, which has tiles of its own
            if (InKeepOut(h0.P) || OnNose(h0.P, -0.01f) || OnEdge(h0) || S.Wing && Obstacle(h0.Owner) || (carbonBorderActive && InCarbonBorder(h0.P, h0.Triangle, h0.FaceN)))
            {
                if (!Reseed(h0.Owner, out SurfaceHit hs))
                {
                    if (carbonBorderActive)
                    {
                        // Very narrow strip/tip that is 100 % carbon border: still emit the carbon border!
                        return Finish(result, outlines, null);
                    }
                    result.OnSurface = false;
                    return result;
                }
                Vector3 us = Tangent(decalU, hs.N);
                if (us == Vector3.zero) { result.OnSurface = false; return result; }
                h0 = hs; u0 = us;
            }

            startBody = h0.Owner;
            if (S.SmoothAxisLock && S.TankAxis.sqrMagnitude > 0.5f)
            {
                Vector3 a0 = AxisTangent(h0.N);
                if (a0 != Vector3.zero)
                {
                    axisAngle = Mathf.Atan2(Vector3.Dot(Vector3.Cross(a0, u0), h0.N), Vector3.Dot(a0, u0));
                    axisLock = true;
                }
            }
            List<SurfaceIndex.ShellTri> shell = CapShell();
            if (rings) { SeedRings(); return Finish(result, outlines, shell); }
            deepHull = DeepHull();
            Flood(new Walker { P = h0.P, N = h0.N, U = u0, F = h0.FaceN }, 0, 0);
            FloodMissedBodies();
            if ((S.Regions != null && S.Regions.Length > 0) || (!S.LimitedTank && !HasClip && !S.Overlay && S.TankAxis.sqrMagnitude > 0.5f)) FloodIslands(); // 1.8: whole part needs the axis (no stack caps)
            CornerCells();
            return Finish(result, outlines, shell);
        }

        // deeper than a wing (see thinPart), or at least half as deep as it is long and wide (0.625 m tanks)
        private bool DeepHull()
        {
            if (HasClip || S.Overlay || S.TankAxis == Vector3.zero) return false;
            Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
            for (int k = 0; k < surface.TriangleSlots; k++)
                if (surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out _, out int o) && o == startBody)
                    foreach (Vector3 p in new[] { a, b, c })
                    {
                        var q = new Vector3(Vector3.Dot(p, decalU), Vector3.Dot(p, decalV), Vector3.Dot(p, decalN));
                        lo = Vector3.Min(lo, q);
                        hi = Vector3.Max(hi, q);
                    }
            Vector3 d = hi - lo;
            return d.z > 0.65f || d.z > 0.5f * Math.Min(d.x, d.y);
        }

        // 1.13: the cell in the corner where two borders cross (a tank's end and the edge of the cover): the centres of all tiles beside it lie
        // past one or the other, none of them laid it (a hole of 3 x 3 cm between squares). After all floods: it must not take another one's place
        private void CornerCells()
        {
            if (!deepHull || cuts == null || hitLimit) return;
            Vector2[] cell = ClipCell(pat.Edges.Select(e => new Half { N = e.Normal, HTile = e.H, Tag = TagBorder }).ToList(), 0, out _);
            foreach (Tile t in tiles.ToArray())
                for (int k = 0; k < pat.StepVec.Length && !t.Dead && !t.Floods; k++)
                {
                    region = t.Region;
                    regionBody = BodyOf(region);
                    int na = t.A + pat.StepA[k], nb = t.B + pat.StepB[k];
                    Vector3 c = t.C + t.U * pat.StepVec[k].x + t.V * pat.StepVec[k].y;
                    if (InClip(c, 0) || !InClip(c, s) || tileAt.ContainsKey(SiteKey(na, nb, region)) || !InFoot(na, nb, c, 0) || Taken(c, t.N) || regionBody >= 0 && Enclosed(c, t.N) ||
                        !Array.Exists(cell, q => InClip(c + t.U * q.x + t.V * q.y, -0.01f) && surface.Closest(c + t.U * q.x + t.V * q.y, 0.3f * s, t.N, 0.5f, out SurfaceHit h) && InWrap(h)) ||
                        !Claim(na, nb, c, t.N)) continue;
                    AddTile(na, nb, t.W, c, true);
                }
            regionBody = -1;
        }

        // 1.13: a row of windows down the flank (one keep-out strip along the Mk1 crew cabin) with nothing covered above it is where the cover
        // ends: straight below the row over the whole part. The border ran into the row: RCC in loops or missing, two stubs beside its ends.
        // With the RCC border also below a row of single windows of one size (Mk1, Mk2, Mk3 crew cabins; not the panes of a canopy), else the
        // strip came in pieces between them. A wing over the windows ends the cover itself.
        private void CutAtWindowRow()
        {
            for (int i = 0; S.KeepOut != null && !HasClip && i + 3 < S.KeepOut.Length; i += 4)
            {
                var ax = new[] { S.KeepOut[i + 1], S.KeepOut[i + 2], S.KeepOut[i + 3] }; // depth, height (the one along the decal's normal), length
                if (!surface.Closest(S.KeepOut[i], 0.3f, Vector3.zero, -1.01f, out SurfaceHit pane, false)) continue;
                Array.Sort(ax, (x, y) => Math.Abs(Vector3.Dot(y.normalized, pane.FaceN)).CompareTo(Math.Abs(Vector3.Dot(x.normalized, pane.FaceN))));
                if (Math.Abs(Vector3.Dot(ax[2].normalized, decalN)) > Math.Abs(Vector3.Dot(ax[1].normalized, decalN))) (ax[1], ax[2]) = (ax[2], ax[1]);
                float high = ax[1].magnitude, wide = ax[2].magnitude, from = -wide, to = wide;
                if (high < 1e-3f || cuts != null && Array.Exists(cuts, p => Beyond(p, i))) continue;
                Vector3 up = ax[1] / high, along = ax[2] / wide, mid = S.KeepOut[i];
                if (Vector3.Dot(up, decalN) > 0) up = -up;
                if (S.CarbonBorder && !Obstacle(pane.Owner) && !UnderObstacle(pane.P, pane.FaceN) && !IsBall(ax[0].magnitude, high, wide))
                    for (int j = 0; j + 3 < S.KeepOut.Length; j += 4)
                    {
                        Vector3 d = S.KeepOut[j] - mid;
                        bool same = true;
                        for (int k = 1; k <= 3; k++) same &= Math.Abs(S.KeepOut[j + k].magnitude - S.KeepOut[i + k].magnitude) < 0.1f * high;
                        if (!same || Math.Abs(Vector3.Dot(d, up)) > 0.5f * high || Math.Abs(Vector3.Dot(d, Vector3.Cross(up, along))) > high) continue;
                        float at = Vector3.Dot(d, along), reach = Math.Abs(Vector3.Dot(S.KeepOut[j + 1], along)) + Math.Abs(Vector3.Dot(S.KeepOut[j + 2], along)) + Math.Abs(Vector3.Dot(S.KeepOut[j + 3], along));
                        from = Math.Min(from, at - reach);
                        to = Math.Max(to, at + reach);
                    }
                bool row = to - from > 2.01f * wide;
                mid += along * ((from + to) / 2);
                wide = (to - from) / 2;
                if (wide < 3 * high) continue;
                if (Vector3.Dot(up, decalN) > (row ? -0.4f : -0.9f) || !surface.Closest(mid + up * (high + 0.01f), 0.3f, Vector3.zero, -1.01f, out SurfaceHit h, false) ||
                    wrapIn[h.Triangle] && !OutsideCuts(h.P)) continue;
                float lo = float.MaxValue, hi = float.MinValue;
                for (int k = 0; k < wrapIn.Length; k++)
                    if (wrapIn[k] && surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out _, out _))
                        foreach (Vector3 p in new[] { a, b, c }) { lo = Math.Min(lo, Vector3.Dot(p, along)); hi = Math.Max(hi, Vector3.Dot(p, along)); }
                if (2 * wide < 0.6f * (hi - lo)) continue;
                Vector3 edge = mid - up * (high + 0.001f), deep = ax[0].normalized;
                if (surface.Closest(edge, 0.3f, Vector3.zero, -1.01f, out SurfaceHit skin, false)) edge += deep * Vector3.Dot(skin.P - edge, deep); // the frame may lie deeper or lean
                Vector3 off = (along * Vector3.Dot(decalN, along) - decalN).normalized; // level, also where the windows sit on a slope (Mk2)
                cuts = (cuts ?? new Vector4[0]).Append(new Vector4(off.x, off.y, off.z, -Vector3.Dot(off, edge))).ToArray();
            }
        }

        // nearest hull point to the decal origin on a face within Max wrap, inside the clip/cut planes and outside every keep-out;
        // the decal's own body wins over others within 2 tiles. ponytail: linear scan of all faces, runs only for a blocked seed.
        private bool Reseed(int preferOwner, out SurfaceHit hit)
        {
            hit = default;
            float best = float.MaxValue;
            Vector3 bestP = default, bestN = default;
            for (int k = 0; k < wrapIn.Length; k++)
            {
                if (!wrapIn[k] || hullEdge != null && hullEdge[k] || !surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fn, out int o)) continue;
                if (Vector3.Dot(fn, decalN) < cosWrap) continue;
                Vector3 p = SurfaceIndex.ClosestPointOnTriangle(origin, a, b, c, out _, out _, out _);
                if (InKeepOut(p) || !InClip(p, 0) || (carbonBorderActive && InCarbonBorder(p, k, fn))) p = (a + b + c) / 3; // the keep-out/border edge: one step into the face
                if (InKeepOut(p) || !InClip(p, 0) || !Inside(p, 0) || (carbonBorderActive && InCarbonBorder(p, k, fn))) continue;
                float d = (p - origin).magnitude + (o == preferOwner ? 0 : 2 * s);
                if (d < best) { best = d; bestP = p; bestN = fn; }
            }
            return best < float.MaxValue && surface.Closest(bestP, Mathf.Max(0.01f, 0.1f * s), bestN, 0.9f, out hit);
        }

        private TileResult Finish(TileResult result, List<TileOutline> outlines, List<SurfaceIndex.ShellTri> shell)
        {
            var nominal = new List<Half>();
            foreach (TilePattern.Edge e in pat.Edges) nominal.Add(new Half { N = e.Normal, HTile = e.H, Tag = TagBorder });
            Vector2[] corners = ClipCell(nominal, 0, out _);
            if (!rings && (HasClip || edgeTri != null)) PlugHoles(); // cockpits, pods, wings; on other whole parts it gained nothing (75 decals compared)
            // 1.13: and the lee side of cones and adapters, where the lattice stretches
            if (!rings && (HasClip || edgeTri != null || deepHull)) FillSeams();
            foreach (Tile t in tiles)
            {
                // 1.13: only the hull up to a cut counts: corners on the chamfer behind it leaned the last row at a tank's end over by 4 deg
                // (dark wedges beside it)
                t.Halves = new List<Half>(nominal);
                if (cuts != null) foreach (Vector4 c in cuts) PlaneHalf(t, c);
                Prefit(t, t.Halves.Count > nominal.Count ? ClipCell(t.Halves, 2, out _, hp => hp.Tag == TagFootprint ? hp.HTile - 0.005f : hp.HTile) ?? corners : corners);
            }
            foreach (Tile t in tiles) SquareToCrease(t);
            foreach (Tile t in tiles) Cell(t);
            // tiles whose walker stood on a strip face are left to the strips (neighbours grow over, Regrow), and so are
            // the virtual tiles hung off such a walker (they share its walker point)
            var offStrip = new HashSet<Vector3>();
            foreach (Tile t in tiles)
                if (!t.Virtual && edgeTri == null && OnStripFace(t)) { t.State = 0; offStrip.Add(t.W.P); }
            foreach (Tile t in tiles)
                if (t.Virtual && offStrip.Contains(t.W.P)) t.State = 0;
            foreach (Tile t in tiles)
                if (!t.Lost && t.State > 0) Place(t);
            Slivers();
            Regrow();
            CreasePieces();
            if (edgeTri != null) EdgeTiles(); else Strips();
            Twins();
            AddCap(shell);
            // Only small overlay tips (e.g. shielded docking port hood) use full Fill(). Cockpit masks without ceramic side shells
            // (e.g. mk3Cockpit_Shuttle) and non-smoothed FillHull hulls (e.g. mk2_1m_Bicoupler) run voidsOnly Fill() to close
            // colliding-front interior holes without touching border tiles or RCC strips.
            if (S.FillHull && S.TileLoss == 0 && (S.Occupied == null || S.Occupied.Length == 0))
            {
                if (S.Overlay) Fill(false);
                else if (!rings && (HasClip || !S.SmoothAxisLock) && S.CeramicSideDeg <= 0) Fill(true);
            }
            else if (S.SealHull && !S.LimitedTank && !S.FillHull && !S.Overlay && !HasClip && S.TileLoss == 0)
            {
                foreach (Tile t in tiles) if (deepHull && t.Drawn && !t.Strip && t.Tags != null && Array.IndexOf(t.Tags, TagForeign) >= 0) seams.Add(t);
                if (edgeTris.Count + bandEnds.Count + seams.Count > 0 || deepHull) Fill(true, true);
            }
            Emit(result, outlines);
            result.HitTileLimit = hitLimit;
            result.Colliders = Colliders();
            return result;
        }

        // 1.13: good hull beside the border of the cover that no cell reaches: a site behind two tiles hung over an edge (no walker gets
        // there: the corners of a cover) or lost between two fronts. It gets a tile hung off its neighbour, cut like any other. Such
        // spots stayed bare (white triangles) or, on the cockpits, were filled plain and dark.
        private void PlugHoles()
        {
            var todo = new Queue<Tile>(tiles);
            while (todo.Count > 0 && !hitLimit)
            {
                Tile t = todo.Dequeue();
                if (t.Dead) continue;
                region = t.Region;
                foreach (TilePattern.Edge edge in pat.Edges)
                {
                    if (Array.Exists(edge.Owners, k => tileAt.ContainsKey(SiteKey(t.A + pat.StepA[k], t.B + pat.StepB[k], t.Region)))) continue;
                    int step = edge.Owners[0], a = t.A + pat.StepA[step], b = t.B + pat.StepB[step];
                    Vector2 d = pat.StepVec[step], along = new Vector2(-edge.Normal.y, edge.Normal.x) * (0.3f * s);
                    Vector3 c = t.C + t.U * d.x + t.V * d.y;
                    if (!InFoot(a, b, c, S.StraightBorder ? s : 0) || !InClip(c, s) || Taken(c, t.N) || Near(c, 0.6f * s).Exists(o => Vector3.Dot(o.N, t.N) > 0.3f)) continue;
                    for (int f = -1; f <= 1; f++)
                    {
                        if (!Drop(t, edge.Normal * (edge.H + 0.2f * s) + along * f, out SurfaceHit h) || InKeepOut(h.P) || Enclosed(h.P, h.FaceN) ||
                            Near(h.P, s).Exists(o => o != t && Vector3.Dot(o.N, h.FaceN) > 0.3f && InCell(o, To2(o, h.P)))) continue;
                        Walker w = t.W;
                        w.N = t.N; w.U = t.U;
                        Tile n = AddTile(a, b, w, c, true);
                        if (n == null) break;
                        n.Body = t.Body;
                        todo.Enqueue(n);
                        break;
                    }
                }
            }
        }

        // 1.13: where two flood fronts met askew (top of the Mk3 nose) both gave way, and a spot up to a whole tile wide stayed free: it was
        // filled with torn scraps. It gets a tile of its own at its roomiest point, and the cells around share the space.
        private void FillSeams()
        {
            const float free = 0.78f;
            float Room(Vector3 p, Vector3 n)
            {
                float d = 1.5f * s;
                foreach (Tile o in Near(p, d)) if (Vector3.Dot(o.N, n) > 0.3f) d = Math.Min(d, (o.C - p).magnitude);
                return d;
            }
            // a cone stretches the lattice: a neighbour a tile and a half away leaves the space in between free as well
            bool Site(Tile t, int k) => tileAt.TryGetValue(SiteKey(t.A + pat.StepA[k], t.B + pat.StepB[k], t.Region), out Tile o) && (o.C - t.C).magnitude < 1.5f * pat.StepVec[k].magnitude;
            var spots = new List<(float room, Tile t, int step, SurfaceHit h)>();
            foreach (Tile t in tiles)
                foreach (TilePattern.Edge edge in pat.Edges)
                {
                    if (Array.Exists(edge.Owners, k => Site(t, k)) || !InFoot(t.A + pat.StepA[edge.Owners[0]], t.B + pat.StepB[edge.Owners[0]], t.C, 0)) continue;
                    float best = free * s;
                    SurfaceHit? at = null; // not "best > free * s": the game's Mono keeps the product as a double, true without a find (hundreds of tiles on one spot)
                    for (int i = 0; i < 30; i++)
                    {
                        Vector2 q = edge.Normal * (edge.H * (1.2f + 0.2f * (i / 5))) + new Vector2(-edge.Normal.y, edge.Normal.x) * (0.2f * s * (i % 5 - 2));
                        // Drop is dear and lands within depthLimit of this point: no room there, none on the hull
                        if (Room(t.C + t.U * q.x + t.V * q.y, t.N) <= best - depthLimit || !Drop(t, q, out SurfaceHit h) || !InClip(h.P, -0.3f * s) || InKeepOut(h.P) || Taken(h.P, h.FaceN) ||
                            carbonBorderActive && InCarbonBorder(h.P, h.Triangle, h.FaceN, -0.3f * s)) continue;
                        float room = Room(h.P, h.FaceN);
                        if (room > best && !Enclosed(h.P, h.FaceN)) { best = room; at = h; }
                    }
                    if (at is SurfaceHit found) spots.Add((best, t, edge.Owners[0], found));
                }
            spots.Sort((x, y) => y.room.CompareTo(x.room));
            foreach (var (_, t, k, h) in spots)
            {
                if (Site(t, k) || Room(h.P, h.FaceN) < free * s) continue;
                Walker w = t.W;
                w.P = h.P; w.F = h.FaceN; w.N = surface.Smooth(h); w.U = Tangent(t.U, w.N);
                if (w.U == Vector3.zero) continue;
                region = t.Region;
                if (tileAt.ContainsKey(SiteKey(t.A + pat.StepA[k], t.B + pat.StepB[k], region)))
                {
                    region = regionBodies.Count;
                    regionBodies.Add(h.Owner);
                }
                Tile n = AddTile(t.A + pat.StepA[k], t.B + pat.StepB[k], w, h.P, true);
                if (n == null) return;
                n.Body = h.Owner;
            }
        }

        private bool InCell(Tile t, Vector2 q) => Array.TrueForAll(pat.Edges, e => Vector2.Dot(q, e.Normal) <= e.H * 1.02f);

        private Vector3 V(Walker w) => Vector3.Cross(w.U, w.N) * vSign;

        private bool Inside(Vector3 p, float margin)
        {
            Vector3 d = p - origin;
            return Math.Abs(Vector3.Dot(d, decalU)) <= S.Width / 2 + margin + 1e-4f &&
                   Math.Abs(Vector3.Dot(d, decalV)) <= S.Height / 2 + margin + 1e-4f;
        }

        // Footprint test of a tile centre: Unrolled measures along the surface by the lattice position (x along u, y along
        // v, the flood's unrolled coordinates), else the 3D point seen along the decal normal.
        private bool InFoot(Vector2 lattice, Vector3 c, float margin) =>
            S.Unrolled
                ? Math.Abs(lattice.x) <= footW / 2 + margin + 1e-4f && Math.Abs(lattice.y) <= footH / 2 + margin + 1e-4f
                : Inside(c, margin);

        private bool InFoot(int a, int b, Vector3 c, float margin) => InFoot(pat.Position(a, b), c, margin);

        private bool HasClip => S.ClipPlanes != null && S.ClipPlanes.Length > 0 || S.Regions != null && S.Regions.Length > 0;

        // Cover regions on a coarse chart grid (cell = 2.5 tiles): per cell the loop edges within one cell of it and whether its centre
        // lies inside. A query looks only at its cell's edges: distances beyond a cell are clamped (only signs and near distances
        // matter), inside = the centre's flag flipped by every edge crossing the way from the centre. Mk3 mask: 5 s -> well under 1 s.
        private class RegionGrid
        {
            public float X0, Y0, Cell;
            public int W, H;
            public List<(Vector2 a, Vector2 b)>[] Edges;
            public bool[] Inside;
        }
        private readonly Dictionary<CoverRegion, RegionGrid> regionGrids = new Dictionary<CoverRegion, RegionGrid>();

        private RegionGrid GridOf(CoverRegion r)
        {
            if (regionGrids.TryGetValue(r, out RegionGrid g)) return g;
            float cell = Math.Max(2.5f * s, 0.05f), x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (Vector2[] loop in r.Loops) foreach (Vector2 p in loop) { x0 = Math.Min(x0, p.x); y0 = Math.Min(y0, p.y); x1 = Math.Max(x1, p.x); y1 = Math.Max(y1, p.y); }
            x0 -= 2 * cell; y0 -= 2 * cell;
            g = new RegionGrid { X0 = x0, Y0 = y0, Cell = cell, W = (int)((x1 - x0) / cell) + 3, H = (int)((y1 - y0) / cell) + 3 };
            g.Edges = new List<(Vector2, Vector2)>[g.W * g.H];
            g.Inside = new bool[g.W * g.H];
            for (int i = 0; i < g.Edges.Length; i++) g.Edges[i] = new List<(Vector2, Vector2)>();
            foreach (Vector2[] loop in r.Loops)
                for (int i = 0, j = loop.Length - 1; i < loop.Length; j = i++)
                {
                    Vector2 a = loop[j], b = loop[i];
                    int cx0 = Math.Max(0, (int)((Math.Min(a.x, b.x) - x0) / cell) - 1), cx1 = Math.Min(g.W - 1, (int)((Math.Max(a.x, b.x) - x0) / cell) + 1);
                    int cy0 = Math.Max(0, (int)((Math.Min(a.y, b.y) - y0) / cell) - 1), cy1 = Math.Min(g.H - 1, (int)((Math.Max(a.y, b.y) - y0) / cell) + 1);
                    for (int cx = cx0; cx <= cx1; cx++) for (int cy = cy0; cy <= cy1; cy++) g.Edges[cy * g.W + cx].Add((a, b));
                }
            for (int cx = 0; cx < g.W; cx++)
                for (int cy = 0; cy < g.H; cy++)
                {
                    var c = new Vector2(x0 + (cx + 0.5f) * cell, y0 + (cy + 0.5f) * cell);
                    bool inside = false;
                    foreach (Vector2[] loop in r.Loops)
                        for (int i = 0, j = loop.Length - 1; i < loop.Length; j = i++)
                            if ((loop[j].y > c.y) != (loop[i].y > c.y) && c.x < loop[j].x + (c.y - loop[j].y) * (loop[i].x - loop[j].x) / (loop[i].y - loop[j].y)) inside = !inside;
                    g.Inside[cy * g.W + cx] = inside;
                }
            regionGrids[r] = g;
            return g;
        }

        // RegionDist on the grid (distances clamped at one grid cell)
        private float RegionDistFast(CoverRegion r, Vector3 p, out Vector4 plane)
        {
            plane = default;
            float dom = float.MinValue;
            if (r.Domain != null)
                foreach (Vector4 c in r.Domain)
                {
                    float dc = c.x * p.x + c.y * p.y + c.z * p.z + c.w;
                    if (dc > dom) { dom = dc; plane = c; }
                }
            RegionGrid g = GridOf(r);
            Vector3 rel = p - r.O;
            var q = new Vector2(Vector3.Dot(rel, r.A), Vector3.Dot(rel, r.B));
            int cx = (int)Math.Floor((q.x - g.X0) / g.Cell), cy = (int)Math.Floor((q.y - g.Y0) / g.Cell);
            if (cx < 0 || cy < 0 || cx >= g.W || cy >= g.H) return Math.Max(dom, g.Cell); // far outside the loops
            var centre = new Vector2(g.X0 + (cx + 0.5f) * g.Cell, g.Y0 + (cy + 0.5f) * g.Cell);
            bool inside = g.Inside[cy * g.W + cx];
            float best = g.Cell * g.Cell;
            Vector2 e0 = default, e1 = default;
            bool found = false;
            foreach (var (a, b) in g.Edges[cy * g.W + cx])
            {
                if (SegmentsCross(centre, q, a, b)) inside = !inside;
                Vector2 ab = b - a;
                float t = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude) : 0;
                float d2 = (a + ab * t - q).sqrMagnitude;
                if (d2 < best) { best = d2; e0 = a; e1 = b; found = true; }
            }
            float sd = (inside ? -1 : 1) * Mathf.Sqrt(best);
            if (dom > 0 && dom > sd) return dom;
            if (!found) { plane = default; return sd; } // no edge near: the plane is never used for a cut this far in or out
            Vector3 n3 = Vector3.Cross(r.A, r.B), p0 = r.O + r.A * e0.x + r.B * e0.y;
            Vector3 en = Vector3.Cross(r.A * (e1.x - e0.x) + r.B * (e1.y - e0.y), n3);
            if (en.sqrMagnitude < 1e-12f) en = r.A * (q.x - e0.x) + r.B * (q.y - e0.y);
            en.Normalize();
            if (inside == Vector3.Dot(en, p - p0) > 0) en = -en;
            plane = new Vector4(en.x, en.y, en.z, -Vector3.Dot(en, p0));
            return sd;
        }

        private static bool SegmentsCross(Vector2 p, Vector2 q, Vector2 a, Vector2 b)
        {
            float Cross(Vector2 o, Vector2 u, Vector2 v) => (u.x - o.x) * (v.y - o.y) - (u.y - o.y) * (v.x - o.x);
            float d1 = Cross(a, b, p), d2 = Cross(a, b, q), d3 = Cross(p, q, a), d4 = Cross(p, q, b);
            return (d1 > 0) != (d2 > 0) && (d3 > 0) != (d4 > 0);
        }

        // Signed distance of p beyond the clip planes and regions: < 0 kept. The kept side is the union of the planes' sides and the
        // regions.
        private float ClipDist(Vector3 p)
        {
            float d = float.MinValue;
            if (HasClip)
            {
                d = float.MaxValue;
                if (S.ClipPlanes != null) foreach (Vector4 c in S.ClipPlanes) d = Math.Min(d, c.x * p.x + c.y * p.y + c.z * p.z + c.w);
                if (S.Regions != null) foreach (CoverRegion r in S.Regions) d = Math.Min(d, RegionDistFast(r, p, out _));
            }
            if (cuts != null)
                foreach (Vector4 c in cuts) d = Math.Max(d, c.x * p.x + c.y * p.y + c.z * p.z + c.w);
            return d;
        }

        private bool InClip(Vector3 p, float margin) => ClipDist(p) <= margin + 1e-4f;

        // Signed distance (chart plane) of p to a cover region: < 0 inside. plane: the cut there, the line of the nearest loop edge
        // extruded along the chart normal (kept side: the region's), or the domain plane p lies beyond.
        public static float RegionDist(CoverRegion r, Vector3 p, out Vector4 plane)
        {
            plane = default;
            float dom = float.MinValue;
            if (r.Domain != null)
                foreach (Vector4 c in r.Domain)
                {
                    float dc = c.x * p.x + c.y * p.y + c.z * p.z + c.w;
                    if (dc > dom) { dom = dc; plane = c; }
                }
            Vector3 rel = p - r.O;
            var q = new Vector2(Vector3.Dot(rel, r.A), Vector3.Dot(rel, r.B));
            bool inside = false;
            float best = float.MaxValue;
            Vector2 e0 = default, e1 = default;
            foreach (Vector2[] loop in r.Loops)
                for (int i = 0, j = loop.Length - 1; i < loop.Length; j = i++)
                {
                    Vector2 a = loop[j], b = loop[i];
                    if ((a.y > q.y) != (b.y > q.y) && q.x < a.x + (q.y - a.y) * (b.x - a.x) / (b.y - a.y)) inside = !inside;
                    Vector2 ab = b - a;
                    float t = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude) : 0;
                    float dist = (a + ab * t - q).sqrMagnitude;
                    if (dist < best) { best = dist; e0 = a; e1 = b; }
                }
            float sd = (inside ? -1 : 1) * Mathf.Sqrt(best);
            if (dom > 0 && dom > sd) return dom;
            Vector3 n3 = Vector3.Cross(r.A, r.B), p0 = r.O + r.A * e0.x + r.B * e0.y;
            Vector3 en = Vector3.Cross(r.A * (e1.x - e0.x) + r.B * (e1.y - e0.y), n3);
            if (en.sqrMagnitude < 1e-12f) en = r.A * (q.x - e0.x) + r.B * (q.y - e0.y); // degenerate edge: away from its point
            en.Normalize();
            float side = Vector3.Dot(en, p - p0);
            if (inside == side > 0) en = -en; // kept side: the region's
            plane = new Vector4(en.x, en.y, en.z, -Vector3.Dot(en, p0));
            return sd;
        }

        private static Vector3 Tangent(Vector3 dir, Vector3 n)
        {
            Vector3 t = dir - n * Vector3.Dot(dir, n);
            return t.sqrMagnitude < 1e-8f ? Vector3.zero : t.normalized;
        }

        private static long LatticeKey(int a, int b) => ((long)a << 32) ^ (uint)b;

        // lattice site of one flood (regions never see each other's sites as neighbours)
        private static long SiteKey(int a, int b, int r) => LatticeKey(a + r * 4000000, b);

        private static long HashKey(int x, int y, int z) =>
            ((long)(x & 0x1FFFFF) << 42) | ((long)(y & 0x1FFFFF) << 21) | (uint)(z & 0x1FFFFF);

        private static int Hash(int a, int b, int salt)
        {
            unchecked
            {
                int h = a * 73856093 ^ b * 19349663 ^ salt * 83492791;
                h ^= h >> 13;
                h *= 1274126177;
                return (int)((uint)(h ^ (h >> 16)) & 0x7FFFFFFF);
            }
        }

        // ---------- layout ----------

        private void Flood(Walker start, int a0, int b0)
        {
            var visited = new HashSet<long> { LatticeKey(a0, b0) };
            var queue = new Queue<Tile>();
            start.U = Lock(start.U, start.N);
            Tile first = AddTile(a0, b0, start, start.P, false);
            if (first == null) return;
            if (first.Floods) queue.Enqueue(first);
            float margin = S.StraightBorder ? s : 0; // straight cut: lay one more ring, the footprint trims it
            while (queue.Count > 0 && !hitLimit)
            {
                Tile t = queue.Dequeue();
                if (t.Dead) continue;
                for (int k = 0; k < pat.StepVec.Length && !hitLimit && !t.Dead; k++)
                {
                    int na = t.A + pat.StepA[k], nb = t.B + pat.StepB[k];
                    long key = LatticeKey(na, nb);
                    // cockpit cover: a site left with a virtual tile hanging over a crease (or none) is taken over when a
                    // tile on the far face walks there (fronts meeting at the Mk2 chine left zigzag holes)
                    Tile old = null;
                    bool retry = visited.Contains(key);
                    if (retry && (!Cockpit || (tileAt.TryGetValue(SiteKey(na, nb, region), out old) ? !old.Virtual || old.Floods || old.Dead : claimDot == 0))) continue; // empty sites: cockpit only
                    Walker next = t.W;
                    Vector2 d = pat.StepVec[k];
                    float dist = d.magnitude;
                    if (Walk(ref next, d / dist, dist, out float got))
                    {
                        if (retry)
                        {
                            // only on the body the walk started on (on wings and winglets a retry over a body border hovered)
                            if (!InFoot(na, nb, next.P, margin) || !InClip(next.P, s) || Taken(next.P, next.N) || OwnerAt(next) != OwnerAt(t.W) || old != null && Vector3.Dot(old.N, next.N) <= 0) continue;
                            if (old != null) Remove(old);
                            if (!Claim(na, nb, next.P, next.N)) { if (old != null) Revive(old); continue; }
                            Tile r = AddTile(na, nb, next, next.P, false);
                            if (r != null && r.Floods) queue.Enqueue(r);
                            continue;
                        }
                        visited.Add(key);
                        if (!InFoot(na, nb, next.P, margin) || !InClip(next.P, s) || Taken(next.P, next.N) || regionBody >= 0 && Enclosed(next.P, next.N) ||
                            !Claim(na, nb, next.P, next.N)) continue;
                        Tile n = AddTile(na, nb, next, next.P, false);
                        if (n != null && n.Floods) queue.Enqueue(n);
                        continue;
                    }
                    if (retry) continue;
                    // Surface ends between the two centres: virtual tile, clipped against the edge later. It is the
                    // parent's lattice step straight on in the parent's tangent plane: the last good walker point
                    // already leans into the edge (smoothed normal, bevels), a frame from there drapes the tile over it.
                    Walker pw = t.W;
                    Vector3 fu = Tangent(pw.U, pw.F);
                    if (fu != Vector3.zero && Vector3.Dot(pw.F, pw.N) > 0.7f) { pw.N = pw.F; pw.U = fu; }
                    Vector3 c = pw.P + pw.U * d.x + V(pw) * d.y;
                    if (!InFoot(na, nb, c, margin) || !InClip(c, s) || Taken(c, pw.N) || regionBody >= 0 && Enclosed(c, pw.N)) continue;
                    visited.Add(key);
                    bool snapped = Snap(ref pw, ref c, c - pw.P, got);
                    if (!Claim(na, nb, c, pw.N)) continue;
                    Tile vt = AddTile(na, nb, pw, c, true);
                    // snapped onto the broad face beyond a crease (within Max wrap): the cover goes on over that face
                    // (Unrolled: a decal on a Mk3 belly runs over its edge up the side)
                    if (vt != null && snapped && InFoot(na, nb, c, 0) && InClip(c, 0)) { vt.Floods = true; queue.Enqueue(vt); }
                }
            }
            tiles.RemoveAll(x => x.Dead);
        }

        // 1.13 capsules: with a pattern angle the cover is flooded like any other (turned rings would not close)
        private bool rings => S.Rings != null && S.AngleDeg == 0 && !S.Overlay;

        private List<Vector2> profile; // RingHull: height over the layout's centre, distance of the wall from the axis 
        private bool ringRound;        // RingHull: the wall was made round, else it keeps the hull's flat sides
        private float ringBulge;       // RingHull: how far the edges of the hull stand out of it
        private int perSide;           // RingHull: tiles on each flat side, in every ring
        private SurfaceIndex bareHull; // RingHull: the model's own hull

        // 1.13: the outer wall of a capsule alone, rebuilt from the hull's own outline between the heights of its vertices. The model's
        // thruster wells, handles, seams, inner walls and bulkheads tore the rows and got tiles and RCC of their own. A many-sided wall is
        // made round just over its flat sides: tiles across an edge of the hull stood proud of the others; its edges end up in the tiles.
        private SurfaceIndex RingHull(SurfaceIndex hull)
        {
            RingLayout g = S.Rings;
            bareHull = hull;
            var pos = new List<Vector3>();
            var tri = new List<int>();
            var owner = new List<int>();
            void Add(Vector3 a, Vector3 b, Vector3 c, int o)
            {
                tri.Add(pos.Count); tri.Add(pos.Count + 1); tri.Add(pos.Count + 2);
                pos.Add(a); pos.Add(b); pos.Add(c);
                owner.Add(o);
            }
            var heights = new SortedSet<int>(); // half mm
            float far = 0;
            int body = 0;
            for (int k = 0; k < hull.TriangleSlots; k++)
            {
                if (!hull.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out _, out int o)) continue;
                if (Obstacle(o)) { Add(a, b, c, o); continue; }
                body = o;
                foreach (Vector3 q in new[] { a, b, c })
                {
                    int h = Mathf.RoundToInt(Vector3.Dot(q - g.Center, g.Axis) * 2000);
                    heights.Add(h - 1); heights.Add(h + 1);
                    far = Math.Max(far, Vector3.ProjectOnPlane(q - g.Center, g.Axis).magnitude);
                }
            }
            Vector3 zero = Tangent(g.Zero, g.Axis), right = Vector3.Cross(g.Axis, zero);
            int sides = g.Facets;
            Vector3 Dir(float side) => zero * Mathf.Cos(side * 2 * Mathf.PI / sides) + right * Mathf.Sin(side * 2 * Mathf.PI / sides);
            void Wall(int rows, Func<int, int, Vector3> at)
            {
                for (int i = 0; i < rows; i++)
                    for (int f = 0; f < sides; f++)
                    {
                        Vector3 a = at(i, f), b = at(i + 1, f), c = at(i + 1, f + 1), d = at(i, f + 1);
                        if (Vector3.Dot(Vector3.Cross(c - a, d - b), a + c - 2 * g.Center) < 0) (b, d) = (d, b);
                        Add(a, b, c, body); Add(a, c, d, body);
                    }
            }
            float edge = 1 / Mathf.Cos(Mathf.PI / sides); // the hull's edges stand this much further out than its flat sides

            // median over all sides: a window, a hatch or a handle on some of them does not count
            var line = new List<Vector2>();
            var hits = new List<float>(g.Facets);
            foreach (int h in heights)
            {
                hits.Clear();
                for (int f = 0; f < g.Facets; f++)
                {
                    Vector3 d = Dir(f + 0.5f);
                    if (hull.Raycast(g.Center + g.Axis * (h / 2000f) + d * (far + 0.1f), -d, far + 0.1f, -1.01f, out SurfaceHit hit, false) && !Obstacle(hit.Owner)) hits.Add(Vector3.Dot(hit.P - g.Center, d));
                }
                if (2 * hits.Count <= g.Facets) continue;
                hits.Sort();
                line.Add(new Vector2(h / 2000f, hits[hits.Count / 2]));
            }
            // straight stretches become one row of faces
            profile = new List<Vector2>();
            for (int i = 0; i < line.Count;)
            {
                profile.Add(line[i]);
                int next = i + 1;
                for (int j = i + 2; j < line.Count; j++)
                {
                    bool straight = true;
                    for (int k = i + 1; k < j && straight; k++)
                        straight = Math.Abs(Mathf.Lerp(line[i].y, line[j].y, Mathf.InverseLerp(line[i].x, line[j].x, line[k].x)) - line[k].y) < 0.0015f;
                    if (!straight) break;
                    next = j;
                }
                i = next;
            }
            if (profile.Count < 2) return hull;
            float widest = 0;
            foreach (Vector2 p in profile) widest = Math.Max(widest, p.y);
            ringRound = widest * (edge - 1) < 0.015f;
            perSide = Math.Max(1, Mathf.RoundToInt(2 * Mathf.Tan(Mathf.PI / sides) * widest / s));
            float turned = 0;
            if (ringRound)
            {
                sides *= 2 * perSide; // two faces to a tile, one of them under its middle (in every row): all tiles of a ring lie alike
                turned = 0.5f;
                // 3 mm over the flat sides, more only where the hull's edges would look out of thin tiles
                float over = widest * (edge - 1), up = Math.Max(0.003f, over - Math.Max(0, S.Thickness - 0.012f));
                ringBulge = over - up;
                edge = 1;
                for (int i = 0; i < profile.Count; i++) profile[i] += new Vector2(0, up);
            }
            // low rows of faces: every line of the border cuts each face it meets right across
            for (int i = profile.Count - 1; i > 0; i--)
            {
                Vector2 to = profile[i], from = profile[i - 1];
                int parts = Mathf.CeilToInt((to - from).magnitude / 0.12f);
                for (int j = parts - 1; j > 0; j--) profile.Insert(i, Vector2.Lerp(from, to, (float)j / parts));
            }
            Wall(profile.Count - 1, (i, f) => g.Center + g.Axis * profile[i].x + Dir(f - turned) * (profile[i].y * edge));
            return Index();
            SurfaceIndex Index() => new SurfaceIndex(pos.ToArray(), tri.ToArray(), g.Center, 2 * far + 1, Mathf.Max(s * 0.5f, 0.05f), hull.SmoothRadius, owner.ToArray());
        }

        // 1.13: the lattice of a capsule cover (RingLayout). It is conformal, so a tile's cell, cut half way to its neighbours, is the pattern's
        // own shape, only smaller. The sites are dropped onto the hull; everything after that is the same as for flooded tiles.
        private void SeedRings()
        {
            RingLayout g = S.Rings;
            // the lattice's x direction; its y is up the cone
            Vector3 zero = Tangent(g.Zero, g.Axis), right = Vector3.Cross(zero, g.Axis) * vSign;
            void Site(int a, int b, Vector3 p, Vector3 n, Vector3 u, float size)
            {
                if (!InClip(p, 1.2f * s) || hitLimit) return;
                bool on = surface.Closest(p, 0.05f, n, 0.5f, out SurfaceHit h) && InWrap(h);
                var w = on && ringRound ? new Walker { P = h.P, N = h.N, F = h.FaceN } : new Walker { P = on ? h.P : p, N = n, F = n };
                w.U = Tangent(u, w.N);
                if (AddTile(a, b, w, w.P, !on) is Tile t) t.Size = size;
            }
            if (profile == null || profile.Count < 2) return;
            const float dy = 0.005f;
            // whole rows fit between the lower and upper end of the cover (of each of its fields above one another) in its middle or, with a hatch
            // left free there, beside it; the tiles' points there are cut off (or lie below the strip)
            var fields = new List<Vector2>();
            Vector3 mid = Tangent(decalN, g.Axis);
            float span = 0;
            for (float turn = 0; turn < 1.5f; turn += 0.25f)
            {
                Vector3 to = mid * Mathf.Cos(turn) + Vector3.Cross(g.Axis, mid) * Mathf.Sin(turn);
                var found = new List<Vector2>();
                for (int k = 0; k + 1 < profile.Count; k++)
                    for (float y = profile[k].x; y < profile[k + 1].x; y += 0.003f)
                    {
                        Vector3 p = g.Center + g.Axis * y + to * Mathf.Lerp(profile[k].y, profile[k + 1].y, Mathf.InverseLerp(profile[k].x, profile[k + 1].x, y));
                        if (OutsideCuts(p) || PastRim(p) > 0) continue;
                        int last = found.Count - 1;
                        if (last < 0 || y > found[last].y + 0.01f) found.Add(new Vector2(y, y));
                        else found[last] = new Vector2(found[last].x, y);
                    }
                float sum = found.Sum(f => f.y - f.x);
                if (sum < span + 0.004f) continue;
                span = sum;
                fields = found;
            }
            if (fields.Count == 0) return;
            float y0 = profile[0].x - 2 * s, facet = 2 * Mathf.PI / g.Facets, flat = 2 * Mathf.Tan(facet / 2); // width of a flat side, in radii
            int count = Mathf.CeilToInt((profile[profile.Count - 1].x + 2 * s - y0) / dy);
            Vector3 Dir(float az) => zero * Mathf.Cos(az) + right * Mathf.Sin(az);
            var radius = new float[count + 1];
            var turnAt = new float[count + 1]; // way up the hull, in radii: rings of equal steps here are as high as they are wide
            for (int i = 0, k = 0; i <= count; i++)
            {
                float y = y0 + i * dy;
                while (k < profile.Count - 2 && y > profile[k + 1].x) k++;
                radius[i] = Mathf.Lerp(profile[k].y, profile[k + 1].y, Mathf.InverseLerp(profile[k].x, profile[k + 1].x, y));
                if (i > 0) turnAt[i] = turnAt[i - 1] + Mathf.Sqrt(dy * dy + (radius[i] - radius[i - 1]) * (radius[i] - radius[i - 1])) * 2 / (radius[i] + radius[i - 1]);
            }
            float At(float y) => turnAt[Mathf.Clamp(Mathf.RoundToInt((y - y0) / dy), 0, count)];
            int per = perSide, round = g.Facets * per;
            float points = S.Shape == TileShape.Hex ? 0.289f * s : 0;
            for (int field = 0; field < fields.Count; field++)
            {
                float lo = At(fields[field].x - points), hi = At(fields[field].y + points);
                int rows = Math.Max(1, Mathf.RoundToInt((hi - lo) / (flat / per * pat.E2.y / s)));
                int more = points > 0 ? 1 : 0; // squares end with the last whole row: of one beyond it a loose piece stayed on the chamfer (lander can)
                for (int b = -more, i = 0; b < rows + more; b++)
                {
                    float t = lo + (hi - lo) * (b + 0.5f) / rows;
                    while (i < count && turnAt[i] < t) i++;
                    if (i == 0 || i >= count) continue;
                    float dr = radius[i] - radius[i - 1];
                    float shift = b * pat.E2.x / s + 0.5f, size = flat / per * radius[i] / s;
                    Vector3 at = g.Center + g.Axis * (y0 + i * dy);
                    if (ringRound)
                    {
                        region = -field; // not a flood of its own (> 0), but the fields' tiles are no neighbours
                        for (int a = -round / 2 - Mathf.FloorToInt(shift), end = a + round; a < end; a++)
                        {
                            Vector3 d = Dir((a + shift) / per * facet), n = (d * dy - g.Axis * dr).normalized;
                            Site(a, b, at + d * radius[i], n, Vector3.Cross(n, g.Axis) * vSign, size);
                        }
                        continue;
                    }
                    // each flat side by itself, its tiles evenly spaced on it: one whose middle lies on the edge gets a half on either side
                    for (int f = 0; f < g.Facets; f++)
                    {
                        region = -field * g.Facets - f;
                        Vector3 d = Dir((f + 0.5f) * facet), n = (d * dy - g.Axis * dr).normalized, along = Vector3.Cross(g.Axis, d);
                        if (Vector3.Dot(along, Dir((f + 1) * facet)) < 0) along = -along;
                        for (int a = Mathf.CeilToInt(f * per - shift - 0.01f); a + shift < (f + 1) * per + 0.01f; a++)
                            Site(a, b, at + (d + along * (((a + shift) / per - f - 0.5f) * flat)) * radius[i], n, Vector3.Cross(n, g.Axis) * vSign, size);
                    }
                }
            }
            region = 0;
        }

        // 1.13 capsules: the border of the cover as lines on the wall. Point: on the border; In: along the wall away from it, onto the cover;
        // Miter: how much further the strip's inner edge lies at a corner; Corner: the strip has a mitre joint here; Joint: that joint, a point for
        // each 1/JointSteps of the strip's width; Reach: how deep the strip is beside it.
        private struct RimPoint
        {
            public Vector3 Point, N, In;
            public float Miter, Reach;
            public bool Corner;
            public (Vector3 p, Vector3 n)[] Joint;
        }
        private const int JointSteps = 12;
        private readonly List<List<RimPoint>> rims = new List<List<RimPoint>>();              // a closed one ends on its first point again
        private readonly List<(Vector3 a, Vector3 b, Vector3 outA, Vector3 outB)> rimCut = new List<(Vector3, Vector3, Vector3, Vector3)>(); // the tiles end here
        private const float RimTuck = 0.008f; // the tiles run on this far below the strip

        // Takes the border PrepareCarbonBorder found and puts evenly spaced points on it; the strip is swept along them (EmitRingStrip) instead of
        // being cut out of the hull's faces. The tiles are cut at the strip's inner edge (without a strip at the border itself, see RingHalves).
        private void RingBorder()
        {
            carbonBorderActive = false;
            foreach (var chain in (openBorderSegs ?? new List<BorderSeg>()).GroupBy(x => x.Chain))
            {
                var p = new List<(Vector3 at, Vector3 n, Vector3 o)>();
                foreach (BorderSeg sg in chain.OrderBy(x => x.U0))
                {
                    if (p.Count == 0) p.Add((sg.A, sg.N, sg.Out));
                    int parts = Math.Max(1, Mathf.CeilToInt((sg.B - sg.A).magnitude / 0.05f));
                    for (int i = 1; i <= parts; i++) p.Add((Vector3.Lerp(sg.A, sg.B, (float)i / parts), sg.N, sg.Out));
                }
                int m = p.Count;
                bool closed = (p[0].at - p[m - 1].at).sqrMagnitude < 1e-4f;
                if (closed) // begins where the border crosses the middle of the cover, so the strip's panels lie the same on both sides
                {
                    Vector3 side = Vector3.Cross(S.Rings.Axis, decalN);
                    float half = (p.Min(q => Vector3.Dot(q.at, S.Rings.Axis)) + p.Max(q => Vector3.Dot(q.at, S.Rings.Axis))) / 2; // not in a corner, on a field to one side
                    float Off(Vector3 q) => Math.Abs(Vector3.Dot(q - S.Rings.Center, side)) + 0.1f * Math.Abs(Vector3.Dot(q, S.Rings.Axis) - half);
                    int at = Enumerable.Range(0, m - 1).OrderBy(i => Off(p[i].at)).First();
                    p = p.Skip(at).Take(m - 1 - at).Concat(p.Take(at + 1)).ToList();
                }
                // direction of the border before (step -1) and after each point
                Vector3 Dir(int i, int step)
                {
                    for (int k = 1; k < m; k++)
                    {
                        int j = i + k * step;
                        if (!closed && (j < 0 || j >= m)) break;
                        Vector3 d = p[(j + m) % m].at - p[i].at;
                        if (d.sqrMagnitude > 0.004f * 0.004f) return d * step;
                    }
                    return Vector3.zero;
                }
                var rim = new List<RimPoint>();
                var corners = new List<(int i, float tan)>(); // outward corners of the cover
                float depth = S.EdgeRccWidth > 0 ? carbonW - RimTuck : 0;
                for (int i = 0; i < m; i++)
                {
                    if (!surface.Closest(p[i].at, 0.05f, p[i].n, 0f, out SurfaceHit h)) continue;
                    Vector3 before = Dir(i, -1), after = Dir(i, 1);
                    before = Tangent(before == Vector3.zero ? after : before, h.N);
                    after = Tangent(after == Vector3.zero ? before : after, h.N);
                    float turn = Vector3.Angle(before, after);
                    Vector3 inward = Vector3.Cross(h.N, (before + after).normalized);
                    if (Vector3.Dot(inward, p[i].o) > 0) inward = -inward;
                    var r = new RimPoint { Point = p[i].at, N = h.N, In = inward, Miter = 1 / Mathf.Cos(Math.Min(turn, 120f) * 0.5f * Mathf.Deg2Rad), Corner = turn > 25f, Reach = float.MaxValue };
                    int last = rim.Count - 1;
                    if (last > 0 && (rim[last].Point - r.Point).sqrMagnitude < 0.008f * 0.008f)
                    {
                        if ((!r.Corner || rim[last].Corner) && i < m - 1) continue;
                        rim.RemoveAt(last);
                    }
                    rim.Add(r);
                    if (r.Corner && Vector3.Dot(after - before, inward) > 0) corners.Add((rim.Count - 1, Mathf.Tan(turn * 0.5f * Mathf.Deg2Rad)));
                }
                if (S.EdgeRccWidth > 0) foreach (var (i, tan) in Enumerable.Reverse(corners)) RingJoint(rim, i, tan, closed);
                if (rim.Count < 2) continue;
                rims.Add(rim);
                RimPoint[] full = rim.Where(r => r.Reach > depth).ToArray();
                for (int i = 0; i + 1 < full.Length; i++)
                    rimCut.Add((Across(full[i], depth, out Vector3 ia, out _), Across(full[i + 1], depth, out Vector3 ib, out _), -ia, -ib));
            }
        }

        // The mitre joint at an outward corner of the cover: the points as deep below one border as below the other, found from both of them (the
        // wall may bend below the strip, at a capsule's lower edge), and how deep the strip gets beside it. Adds a point to the border on either
        // side, where the strip has its full width again.
        private void RingJoint(List<RimPoint> rim, int corner, float tan, bool closed)
        {
            int m = rim.Count, last = closed ? m - 1 : m;
            int Step(int i, int step) => closed ? (i + step + last) % last : i + step;
            RimPoint c = rim[corner];
            Vector3 From(int step, float depth)
            {
                float way = depth * tan;
                for (int i = corner, k = 0; k < last; k++)
                {
                    int j = Step(i, step);
                    if (j < 0 || j >= m) break;
                    float d = (rim[j].Point - rim[i].Point).magnitude;
                    if (d >= way || rim[j].Corner)
                    {
                        RimPoint r = rim[j];
                        if (!rim[i].Corner) { r.N = Vector3.Lerp(rim[i].N, r.N, way / d); r.In = Vector3.Lerp(rim[i].In, r.In, way / d); }
                        r.Point = Vector3.Lerp(rim[i].Point, rim[j].Point, way / d);
                        r.Miter = 1;
                        return Across(r, depth, out _, out _);
                    }
                    way -= d;
                    i = j;
                }
                return Across(c, depth, out _, out _);
            }
            var joint = new (Vector3 p, Vector3 n)[JointSteps + 1];
            joint[0] = (c.Point, c.N);
            for (int k = 1; k <= JointSteps; k++)
            {
                float depth = carbonW * k / JointSteps;
                Vector3 p = (From(-1, depth) + From(1, depth)) / 2;
                joint[k] = surface.Closest(p, 0.05f, joint[k - 1].n, 0f, out SurfaceHit h) ? (h.P, h.N) : (p, joint[k - 1].n);
            }
            c.Joint = joint;
            rim[corner] = c;
            if (closed && (corner == 0 || corner == m - 1)) rim[m - 1 - corner] = c;
            foreach (int step in new[] { 1, -1 })
            {
                float way = 0;
                for (int i = corner, k = 0; k < last; k++)
                {
                    int j = Step(i, step);
                    if (j < 0 || j >= m || rim[j].Corner) break;
                    float d = (rim[j].Point - rim[i].Point).magnitude, rest = carbonW * tan - way;
                    if (rest <= d)
                    {
                        if (rest > d - 0.002f || rest < 0.002f && i != corner) break;
                        RimPoint add = rim[j];
                        add.Point = Vector3.Lerp(rim[i].Point, add.Point, rest / d);
                        if (i != corner) { add.N = Vector3.Lerp(rim[i].N, add.N, rest / d).normalized; add.In = Tangent(Vector3.Lerp(rim[i].In, add.In, rest / d), add.N); }
                        add.Reach = float.MaxValue;
                        rim.Insert(step > 0 ? i + 1 : i, add);
                        break;
                    }
                    way += d;
                    RimPoint r = rim[j];
                    float lo = 0, hi = carbonW;
                    if (!Beyond(r, hi)) lo = float.MaxValue;
                    else for (int t = 0; t < 7; t++) if (Beyond(r, (lo + hi) / 2)) hi = (lo + hi) / 2; else lo = (lo + hi) / 2;
                    r.Reach = Math.Min(r.Reach, lo + 0.0005f);
                    rim[j] = r;
                    i = j;
                }
                bool Beyond(in RimPoint r, float depth)
                {
                    Vector3 p = Across(r, depth, out _, out _);
                    float best = float.MaxValue, side = 0;
                    for (int k = 0; k < JointSteps; k++)
                    {
                        Vector3 a = joint[k].p, ab = joint[k + 1].p - a, to = p - a - ab * Mathf.Clamp01(Vector3.Dot(p - a, ab) / Math.Max(ab.sqrMagnitude, 1e-12f));
                        if (to.sqrMagnitude >= best) continue;
                        best = to.sqrMagnitude;
                        side = Vector3.Dot(to, Vector3.Cross(joint[k].n, ab));
                    }
                    return side * Vector3.Dot(r.Point - c.Point, Vector3.Cross(joint[0].n, joint[1].p - joint[0].p)) < 0;
                }
            }
        }

        // The point this far from the border along the wall, onto the cover; dir: which way it went on there, n: the wall there.
        private Vector3 Across(in RimPoint r, float depth, out Vector3 dir, out Vector3 n)
        {
            Vector3 p = r.Point;
            dir = r.In;
            n = r.N;
            if (r.Joint != null)
            {
                int k = Mathf.Clamp(Mathf.FloorToInt(depth / carbonW * JointSteps), 0, JointSteps - 1);
                float f = Mathf.Clamp01(depth / carbonW * JointSteps - k);
                n = Vector3.Lerp(r.Joint[k].n, r.Joint[k + 1].n, f).normalized;
                dir = Tangent(r.Joint[k + 1].p - r.Joint[k].p, n);
                return Vector3.Lerp(r.Joint[k].p, r.Joint[k + 1].p, f);
            }
            float left = depth * r.Miter;
            while (left > 1e-5f)
            {
                float d = Math.Min(left, 0.02f);
                left -= d;
                p += dir * d;
                if (!surface.Closest(p, 0.05f, n, 0f, out SurfaceHit h)) continue;
                p = h.P; n = h.N;
                dir = Tangent(dir, n);
            }
            return p;
        }

        // how far a point of the wall lies beyond the line the tiles end at (< 0: on the tiles' side)
        private float PastRim(Vector3 p, List<(float d2, int i, Vector3 o)> near = null, float reach = 0)
        {
            float best = float.MaxValue;
            bool beyond = rimCut.Count > 0;
            for (int i = 0; i < rimCut.Count; i++)
            {
                var (a, b, outA, outB) = rimCut[i];
                Vector3 ab = b - a;
                float u = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0;
                Vector3 to = a + ab * u - p, o = Vector3.Lerp(outA, outB, u);
                float d2 = to.sqrMagnitude;
                if (d2 < best) { best = d2; beyond = Vector3.Dot(to, o) < 0; }
                if (d2 <= reach * reach) near?.Add((d2, i, o));
            }
            return Mathf.Sqrt(best) * (beyond ? 1 : -1);
        }

        // A capsule's tiles keep their cell up to the cut and end there. True if all of the tile lies beyond it.
        private bool RingHalves(Tile t)
        {
            var near = new List<(float d2, int i, Vector3 o)>();
            if (PastRim(t.C, near, 1.2f * s) > 0.55f * s * t.Size) return true;
            near.Sort((x, y) => x.d2.CompareTo(y.d2));
            var taken = new List<(Vector2 mid, Vector2 n)>();
            foreach (var (_, i, o) in near)
            {
                var (a3, b3, _, _) = rimCut[i];
                Vector2 a = To2(t, a3), b = To2(t, b3), n = new Vector2(b.y - a.y, a.x - b.x);
                if (n.sqrMagnitude < 1e-10f) continue;
                n = n.normalized * (Vector2.Dot(n, new Vector2(Vector3.Dot(o, t.U), Vector3.Dot(o, t.V))) < 0 ? -1 : 1);
                // one cut per direction, and at an inward corner of the cover only the nearest: the tile runs on below the strip there
                if (taken.Exists(x => Vector2.Dot(x.n, n) > 0.985f || Vector2.Dot(x.mid - a, n) > 0.001f)) continue;
                taken.Add(((a + b) / 2, n));
                float h = Vector2.Dot(a, n);
                t.Halves.Add(new Half { N = n, HTile = h, HMid = h, Raw = h, Tag = TagFootprint });
            }
            return false;
        }

        // The outer edge of a capsule's cover goes down to the model's own hull: its flat sides and panels lie deeper than the wall.
        private float RingFoot(Vector3 p, Vector3 n, float up) =>
            bareHull.Raycast(p + n * (ringBulge + 0.003f), -n, 0.08f, 0.1f, out SurfaceHit h, false) ? Math.Min(up, Vector3.Dot(h.P - p, n) - 0.003f) : up;

        // The RCC strip of a capsule cover: one profile (edge, rounded lip, flat plate, inner edge) swept along the border. Whole panels between
        // two corners, each corner in the middle of a panel.
        private void EmitRingStrip(Dictionary<int, Acc> accs, List<int> order, TileResult result)
        {
            float full = S.SurfaceOffset + S.Thickness + RccProud, low = Math.Min(ringBulge + 0.003f, full), lip = 0.38f * carbonW;
            // depth from the border, height over the wall, slope of the plate there (0 flat .. 1 upright)
            var profile = new List<(float d, float h, float tilt)> { (0, -0.02f, 1), (0, low, 1) };
            (float d, float h, float tilt) Plate(float d)
            {
                float a = Mathf.Acos(1 - Mathf.Clamp01(d / lip)); // rounded like a quarter of an ellipse
                return (d, Mathf.Lerp(low, full, Mathf.Sin(a)), 1 - a / (Mathf.PI / 2));
            }
            for (int i = 0; i <= 5; i++) profile.Add(Plate(lip * (1 - Mathf.Cos(i * Mathf.PI / 10))));
            profile.Add((carbonW - 0.002f, full, 0));
            profile.Add((carbonW, full - 0.002f, -0.5f));
            profile.Add((carbonW, full - 0.012f, -1));
            int m = profile.Count;
            float cosBin = Mathf.Cos(S.BinAngleDeg * Mathf.Deg2Rad);
            int maxBins = Math.Max(1, S.MaxBins);
            int owner = surface.Closest(rims.Count > 0 ? rims[0][0].Point : origin, 0.1f, Vector3.zero, -1.01f, out SurfaceHit own, false) ? own.Owner : 0;
            foreach (List<RimPoint> rim in rims)
            {
                if (!accs.TryGetValue(owner, out Acc acc)) { accs[owner] = acc = new Acc(); order.Add(owner); }
                var at = new Vector3[rim.Count, m];
                var ns = new Vector3[rim.Count, m];
                for (int i = 0; i < rim.Count; i++)
                    for (int j = 0; j < m; j++)
                    {
                        var (d, up, tilt) = profile[j].d < rim[i].Reach ? profile[j] : Plate(rim[i].Reach); // beside a corner it ends on the joint
                        Vector3 p = Across(rim[i], d, out Vector3 dir, out Vector3 n);
                        tilt *= Mathf.PI / 2;
                        if (j == 0) up = RingFoot(p, n, up);
                        at[i, j] = p + n * up;
                        ns[i, j] = n * Mathf.Cos(tilt) - dir * Mathf.Sin(tilt);
                    }
                for (int from = 0, to; from + 1 < rim.Count; from = to)
                {
                    var u = new List<float> { 0 }; // along the middle of the strip
                    for (to = from + 1; ; to++)
                    {
                        u.Add(u[u.Count - 1] + ((at[to, 1] + at[to, m - 2]) - (at[to - 1, 1] + at[to - 1, m - 2])).magnitude / 2);
                        if (to == rim.Count - 1 || rim[to].Corner) break;
                    }
                    float length = u[u.Count - 1], panels = length < 0.25f * CockpitEdgeBuilder.PanelLength ? length / CockpitEdgeBuilder.PanelLength : Math.Max(1, Mathf.Round(length / CockpitEdgeBuilder.PanelLength));
                    int first = acc.V.Count;
                    for (int i = from; i <= to; i++)
                        for (int j = 0; j < m; j++)
                            Add(acc, at[i, j], ns[i, j], new Vector2(u[i - from] / length * panels + 0.5f, Mathf.Clamp(Math.Min(profile[j].d, rim[i].Reach) / carbonW, 0.02f, 0.995f)));
                    for (int i = from; i < to; i++)
                    {
                        Vector3 sum = Vector3.zero;
                        for (int j = 1; j < m - 3; j++) sum += Vector3.Cross(at[i + 1, j + 1] - at[i, j], at[i + 1, j] - at[i, j + 1]) / 2;
                        if (Vector3.Dot(sum, rim[i].N) < 0) sum = -sum;
                        int bin = -1;
                        for (int k = 0; k < acc.CarbonBinSum.Count; k++)
                            if (bin < 0 || Vector3.Dot(acc.CarbonBinSum[k].normalized, sum) > Vector3.Dot(acc.CarbonBinSum[bin].normalized, sum)) bin = k;
                        if (bin < 0 || Vector3.Dot(acc.CarbonBinSum[bin].normalized, sum.normalized) < cosBin && acc.CarbonBinSum.Count < maxBins)
                        {
                            bin = acc.CarbonBins.Count;
                            acc.CarbonBins.Add(new List<int>()); acc.CarbonBinSum.Add(Vector3.zero); acc.CarbonBinArea.Add(0f);
                        }
                        float area = sum.magnitude;
                        acc.CarbonBinSum[bin] += sum;
                        acc.CarbonBinArea[bin] += area;
                        acc.AreaVecs.Add(sum);
                        acc.Covered += area;
                        result.CoveredArea += area;
                        for (int j = 0; j + 1 < m; j++)
                        {
                            int v = first + (i - from) * m + j;
                            Vector3 face = ns[i, j] + ns[i, j + 1];
                            Tri(acc, acc.CarbonBins[bin], v, v + 1, v + m + 1, face);
                            Tri(acc, acc.CarbonBins[bin], v, v + m + 1, v + m, face);
                        }
                    }
                }
            }
        }

        // DESIGN-v8 B6: bodies in reach that the flood never got onto (an intake or flap glued on at ~90 deg, a stacked part
        // behind a step) get floods of their own: each starts at the point of such a body nearest the tiles so far (within
        // 1.5 tiles) that no tile of that body covers yet (0.75 tile), lattice and frame from the nearest tile, so face by
        // face (box-like intakes) the body gets covered. Their tiles keep to that body and no other tile crosses onto it
        // (Split): both sides end at the part border with a cut.
        private void FloodMissedBodies()
        {
            if (!surface.HasOwners) return;
            // bodies of the main flood's tiles. A body near the cover that it never walked onto (at most virtual tiles hung
            // over its edge) is tiled anew by floods of its own; bodies it walked onto stay as they were.
            foreach (Tile t in tiles) t.Body = surface.Closest(t.W.P, 0.02f, t.W.N, 0f, out SurfaceHit h) ? h.Owner : -1;
            // "whole part" (every body separate): no own starts on edges thinner than a tile (wing and flap edges)
            bool allSeparate = S.SeparateOwner != null && Array.TrueForAll(S.SeparateOwner, x => x);
            var walked = new HashSet<int>();
            var candidates = new HashSet<int>();
            foreach (Tile t in tiles) if (!t.Virtual) walked.Add(t.Body);
            for (int k = 0; k < surface.TriangleSlots; k++)
            {
                // DESIGN-v10 G8, "whole part" only: also bodies the main flood walked onto in part (one of two symmetric intakes:
                // the flood stopped at a crease of its outer face); they are tiled anew by floods of their own. Never the body
                // the decal sits on.
                if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out int owner) || owner == startBody ||
                    walked.Contains(owner) && !allSeparate || candidates.Contains(owner) || !wrapIn[k]) continue;
                foreach (Vector3 q in new[] { a, b, c, (a + b + c) / 3 })
                    if (InClip(q, 0) && Near(q, 1.5f * s).Count > 0 && !Enclosed(q, n)) { candidates.Add(owner); break; }
            }
            if (candidates.Count == 0) return;
            var failed = new List<Vector3>();
            // the spots to cover, once (raycasts are dear); a spot once covered stays covered and leaves the list
            var spots = new List<(Vector3 q, Vector3 n, int owner)>();
            for (int k = 0; k < surface.TriangleSlots; k++)
            {
                if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out int owner) ||
                    !candidates.Contains(owner) || !wrapIn[k]) continue;
                foreach (Vector3 q in new[] { a, b, c, (a + b) / 2, (b + c) / 2, (c + a) / 2, (a + b + c) / 3 })
                {
                    if (InClip(q, 0) && (S.Unrolled || Inside(q, 0)) && !InKeepOut(q) && !Enclosed(q, n) && !(allSeparate && Thin(q, n, owner))) spots.Add((q, n, owner));
                }
            }
            // a body the main flood walked onto keeps those tiles; own floods start only far (1.2 tiles) from any of them and
            // only where a broad face was never reached (at least 20 tile cells of uncovered faces: the outer face of one of
            // two symmetric intakes). The ragged edges of flaps and winglets stay as they are (starts there opened seams).
            Func<Vector3, Vector3, bool> nearMain = (q, n) => Near(q, 1.2f * s).Exists(t => !t.Dead && t.Region == 0 && Vector3.Dot(t.N, n) > 0.5f);
            var bare = new Dictionary<int, float>();
            for (int k = 0; k < surface.TriangleSlots; k++)
            {
                if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out int owner) || !walked.Contains(owner) ||
                    !candidates.Contains(owner) || !wrapIn[k]) continue;
                Vector3 m = (a + b + c) / 3;
                if (!InClip(m, 0) || Enclosed(m, n) || nearMain(m, n)) continue;
                bare[owner] = (bare.TryGetValue(owner, out float ar) ? ar : 0) + 0.5f * Vector3.Cross(b - a, c - a).magnitude;
            }
            spots.RemoveAll(sp => walked.Contains(sp.owner) && (!bare.TryGetValue(sp.owner, out float ba) || ba < 20 * pat.CellArea || nearMain(sp.q, sp.n)));
            for (int round = 0; round < 48 && !hitLimit && spots.Count > 0; round++)
            {
                float best = 1.5f * s;
                Vector3 bp = default, bn = default;
                Tile near = null;
                int body = -1;
                for (int i = spots.Count - 1; i >= 0; i--)
                {
                    var (q, n, owner) = spots[i];
                    if (failed.Exists(f => (f - q).sqrMagnitude < 0.5625f * s * s)) { spots.RemoveAt(i); continue; }
                    Tile closest = null;
                    float dc = best;
                    bool covered = false;
                    foreach (Tile t in Near(q, 1.5f * s))
                    {
                        if (t.Dead) continue;
                        float d = (t.C - q).magnitude;
                        if ((BodyOf(t.Region) == owner || t.Region == 0 && walked.Contains(owner)) && d < 0.75f * s && Vector3.Dot(t.N, n) > 0.5f) { covered = true; break; }
                        if (d < dc) { dc = d; closest = t; }
                    }
                    if (covered) { spots.RemoveAt(i); continue; }
                    // the start must lie in the footprint, measured from the nearest tile like the flood would
                    if (closest == null || !InFoot(pat.Position(closest.A, closest.B) + To2(closest, q), q, 0)) continue;
                    best = dc; bp = q; bn = n; near = closest; body = owner;
                }
                if (near == null) break;
                region++;
                regionBodies.Add(body);
                regionBody = body;
                // start on the lattice of the nearest tile, continued in its plane (the pattern runs on over a flush door
                // joint): the site nearest the spot whose centre, dropped along that tile's normal, lands on the body
                Vector2 off = To2(near, bp);
                float det = pat.E1.x * pat.E2.y - pat.E1.y * pat.E2.x;
                int da0 = Mathf.RoundToInt((off.x * pat.E2.y - off.y * pat.E2.x) / det), db0 = Mathf.RoundToInt((pat.E1.x * off.y - pat.E1.y * off.x) / det);
                bool started = false;
                for (int k = -1; k < pat.StepA.Length && !started; k++)
                {
                    int sa = near.A + da0 + (k < 0 ? 0 : pat.StepA[k]), sb = near.B + db0 + (k < 0 ? 0 : pat.StepB[k]);
                    Vector2 d2 = pat.Position(sa, sb) - pat.Position(near.A, near.B);
                    Vector3 c3 = near.C + near.U * d2.x + near.V * d2.y;
                    if (!surface.Raycast(c3 + near.N * (0.5f * s), -near.N, 1.5f * s, 0.17f, out SurfaceHit hs) || hs.Owner != body || Vector3.Dot(hs.FaceN, bn) < 0.9f || Taken(hs.P, hs.N) || Enclosed(hs.P, hs.FaceN)) continue;
                    Vector3 u = Carry(near.U, near.N, hs.N);
                    if (u == Vector3.zero) u = Tangent(decalU, hs.N);
                    if (u == Vector3.zero) continue;
                    Flood(new Walker { P = hs.P, N = hs.N, U = u, F = hs.FaceN }, sa, sb);
                    started = true;
                }
                // a face standing off at an angle (side of an intake): start right at the spot, lattice of the nearest tile
                if (!started && surface.Closest(bp, 0.05f, bn, 0.3f, out SurfaceHit hc) && hc.Owner == body && !Taken(hc.P, hc.N))
                {
                    Vector3 u = Tangent(near.U, hc.N);
                    if (u == Vector3.zero) u = Tangent(decalU, hc.N);
                    if (u != Vector3.zero) Flood(new Walker { P = hc.P, N = hc.N, U = u, F = hc.FaceN }, near.A, near.B);
                }
                if (!tiles.Exists(t => t.Region == region)) { failed.Add(bp); continue; } // nothing came of this start: not again
                if (ownBodies.Add(body) && !walked.Contains(body)) // first own tiles on it: virtual tiles of the main flood hanging onto it go
                    foreach (Tile t in tiles)
                        if (t.Region == 0 && t.Body == body && !t.Dead) Remove(t);
            }
            tiles.RemoveAll(x => x.Dead);
            regionBody = -1;
        }

        // DESIGN-v11 G2: kept regions the flood never walked onto (dark panels of a cockpit texture are islands between light ones)
        // get floods of their own, each at the first uncovered spot well inside a region (hull triangle order), frame along the
        // decal's u.
        private bool islandFlood;

        private void FloodIslands()
        {
            islandFlood = true;
            // 1.8 whole part (no regions): side faces of the start body the main flood missed behind a ridge (360 deg ribs);
            // centroids only, no stack caps, no thin edges (Thin is checked when a spot is picked, raycasts are dear)
            bool whole = S.Regions == null || S.Regions.Length == 0;
            Vector3 axis = S.TankAxis.sqrMagnitude > 0.5f ? S.TankAxis.normalized : Vector3.zero;
            var spots = new List<(Vector3 q, Vector3 n)>();
            for (int k = 0; k < surface.TriangleSlots; k++)
            {
                if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out int o) || !wrapIn[k] || shellTris != null && shellTris.Contains(k)) continue;
                if (whole && (o != startBody || hullEdge != null && hullEdge[k] || axis != Vector3.zero && Math.Abs(Vector3.Dot(n, axis)) > 0.92f || !Inside((a + b + c) / 3, 0))) continue;
                Vector3 mid = (a + b + c) / 3;
                Vector3[] samples;
                if (!whole) samples = new[] { mid, (a + b) / 2, (b + c) / 2, (c + a) / 2 };
                else if (Math.Max((b - a).sqrMagnitude, Math.Max((c - b).sqrMagnitude, (a - c).sqrMagnitude)) > 6.25f * s * s)
                    samples = new[] { mid, (2 * a + b + c) * 0.25f, (a + 2 * b + c) * 0.25f, (a + b + 2 * c) * 0.25f };
                else samples = new[] { mid };
                foreach (Vector3 q in samples)
                    if (ClipDist(q) < -0.3f * s && !InKeepOut(q) && !Enclosed(q, n) && !(carbonBorderActive && InCarbonBorder(q, k, n))) spots.Add((q, n));
            }
            bool laid = true;
            for (int round = 0; round < 64 && spots.Count > 0 && !hitLimit;) // 1.13: refused spots (thin edges) do not count: whole engine cones were left out
            {
                if (laid) spots.RemoveAll(sp => Near(sp.q, 0.75f * s).Exists(t => !t.Dead && Vector3.Dot(t.N, sp.n) > 0.5f));
                laid = false;
                if (spots.Count == 0) break;
                var (q0, n0) = spots[0];
                spots.RemoveAt(0);
                if (!surface.Closest(q0, 0.05f, n0, 0.3f, out SurfaceHit h) || Obstacle(h.Owner) || !wrapIn[h.Triangle]) continue;
                if (whole && (h.Owner != startBody || Thin(q0, n0, h.Owner) || EdgeFace(h))) continue;
                Vector3 u = Tangent(decalU, h.N);
                if (u == Vector3.zero) u = Tangent(decalV, h.N);
                if (u == Vector3.zero) continue;
                round++;
                laid = true;
                region++;
                regionBodies.Add(h.Owner);
                regionBody = h.Owner;
                Flood(new Walker { P = h.P, N = h.N, U = u, F = h.FaceN }, 0, 0);
                if (!tiles.Exists(t => t.Region == region && !t.Dead)) spots.RemoveAll(sp => (sp.q - q0).sqrMagnitude < 0.5625f * s * s);
            }
            tiles.RemoveAll(x => x.Dead);
            regionBody = -1;
            islandFlood = false;
        }

        // Mk2-profile hull parts (fuselages, crew cabin, docking port, adapters): rim fill on a whole-part decal (FillHull). 1.7: real
        // tiles again (the 1.6.2 closed skin drew back from the part seams). Not cockpits (own masks), cargo bays or the lander can.
        public static bool Mk2Hull(string partName)
        {
            string n = (partName ?? "").ToLowerInvariant();
            return n.StartsWith("mk2") && !n.Contains("cockpit") && !n.Contains("cargobay") && !n.Contains("lander");
        }

        // 1.9.1: does a FREE stack node (nothing attached) get a cut plane? Only axial ones (part-space dir along Y: top, bottom,
        // docking face). Radial or hatch/airlock nodes (FreeIva adds those) would slice a whole side off the part.
        public static bool FreeNodeCuts(string nodeId, Vector3 partDir)
        {
            string id = (nodeId ?? "").ToLowerInvariant();
            return !id.Contains("airlock") && !id.Contains("hatch") && Mathf.Abs(partDir.normalized.y) > 0.7f;
        }

        // 1.12.1: a stack cut plane whose own part's hull reaches more than 15 cm past it is a recessed node (adapterEngines: the
        // engine nodes sit 0.63 m up inside the engine skirt, the plane sliced the whole lower apron off). Such a plane moves out to
        // the hull's farthest point; the end-face filter then keeps the bottom rim and recessed plate bare. Module and preview share this.
        public static Vector4 RecessedNodeCut(Vector4 plane, IEnumerable<Vector3> hull)
        {
            float far = float.MinValue;
            foreach (Vector3 p in hull) far = Math.Max(far, plane.x * p.x + plane.y * p.y + plane.z * p.z + plane.w);
            return far > 0.15f ? new Vector4(plane.x, plane.y, plane.z, plane.w - far) : plane;
        }

        // 1.9: half size of a window keep-out box (WindowKeepOuts.cfg: centre, half size, part space). The thinnest axis is the
        // pane's normal: at least 14 cm half depth there, so glass recessed 5-10 cm inside a cylinder cabin's hull still cuts
        // through the smooth hull and the tiles; the two in-plane axes get a 5 mm frame. Module and preview share this rule.
        // 1.9: half size of a hatch keep-out box (collider tagged "Airlock"): grown 5 cm, and >= 14 cm deep along its thinnest
        // axis so a hatch door recessed into the hull is cut free too, not only its frame. Module and preview share this rule.
        public static Vector3 HatchKeepHalf(Vector3 half)
        {
            const float grow = 0.05f, depth = 0.14f;
            int thin = half.x <= half.y && half.x <= half.z ? 0 : half.y <= half.z ? 1 : 2;
            var r = new Vector3(half.x + grow, half.y + grow, half.z + grow);
            r[thin] = Mathf.Max(r[thin], depth);
            return r;
        }

        public static Vector3 WindowKeepHalf(Vector3 half)
        {
            const float frame = 0.005f, depth = 0.14f;
            if (IsBall(half.x, half.y, half.z)) return half + Vector3.one * frame; // 1.13: three equal sizes: a round window
            int thin = half.x <= half.y && half.x <= half.z ? 0 : half.y <= half.z ? 1 : 2;
            var r = new Vector3(half.x + frame, half.y + frame, half.z + frame);
            r[thin] = Mathf.Max(half[thin], depth);
            return r;
        }

        // 1.13: the keep-out boxes of a part's windows (centre, half size, part space): each one with its frame (WindowKeepHalf), neighbours in
        // a row with less than a fifth of a tile between them as one box: no slivers of tiles there (anything wider gets its strip of tiles,
        // the user does not want bare hull between two windows). Module and preview share this rule.
        public static List<(Vector3 center, Vector3 half)> WindowBoxes(IEnumerable<(Vector3 center, Vector3 half)> windows, float tile)
        {
            var list = windows.Select(w => (w.center, half: WindowKeepHalf(w.half))).ToList();
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                {
                    var (ca, ha) = list[i];
                    var (cb, hb) = list[j];
                    int apart = 0, level = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        float d = Math.Abs(ca[k] - cb[k]), gap = d - ha[k] - hb[k];
                        if (gap > 0 && gap < 0.2f * tile) apart++;
                        else if (d < 0.25f * Math.Min(ha[k], hb[k]) && Math.Abs(ha[k] - hb[k]) < 0.3f * Math.Max(ha[k], hb[k])) level++;
                    }
                    if (apart != 1 || level != 2) continue;
                    Vector3 lo = Vector3.Min(ca - ha, cb - hb), hi = Vector3.Max(ca + ha, cb + hb);
                    list[i] = ((lo + hi) / 2, (hi - lo) / 2);
                    list.RemoveAt(j);
                    j = i; // the longer box may reach the next one
                }
            return list;
        }

        // 1.13: the box round a window's outline (flat, convex; WINDOW { outline }): centre and three half axes, the third across the outline, 14 cm
        public static Vector3[] LoopBox(Vector3[] loop)
        {
            Vector3 n = Vector3.zero, x = Vector3.zero;
            for (int k = 0; k < loop.Length; k++)
            {
                Vector3 a = loop[k] - loop[0], b = loop[(k + 1) % loop.Length] - loop[0];
                n += Vector3.Cross(a, b);
                if ((b - a).sqrMagnitude > x.sqrMagnitude) x = b - a;
            }
            n.Normalize();
            x = (x - n * Vector3.Dot(x, n)).normalized;
            Vector3 y = Vector3.Cross(n, x), lo = Vector3.one * float.MaxValue, hi = -lo;
            foreach (Vector3 p in loop)
            {
                var q = new Vector3(Vector3.Dot(p, x), Vector3.Dot(p, y), Vector3.Dot(p, n));
                lo = Vector3.Min(lo, q);
                hi = Vector3.Max(hi, q);
            }
            Vector3 c = (lo + hi) / 2, h = (hi - lo) / 2;
            return new[] { x * c.x + y * c.y + n * c.z, x * h.x, y * h.y, n * (h.z + 0.14f) };
        }

        // 1.13: capsules (RINGS): two RCS nozzles side by side share one panel: one box round both instead of two balls. up: the capsule's axis
        public static Vector3[] NozzleBoxes(Vector3[] balls, Vector3 up)
        {
            var list = new List<Vector3>(balls ?? new Vector3[0]);
            for (int i = 0; i + 3 < list.Count; i += 4)
                for (int j = i + 4; j + 3 < list.Count; j += 4)
                {
                    float r = list[i + 1].magnitude;
                    Vector3 to = list[j] - list[i], along = (to - up * Vector3.Dot(to, up)).normalized;
                    if (to.magnitude > 2 * r || Math.Abs(Vector3.Dot(to, up)) > 0.25f * r || along == Vector3.zero) continue;
                    list[i] = (list[i] + list[j]) / 2;
                    list[i + 1] = along * (to.magnitude / 2 + 0.85f * r);
                    list[i + 2] = up * (0.8f * r);
                    list[i + 3] = Vector3.Cross(along, up) * (1.25f * r);
                    list.RemoveRange(j, 4);
                    break;
                }
            return list.Count > 0 ? list.ToArray() : null;
        }

        // a keep-out with three equal half sizes is a ball (RCS nozzle, round window)
        private static bool IsBall(float h1, float h2, float h3) => h1 > 1e-6f && Math.Abs(h2 - h1) < 0.01f * h1 && Math.Abs(h3 - h1) < 0.01f * h1;

        // 1.9: radial service bay door face kept as outer skin (bay part space, axis = y): centroid at >= 85 % of the doors' largest
        // radius and facing outward (dot(n, radial) >= 0.35); hinge cylinders, ribs and inner thickness faces drop out. Module and
        // preview share this rule.
        public static bool DoorOuterFace(Vector3 a, Vector3 b, Vector3 c, float maxDoorR)
        {
            Vector3 m = (a + b + c) / 3, n = Vector3.Cross(b - a, c - a);
            float r = Mathf.Sqrt(m.x * m.x + m.z * m.z);
            if (r < maxDoorR * 0.85f || r < 1e-6f || n.sqrMagnitude < 1e-16f) return false;
            return Vector3.Dot(n.normalized, new Vector3(m.x / r, 0, m.z / r)) >= 0.35f;
        }

        // 1.12.1: inner cavity faces of a hollow cargo bay (Mk2/Mk3/modded, bay part space, longitudinal axis = Y):
        // faces pointing radially inward toward the bay centerline or axially inward toward bayCenter (inner end bulkheads)
        // are dropped so high maxWrap / coverHeight never places tiles or colliders inside the bay.
        // 1.13: lean = drift of the centerline per metre of Y (BayLean), a cargo ramp rises to the back of the plane
        public static bool CargoBayInnerFace(Vector3 a, Vector3 b, Vector3 c, Vector3 bayCenter, bool shellOnly = false, Vector3 lean = default)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-16f) return false;
            n.Normalize();
            Vector3 m = (a + b + c) * (1f / 3f) - bayCenter;
            m -= lean * m.y;
            if (Mathf.Abs(n.y) >= 0.85f)
                return shellOnly || Mathf.Abs(m.y) > 0.1f && n.y * m.y < 0f;
            Vector3 rad = new Vector3(m.x, 0f, m.z);
            if (rad.sqrMagnitude < 1e-4f) return false;
            return Vector3.Dot(n, rad.normalized) < 0.15f;
        }

        // 1.13: middle and lean of a bay's centerline for CargoBayInnerFace: the middle of its box, or the line between the middles of its
        // first and last tenth when that one leans. Measured from a straight line, the last quarter of the Mk3 cargo ramp counted as inner
        // wall and stayed bare.
        public static Vector3 BayCenter(List<Vector3> pts, out Vector3 lean)
        {
            lean = Vector3.zero;
            if (pts.Count == 0) return Vector3.zero;
            Vector3 Middle(float y0, float y1)
            {
                Vector3 l = Vector3.one * float.MaxValue, h = Vector3.one * float.MinValue;
                foreach (Vector3 p in pts)
                    if (p.y >= y0 && p.y <= y1) { l = Vector3.Min(l, p); h = Vector3.Max(h, p); }
                return (l + h) * 0.5f;
            }
            float lo = pts.Min(p => p.y), hi = pts.Max(p => p.y), end = 0.1f * (hi - lo);
            Vector3 center = Middle(lo, hi), b = Middle(lo, lo + end), t = Middle(hi - end, hi), d = t - b;
            d /= Mathf.Max(d.y, 0.01f);
            d.y = 0;
            if (d.magnitude < 0.05f) return center;
            lean = d;
            Vector3 mid = b + d * (center.y - b.y);
            return new Vector3(mid.x, center.y, mid.z);
        }

        // Intake mouth or duct (any space): walls facing in towards the intake axis (the line through the intake transform along its
        // forward, the direction of travel) and faces turned towards the oncoming air that lie recessed behind the intake's front
        // (front = largest dot(p - axisPos, fwd) over the intake, the lip): the hole and the duct are free, the lip is tiled
        // (DESIGN-v11 B; 1.4 left the whole front face of the lip bare). Module and preview share this rule.
        public static bool IntakeOpening(Vector3 a, Vector3 b, Vector3 c, Vector3 axisPos, Vector3 fwd, float front, bool slanted = false, bool walls = true, float core = 0)
        {
            Vector3 n = Vector3.Cross(b - a, c - a); // Unity front face normal
            if (n.sqrMagnitude < 1e-16f) return false;
            n.Normalize();
            Vector3 ctr = (a + b + c) / 3, radial = ctr - axisPos;
            if (core > 0 && front - Vector3.Dot(radial, fwd) < 0.35f)
            {
                Vector3 r = Vector3.ProjectOnPlane(radial, fwd);
                return r.magnitude < core || Vector3.Dot(n, r.normalized) < -0.3f; // outside the lip's edge all that faces out is cowl
            }
            // the wall rule only within 35 cm of the lip: the IntakeRadialLong's axis runs beside its body, so it took outer faces far
            // back and left white patches at its rear end; duct walls deeper inside stay out of an overlay anyway (they look at
            // their own inside, see Enclosed)
            float depth = front - Vector3.Dot(radial, fwd);
            if (slanted && Math.Abs(depth) < 0.2f && Vector3.Dot(n, fwd) > 0.4f) return true;
            // Test both triangles of a slanted duct panel against its back edge. A single
            // vertex touching the lip does not make the rest of the panel exterior.
            if (Vector3.Dot(n, fwd) > 0.5f && (depth > 0.03f ||
                front - Math.Min(Vector3.Dot(a - axisPos, fwd), Math.Min(Vector3.Dot(b - axisPos, fwd), Vector3.Dot(c - axisPos, fwd))) > 0.07f)) return true;
            if (depth > 0.35f || !walls) return false;
            radial -= fwd * Vector3.Dot(radial, fwd);
            return radial.sqrMagnitude > 1e-4f && Vector3.Dot(n, radial.normalized) < -0.3f;
        }

        // 1.13: core for IntakeOpening: the radius of the lip round the intake's axis (0: no round mouth), from the foremost point of the duct's
        // walls. All within it is no hull: a shock cone (its tip counted as the lip, so the cone was tiled), ReStock's black disc in
        // the mouth. front moves back from the cone's tip to the lip. tris: three points per triangle.
        public static float IntakeCore(List<Vector3> tris, Vector3 axisPos, Vector3 fwd, bool slanted, ref float front)
        {
            float lip = float.MinValue, core = 0;
            for (int i = 0; i + 2 < tris.Count && !slanted; i += 3)
            {
                Vector3 n = Vector3.Cross(tris[i + 1] - tris[i], tris[i + 2] - tris[i]).normalized, r = Vector3.ProjectOnPlane((tris[i] + tris[i + 1] + tris[i + 2]) / 3 - axisPos, fwd);
                if (Vector3.Dot(n, r.normalized) > -0.7f) continue;
                for (int k = i; k < i + 3; k++)
                {
                    float at = Vector3.Dot(tris[k] - axisPos, fwd);
                    if (at <= lip + 0.001f) continue;
                    lip = at;
                    core = Vector3.ProjectOnPlane(tris[k] - axisPos, fwd).magnitude;
                }
            }
            if (core > 0) front = Math.Min(front, lip + 0.02f);
            return core;
        }

        // front for IntakeOpening. 1.13: slanted: the foremost 3 cm of the intake lie to one side of its axis and span less than the
        // whole mouth (airScoop, IntakeRadialLong, ramAirIntake). Only those bits of the lip got tiles, loose chips with bare gaps
        // in between, so such a lip stays bare all round. A spike (shock cone) has its foremost bit on the axis.
        // 1.13: walls: false when the mouth sits on another hull, whose skin runs on into the duct (IntakeOpening takes no duct walls out).
        public static float IntakeFront(List<Vector3> pts, Vector3 axisPos, Vector3 fwd, out bool slanted, out bool walls)
        {
            float front = float.MinValue;
            foreach (Vector3 p in pts) front = Math.Max(front, Vector3.Dot(p - axisPos, fwd));
            Vector3 Mid(float depth, out float spread)
            {
                List<Vector3> q = pts.Where(p => front - Vector3.Dot(p - axisPos, fwd) < depth).Select(p => Vector3.ProjectOnPlane(p - axisPos, fwd)).ToList();
                Vector3 mid = Vector3.zero;
                foreach (Vector3 p in q) mid += p / q.Count;
                spread = q.Count == 0 ? 0 : q.Average(p => (p - mid).magnitude);
                return mid;
            }
            Vector3 foremost = Mid(0.03f, out float lip);
            float off = foremost.magnitude;
            Mid(0.35f, out float mouth);
            slanted = lip < 0.8f * mouth && off > 0.5f * lip;
            // a full ring beside the axis is no lip but the hull the mouth sits on (Mk1 intake fuselage, 40 cm ahead of its mouth: the
            // belly there counted as duct wall and stayed white): the lip is on the other side of the axis
            walls = slanted || off <= lip;
            if (!walls)
            {
                slanted = true;
                front = pts.Where(p => Vector3.Dot(p - axisPos, foremost) < 0).Select(p => Vector3.Dot(p - axisPos, fwd)).DefaultIfEmpty(front).Max();
            }
            return front;
        }

        // ---------- overlay (DESIGN-v11) ----------

        // 1.13: the far side of a flap was tiled up to 150 deg (for its edges and root rails), the fin's or wing's beside it only up to Max wrap:
        // on a slanted fin one was black, the other white. The broad faces (within 14 deg of the thin axis, not the bevels round the edge) follow the wing's limit.
        private void FlatFaces(bool[] mask)
        {
            var sum = new Vector3[3]; // area vectors by dominant axis, either sign
            var faces = new List<(int k, Vector3 n)>();
            for (int k = 0; k < surface.TriangleSlots; k++)
            {
                if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fn, out int o) || Obstacle(o)) continue;
                faces.Add((k, fn));
                int ax = Math.Abs(fn.x) >= Math.Abs(fn.y) && Math.Abs(fn.x) >= Math.Abs(fn.z) ? 0 : Math.Abs(fn.y) >= Math.Abs(fn.z) ? 1 : 2;
                sum[ax] += fn * (Vector3.Cross(b - a, c - a).magnitude * Math.Sign(fn[ax]));
            }
            Vector3 thin = sum.OrderByDescending(q => q.sqrMagnitude).First().normalized;
            bool[] flat = surface.WrapMask(S.WrapN.normalized, S.FlatWrapDeg, 25, 20);
            foreach (var (k, fn) in faces)
                if (Math.Abs(Vector3.Dot(fn, thin)) > 0.97f) mask[k] = flat[k];
        }

        // 1.13: the cut of the covered height (keeps dot(n, x) >= cut.w, n = -cut.xyz) on a flat part. A wing's deck tapers towards its
        // edges, so a plane through it left a bare wedge along the trailing edge: the deck facing the decal is kept whole, only the
        // edges and the far side are cut. follow: also when the deck lies wholly beyond the plane (a flap on a wing).
        public static Vector4 WholeDeck(Vector4 cut, IList<Vector3> pos, IList<int> tri, Func<int, bool> mine, bool follow)
        {
            Vector3 n = new Vector3(-cut.x, -cut.y, -cut.z);
            float lo = float.MaxValue, hi = float.MinValue, deck = 0, all = 0;
            for (int t = 0; 3 * t + 2 < tri.Count; t++)
            {
                if (!mine(t)) continue;
                Vector3 a = pos[tri[3 * t]], b = pos[tri[3 * t + 1]], c = pos[tri[3 * t + 2]], x = Vector3.Cross(b - a, c - a);
                float area = x.magnitude;
                all += area;
                if (Vector3.Dot(x, n) <= 0.5f * area) continue;
                deck += area;
                float da = Vector3.Dot(a, n), db = Vector3.Dot(b, n), dc = Vector3.Dot(c, n);
                lo = Mathf.Min(lo, Mathf.Min(da, Mathf.Min(db, dc)));
                hi = Mathf.Max(hi, Mathf.Max(da, Mathf.Max(db, dc)));
            }
            if (deck < 0.3f * all || !follow && hi < cut.w) return cut; // a fin seen on its edge, or out of reach
            cut.w = Mathf.Min(cut.w, lo - 0.003f); // 1 cm laid a lip of overhanging tiles round the edge
            return cut;
        }

        // Settings of an object's overlay from the main decal's: pattern, tile size, joint, thickness, texture and the decal's seed
        // carry over, nothing that depends on where the decal sits, how it is turned or how large it is.
        public static TileSettings OverlaySettings(TileSettings m) => new TileSettings
        {
            Shape = m.Shape, TileSize = m.TileSize, AngleDeg = 0, Gap = m.Gap, Thickness = m.Thickness, Width = 1e4f, Height = 1e4f,
            MaxWrapDeg = 180, StraightBorder = false, TileLoss = m.TileLoss, SurfaceOffset = m.SurfaceOffset, BevelWidth = m.BevelWidth,
            BevelDepth = m.BevelDepth, CornerBendDeg = m.CornerBendDeg, FaceBendDeg = m.FaceBendDeg, CurvatureFactor = m.CurvatureFactor,
            UvMode = m.UvMode, AtlasCols = m.AtlasCols, AtlasRows = m.AtlasRows, AtlasRandomRotation = m.AtlasRandomRotation,
            TextureScale = m.TextureScale, TextureAspect = m.TextureAspect, MaxTiles = m.MaxTiles, MaxBins = Math.Min(m.MaxBins, 8),
            BinAngleDeg = Math.Max(m.BinAngleDeg, 24f), ColliderPatchSize = m.ColliderPatchSize, MaxColliders = m.MaxColliders, Seed = m.Seed,
            Unrolled = true, Overlay = true
        };

        // 1.8: visual-only skin over hull bits standing out of a smooth hull (SurfaceIndex.BuildSmoothHull: pipes, ladders, brackets):
        // the faces on the decal's side (wrap, cuts, keep-outs, limited footprint) welded at 0.5 mm, lifted along the welded normals,
        // with untiled UVs (atlas: inside cell 0,0, no joints). No mass, cost, ablator, colliders: CoveredArea 0, no area vectors,
        // token bin areas (glow only). cuts: already turned so the decal's spot is on their kept side. Null if nothing is kept.
        public static PartTiles BuildVisualSkin(Vector3[] pos, int[] tri, int owner, TileSettings s, Vector3 decalN, Vector4[] cuts,
            Vector3 origin = default, Vector3 decalU = default, Vector3 decalV = default)
        {
            if (pos == null || tri == null || tri.Length < 3) return null;
            float cosWrap = Mathf.Cos(s.MaxWrapDeg * Mathf.Deg2Rad);
            Vector3 axis = s.TankAxis.sqrMagnitude > 0.5f ? s.TankAxis.normalized : Vector3.zero;
            bool InBox(Vector3 p) => InKeepOut(s, p);
            // 1.13: cut on the planes and on the edges of a limited area: taken whole by their middles, every other long face of a nose
            // cone stuck out of the cover like an icicle (issue #3)
            var clip = new List<Vector4>(cuts ?? new Vector4[0]);
            if (s.LimitedTank && decalU.sqrMagnitude > 0.5f && decalV.sqrMagnitude > 0.5f)
                foreach (Vector3 d in new[] { decalU, -decalU, decalV, -decalV })
                    clip.Add(new Vector4(d.x, d.y, d.z, -Vector3.Dot(origin, d) - (d == decalU || d == -decalU ? s.Width : s.Height) / 2));
            if (clip.Count > 0)
            {
                var cutPos = new List<Vector3>();
                for (int t = 0; t + 2 < tri.Length; t += 3)
                {
                    var poly = new List<Vector3> { pos[tri[t]], pos[tri[t + 1]], pos[tri[t + 2]] };
                    foreach (Vector4 cp in clip)
                    {
                        var next = new List<Vector3>();
                        for (int i = 0; i < poly.Count; i++)
                        {
                            Vector3 p = poly[i], q = poly[(i + 1) % poly.Count];
                            float dp = Vector3.Dot((Vector3)cp, p) + cp.w, dq = Vector3.Dot((Vector3)cp, q) + cp.w;
                            if (dp <= 0) next.Add(p);
                            if (dp < 0 != dq < 0 && dp != dq) next.Add(Vector3.Lerp(p, q, dp / (dp - dq)));
                        }
                        poly = next;
                    }
                    for (int i = 1; i + 1 < poly.Count; i++) { cutPos.Add(poly[0]); cutPos.Add(poly[i]); cutPos.Add(poly[i + 1]); }
                }
                pos = cutPos.ToArray();
                tri = Enumerable.Range(0, pos.Length).ToArray();
            }
            var keep = new List<int>();
            var weld = new Dictionary<(int, int, int), int>();
            var vn = new List<Vector3>();
            var ids = new List<int>();
            int Weld(Vector3 p, Vector3 n)
            {
                var key = (Mathf.RoundToInt(p.x * 2000), Mathf.RoundToInt(p.y * 2000), Mathf.RoundToInt(p.z * 2000));
                if (!weld.TryGetValue(key, out int id)) { weld[key] = id = vn.Count; vn.Add(Vector3.zero); }
                vn[id] += n;
                return id;
            }
            for (int t = 0; t + 2 < tri.Length; t += 3)
            {
                Vector3 a = pos[tri[t]], b = pos[tri[t + 1]], c = pos[tri[t + 2]];
                Vector3 an = Vector3.Cross(b - a, c - a);
                if (an.sqrMagnitude < 1e-16f) continue;
                Vector3 fn = an.normalized, mid = (a + b + c) / 3;
                Vector3 rad = axis != Vector3.zero ? Vector3.ProjectOnPlane(mid - s.TankCenter, axis) : Vector3.zero;
                rad = rad.sqrMagnitude > 1e-10f ? rad.normalized : fn;
                if (Vector3.Dot(rad, decalN) < cosWrap || Vector3.Dot(fn, rad) <= -0.6f) continue;
                if (InBox(mid)) continue;
                keep.Add(t);
                ids.Add(Weld(a, an)); ids.Add(Weld(b, an)); ids.Add(Weld(c, an));
            }
            if (keep.Count == 0) return null;
            for (int i = 0; i < vn.Count; i++) vn[i] = vn[i].sqrMagnitude > 1e-20f ? vn[i].normalized : decalN;
            float lift = s.SurfaceOffset + Mathf.Min(s.Thickness, 0.006f);
            float PingPong(float x) { float f = x - 2 * Mathf.Floor(x / 2); return f > 1 ? 2 - f : f; }
            bool atlas = s.UvMode == UvMode.Atlas;
            int cols = Math.Max(1, s.AtlasCols), rows = Math.Max(1, s.AtlasRows);
            float scale = atlas ? 1f / Math.Max(s.TileSize, 0.01f) : s.TextureScale > 0 ? 1f / s.TextureScale : 0.5f;
            Vector2 Uv(Vector3 p, Vector3 fn)
            {
                // box projection along the face's dominant axis
                Vector3 f = new Vector3(Math.Abs(fn.x), Math.Abs(fn.y), Math.Abs(fn.z));
                Vector2 q = f.x >= f.y && f.x >= f.z ? new Vector2(p.z, p.y) : f.y >= f.z ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
                q *= scale;
                if (!atlas) return q;
                return new Vector2((0.35f + 0.3f * PingPong(q.x)) / cols, (0.35f + 0.3f * PingPong(q.y)) / rows);
            }
            var acc = new Acc();
            float cosBin = Mathf.Cos(s.BinAngleDeg * Mathf.Deg2Rad);
            int maxBins = Math.Max(1, s.MaxBins);
            for (int i = 0; i < keep.Count; i++)
            {
                int t = keep[i];
                Vector3 a = pos[tri[t]], b = pos[tri[t + 1]], c = pos[tri[t + 2]];
                Vector3 fn = Vector3.Cross(b - a, c - a).normalized;
                int bin = -1;
                float best = -2;
                for (int j = 0; j < acc.BinSum.Count; j++)
                {
                    float d = Vector3.Dot(acc.BinSum[j].normalized, fn);
                    if (d > best) { best = d; bin = j; }
                }
                if (bin < 0 || (best < cosBin && acc.BinSum.Count < maxBins))
                {
                    acc.Bins.Add(new List<int>()); acc.BinSum.Add(Vector3.zero); acc.BinArea.Add(1e-4f);
                    bin = acc.Bins.Count - 1;
                }
                acc.BinSum[bin] += fn;
                int ia = ids[3 * i], ib = ids[3 * i + 1], ic = ids[3 * i + 2];
                int v0 = Add(acc, a + vn[ia] * lift, vn[ia], Uv(a, fn));
                Add(acc, b + vn[ib] * lift, vn[ib], Uv(b, fn));
                Add(acc, c + vn[ic] * lift, vn[ic], Uv(c, fn));
                Tri(acc, acc.Bins[bin], v0, v0 + 1, v0 + 2, fn);
            }
            var bt = new int[acc.Bins.Count][];
            var bn = new Vector3[acc.Bins.Count];
            for (int b = 0; b < bt.Length; b++)
            {
                bt[b] = acc.Bins[b].ToArray();
                bn[b] = acc.BinSum[b].sqrMagnitude > 1e-12f ? acc.BinSum[b].normalized : decalN;
            }
            return new PartTiles
            {
                Owner = owner, Vertices = acc.V.ToArray(), Normals = acc.N.ToArray(), Uvs = acc.Uv.ToArray(),
                BinTriangles = bt, BinNormals = bn, BinAreas = acc.BinArea.ToArray(),
                JointTriangles = new int[0], BackTriangles = new int[0], TileAreaVectors = new Vector3[0], CoveredArea = 0f
            };
        }

        // 1.6 skin overlay (landing gear, intakes; user: "lieber alles zu als alles perfekt gekachelt"): the visible outer skin
        // (as the overlay's: no obstacle, inside wrap/clip, not enclosed) welded by position (1 mm) and lifted along the welded
        // normals by SurfaceOffset + Thickness; walls down to the hull along its open edges (the foot, the intake lip). The tile
        // pattern is projected box-wise in object space (each face along its dominant axis, lattice anchored at the origin) and
        // every face is cut along the cell borders, each piece showing its cell's atlas picture: joints only in the texture, no
        // gaps anywhere, seams where the projection axis changes. Every piece stays on its face's owner (moving gear parts).
        private TileResult RunSkin(TileResult result, List<TileOutline> outlines)
        {
            Vector3 lo = Vector3.one * float.MaxValue, hi = Vector3.one * float.MinValue;
            for (int k = 0; k < surface.TriangleSlots; k++)
                if (wrapIn[k] && surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out _, out _))
                {
                    lo = Vector3.Min(lo, Vector3.Min(a, Vector3.Min(b, c)));
                    hi = Vector3.Max(hi, Vector3.Max(a, Vector3.Max(b, c)));
                }
            if (lo.x > hi.x) return result;
            enclosedReach = Math.Max(0.5f, 1.1f * (hi - lo).magnitude);
            var keep = new List<(Vector3 a, Vector3 b, Vector3 c, int owner)>();
            var ids = new List<int>();
            var vp = new List<Vector3>();
            var vn = new List<Vector3>();
            var welded = new Dictionary<(int, int, int), int>();
            int Weld(Vector3 p, Vector3 normal)
            {
                var key = (Mathf.RoundToInt(p.x * 10000), Mathf.RoundToInt(p.y * 10000), Mathf.RoundToInt(p.z * 10000));
                if (!welded.TryGetValue(key, out int id))
                {
                    welded[key] = id = vp.Count;
                    vp.Add(p);
                    vn.Add(Vector3.zero);
                }
                vn[id] += normal;
                return id;
            }
            // Exact clip classification for skin polygons (model has ~1k tris, so exact RegionDist is < 2 ms and avoids grid clamping edge cases)
            bool ExactInClip(Vector3 p)
            {
                if (cuts != null)
                    foreach (Vector4 c in cuts)
                        if (c.x * p.x + c.y * p.y + c.z * p.z + c.w > 1e-4f) return false;
                if (!HasClip) return true;
                if (S.ClipPlanes != null)
                    foreach (Vector4 c in S.ClipPlanes)
                        if (c.x * p.x + c.y * p.y + c.z * p.z + c.w <= 1e-4f) return true;
                if (S.Regions != null)
                    foreach (CoverRegion r in S.Regions)
                        if (RegionDist(r, p, out _) <= 1e-4f) return true;
                return false;
            }
            for (int k = 0; k < surface.TriangleSlots; k++)
            {
                if (!wrapIn[k] || !surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out int owner)) continue;
                // Stack end faces are covered by their neighbour. Retain the exposed nose cap.
                if (!S.Overlay && !S.OwnEnds && Vector3.Dot(n, S.TankAxis) < -0.999f) continue;
                if (!S.Overlay && !S.OwnEnds && !HasClip && Vector3.Dot(n, S.TankAxis) > 0.999f) continue;
                // 1.12.3: a shielded port's dome (FillHull overlay) sits inside its base's shroud, so the ray test called every face
                // enclosed; only its inner side (turned towards the port's origin) is no skin there
                if (S.Overlay && !S.GearSkin && (S.FillHull ? Vector3.Dot(n, (a + b + c) / 3 - origin) < 0 : Enclosed(a, b, c, n))) continue;
                // Hull skins skip faces looking into the part itself (e.g. docking port tunnel, internal cockpit faces)
                if (!S.Overlay &&
                    surface.Raycast((a+b+c)/3 + n * 0.01f, n, 0.5f, -1.01f, out SurfaceHit inner, false) && !Obstacle(inner.Owner)) continue;
                foreach (var piece in SkinPolygons(a, b, c))
                {
                    Vector3 mid = Vector3.zero;
                    foreach (Vector3 p in piece) mid += p;
                    mid /= piece.Count;
                    if (!ExactInClip(mid) || InKeepOut(mid) || (S.LimitedTank && !Inside(mid, 0))) continue;
                    for (int j = 1; j + 1 < piece.Count; j++)
                    {
                        Vector3 an = Vector3.Cross(piece[j]-piece[0], piece[j+1]-piece[0]);
                        if (an.sqrMagnitude < 1e-16f) continue;
                        keep.Add((piece[0], piece[j], piece[j+1], owner));
                        ids.Add(Weld(piece[0], an)); ids.Add(Weld(piece[j], an)); ids.Add(Weld(piece[j+1], an));
                    }
                }
            }
            if (keep.Count == 0) return result;
            result.OnSurface = true;
            // Keep the closed-pose normals continuous, but give both moving doors
            // a wall along the seam that becomes exposed as they open.
            var edgeUse = new Dictionary<(int owner, int a, int b), int>();
            for (int i = 0; i < ids.Count; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    int p = ids[i + e], q = ids[i + (e + 1) % 3];
                    var key = (keep[i / 3].owner, Math.Min(p, q), Math.Max(p, q));
                    edgeUse[key] = (edgeUse.TryGetValue(key, out int u0) ? u0 : 0) + 1;
                }
            bool[] lip = null;
            if (S.IntakeSkin)
            {
                lip = new bool[vp.Count];
                foreach (var edge in edgeUse)
                    if (edge.Value == 1) lip[edge.Key.a] = lip[edge.Key.b] = true;
            }
            // 1.9 ceramicAll: a thin conformal coat (no tiles to match), so handrails and trims do not balloon
            float lift = S.SurfaceOffset + (S.CeramicSideDeg >= 89.5f ? Math.Min(S.Thickness, 0.005f) : S.Thickness);
            var top = new Vector3[vp.Count];
            for (int i = 0; i < vp.Count; i++)
            {
                vn[i] = vn[i].sqrMagnitude > 1e-20f ? vn[i].normalized : Vector3.up;
                Vector3 nLift = vn[i];
                // Keep vertices on a stack cut plane flush with that plane so no gap opens at the part seam
                if (!S.Overlay && cuts != null)
                {
                    foreach (Vector4 cp in cuts)
                    {
                        var cn = new Vector3(cp.x, cp.y, cp.z);
                        if (Mathf.Abs(Vector3.Dot(cn, vp[i]) + cp.w) < 0.005f)
                        {
                            Vector3 proj = nLift - cn * Vector3.Dot(nLift, cn);
                            if (proj.sqrMagnitude > 1e-6f) nLift = proj.normalized;
                        }
                    }
                }
                // Taper a raised intake cover down to its exposed lip so the thick
                // sidewalls do not protrude across a small duct.
                float height = lip != null && lip[i] ? Math.Min(lift, 0.018f) : lift;
                top[i] = vp[i] + nLift * height;
            }

            var accs = new Dictionary<int, Acc>();
            var order = new List<int>();
            float cosBin = Mathf.Cos(S.BinAngleDeg * Mathf.Deg2Rad);
            int maxBins = Math.Max(1, S.MaxBins);
            var cellTile = new Tile();
            var mappedCells = new HashSet<(int owner, int a, int b, bool end)>();
            float det = pat.E1.x * pat.E2.y - pat.E1.y * pat.E2.x;
            var poly = new List<Vector2>();
            var next = new List<Vector2>();
            Vector3 size = hi - lo;
            // 1.13: a service bay's door carries its hull's axis (chart about its own middle: skewed tiles on the facet at the hinge)
            bool round = S.TankAxis != Vector3.zero;
            bool dome = S.Overlay && S.FillHull; // the closed shield of a docking port, +y = its axis
            Vector3 axis = dome ? Vector3.up : !S.Overlay || round ? S.TankAxis.normalized :
                size.y >= size.x && size.y >= size.z ? Vector3.up : size.x >= size.z ? Vector3.right : Vector3.forward;
            Vector3 center = dome ? new Vector3(0, lo.y, 0) : S.Overlay && !round ? (lo + hi) / 2 : S.TankCenter;
            Vector3 front = Vector3.ProjectOnPlane(S.Overlay ? S.WrapN : decalN, axis).normalized;
            if (front.sqrMagnitude < 0.5f) front = Tangent(Math.Abs(axis.x) < 0.8f ? Vector3.right : Vector3.up, axis);
            Vector3 lateral = Vector3.Cross(axis, front).normalized;
            // 1.6.2 chart: round about the axis by ARC LENGTH of the hull's outline (max radius per 1 deg), so tiles keep their size
            // on flat Mk2 bellies and narrow intake flanks (angle alone stretched them sideways); the outline length is rounded to
            // whole tiles, so the chart closes without a seam. Flat objects (fins, winglets, flaps: thinnest extent under 0.3 of the
            // middle one) are projected straight through their thin axis instead.
            const int Nb = 360;
            var rim = new float[Nb];
            void RimAt(Vector3 q)
            {
                Vector3 d = q - center;
                float ang = Mathf.Atan2(Vector3.Dot(d, lateral), Vector3.Dot(d, front));
                int bi = Mathf.Clamp(Mathf.FloorToInt((ang + Mathf.PI) / (2 * Mathf.PI) * Nb), 0, Nb - 1);
                rim[bi] = Math.Max(rim[bi], Vector3.ProjectOnPlane(d, axis).magnitude);
            }
            foreach (var (ka, kb, kc, _) in keep) // edges sampled densely: large flat faces have their corners far apart
                foreach (var (e0, e1) in new[] { (ka, kb), (kb, kc), (kc, ka) })
                {
                    int ns = Mathf.Clamp(Mathf.CeilToInt((e1 - e0).magnitude / (0.25f * s)), 1, 200);
                    for (int i = 0; i <= ns; i++) RimAt(Vector3.Lerp(e0, e1, (float)i / ns));
                }
            float rMax = rim.Max();
            if (rMax <= 0) for (int bi = 0; bi < Nb; bi++) rim[bi] = 1;
            for (int pass = 0; pass < Nb && rim.Contains(0f); pass++) // empty bins: from their neighbours
            {
                var was = (float[])rim.Clone();
                for (int bi = 0; bi < Nb; bi++)
                    if (was[bi] == 0) rim[bi] = Math.Max(was[(bi + Nb - 1) % Nb], was[(bi + 1) % Nb]);
            }
            for (int pass = 0; pass < 2; pass++) // smoothed (+-3 deg): a jagged outline would lengthen the arc
            {
                var was = (float[])rim.Clone();
                for (int bi = 0; bi < Nb; bi++)
                {
                    float sum = 0;
                    for (int j = -3; j <= 3; j++) sum += was[(bi + j + Nb) % Nb];
                    rim[bi] = sum / 7;
                }
            }
            var arc = new float[Nb + 1];
            float dTh = 2 * Mathf.PI / Nb;
            for (int bi = 0; bi < Nb; bi++)
            {
                float r0 = rim[bi], r1 = rim[(bi + 1) % Nb];
                arc[bi + 1] = arc[bi] + Mathf.Sqrt(0.25f * (r0 + r1) * (r0 + r1) * dTh * dTh + (r1 - r0) * (r1 - r0));
            }
            float period = Math.Max(3, Mathf.RoundToInt(arc[Nb] / s)) * s, arcScale = period / Math.Max(arc[Nb], 1e-6f);
            float ArcAt(float th) // th any angle (unwrapped), arc length from -pi
            {
                float f = (th + Mathf.PI) / dTh;
                int turns = Mathf.FloorToInt(f / Nb);
                f -= turns * Nb;
                int bi = Mathf.Clamp(Mathf.FloorToInt(f), 0, Nb - 1);
                return Mathf.Lerp(arc[bi], arc[bi + 1], f - bi) + turns * arc[Nb];
            }
            float RimAtAngle(float th)
            {
                float f = (th + Mathf.PI) / dTh - 0.5f;
                int b0 = Mathf.FloorToInt(f);
                float w = f - b0;
                return Mathf.Lerp(rim[((b0 % Nb) + Nb) % Nb], rim[(((b0 + 1) % Nb) + Nb) % Nb], w);
            }
            float arc0 = ArcAt(0);
            // x: arc length from the front meridian, scaled by the local radius over the outline's (a tapering nose or the round end
            // of an adapter keeps its tile size instead of fanning out); thRef: the angle of the triangle's first corner, so a
            // triangle across the back seam stays in one piece
            Vector2 Map(Vector3 p, ref float thRef, bool first)
            {
                Vector3 d = p - center;
                float th = Mathf.Atan2(Vector3.Dot(d, lateral), Vector3.Dot(d, front));
                if (first) thRef = th;
                else th += Mathf.Round((thRef - th) / (2 * Mathf.PI)) * 2 * Mathf.PI;
                float ratio = Mathf.Clamp(Vector3.ProjectOnPlane(d, axis).magnitude / Math.Max(RimAtAngle(th), 1e-4f), 0.05f, 1.5f);
                return new Vector2((ArcAt(th) - arc0) * arcScale * ratio, Vector3.Dot(d, axis));
            }
            int thin = -1, wide = -1;
            if (S.Overlay && !round && !dome)
            {
                int[] byExtent = new[] { 0, 1, 2 }.OrderBy(i => size[i]).ToArray();
                if (size[byExtent[0]] < 0.3f * size[byExtent[1]]) { thin = byExtent[0]; wide = byExtent[2]; }
            }
            // 1.13: a ball tank: one chart straight round the decal's side (and one round the back), no seams at its poles
            bool ball = S.OwnEnds && Vector3.Dot(hi - lo, new Vector3(Math.Abs(axis.x), Math.Abs(axis.y), Math.Abs(axis.z))) < 2.6f * rMax;
            Vector2 Ball(Vector3 p, bool back)
            {
                Vector3 d = p - center;
                var side = new Vector2(Vector3.Dot(d, lateral), Vector3.Dot(d, axis));
                return side.normalized * (rMax * Mathf.Atan2(side.magnitude, Vector3.Dot(d, back ? -front : front)));
            }
            // 1.13: a docking port's shield: one chart from its tip outwards by the way along the hull, so the tiles keep their size all
            // round (laid on from the side they were drawn out into long splinters on both flanks)
            var domeWay = new float[91]; // per degree from the axis
            if (dome)
            {
                float From(Vector3 d) => Mathf.Atan2(Vector3.ProjectOnPlane(d, axis).magnitude, Vector3.Dot(d, axis)) * Mathf.Rad2Deg;
                var far = new float[91];
                foreach (var (ka, kb, kc, _) in keep)
                    foreach (var (e0, e1) in new[] { (ka, kb), (kb, kc), (kc, ka) })
                        for (int i = 0; i <= 20; i++)
                        {
                            Vector3 d = Vector3.Lerp(e0, e1, i / 20f) - center;
                            int k = Mathf.Clamp(Mathf.RoundToInt(From(d)), 0, 90);
                            far[k] = Math.Max(far[k], d.magnitude);
                        }
                for (int k = 1; k <= 90; k++) if (far[k] == 0) far[k] = far[k - 1];
                for (int k = 89; k >= 0; k--) if (far[k] == 0) far[k] = far[k + 1];
                Vector2 At(int k) => new Vector2(Mathf.Sin(k * Mathf.Deg2Rad), Mathf.Cos(k * Mathf.Deg2Rad)) * far[k];
                for (int k = 1; k <= 90; k++) domeWay[k] = domeWay[k - 1] + (At(k) - At(k - 1)).magnitude;
            }
            Vector2 Dome(Vector3 p)
            {
                Vector3 d = p - center;
                var side = new Vector2(Vector3.Dot(d, lateral), Vector3.Dot(d, front));
                float deg = Mathf.Clamp(Mathf.Atan2(side.magnitude, Vector3.Dot(d, axis)) * Mathf.Rad2Deg, 0, 89.99f);
                return side.normalized * Mathf.Lerp(domeWay[(int)deg], domeWay[(int)deg + 1], deg - (int)deg);
            }
            Vector3 Unit(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
            for (int i = 0; i < keep.Count; i++)
            {
                var (a, b, c, o) = keep[i];
                Vector3 fn = Vector3.Cross(b - a, c - a);
                float area = 0.5f * fn.magnitude;
                fn.Normalize();
                if (!accs.TryGetValue(o, out Acc acc)) { accs[o] = acc = new Acc(); order.Add(o); }
                int bin = -1;
                float bestDot = -2;
                for (int j = 0; j < acc.BinSum.Count; j++)
                {
                    float d = Vector3.Dot(acc.BinSum[j].normalized, fn);
                    if (d > bestDot) { bestDot = d; bin = j; }
                }
                if (bin < 0 || (bestDot < cosBin && acc.BinSum.Count < maxBins))
                {
                    acc.Bins.Add(new List<int>()); acc.BinSum.Add(Vector3.zero); acc.BinArea.Add(0);
                    bin = acc.Bins.Count - 1;
                }
                acc.BinSum[bin] += fn * area;
                acc.BinArea[bin] += area;
                acc.AreaVecs.Add(fn * area);
                acc.Covered += area;
                result.CoveredArea += area;

                List<int> tris = acc.Bins[bin];
                int ia = ids[3 * i], ib = ids[3 * i + 1], ic = ids[3 * i + 2];
                Vector2 pa, pb, pc;
                bool endChart;
                if (thin >= 0)
                {
                    // flat object: both broad faces straight through the thin axis, the narrow rim along its own side
                    Vector3 tn = Unit(thin), e1 = Unit(wide), e2 = Unit(3 - thin - wide);
                    endChart = Math.Abs(Vector3.Dot(fn, tn)) < 0.35f;
                    Vector3 cx = !endChart ? e1 : Math.Abs(Vector3.Dot(fn, e1)) > Math.Abs(Vector3.Dot(fn, e2)) ? e2 : e1, cy = !endChart ? e2 : tn;
                    pa = new Vector2(Vector3.Dot(a, cx), Vector3.Dot(a, cy));
                    pb = new Vector2(Vector3.Dot(b, cx), Vector3.Dot(b, cy));
                    pc = new Vector2(Vector3.Dot(c, cx), Vector3.Dot(c, cy));
                }
                else if (dome)
                {
                    endChart = false;
                    pa = Dome(a); pb = Dome(b); pc = Dome(c);
                }
                else if (ball)
                {
                    endChart = Vector3.Dot((a + b + c) / 3 - center, front) < -0.5f * rMax;
                    pa = Ball(a, endChart); pb = Ball(b, endChart); pc = Ball(c, endChart);
                }
                else
                {
                    float thA = 0;
                    // Upper nose on tapered cockpit covers (opposite the belly meridian): flat top chart avoids azimuthal shear
                    // where (ArcAt(+-pi) - arc0) * ratio would otherwise drag tiles diagonally as the nose narrows.
                    bool topChart = !S.Overlay && HasClip && Math.Abs(Vector3.Dot(fn, axis)) <= 0.7f && Vector3.Dot(fn, front) < -0.2f;
                    if (topChart)
                    {
                        endChart = true;
                        pa = new Vector2(Vector3.Dot(a - center, lateral), Vector3.Dot(a - center, axis));
                        pb = new Vector2(Vector3.Dot(b - center, lateral), Vector3.Dot(b - center, axis));
                        pc = new Vector2(Vector3.Dot(c - center, lateral), Vector3.Dot(c - center, axis));
                    }
                    else
                    {
                        pa = Map(a, ref thA, true); pb = Map(b, ref thA, false); pc = Map(c, ref thA, false);
                        // caps (faces turned more than 45 deg towards the axis): one flat chart across the axis, continuous over the cap
                        // (the round chart fanned out there into ever thinner wedges)
                        endChart = Math.Abs(Vector3.Dot(fn, axis)) > 0.7f || Math.Abs((pb.x-pa.x)*(pc.y-pa.y)-(pc.x-pa.x)*(pb.y-pa.y)) < 1e-8f;
                        if (endChart)
                        {
                            pa = new Vector2(Vector3.Dot(a - center, lateral), Vector3.Dot(a - center, front));
                            pb = new Vector2(Vector3.Dot(b - center, lateral), Vector3.Dot(b - center, front));
                            pc = new Vector2(Vector3.Dot(c - center, lateral), Vector3.Dot(c - center, front));
                        }
                    }
                }
                float d2 = (pb.x - pa.x) * (pc.y - pa.y) - (pb.y - pa.y) * (pc.x - pa.x);
                if (Math.Abs(d2) > 1e-12f)
                {
                    Vector2 mn = Vector2.Min(pa, Vector2.Min(pb, pc)), mx = Vector2.Max(pa, Vector2.Max(pb, pc));
                    // lattice range: (x, y) = E1 la + E2 lb
                    int la0 = int.MaxValue, la1 = int.MinValue, lb0 = int.MaxValue, lb1 = int.MinValue;
                    foreach (Vector2 q in new[] { mn, mx, new Vector2(mn.x, mx.y), new Vector2(mx.x, mn.y) })
                    {
                        float fa = (q.x * pat.E2.y - q.y * pat.E2.x) / det, fb = (pat.E1.x * q.y - pat.E1.y * q.x) / det;
                        la0 = Math.Min(la0, Mathf.FloorToInt(fa) - 1); la1 = Math.Max(la1, Mathf.CeilToInt(fa) + 1);
                        lb0 = Math.Min(lb0, Mathf.FloorToInt(fb) - 1); lb1 = Math.Max(lb1, Mathf.CeilToInt(fb) + 1);
                    }
                    for (int la = la0; la <= la1; la++)
                        for (int lb = lb0; lb <= lb1; lb++)
                        {
                            Vector2 cc = pat.Position(la, lb);
                            if (cc.x < mn.x - s || cc.y < mn.y - s || cc.x > mx.x + s || cc.y > mx.y + s) continue;
                            poly.Clear(); poly.Add(pa); poly.Add(pb); poly.Add(pc);
                            foreach (TilePattern.Edge e in pat.Edges)
                            {
                                next.Clear();
                                for (int k = 0; k < poly.Count; k++)
                                {
                                    Vector2 p = poly[k], q = poly[(k + 1) % poly.Count];
                                    float dp = Vector2.Dot(p - cc, e.Normal) - e.H, dq = Vector2.Dot(q - cc, e.Normal) - e.H;
                                    if (dp <= 0) next.Add(p);
                                    if ((dp < 0) != (dq < 0) && dp != dq) next.Add(Vector2.Lerp(p, q, dp / (dp - dq)));
                                }
                                var sw = poly; poly = next; next = sw;
                                if (poly.Count < 3) break;
                            }
                            if (poly.Count < 3) continue;
                            mappedCells.Add((o, la, lb, endChart));
                            cellTile.A = la; cellTile.B = lb;
                            int i0 = acc.V.Count;
                            foreach (Vector2 p in poly)
                            {
                                float wb = ((p.x - pa.x) * (pc.y - pa.y) - (p.y - pa.y) * (pc.x - pa.x)) / d2;
                                float wc = ((pb.x - pa.x) * (p.y - pa.y) - (pb.y - pa.y) * (p.x - pa.x)) / d2, wa = 1 - wb - wc;
                                Add(acc, top[ia] * wa + top[ib] * wb + top[ic] * wc, (vn[ia] * wa + vn[ib] * wb + vn[ic] * wc).normalized, Uv(cellTile, p - cc));
                            }
                            for (int k = 1; k + 1 < poly.Count; k++) Tri(acc, tris, i0, i0 + k, i0 + k + 1, fn);
                        }
                }
                // walls down to the hull along open edges (plain: the middle of one atlas cell)
                Vector3 mid = (a + b + c) / 3;
                cellTile.A = cellTile.B = 0;
                Vector2 plain = Uv(cellTile, Vector2.zero);
                for (int e = 0; e < 3; e++)
                {
                    int p = ids[3 * i + e], q = ids[3 * i + (e + 1) % 3];
                    if (edgeUse[(o, Math.Min(p, q), Math.Max(p, q))] > 1) continue;
                    Vector3 outward = Vector3.Cross(vp[q] - vp[p], fn);
                    if (Vector3.Dot(outward, vp[p] - mid) < 0) outward = -outward;
                    outward.Normalize();
                    int w0 = Add(acc, top[p], outward, plain);
                    Add(acc, top[q], outward, plain);
                    // 1.9: the foot splays out by half the lift, closing hairline seams to the neighbour skin (bay door / frame)
                    // Close the foot without widening into the duct at large thickness.
                    float flare = S.IntakeSkin ? Math.Min(0.5f * lift, 0.014f) : 0.5f * lift;
                    if (S.Inward != null && o >= 0 && o < S.Inward.Length && S.Inward[o]) flare = Math.Min(flare, 0.012f);
                    Add(acc, vp[p] + outward * flare, outward, plain);
                    Add(acc, vp[q] + outward * flare, outward, plain);
                    Tri(acc, tris, w0, w0 + 1, w0 + 3, outward);
                    Tri(acc, tris, w0, w0 + 3, w0 + 2, outward);
                }
                outlines?.Add(new TileOutline
                {
                    A = i, B = 0, Owner = o, Virtual = true, Center = mid, N = fn, TopPoint = mid + fn * lift,
                    Outline = new[] { top[ia], top[ib], top[ic] }, Hull = new[] { a, b, c }, Area = area
                });
            }
            result.TileCount = mappedCells.Count;
            result.Parts = new PartTiles[order.Count];
            for (int i = 0; i < order.Count; i++)
            {
                Acc a = accs[order[i]];
                var bn = new Vector3[a.BinSum.Count];
                for (int b = 0; b < bn.Length; b++) bn[b] = a.BinSum[b].sqrMagnitude > 1e-12f ? a.BinSum[b].normalized : decalN;
                var bt = new int[a.Bins.Count][];
                for (int b = 0; b < bt.Length; b++) bt[b] = a.Bins[b].ToArray();
                result.Parts[i] = new PartTiles
                {
                    Owner = order[i], Vertices = a.V.ToArray(), Normals = a.N.ToArray(), Uvs = a.Uv.ToArray(),
                    BinTriangles = bt, BinNormals = bn, BinAreas = a.BinArea.ToArray(),
                    JointTriangles = a.Joint.ToArray(), BackTriangles = a.Back.ToArray(),
                    TileAreaVectors = a.AreaVecs.ToArray(), CoveredArea = a.Covered
                };
            }
            if (S.MaxColliders > 0 && (!S.Overlay || !S.GearSkin))
            {
                // 1.12.1: thin, normal- and depth-clustered exterior collider boxes (never protruding into cavities or corners).
                float cosCol = Mathf.Cos(20f * Mathf.Deg2Rad);
                float maxThick = Math.Max(lift + 0.03f, 0.05f);
                var boxes = new List<Box>();
                foreach (var patchGroup in keep.GroupBy(t => (t.owner, Mathf.FloorToInt((t.a.x + t.b.x + t.c.x) / 3),
                    Mathf.FloorToInt((t.a.y + t.b.y + t.c.y) / 3), Mathf.FloorToInt((t.a.z + t.b.z + t.c.z) / 3))))
                {
                    int ownerId = patchGroup.Key.owner;
                    if (S.Inward != null && ownerId >= 0 && ownerId < S.Inward.Length && S.Inward[ownerId]) continue;
                    var clusters = new List<(Vector3 nSum, Vector3 pSum, List<(Vector3 a, Vector3 b, Vector3 c)> tris)>();
                    foreach (var t in patchGroup)
                    {
                        Vector3 fn = Vector3.Cross(t.b - t.a, t.c - t.a);
                        float mag = fn.magnitude;
                        if (mag < 1e-8f) continue;
                        Vector3 unitN = fn / mag;
                        Vector3 mid = (t.a + t.b + t.c) * (1f / 3f);
                        int best = -1;
                        float bestDot = cosCol;
                        for (int ci = 0; ci < clusters.Count; ci++)
                        {
                            Vector3 cn = clusters[ci].nSum.normalized;
                            float d = Vector3.Dot(unitN, cn);
                            if (d >= bestDot && Mathf.Abs(Vector3.Dot(mid - clusters[ci].pSum / clusters[ci].tris.Count, cn)) <= maxThick * 0.75f)
                            { bestDot = d; best = ci; }
                        }
                        if (best < 0) clusters.Add((fn, mid, new List<(Vector3, Vector3, Vector3)> { (t.a, t.b, t.c) }));
                        else
                        {
                            var cl = clusters[best];
                            cl.tris.Add((t.a, t.b, t.c));
                            clusters[best] = (cl.nSum + fn, cl.pSum + mid, cl.tris);
                        }
                    }
                    foreach (var cl in clusters)
                    {
                        Vector3 normal = cl.nSum.sqrMagnitude > 1e-12f ? cl.nSum.normalized : decalN;
                        Vector3 up = Tangent(Math.Abs(normal.y) < 0.8f ? Vector3.up : Vector3.right, normal);
                        Vector3 right = Vector3.Cross(up, normal);
                        var items = new List<Vector3[]>(cl.tris.Count);
                        var triPolys = new List<(List<Vector2> poly, Vector2 lo, Vector2 hi)>(cl.tris.Count);
                        const float skinTol = 0.015f;
                        Vector2 gLo = Vector2.one * float.MaxValue, gHi = Vector2.one * float.MinValue;
                        foreach (var (ta, tb, tc) in cl.tris)
                        {
                            items.Add(new[] { ta, tb, tc });
                            var f3 = new List<Vector2>(3)
                            {
                                new Vector2(Vector3.Dot(ta, right), Vector3.Dot(ta, up)),
                                new Vector2(Vector3.Dot(tb, right), Vector3.Dot(tb, up)),
                                new Vector2(Vector3.Dot(tc, right), Vector3.Dot(tc, up))
                            };
                            List<Vector2> triPoly = ColliderHull.Hull(f3);
                            if (triPoly.Count < 3) continue;
                            Vector2 plo = triPoly[0], phi = triPoly[0];
                            foreach (Vector2 p in triPoly) { plo = Vector2.Min(plo, p); phi = Vector2.Max(phi, p); }
                            plo -= Vector2.one * skinTol; phi += Vector2.one * skinTol;
                            triPolys.Add((triPoly, plo, phi));
                            gLo = Vector2.Min(gLo, plo); gHi = Vector2.Max(gHi, phi);
                        }
                        List<List<int>> pieces;
                        if (items.Count <= 1 || triPolys.Count == 0)
                        {
                            pieces = new List<List<int>> { Enumerable.Range(0, items.Count).ToList() };
                        }
                        else
                        {
                            float pCell = Math.Max(s, 0.05f);
                            int gw = Math.Max(1, Mathf.CeilToInt((gHi.x - gLo.x) / pCell));
                            int gh = Math.Max(1, Mathf.CeilToInt((gHi.y - gLo.y) / pCell));
                            if ((long)gw * gh > 4096)
                            {
                                pCell = Mathf.Sqrt(Math.Max((gHi.x - gLo.x) * (gHi.y - gLo.y), 1e-6f) / 2048f);
                                gw = Math.Max(1, Mathf.CeilToInt((gHi.x - gLo.x) / pCell));
                                gh = Math.Max(1, Mathf.CeilToInt((gHi.y - gLo.y) / pCell));
                            }
                            var buckets = new List<int>[gw * gh];
                            for (int pi = 0; pi < triPolys.Count; pi++)
                            {
                                var (_, plo, phi) = triPolys[pi];
                                int cx0 = Mathf.Clamp((int)((plo.x - gLo.x) / pCell), 0, gw - 1), cx1 = Mathf.Clamp((int)((phi.x - gLo.x) / pCell), 0, gw - 1);
                                int cy0 = Mathf.Clamp((int)((plo.y - gLo.y) / pCell), 0, gh - 1), cy1 = Mathf.Clamp((int)((phi.y - gLo.y) / pCell), 0, gh - 1);
                                for (int cy = cy0; cy <= cy1; cy++)
                                    for (int cx = cx0; cx <= cx1; cx++)
                                    {
                                        int bi = cy * gw + cx;
                                        if (buckets[bi] == null) buckets[bi] = new List<int>(4);
                                        buckets[bi].Add(pi);
                                    }
                            }
                            bool Covered(Vector2 q)
                            {
                                int cx = (int)((q.x - gLo.x) / pCell), cy = (int)((q.y - gLo.y) / pCell);
                                if (cx < 0 || cy < 0 || cx >= gw || cy >= gh) return false;
                                List<int> list = buckets[cy * gw + cx];
                                if (list == null) return false;
                                for (int bi = 0; bi < list.Count; bi++)
                                {
                                    var (spoly, plo, phi) = triPolys[list[bi]];
                                    if (q.x >= plo.x && q.y >= plo.y && q.x <= phi.x && q.y <= phi.y && ColliderHull.Distance(spoly, q) <= skinTol) return true;
                                }
                                return false;
                            }
                            pieces = ColliderHull.Split(items, right, up, Covered, Math.Max(0.5f * s, 0.03f));
                        }
                        foreach (List<int> piece in pieces)
                        {
                            Vector3 min = Vector3.one * float.MaxValue, max = -min;
                            var flat = new List<Vector2>(piece.Count * 3);
                            foreach (int idx in piece)
                            {
                                var (ta, tb, tc) = cl.tris[idx];
                                foreach (Vector3 p in new[] { ta, tb, tc })
                                {
                                    var q = new Vector3(Vector3.Dot(p, right), Vector3.Dot(p, up), Vector3.Dot(p, normal));
                                    min = Vector3.Min(min, q); max = Vector3.Max(max, q);
                                    flat.Add(new Vector2(q.x, q.y));
                                }
                            }
                            max.z += lift;
                            if (max.z - min.z > maxThick) min.z = max.z - maxThick;
                            Vector3 mid = (min + max) * 0.5f;
                            List<Vector2> ring = ColliderHull.Hull(flat);
                            ColliderHull.Simplify(ring, ColliderHull.MaxRing);
                            boxes.Add(new Box
                            {
                                Center = right * mid.x + up * mid.y + normal * mid.z,
                                Up = up,
                                Forward = normal,
                                Size = Vector3.Max(max - min, Vector3.one * 0.005f),
                                Owner = ownerId,
                                Hull = ring.Count >= 3 ? ColliderHull.Prism(ring, Vector3.zero, right, up, normal, min.z, max.z) : null
                            });
                        }
                    }
                }
                result.Colliders = boxes.Take(Math.Max(1, S.MaxColliders)).ToArray();
            }
            else result.Colliders = new Box[0];
            return result;
        }

        // Partition a model face at actual mask edges. Classifying the resulting convex pieces
        // preserves sharp steps, holes and unions even when several edges cross the same triangle.
        // stitch: the pieces share their corners with those of the faces beside them, for a welded skin (see Stitch); made: collects the corners the
        // keep-outs made.
        private List<List<Vector3>> SkinPolygons(Vector3 a, Vector3 b, Vector3 c, Vector4[] extra = null, bool stitch = true, List<Vector3> made = null)
        {
            if (stitch && S.KeepOut != null) made = made ?? new List<Vector3>();
            bool carving = false;
            var pieces = new List<List<Vector3>> { new List<Vector3> { a,b,c } };
            void Split(Vector3 normal, float w, float tol = 0.00001f)
            {
                for (int j = pieces.Count - 1; j >= 0; j--)
                {
                    var poly = pieces[j];
                    float lo = float.MaxValue, hi = -lo;
                    foreach (var p in poly) { float d = Vector3.Dot(normal,p)+w; lo = Math.Min(lo,d); hi = Math.Max(hi,d); }
                    if (lo >= -tol || hi <= tol) continue;
                    var pos = new List<Vector3>(); var neg = new List<Vector3>();
                    for (int k=0;k<poly.Count;k++)
                    {
                        var p=poly[k]; var q=poly[(k+1)%poly.Count];
                        float dp=Vector3.Dot(normal,p)+w, dq=Vector3.Dot(normal,q)+w;
                        if(dp>=0) pos.Add(p);
                        if(dp<=0) neg.Add(p);
                        if(dp*dq<0) { var v=Vector3.Lerp(p,q,dp/(dp-dq)); pos.Add(v); neg.Add(v); if (carving) made?.Add(v); }
                    }
                    pieces[j]=neg; pieces.Add(pos);
                }
            }
            void Planes(Vector4[] planes) { if (planes != null) foreach (var plane in planes) Split((Vector3)plane,plane.w); }
            // 1.13: a stack or height cut within 2 mm of a mesh edge is that edge: the slivers it cut off left short border segments
            // pointing askew (wavy, torn RCC at the foot of nose cones, torn tiles beside it on tanks)
            if (cuts != null) foreach (Vector4 plane in cuts) Split(plane, plane.w, 0.002f);
            Planes(S.ClipPlanes); Planes(S.CeramicPlanes); Planes(extra);
            if (S.LimitedTank)
            {
                foreach (int sign in new[] {-1,1}) { Split(sign*decalU,-Vector3.Dot(origin,sign*decalU)-S.Width/2); Split(sign*decalV,-Vector3.Dot(origin,sign*decalV)-S.Height/2); }
            }
            if (S.Regions != null) foreach (var region in S.Regions)
            {
                Planes(region.Domain);
                Vector2 Chart(Vector3 p) => new Vector2(Vector3.Dot(region.A,p-region.O),Vector3.Dot(region.B,p-region.O));
                Vector2 lower=Vector2.Min(Chart(a),Vector2.Min(Chart(b),Chart(c))), upper=Vector2.Max(Chart(a),Vector2.Max(Chart(b),Chart(c)));
                foreach (var loop in region.Loops) for (int k=0;k<loop.Length;k++)
                {
                    var p=loop[k];var q=loop[(k+1)%loop.Length];
                    if((q-p).sqrMagnitude < 1e-12f || Math.Max(p.x,q.x)<lower.x || Math.Min(p.x,q.x)>upper.x || Math.Max(p.y,q.y)<lower.y || Math.Min(p.y,q.y)>upper.y) continue;
                    Vector3 normal=((q.y-p.y)*region.A-(q.x-p.x)*region.B).normalized;
                    Split(normal,-Vector3.Dot(normal,region.O+p.x*region.A+p.y*region.B));
                }
            }
            // 1.13: keep-outs are carved out along their outline (box, window, ball as a 16-sided hole), and only where the face reaches them:
            // every plane used to cut every face of the hull right through
            carving = true;
            for (int i = 0; S.KeepOut != null && i + 3 < S.KeepOut.Length && pieces.Count > 0; i += 4)
            {
                Vector3 mid = S.KeepOut[i];
                bool beside = false;
                for (int k = 1; k <= 3 && !beside; k++)
                {
                    Vector3 v = S.KeepOut[i + k];
                    float da = Vector3.Dot(a - mid, v), db = Vector3.Dot(b - mid, v), dc = Vector3.Dot(c - mid, v), h = v.sqrMagnitude;
                    beside = Math.Min(da, Math.Min(db, dc)) >= h || Math.Max(da, Math.Max(db, dc)) <= -h;
                }
                if (beside) continue;
                var faces = new List<Vector4>(); // of the hole, looking out of it
                void Face(Vector3 n, Vector3 at) { n.Normalize(); faces.Add(new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, at))); }
                float r = S.KeepOut[i + 1].magnitude;
                if (S.KeepOutLoops != null && S.KeepOutLoops.TryGetValue(i / 4, out Vector3[] loop))
                    for (int j = 0; j < loop.Length; j++)
                    {
                        Vector3 n = Vector3.Cross(S.KeepOut[i + 3], loop[(j + 1) % loop.Length] - loop[j]);
                        Face(Vector3.Dot(n, mid - loop[j]) > 0 ? -n : n, loop[j]);
                    }
                else if (IsBall(r, S.KeepOut[i + 2].magnitude, S.KeepOut[i + 3].magnitude))
                {
                    Vector3 fn = Vector3.Cross(b - a, c - a).normalized, u = (b - a).normalized;
                    float off = Vector3.Dot(a - mid, fn);
                    if (Math.Abs(off) >= r) continue;
                    for (int j = 0; j < 16; j++)
                    {
                        Vector3 n = Mathf.Cos(j * Mathf.PI / 8) * u + Mathf.Sin(j * Mathf.PI / 8) * Vector3.Cross(fn, u);
                        Face(n, mid + n * Mathf.Sqrt(r * r - off * off));
                    }
                }
                else for (int k = 1; k <= 3; k++) { Vector3 v = S.KeepOut[i + k]; Face(v, mid + v); Face(-v, mid - v); }
                var outside = new List<List<Vector3>>();
                foreach (Vector4 f in faces)
                {
                    Split(f, f.w);
                    foreach (var poly in pieces.FindAll(q => q.Average(p => Vector3.Dot(f, p)) + f.w > 0)) { pieces.Remove(poly); outside.Add(poly); }
                }
                pieces.Clear(); // what is left lies in the hole
                pieces.AddRange(outside);
            }
            if (stitch && S.KeepOut != null) Stitch(pieces, made, a, b, c);
            return pieces;
        }

        private List<Vector3> carved; // the corners keep-outs made on the edges of hull faces

        private static bool OnSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float len = ab.magnitude, t = Vector3.Dot(p - a, ab) / Math.Max(len, 1e-9f);
            return t > 1e-4f && t < len - 1e-4f && (p - a - ab * (t / len)).sqrMagnitude < 2.5e-9f;
        }

        // 1.13: a keep-out cuts only the faces and pieces it reaches: its corners on their edges go into the edges of the pieces beside them too, else
        // the welded RCC had slits there (round the nozzles of the Mk2 cockpit). Such a piece comes back as triangles round its middle.
        private void Stitch(List<List<Vector3>> pieces, List<Vector3> made, Vector3 a, Vector3 b, Vector3 c)
        {
            if (carved == null)
            {
                carved = new List<Vector3>();
                for (int k = 0; k < surface.TriangleSlots; k++)
                {
                    if (!surface.Triangle(k, out Vector3 p, out Vector3 q, out Vector3 r, out _, out int owner) || Obstacle(owner)) continue;
                    var at = new List<Vector3>();
                    SkinPolygons(p, q, r, null, false, at);
                    carved.AddRange(at.Where(v => OnSegment(v, p, q) || OnSegment(v, q, r) || OnSegment(v, r, p)));
                }
            }
            made.AddRange(carved.Where(v => OnSegment(v, a, b) || OnSegment(v, b, c) || OnSegment(v, c, a)));
            for (int i = pieces.Count - 1; i >= 0 && made.Count > 0; i--)
            {
                List<Vector3> poly = pieces[i], all = new List<Vector3>();
                for (int j = 0; j < poly.Count; j++)
                {
                    Vector3 p = poly[j], q = poly[(j + 1) % poly.Count];
                    all.Add(p);
                    foreach (Vector3 v in made.Where(v => OnSegment(v, p, q)).OrderBy(v => (v - p).sqrMagnitude))
                        if ((v - all[all.Count - 1]).sqrMagnitude > 1e-8f) all.Add(v);
                }
                if (all.Count == poly.Count) continue;
                Vector3 mid = Vector3.zero;
                foreach (Vector3 p in poly) mid += p / poly.Count;
                pieces.RemoveAt(i);
                for (int j = 0; j < all.Count; j++) pieces.Add(new List<Vector3> { mid, all[j], all[(j + 1) % all.Count] });
            }
        }

        // 1.6: whether the main cover reaches an attached object: a vertex of the main tiles within dist of one of the object's
        // points (same space). An object beside the cover stays bare (gear doors swung open black out of a white wing).
        public static bool CoverReaches(TileResult main, List<Vector3> objectPoints, float dist)
        {
            if (main?.Parts == null || objectPoints.Count == 0) return false;
            var cells = new HashSet<(int, int, int)>();
            (int, int, int) Cell(Vector3 q) => (Mathf.FloorToInt(q.x / dist), Mathf.FloorToInt(q.y / dist), Mathf.FloorToInt(q.z / dist));
            foreach (PartTiles pt in main.Parts) foreach (Vector3 q in pt.Vertices) cells.Add(Cell(q));
            foreach (Vector3 q in objectPoints)
            {
                var (x, y, z) = Cell(q);
                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) for (int dz = -1; dz <= 1; dz++)
                    if (cells.Contains((x + dx, y + dy, z + dz))) return true; // ponytail: cell test, reach up to 2 x dist
            }
            return false;
        }

        // One object's overlay, all in the object's own space (origin and axes of its transform): pos/tri/owner are its triangles
        // and those of the part it sits on, obstacle[owner] marks the latter (inward: see TileSettings.Inward). The result depends only
        // on these and the settings.
        public static TileResult BuildOverlay(Vector3[] pos, int[] tri, int[] owner, bool[] obstacle, bool[] inward, TileSettings overlay,
            List<TileOutline> outlines = null)
        {
            float r = 0;
            foreach (Vector3 p in pos) r = Math.Max(r, p.magnitude);
            float s = Math.Max(overlay.TileSize, 0.01f);
            overlay.Obstacle = obstacle;
            overlay.Inward = inward;
            overlay.Overlay = true;
            var index = new SurfaceIndex(pos, tri, Vector3.zero, r + 1, Mathf.Max(s * 0.5f, 0.05f), Mathf.Clamp(s * 0.4f, 0.02f, 0.3f), owner);
            return Build(index, overlay, Vector3.zero, Vector3.forward, Vector3.right, Vector3.up, outlines);
        }

        // Every owner that is no obstacle, owner by owner: its face pieces (joined across bends under 30 deg), largest first, each
        // start on the lattice site nearest the piece's middle, the lattice anchored at the origin along u (v where u stands on the
        // face); more starts where a flood did not reach (the far side of a flap behind its trailing edge, faces past a sharp edge).
        // Pieces smaller than half a tile (edges, lips) get none: the tiles of the faces beside them end there or strips cover them.
        private TileResult RunOverlay(TileResult result, List<TileOutline> outlines)
        {
            if (S.CutPlanes != null && S.CutPlanes.Length > 0) cuts = (cuts ?? new Vector4[0]).Concat(S.CutPlanes).ToArray(); // the main decal's height cut (doors)
            if (S.Skin) return RunSkin(result, outlines);
            int[] patch = surface.Patches(30, true);
            var area = new Dictionary<int, float>();
            var mid = new Dictionary<int, Vector3>();
            var bodyOf = new Dictionary<int, int>();
            var spots = new Dictionary<int, List<(Vector3 q, Vector3 n)>>();
            Vector3 lo = Vector3.one * float.MaxValue, hi = Vector3.one * float.MinValue;
            for (int k = 0; k < surface.TriangleSlots; k++)
            {
                if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out int o) || !wrapIn[k]) continue;
                float ar = 0.5f * Vector3.Cross(b - a, c - a).magnitude;
                int p = patch[k];
                area[p] = (area.TryGetValue(p, out float a0) ? a0 : 0) + ar;
                mid[p] = (mid.TryGetValue(p, out Vector3 m0) ? m0 : Vector3.zero) + (a + b + c) / 3 * ar;
                bodyOf[p] = o;
                lo = Vector3.Min(lo, Vector3.Min(a, Vector3.Min(b, c)));
                hi = Vector3.Max(hi, Vector3.Max(a, Vector3.Max(b, c)));
            }
            if (area.Count == 0) return result;
            result.OnSurface = true;
            enclosedReach = Math.Max(0.5f, 1.1f * (hi - lo).magnitude);
            for (int k = 0; k < surface.TriangleSlots; k++)
            {
                if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out _) || !wrapIn[k] || area[patch[k]] < 0.5f * pat.CellArea) continue;
                if (!spots.TryGetValue(patch[k], out var list)) spots[patch[k]] = list = new List<(Vector3, Vector3)>();
                foreach (Vector3 q in new[] { a, b, c, (a + b) / 2, (b + c) / 2, (c + a) / 2, (a + b + c) / 3 })
                    if (!InKeepOut(q) && InClip(q, 0) && !Enclosed(q, n)) list.Add((q, n));
            }
            var order = new List<int>(spots.Keys);
            order.Sort((x, y) => bodyOf[x] != bodyOf[y] ? bodyOf[x].CompareTo(bodyOf[y]) : area[x] != area[y] ? area[y].CompareTo(area[x]) : x.CompareTo(y));
            foreach (int p in order)
            {
                int body = bodyOf[p];
                ownBodies.Add(body);
                Vector3 centre = mid[p] / area[p];
                List<(Vector3 q, Vector3 n)> list = spots[p];
                for (int round = 0; round < 12 && !hitLimit; round++)
                {
                    list.RemoveAll(sp => Near(sp.q, 0.75f * s).Exists(t => !t.Dead && TileBody(t) == body && Vector3.Dot(t.N, sp.n) > 0.5f));
                    if (list.Count == 0) break;
                    int best = 0;
                    for (int i = 1; i < list.Count; i++)
                        if ((list[i].q - centre).sqrMagnitude < (list[best].q - centre).sqrMagnitude) best = i;
                    var (sq, sn) = list[best];
                    if (!StartOverlay(body, sq, sn)) list.RemoveAll(sp => (sp.q - sq).sqrMagnitude < 0.5625f * s * s); // nothing came of it: not here again
                }
            }
            tiles.RemoveAll(x => x.Dead);
            regionBody = -1;
            return tiles.Count == 0 ? result : Finish(result, outlines, null);
        }

        // An own flood on body starting near q (face normal n), on the anchored lattice: the site nearest q whose centre, dropped
        // along n, lands on the same face of the body. True if it laid tiles.
        private bool StartOverlay(int body, Vector3 q, Vector3 n)
        {
            region++;
            regionBodies.Add(body);
            regionBody = body;
            Vector3 u0 = Mathf.Abs(Vector3.Dot(decalU, n)) < 0.9f ? Tangent(decalU, n) : Tangent(decalV, n);
            Vector3 v0 = Vector3.Cross(u0, n) * vSign;
            var qq = new Vector2(Vector3.Dot(q - origin, u0), Vector3.Dot(q - origin, v0));
            float det = pat.E1.x * pat.E2.y - pat.E1.y * pat.E2.x;
            int a0 = Mathf.RoundToInt((qq.x * pat.E2.y - qq.y * pat.E2.x) / det), b0 = Mathf.RoundToInt((pat.E1.x * qq.y - pat.E1.y * qq.x) / det);
            var sites = new List<(int a, int b, float d)>();
            for (int da = -1; da <= 1; da++)
                for (int db = -1; db <= 1; db++)
                    sites.Add((a0 + da, b0 + db, (pat.Position(a0 + da, b0 + db) - qq).sqrMagnitude));
            sites.Sort((x, y) => x.d != y.d ? x.d.CompareTo(y.d) : x.a != y.a ? x.a.CompareTo(y.a) : x.b.CompareTo(y.b));
            foreach (var (sa, sb, _) in sites)
            {
                Vector2 d2 = pat.Position(sa, sb) - qq;
                Vector3 c3 = q + u0 * d2.x + v0 * d2.y;
                if (!surface.Raycast(c3 + n * (0.5f * s), -n, s, 0.17f, out SurfaceHit hs) || hs.Owner != body || !wrapIn[hs.Triangle] ||
                    Vector3.Dot(hs.FaceN, n) < cosCrease || Enclosed(hs.P, hs.FaceN)) continue;
                Vector3 u = Tangent(u0, hs.N);
                if (u == Vector3.zero) continue;
                Flood(new Walker { P = hs.P, N = hs.N, U = u, F = hs.FaceN }, sa, sb);
                return tiles.Exists(t => t.Region == region && !t.Dead);
            }
            // a face narrower than a tile around q: start right there (the lattice then runs through q)
            if (!surface.Closest(q, 0.05f, n, 0.3f, out SurfaceHit hc) || hc.Owner != body || !wrapIn[hc.Triangle]) return false;
            Vector3 uc = Tangent(u0, hc.N);
            if (uc == Vector3.zero) return false;
            Flood(new Walker { P = hc.P, N = hc.N, U = uc, F = hc.FaceN }, a0, b0);
            return tiles.Exists(t => t.Region == region && !t.Dead);
        }

        // The edge of a body thinner than a tile (wing or flap edge, seen from its side): no start of its own there; the tiles
        // of the broad faces end at it as before.
        // Only the body's own far side counts (an intake's flank stands a few cm over the fuselage it is glued on).
        private bool Thin(Vector3 q, Vector3 n, int owner) => surface.Raycast(q - n * 0.005f, -n, s, -1.01f, out SurfaceHit h, false) && h.Owner == owner;

        // A face that looks into another part (hidden faces inside a nose cone, the inner side of a joint) is no hull.
        // Overlay: hidden only if no ray of a fan (along n and tilted by 50 deg four ways) gets farther than the object is wide: the
        // inner side of a cargo bay door looks across the bay at the other door or the floor, but the flank of an intake low on a
        // Mk3 side, whose normal ray meets the fuselage bulging out below, sees the sky upwards.
        private bool Enclosed(Vector3 q, Vector3 n)
        {
            if (!S.Overlay) return surface.Raycast(q + n * 0.01f, n, 0.5f, -1.01f, out _, false);
            if (S.Inward != null && surface.Closest(q, 0.01f, n, 0.9f, out SurfaceHit hq) && hq.Owner >= 0 && hq.Owner < S.Inward.Length && S.Inward[hq.Owner])
                // 1.13: turned towards the middle AND meeting the bay again: the back end of the Mk3 cargo ramp rises past the middle, tiles
                // were missing along the joint of its two halves
                return surface.Raycast(q + n * 0.01f, n, Vector3.Dot(n, q - origin) < 0 ? enclosedReach : 0.5f, -1.01f, out _, false);
            // a face whose normal ray meets the object itself looks at its own inside (inner shell of an intake): hidden
            // 1.13: but not an intake's flank next to the hull (it left a white line there); the fan decides
            if (surface.Raycast(q + n * 0.01f, n, enclosedReach, -1.01f, out SurfaceHit hn, false) && (!Obstacle(hn.Owner) || !S.IntakeSkin && (hn.P - q).sqrMagnitude < 0.25f)) return true;
            Vector3 a = Mathf.Abs(Vector3.Dot(decalU, n)) < 0.9f ? Tangent(decalU, n) : Tangent(decalV, n), b = Vector3.Cross(n, a);
            const float c = 0.6428f, sn = 0.7660f;
            foreach (Vector3 d in new[] { n, n * c + a * sn, n * c - a * sn, n * c + b * sn, n * c - b * sn })
                if (!surface.Raycast(q + n * 0.01f, d, enclosedReach, -1.01f, out _, false)) return false;
            return true;
        }
        // 1.13: a face reaching out of the part it sits in is hidden only if no point of it shows: by its middle alone the root of a canard
        // stayed white beside the nose (4 cm of a face that ends deep inside)
        private bool Enclosed(Vector3 a, Vector3 b, Vector3 c, Vector3 n)
        {
            Vector3 m = (a + b + c) / 3;
            if (!Enclosed(m, n)) return false;
            if (!surface.Raycast(m + n * 0.01f, n, enclosedReach, -1.01f, out SurfaceHit h, false) || !Obstacle(h.Owner)) return true;
            int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(Math.Max((a - b).sqrMagnitude, Math.Max((b - c).sqrMagnitude, (c - a).sqrMagnitude))) / 0.04f), 1, 12);
            for (int i = 0; i <= steps; i++)
                for (int j = 0; i + j <= steps; j++)
                    if (!Enclosed(Vector3.Lerp(a + (b - a) * ((float)i / steps) + (c - a) * ((float)j / steps), m, 0.05f), n)) return false;
            return true;
        }
        private float enclosedReach = 0.5f;

        // A virtual tile over a broad face beyond a crease the walker could not cross (facet edges of 35-40Â° on low-poly
        // hulls) moves onto that face: hovering in the parent's plane it would be cut down to a sliver and leave a hole
        // in the middle of the cover. Not at the end of the surface or over faces narrower than a tile: the face must go
        // on ahead (away from the parent) for half a tile.
        private bool Snap(ref Walker w, ref Vector3 c, Vector3 ahead, float crease)
        {
            float rise = s;
            bool unfolded = false;
            SurfaceHit h = default;
            // 1.7 (Square) / 1.7.2 (cockpit masks, any pattern): past a convex crease the step is folded about the crease line (the walk
            // ended there, `crease` from the walker), so the lattice runs on over the edge as on a flat hull: one grid over the Mk2
            // chine, no shifted second front, no stretched tiles (a drop along the old normal shifted them, or missed beside the hull)
            Vector3 dir = Tangent(ahead, w.F);
            if (dir != Vector3.zero && crease >= 0)
            {
                // the edge lies within the walker's last step past `crease`: probe in 5 mm steps for the first face beyond it
                Vector3 cp = w.P + dir * crease;
                SurfaceHit e = default;
                bool found = false;
                for (float k = 0.005f; k <= step + 0.03f && !found; k += 0.005f)
                {
                    // 1.13: an object standing on the hull is no crease: folded up a gear pod's wall the row came out 3 cm off, and with it
                    // the whole lattice behind the pod (a dark slit from the pod to the trailing edge)
                    if (!surface.Raycast(cp + dir * k + w.N * 0.05f, -w.N, 0.25f, 0.17f, out e, false) || Obstacle(e.Owner)) break;
                    if (Vector3.Dot(e.FaceN, w.F) <= cosCrease)
                    {
                        // 1.12.3: a concave step (the face beyond turns back against the walk: the raised ring at the foot of each
                        // Mk2 bicoupler barrel) is no fold: folded onto the narrow step wall the row was lost (a tile-wide slit)
                        if (Vector3.Dot(e.FaceN, dir) < 0) break;
                        found = true;
                        cp += dir * (k - 0.0025f);
                    }
                }
                if (found)
                {
                    Vector3 axis = Vector3.Cross(w.F, e.FaceN);
                    if (axis.sqrMagnitude > 1e-8f)
                    {
                        axis.Normalize();
                        Vector3 d = c - cp, dPar = axis * Vector3.Dot(axis, d), dPerp = d - dPar;
                        Vector3 f2 = Vector3.Cross(e.FaceN, axis);
                        if (Vector3.Dot(f2, dPerp) < 0) f2 = -f2;
                        Vector3 q = cp + dPar + f2 * dPerp.magnitude;
                        // 1.13: the step ends on the face it was folded onto: past a narrow chamfer it hung over the next edge, on the steep side
                        unfolded = surface.Raycast(q + e.FaceN * rise, -e.FaceN, 2 * rise, 0.17f, out h) && Vector3.Dot(h.FaceN, e.FaceN) >= cosCrease;
                        // 1.13: past a cut the hull may end (brick beside the chine at the end of a Mk2 fuselage): the face goes on in its plane
                        if (deepHull && !unfolded && !InClip(q, 0)) { h = e; h.P = q - e.FaceN * Vector3.Dot(q - e.P, e.FaceN); unfolded = true; }
                    }
                }
            }
            if (!unfolded && !surface.Raycast(c + w.N * rise, -w.N, 2 * rise, 0.17f, out h)) return false;
            // 1.13: OnCap: over the RCC sides of the Mk2 nose two fronts climbed onto its top and met there askew; the top gets a flood of its own
            if (!InWrap(h) || OnEdge(h) || OnCap(h) || Vector3.Dot(h.FaceN, w.F) < (unfolded ? 0.05f : cosFace) || regionBody >= 0 && h.Owner != regionBody) return false;
            // 1.13: like Walk and Drop: a strip face is left to the strip tiles. A step along a slanted edge does find half a tile of chamfer
            // ahead; from there a second lattice spread over the edge, askew and lifted (torn row along the leading edge, structuralWing)
            if (Vector3.Dot(h.FaceN, w.F) < cosCrease && ForStrips(w.P, w.F, h)) return false;
            Vector3 u = Carry(w.U, w.N, h.N), fwd = Tangent(ahead, h.FaceN);
            if (u == Vector3.zero || fwd == Vector3.zero || (!deepHull || InClip(h.P + fwd * (0.5f * s), 0)) && !SameFace(h.P + fwd * (0.5f * s), h.FaceN)) return false;
            w.U = u;
            w.P = c = h.P;
            w.N = h.N;
            w.F = h.FaceN;
            w.N1 = w.N2 = w.N3 = w.N4 = Vector3.zero; // a fresh start on the new face for the bend test
            w.D1 = w.D2 = w.D3 = w.D4 = 0;
            return true;
        }

        private bool SameFace(Vector3 q, Vector3 f)
        {
            float rise = 0.25f * s;
            return surface.Raycast(q + f * rise, -f, 2 * rise, 0.17f, out SurfaceHit h, false) && Vector3.Dot(h.FaceN, f) >= cosCrease;
        }

        // Dedupe: a candidate closer than 0.6 tile to tiles on the same side (stacking, or another flood front after a
        // lap around a closed hull) goes to whichever lies nearer the start in lattice terms (|lattice position|, the
        // unrolled distance on developable hulls). Fronts that meet thus split the hull on one line half way, instead
        // of first-come interleaving over a wide ragged band. Losing tiles are removed (their lattice site stays visited).
        // Cockpit cover: fronts reach a chine from both faces (one over the chine by Snap); tiles on faces at a crease
        // (> 35 deg) are not stacked, so neither front gives way there (left zigzag holes along the Mk2 chine).
        // ponytail: cockpit mode only, the v7 scenes keep the old rule (any tile on the same side).
        private float claimDot => HasClip || S.Overlay || edgeTri != null ? Mathf.Cos(35 * Mathf.Deg2Rad) : 0;

        private bool Claim(int a, int b, Vector3 p, Vector3 n)
        {
            float mine = pat.Position(a, b).sqrMagnitude;
            // 1.7: an island flood keeps a whole cell (0.75 tile) clear of every tile laid before, whatever its body: island tiles wove
            // in between the main cover (the Voronoi Square cockpit of 1.6.0; a misaligned Square site can lie 0.71 tile off all)
            List<Tile> close = Near(p, (islandFlood ? 0.75f : 0.6f) * s);
            for (int i = close.Count - 1; i >= 0; i--)
            {
                Tile o = close[i];
                if (Vector3.Dot(o.N, n) <= claimDot || !islandFlood && regionBody >= 0 && TileBody(o) != regionBody || regionBody < 0 && o.Region != 0) close.RemoveAt(i); // other bodies
                // 1.13: equal within float precision (relative): at 35 m² 1e-6 let rounding pick, most of all in the game's Mono,
                // the winner row by row: a seam that changed sides kept a 29 mm hole
                else if (pat.Position(o.A, o.B).sqrMagnitude <= mine * 1.000002f + 1e-6f) return false;
            }
            if (islandFlood && close.Count > 0) return false; // an island flood never takes over tiles already laid
            foreach (Tile o in close.ToArray()) Remove(o);
            return true;
        }

        private void Remove(Tile t)
        {
            t.Dead = true;
            live--;
            long key = SiteKey(t.A, t.B, t.Region);
            if (tileAt.TryGetValue(key, out Tile at) && at == t) tileAt.Remove(key);
            HashCell(t.C, out int x, out int y, out int z);
            hash[HashKey(x, y, z)].Remove(t);
        }

        // cockpit cover and "whole part" mode (every body separate): fronts meeting at a chine take over each other's sites
        private int OwnerAt(Walker w) => surface.Closest(w.P, 0.01f, w.N, 0f, out SurfaceHit h) ? h.Owner : -1;

        private bool Cockpit => HasClip || S.SeparateOwner != null && S.SeparateOwner.Length > 0 && Array.TrueForAll(S.SeparateOwner, x => x);

        private void Revive(Tile t)
        {
            t.Dead = false;
            live++;
            tileAt[SiteKey(t.A, t.B, t.Region)] = t;
            AddToHash(t);
        }

        private Tile AddTile(int a, int b, Walker w, Vector3 c, bool virt)
        {
            if (live >= S.MaxTiles)
            {
                hitLimit = true;
                return null;
            }
            // 1.13 cockpits: a tile hung off its neighbour stands on the hull again where that merely curves away (25 mm on the Mk3 nose, cut off half)
            if (virt && HasClip && surface.Raycast(c + w.N * 0.04f, -w.N, 0.08f, 0.17f, out SurfaceHit under, false) && Vector3.Dot(under.FaceN, w.N) > 0.8f) c = under.P;
            var t = new Tile
            {
                A = a, B = b, Virtual = virt, W = w, C = c, N = w.N, U = w.U, V = V(w), F = w.F,
                // the clip planes stop the flood (DESIGN-v8 B1); along a narrow region (a band of a cockpit mask) it may run on half a
                // tile outside, or a square lattice turned against the band could not follow it
                Floods = !virt && InFoot(a, b, c, 0) && InClip(c, S.Regions != null && S.Regions.Length > 0 ? 0.5f * s : 0),
                Lost = S.TileLoss > 0 && Hash(a, b, S.Seed * 31 + 7) % 10000 < S.TileLoss * 10000,
                State = 1, Region = region
            };
            tiles.Add(t);
            live++;
            tileAt[SiteKey(a, b, region)] = t;
            AddToHash(t);
            return t;
        }

        private void AddToHash(Tile t)
        {
            HashCell(t.C, out int x, out int y, out int z);
            long key = HashKey(x, y, z);
            if (!hash.TryGetValue(key, out List<Tile> list)) hash[key] = list = new List<Tile>(2);
            list.Add(t);
        }

        private void HashCell(Vector3 p, out int x, out int y, out int z)
        {
            x = Mathf.FloorToInt(p.x / hashCell);
            y = Mathf.FloorToInt(p.y / hashCell);
            z = Mathf.FloorToInt(p.z / hashCell);
        }

        // Tiles with their centre within r (<= hashCell) of p. Reuses one list.
        private List<Tile> Near(Vector3 p, float r)
        {
            near.Clear();
            HashCell(p, out int x0, out int y0, out int z0);
            float r2 = r * r;
            for (int x = x0 - 1; x <= x0 + 1; x++)
            for (int y = y0 - 1; y <= y0 + 1; y++)
            for (int z = z0 - 1; z <= z0 + 1; z++)
            {
                if (!hash.TryGetValue(HashKey(x, y, z), out List<Tile> list)) continue;
                foreach (Tile t in list)
                    if ((t.C - p).sqrMagnitude < r2) near.Add(t);
            }
            return near;
        }

        // Moves along the surface by distance in a fixed direction of the walker's (U, V) frame. On failure the
        // walker stays at the last good point and got tells how far it came.
        private bool Walk(ref Walker w, Vector2 dir, float distance, out float got)
        {
            got = 0;
            float remaining = distance;
            while (remaining > 1e-5f)
            {
                float len = Math.Min(step, remaining);
                Vector3 heading = w.U * dir.x + V(w) * dir.y;
                Vector3 guess = w.P + heading * len;
                // drop the step straight onto the surface: past an edge the ray misses, so the walker can't slide along it
                float rise = len + 0.02f;
                if (!surface.Raycast(guess + w.N * rise, -w.N, 2 * rise, 0.34f, out SurfaceHit h)) return false;
                if (!InWrap(h) || OnEdge(h) || OnCap(h) || regionBody >= 0 && h.Owner != regionBody) return false;
                // a strip face (chamfer narrower than a tile) is left to the strip tiles
                // (only next to a broad face like Drop: the valleys between ribs are narrow flat faces too)
                if (Vector3.Dot(h.FaceN, w.F) < cosCrease && ForStrips(w.P, w.F, h)) return false;
                // Bend radius over the last few steps: smoothing spreads a sharp corner over several steps,
                // so a per-step test alone would let the walker creep around it.
                if (TooBent(h.N, w.N, len) || TooBent(h.N, w.N1, w.D1 + len) || TooBent(h.N, w.N2, w.D2 + len) ||
                    TooBent(h.N, w.N3, w.D3 + len) || TooBent(h.N, w.N4, w.D4 + len))
                    return false;                                                // corner or rim
                if ((h.P - guess).magnitude > len * 0.75f + 0.005f) return false; // walked off the surface
                // A step that snaps back onto an edge, or slides along it, has not arrived: demand real progress and
                // no sideways slip in the tangent plane (height changes from ribs and curvature are fine).
                if (Vector3.Dot(h.P - w.P, heading) < len * 0.9f) return false;
                Vector3 slip = h.P - guess;
                slip -= w.N * Vector3.Dot(slip, w.N);
                if (slip.magnitude > len * 0.2f + 0.006f) return false;
                // 1.13: on one flat face the lattice keeps one frame and step: near edges and objects the smoothed normal leans over, each
                // way round turned the frame by another 1-2 deg, and where the fronts met a row of tiles was missing (wing underside)
                bool flat = !HasClip && Vector3.Dot(w.F, h.FaceN) > 0.99999f;
                Vector3 fu = flat ? Transport(w.U, w.N, w.F) : Vector3.zero, nu = flat ? Lock(Transport(fu, w.F, h.N), h.N) : Carry(w.U, w.N, h.N);
                if (nu == Vector3.zero) return false;
                if (flat) h.P = w.P + (fu * dir.x + Vector3.Cross(fu, w.F) * (vSign * dir.y)) * len;
                w.N4 = w.N3; w.D4 = w.D3 > 0 ? w.D3 + len : 0;
                w.N3 = w.N2; w.D3 = w.D2 > 0 ? w.D2 + len : 0;
                w.N2 = w.N1; w.D2 = w.D1 > 0 ? w.D1 + len : 0;
                w.N1 = w.N; w.D1 = len;
                w.P = h.P;
                w.N = h.N;
                w.F = h.FaceN;
                w.U = nu;
                got += len;
                remaining -= len;
            }
            return true;
        }

        // Parallel transport of tangent u from normal n1 to n2: the smallest rotation taking n1 to n2. Plain projection
        // onto the new plane drags u towards the direction of least turning, so frames drift on long wraps.
        private static Vector3 Transport(Vector3 u, Vector3 n1, Vector3 n2)
        {
            float c = Vector3.Dot(n1, n2);
            if (c < -0.9f) return Tangent(u, n2);
            return Tangent(u - (n1 + n2) * (Vector3.Dot(u, n2) / (1 + c)), n2);
        }

        // 1.9.1: over ~150 steps along a 15 m smooth tank (weld ripples r 2.500..2.520) transport drift skewed the flood fronts
        // into diagonal scars; with the lock the frame is rebuilt from the tank axis at every step. Faces nearly square to the
        // axis (caps) keep plain transport.
        private Vector3 AxisTangent(Vector3 n)
        {
            Vector3 a = S.TankAxis.normalized;
            a -= n * Vector3.Dot(a, n);
            return a.sqrMagnitude < 0.09f ? Vector3.zero : a.normalized;
        }

        private Vector3 Lock(Vector3 u, Vector3 n)
        {
            if (!axisLock || u == Vector3.zero) return u;
            Vector3 a = AxisTangent(n);
            return a == Vector3.zero ? u : a * Mathf.Cos(axisAngle) + Vector3.Cross(n, a) * Mathf.Sin(axisAngle);
        }

        private Vector3 Carry(Vector3 u, Vector3 n1, Vector3 n2) => Lock(Transport(u, n1, n2), n2);

        private bool TooBent(Vector3 n, Vector3 before, float distance) =>
            distance > 0 && before != Vector3.zero &&
            Mathf.Acos(Mathf.Clamp(Vector3.Dot(n, before), -1f, 1f)) > distance / minBendRadius;

        // Frame normal from the hull under the nominal cell corners (Newell fit). The smoothed walker normal leans
        // into nearby edges; cutting the cell in that frame and laying the tile in another opens cracks.
        // Also estimates where the tile's outer edge will sit (Edge), see Top.
        private void Prefit(Tile t, Vector2[] corners)
        {
            // home face and body: the hull right under the lattice centre (virtual tiles hang beside their walker point)
            float rise = 0.25f * s + 0.02f;
            if (surface.Raycast(t.C + t.N * rise, -t.N, 2 * rise, 0.17f, out SurfaceHit hh, false)) { t.HP = hh.P; t.HF = hh.FaceN; t.Body = hh.Owner; }
            else
            {
                t.HP = t.W.P; t.HF = t.W.F;
                t.Body = surface.Closest(t.W.P, 0.05f, t.W.N, 0f, out SurfaceHit hw) ? hw.Owner : -1;
            }
            if (t.Region > 0) t.Body = BodyOf(t.Region); // an own flood keeps to its body
            else if (Obstacle(t.Body)) t.Body = OwnerAt(t.W); // a virtual tile hanging over an obstacle belongs to its walker's body
            Vector3 fit = Vector3.zero;
            var hits = new List<Vector3>(corners.Length);
            foreach (Vector2 c in corners)
                if (Drop(t, c, out SurfaceHit h))
                {
                    if (hits.Count > 0) fit += Newell(hits[hits.Count - 1], h.P);
                    hits.Add(h.P);
                }
            float lift = 0;
            if (hits.Count >= 3)
            {
                fit += Newell(hits[hits.Count - 1], hits[0]);
                Vector3 n = fit.sqrMagnitude > 1e-12f ? fit.normalized : t.N;
                if (Vector3.Dot(n, t.N) < 0) n = -n;
                Vector3 u = Tangent(t.U, n);
                if (Vector3.Dot(n, t.N) >= 0.8f && u != Vector3.zero)
                {
                    t.N = n;
                    t.U = u;
                    t.V = Vector3.Cross(u, n) * vSign;
                }
                lift = float.MinValue;
                foreach (Vector3 p in hits) lift = Math.Max(lift, Vector3.Dot(p - t.C, t.N));
                // 1.13: squares: a hull edge between the corners carries the tile (2 mm on a 1.25 m tank), its sides must be cut for that
                // height (the points of PlaceOnce). Only the height: the frame stays fitted to the corners
                if (corners.Length < 6)
                    for (int k = 0; k < 3 * corners.Length; k++)
                        if (k % 3 != 0 && Drop(t, Vector2.Lerp(corners[k / 3], corners[(k / 3 + 1) % corners.Length], k % 3 / 3f), out SurfaceHit h))
                            lift = Math.Max(lift, Vector3.Dot(h.P - t.C, t.N));
            }
            t.Edge = lift + S.SurfaceOffset + S.Thickness - Math.Max(S.BevelDepth, 0);
        }

        // 1.13: a tile with its centre right beside a crease is cut there (CreaseCut) and lies flat on its home face, but its frame was fitted
        // over both faces: its sides leaned over, up to 9 mm at the top (a step along the Mk3 chine, tiles into one another)
        private void SquareToCrease(Tile t)
        {
            if (Vector3.Dot(t.N, t.HF) > 0.998f) return;
            Vector3 u = Tangent(t.U, t.HF);
            if (u == Vector3.zero || !Array.Exists(pat.Edges, e => tileAt.TryGetValue(SiteKey(t.A + pat.StepA[e.Owners[0]], t.B + pat.StepB[e.Owners[0]], t.Region), out Tile j) &&
                Beside(t, j, e.Owners[0]) && CreaseCut(t, j, new Vector2(Vector3.Dot(j.C - t.C, t.U), Vector3.Dot(j.C - t.C, t.V)), out _, out _))) return;
            t.N = t.HF;
            t.U = u;
            t.V = Vector3.Cross(u, t.N) * vSign;
            t.Edge = Vector3.Dot(t.HP - t.C, t.N) + S.SurfaceOffset + S.Thickness - Math.Max(S.BevelDepth, 0);
        }

        // Cells are cut between the tiles' outer edges, not their feet: thick rigid tiles on a bend (low-poly hull
        // facets meet at 30-40Â°) would otherwise gape by thickness * tan(bend) at the top. Feet meet under the tiles.
        private static Vector3 Top(Tile t) => t.C + t.N * t.Edge;

        // Where the two tile tops meet, measured along n in this tile's plane: half the distance between the tops,
        // stretched by |d|Â² / |d in plane|Â² because the neighbour's top lies above or below this plane (on a
        // 35Â° facet crease the plain projection would leave a 1-2 cm joint). 1 on a plane.
        private static float Meet(Tile t, Vector3 d, Vector3 n)
        {
            Vector3 inPlane = d - t.N * Vector3.Dot(d, t.N);
            float stretch = Math.Min(d.sqrMagnitude / Math.Max(inPlane.sqrMagnitude, 1e-12f), 1.5f);
            return Vector3.Dot(d, n) / 2 * stretch;
        }

        // Crease between t and its neighbour j (home faces more than CreaseDeg apart): the line where the two home planes
        // meet, as a half-plane q . n <= h in t's frame (q dropped along t.N onto t's home plane), moved to where the tile
        // tops meet (thickness * tan(bend / 2) beyond the crease on a convex bend, before it on a concave one). Both tiles
        // compute the same line, so their cells close without overlap. False if no crease lies between the two centres.
        private bool CreaseCut(Tile t, Tile j, Vector2 toward, out Vector2 n, out float h, bool both = true)
        {
            n = default;
            h = 0;
            float c = Vector3.Dot(t.HF, j.HF), den = Vector3.Dot(t.N, t.HF);
            if (c >= cosCrease || den < 0.3f) return false;
            // only tiles standing on their home face: a virtual tile hanging in its parent's plane over the next face
            // (not snapped onto it) is cut by Drop against its parent's face and leaves that crease to the strips
            if (Vector3.Dot(t.F, t.HF) < cosCrease || Vector3.Dot(j.F, j.HF) < cosCrease) return false;
            // only between broad flat faces (Mk3 belly and its chamfer, Mk2 chine band): among the narrow facets of a
            // curved hull some pairs would qualify and their neighbours not, and the cells would no longer meet
            if (!BroadFace(t.HP, t.HF) || !BroadFace(j.HP, j.HF)) return false;
            Vector3 x0 = t.C + t.N * (Vector3.Dot(t.HP - t.C, t.HF) / den);
            float g0 = Vector3.Dot(x0 - j.HP, j.HF); // height of t's foot over j's home plane: < 0 on a convex bend
            Vector3 du = t.U - t.N * (Vector3.Dot(t.U, t.HF) / den), dv = t.V - t.N * (Vector3.Dot(t.V, t.HF) / den);
            var grad = new Vector2(Vector3.Dot(du, j.HF), Vector3.Dot(dv, j.HF));
            float gl = grad.magnitude;
            if (gl < 1e-4f || Math.Abs(g0) < 1e-6f) return false;
            n = grad * (-Math.Sign(g0) / gl);
            h = Math.Abs(g0) / gl;
            // 1.13: a centre that stands on the crease itself can lie a hair beyond it: that opened a hole beside the tile
            float near = deepHull ? 0.1f * s : 0;
            if (h < near && Vector2.Dot(n, toward) < 0) { n = -n; h = -h; g0 = -g0; }
            // any neighbour beyond the crease line (also one along it at a slant) ends at the same line
            if (Vector2.Dot(n, toward.normalized) < 0.1f || h > toward.magnitude + near) return false;
            // a real, straight crease: both home faces run flat up to within 4 mm of the line, here and one tile to either
            // side along it. On a curved hull of narrow facets the planes of two facets meet over other facets; along a
            // curved crease (engine adapter) each pair gets its own line and triangle holes open where cells meet.
            // 1.13: hex and square cells end on their own line with the remainder of the neighbour's cell cut on the same one, so a gently
            // curved crease (Mk2 to 1.25 m adapter) only has to run straight over the cell itself
            bool brick = pat.Shape == TileShape.Brick;
            float probe = brick && !deepHull ? 0.004f : 0.01f, reach = brick ? s : 0.4f * s;
            var along = new Vector2(-n.y, n.x);
            // 1.13: in the row at a cut only the hull up to it: at the end of a Mk2 fuselage the last tiles missed the chine and left a hole beside it
            Vector2 Up(Vector2 q)
            {
                for (int i = 0; deepHull && cuts != null && i < cuts.Length; i++)
                {
                    float a = Vector3.Dot(cuts[i], t.U * along.x + t.V * along.y), over = Vector3.Dot(cuts[i], t.C + t.U * q.x + t.V * q.y) + cuts[i].w + 0.003f;
                    if (over > 0 && Math.Abs(a) > 0.5f) q -= along * (over / a);
                }
                return q;
            }
            for (int i = -1; i <= 1; i++)
                if (!FaceAt(t, Up(n * Math.Max(h - probe, 0) + along * (i * reach)), t.HP, t.HF) ||
                    !FaceAt(t, Up(n * (Math.Max(h, 0) + probe) + along * (i * reach)), j.HP, j.HF))
                {
                    // 1.13: seen from the neighbour it may be straight (it looks a little further along the crease); if only one of the two cuts there,
                    // a hole opens between them (Mk3 to Mk2 adapter, squares)
                    Vector3 d = t.C - j.C;
                    if (!both || !deepHull || !CreaseCut(j, t, new Vector2(Vector3.Dot(d, j.U), Vector3.Dot(d, j.V)), out _, out _, false)) return false;
                    break;
                }
            float half = Mathf.Acos(Mathf.Clamp(c, -1, 1)) / 2;
            float e = half < 40 * Mathf.Deg2Rad ? (S.SurfaceOffset + S.Thickness - Math.Max(S.BevelDepth, 0)) * Mathf.Tan(half) : 0;
            h += g0 < 0 ? e : -e;
            return true;
        }

        // Does the flat face (point fp, normal f) lie under q of t's frame (q dropped along t.N onto that plane)?
        private bool FaceAt(Tile t, Vector2 q, Vector3 fp, Vector3 f)
        {
            Vector3 x = t.C + t.U * q.x + t.V * q.y;
            float den = Vector3.Dot(t.N, f);
            if (den < 0.2f) return false;
            x += t.N * (Vector3.Dot(fp - x, f) / den);
            const float rise = 0.01f;
            return surface.Raycast(x + f * rise, -f, 2 * rise, 0.17f, out SurfaceHit h, false) && Vector3.Dot(h.FaceN, f) >= cosPlanar;
        }

        private static Vector3 Newell(Vector3 a, Vector3 b) =>
            new Vector3((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y));

        // ---------- cells ----------

        // Convex clipping (Sutherland-Hodgman) of a large start square against p . n <= h for every half-plane; each
        // result vertex carries the tag of the edge starting at it (clip lines take the tag of their half-plane).
        // which: 0 tile edge, 1 cell midline, else dist.
        private Vector2[] ClipCell(List<Half> halves, int which, out int[] tags, Func<Half, float> dist = null)
        {
            var pin = new List<Vector2>(10);
            var pout = new List<Vector2>(10);
            var tin = new List<int>(10);
            var tout = new List<int>(10);
            float r = 2.5f * s;
            pin.Add(new Vector2(-r, -r)); pin.Add(new Vector2(r, -r)); pin.Add(new Vector2(r, r)); pin.Add(new Vector2(-r, r));
            tin.Add(TagBorder); tin.Add(TagBorder); tin.Add(TagBorder); tin.Add(TagBorder);
            foreach (Half hp in halves)
            {
                float h = which == 0 ? hp.HTile : which == 1 ? hp.HMid : dist(hp);
                pout.Clear();
                tout.Clear();
                int n = pin.Count;
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = pin[i], q = pin[(i + 1) % n];
                    float dp = Vector2.Dot(p, hp.N) - h, dq = Vector2.Dot(q, hp.N) - h;
                    if (dp <= 0)
                    {
                        pout.Add(p); tout.Add(tin[i]);
                        if (dq > 0) { pout.Add(Vector2.Lerp(p, q, dp / (dp - dq))); tout.Add(hp.Tag); }
                    }
                    else if (dq <= 0)
                    {
                        pout.Add(Vector2.Lerp(p, q, dp / (dp - dq))); tout.Add(tin[i]);
                    }
                }
                var sw = pin; pin = pout; pout = sw;
                var tw = tin; tin = tout; tout = tw;
                if (pin.Count < 3) break;
            }
            tags = tin.ToArray();
            return pin.Count < 3 ? null : pin.ToArray();
        }

        // 1.13: j really lies where the lattice puts it seen from t (step k), and t seen from j, both within 45 deg. Round a nose two fronts of
        // one flood meet askew: there tiles with neighbouring numbers can lie anywhere, and were cut along the wrong edge: torn, overlapping
        // tiles and holes. They count as foreign tiles.
        private bool Beside(Tile t, Tile j, int k)
        {
            bool Fits(Tile a, Tile b, Vector2 step)
            {
                Vector3 d = b.C - a.C;
                var w = new Vector2(Vector3.Dot(d, a.U), Vector3.Dot(d, a.V));
                return w.sqrMagnitude < 1e-8f || Vector2.Dot(w.normalized, step.normalized) > 0.7f;
            }
            return Fits(t, j, pat.StepVec[k]) && Fits(j, t, -pat.StepVec[k]);
        }

        private void Cell(Tile t)
        {
            float gap2 = S.Gap / 2;
            t.Halves = new List<Half>(8);
            t.Cross = null;
            t.Merged = false;
            t.EdgeOwners = new List<Tile>[pat.Edges.Length];
            t.Crease = new bool[pat.Edges.Length];
            var shared = new List<Vector2>(0); // 1.13: squares: the edges growing into an empty site that others grow into too
            for (int e = 0; e < pat.Edges.Length; e++)
            {
                TilePattern.Edge edge = pat.Edges[e];
                Vector3 n3 = t.U * edge.Normal.x + t.V * edge.Normal.y;
                float raw = float.MaxValue;
                List<Tile> owners = null;
                bool toEmpty = false;
                foreach (int k in edge.Owners)
                {
                    if (!tileAt.TryGetValue(SiteKey(t.A + pat.StepA[k], t.B + pat.StepB[k], t.Region), out Tile j)) continue;
                    if (empty != null && empty.Contains(j)) { toEmpty = true; continue; }
                    // 1.13: 1.9 (was 1.6): a lattice sheared by the curvature opened into a dark crack one row long (3.75/5 m adapter)
                    float lim = 1.9f * pat.StepVec[k].magnitude;
                    if ((j.C - t.C).sqrMagnitude >= lim * lim || !Beside(t, j, k)) continue;
                    raw = Math.Min(raw, Meet(t, Top(j) - Top(t), n3));
                    (owners = owners ?? new List<Tile>(2)).Add(j);
                }
                t.EdgeOwners[e] = owners;
                float h = edge.H;
                if (owners != null)
                {
                    Vector2 nrm = edge.Normal;
                    bool crease = false;
                    if (owners.Count == 1 && edge.Owners.Length == 1)
                    {
                        // single neighbour: cut along the true direction to it, so both sides of the joint stay parallel
                        // although the transported frames of neighbours differ a little on doubly curved hulls
                        Vector3 d = owners[0].C - t.C; // direction from the feet, distance from the tops (below)
                        var w = new Vector2(Vector3.Dot(d, t.U), Vector3.Dot(d, t.V));
                        if (w.sqrMagnitude > 1e-8f && Vector2.Dot(w.normalized, nrm) > 0.7f) // within 45Â°
                        {
                            nrm = w.normalized;
                            raw = Meet(t, Top(owners[0]) - Top(t), t.U * nrm.x + t.V * nrm.y);
                            // a crease between the two: both cells end on the crease line (where the tops meet), so
                            // neither tile straddles it and hovers over the far face (DESIGN-v7 Â§4)
                            if (CreaseCut(t, owners[0], w, out Vector2 cn, out float ch))
                            {
                                // 1.13: the lattice cell keeps its shape and is cut at the crease; what is left of the neighbour's
                                // cell on this face is added below (Remainder). Tiles used to be stretched up to the crease: pointed
                                // and oversized ones along the Mk2 chine.
                                if (pat.Shape == TileShape.Brick) { nrm = cn; raw = ch; crease = true; }
                                else { (t.Cross = t.Cross ?? new List<(int, Vector2, float)>(2)).Add((e, cn, ch)); nrm = edge.Normal; raw = edge.H; }
                            }
                        }
                    }
                    float hc = crease ? Mathf.Clamp(raw, 0.05f * h, (deepHull ? 2.5f : 2) * h) : Mathf.Clamp(raw, 0.35f * h, 1.9f * h);
                    t.Crease[e] = crease;
                    t.Halves.Add(new Half { N = nrm, HTile = hc - gap2, HMid = hc, Raw = Math.Max(raw, hc - gap2), Tag = e });
                }
                else
                {
                    Vector2 step = pat.StepVec[edge.Owners[0]];
                    // 1.13: a site in a keep-out, with or without a tile: the tile grows up to the middle of it, else the border stayed ragged
                    // (tested a little farther out too: on a round hull the site itself lies nearer the box than its place in this tile's plane)
                    Vector3 to = t.U * step.x + t.V * step.y;
                    bool kept = S.KeepOut != null && (InKeepOut(t.C + to) || InKeepOut(t.C + to * 1.15f));
                    if (kept && pat.Shape != TileShape.Brick) { shared.Add(edge.Normal); h *= KeepOutGrow; }
                    else if (toEmpty || kept)
                    {
                        Tile heir = null;
                        bool sliver = tileAt.TryGetValue(SiteKey(t.A + pat.StepA[edge.Owners[0]], t.B + pat.StepB[edge.Owners[0]], t.Region), out Tile j) && slivers.TryGetValue(j, out heir);
                        if (!sliver && pat.Edges.Length == 4) shared.Add(edge.Normal);
                        h *= sliver ? heir == null || heir == t ? SliverGrow : 1 : HasClip ? SliverGrow : EmptyGrow;
                    }
                    t.Halves.Add(new Half { N = edge.Normal, HTile = h - gap2, HMid = h, Raw = h - gap2, Tag = TagBorder });
                }
            }

            // foreign tiles: close, same side, but no lattice neighbour (seams where flood fronts meet). The dedupe in
            // Claim leaves up to 1.6 pitches between the two fronts, so a nominal edge facing a foreign tile may
            // grow towards it (up to SeamGrow * h); the bisector below then closes the joint to Gap.
            int nominalEdges = t.Halves.Count;
            if (t.Cross != null)
                foreach (var (e, n, h) in t.Cross)
                {
                    int slot = t.Crease.Length;
                    Array.Resize(ref t.Crease, slot + 1);
                    Array.Resize(ref t.EdgeOwners, slot + 1);
                    t.Crease[slot] = true;
                    t.EdgeOwners[slot] = t.EdgeOwners[e];
                    t.Halves.Add(new Half { N = n, HTile = h - gap2, HMid = h, Raw = h, Tag = slot });
                }
            foreach (Tile j in Near(t.C, SeamReach * s))
            {
                int da = j.A - t.A, db = j.B - t.B;
                Vector3 to3 = j.C - t.C;
                // the diagonal neighbour on the other side of that site: the two share it along the bisector (they overlapped)
                bool share = j.Region == t.Region && (pat.Edges.Length == 6 ? pat.StepIndex(da, db) < 0 && to3.sqrMagnitude < 3.5f * s * s : Math.Abs(da) == 1 && Math.Abs(db) == 1) &&
                             shared.Exists(q => Vector3.Dot(to3.normalized, t.U * q.x + t.V * q.y) > 0.5f);
                if (j == t || empty != null && empty.Contains(j) || Vector3.Dot(j.N, t.N) <= 0.3f || Split(t.Body, j.Body) || !share &&
                    // 1.13: diagonal neighbours in a lattice sheared by the curvature can lie nearly side by side: they overlapped (Mk1 cockpit)
                    j.Region == t.Region && (pat.StepIndex(da, db) is int st && st >= 0 && Beside(t, j, st) || st < 0 && Math.Abs(da) <= 1 && Math.Abs(db) <= 1 && to3.sqrMagnitude > 1.44f * s * s * t.Size * t.Size)) continue; // Size: a capsule's small upper tiles
                Vector3 d = Top(j) - Top(t);
                var w = new Vector2(Vector3.Dot(d, t.U), Vector3.Dot(d, t.V));
                float beta = w.magnitude;
                if (beta < 1e-4f) continue;
                Vector2 dir = w / beta;
                bool facing = false;
                for (int e = 0; e < nominalEdges && !share; e++)
                {
                    Half he = t.Halves[e];
                    // 1.13 cockpits: 60 deg: an edge looking between two foreign tiles closes the corner there too
                    float to = Vector2.Dot(he.N, dir);
                    if (he.Tag != TagBorder || to < (HasClip ? 0.5f : 0.85f)) continue;
                    facing |= to >= 0.85f;
                    float hg = SeamGrow * pat.Edges[e].H;
                    he.HTile = hg - gap2; he.HMid = hg; he.Raw = he.HTile;
                    t.Halves[e] = he;
                }
                // beyond 1.25 pitches the nominal cells cannot touch: only a tile in front of an open edge matters
                if (!facing && !share && to3.sqrMagnitude > 1.5625f * s * s) continue;
                float m = Meet(t, d, t.U * dir.x + t.V * dir.y);
                // DESIGN-v10 G6: where fronts meet, each side's midline is its own estimate; with joint 0 the slightly tilted
                // tops would overlap by a fraction of a mm, so keep 0.3 mm back on either side (the joint sheet closes it)
                t.Halves.Add(new Half { N = dir, HTile = m - Math.Max(gap2, 0.0003f), HMid = m, Raw = m, Tag = TagForeign, Other = j });
            }

            if (S.StraightBorder && S.Unrolled && !t.Strip)
            {
                // straight cut in the unrolled lattice coordinates: the tile frame runs along the lattice axes
                Vector2 lp = pat.Position(t.A, t.B);
                t.Halves.Add(new Half { N = new Vector2(1, 0), HTile = footW / 2 - lp.x, HMid = footW / 2 - lp.x, Raw = footW / 2 - lp.x, Tag = TagFootprint });
                t.Halves.Add(new Half { N = new Vector2(-1, 0), HTile = footW / 2 + lp.x, HMid = footW / 2 + lp.x, Raw = footW / 2 + lp.x, Tag = TagFootprint });
                t.Halves.Add(new Half { N = new Vector2(0, 1), HTile = footH / 2 - lp.y, HMid = footH / 2 - lp.y, Raw = footH / 2 - lp.y, Tag = TagFootprint });
                t.Halves.Add(new Half { N = new Vector2(0, -1), HTile = footH / 2 + lp.y, HMid = footH / 2 + lp.y, Raw = footH / 2 + lp.y, Tag = TagFootprint });
            }
            else if (S.StraightBorder)
            {
                float lift = S.SurfaceOffset + S.Thickness; // trim the top, not the base
                for (int i = 0; i < 4; i++)
                {
                    Vector3 axis = i < 2 ? decalU : decalV;
                    if ((i & 1) == 1) axis = -axis;
                    float half = (i < 2 ? S.Width : S.Height) / 2;
                    var n2 = new Vector2(Vector3.Dot(t.U, axis), Vector3.Dot(t.V, axis));
                    float len = n2.magnitude;
                    if (len < 0.05f) continue;
                    float h = (half - Vector3.Dot(t.C - origin, axis) - lift * Vector3.Dot(t.N, axis)) / len;
                    t.Halves.Add(new Half { N = n2 / len, HTile = h, HMid = h, Raw = h, Tag = TagFootprint });
                }
            }

            bool gone = false;
            if (rings) gone = RingHalves(t); // 1.13
            else if (HasClip)
            {
                // union: the plane (or region edge) the tile centre lies deepest inside (near the corner of two, the tile keeps one side)
                Vector4 best = default;
                float bd = float.MaxValue;
                CoverRegion bestRegion = null;
                if (S.ClipPlanes != null)
                    foreach (Vector4 c in S.ClipPlanes)
                    {
                        float dc = c.x * t.C.x + c.y * t.C.y + c.z * t.C.z + c.w;
                        if (dc < bd) { bd = dc; best = c; }
                    }
                if (S.Regions != null)
                    foreach (CoverRegion r in S.Regions)
                    {
                        float dr = RegionDistFast(r, t.C, out Vector4 pl);
                        if (dr < bd) { bd = dr; best = pl; bestRegion = r; }
                    }
                if (bestRegion != null && bd < s) gone |= RegionHalves(t, bestRegion, bd >= 0);
                else if (best == default) gone |= bd > 0; // far outside every region (no edge near)
                else gone |= PlaneHalf(t, best);
            }
            if (cuts != null)
                foreach (Vector4 c in cuts) gone |= PlaneHalf(t, c);
            if (S.CeramicSideDeg > 0 && S.CeramicPlanes != null)
                foreach (Vector4 c in S.CeramicPlanes) gone |= PlaneHalf(t, c);
            OccupiedHalves(t);
            gone |= KeepOutHalves(t);
            if (carbonBorderActive) gone |= CarbonBorderHalves(t);
            t.O = gone ? null : ClipCell(t.Halves, 0, out t.Tags);
            Vector2[] mid = ClipCell(t.Halves, 1, out _);
            t.MidArea = mid != null ? Math.Abs(Shoelace(mid)) : 0;
            if (edgeTri != null && t.O != null)
            {
                float full = Math.Abs(Shoelace(t.O));
                CutAtRims(t);
                t.MidArea *= Math.Abs(Shoelace(t.O)) / full;
            }
            if (t.O != null && t.Cross != null) AddRemainders(t);
            bool atCut = t.Tags != null && Array.IndexOf(t.Tags, TagFootprint) >= 0;
            if (t.O == null || Math.Abs(Shoelace(t.O)) < (atCut ? 0.006f : 0.02f) * pat.CellArea) t.State = 0;
        }

        // 1.13: the part of the cell of t's neighbour across edge e that lies on t's side of the crease between them, in t's frame, cut by
        // everything that cuts t (crease, borders, keep-outs). Null if nothing is left. depth: how far it reaches beyond the edge.
        private Vector2[] Remainder(Tile t, int e, out int[] tags, out float depth)
        {
            var hs = new List<Half>(10);
            Vector2 d = pat.StepVec[e];
            int back = (e + pat.Edges.Length / 2) % pat.Edges.Length;
            for (int k = 0; k < pat.Edges.Length; k++)
                hs.Add(new Half { N = pat.Edges[k].Normal, HTile = pat.Edges[k].H - S.Gap / 2 + Vector2.Dot(pat.Edges[k].Normal, d), Tag = k == back ? TagShared : TagBorder });
            for (int k = pat.Edges.Length; k < t.Halves.Count; k++) hs.Add(t.Halves[k]);
            Vector2[] f = ClipCell(hs, 0, out tags);
            depth = 0;
            if (f == null) return null;
            foreach (Vector2 p in f) depth = Math.Max(depth, Vector2.Dot(p, pat.Edges[e].Normal) - pat.Edges[e].H);
            return f;
        }

        // Several tiles of one face can border the same remainder: it goes to the one facing the crease most squarely, then the lower site.
        private bool OwnsRemainder(Tile t, int e, Vector2 n)
        {
            Tile j = t.EdgeOwners[e][0];
            int half = pat.StepA.Length / 2;
            float mine = Vector2.Dot(pat.Edges[e].Normal, n);
            for (int k = 0; k < pat.StepA.Length; k++)
            {
                int from = (k + half) % pat.StepA.Length; // the edge that tile sees j through
                float its = Vector2.Dot(pat.Edges[from].Normal, n);
                if (from == e || its < mine - 0.02f || !tileAt.TryGetValue(SiteKey(j.A + pat.StepA[k], j.B + pat.StepB[k], t.Region), out Tile o) ||
                    o.State == 0 || empty != null && empty.Contains(o) || Vector3.Dot(o.HF, t.HF) < cosPlanar) continue;
                Vector3 d = j.C - o.C;
                if (!CreaseCut(o, j, new Vector2(Vector3.Dot(d, o.U), Vector3.Dot(d, o.V)), out _, out _)) continue;
                if (its > mine + 0.02f || SiteKey(o.A, o.B, o.Region) < SiteKey(t.A, t.B, t.Region)) return false;
            }
            return true;
        }

        // Shallow remainders join the tile next to them, so no slivers run along the crease.
        private void AddRemainders(Tile t)
        {
            foreach (var (e, n, _) in t.Cross)
            {
                int i = Array.IndexOf(t.Tags, e);
                if (i < 0) continue;
                Vector2[] f = Remainder(t, e, out int[] ft, out float depth);
                int j = f == null ? -1 : Array.IndexOf(ft, TagShared);
                if (j < 0 || depth < 0.0005f || depth >= CreasePiece * s || !OwnsRemainder(t, e, n)) continue;
                // t's edge p -> q is replaced by the remainder's outline from p round to q
                var o = new List<Vector2>(t.O);
                var tg = new List<int>(t.Tags);
                int m = f.Length;
                tg[i] = ft[(j + 1) % m];
                for (int k = 2; k < m; k++)
                {
                    o.Insert(i + k - 1, f[(j + k) % m]);
                    tg.Insert(i + k - 1, ft[(j + k) % m]);
                }
                t.O = o.ToArray();
                t.Tags = tg.ToArray();
                t.MidArea += Math.Abs(Shoelace(f));
                t.Merged = true;
            }
        }

        // Deep ones become cut tiles of their own: same lattice site (atlas picture) as the neighbour, lying on t's face.
        private void CreasePieces()
        {
            foreach (Tile t in tiles.ToArray())
            {
                if (t.State == 0 || t.Strip || t.Cross == null) continue;
                foreach (var (e, n, _) in t.Cross)
                {
                    Tile j = t.EdgeOwners[e][0];
                    if (Remainder(t, e, out _, out float depth) == null || depth < CreasePiece * s || !OwnsRemainder(t, e, n)) continue;
                    Vector2 d = pat.StepVec[e];
                    var w = new Tile
                    {
                        A = j.A, B = j.B, Virtual = true, W = t.W, C = t.C + t.U * d.x + t.V * d.y, N = t.N, U = t.U, V = t.V, F = t.F, Edge = t.Edge,
                        Halves = new List<Half>(10), EdgeOwners = (List<Tile>[])t.EdgeOwners.Clone(), Crease = t.Crease, Body = t.Body, Region = t.Region,
                        HP = t.HP, HF = t.HF, Lost = j.Lost, State = 1
                    };
                    for (int k = 0; k < pat.Edges.Length; k++)
                    {
                        TilePattern.Edge edge = pat.Edges[k];
                        float h = edge.H;
                        w.EdgeOwners[k] = null;
                        // towards tiles on this face: half way to where they really are
                        if (tileAt.TryGetValue(SiteKey(j.A + pat.StepA[k], j.B + pat.StepB[k], t.Region), out Tile o) && o.State > 0 &&
                            Vector3.Dot(o.HF, t.HF) >= cosPlanar && (o.C - w.C).sqrMagnitude < 2.56f * s * s)
                        {
                            h = Mathf.Clamp(Meet(w, Top(o) - Top(w), w.U * edge.Normal.x + w.V * edge.Normal.y), 0.5f * h, 1.5f * h);
                            w.EdgeOwners[k] = new List<Tile> { o };
                        }
                        w.Halves.Add(new Half { N = edge.Normal, HTile = h - S.Gap / 2, HMid = h, Raw = h, Tag = w.EdgeOwners[k] != null ? k : TagBorder });
                    }
                    for (int k = pat.Edges.Length; k < t.Halves.Count; k++)
                    {
                        Half hp = t.Halves[k];
                        float shift = Vector2.Dot(hp.N, d);
                        hp.HTile -= shift; hp.HMid -= shift; hp.Raw -= shift;
                        w.Halves.Add(hp);
                    }
                    w.O = ClipCell(w.Halves, 0, out w.Tags);
                    if (w.O == null || Math.Abs(Shoelace(w.O)) < 0.006f * pat.CellArea) continue;
                    w.MidArea = Math.Abs(Shoelace(w.O));
                    Place(w);
                    if (w.State == 0) continue;
                    tiles.Add(w);
                    AddToHash(w);
                }
            }
        }

        // DESIGN-v8 B1: straight cut at a clip or cut plane like the footprint (wall, bevel; the top is trimmed, the foot
        // stays inside). True if the tile lies wholly beyond a plane parallel to it.
        private bool PlaneHalf(Tile t, Vector4 pl)
        {
            var n = new Vector3(pl.x, pl.y, pl.z);
            var n2 = new Vector2(Vector3.Dot(t.U, n), Vector3.Dot(t.V, n));
            float len = n2.magnitude, slope = Vector3.Dot(t.N, n);
            // Shallow tapers/shoulders near stack seams (0 < slope <= 0.5) must not pull the cut back behind the seam plane;
            // steeper faces still trim the tile top so it does not overhang, and negative slopes still extend to close V-gaps.
            // 1.13: not on wings: the height cut runs almost along their deck, there the lift put the line decimetres too far out
            float liftOff = S.Wing ? 0 : slope < 0 ? (S.SurfaceOffset + S.Thickness) * slope : slope > 0.5f ? (S.SurfaceOffset + S.Thickness) * (slope - 0.5f) : 0;
            float top = Vector3.Dot(n, t.C) + pl.w + liftOff;
            if (len < 0.05f) return top > 0;
            float h = -top / len;
            if (h < 2.5f * s) t.Halves.Add(new Half { N = n2 / len, HTile = h, HMid = h, Raw = h, Tag = TagFootprint });
            return false;
        }

        // A tile whose centre lies in a cover region: cut straight on every loop edge near it that has the centre on its kept side
        // (loops run with the region on their left), unless just beyond the edge another region or clip plane keeps the hull (charts
        // overlap where the hull turns from one to the next). Narrow strips (the dark band round the Mk3 cockpit) get both sides.
        // A tile centred just outside (it hangs over the region's border) is cut on every edge near it that has the centre beyond it
        // as well (at a corner of the region both; in a notch of it that takes a little too much).
        private bool RegionHalves(Tile t, CoverRegion r, bool outside)
        {
            bool gone = false;
            float reach = 1.15f * s + S.Thickness;
            Vector3 rel = t.C - r.O;
            var q = new Vector2(Vector3.Dot(rel, r.A), Vector3.Dot(rel, r.B));
            // candidate edges nearest first; one cut per direction (outward normals more than ~18 deg apart): both sides of a band
            // and both edges at a corner and along a bend, but not the many nearly parallel short edges of a wavy border (each a
            // cut that takes a sliver; RCS cut-outs are balls, see KeepOutHalves)
            var cand = new List<(float d, Vector2 dir, Vector4 plane)>();
            RegionGrid g = GridOf(r);
            int gx = Mathf.Clamp((int)Math.Floor((q.x - g.X0) / g.Cell), 0, g.W - 1), gy = Mathf.Clamp((int)Math.Floor((q.y - g.Y0) / g.Cell), 0, g.H - 1);
            foreach (var (a, b) in g.Edges[gy * g.W + gx])
            {
                Vector2 ab = b - a;
                if (ab.sqrMagnitude < 1e-12f) continue;
                float u = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                Vector2 near2 = a + ab * u;
                float d2 = (near2 - q).sqrMagnitude;
                if (d2 > reach * reach) continue;
                bool right = ab.x * (q.y - a.y) - ab.y * (q.x - a.x) < 0; // centre beyond the edge
                if (right && !outside) continue;
                Vector3 n = (r.A * ab.y - r.B * ab.x).normalized, p0 = r.O + r.A * a.x + r.B * a.y;
                if (!right)
                {
                    Vector3 beyond = r.O + r.A * near2.x + r.B * near2.y + n * 0.01f;
                    beyond += t.N * Vector3.Dot(t.C - beyond, t.N); // at the tile's height above the hull
                    if (KeptElsewhere(beyond, r)) continue;
                }
                cand.Add((d2, new Vector2(ab.y, -ab.x).normalized, new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, p0))));
            }
            cand.Sort((x, y) => x.d.CompareTo(y.d));
            var taken = new List<Vector2>();
            foreach (var (_, dir, plane) in cand)
            {
                if (taken.Exists(o => Vector2.Dot(o, dir) > 0.985f)) continue;
                taken.Add(dir);
                gone |= PlaneHalf(t, plane);
            }
            // the domain's border too (where the next chart takes over), unless that chart keeps the hull beyond it
            if (r.Domain != null)
                foreach (Vector4 c in r.Domain)
                {
                    var cn = new Vector3(c.x, c.y, c.z);
                    float dc = Vector3.Dot(cn, t.C) + c.w;
                    if (dc > 0 || dc < -reach) continue;
                    Vector3 beyond = t.C - cn * (dc - 0.01f);
                    if (!KeptElsewhere(beyond, r)) gone |= PlaneHalf(t, c);
                }
            return gone;
        }

        private bool KeptElsewhere(Vector3 p, CoverRegion except)
        {
            if (S.ClipPlanes != null)
                foreach (Vector4 c in S.ClipPlanes) if (c.x * p.x + c.y * p.y + c.z * p.z + c.w <= 0) return true;
            foreach (CoverRegion o in S.Regions)
                if (o != except && RegionDistFast(o, p, out _) < 0) return true;
            return false;
        }

        // ---------- keep-out boxes (DESIGN-v10 G4) ----------

        // Straight cut at the face of each keep-out box near the tile: the face the tile centre lies farthest outside of. The
        // box lies wholly behind any of its face planes, so the cut tile never reaches into it (at a box corner the cut follows
        // one face). A tile centred inside a box is dropped; its neighbours then grow towards the empty site (Regrow) and are
        // cut at the box in turn. True if the tile is gone.
        private bool KeepOutHalves(Tile t)
        {
            if (S.KeepOut == null) return false;
            bool gone = false;
            for (int i = 0; i + 3 < S.KeepOut.Length; i += 4)
            {
                Vector3 c = S.KeepOut[i], d = t.C - c;
                // 1.13: a box wholly past the cover's cut takes nothing from it (beside its corner the tile lost a triangle)
                if (cuts != null && Array.Exists(cuts, p => Beyond(p, i))) continue;
                float h1 = S.KeepOut[i + 1].magnitude, h2 = S.KeepOut[i + 2].magnitude, h3 = S.KeepOut[i + 3].magnitude;
                if (S.KeepOutLoops != null && S.KeepOutLoops.TryGetValue(i / 4, out Vector3[] loop))
                {
                    // 1.13: a window's outline: cut square to the way to its nearest point
                    Vector3 axis = S.KeepOut[i + 3] / h3, off = Vector3.zero, side = Vector3.zero;
                    if (Math.Abs(Vector3.Dot(d, axis)) > h3) continue;
                    if (InKeepOut(S, t.C, i)) return true;
                    float near = float.MaxValue;
                    for (int k = 0; k < loop.Length; k++)
                    {
                        Vector3 ab = loop[(k + 1) % loop.Length] - loop[k], ap = t.C - loop[k];
                        ap -= axis * Vector3.Dot(ap, axis);
                        ab -= axis * Vector3.Dot(ab, axis); // seen along the axis: an outline's depth turned the cut out of the tile's plane
                        ap -= ab * Mathf.Clamp01(Vector3.Dot(ap, ab) / Math.Max(ab.sqrMagnitude, 1e-12f));
                        if (ap.sqrMagnitude < near) { near = ap.sqrMagnitude; off = ap; side = Vector3.Cross(axis, ab).normalized; }
                    }
                    if (near > Sq(1.15f * s + S.Thickness)) continue;
                    // a centre on the outline (tiles are moved out of a window up to there): square to that edge, away from the middle
                    Vector3 at = t.C - off, dir = near > 1e-8f ? off.normalized : Vector3.Dot(side, d) < 0 ? -side : side;
                    gone |= PlaneHalf(t, new Vector4(-dir.x, -dir.y, -dir.z, Vector3.Dot(dir, at)));
                    continue;
                }
                if (IsBall(h1, h2, h3))
                {
                    // DESIGN-v11 G3: a cube (RCS nozzle) is kept free as a ball: a round cut-out, each tile cut once on the plane
                    // touching the ball towards the tile centre
                    float dist = d.magnitude;
                    if (dist <= h1) return true;
                    if (dist > h1 + 1.15f * s + S.Thickness) continue;
                    Vector3 dir = d / dist;
                    gone |= PlaneHalf(t, new Vector4(-dir.x, -dir.y, -dir.z, Vector3.Dot(dir, c) + h1));
                    continue;
                }
                float best = float.MinValue, out2 = 0;
                Vector4 plane = default;
                for (int k = 1; k <= 3; k++)
                {
                    Vector3 a = S.KeepOut[i + k];
                    float h = a.magnitude;
                    if (h < 1e-6f) continue;
                    Vector3 n = a / h;
                    float along = Vector3.Dot(d, n), e = Math.Abs(along) - h;
                    if (e > 0) out2 += e * e;
                    if (e <= best) continue;
                    best = e;
                    if (along < 0) n = -n;
                    plane = new Vector4(-n.x, -n.y, -n.z, Vector3.Dot(n, c) + h); // kept: outside this face
                }
                if (best == float.MinValue || out2 > Sq(1.15f * s + S.Thickness)) continue; // degenerate or too far to touch the cell (1.13: a grown one, see kept in Cell)
                if (best <= 0) return true;
                gone |= PlaneHalf(t, plane);
            }
            return gone;
        }

        private bool Beyond(Vector4 cut, int i)
        {
            var n = new Vector3(cut.x, cut.y, cut.z);
            return Vector3.Dot(n, S.KeepOut[i]) + cut.w >= Math.Abs(Vector3.Dot(n, S.KeepOut[i + 1])) + Math.Abs(Vector3.Dot(n, S.KeepOut[i + 2])) + Math.Abs(Vector3.Dot(n, S.KeepOut[i + 3]));
        }

        private bool InKeepOut(Vector3 p) => InKeepOut(S, p);

        private static bool InKeepOut(TileSettings s, Vector3 p)
        {
            for (int i = 0; s.KeepOut != null && i + 3 < s.KeepOut.Length; i += 4)
                if (InKeepOut(s, p, i)) return true;
            return false;
        }

        private static bool InKeepOut(TileSettings s, Vector3 p, int i)
        {
            float r = s.KeepOut[i + 1].magnitude;
            if (IsBall(r, s.KeepOut[i + 2].magnitude, s.KeepOut[i + 3].magnitude)) return (p - s.KeepOut[i]).sqrMagnitude <= r * r; // 1.13: a ball, no cube
            for (int k = 1; k <= 3; k++)
            {
                Vector3 a = s.KeepOut[i + k];
                if (Math.Abs(Vector3.Dot(p - s.KeepOut[i], a)) > a.sqrMagnitude) return false;
            }
            if (s.KeepOutLoops == null || !s.KeepOutLoops.TryGetValue(i / 4, out Vector3[] loop)) return true;
            for (int k = 0; k < loop.Length; k++) // 1.13: on the centre's side of every edge
            {
                Vector3 n = Vector3.Cross(s.KeepOut[i + 3], loop[(k + 1) % loop.Length] - loop[k]);
                if (Vector3.Dot(n, p - loop[k]) * Vector3.Dot(n, s.KeepOut[i] - loop[k]) < 0) return false;
            }
            return true;
        }

        // 1.13: the accessories sitting on the hull whose outside is lower than the tile tops somewhere (a flat lamp, a battery, a flag; the
        // tiles ran on over them). Every such patch of outside faces, looked at in pieces of up to 3 cm, gives a 16-sided prism round it,
        // turned so that a rectangle stays one. What only runs through the tiles (mast, ladder rung, engine body) fits its hole anyway,
        // so a patch counts only if some of it is seen from above.
        public static List<Foot> Feet(SurfaceIndex hull, TileSettings S)
        {
            var feet = new List<Foot>();
            if (S.Addons == null) return feet;
            float top = S.SurfaceOffset + S.Thickness, size = Math.Max(S.TileSize, 0.05f), fine = Mathf.Clamp(size / 4, 0.01f, 0.03f);
            const float gap = 0.005f;
            foreach (Vector3[] soup in S.Addons)
            {
                if (soup.Length < 3) continue;
                Vector3 lo = soup[0], hi = lo;
                foreach (Vector3 p in soup) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
                var own = new SurfaceIndex(soup, Enumerable.Range(0, soup.Length).ToArray(), (lo + hi) / 2, (hi - lo).magnitude / 2 + 0.1f, 0.05f, 0.02f);
                var low = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 n, bool seen)>();
                void Look(Vector3 a, Vector3 b, Vector3 c, Vector3 fn)
                {
                    Vector3 m = (a + b + c) / 3;
                    float r = Math.Max((a - m).magnitude, Math.Max((b - m).magnitude, (c - m).magnitude));
                    if (r <= 0.15f)
                    {
                        if (!hull.Closest(m, r + top, Vector3.zero, -1.01f, out SurfaceHit h, false)) return;
                        float up = Vector3.Dot(m - h.P, h.FaceN);
                        if (r <= fine)
                        {
                            if (up > -0.01f && up < top - 0.002f && Vector3.Dot(fn, h.FaceN) > 0.3f &&
                                !(S.Obstacle != null && h.Owner >= 0 && h.Owner < S.Obstacle.Length && S.Obstacle[h.Owner]))
                                low.Add((a, b, c, h.FaceN, !own.Raycast(m + h.FaceN * 0.003f, h.FaceN, 1f, -1.01f, out _, false)));
                            return;
                        }
                    }
                    float ab = (a - b).sqrMagnitude, bc = (b - c).sqrMagnitude, ca = (c - a).sqrMagnitude; // halve the longest side
                    if (ab >= bc && ab >= ca) { m = (a + b) / 2; Look(a, m, c, fn); Look(m, b, c, fn); }
                    else if (bc >= ca) { m = (b + c) / 2; Look(a, b, m, fn); Look(a, m, c, fn); }
                    else { m = (c + a) / 2; Look(a, b, m, fn); Look(m, b, c, fn); }
                }
                for (int i = 0; i + 2 < soup.Length; i += 3)
                {
                    Vector3 fn = Vector3.Cross(soup[i + 1] - soup[i], soup[i + 2] - soup[i]);
                    if (fn.sqrMagnitude > 1e-14f) Look(soup[i], soup[i + 1], soup[i + 2], fn.normalized);
                }
                // patches: pieces in the same or a touching cell of one tile (a tile between two patches cannot be fitted to both)
                (int, int, int) At(Vector3 p) => (Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.y / size), Mathf.FloorToInt(p.z / size));
                var cells = low.GroupBy(x => At(x.a)).ToDictionary(g => g.Key, g => g.ToList());
                while (cells.Count > 0)
                {
                    var patch = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 n, bool seen)>();
                    var open = new Stack<(int x, int y, int z)>();
                    open.Push(cells.Keys.First());
                    while (open.Count > 0)
                    {
                        var (x, y, z) = open.Pop();
                        if (!cells.TryGetValue((x, y, z), out var list)) continue;
                        cells.Remove((x, y, z));
                        patch.AddRange(list);
                        for (int k = 0; k < 27; k++) open.Push((x + k % 3 - 1, y + k / 3 % 3 - 1, z + k / 9 - 1));
                    }
                    Vector3 n = Vector3.zero;
                    float area = 0;
                    foreach (var t in patch) { float w = Vector3.Cross(t.b - t.a, t.c - t.a).magnitude / 2; n += t.n * w; if (t.seen) area += w; }
                    if (n.sqrMagnitude < 1e-14f || area == 0) continue;
                    n.Normalize();
                    var pts = patch.SelectMany(t => new[] { t.a, t.b, t.c }).ToList();
                    float low0 = pts.Min(p => Vector3.Dot(n, p)), high0 = pts.Max(p => Vector3.Dot(n, p));
                    // a small foot plate of something tall may sink in: the tile round its stem looks better than a hole
                    if (area < 0.25f * size * size && soup.Max(p => Vector3.Dot(n, p)) > low0 + 2 * top) continue;
                    Vector3 u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized, v = Vector3.Cross(n, u);
                    Vector3 Dir(float deg) => u * Mathf.Cos(deg * Mathf.Deg2Rad) + v * Mathf.Sin(deg * Mathf.Deg2Rad);
                    float Span(Vector3 d) => pts.Max(p => Vector3.Dot(d, p)) - pts.Min(p => Vector3.Dot(d, p));
                    float turn = Enumerable.Range(0, 18).Select(k => 5f * k).OrderBy(d => Span(Dir(d)) * Span(Dir(d + 90))).First();
                    var planes = new List<Vector4>();
                    void Side(Vector3 d, float w) => planes.Add(new Vector4(d.x, d.y, d.z, -w));
                    for (int k = 0; k < 16; k++) { Vector3 d = Dir(turn + 22.5f * k); Side(d, pts.Max(p => Vector3.Dot(d, p)) + gap); }
                    Side(n, high0 + top + 0.05f);
                    Side(-n, 0.03f - low0);
                    Vector3 mid = Vector3.zero;
                    foreach (Vector3 p in pts) mid += p / pts.Count;
                    feet.Add(new Foot { C = mid, R = (float)Math.Sqrt(pts.Max(p => (p - mid).sqrMagnitude)) + top + 0.06f, Planes = planes.ToArray() });
                }
            }
            return feet;
        }

        // 1.13: tiles, carbon edge and joint bed are laid as if no accessory stood there, then its prism is sawn out of the finished mesh: what
        // lies inside goes down onto the hull as dark bed, the cut edges of the tops get a wall. Also for the pre-made cockpit covers.
        // ponytail: the few cm2 under an accessory still count as covered (mass, heat), the colliders run on (it never collides with them)
        public static void CutOut(TileResult r, List<Foot> feet, SurfaceIndex hull)
        {
            r.Feet = feet;
            if (feet.Count == 0) return;
            foreach (PartTiles part in r.Parts)
            {
                var pos = new List<Vector3>(part.Vertices);
                var nrm = new List<Vector3>(part.Normals);
                var uvs = new List<Vector2>(part.Uvs);
                var bed = new List<int>();
                int Add(Vector3 p, Vector3 n, Vector2 t) { pos.Add(p); nrm.Add(n); uvs.Add(t); return pos.Count - 1; }
                void Fan(List<int> to, IEnumerable<int> corners, Vector3 face)
                {
                    int[] c = corners.ToArray();
                    for (int i = 1; i + 1 < c.Length; i++)
                    {
                        Vector3 x = Vector3.Cross(pos[c[i]] - pos[c[0]], pos[c[i + 1]] - pos[c[0]]);
                        if (x.sqrMagnitude < 1e-16f) continue;
                        bool flip = Vector3.Dot(x, face) < 0;
                        to.Add(c[0]); to.Add(c[flip ? i + 1 : i]); to.Add(c[flip ? i : i + 1]);
                    }
                }
                int[] Saw(int[] tri, bool walls, bool floor)
                {
                    var keep = new List<int>(tri.Length);
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        Vector3 a = pos[tri[i]], b = pos[tri[i + 1]], c = pos[tri[i + 2]], m = (a + b + c) / 3;
                        float far = Math.Max((a - m).magnitude, Math.Max((b - m).magnitude, (c - m).magnitude));
                        Vector3 face = Vector3.Cross(b - a, c - a).normalized;
                        List<List<int>> whole = null; // what is left of the triangle, null: untouched
                        foreach (Foot f in feet)
                        {
                            if ((m - f.C).sqrMagnitude > Sq(f.R + far)) continue;
                            var left = new List<List<int>>();
                            bool hit = false;
                            foreach (List<int> poly in whole ?? new List<List<int>> { new List<int> { tri[i], tri[i + 1], tri[i + 2] } })
                            {
                                var outside = new List<List<int>>();
                                List<int> inner = poly;
                                foreach (Vector4 q in f.Planes)
                                {
                                    float D(int k) => Vector3.Dot(q, pos[k]) + q.w;
                                    if (inner.All(k => D(k) > -1e-5f)) { inner = null; break; }
                                    if (inner.All(k => D(k) < 1e-5f)) continue;
                                    var on = new List<int>();
                                    var off = new List<int>();
                                    for (int k = 0; k < inner.Count; k++)
                                    {
                                        int v = inner[k], w = inner[(k + 1) % inner.Count];
                                        float dv = D(v), dw = D(w);
                                        if (dv <= 0) on.Add(v);
                                        if (dv >= 0) off.Add(v);
                                        if (dv * dw >= 0) continue;
                                        float t = dv / (dv - dw);
                                        int x = Add(Vector3.Lerp(pos[v], pos[w], t), Vector3.Lerp(nrm[v], nrm[w], t).normalized, Vector2.Lerp(uvs[v], uvs[w], t));
                                        on.Add(x);
                                        off.Add(x);
                                    }
                                    outside.Add(off);
                                    inner = on;
                                }
                                if (inner == null) { left.Add(poly); continue; } // beside it: not cut at all
                                hit = true;
                                left.AddRange(outside);
                                if (!floor) continue;
                                int Down(int k) => hull.Closest(pos[k], 0.1f, face, 0.3f, out SurfaceHit h) ? Add(h.P + h.N * 0.002f, h.N, uvs[k]) : -1;
                                int[] low = inner.Select(Down).ToArray();
                                if (low.Contains(-1)) continue; // a tile's side wall: no hull facing the same way
                                Fan(bed, low, face);
                                for (int k = 0; walls && k < inner.Count; k++)
                                {
                                    int v = inner[k], w = inner[(k + 1) % inner.Count];
                                    foreach (Vector4 q in f.Planes.Take(f.Planes.Length - 2))
                                    {
                                        if (Math.Abs(Vector3.Dot(q, pos[v]) + q.w) > 2e-5f || Math.Abs(Vector3.Dot(q, pos[w]) + q.w) > 2e-5f) continue;
                                        Vector3 side = -(Vector3)q;
                                        Fan(keep, new[] { Add(pos[v], side, uvs[v]), Add(pos[w], side, uvs[w]), Add(pos[low[(k + 1) % inner.Count]], side, uvs[w]), Add(pos[low[k]], side, uvs[v]) }, side);
                                        break;
                                    }
                                }
                            }
                            if (hit) whole = left;
                        }
                        if (whole == null) { keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); }
                        else foreach (List<int> poly in whole) Fan(keep, poly, face);
                    }
                    return keep.ToArray();
                }
                part.BinTriangles = part.BinTriangles.Select(t => Saw(t, true, true)).ToArray();
                part.CarbonBinTriangles = part.CarbonBinTriangles.Select(t => Saw(t, true, true)).ToArray();
                part.BackTriangles = Saw(part.BackTriangles, false, false);
                part.JointTriangles = Saw(part.JointTriangles, false, true).Concat(bed).ToArray();
                if (pos.Count == part.Vertices.Length) continue;
                part.Vertices = pos.ToArray();
                part.Normals = nrm.ToArray();
                part.Uvs = uvs.ToArray();
            }
        }

        private static float Sq(float x) => x * x;

        // ---------- older decals (DESIGN-v8 B3) ----------

        // Points of older decals' tiles on this surface (same side: within half a tile along the normal) within r of p.
        private IEnumerable<Vector3> OccupiedNear(Vector3 p, Vector3 n, float r)
        {
            if (occupied.Count == 0) yield break;
            HashCell(p, out int x0, out int y0, out int z0);
            for (int x = x0 - 1; x <= x0 + 1; x++)
            for (int y = y0 - 1; y <= y0 + 1; y++)
            for (int z = z0 - 1; z <= z0 + 1; z++)
            {
                if (!occupied.TryGetValue(HashKey(x, y, z), out List<Vector3> list)) continue;
                foreach (Vector3 q in list)
                    if ((q - p).sqrMagnitude < r * r && Math.Abs(Vector3.Dot(q - p, n)) < 0.5f * s) yield return q;
            }
        }

        // An older decal lies on this spot: no tile here, and the flood stops.
        private bool Taken(Vector3 p, Vector3 n)
        {
            foreach (Vector3 _ in OccupiedNear(p, n, 0.4f * s)) return true; // on an older tile (inside one the straight cut leaves at most a sliver)
            return false;
        }

        // The cell ends a joint before the older tiles around it: one straight cut (wall, like the footprint) across the
        // direction to them, at the nearest of their points. Older tiles are convex, so with all their points beyond the
        // line they lie beyond it; in the notches of their border the cut leaves a gap (ponytail: one line per tile).
        private void OccupiedHalves(Tile t)
        {
            Vector2 dir = Vector2.zero;
            var pts = new List<Vector2>();
            foreach (Vector3 q in OccupiedNear(t.C, t.N, s))
            {
                var q2 = new Vector2(Vector3.Dot(q - t.C, t.U), Vector3.Dot(q - t.C, t.V));
                pts.Add(q2);
                dir += q2.normalized / Math.Max(q2.magnitude, 0.1f * s);
            }
            if (pts.Count == 0 || dir.sqrMagnitude < 1e-12f) return;
            dir.Normalize();
            float h = float.MaxValue;
            foreach (Vector2 q2 in pts) h = Math.Min(h, Vector2.Dot(q2, dir));
            h -= S.Gap;
            t.Halves.Add(new Half { N = dir, HTile = h, HMid = h, Raw = h, Tag = TagFootprint });
        }

        // ---------- nose cap ----------

        // DESIGN-v8 B1, cockpit cover only (clip planes set): the tip of a pointed nose is too curved both ways for rigid tiles
        // (holes, blocks). The hull there (Gaussian curvature within 2 tiles like a sphere of radius < 3 tiles, or normals
        // turning by 45 deg within a tile: the rounded rim of the Mk2 nose) gets a conformal cap at tile height; tiles end at
        // its border like at a cut. Tuned on Mk1/Mk2 cockpits (preview/v8). ponytail: cockpits only; nose cones would
        // profit too, enable when their scenes are rechecked.
        private List<SurfaceIndex.ShellTri> CapShell()
        {
            // Only true doubly-curved sharp nose tips (Gaussian curvature, plus local normal-turn extension right at the tip),
            // never long 1D creases/chines or large flat belly faces.
            // 1.9 ceramicAll (CeramicSideDeg >= 89.5): the whole mask is one smooth ceramic shell, no tiles, regions with domains too
            // 1.9: a cover with only stack cuts (pods, landers) gets its ceramic too; without ceramic it stays the whole-part tank path
            bool ceramicAll = S.CeramicSideDeg >= 89.5f;
            if (!HasClip && S.CeramicSideDeg <= 0) return null; // whole parts: FindNoses
            if (!ceramicAll && S.Regions != null && Array.Exists(S.Regions, r => r.Domain != null && r.Domain.Length > 0)) return null;
            List<SurfaceIndex.ShellTri> shell = ceramicAll ? new List<SurfaceIndex.ShellTri>() : surface.CurvedShell(2 * s, Mathf.PI / 2.25f, s, Mathf.Cos(45 * Mathf.Deg2Rad), (_, a, b, c) =>
                ClipDist(a) <= 0 && ClipDist(b) <= 0 && ClipDist(c) <= 0 && Vector3.Dot(Vector3.Cross(b - a, c - a).normalized, decalN) >= cosWrap &&
                Vector3.Cross(b - a, c - a).magnitude <= 4 * s * s);
            if (S.CeramicSideDeg > 0)
            {
                // Smooth untiled ceramic on nose tip + both sides/chines (|dot(faceN, decalN)| <= sin(CeramicSideDeg));
                // belly and upper nose ahead of the windows remain real 3D tiles. Emitted mask-clipped in EmitCeramicShell.
                float sideSin = Mathf.Sin(S.CeramicSideDeg * Mathf.Deg2Rad);
                shellTris = new HashSet<int>();
                // 1.13: with a cap plane the nose tip is what lies beyond it: single narrow facets behind it became RCC slivers between the tiles (Mk2)
                if (S.CeramicPlanes == null || S.CeramicPlanes.Length == 0) foreach (SurfaceIndex.ShellTri st in shell) shellTris.Add(st.Index);
                Vector3 axis = S.TankAxis.sqrMagnitude > 0.5f ? S.TankAxis.normalized : Vector3.zero;
                for (int k = 0; k < surface.TriangleSlots; k++)
                {
                    if (!wrapIn[k] || !surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fn, out int o) || Obstacle(o)) continue;
                    if (axis.sqrMagnitude > 0.5f && Vector3.Dot(fn, axis) < (ceramicAll ? -0.95f : -0.999f)) continue; // 1.9: flat bottoms stay bare
                    // cockpit masks: sides/chines seen from the decal; 1.9 cut-only covers (pods): steep against the part axis, i.e.
                    // the cone wall (within 90 - deg of the axis' normal plane) is tiled, shoulders and rims are ceramic
                    bool tileFace = !ceramicAll && !shellTris.Contains(k) && (((HasClip && !S.CeramicAxis) || axis.sqrMagnitude < 0.5f)
                        ? Math.Abs(Vector3.Dot(fn, decalN)) > sideSin : Math.Abs(Vector3.Dot(fn, axis)) < Mathf.Cos(S.CeramicSideDeg * Mathf.Deg2Rad));
                    if (tileFace && !BeyondCeramicPlane(a) && !BeyondCeramicPlane(b) && !BeyondCeramicPlane(c)) continue;
                    if (surface.Raycast((a + b + c) / 3 + fn * 0.01f, fn, 0.5f, -1.01f, out SurfaceHit inner, false) && !Obstacle(inner.Owner)) continue;
                    // A coarse triangle can span several tile rows. Split it at the actual cap plane
                    // and let the tile walker use the remaining portion.
                    if (tileFace && !Array.Exists(S.CeramicPlanes, pl => PlaneDistance(pl, a) >= 0 && PlaneDistance(pl, b) >= 0 && PlaneDistance(pl, c) >= 0))
                        (partialCaps ??= new HashSet<int>()).Add(k);
                    else shellTris.Add(k);
                }
                return null;
            }
            if (shell.Count == 0) return null;
            shellTris = new HashSet<int>();
            foreach (SurfaceIndex.ShellTri st in shell) shellTris.Add(st.Index);
            return shell;
        }

        private static float PlaneDistance(Vector4 c, Vector3 p) => c.x * p.x + c.y * p.y + c.z * p.z + c.w;

        private bool BeyondCeramicPlane(Vector3 p, float tol = 0)
        {
            if (S.CeramicPlanes != null)
                foreach (Vector4 c in S.CeramicPlanes) if (PlaneDistance(c, p) > tol) return true;
            return false;
        }

        private float TileClipDist(Vector3 p)
        {
            float d = ClipDist(p);
            if (S.CeramicSideDeg > 0 && S.CeramicPlanes != null)
                foreach (Vector4 c in S.CeramicPlanes) d = Math.Max(d, PlaneDistance(c, p));
            return d;
        }

        // 1.9 ceramicAll: no tile anywhere (recess walls and flat bottoms outside the shell stay bare, not tiled)
        private bool OnCap(SurfaceHit h) => S.CeramicSideDeg >= 89.5f ||
            // 1.13: a little beyond the plane still counts as hull: the cells are cut on the plane itself (PlaneHalf), and samples on that
            // very edge landed on either side of it by a fraction of a mm; those tiles were cut short diagonally
            partialCaps != null && partialCaps.Contains(h.Triangle) && BeyondCeramicPlane(h.P, 0.15f * s) ||
            shellTris != null && shellTris.Contains(h.Triangle) ||
            carbonSteepTris != null && carbonSteepTris.Contains(h.Triangle) && !BevelOff(h.Triangle, h.P);

        // The cap as one pseudo tile per owner (bins, areas and thermal like a tile; no collider).
        private void AddCap(List<SurfaceIndex.ShellTri> shell)
        {
            if (shell == null) return;
            var byOwner = new Dictionary<int, Tile>();
            foreach (SurfaceIndex.ShellTri st in shell)
            {
                if (!byOwner.TryGetValue(st.Owner, out Tile t))
                    byOwner[st.Owner] = t = new Tile { Shell = new List<SurfaceIndex.ShellTri>(), Owner = st.Owner, Body = st.Owner, State = 1, Virtual = true };
                t.Shell.Add(st);
                Vector3 an = Vector3.Cross(st.B - st.A, st.C - st.A) * 0.5f;
                t.TileN += an;
                t.Area += an.magnitude;
                t.Hit += (st.A + st.B + st.C) * (an.magnitude / 3);
            }
            foreach (Tile t in byOwner.Values)
            {
                t.Hit /= Math.Max(t.Area, 1e-9f);
                t.TileN = t.TileN.sqrMagnitude > 1e-12f ? t.TileN.normalized : decalN;
                t.C = t.Hit; t.N = t.F = t.TileN;
                t.U = Tangent(Math.Abs(t.TileN.y) < 0.9f ? Vector3.up : Vector3.right, t.TileN);
                t.V = Vector3.Cross(t.U, t.TileN) * vSign;
                t.MidArea = t.Area;
                tiles.Add(t);
            }
        }

        // Cap: hull triangles lifted along the welded vertex normals to the tile top, walls down to the hull at its border.
        private void EmitCap(Tile t, Acc acc, List<TileOutline> outlines)
        {
            List<int> tris = acc.Bins[t.Bin];
            float lift = S.SurfaceOffset + S.Thickness * (t.Filler ? 0.9f : 1f), r = 1e-4f;
            foreach (SurfaceIndex.ShellTri st in t.Shell)
                foreach (Vector3 q in new[] { st.A, st.B, st.C }) r = Math.Max(r, (q - t.C).magnitude);
            float k = 0.1f * s / r; // the whole cap shows the middle of one atlas cell: plain, no stretched tile picture
            Vector2 Flat(Vector3 q) => new Vector2(Vector3.Dot(q - t.C, t.U), Vector3.Dot(q - t.C, t.V)) * k;
            var top = new List<Vector3>();
            var hull = new List<Vector3>();
            foreach (SurfaceIndex.ShellTri st in t.Shell)
            {
                Vector3 fn = Vector3.Cross(st.B - st.A, st.C - st.A), a = st.A + st.NA * lift, b = st.B + st.NB * lift, c = st.C + st.NC * lift;
                // 1.7.2: plain filler pieces take the middle of their cell's picture (projected far out they sampled the atlas margins
                // and showed as white dots along the mask edge)
                int i0 = Add(acc, a, st.NA, st.HasUv ? st.UA : t.Filler ? Uv(t, Vector2.zero) : Uv(t, Flat(st.A)));
                Add(acc, b, st.NB, st.HasUv ? st.UB : t.Filler ? Uv(t, Vector2.zero) : Uv(t, Flat(st.B)));
                Add(acc, c, st.NC, st.HasUv ? st.UC : t.Filler ? Uv(t, Vector2.zero) : Uv(t, Flat(st.C)));
                Tri(acc, tris, i0, i0 + 1, i0 + 2, fn);
                top.Add(a); top.Add(b); top.Add(c);
                hull.Add(st.A); hull.Add(st.B); hull.Add(st.C);
                Vector3 mid = (st.A + st.B + st.C) / 3;
                for (int e = 0; e < 3; e++)
                {
                    if (!(e == 0 ? st.OpenAB : e == 1 ? st.OpenBC : st.OpenCA)) continue;
                    Vector3 p = e == 0 ? st.A : e == 1 ? st.B : st.C, q = e == 0 ? st.B : e == 1 ? st.C : st.A;
                    Vector3 np = e == 0 ? st.NA : e == 1 ? st.NB : st.NC, nq = e == 0 ? st.NB : e == 1 ? st.NC : st.NA;
                    Vector3 outward = Vector3.Cross(q - p, fn);
                    if (Vector3.Dot(outward, p - mid) < 0) outward = -outward;
                    outward.Normalize();
                    int w0 = Add(acc, p + np * lift, outward, Uv(t, Flat(p)));
                    Add(acc, q + nq * lift, outward, Uv(t, Flat(q)));
                    Add(acc, p, outward, Uv(t, Flat(p)));
                    Add(acc, q, outward, Uv(t, Flat(q)));
                    Tri(acc, tris, w0, w0 + 1, w0 + 3, outward);
                    Tri(acc, tris, w0, w0 + 3, w0 + 2, outward);
                }
            }
            outlines?.Add(new TileOutline
            {
                A = t.A, B = t.B, Owner = t.Owner, Virtual = true, Center = t.Hit, N = t.TileN, TopPoint = t.Hit + t.TileN * lift,
                Outline = top.ToArray(), Hull = hull.ToArray(), Area = t.Area
            });
        }

        // ---------- fill (1.6) ----------

        // User: "lieber alles zu als alles perfekt gekachelt". After placing, hull left bare where it should be covered gets filler
        // pieces: the hull triangle cut into pieces of half a tile (partly covered ones split down to 1/16 tile); a piece under
        // no tile (the middle of a joint counts as covered: its sheet closes it; lost tiles count as there) that should be
        // covered is lifted along the face normal to 90 % of the tile height (so tiles win where both overlap: it reads as a
        // joint), walls down to the hull along the hull triangle's edges,
        // textured with the cell picture of the lattice of the nearest tile continued (joints only in the texture). Should be
        // covered: a cockpit mask (clip planes/regions): inside it; else a spot within 4 tiles of the cover, inside the footprint
        // by half a tile (measured from the nearest tile like the flood; the ragged rim of a free border stays), within the
        // wrap line. Never on obstacles, keep-outs, the nose cap, enclosed or under-object faces. Closes the triangular notches
        // where hexagons meet a crease (Mk2 chine) and faces the flood did not walk onto (a Square cover stopping at the Mk2
        // side face that Hex climbed). One pseudo tile per hull triangle (bins by its normal).
        // 1.7.2: a mask band narrower than about a tile (the Mk3 chin band) where the tile sits: the mask ends on both sides of it along
        // one of its axes. Such bands are filled plain and dark instead of with slivers cut on both sides.
        private bool NarrowBand(Tile t)
        {
            float r = 0.6f * s;
            foreach (Vector3 a in new[] { t.U, t.V, (t.U + t.V).normalized, (t.U - t.V).normalized })
                if (ClipDist(t.C + a * r) > 0 && ClipDist(t.C - a * r) > 0) return true;
            return false;
        }

        // 1.7.3: a tile near the mask contour (1.5 tiles) on a face turned more than 30 deg from a lattice neighbour that lies deeper in the
        // mask: the row over the Mk2 chine. The tiles end straight at the crease, the strip beyond is filled plain and dark (trim strip).
        private bool OverCrease(Tile t)
        {
            float d = ClipDist(t.C);
            if (d < -1.5f * s) return false;
            foreach (Tile o in Near(t.C, 1.5f * s))
                if (o != t && !o.Dead && o.Shell == null && ClipDist(o.C) < d - 0.2f * s && Vector3.Dot(o.TileN, t.TileN) < 0.866f) return true;
            return false;
        }

        private const int MaxFillPieces = 40000;
        // edges (1.13, wings): only what was left to the strips (EdgeFace) and no strip reached, at the corners and tips; and beside bandEnds.
        private void Fill(bool voidsOnly = false, bool edges = false)
        {
            // 1.7.1, cockpit masks: a tile reaching more than 5 mm out of the mask goes, the rim fill closes the mask exactly along its
            // contour instead (the jagged edges of 1.7.0; user: "für die schwierigen Formen kannst du es auch einfach schwarz machen")
            if (!voidsOnly && HasClip && S.Regions != null && S.Regions.Length > 0)
                foreach (Tile t in tiles)
                    if (t.Shell == null && t.State > 0 && t.O != null && (Array.Exists(t.O, o => ClipDist(OnPlane(t, o, 0)) > 0.005f) || NarrowBand(t) || OverCrease(t))) t.State = 0;
            var at = new List<Tile>();
            var grid = new CellMap();
            int gx0 = int.MaxValue, gy0 = int.MaxValue, gz0 = int.MaxValue, gx1 = int.MinValue, gy1 = int.MinValue, gz1 = int.MinValue; // the cells in use
            float gc = s;
            (int, int, int) G(Vector3 q) => (Mathf.FloorToInt(q.x / gc), Mathf.FloorToInt(q.y / gc), Mathf.FloorToInt(q.z / gc));
            foreach (Tile t in tiles)
            {
                if (t.Shell != null || t.O == null || t.O.Length < 3 || t.Dead || !(t.State > 0 || t.Lost)) continue;
                var (x, y, z) = G(t.C);
                gx0 = Math.Min(gx0, x); gy0 = Math.Min(gy0, y); gz0 = Math.Min(gz0, z);
                gx1 = Math.Max(gx1, x); gy1 = Math.Max(gy1, y); gz1 = Math.Max(gz1, z);
                grid.Add(CellMap.Key(x, y, z), at.Count);
                at.Add(t);
            }
            if (at.Count == 0) return;
            CellMap.Entry[] entries = grid.Entries;
            Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
            foreach (Tile t in at) { lo = Vector3.Min(lo, t.C); hi = Vector3.Max(hi, t.C); }
            lo -= Vector3.one * 4 * s; hi += Vector3.one * 4 * s;
            bool mask = HasClip;
            // tiles on a coarse grid (4 tiles): which spots are within reach of the cover at all, cheaply
            var coarse = new HashSet<(int, int, int)>();
            (int, int, int) Coarse(Vector3 q) => (Mathf.FloorToInt(q.x / (4 * s)), Mathf.FloorToInt(q.y / (4 * s)), Mathf.FloorToInt(q.z / (4 * s)));
            foreach (Tile t in at) coarse.Add(Coarse(t.C));
            float tol = 0.5f * S.Gap + 0.001f, piece = s / 2; // the middle of a joint counts as covered (its sheet closes it)
            Tile Nearest(Vector3 q, Vector3 n, int rings)
            {
                Tile best = null;
                float bd = float.MaxValue;
                var (x0, y0, z0) = G(q);
                for (int r = 0; r <= rings; r++)
                {
                    int xe = Math.Min(x0 + r, gx1), ye = Math.Min(y0 + r, gy1), ze = Math.Min(z0 + r, gz1);
                    for (int x = Math.Max(x0 - r, gx0); x <= xe; x++)
                        for (int y = Math.Max(y0 - r, gy0); y <= ye; y++)
                        {
                            bool side = x == x0 - r || x == x0 + r || y == y0 - r || y == y0 + r; // else only the two ends in z are on this ring
                            for (int z = side ? Math.Max(z0 - r, gz0) : z0 - r; z <= ze; z += side ? 1 : 2 * r)
                                for (int e = z < gz0 ? 0 : grid.First(CellMap.Key(x, y, z)); e != 0; e = entries[e].Next)
                                {
                                    Tile t = at[entries[e].Value];
                                    if (Vector3.Dot(t.TileN, n) < (mask ? -0.2f : 0.3f)) continue; // 1.7.1 mask: also over a chine (the strip up to the contour)
                                    float d = (t.C - q).sqrMagnitude;
                                    if (d < bd) { bd = d; best = t; }
                                }
                        }
                    if (best != null && r >= 1 && bd < (r * gc) * (r * gc)) break; // nothing nearer in further rings
                }
                return best;
            }
            bool CoveredAt(Vector3 q, Vector3 n)
            {
                // 1.7.2, mask rim (3 cm in from the contour): only 12 mm inside a tile counts as covered, so the rim fill reaches in under
                // the cut tiles' edges (no hull sliver between tile and fill; the tiles stand higher and hide it)
                float rimTol = !voidsOnly && mask && ClipDist(q) > -0.05f ? -0.02f : tol;
                var (x0, y0, z0) = G(q);
                int xe = Math.Min(x0 + 1, gx1), ye = Math.Min(y0 + 1, gy1), ze = Math.Min(z0 + 1, gz1);
                for (int x = Math.Max(x0 - 1, gx0); x <= xe; x++)
                    for (int y = Math.Max(y0 - 1, gy0); y <= ye; y++)
                        for (int z = Math.Max(z0 - 1, gz0); z <= ze; z++)
                            for (int e = grid.First(CellMap.Key(x, y, z)); e != 0; e = entries[e].Next)
                            {
                                Tile t = at[entries[e].Value];
                                // 1.7.3 mask: a tile on the face across a chine (30 deg and more) does not cover the strip beyond it
                                if (Vector3.Dot(t.TileN, n) <= (mask || S.Overlay ? 0.866f : 0.5f) || (t.C - q).sqrMagnitude >= s * s) continue;
                                // under it, the tile above within its drop range (walls close the sag of curved hulls); the top point
                                // straight above q (outlines are drawn along the walker normal, which leans on virtual tiles)
                                float h = Vector3.Dot(q - t.C, t.TileN);
                                if (h > -0.5f * s && h < S.Thickness + 0.02f && Under(t, q + t.TileN * (t.Htop - h), rimTol)) return true;
                            }
                return false;
            }
            var cellTile = new Tile();
            var fillers = new List<Tile>();
            // 1.7.2, overlay fill (the shield of a capped docking port; object space, +y = the port's axis): the top 10 cm are closed even
            // where the doors meet ("lieber zu als perfekt": the slits between the door tips counted as enclosed)
            float apex = float.MinValue;
            if (S.Overlay)
                for (int k = 0; k < surface.TriangleSlots; k++)
                    if (surface.Triangle(k, out Vector3 ta, out Vector3 tb, out Vector3 tc, out _, out int to) && !Obstacle(to)) apex = Math.Max(apex, Math.Max(ta.y, Math.Max(tb.y, tc.y)));
            int pieces = 0;
            float endReach = carbonW + s;
            bool AtEnd(Vector3 q) => bandEnds.Exists(e => (e - q).sqrMagnitude < endReach * endReach);
            bool AtSeam(Vector3 q, Vector3 n) => seams.Count > 0 && Near(q, s).Exists(t => seams.Contains(t) && Vector3.Dot(t.TileN, n) > 0.3f);
            Vector3 axis = !mask && deepHull ? S.TankAxis.normalized : Vector3.zero;
            for (int k = 0; k < surface.TriangleSlots; k++)
            {
                if (shellTris != null && shellTris.Contains(k) || !surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out int o) || Obstacle(o)) continue;
                // 1.7.3: at the port's shield tip every face is filled, wrap or not (the door edges in the slits where the doors meet)
                bool tip = S.Overlay && Math.Max(a.y, Math.Max(b.y, c.y)) > apex - 0.3f;
                bool front = Math.Abs(Vector3.Dot(n, axis)) > 0.92f; // 1.13: an end face standing free round a slimmer part (docking port): narrow and full of recesses
                bool endOnly = edges && !front && !edgeTris.Contains(k);
                if (!wrapIn[k] && !tip || endOnly && seams.Count == 0 && !bandEnds.Exists(q => (SurfaceIndex.ClosestPointOnTriangle(q, a, b, c, out _, out _, out _) - q).sqrMagnitude < endReach * endReach)) continue;
                Vector3 fn = Vector3.Cross(b - a, c - a);
                if (fn.sqrMagnitude < 1e-14f) continue;
                fn.Normalize();
                float edge = Math.Max((b - a).magnitude, Math.Max((c - b).magnitude, (a - c).magnitude));
                // quick reject: no tile within the triangle's reach (mask: the whole mask is filled, any distance)
                Vector3 tl = Vector3.Min(a, Vector3.Min(b, c)), th = Vector3.Max(a, Vector3.Max(b, c));
                if (!mask && (th.x < lo.x || th.y < lo.y || th.z < lo.z || tl.x > hi.x || tl.y > hi.y || tl.z > hi.z)) continue;
                if (!mask)
                {
                    bool any = false;
                    var (cx0, cy0, cz0) = Coarse(tl - Vector3.one * 4 * s);
                    var (cx1, cy1, cz1) = Coarse(th + Vector3.one * 4 * s);
                    for (int x = cx0; x <= cx1 && !any; x++) for (int y = cy0; y <= cy1 && !any; y++) for (int z = cz0; z <= cz1 && !any; z++) any = coarse.Contains((x, y, z));
                    if (!any) continue;
                }
                int m = Mathf.Clamp(Mathf.CeilToInt(edge / piece), 1, 48);
                var pts = new Vector3[(m + 1) * (m + 2) / 2];
                int Idx(int i, int j) => i * (2 * m + 3 - i) / 2 + j;
                for (int i = 0; i <= m; i++) for (int j = 0; i + j <= m; j++) pts[Idx(i, j)] = a + (b - a) * ((float)i / m) + (c - a) * ((float)j / m);
                List<SurfaceIndex.ShellTri> list = null;
                Tile filler = null;
                bool Rim(int ia, int ja, int ib, int jb) => ia == 0 && ib == 0 || ja == 0 && jb == 0 || ia + ja == m && ib + jb == m;
                // a piece partly under tiles is split in four (down to 1/16 tile): the notches between hexagons are thinner than a piece
                bool NearAny(Vector3 q)
                {
                    var (x0, y0, z0) = Coarse(q);
                    for (int x = x0 - 1; x <= x0 + 1; x++) for (int y = y0 - 1; y <= y0 + 1; y++) for (int z = z0 - 1; z <= z0 + 1; z++) if (coarse.Contains((x, y, z))) return true;
                    return false;
                }
                // 1.7: only at the rim, within 1.5 tiles of a real tile (user: real tiles, filling only at the edge); faces the flood
                // never reached stay bare rather than get a stretched picture
                bool WantedCheap(Vector3 q, Tile near, float dq) =>
                    (near != null && dq <= 0 && (mask || (near.C - q).magnitude <= (front ? 4.5f : 1.5f) * s) && (mask ||
                     (S.Unrolled ? InFoot(pat.Position(near.A, near.B) + To2(near, q), q, -0.5f * s) : Inside(q, -0.5f * s)))) && !InKeepOut(q);
                // whether the spot should be covered is asked once per half-tile piece (its middle), its parts inherit the answer; the
                // raycasts (under an object, enclosed) only once a part of it really is bare
                int wanted = -1;   // of the current half-tile piece: -1 raycasts not asked yet, 0 no, 1 yes
                Vector3 wantAt = default;
                void Piece(Vector3 p0, Vector3 p1, Vector3 p2, bool r01, bool r12, bool r20, int depth)
                {
                    if (pieces >= MaxFillPieces) return; // hard ceiling against pathological hulls; the rest stays bare
                    Vector3 q = (p0 + p1 + p2) / 3;
                    if (depth == 0 && endOnly && !AtEnd(q) && !AtSeam(q, fn)) return;
                    bool cq = CoveredAt(q, fn), c0 = CoveredAt(p0, fn), c1 = CoveredAt(p1, fn), c2 = CoveredAt(p2, fn);
                    if (depth == 0)
                    {
                        // the edge middles too: a notch a third of a tile wide fits between corners half a tile apart
                        bool e01 = CoveredAt((p0 + p1) / 2, fn), e12 = CoveredAt((p1 + p2) / 2, fn), e20 = CoveredAt((p2 + p0) / 2, fn);
                        if (cq && c0 && c1 && c2 && e01 && e12 && e20) return;
                        // mask: a piece across the contour counts (it is cut along it below)
                        float dq = mask ? Math.Min(ClipDist(q), Math.Min(ClipDist(p0), Math.Min(ClipDist(p1), ClipDist(p2)))) : ClipDist(q);
                        if (!tip && (!mask && !NearAny(q) || !WantedCheap(q, Nearest(q, fn, mask ? 6 : 4), dq))) return;
                        wanted = -1; wantAt = q;
                        c0 |= e01 || e12 || e20; // partly covered: split
                    }
                    else if (cq && c0 && c1 && c2 || wanted == 0) return;
                    if ((cq || c0 || c1 || c2) && depth < (mask ? 3 : 2))
                    {
                        Vector3 m01 = (p0 + p1) / 2, m12 = (p1 + p2) / 2, m20 = (p2 + p0) / 2;
                        Piece(p0, m01, m20, r01, false, r20, depth + 1);
                        Piece(m01, p1, m12, r01, r12, false, depth + 1);
                        Piece(m20, m12, p2, false, r12, r20, depth + 1);
                        Piece(m01, m12, m20, false, false, false, depth + 1);
                        return;
                    }
                    if (cq) return;
                    // 1.7.3 mask: only a face looking straight into the part counts as inside (the 5-ray test took the Mk2 strip above the
                    // chine, its slanted rays hit the canopy)
                    if (wanted < 0) wanted = !UnderObstacle(wantAt, fn) && (!edges || front || AtEnd(wantAt) || AtSeam(wantAt, fn) || surface.Raycast(wantAt + fn * 0.01f, -fn, 0.02f, 0.17f, out SurfaceHit he, false) && EdgeFace(he)) && (S.Overlay && wantAt.y > apex - 0.3f ||
                        (mask ? !surface.Raycast(wantAt + fn * 0.01f, fn, 0.5f, -1.01f, out _, false) : !Enclosed(wantAt, fn))) ? 1 : 0;
                    if (wanted == 0 || InKeepOut(q)) return;
                    if (voidsOnly && (Math.Max(ClipDist(q), Math.Max(ClipDist(p0), Math.Max(ClipDist(p1), ClipDist(p2)))) > -0.01f || (carbonBorderActive && InCarbonBorder(q, k, fn, -0.008f)))) return;
                    if (voidsOnly && !mask && !front && (!edges || endOnly) && !AtEnd(q))
                    {
                        // On non-mask whole-part hulls (e.g. mk2_1m_Bicoupler), only fill interior voids bracketed by tiles on
                        // opposing sides so the free wrap border keeps its natural tile silhouette.
                        var dirs = new List<Vector3>();
                        foreach (Tile nt in Near(q, 2.2f * s))
                        {
                            if (nt.Dead || !nt.Drawn || nt.Shell != null || Vector3.Dot(nt.TileN, fn) < 0.5f) continue;
                            Vector3 dv = nt.C - q;
                            if (dv.sqrMagnitude > 1e-6f) dirs.Add(dv.normalized);
                        }
                        bool bracketed = false;
                        for (int di = 0; di < dirs.Count && !bracketed; di++)
                            for (int dj = di + 1; dj < dirs.Count && !bracketed; dj++)
                                if (Vector3.Dot(dirs[di], dirs[dj]) < -0.25f) bracketed = true;
                        if (!bracketed) return;
                    }
                    if (mask && !voidsOnly)
                    {
                        // 1.7.1: cut along the mask contour (distances interpolated along the edges), a plain dark piece with a wall there
                        float e0 = TileClipDist(p0), e1 = TileClipDist(p1), e2 = TileClipDist(p2);
                        if (e0 > 0 && e1 > 0 && e2 > 0) return;
                        if (e0 > 0 || e1 > 0 || e2 > 0)
                        {
                            var cp = new List<(Vector3 p, bool cut)>();
                            Vector3[] pv = { p0, p1, p2 };
                            float[] ev = { e0, e1, e2 };
                            bool[] rim = { r01, r12, r20 };
                            for (int i = 0; i < 3; i++)
                            {
                                int j = (i + 1) % 3;
                                if (ev[i] <= 0) cp.Add((pv[i], !rim[i] ? false : true));
                                if (ev[i] <= 0 != ev[j] <= 0) cp.Add((Vector3.Lerp(pv[i], pv[j], ev[i] / (ev[i] - ev[j])), ev[i] <= 0 ? true : rim[i]));
                            }
                            // cp[k].cut: the edge from cp[k] to cp[k+1] is open (wall): the contour or the hull triangle's own edge
                            if (cp.Count < 3) return;
                            pieces++;
                            if (list == null)
                            {
                                list = new List<SurfaceIndex.ShellTri>();
                                filler = new Tile { Shell = list, Owner = o, Body = o, State = 1, Virtual = true, Filler = true };
                            }
                            for (int t2 = 1; t2 + 1 < cp.Count; t2++)
                            {
                                float ar = 0.5f * Vector3.Cross(cp[t2].p - cp[0].p, cp[t2 + 1].p - cp[0].p).magnitude;
                                filler.Area += ar;
                                filler.Hit += (cp[0].p + cp[t2].p + cp[t2 + 1].p) / 3 * ar;
                                list.Add(new SurfaceIndex.ShellTri { Index = k, Owner = o, A = cp[0].p, B = cp[t2].p, C = cp[t2 + 1].p, NA = fn, NB = fn, NC = fn,
                                    OpenAB = t2 == 1 && cp[0].cut, OpenBC = cp[t2].cut, OpenCA = t2 + 2 == cp.Count && cp[cp.Count - 1].cut });
                            }
                            return;
                        }
                    }
                    else if (!InClip(q, 0)) return;
                    if (S.Obstacle != null && (UnderObstacle(p0, fn) || UnderObstacle(p1, fn) || UnderObstacle(p2, fn))) return;
                    Tile near = Nearest(q, fn, mask ? 6 : 4);
                    pieces++;
                    if (list == null)
                    {
                        list = new List<SurfaceIndex.ShellTri>();
                        filler = new Tile { Shell = list, Owner = o, Body = o, State = 1, Virtual = true, Filler = true, A = near?.A ?? 0, B = near?.B ?? 0 };
                    }
                    float area = 0.5f * Vector3.Cross(p1 - p0, p2 - p0).magnitude;
                    filler.Area += area;
                    filler.Hit += q * area;
                    // walls only along the hull triangle's own edges (inside it they stood in zigzags along the tiles' edges)
                    if (near == null)
                    {
                        list.Add(new SurfaceIndex.ShellTri { Index = k, Owner = o, A = p0, B = p1, C = p2, NA = fn, NB = fn, NC = fn, OpenAB = r01, OpenBC = r12, OpenCA = r20 });
                        return;
                    }
                    // the nearest tile's lattice continued over the piece, cut along its cell borders: each part shows its cell's picture
                    Vector2 basePos = pat.Position(near.A, near.B);
                    Vector2 q0 = basePos + To2(near, p0), q1 = basePos + To2(near, p1), q2 = basePos + To2(near, p2);
                    float d2 = (q1.x - q0.x) * (q2.y - q0.y) - (q1.y - q0.y) * (q2.x - q0.x);
                    // seen edge-on from the nearest tile's plane (projection squashed below a tenth of its area): one plain piece
                    // 1.7.3 mask: on a face turned away from the nearest tile (the strip over a chine) too, plain and dark
                    if (Math.Abs(d2) < 0.2f * Vector3.Cross(p1 - p0, p2 - p0).magnitude || mask && Vector3.Dot(near.TileN, fn) < 0.866f)
                    {
                        list.Add(new SurfaceIndex.ShellTri { Index = k, Owner = o, A = p0, B = p1, C = p2, NA = fn, NB = fn, NC = fn, OpenAB = r01, OpenBC = r12, OpenCA = r20 });
                        return;
                    }
                    if (depth >= 2) // slivers along a tile edge: one cell picture each, not worth cutting
                    {
                        Vector2 qm = (q0 + q1 + q2) / 3;
                        float dt = pat.E1.x * pat.E2.y - pat.E1.y * pat.E2.x;
                        int la = Mathf.RoundToInt((qm.x * pat.E2.y - qm.y * pat.E2.x) / dt), lb = Mathf.RoundToInt((pat.E1.x * qm.y - pat.E1.y * qm.x) / dt);
                        cellTile.A = la; cellTile.B = lb;
                        Vector2 cc = pat.Position(la, lb);
                        list.Add(new SurfaceIndex.ShellTri { Index = k, Owner = o, A = p0, B = p1, C = p2, NA = fn, NB = fn, NC = fn, HasUv = true,
                            UA = Uv(cellTile, q0 - cc), UB = Uv(cellTile, q1 - cc), UC = Uv(cellTile, q2 - cc), OpenAB = r01, OpenBC = r12, OpenCA = r20 });
                        return;
                    }
                    Vector3 At(Vector2 x)
                    {
                        float wb = Mathf.Clamp01(((x.x - q0.x) * (q2.y - q0.y) - (x.y - q0.y) * (q2.x - q0.x)) / d2);
                        float wc = Mathf.Clamp(((q1.x - q0.x) * (x.y - q0.y) - (q1.y - q0.y) * (x.x - q0.x)) / d2, 0, 1 - wb);
                        return p0 * (1 - wb - wc) + p1 * wb + p2 * wc;
                    }
                    bool OnSeg(Vector2 x, Vector2 a2, Vector2 b2)
                    {
                        Vector2 e = b2 - a2;
                        float len2 = e.sqrMagnitude;
                        if (len2 < 1e-14f) return false;
                        float cr = e.x * (x.y - a2.y) - e.y * (x.x - a2.x);
                        return cr * cr <= 1e-10f * len2;
                    }
                    bool RimEdge(Vector2 x, Vector2 y) => r01 && OnSeg(x, q0, q1) && OnSeg(y, q0, q1) || r12 && OnSeg(x, q1, q2) && OnSeg(y, q1, q2) || r20 && OnSeg(x, q2, q0) && OnSeg(y, q2, q0);
                    ForCells(q0, q1, q2, (la, lb, poly) =>
                    {
                        cellTile.A = la; cellTile.B = lb;
                        Vector2 cc = pat.Position(la, lb);
                        for (int t = 1; t + 1 < poly.Count; t++)
                        {
                            Vector2 x0 = poly[0], x1 = poly[t], x2 = poly[t + 1];
                            list.Add(new SurfaceIndex.ShellTri
                            {
                                Index = k, Owner = o, A = At(x0), B = At(x1), C = At(x2), NA = fn, NB = fn, NC = fn, HasUv = true,
                                UA = Uv(cellTile, x0 - cc), UB = Uv(cellTile, x1 - cc), UC = Uv(cellTile, x2 - cc),
                                OpenAB = RimEdge(x0, x1), OpenBC = RimEdge(x1, x2), OpenCA = RimEdge(x2, x0)
                            });
                        }
                    });
                }
                for (int i = 0; i < m; i++)
                    for (int j = 0; i + j < m; j++)
                    {
                        Piece(pts[Idx(i, j)], pts[Idx(i + 1, j)], pts[Idx(i, j + 1)], Rim(i, j, i + 1, j), Rim(i + 1, j, i, j + 1), Rim(i, j + 1, i, j), 0);
                        if (i + j < m - 1)
                            Piece(pts[Idx(i + 1, j)], pts[Idx(i + 1, j + 1)], pts[Idx(i, j + 1)], Rim(i + 1, j, i + 1, j + 1), Rim(i + 1, j + 1, i, j + 1), Rim(i, j + 1, i + 1, j), 0);
                    }
                if (filler == null || list.Count == 0 || filler.Area <= 0) continue;
                if (tip) // 1.7.3: at the shield tip also the reverse side, so the slits where the doors meet are closed from either side
                    foreach (SurfaceIndex.ShellTri st in list.ToArray())
                        list.Add(new SurfaceIndex.ShellTri { Index = st.Index, Owner = st.Owner, A = st.A, B = st.C, C = st.B, NA = -st.NA, NB = -st.NC, NC = -st.NB,
                            HasUv = st.HasUv, UA = st.UA, UB = st.UC, UC = st.UB });
                filler.Hit /= filler.Area;
                filler.C = filler.Hit;
                filler.TileN = filler.N = filler.F = fn;
                filler.U = Tangent(Math.Abs(fn.y) < 0.9f ? Vector3.up : Vector3.right, fn);
                filler.V = Vector3.Cross(filler.U, fn) * vSign;
                filler.MidArea = filler.Area;
                fillers.Add(filler);
            }
            tiles.AddRange(fillers);
        }

        // The triangle (lattice plane, pattern coordinates) cut by the cells of the lattice: piece(la, lb, polygon) for each
        // non-empty part (polygon reused between calls).
        private readonly List<Vector2> cellPoly = new List<Vector2>(), cellNext = new List<Vector2>();
        private void ForCells(Vector2 pa, Vector2 pb, Vector2 pc, Action<int, int, List<Vector2>> piece)
        {
            float det = pat.E1.x * pat.E2.y - pat.E1.y * pat.E2.x;
            Vector2 mn = Vector2.Min(pa, Vector2.Min(pb, pc)), mx = Vector2.Max(pa, Vector2.Max(pb, pc));
            int la0 = int.MaxValue, la1 = int.MinValue, lb0 = int.MaxValue, lb1 = int.MinValue;
            foreach (Vector2 q in new[] { mn, mx, new Vector2(mn.x, mx.y), new Vector2(mx.x, mn.y) })
            {
                float fa = (q.x * pat.E2.y - q.y * pat.E2.x) / det, fb = (pat.E1.x * q.y - pat.E1.y * q.x) / det;
                la0 = Math.Min(la0, Mathf.FloorToInt(fa) - 1); la1 = Math.Max(la1, Mathf.CeilToInt(fa) + 1);
                lb0 = Math.Min(lb0, Mathf.FloorToInt(fb) - 1); lb1 = Math.Max(lb1, Mathf.CeilToInt(fb) + 1);
            }
            if (!(mx.x - mn.x < 8 * s && mx.y - mn.y < 8 * s)) return; // a piece is a quarter tile at most (also catches NaN)
            for (int la = la0; la <= la1; la++)
                for (int lb = lb0; lb <= lb1; lb++)
                {
                    Vector2 cc = pat.Position(la, lb);
                    if (cc.x < mn.x - s || cc.y < mn.y - s || cc.x > mx.x + s || cc.y > mx.y + s) continue;
                    List<Vector2> poly = cellPoly, next = cellNext;
                    poly.Clear(); poly.Add(pa); poly.Add(pb); poly.Add(pc);
                    foreach (TilePattern.Edge e in pat.Edges)
                    {
                        next.Clear();
                        for (int k = 0; k < poly.Count; k++)
                        {
                            Vector2 p = poly[k], q = poly[(k + 1) % poly.Count];
                            float dp = Vector2.Dot(p - cc, e.Normal) - e.H, dq = Vector2.Dot(q - cc, e.Normal) - e.H;
                            if (dp <= 0) next.Add(p);
                            if ((dp < 0) != (dq < 0) && dp != dq) next.Add(Vector2.Lerp(p, q, dp / (dp - dq)));
                        }
                        var sw = poly; poly = next; next = sw;
                        if (poly.Count < 3) break;
                    }
                    if (poly.Count >= 3) piece(la, lb, poly);
                }
        }

        // p under tile t: inside its outline grown by tol (in t's frame)
        private static bool Under(Tile t, Vector3 p, float tol)
        {
            Vector2 q = To2(t, p);
            float sign = Shoelace(t.O) >= 0 ? 1 : -1;
            for (int k = 0; k < t.O.Length; k++)
            {
                Vector2 a = t.O[k], b = t.O[(k + 1) % t.O.Length], e = b - a;
                float len = e.magnitude;
                if (len < 1e-6f) continue;
                if ((e.x * (q.y - a.y) - e.y * (q.x - a.x)) * sign < -tol * len) return false;
            }
            return true;
        }

        // ---------- placing ----------

        // Drops a point of the tile plane onto the surface; false if it misses or lands on a spot too steep for this tile.
        private bool Drop(Tile t, Vector2 p, out SurfaceHit h, int gap = 0)
        {
            Vector3 x = t.C + t.U * p.x + t.V * p.y;
            if (!surface.Raycast(x + t.N * dropHeight, -t.N, 2 * dropHeight, 0.17f, out h, false) || OnCap(h)) return false;
            // never onto another body when one of them moves on its own (control surface flap): cut at its border
            if (Split(h.Owner, t.Body)) { t.SplitOther = h.Owner; return false; }
            // border samples of a tile that hovered there (second placement, see Place): cut where the hull falls away
            // (inner edges only where the hull also turns away by more than CreaseDeg: the rest of the cover runs on there)
            // On a cockpit a cut may cross an originally internal edge. During refit that edge
            // must obey the same limit or the next bisection recreates the hanging corner.
            if (t.GapCut && (HasClip || gap > 0) && Vector3.Dot(h.P - t.C, t.GapN) < t.GapMin &&
                (HasClip || gap == 1 || Vector3.Dot(h.FaceN, t.GapN) < cosCrease)) return false;
            // a rigid tile cannot hover far above a hull that falls away (past a chamfer, down a steep face): every tile
            // ends where the hull leaves its plane by DepthLimit, so cut edges of neighbours line up whatever their frames
            if (Math.Abs(Vector3.Dot(h.P - t.C, t.N)) > depthLimit) return false;
            if (!InWrap(h) || OnEdge(h) || UnderObstacle(h.P, t.N)) return false;
            // Cockpit masks: enforce the exact mask contour on every tile drop sample so PlaceOnce's bisection trims border
            // tiles smoothly along curved/concave contours without overhanging spikes or deleting whole border rows.
            // 1.13: 5 mm: a tile over a bend lands that far beyond the line it was cut on, and was cut short diagonally (dark triangles, Mk2 windshield)
            if (HasClip && !InClip(h.P, 0.005f)) return false;
            if (carbonBorderActive && InCarbonBorder(h.P, h.Triangle, h.FaceN, edgeMode ? -0.004f : 0.001f)) return false;
            if (t.Strip) return Vector3.Dot(h.FaceN, t.F) >= cosPlanar;
            // a flat face narrower than a tile beyond a crease (chamfer of a wing edge) gets strip tiles of its own:
            // the tile ends exactly on the crease line instead of hovering over the chamfer
            if (Vector3.Dot(h.FaceN, t.F) < cosCrease && ForStrips(t.W.P, t.F, h)) return false;
            bool faceOk = Vector3.Dot(h.FaceN, t.F) >= cosFace;
            if (faceOk) return true; // clear case, skip smoothing
            h.N = surface.Smooth(h);
            return Vector3.Dot(h.N, t.N) >= cosCorner;
        }

        // DESIGN-v11: a hull point inside an object standing on it (intake, fin): the ray along n meets an obstacle within 1.5 m and so do
        // four rays tilted by 60 deg (beside the object one of them gets out). The drop rays pass through such objects (their walls
        // face sideways), so without this the cover ran on under them. Not under retracted gear (PassUnder).
        private bool UnderObstacle(Vector3 p, Vector3 n)
        {
            if (S.Obstacle == null || S.Overlay) return false;
            Vector3 q = p + n * 0.002f;
            if (!surface.Raycast(q, n, 1.5f, -1.01f, out SurfaceHit h, false) || !Obstacle(h.Owner) ||
                S.PassUnder != null && h.Owner < S.PassUnder.Length && S.PassUnder[h.Owner]) return false;
            Vector3 a = Tangent(decalU, n);
            if (a == Vector3.zero) a = Tangent(decalV, n);
            Vector3 b = Vector3.Cross(n, a);
            foreach (Vector3 d in new[] { n * 0.5f + a * 0.866f, n * 0.5f - a * 0.866f, n * 0.5f + b * 0.866f, n * 0.5f - b * 0.866f })
                if (!surface.Raycast(q, d, 1.5f, -1.01f, out SurfaceHit hd, false) || !Obstacle(hd.Owner)) return false;
            return true;
        }

        // 1.13: a hull face is not under a part because its middle is: a triangle of the RCC strip was missing (Mk2 and Mk3 side wall), or every
        // second one along the foot of a wing (saw teeth). What reaches into the part is hidden in there.
        private bool UnderObstacle(IEnumerable<Vector3> piece, Vector3 mid, Vector3 n) =>
            UnderObstacle(mid, n) && piece.All(p => UnderObstacle(Vector3.Lerp(p, mid, 0.1f), n));

        private static bool OnCrease(Tile t, int tag) => tag >= 0 && t.Crease != null && tag < t.Crease.Length && t.Crease[tag];

        // Border edges: no neighbour continues the cover there (cell border, footprint, end of the surface), or only a
        // virtual tile hanging over the end of the surface (it is cut back itself, so cutting here opens no hole).
        // Gap cut per edge (second placement): 1 border edge (no neighbour: cell border, footprint, cut), else 0. Cutting
        // edges towards neighbours (also virtual ones over a rim) opened holes next to neighbours that stayed whole
        // (Dynawing wings and cockpit, measured), so the cover over a rim much tighter than a tile keeps some sag there.
        // 1.13: the seam to a nose is no border, its tiles stand right behind it (squares lost the corner between the seam and the RCC).
        private int GapMode(Tile t, int tag) => tag == TagBorder || tag == TagFootprint && !noses.Exists(q => Math.Abs(PlaneDistance(q.Plane, t.C)) < 1.5f * s) || tag == TagCut ? 1 : 0;

        private bool BorderEdge(Tile t, int tag)
        {
            if (tag == TagBorder || tag == TagFootprint || tag == TagCut) return true;
            if (tag < 0 || t.EdgeOwners == null || tag >= t.EdgeOwners.Length || t.EdgeOwners[tag] == null) return false;
            foreach (Tile o in t.EdgeOwners[tag])
                if (!o.Virtual || o.Floods) return false;
            return true;
        }

        // Places the tile; a tile that hovers more than gapLimit over a hull that falls away (rim of a cockpit, chine, edge
        // of a fuselage) is placed again with those samples cut, at the line where the gap reaches the limit (DESIGN-v7
        // §4). Edges towards neighbours are cut only where the hull turns away by more than CreaseDeg (the neighbour is
        // cut on the same line); plain curvature under inner edges stays, so no holes open inside the cover.
        private void Place(Tile t)
        {
            t.GapCut = false;
            Vector2[] o0 = t.O;
            int[] tags0 = t.Tags;
            t.O0 = o0; t.Tags0 = tags0;
            PlaceOnce(t);
            // the refit plane after a cut can tilt a little: up to four rounds, each against the latest plane and stricter
            for (int round = 0; round < 4 && t.State > 0 && !t.Strip; round++)
            {
                float bottom = t.Htop - S.Thickness - S.SurfaceOffset;
                // 1.13: with neighbours all round nobody sees under it: twice that is better than a hole in the middle of a cockpit's cover
                if (t.Worst <= gapLimit * (HasClip && !Array.Exists(tags0, g => GapMode(t, g) == 1) && !Array.Exists(t.Tags, g => GapMode(t, g) == 1) ? 2 : 1)) return;
                t.GapCut = true;
                if (round == 0 && t.HF != Vector3.zero && Vector3.Dot(t.HF, t.TileN) >= cosCrease)
                {
                    // first against the face under the tile centre: a plane fitted over the falling hull is tilted
                    // towards it, and cutting against that converges badly
                    t.GapN = t.HF;
                    t.GapMin = Vector3.Dot(t.HP - t.C, t.HF) - gapLimit - (HasClip ? Math.Min(gapLimit, 0.4f * S.Thickness) : 0);
                }
                else
                {
                    t.GapN = t.TileN;
                    t.GapMin = bottom - gapLimit * (1 - 0.2f * round);
                }
                t.O = o0;
                t.Tags = tags0;
                t.State = 1;
                PlaceOnce(t);
            }
        }

        // 1.13: the outline was cut from a to b, but two borders meet beyond that line (carbon edge and rear end or windshield): the corner
        // where they do, or the tile went without its tip (dark triangles in the corners of the cockpits' covers).
        private bool BorderCorner(Tile t, Vector2 a, Vector2 b, out Vector2 x, out SurfaceHit h)
        {
            x = a;
            h = default;
            Vector2 e = b - a, up = new Vector2(e.y, -e.x).normalized * (Shoelace(t.O) >= 0 ? 1 : -1);
            if (e.sqrMagnitude < 0.02f * 0.02f) return false;
            bool Good(Vector2 q, out SurfaceHit hq)
            {
                hq = default;
                return InOutline(t.O, q) && Drop(t, q, out hq, 1);
            }
            float Reach(float u)
            {
                float lo = 0, hi = s;
                for (int i = 0; i < 12; i++)
                {
                    float mid = (lo + hi) / 2;
                    if (Good(a + e * u + up * mid, out _)) lo = mid; else hi = mid;
                }
                return lo;
            }
            float r1 = Reach(0.1f), r2 = Reach(0.9f);
            if (r1 > 5e-4f && r2 > 5e-4f)
            {
                Vector2 tip = e * (r2 / (r1 + r2)) + up * (10 * r1 * r2 / (r1 + r2)), m = e / 2;
                for (float f = 1; f > 0.93f; f -= 0.02f)
                    if (Good(x = a + m + (tip - m) * f, out h)) return true;
            }
            float r = Reach(0.5f);
            return r > 0.002f && Good(x = a + e / 2 + up * r, out h);
        }

        private void PlaceOnce(Tile t)
        {
            int m = t.O.Length;
            var s2 = new Vector2[3 * m];
            var s3 = new Vector3[3 * m];
            var sf = new Vector3[3 * m];
            var ok = new bool[3 * m];
            bool all = true;
            for (int k = 0; k < 3 * m; k++)
            {
                s2[k] = Vector2.Lerp(t.O[k / 3], t.O[(k / 3 + 1) % m], (k % 3) / 3f);
                ok[k] = Drop(t, s2[k], out SurfaceHit h, GapMode(t, t.Tags[k / 3]));
                s3[k] = h.P;
                sf[k] = h.FaceN;
                all &= ok[k];
            }
            Vector3[] faces;

            float outlineArea = Math.Abs(Shoelace(t.O));
            Vector3[] ring;
            if (all)
            {
                t.Seg2 = new Vector2[m][];
                t.SegHull = new Vector3[m][];
                for (int k = 0; k < m; k++)
                {
                    t.Seg2[k] = new[] { s2[3 * k], s2[3 * k + 1], s2[3 * k + 2] };
                    t.SegHull[k] = new[] { s3[3 * k], s3[3 * k + 1], s3[3 * k + 2] };
                }
                ring = s3;
                faces = sf;
                t.Area = t.MidArea;
                if (t.AtRim) t.State = 2;
            }
            else
            {
                // keep the good samples; where the outline leaves good surface, insert the crossing found along it
                var p2 = new List<Vector2>(24);
                var p3 = new List<Vector3>(24);
                var tg = new List<int>(24);
                var pf = new List<Vector3>(24);
                int n = 3 * m;
                for (int k = 0; k < n; k++)
                {
                    int k1 = (k + 1) % n, tag = t.Tags[k / 3];
                    if (ok[k]) { p2.Add(s2[k]); p3.Add(s3[k]); tg.Add(tag); pf.Add(sf[k]); }
                    if (ok[k] == ok[k1]) continue;
                    Vector2 good = ok[k] ? s2[k] : s2[k1], bad = ok[k] ? s2[k1] : s2[k];
                    Vector3 hitP = ok[k] ? s3[k] : s3[k1], hitF = ok[k] ? sf[k] : sf[k1];
                    float lo = 0, hi = 1;
                    int border = GapMode(t, t.Tags[k / 3]);
                    for (int i = 0; i < 10; i++)
                    {
                        float mid = (lo + hi) * 0.5f;
                        if (Drop(t, Vector2.Lerp(good, bad, mid), out SurfaceHit h, border)) { lo = mid; hitP = h.P; hitF = h.FaceN; }
                        else hi = mid;
                    }
                    p2.Add(Vector2.Lerp(good, bad, lo));
                    p3.Add(hitP);
                    pf.Add(hitF);
                    tg.Add(ok[k] ? TagCut : tag); // leaving good surface starts the cut
                }
                if (HasClip || deepHull || edgeTri != null) // 1.13: and whole parts (end of a Mk2 fuselage at its chine)
                    for (int k = p2.Count - 1; k >= 0; k--)
                        if (tg[k] == TagCut && BorderCorner(t, p2[k], p2[(k + 1) % p2.Count], out Vector2 x, out SurfaceHit hx))
                        {
                            p2.Insert(k + 1, x);
                            p3.Insert(k + 1, hx.P);
                            pf.Insert(k + 1, hx.FaceN);
                            tg.Insert(k + 1, TagCut);
                        }
                Simplify(p2, p3, tg, pf);
                if (p2.Count >= 3 && Math.Abs(Shoelace(p2.ToArray())) < MinPiece * pat.CellArea) p2.Clear();
                // good surface only inside the outline (tip of a narrowing face between two chamfers): trace it by rays
                if (p2.Count < 3)
                {
                    if (!Radial(t, p2, p3, tg)) { t.State = 0; return; }
                    pf.Clear();
                    for (int k = 0; k < p3.Count; k++) pf.Add(t.N); // faces unknown: no inner gap check
                }
                faces = pf.ToArray();
                t.O = p2.ToArray();
                t.Tags = tg.ToArray();
                float area = Math.Abs(Shoelace(t.O));
                if (area < MinPiece * pat.CellArea) { t.State = 0; return; }
                t.Seg2 = new Vector2[t.O.Length][];
                t.SegHull = new Vector3[t.O.Length][];
                for (int k = 0; k < t.O.Length; k++)
                {
                    t.Seg2[k] = new[] { p2[k] };
                    t.SegHull[k] = new[] { p3[k] };
                }
                ring = p3.ToArray();
                t.Area = outlineArea > 0 ? area * t.MidArea / outlineArea : area;
                t.State = 2;
            }

            Vector2 centroid = Centroid(t.O);
            if (Drop(t, centroid, out SurfaceHit hc)) { t.Hit = hc.P; t.Owner = hc.Owner; }
            else
            {
                Vector3 avg = Vector3.zero;
                foreach (Vector3 p in ring) avg += p;
                t.Hit = avg / ring.Length;
                if (surface.Closest(t.Hit, s, t.N, 0f, out SurfaceHit ha)) t.Owner = Obstacle(ha.Owner) && t.Body >= 0 ? t.Body : ha.Owner;
            }

            // Tile orientation from where its outline landed (Newell plane fit): exact next to creases, averaged over
            // ribs. The smoothed walker normal only steers the drop direction. Points of a mitred crease edge lie on the
            // far face and would tilt the tile off its own face: left out.
            var fitRing = new List<Vector3>(ring.Length);
            int segs = t.O.Length;
            for (int k = 0; k < ring.Length; k++)
            {
                int seg = all ? k / 3 : k, prev = (seg + segs - 1) % segs;
                bool corner = !all || k % 3 == 0;
                if (OnCrease(t, t.Tags[seg]) || corner && OnCrease(t, t.Tags[prev])) continue;
                fitRing.Add(ring[k]);
            }
            if (deepHull && fitRing.Count < 3) fitRing.Clear(); // 1.13: its own frame then: over the crease's points as well it leaned off its face
            Vector3 fit = Vector3.zero;
            for (int k = 0; k < fitRing.Count; k++)
            {
                Vector3 a = fitRing[k], b = fitRing[(k + 1) % fitRing.Count];
                fit += new Vector3((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y));
            }
            Vector3 tileN = fit.sqrMagnitude > 1e-12f ? fit.normalized : t.N;
            if (Vector3.Dot(tileN, t.N) < 0) tileN = -tileN;
            if (Vector3.Dot(tileN, t.N) < 0.5f) tileN = t.N; // degenerate outline
            // 1.13: a narrow piece at the lower end of a nose cone of which half landed on the chamfer in front of the joint stood off like a splinter
            else if (noses.Count > 0 && t.State == 2 && Vector3.Dot(tileN, t.HF) < cosCrease && Vector3.Dot(t.N, t.HF) >= cosCrease) tileN = t.N;
            t.TileN = tileN;
            // rigid flat tile: top plane above the highest hull point under it (hull facets must never poke through)
            float lift = float.MinValue;
            float low = float.MaxValue;
            foreach (Vector3 p in ring)
            {
                float hp = Vector3.Dot(p - t.C, tileN);
                lift = Math.Max(lift, hp);
                low = Math.Min(low, hp);
            }
            // 1.13: on a cockpit a tile over a bend sinks into the hull by half of what it would hover (its body hides that):
            // half the step towards its neighbours, and far fewer tiles to cut beside the carbon edge
            if (HasClip) lift -= Math.Min(0.4f * S.Thickness, 0.5f * (lift - low));
            t.Htop = lift + S.SurfaceOffset + S.Thickness;

            // largest gap the second placement would cut (see Place, Drop): border edges, and inner edges where the hull
            // turns away by more than CreaseDeg
            t.Worst = 0;
            float bottom = t.Htop - S.Thickness - S.SurfaceOffset;
            for (int k = 0; k < ring.Length; k++)
            {
                int seg = all ? k / 3 : k, prev = (seg + segs - 1) % segs;
                bool corner = !all || k % 3 == 0;
                int mode = GapMode(t, t.Tags[seg]);
                if (corner)
                {
                    // a corner belongs to both edges: the stricter rule wins, a mitred crease edge excludes it
                    int pm = GapMode(t, t.Tags[prev]);
                    if (OnCrease(t, t.Tags[prev]) || OnCrease(t, t.Tags[seg])) mode = 0;
                    else if (pm != 0) mode = mode == 0 ? pm : Math.Min(mode, pm);
                }
                float sag = bottom - Vector3.Dot(ring[k] - t.C, tileN);
                // Only the filled cockpit masks have a continuous joint bed beneath the tiles.
                // Refit severe interior spikes there, leaving normal curvature and mitres alone.
                if (mode == 0 && !(HasClip && S.FillHull && S.TileLoss == 0 && sag > 2 * gapLimit &&
                    !OnCrease(t, t.Tags[seg]) && (!corner || !OnCrease(t, t.Tags[prev])))) continue;
                if (mode == 2 && Vector3.Dot(faces[k], tileN) >= cosCrease) continue;
                t.Worst = Math.Max(t.Worst, sag);
            }
        }

        // Cleans a partial outline for the bevel: a crossing right at a sample duplicates it (segments under 3 mm are
        // dropped, keeping the cut tag), and samples in the middle of a straight edge go (they gain nothing and make
        // the mitre fragile). Segment k runs from point k to k + 1 with tag tg[k].
        private static void Simplify(List<Vector2> p2, List<Vector3> p3, List<int> tg, List<Vector3> pf)
        {
            for (bool changed = true; changed && p2.Count > 3;)
            {
                changed = false;
                for (int k = p2.Count - 1; k >= 0 && p2.Count > 3; k--)
                {
                    int n = p2.Count, k1 = (k + 1) % n, k0 = (k + n - 1) % n;
                    Vector2 a = p2[k0], b = p2[k], c = p2[k1];
                    bool shortSeg = (c - b).sqrMagnitude < 0.003f * 0.003f;
                    bool straight = tg[k0] == tg[k] && (b - a).sqrMagnitude > 1e-10f && (c - b).sqrMagnitude > 1e-10f &&
                                    Vector2.Dot((b - a).normalized, (c - b).normalized) > 0.99995f;
                    if (shortSeg)
                    {
                        // drop point k1's predecessor segment: point k goes, segment k0 takes over (a cut wins)
                        if (tg[k] == TagCut) tg[k0] = TagCut;
                        p2.RemoveAt(k); p3.RemoveAt(k); tg.RemoveAt(k); pf.RemoveAt(k);
                        changed = true;
                    }
                    else if (straight)
                    {
                        p2.RemoveAt(k); p3.RemoveAt(k); tg.RemoveAt(k); pf.RemoveAt(k);
                        changed = true;
                    }
                }
            }
        }

        // Outline of the good surface inside t.O seen from a good point near its centre: 24 rays, each ending at the
        // outline (keeping its tag) or where the surface stops being good (cut). False if no good point is found.
        private bool Radial(Tile t, List<Vector2> p2, List<Vector3> p3, List<int> tg)
        {
            p2.Clear(); p3.Clear(); tg.Clear();
            Vector2 c = Centroid(t.O), lo = t.O[0], hi = t.O[0];
            foreach (Vector2 q in t.O) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
            Vector2 seed = c;
            bool found = Drop(t, c, out _);
            for (int i = 0; i < 7 && !found; i++)
                for (int j = 0; j < 7 && !found; j++)
                {
                    var q = new Vector2(Mathf.Lerp(lo.x, hi.x, (i + 0.5f) / 7), Mathf.Lerp(lo.y, hi.y, (j + 0.5f) / 7));
                    if (InOutline(t.O, q) && Drop(t, q, out _)) { seed = q; found = true; }
                }
            if (!found) return false;
            const int rays = 24;
            var hitTag = new int[rays];
            for (int r = 0; r < rays; r++)
            {
                float ang = 2 * Mathf.PI * r / rays;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float exit = RayExit(t.O, seed, dir, out int seg);
                Vector2 end = seed + dir * exit;
                int border = GapMode(t, t.Tags[seg]);
                if (Drop(t, end, out SurfaceHit he, border)) { p2.Add(end); p3.Add(he.P); hitTag[r] = t.Tags[seg]; continue; }
                float a = 0, b = 1;
                Drop(t, seed, out SurfaceHit hs);
                Vector3 hp = hs.P;
                for (int i = 0; i < 10; i++)
                {
                    float mid = (a + b) / 2;
                    if (Drop(t, Vector2.Lerp(seed, end, mid), out SurfaceHit hm, border)) { a = mid; hp = hm.P; } else b = mid;
                }
                p2.Add(Vector2.Lerp(seed, end, a)); p3.Add(hp); hitTag[r] = TagCut;
            }
            // segment r -> r+1 keeps an outline tag only if both ends sit on that outline edge
            for (int r = 0; r < rays; r++) tg.Add(hitTag[r] == hitTag[(r + 1) % rays] ? hitTag[r] : TagCut);
            return true;
        }

        private static bool InOutline(Vector2[] o, Vector2 q)
        {
            float sign = Shoelace(o) >= 0 ? 1 : -1;
            for (int k = 0; k < o.Length; k++)
            {
                Vector2 a = o[k], b = o[(k + 1) % o.Length];
                if (((b.x - a.x) * (q.y - a.y) - (b.y - a.y) * (q.x - a.x)) * sign < 0) return false;
            }
            return true;
        }

        // Distance from p (inside the convex outline) along dir to the outline, and the segment it leaves through.
        private static float RayExit(Vector2[] o, Vector2 p, Vector2 dir, out int seg)
        {
            float best = float.MaxValue;
            seg = 0;
            for (int k = 0; k < o.Length; k++)
            {
                Vector2 a = o[k], e = o[(k + 1) % o.Length] - a;
                float den = dir.x * e.y - dir.y * e.x;
                if (Math.Abs(den) < 1e-12f) continue;
                Vector2 w = a - p;
                float tt = (w.x * e.y - w.y * e.x) / den, u = (w.x * dir.y - w.y * dir.x) / den;
                if (tt > 1e-6f && u >= -1e-4f && u <= 1 + 1e-4f && tt < best) { best = tt; seg = k; }
            }
            return best == float.MaxValue ? 0 : best;
        }

        private static float Shoelace(Vector2[] p)
        {
            float a = 0;
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 q = p[(i + 1) % p.Length];
                a += p[i].x * q.y - q.x * p[i].y;
            }
            return a * 0.5f;
        }

        // Bevel triangle a b c (inner edge, then outer): its 2D winding is opposite to the outline (oSign), and the
        // (U, V) frame maps to -N * vSign, so its 3D face must point along TileN * oSign * vSign.
        private bool BevelUp(Tile t, Vector3 a, Vector3 b, Vector3 c, float oSign) =>
            Vector3.Dot(Vector3.Cross(b - a, c - a), t.TileN) * oSign * vSign > 0;

        private static Vector2 Centroid(Vector2[] p)
        {
            Vector2 c = Vector2.zero;
            foreach (Vector2 q in p) c += q;
            return c / p.Length;
        }

        // Lattice sites whose tile came out empty (a virtual tile beyond a crease with only a sliver on good surface):
        // the neighbours grow towards them (EmptyGrow) instead of stopping at the shared midline, which left a gap there.
        // 1.13 cockpits, wings and noses, as on Starship: no tiny tips along the border of the cover. The tiles next to such a tip grow up to the border
        // instead: straight there, in the pattern on all other sides. Hexagons share it along their common edges drawn on, a square goes
        // to one tile.
        private const float Sliver = 0.3f, SliverGrow = 1.9f;
        private void Slivers()
        {
            if (!HasClip && edgeTri == null && noses.Count == 0 || S.TileLoss > 0 || Array.Exists(pat.Edges, e => e.Owners.Length > 1)) return;
            bool one = pat.Edges.Length == 4;
            foreach (Tile t in tiles)
            {
                float min = Sliver * pat.CellArea * t.Size * t.Size;
                if (!t.Drawn || t.Strip || t.Virtual && t.Floods || t.Merged || Math.Abs(Shoelace(t.O)) >= min) continue;
                bool border = false, ok = true;
                Tile heir = null;
                float longest = 0;
                for (int k = 0; k < t.O.Length && ok; k++)
                {
                    float len = (t.O[(k + 1) % t.O.Length] - t.O[k]).magnitude;
                    int tag = t.Tags[k];
                    if (tag == TagFootprint || tag == TagCut) border = true;
                    if (tag == TagForeign) ok = false;
                    if (tag < 0 || len < 0.002f) continue;
                    List<Tile> owners = tag < pat.Edges.Length ? t.EdgeOwners[tag] : null;
                    ok = owners != null && owners.Count == 1 && !t.Crease[tag] && owners[0].Drawn && !owners[0].Strip && !slivers.ContainsKey(owners[0]) &&
                         Math.Abs(Shoelace(owners[0].O)) >= min && Vector3.Dot(owners[0].TileN, t.TileN) > (edgeTri != null ? cosPlanar : 0.94f); // wing: over a bend it stood up like a sail
                    if (ok && len > longest) { longest = len; heir = owners[0]; }
                }
                if (border && ok && heir != null) slivers[t] = one ? heir : null;
            }
            foreach (Tile t in slivers.Keys) t.State = 0;
        }

        private void Regrow()
        {
            empty = new HashSet<Tile>();
            foreach (Tile t in tiles)
                if (t.State == 0 && !t.Lost) empty.Add(t);
            if (empty.Count == 0) return;
            foreach (Tile t in tiles)
            {
                if (!t.Drawn || t.Strip) continue;
                bool next = false;
                foreach (List<Tile> owners in t.EdgeOwners)
                    if (owners != null && owners.TrueForAll(empty.Contains)) next = true;
                if (!next) continue;
                t.State = 1;
                Cell(t);
                if (t.State > 0) Place(t);
            }
        }

        // DESIGN-v9 G1/G2: a cell over the border of two separate bodies (wing and flap, two parts in "whole part" mode) is
        // cut there; the part on the other body becomes a second piece of the same lattice site, placed on that body. Both
        // pieces end on the border line with a wall, the pattern runs on over it (same site, same atlas cell).
        private void Twins()
        {
            foreach (Tile t in tiles.ToArray())
            {
                if (!t.Drawn || t.SplitOther < 0 || t.Strip || t.Shell != null || t.O0 == null || !Separate(t.SplitOther) && !Separate(t.Body) || Obstacle(t.SplitOther)) continue; // flaps and part seams, not own-flood borders nor obstacles
                var w = new Tile
                {
                    A = t.A, B = t.B, Virtual = t.Virtual, W = t.W, C = t.C, N = t.N, U = t.U, V = t.V, F = t.F, Edge = t.Edge,
                    Halves = t.Halves, EdgeOwners = t.EdgeOwners, Crease = t.Crease, MidArea = t.MidArea, O = t.O0, Tags = t.Tags0,
                    Body = t.SplitOther, Region = t.Region, HP = t.HP, HF = t.HF, Lost = t.Lost, State = 1, AtRim = t.AtRim
                };
                Place(w);
                if (w.State == 0) continue;
                tiles.Add(w);
                AddToHash(w);
            }
        }

        // ---------- strips ----------

        // A tile the walker carried onto a strip face (it slipped over the crease before the bend showed).
        private bool OnStripFace(Tile t)
        {
            if (t.State == 0) return false;
            bool crease = false; // cheap test first: a neighbour stands on a face at a crease to this one
            for (int k = 0; k < pat.StepA.Length && !crease; k++)
                crease = tileAt.TryGetValue(SiteKey(t.A + pat.StepA[k], t.B + pat.StepB[k], t.Region), out Tile j) && Vector3.Dot(j.F, t.W.F) < cosCrease;
            if (!crease || !surface.Raycast(t.W.P + t.W.N * 0.02f, -t.W.N, 0.04f, 0.17f, out SurfaceHit h, false) || BroadFace(h.P, h.FaceN)) return false;
            for (int k = 0; k < pat.StepA.Length; k++)
            {
                if (!tileAt.TryGetValue(SiteKey(t.A + pat.StepA[k], t.B + pat.StepB[k], t.Region), out Tile j)) continue;
                if (Vector3.Dot(j.F, h.FaceN) < cosCrease && BroadFace(j.W.P, j.F) && StripFace(h, j.F)) return true;
            }
            return false;
        }

        // Is the flat face under h, beyond a crease to a face with normal other, a strip face: flat (PlanarDeg), at least
        // MinStrip but less than 0.9 tile across, ending in creases (> 15Â°) on both sides, and at least two tiles long along the crease (wing and fuselage edges;
        // the short facets of a ring around a cap would get a jagged collar of strips meeting at angles)? Cached.
        private bool StripFace(SurfaceHit h, Vector3 other)
        {
            long key = FaceKey(h);
            if (stripFace.TryGetValue(key, out bool known)) return known;
            bool ok = false;
            Vector3 along = Vector3.Cross(h.FaceN, other);
            if (along.sqrMagnitude > 1e-6f && InWrap(h))
            {
                along.Normalize();
                Vector3 across = Vector3.Cross(along, h.FaceN);
                float e1 = Extent(h.P, h.FaceN, across, s, Twist), e2 = Extent(h.P, h.FaceN, -across, s, Twist), w = e1 + e2;
                ok = w >= MinStrip && w < 0.9f * s && Extent(h.P, h.FaceN, along, s, Twist) + Extent(h.P, h.FaceN, -along, s, Twist) >= 1.9f * s &&
                     Bounded(h.P + across * (e1 + 0.005f), h.FaceN) && Bounded(h.P - across * (e2 + 0.005f), h.FaceN);
            }
            if (ok) edgeTris.Add(h.Triangle);
            return stripFace[key] = ok || !HasClip && SlimFace(h); // 1.13: seen from its short end (wing tip) it is one as well
        }

        // Strips only next to a broad flat face (the top of a wing): at least 0.9 tile both ways (PlanarDeg). On ribs or the
        // facets of a curved hull every facet is narrow, and those must not be cut into strips. Cached.
        private bool BroadFace(Vector3 p, Vector3 f)
        {
            if (!surface.Raycast(p + f * 0.02f, -f, 0.04f, 0.17f, out SurfaceHit h, false)) return false;
            long key = FaceKey(h);
            if (broadFace.TryGetValue(key, out bool known)) return known;
            Vector3 a = Tangent(Mathf.Abs(f.y) < 0.9f ? Vector3.up : Vector3.right, h.FaceN), b = Vector3.Cross(h.FaceN, a);
            float r = 0.9f * s;
            // 1.13: across a slight bend (PlanarDeg) too: the deck of the shuttle strake bends by 6 deg next to its root edge, the strip
            // beside the edge did not count as broad and the tiles hung over the edge, up to 3 cm off
            float bend = HasClip ? 0 : 0.14f;
            bool ok = Extent(h.P, h.FaceN, a, r, bend) + Extent(h.P, h.FaceN, -a, r, bend) >= 0.9f * s - 0.001f &&
                      Extent(h.P, h.FaceN, b, r, bend) + Extent(h.P, h.FaceN, -b, r, bend) >= 0.9f * s - 0.001f;
            return broadFace[key] = ok;
        }

        // Is the face under h left to the strip tiles, seen from a face at p with normal f beyond a crease?
        private bool ForStrips(Vector3 p, Vector3 f, SurfaceHit h) => edgeTri != null ? OnEdge(h) : BroadFace(p, f) ? StripFace(h, f) : !HasClip && SlimFace(h);

        // on a hull nearly every face is broad: that is known cheaply (half the build time of the Mk3 tanks went into EdgeFace)
        private bool SlimFace(SurfaceHit h) => !(deepHull && BroadFace(h.P, h.FaceN)) && EdgeFace(h);

        // 1.13: a narrow face in the edge of a wing (between creases, at most three faces from a broad deck). The strips growing off the
        // deck cover it; a front that came round the corner of the wing onto it met them askew (wingConnector, strake). Cached.
        private bool EdgeFace(SurfaceHit h)
        {
            if (edgeTri != null) return OnEdge(h);
            long key = FaceKey(h);
            if (edgeFace.TryGetValue(key, out bool known)) return known;
            // the long way of the face, and its width half way along (at the very end a diagonal is the shortest way across)
            Vector3 a = Tangent(Mathf.Abs(h.FaceN.y) < 0.9f ? Vector3.up : Vector3.right, h.FaceN), b = Vector3.Cross(h.FaceN, a), along = a, mid = h.P;
            float len = 0;
            for (int i = 0; i < 12; i++)
            {
                Vector3 d = a * Mathf.Cos(i * Mathf.PI / 12) + b * Mathf.Sin(i * Mathf.PI / 12);
                float e1 = Extent(h.P, h.FaceN, d, 2 * s, Twist), e2 = Extent(h.P, h.FaceN, -d, 2 * s, Twist);
                if (e1 + e2 > len) { len = e1 + e2; along = d; mid = h.P + d * ((e1 - e2) / 2); }
            }
            Vector3 across = Vector3.Cross(h.FaceN, along);
            bool ok = false;
            if (InWrap(h) && len >= 1.9f * s && Extent(mid, h.FaceN, across, s, Twist) + Extent(mid, h.FaceN, -across, s, Twist) < 0.9f * s)
                foreach (float side in new[] { 1f, -1f })
                {
                    Vector3 p = mid, f = h.FaceN, dir = across * side;
                    for (int hop = 0; hop < 3 && !ok; hop++)
                    {
                        float e = Extent(p, f, dir, s, Twist);
                        if (e >= s || !surface.Raycast(p + dir * (e + 0.005f) + f * 0.03f, -f, 0.06f, 0.17f, out SurfaceHit n, false)) break;
                        // strips only grow over creases (MakeStrip): the round nose of the strake (facets of 8-19 deg) stays with the lattice
                        float c = Vector3.Dot(n.FaceN, f);
                        if (c >= cosCrease && (hop == 0 || c < cosPlanar)) break;
                        ok = BroadFace(n.P, n.FaceN);
                        dir = Tangent(dir, n.FaceN);
                        p = n.P;
                        f = n.FaceN;
                    }
                }
            if (ok) edgeTris.Add(h.Triangle);
            return edgeFace[key] = ok;
        }

        // Cache key for face measurements: triangle and a 5 cm cell (a big triangle can be wide here and narrow there).
        private static long FaceKey(SurfaceHit h) =>
            HashKey(Mathf.FloorToInt(h.P.x / 0.05f), Mathf.FloorToInt(h.P.y / 0.05f), Mathf.FloorToInt(h.P.z / 0.05f)) * 31 + h.Triangle;

        // Does the face (normal f) end at q in a real crease (or the end of the surface), not in the next facet of a
        // curved hull?
        private bool Bounded(Vector3 q, Vector3 f)
        {
            float rise = 0.03f;
            return !surface.Raycast(q + f * rise, -f, 2 * rise, 0.17f, out SurfaceHit h, false) || Vector3.Dot(h.FaceN, f) < cosBound;
        }

        // 1.13: bend for Extent on strip faces: they end where Bounded sees a crease (15 deg). The chamfer of the shuttle strake is a
        // quad twisted by 11 deg over its diagonal, neither half was wide enough for a strip.
        private float Twist => HasClip ? 0 : 0.27f;

        // How far the flat face (normal f) through p goes on along dir, up to max. bend: slope it may fall off by on the way.
        private float Extent(Vector3 p, Vector3 f, Vector3 dir, float max, float bend = 0)
        {
            float good = 0, stepLen = 0.005f, cos = bend > 0.2f ? cosBound : cosPlanar;
            while (good < max)
            {
                float next = Math.Min(good + stepLen, max);
                if (!Flat(p + dir * next, f, bend * next, cos)) break;
                good = next;
            }
            if (good >= max) return max;
            float lo = good, hi = Math.Min(good + stepLen, max);
            for (int i = 0; i < 6; i++)
            {
                float mid = (lo + hi) / 2;
                if (Flat(p + dir * mid, f, bend * mid, cos)) lo = mid; else hi = mid;
            }
            return lo;
        }

        // 1.12.1: how far from p along dir (on a face with normal f) a tile may reach before the carbon border strip, half a joint
        // short of it; max when the border is farther.
        private float CarbonReach(Vector3 p, Vector3 f, Vector3 dir, float max)
        {
            for (float d = 0; d < max; d += 0.004f)
                if (InCarbonBorder(p + dir * d, -1, f)) return Math.Max(0, d - 0.004f - S.Gap * 0.5f);
            return InCarbonBorder(p + dir * max, -1, f) ? Math.Max(0, max - 0.004f - S.Gap * 0.5f) : max;
        }

        private bool Flat(Vector3 q, Vector3 f, float off, float cos)
        {
            float rise = 0.02f + off;
            return surface.Raycast(q + f * rise, -f, 2 * rise, 0.17f, out SurfaceHit h, false) && Vector3.Dot(h.FaceN, f) >= cos &&
                   Math.Abs(Vector3.Dot(h.P - q, f)) < 0.002f + off;
        }

        // Strip tiles: where a tile was cut at a crease and a strip face lies beyond (chamfer, edge or tip of a wing),
        // a rigid flat tile on that face from the crease to its far crease, as long as the cut. Strips of neighbouring
        // tiles touch; the far edge of a strip may start the next one (chamfer, then the steep face).
        private void Strips()
        {
            var parents = new List<Tile>(tiles);
            var all = new List<Tile>();
            for (int gen = 0; gen < 4 && parents.Count > 0; gen++)
            {
                var made = new List<Tile>();
                foreach (Tile p in parents)
                {
                    if (!p.Drawn || p.State != 2) continue;
                    int m = p.O.Length;
                    // chains of cut segments along one crease: a chain also ends where the cut turns by more than 30Â°
                    bool Joins(int k) => p.Tags[k] == TagCut && p.Tags[(k + m - 1) % m] == TagCut &&
                                         Vector2.Dot((p.O[(k + 1) % m] - p.O[k]).normalized, (p.O[k] - p.O[(k + m - 1) % m]).normalized) > 0.866f;
                    for (int k0 = 0; k0 < m; k0++)
                    {
                        if (p.Tags[k0] != TagCut || Joins(k0)) continue;
                        int k1 = k0 + 1;
                        while (k1 - k0 < m && Joins(k1 % m)) k1++;
                        Tile strip = MakeStrip(p, p.SegHull[k0][0], p.SegHull[k1 % m][0]);
                        if (strip == null) continue;
                        strip.Parent = p; strip.K0 = k0; strip.K1 = k1;
                        made.Add(strip);
                        p.StripCut = p.StripCut ?? new bool[m];
                        for (int k = k0; k < k1; k++) p.StripCut[k % m] = true;
                    }
                }
                JoinStrips(made);
                tiles.AddRange(made);
                all.AddRange(made);
                parents = made;
            }
            foreach (Tile t in all) MeetAtCrease(t);
        }

        // Thick rigid tiles on both sides of a convex crease, each cut on the crease line, leave a V groove between their
        // tops (thickness * tan(bend / 2) on each side). Both edges move out to where the tops meet, less half a joint,
        // so the crease shows a joint like any other.
        private void MeetAtCrease(Tile t)
        {
            Tile p = t.Parent;
            float c = Mathf.Clamp(Vector3.Dot(p.TileN, t.TileN), -1, 1);
            float half = Mathf.Acos(c) / 2;
            float d = (S.SurfaceOffset + S.Thickness) * Mathf.Tan(half) - S.Gap / 2;
            if (d <= 0 || half > 40 * Mathf.Deg2Rad) return;
            // parent: the chain's vertices out across the chord
            int m = p.O.Length;
            Vector2 a = p.O[t.K0 % m], b = p.O[t.K1 % m], e = (b - a).normalized, nrm = new Vector2(e.y, -e.x);
            if (Vector2.Dot(nrm, (a + b) * 0.5f - Centroid(p.O)) < 0) nrm = -nrm;
            for (int k = t.K0; k <= t.K1; k++) p.O[k % m] += nrm * d;
            Resample(p);
            // strip: its near edge back towards the parent
            for (int k = 0; k < t.O.Length; k++)
                if (t.Tags[k] == TagStrip)
                {
                    t.O[k] -= t.SO * d;
                    t.O[(k + 1) % t.O.Length] -= t.SO * d;
                }
            Resample(t);
        }

        // Wall sample points follow a moved outline.
        private static void Resample(Tile t)
        {
            int m = t.O.Length;
            for (int k = 0; k < m; k++)
            {
                int n = t.Seg2[k].Length;
                for (int i = 0; i < n; i++) t.Seg2[k][i] = Vector2.Lerp(t.O[k], t.O[(k + 1) % m], (float)i / n);
            }
        }

        private Tile MakeStrip(Tile p, Vector3 a3, Vector3 b3)
        {
            Vector3 n = p.TileN, chord = b3 - a3;
            chord -= n * Vector3.Dot(chord, n);
            Vector3 mid = (a3 + b3) * 0.5f, centre = p.Hit;
            if (chord.magnitude < 0.3f * s) return null; // shorter cuts: the neighbouring strips run on over them
            Vector3 out3 = Vector3.Cross(chord.normalized, n);
            if (Vector3.Dot(out3, mid - centre) < 0) out3 = -out3;
            // the face beyond the crease, just past the cut
            if (!surface.Raycast(mid + out3 * 0.004f + n * 0.02f, -n, s, 0.17f, out SurfaceHit h, false)) return null;
            Vector3 f = h.FaceN;
            if (Vector3.Dot(f, p.F) >= cosCrease || Vector3.Dot(f, p.TileN) >= cosCrease || !InFoot(pat.Position(p.A, p.B) + To2(p, h.P), h.P, 0) || !InClip(h.P, 0) || Taken(h.P, f) || InKeepOut(h.P) || (carbonBorderActive && InCarbonBorder(h.P, h.Triangle, f))) return null;
            Vector3 across = Tangent(out3, f);
            if (across == Vector3.zero || !StripFace(h, p.F)) return null;
            Vector3 inFace = h.P + across * MinStrip; // a bit further in: tiles cut at this crease end right before it
            foreach (Tile o in Near(h.P, s))
                if (o != p && o.Drawn && Covers(o, inFace, f)) return null;

            var t = new Tile
            {
                A = p.A, B = p.B, Virtual = true, Strip = true, Lost = p.Lost, State = 1, Body = p.Body,
                C = h.P, N = f, F = f, U = Tangent(p.U, f), Halves = new List<Half>(), EdgeOwners = new List<Tile>[pat.Edges.Length]
            };
            if (t.U == Vector3.zero) return null;
            t.V = Vector3.Cross(t.U, f) * vSign;
            t.W = new Walker { P = h.P, N = f, U = t.U, F = f };
            Vector2 a = To2(t, a3), b = To2(t, b3), e = (b - a).normalized;
            Vector2 o2 = new Vector2(Vector3.Dot(across, t.U), Vector3.Dot(across, t.V));
            o2 = (o2 - e * Vector2.Dot(o2, e)).normalized;
            // the parents' joint lies between the ends of neighbouring strips: a normal joint between them too
            t.SA = a;
            t.SB = b;
            t.SE = e;
            t.SO = o2;
            if (!Shape(t, true)) return null;
            AddToHash(t);
            return t;
        }

        // Strip outline from its crease ends SA, SB across the face (SO) to the far crease, placed on the face.
        private bool Shape(Tile t, bool fresh)
        {
            const float inset = 0.0005f;
            Vector2 o2 = t.SO, a0 = t.SA + o2 * inset, b0 = t.SB + o2 * inset, m0 = (a0 + b0) * 0.5f;
            Vector3 across = (t.U * o2.x + t.V * o2.y).normalized;
            float wa = Extent(To3(t, a0), t.F, across, s, Twist), wb = Extent(To3(t, b0), t.F, across, s, Twist), wm = Extent(To3(t, m0), t.F, across, s, Twist);
            if (fresh && (Math.Max(wa, Math.Max(wb, wm)) < MinStrip || Math.Min(wa, Math.Min(wb, wm)) >= 0.9f * s)) return false;
            float w = Math.Max(wa, Math.Max(wb, wm));
            // a tapering end (wing tip) can measure 0 right at its corner: keep the shape, the face cut trims it
            if (wa < inset) wa = w;
            if (wb < inset) wb = w;
            // 1.12.1: a strip on a narrow facet under the carbon border (Mk2 chine) ends in one straight line at the strip's inner
            // contour; left to the drop samples its far edge was trimmed point by point into hex-like spikes inside the band
            if (carbonBorderActive)
            {
                wa = CarbonReach(To3(t, a0), t.F, across, wa);
                wb = CarbonReach(To3(t, b0), t.F, across, wb);
                wm = CarbonReach(To3(t, m0), t.F, across, wm);
            }
            var poly = new[] { a0, b0, b0 + o2 * Math.Max(wb - inset, 0), m0 + o2 * Math.Max(wm - inset, 0), a0 + o2 * Math.Max(wa - inset, 0) };
            var tags = new[] { TagStrip, TagStripSide, TagCut, TagCut, TagStripSide };
            if (Shoelace(poly) < 0)
            {
                Array.Reverse(poly);
                tags = new[] { TagCut, TagCut, TagStripSide, TagStrip, TagStripSide }; // segment k: poly[k] -> poly[k + 1]
            }
            t.O = poly;
            t.Tags = tags;
            t.MidArea = Math.Abs(Shoelace(poly));
            if (t.MidArea < MinPiece * pat.CellArea) return false;
            t.State = 1;
            Place(t);
            if (t.State == 0) return false;
            t.State = 2; // ragged outline: fan from the centroid
            return true;
        }

        // Strips on one face along one crease: an end that stops short of the next strip moves up to a joint's width
        // from it, an end without a next strip runs on along the face (tip of a wing).
        private void JoinStrips(List<Tile> strips)
        {
            foreach (Tile t in strips)
            {
                bool moved = false;
                for (int side = 0; side < 2; side++)
                {
                    Vector2 end = side == 0 ? t.SA : t.SB, dir2 = side == 0 ? -t.SE : t.SE;
                    Vector3 end3 = To3(t, end), dir = (t.U * dir2.x + t.V * dir2.y).normalized;
                    float reach = float.MaxValue;
                    foreach (Tile o in strips)
                    {
                        if (o == t || Vector3.Dot(o.F, t.F) < 0.999f) continue;
                        foreach (Vector2 oe in new[] { o.SA, o.SB })
                        {
                            Vector3 d = To3(o, oe) - end3;
                            float along = Vector3.Dot(d, dir);
                            if ((d - dir * along).magnitude < 0.01f && along > -0.01f) reach = Math.Min(reach, Math.Max(along - S.Gap, 0));
                        }
                    }
                    if (reach == float.MaxValue)
                    {
                        // free end: as far as the face goes on along the crease, measured half way across
                        Vector3 across = (t.U * t.SO.x + t.V * t.SO.y).normalized;
                        reach = Math.Max(Extent(end3 + across * MinStrip * 0.5f, t.F, dir, 0.5f * s) - 0.001f, 0);
                    }
                    if (reach < 0.001f) continue;
                    if (side == 0) t.SA += dir2 * reach; else t.SB += dir2 * reach;
                    moved = true;
                }
                if (moved)
                {
                    Tile keep = Copy(t);
                    if (!Shape(t, false)) Restore(t, keep);
                }
            }
        }

        private static Tile Copy(Tile t) => new Tile { O = t.O, Tags = t.Tags, Seg2 = t.Seg2, SegHull = t.SegHull, Area = t.Area, MidArea = t.MidArea, TileN = t.TileN, Htop = t.Htop, Hit = t.Hit, Owner = t.Owner, State = t.State };

        private static void Restore(Tile t, Tile k)
        {
            t.O = k.O; t.Tags = k.Tags; t.Seg2 = k.Seg2; t.SegHull = k.SegHull; t.Area = k.Area; t.MidArea = k.MidArea;
            t.TileN = k.TileN; t.Htop = k.Htop; t.Hit = k.Hit; t.Owner = k.Owner; t.State = k.State;
        }

        private static Vector2 To2(Tile t, Vector3 q) => new Vector2(Vector3.Dot(q - t.C, t.U), Vector3.Dot(q - t.C, t.V));
        private static Vector3 To3(Tile t, Vector2 q) => t.C + t.U * q.x + t.V * q.y;

        // Does tile o lie over p (outline in o's plane, normals alike)?
        private static bool Covers(Tile o, Vector3 p, Vector3 n)
        {
            if (Vector3.Dot(o.TileN, n) < 0.3f) return false;
            Vector2 q = To2(o, p);
            float sign = Shoelace(o.O) >= 0 ? 1 : -1;
            for (int k = 0; k < o.O.Length; k++)
            {
                Vector2 a = o.O[k], b = o.O[(k + 1) % o.O.Length];
                if (((b.x - a.x) * (q.y - a.y) - (b.y - a.y) * (q.x - a.x)) * sign < 0) return false;
            }
            return true;
        }

        // ---------- mesh ----------

        // 2D outline point lifted along the drop direction onto the tile plane at the given height: the footprint
        // stays the cell neighbours computed theirs against, even when the tile plane tilts.
        private Vector3 OnPlane(Tile t, Vector2 o, float height)
        {
            Vector3 p = t.C + t.U * o.x + t.V * o.y;
            return p + t.N * ((height - Vector3.Dot(p - t.C, t.TileN)) / Vector3.Dot(t.N, t.TileN));
        }

        private Vector3 Dir3(Tile t, Vector2 d) => Tangent(t.U * d.x + t.V * d.y, t.TileN);

        private bool OverHull(Tile t, Vector2 p)
        {
            Vector3 x = t.C + t.U * p.x + t.V * p.y;
            // 1.12.4: the joint sheet (tile edge height) ends 4 mm under the Mk3 RCC strip, never pokes through its low rim lip
            if (edgeMode && carbonBorderActive && InCarbonBorder(x, -1, t.N, 0.004f)) return false;
            return surface.Raycast(x + t.N * dropHeight, -t.N, 2 * dropHeight, 0.17f, out _, false);
        }

        private static bool AllFull(Tile t)
        {
            foreach (List<Tile> owners in t.EdgeOwners)
            {
                if (owners == null) return false;
                foreach (Tile o in owners)
                    if (!o.DrawnFull) return false;
            }
            return true;
        }

        // Is there another strip on the same face at p (its neighbour along the crease, a joint away)?
        private bool NextStrip(Tile t, Vector3 p)
        {
            foreach (Tile o in Near(p, s))
                if (o != t && o.Strip && o.Drawn && Vector3.Dot(o.TileN, t.TileN) > 0.99f && Covers(o, p, t.TileN)) return true;
            return false;
        }

        private static bool NeedsWall(Tile t, int tag)
        {
            if (tag < 0) return true;
            List<Tile> owners = t.EdgeOwners[tag];
            if (owners == null) return true;
            foreach (Tile o in owners)
                if (!o.DrawnFull) return true;
            return false;
        }

        // A rigid tile that straddles a crease sits on its highest hull point and can stand well above its neighbour's
        // plane. Its edge then needs a wall, or the hull shows through the open step at grazing angles.
        // p: point on the tile's outer edge, bevel: whether the outer edge sits one bevel depth below the top.
        private bool StandsProud(Tile t, int tag, Vector3 p, bool bevel)
        {
            foreach (Tile o in t.EdgeOwners[tag])
                if (Vector3.Dot(p - o.C, o.TileN) - (o.Htop - (bevel ? S.BevelDepth : 0)) > 0.002f) return true;
            return false;
        }

        // Joint sheet distance of a half-plane, knowing which neighbours were drawn. Towards a drawn neighbour the sheet
        // reaches past the joint under its edge (JointReach), so neighbouring sheets overlap and close the joint from every
        // view, also at corners where 3-4 tiles meet and on bends. It stays below the neighbour's bevel: where the
        // neighbour sits lower (proud step), only the midline + eps. Towards holes and the border it stays inside.
        private const float JointReach = 0.005f;

        private float JointDistance(Tile t, Half hp, float hj)
        {
            float inside = hp.HTile - 0.0005f;
            switch (hp.Tag)
            {
                case TagBorder:
                case TagFootprint:
                case TagCut:
                    return inside;
                case TagForeign:
                    return hp.Other.Drawn && !Split(t.Body, hp.Other.Body) ? Reach(t, hp, hp.Other, hj) : inside;
            }
            float d = float.MaxValue;
            foreach (Tile o in t.EdgeOwners[hp.Tag])
            {
                if (!o.Drawn || Split(t.Body, o.Body)) return inside;  // hole or flap border: no dark sheet sticking out
                d = Math.Min(d, Reach(t, hp, o, hj));
            }
            return d;
        }

        private float Reach(Tile t, Half hp, Tile o, float hj)
        {
            float near = hp.Raw + eps, far = Math.Max(hp.Raw, hp.HTile) + S.Gap / 2 + JointReach;
            bool bevel = S.BevelWidth > 0 && S.BevelDepth > 0;
            // the neighbour's surface over the sheet's end: its bevel, JointReach in from its outer edge
            float cover = (bevel ? o.Htop - S.BevelDepth * (1 - Math.Min(1, JointReach / S.BevelWidth)) : o.Htop) - 0.0005f;
            // sheet height over the neighbour's plane is linear in the reach: go as far as it stays under that cover
            float h0 = Vector3.Dot(OnPlane(t, hp.N * near, hj) - o.C, o.TileN);
            float h1 = Vector3.Dot(OnPlane(t, hp.N * far, hj) - o.C, o.TileN);
            // 1.13: well above the neighbour's rim it would lie on its bevel, a black frame round single tiles; it ends at that rim
            float edge = Math.Max(near, far - JointReach);
            if (Mathf.Lerp(h0, h1, (edge - near) / (far - near)) >= o.Htop - (bevel ? S.BevelDepth : 0) + 0.0003f) return edge;
            if (h1 <= cover) return far;
            if (h0 >= cover) return near;
            return near + (far - near) * (cover - h0) / (h1 - h0);
        }

        private Vector2 Uv(Tile t, Vector2 o)
        {
            switch (S.UvMode)
            {
                case UvMode.Atlas:
                {
                    int cols = Math.Max(1, S.AtlasCols), rows = Math.Max(1, S.AtlasRows);
                    int cell = Hash(t.A, t.B, S.Seed * 31 + 1) % (cols * rows);
                    o /= t.Size;
                    // 1.13: a tile longer than its cell (crease, seam, cover border) never samples past its picture: the atlas is light grey
                    // round the hexagon, which showed as pale smears
                    float over = 1;
                    foreach (TilePattern.Edge e in pat.Edges) over = Math.Max(over, Vector2.Dot(o, e.Normal) / e.H);
                    Vector2 q = pat.Unrotate(over > 1.02f ? o * (0.96f / over) : o);
                    if (S.AtlasRandomRotation)
                    {
                        float ang = 2 * Mathf.PI / pat.RotationSteps * (Hash(t.A, t.B, S.Seed * 31 + 2) % pat.RotationSteps);
                        float c = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                        q = new Vector2(q.x * c - q.y * sn, q.x * sn + q.y * c);
                    }
                    float ux = Mathf.Clamp(q.x / pat.AtlasEdge + 0.5f, 0.004f, 0.996f);
                    float uy = Mathf.Clamp(q.y / pat.AtlasEdge + 0.5f, 0.004f, 0.996f);
                    return new Vector2((cell % cols + ux) / cols, (cell / cols + uy) / rows);
                }
                case UvMode.Across:
                {
                    Vector2 d = pat.Position(t.A, t.B) + o;
                    return S.TextureScale > 0
                        ? new Vector2(d.x / S.TextureScale + 0.5f, d.y / (S.TextureScale * S.TextureAspect) + 0.5f)
                        : new Vector2(d.x / S.Width + 0.5f, d.y / S.Height + 0.5f);
                }
                default:
                {
                    float rep = S.TextureScale > 0 ? S.TextureScale : 2f;
                    var jitter = new Vector2(Hash(t.A, t.B, S.Seed * 31 + 3) % 1000 / 1000f, Hash(t.A, t.B, S.Seed * 31 + 4) % 1000 / 1000f);
                    return new Vector2(o.x / rep, o.y / (rep * S.TextureAspect)) + jitter;
                }
            }
        }

        // 1.13: where a tile is cut off at RCC (cap or strip) it runs on under the plate: the flat top up to where it meets the plate's top
        // (the strip's cells end 4 mm before the plate), then steeply down below it. Before, a dark joint and a bevel ran along every RCC edge.
        private const float TuckDepth = 0.002f, RccProud = 0.002f;
        private float[] TuckEdges(Tile t, out Vector4[] rcc)
        {
            rcc = null;
            if (!carbonBorderActive && shellTris == null || t.Strip) return null;
            float[] r = null;
            float sign = Shoelace(t.O) >= 0 ? 1 : -1, lift = S.SurfaceOffset + S.Thickness + RccProud;
            for (int k = 0; k < t.O.Length; k++)
            {
                if (t.Tags[k] >= 0 || t.Tags[k] == TagForeign) continue;
                Vector2 a = t.O[k], e = t.O[(k + 1) % t.O.Length] - a;
                if (e.sqrMagnitude < 1e-8f) continue;
                Vector2 mid = a + e / 2, outward = new Vector2(e.y, -e.x).normalized * sign;
                if (!surface.Raycast(To3(t, mid + outward * 0.015f) + t.N * dropHeight, -t.N, 2 * dropHeight, 0.17f, out SurfaceHit h, false) || OnNose(h.P) ||
                    !(carbonBorderActive && InCarbonBorder(h.P, h.Triangle, h.FaceN) || shellTris != null && shellTris.Contains(h.Triangle) ||
                      partialCaps != null && partialCaps.Contains(h.Triangle) && BeyondCeramicPlane(h.P))) continue;
                r ??= new float[t.O.Length];
                rcc ??= new Vector4[t.O.Length];
                rcc[k] = new Vector4(h.FaceN.x, h.FaceN.y, h.FaceN.z, -Vector3.Dot(h.FaceN, h.P) - lift);
                // over a convex edge the two tops meet a little beyond it; never further than at either end, or the tile's tip looks out of the plate
                r[k] = 0.02f;
                for (int i = 0; i <= 2; i++)
                {
                    float over = PlaneDistance(rcc[k], OnPlane(t, a + e * (i / 2f), t.Htop)), fall = PlaneDistance(rcc[k], OnPlane(t, a + e * (i / 2f) + outward * 0.01f, t.Htop)) - over;
                    float lip = edgeMode ? 0.005f : 0.001f;
                    r[k] = Math.Min(r[k], fall > 0.0005f && over < 0 ? Math.Max(-over / fall * 0.01f, lip) : lip);
                }
            }
            // a cut a few mm long across a corner: its neighbours meet right behind it, pushed on past that point it turned round and took the corner with it
            for (int k = 0; r != null && k < r.Length; k++)
                for (int i = 0; r[k] > 0; i++)
                {
                    Vector2[] on = Shift(t.O, j => r[j] > 0 ? r[j] + TuckDepth : 0);
                    int k1 = (k + 1) % r.Length;
                    if (Vector2.Dot(on[k1] - on[k], t.O[k1] - t.O[k]) > 0) break;
                    r[k] = i < 5 ? r[k] / 2 : 0;
                }
            return r;
        }

        // Outline with every edge k moved outward by w(k).
        private static Vector2[] Shift(Vector2[] o, Func<int, float> w)
        {
            int m = o.Length;
            var r = new Vector2[m];
            float sign = Shoelace(o) >= 0 ? 1 : -1;
            for (int k = 0; k < m; k++)
            {
                int j = (k + m - 1) % m;
                Vector2 e1 = (o[k] - o[j]).normalized * sign, e2 = (o[(k + 1) % m] - o[k]).normalized * sign;
                Vector2 n1 = new Vector2(e1.y, -e1.x), n2 = new Vector2(e2.y, -e2.x);
                float w1 = w(j), w2 = w(k), det = n1.x * n2.y - n1.y * n2.x, max = 2.5f * Math.Max(Math.Abs(w1), Math.Abs(w2));
                Vector2 d = Math.Abs(det) > 0.2f ? new Vector2(w1 * n2.y - w2 * n1.y, n1.x * w2 - n2.x * w1) / det : (n1 + n2).normalized * ((w1 + w2) / 2);
                r[k] = o[k] + (d.magnitude > max ? d.normalized * max : d);
            }
            return r;
        }

        // Outline moved inward by w (mitre, limited); dirs = inward direction of each vertex.
        private static Vector2[] Inset(Vector2[] o, float w, out Vector2[] dirs)
        {
            int m = o.Length;
            var r = new Vector2[m];
            dirs = new Vector2[m];
            float sign = Shoelace(o) >= 0 ? 1 : -1;
            Vector2 c = Centroid(o);
            for (int k = 0; k < m; k++)
            {
                Vector2 p = o[(k + m - 1) % m], q = o[(k + 1) % m];
                Vector2 e1 = (o[k] - p).normalized, e2 = (q - o[k]).normalized;
                Vector2 n1 = new Vector2(-e1.y, e1.x) * sign, n2 = new Vector2(-e2.y, e2.x) * sign;
                Vector2 dir = n1 + n2;
                dir = dir.sqrMagnitude > 1e-8f ? dir.normalized : (c - o[k]).normalized;
                float len = w / Math.Max(Vector2.Dot(dir, n1), 0.4f);
                len = Math.Min(len, 0.45f * (c - o[k]).magnitude);
                dirs[k] = dir;
                r[k] = o[k] + dir * len;
            }
            return r;
        }

        // The dark joint bed sits just above the Mk2 tank skin. Both patterns end on the
        // same model edges, even where short filler pieces meet at a sharp chine.
        // It has no thermal area of its own.
        private void AddTankJointBed(Dictionary<int, Acc> accs)
        {
            var bedCuts = new List<Vector4>(cuts ?? new Vector4[0]);
            if (S.LimitedTank)
            {
                // The unrolled footprint is defined by the walked lattice. Its filler already follows it.
                if (S.Unrolled) return;
                float inset = S.StraightBorder ? 0 : s;
                void Limit(Vector3 axis, float extent)
                {
                    float h = extent / 2 - inset;
                    bedCuts.Add(new Vector4(axis.x, axis.y, axis.z, -Vector3.Dot(origin, axis) - h));
                    bedCuts.Add(new Vector4(-axis.x, -axis.y, -axis.z, Vector3.Dot(origin, axis) - h));
                }
                Limit(decalU, S.Width);
                Limit(decalV, S.Height);
            }
            bool excluded = S.Obstacle != null && S.Obstacle.Any(x => x);
            for (int k = 0; k < wrapIn.Length; k++)
            {
                if (!wrapIn[k] || !surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out int owner) ||
                    !accs.TryGetValue(owner, out Acc acc) || Mathf.Abs(Vector3.Dot(n, S.TankAxis)) > 0.99f) continue;
                Vector3 Lift(Vector3 p) => p + Vector3.ProjectOnPlane(p - S.TankCenter, S.TankAxis).normalized * 0.0015f;
                void Face(Vector3 u, Vector3 v, Vector3 w)
                {
                    if (excluded)
                    {
                        float span = Math.Max((u - v).sqrMagnitude, Math.Max((v - w).sqrMagnitude, (w - u).sqrMagnitude));
                        if (span > Math.Max(0.01f, s * s))
                        {
                            Vector3 uv = (u + v) / 2, vw = (v + w) / 2, wu = (w + u) / 2;
                            Face(u, uv, wu);
                            Face(uv, v, vw);
                            Face(wu, vw, w);
                            Face(uv, vw, wu);
                            return;
                        }
                        Vector3 center = (u + v + w) / 3;
                        if (UnderObstacle(center, n) || UnderObstacle(u, n) || UnderObstacle(v, n) || UnderObstacle(w, n)) return;
                    }
                    int first = Add(acc, Lift(u), n, Vector2.zero);
                    Add(acc, Lift(v), n, Vector2.zero);
                    Add(acc, Lift(w), n, Vector2.zero);
                    Tri(acc, acc.Joint, first, first + 1, first + 2, n);
                }
                // 1.13: with a border it ends on the smoothed one (BedPolygons): a dark wedge stuck out beside the strip of the Mk2 to 1.25 m adapters
                // (and at a keep-out exactly on its outline: it stopped up to 10 cm before it, white corners between the window and the cut tiles)
                foreach (List<Vector3> part in carbonBorderActive || S.KeepOut != null ? BedPolygons(a, b, c, n) : new[] { new List<Vector3> { a, b, c } })
                {
                    List<Vector3> poly = part;
                    foreach (Vector4 plane in bedCuts)
                    {
                        var next = new List<Vector3>();
                        for (int j = 0; j < poly.Count; j++)
                        {
                            Vector3 u = poly[j], v = poly[(j + 1) % poly.Count];
                            float du = Vector3.Dot((Vector3)plane, u) + plane.w, dv = Vector3.Dot((Vector3)plane, v) + plane.w;
                            if (du <= 0) next.Add(u);
                            if ((du < 0) != (dv < 0)) next.Add(Vector3.Lerp(u, v, du / (du - dv)));
                        }
                        poly = next;
                    }
                    for (int j = 1; j + 1 < poly.Count; j++) Face(poly[0], poly[j], poly[j + 1]);
                }
            }
        }

        // Recessed joint material following the real hull, including masks, cut planes and
        // window keep-outs. Draw only, with no thermal area, ablator or colliders of its own.
        // 1.13: where the RCC border was smoothed the cover ends on it, not on the hull faces' own edge: the bed ran on past it to the
        // face corner (black triangle beside the strip at the lower corners of nose cones). Such pieces are cut into small ones and
        // those reaching past the border left out; the strip hides the rest of their edge.
        private IEnumerable<List<Vector3>> BedPolygons(Vector3 a, Vector3 b, Vector3 c, Vector3 n)
        {
            bool cut = carbonBorderActive && !edgeMode && !wingReturn && NearCarbon(a, b, c);
            foreach (List<Vector3> piece in SkinPolygons(a, b, c, null, false))
            {
                bool past = false;
                var small = new List<List<Vector3>>();
                void Sift(Vector3 p0, Vector3 p1, Vector3 p2, int depth)
                {
                    float o0 = OutsideBorder(p0, n), o1 = OutsideBorder(p1, n), o2 = OutsideBorder(p2, n), hi = Math.Max(o0, Math.Max(o1, o2)), lo = Math.Min(o0, Math.Min(o1, o2));
                    float e2 = Math.Max((p1 - p0).sqrMagnitude, Math.Max((p2 - p1).sqrMagnitude, (p0 - p2).sqrMagnitude));
                    past |= hi > 0.002f;
                    if (depth < 7 && NearCarbon(p0, p1, p2) && (e2 > 0.0225f || e2 > 0.0009f && hi > 0.002f && lo <= 0.002f))
                    {
                        Vector3 m01 = (p0 + p1) / 2, m12 = (p1 + p2) / 2, m20 = (p2 + p0) / 2;
                        Sift(p0, m01, m20, depth + 1); Sift(m01, p1, m12, depth + 1); Sift(m20, m12, p2, depth + 1); Sift(m01, m12, m20, depth + 1);
                    }
                    else if (hi <= 0.002f) small.Add(new List<Vector3> { p0, p1, p2 });
                }
                for (int j = 1; cut && j + 1 < piece.Count; j++) Sift(piece[0], piece[j], piece[j + 1], 0);
                if (!past) yield return piece;
                else foreach (List<Vector3> t in small) yield return t;
            }
        }

        private void AddSurfaceJointBed(Dictionary<int, Acc> accs)
        {
            float lift = Math.Max(0.0015f, S.SurfaceOffset * 0.75f);
            if (rings) lift = Mathf.Clamp(ringBulge + 0.002f, lift, 0.6f * S.Thickness); // 1.13: over the edges of a capsule's hull, they looked through the joints
            for (int k = 0; k < wrapIn.Length; k++)
            {
                if (!(wrapIn[k] || wingReturn && carbonSteepTris.Contains(k)) || !surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out int owner) ||
                    !accs.TryGetValue(owner, out Acc acc)) continue;
                if (HasClip && S.TankAxis.sqrMagnitude > 0.5f && Vector3.Dot(n, S.TankAxis.normalized) < -0.999f) continue;
                if (surface.Raycast((a + b + c) / 3 + n * 0.01f, n, 0.5f, -1.01f, out SurfaceHit inner, false) && !Obstacle(inner.Owner)) continue;
                foreach (var piece in BedPolygons(a, b, c, n))
                {
                    Vector3 mid = Vector3.zero;
                    foreach (Vector3 p in piece) mid += p;
                    mid /= piece.Count;
                    if (!InMaskExact(mid) || InKeepOut(mid) || UnderObstacle(mid, n)) continue;
                    // 1.12.4: pieces wholly under the Mk3 RCC strip (every corner 1.5 cm inside it) are hidden anyway: skipped
                    bool UnderStrip(Vector3 p) => QueryCarbonBorder(p, n, out float dq, out _, out _, out _) && dq < carbonW - 0.015f;
                    if (HasClip && carbonBorderActive && UnderStrip(mid) && piece.TrueForAll(UnderStrip)) continue;
                    if (rings && S.EdgeRccWidth > 0 && piece.TrueForAll(q => PastRim(q) > 0.02f)) continue;
                    int i0 = acc.V.Count;
                    // 1.13: grown by its own lift: lifted along their face normals the pieces drew apart at every convex edge and left
                    // hairlines of white hull (beside the RCC of the cockpits, along chines)
                    for (int j = 0; j < piece.Count; j++)
                        Add(acc, piece[j] + n * lift + Miter(piece[(j + piece.Count - 1) % piece.Count], piece[j], piece[(j + 1) % piece.Count], n, mid) * (rings ? 0.0015f : lift), n, Vector2.zero);
                    for (int j = 1; j + 1 < piece.Count; j++) Tri(acc, acc.Joint, i0, i0 + j, i0 + j + 1, n);
                    // Adjacent bevels lift in different directions. Close their bases to the
                    // original edge even at an acute tip where a shared normal can point inward.
                    if (wingReturn && carbonSteepTris.Contains(k))
                        for (int j = 0; j < piece.Count; j++)
                        {
                            int next = (j + 1) % piece.Count;
                            Vector3 side = Vector3.Cross(piece[next] - piece[j], n).normalized;
                            int baseA = Add(acc, piece[j], side, Vector2.zero);
                            int baseB = Add(acc, piece[next], side, Vector2.zero);
                            Tri(acc, acc.Joint, i0 + j, baseA, baseB, side);
                            Tri(acc, acc.Joint, i0 + j, baseB, i0 + next, side);
                        }
                }
            }
        }

        // Outward shift of corner b of a flat convex outline that moves both its edges out by 1 (at most 3 at sharp corners).
        private static Vector3 Miter(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Vector3 mid)
        {
            Vector3 Out(Vector3 p, Vector3 q)
            {
                Vector3 o = Vector3.Cross(q - p, n).normalized;
                return Vector3.Dot(o, p - mid) < 0 ? -o : o;
            }
            Vector3 e = Out(a, b), f = Out(b, c), m = (e + f) / Math.Max(1 + Vector3.Dot(e, f), 0.1f);
            return m.sqrMagnitude > 9 ? m.normalized * 3 : m;
        }

        // Smooth untiled ceramic shell for cockpit nose tip + sides/chines (S.CeramicSideDeg > 0):
        // clipped cleanly to the exact mask contour and stack cuts via SkinPolygons, smoothly welded, lifted to tile top
        // height with side walls along open edges, and clustered into per-normal glow bins so nose and sides glow realistically.
        // exact cover mask test: stack cuts, then the union of clip planes and regions (cut-only cover: between the cuts)
        private bool InMaskExact(Vector3 p)
        {
            if (cuts != null)
                foreach (Vector4 c in cuts)
                    if (c.x * p.x + c.y * p.y + c.z * p.z + c.w > 1e-4f) return false;
            if (!HasClip) return true; // 1.9: cut-only cover: everything between the stack cuts
            if (S.ClipPlanes != null)
                foreach (Vector4 c in S.ClipPlanes)
                    if (c.x * p.x + c.y * p.y + c.z * p.z + c.w <= 1e-4f) return true;
            if (S.Regions != null)
                foreach (CoverRegion r in S.Regions)
                    if (RegionDist(r, p, out _) <= 1e-4f) return true;
            return false;
        }

        private void EmitCeramicShell(Dictionary<int, Acc> accs, List<int> order, TileResult result, List<TileOutline> outlines)
        {
            var keep = new List<(Vector3 a, Vector3 b, Vector3 c, int owner)>();
            var ids = new List<int>();
            var vp = new List<Vector3>();
            var vn = new List<Vector3>();
            var welded = new Dictionary<(int, int, int), int>();
            int Weld(Vector3 p, Vector3 normal)
            {
                var key = (Mathf.RoundToInt(p.x * 10000), Mathf.RoundToInt(p.y * 10000), Mathf.RoundToInt(p.z * 10000));
                if (!welded.TryGetValue(key, out int id))
                {
                    welded[key] = id = vp.Count;
                    vp.Add(p);
                    vn.Add(Vector3.zero);
                }
                vn[id] += normal;
                return id;
            }
            Vector3 axis = S.TankAxis.sqrMagnitude > 0.5f ? S.TankAxis.normalized : Vector3.zero;
            foreach (int k in partialCaps == null ? shellTris : shellTris.Concat(partialCaps))
            {
                if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out int owner) || Obstacle(owner)) continue;
                if (axis.sqrMagnitude > 0.5f && Vector3.Dot(n, axis) < (S.CeramicSideDeg >= 89.5f ? -0.95f : -0.999f)) continue;
                foreach (var piece in SkinPolygons(a, b, c))
                {
                    Vector3 mid = Vector3.zero;
                    foreach (Vector3 p in piece) mid += p;
                    mid /= piece.Count;
                    if (!InMaskExact(mid) || InKeepOut(mid) || UnderObstacle(mid, n)) continue;
                    if (partialCaps != null && partialCaps.Contains(k) && !BeyondCeramicPlane(mid)) continue;
                    for (int j = 1; j + 1 < piece.Count; j++)
                    {
                        Vector3 an = Vector3.Cross(piece[j] - piece[0], piece[j + 1] - piece[0]);
                        if (an.sqrMagnitude < 1e-16f) continue;
                        keep.Add((piece[0], piece[j], piece[j + 1], owner));
                        ids.Add(Weld(piece[0], an)); ids.Add(Weld(piece[j], an)); ids.Add(Weld(piece[j + 1], an));
                    }
                }
            }
            if (keep.Count == 0) return;
            var edgeUse = new Dictionary<(int, int), int>();
            for (int i = 0; i < ids.Count; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    int p = ids[i + e], q = ids[i + (e + 1) % 3];
                    var key = p < q ? (p, q) : (q, p);
                    edgeUse[key] = (edgeUse.TryGetValue(key, out int u0) ? u0 : 0) + 1;
                }
            // 1.9 ceramicAll: a thin conformal coat (no tiles to match), so handrails and trims do not balloon
            float lift = S.SurfaceOffset + (S.CeramicSideDeg >= 89.5f ? Math.Min(S.Thickness, 0.005f) : S.Thickness + RccProud);
            var top = new Vector3[vp.Count];
            for (int i = 0; i < vp.Count; i++)
            {
                vn[i] = vn[i].sqrMagnitude > 1e-20f ? vn[i].normalized : decalN;
                Vector3 nLift = vn[i];
                // 1.12.3: on a strip-to-steep-band junction both sides (the strip is subdivided there, the band is not) lift along one
                // bisector, so the two tops meet without a step
                if (QueryCarbonBorder(vp[i], Vector3.zero, out float jd, out _, out int js, out _) && jd < 0.0008f && openBorderSegs[js].OntoSteep)
                    nLift = (openBorderSegs[js].N + openBorderSegs[js].SteepN).normalized;
                if (cuts != null)
                {
                    foreach (Vector4 cp in cuts)
                    {
                        var cn = new Vector3(cp.x, cp.y, cp.z);
                        if (Mathf.Abs(Vector3.Dot(cn, vp[i]) + cp.w) < 0.005f)
                        {
                            Vector3 proj = nLift - cn * Vector3.Dot(nLift, cn);
                            if (proj.sqrMagnitude > 1e-6f) nLift = proj.normalized;
                        }
                    }
                }
                top[i] = vp[i] + nLift * lift;
            }
            // 1.12.2: RCC caps (RccCapSquare / RccCapHex, 1 repeat = tileMeters) unrolled about the part axis: continuous across
            // every shared vertex (no triplanar axis flips at windows/chines, no per-triangle wrap squeeze); planar on the nose cap
            float tileMeters = S.Shape == TileShape.Hex ? 0.55f : 0.85f;
            var cap = CockpitEdgeBuilder.MakeCapFrame(axis, S.TankCenter, decalN, tileMeters);
            float cosBin = Mathf.Cos(S.BinAngleDeg * Mathf.Deg2Rad);
            int maxBins = Math.Max(1, S.MaxBins);
            for (int i = 0; i < keep.Count; i++)
            {
                var (a, b, c, o) = keep[i];
                Vector3 fn = Vector3.Cross(b - a, c - a);
                float area = 0.5f * fn.magnitude;
                if (area < 1e-10f) continue;
                fn.Normalize();
                if (!accs.TryGetValue(o, out Acc acc)) { accs[o] = acc = new Acc(); order.Add(o); }
                int bin = -1;
                float bestDot = -2;
                for (int j = 0; j < acc.CarbonBinSum.Count; j++)
                {
                    float d = Vector3.Dot(acc.CarbonBinSum[j].normalized, fn);
                    if (d > bestDot) { bestDot = d; bin = j; }
                }
                if (bin < 0 || (bestDot < cosBin && area > 1e-5f && acc.CarbonBinSum.Count < maxBins))
                {
                    acc.CarbonBins.Add(new List<int>()); acc.CarbonBinSum.Add(Vector3.zero); acc.CarbonBinArea.Add(0);
                    bin = acc.CarbonBins.Count - 1;
                }
                acc.CarbonBinSum[bin] += fn * area;
                acc.CarbonBinArea[bin] += area;
                acc.AreaVecs.Add(fn * area);
                acc.Covered += area;
                result.CoveredArea += area;
                List<int> tris = acc.CarbonBins[bin];
                int ia = ids[3 * i], ib = ids[3 * i + 1], ic = ids[3 * i + 2];
                float thRef = CockpitEdgeBuilder.Theta(cap, (a + b + c) / 3);
                Vector2 uva = CockpitEdgeBuilder.CapUv(cap, vp[ia], fn, thRef), uvb = CockpitEdgeBuilder.CapUv(cap, vp[ib], fn, thRef), uvc = CockpitEdgeBuilder.CapUv(cap, vp[ic], fn, thRef);
                int v0 = Add(acc, top[ia], vn[ia], uva);
                Add(acc, top[ib], vn[ib], uvb);
                Add(acc, top[ic], vn[ic], uvc);
                Tri(acc, tris, v0, v0 + 1, v0 + 2, fn);
                Vector3 mid = (a + b + c) / 3;
                int[] ci = { ia, ib, ic };
                Vector2[] uvs = { uva, uvb, uvc };
                for (int e = 0; e < 3; e++)
                {
                    int p = ci[e], q = ci[(e + 1) % 3];
                    var key = p < q ? (p, q) : (q, p);
                    if (edgeUse[key] != 1) continue;
                    Vector3 outward = Vector3.Cross(vp[q] - vp[p], fn);
                    if (Vector3.Dot(outward, vp[p] - mid) < 0) outward = -outward;
                    if (outward.sqrMagnitude < 1e-16f) continue;
                    outward.Normalize();
                    CarbonWall(acc, tris, top[p], top[q], vp[p], vp[q], outward, uvs[e], uvs[(e + 1) % 3], tileMeters);
                }
            }
            result.TileCount++;
        }

        // the glow bin whose mean normal is nearest to this one, a new one beyond the angle (greedy clustering)
        private static int Bin(List<List<int>> bins, List<Vector3> sums, List<float> areas, Vector3 n, float area, float cosBin, int maxBins)
        {
            int best = -1;
            float bestDot = -2;
            for (int i = 0; i < sums.Count; i++)
            {
                float d = Vector3.Dot(sums[i].normalized, n);
                if (d > bestDot) { bestDot = d; best = i; }
            }
            if (best < 0 || (bestDot < cosBin && sums.Count < maxBins))
            {
                bins.Add(new List<int>()); sums.Add(Vector3.zero); areas.Add(0);
                best = bins.Count - 1;
            }
            sums[best] += n * Math.Max(area, 1e-6f);
            areas[best] += area;
            return best;
        }

        private void Emit(TileResult result, List<TileOutline> outlines)
        {
            var accs = new Dictionary<int, Acc>();
            var order = new List<int>();
            float cosBin = Mathf.Cos(S.BinAngleDeg * Mathf.Deg2Rad);
            // bins: greedy clustering of the normals, then every tile to the nearest one: a bin's mean moves while it fills, the borders were ragged
            foreach (Tile t in tiles)
            {
                if (!t.Drawn) continue;
                if (!accs.TryGetValue(t.Owner, out Acc acc)) { accs[t.Owner] = acc = new Acc(); order.Add(t.Owner); }
                Bin(acc.Bins, acc.BinSum, acc.BinArea, t.TileN, t.Area, cosBin, Math.Max(1, S.MaxBins));
            }
            var means = new Dictionary<int, List<Vector3>>();
            foreach (int o in order)
            {
                Acc acc = accs[o];
                means[o] = acc.BinSum.ConvertAll(v => v.normalized);
                for (int b = 0; b < acc.BinSum.Count; b++) { acc.BinSum[b] = Vector3.zero; acc.BinArea[b] = 0; }
            }
            foreach (Tile t in tiles)
            {
                if (!t.Drawn) continue;
                Acc acc = accs[t.Owner];
                List<Vector3> mean = means[t.Owner];
                t.Bin = 0;
                for (int b = 1; b < mean.Count; b++) if (Vector3.Dot(mean[b], t.TileN) > Vector3.Dot(mean[t.Bin], t.TileN)) t.Bin = b;
                acc.BinSum[t.Bin] += t.TileN * Math.Max(t.Area, 1e-6f);
                acc.BinArea[t.Bin] += t.Area;
                acc.AreaVecs.Add(t.TileN * t.Area);
                acc.Covered += t.Area;
                EmitTile(t, acc, outlines);
                result.TileCount++;
                if (t.State == 2) result.PartialCount++;
                result.CoveredArea += t.Area;
            }

            if (S.CeramicSideDeg > 0 && shellTris != null && (shellTris.Count > 0 || partialCaps != null))
                EmitCeramicShell(accs, order, result, outlines);
            if (carbonBorderActive)
                EmitCarbonBorder(accs, order, result);
            if (rings && S.EdgeRccWidth > 0) EmitRingStrip(accs, order, result);
            result.Border = accs.Values.Any(a => a.CarbonBins.Count > 0);
            EmitNoses(accs, order, result, outlines);
            if (!S.Overlay && S.TileLoss == 0 && (S.Occupied == null || S.Occupied.Length == 0) && S.CeramicSideDeg < 89.5f)
            {
                if (S.FillHull && !HasClip) AddTankJointBed(accs);
                else if (S.FillHull || S.SealHull && !S.LimitedTank) AddSurfaceJointBed(accs);
            }
            result.Parts = new PartTiles[order.Count];
            for (int i = 0; i < order.Count; i++)
            {
                Acc a = accs[order[i]];
                var bn = new Vector3[a.BinSum.Count];
                for (int b = 0; b < bn.Length; b++) bn[b] = a.BinSum[b].sqrMagnitude > 1e-12f ? a.BinSum[b].normalized : decalN;
                var bt = new int[a.Bins.Count][];
                for (int b = 0; b < bt.Length; b++) bt[b] = a.Bins[b].ToArray();
                var cbn = new Vector3[a.CarbonBinSum.Count];
                for (int b = 0; b < cbn.Length; b++) cbn[b] = a.CarbonBinSum[b].sqrMagnitude > 1e-12f ? a.CarbonBinSum[b].normalized : decalN;
                var cbt = new int[a.CarbonBins.Count][];
                for (int b = 0; b < cbt.Length; b++) cbt[b] = a.CarbonBins[b].ToArray();
                result.Parts[i] = new PartTiles
                {
                    Owner = order[i], Vertices = a.V.ToArray(), Normals = a.N.ToArray(), Uvs = a.Uv.ToArray(),
                    BinTriangles = bt, BinNormals = bn, BinAreas = a.BinArea.ToArray(),
                    JointTriangles = a.Joint.ToArray(), BackTriangles = a.Back.ToArray(),
                    CarbonBinTriangles = cbt, CarbonBinNormals = cbn, CarbonBinAreas = a.CarbonBinArea.ToArray(),
                    TileAreaVectors = a.AreaVecs.ToArray(), CoveredArea = a.Covered
                };
            }
        }

        private void EmitTile(Tile t, Acc acc, List<TileOutline> outlines)
        {
            if (t.Shell != null) { EmitCap(t, acc, outlines); return; }
            List<int> tris = acc.Bins[t.Bin];
            Vector3 n = t.TileN;
            Vector2[] o = t.O;
            int m = o.Length;
            Vector2 c2 = Centroid(o);
            float[] tuck = TuckEdges(t, out Vector4[] rcc); // > 0: the edge runs under RCC, its flat top this far past the cell
            // 1.13: a point of the top; where the tile runs under RCC on a round hull it bends down with that, else its corners look out of the plate
            Vector3 Top(Vector2 q, float h, bool under = false)
            {
                Vector3 p = OnPlane(t, q, h);
                if (!under || !surface.Raycast(p + t.N * 0.01f, -t.N, 0.1f, 0.17f, out SurfaceHit on, false)) return p;
                float drop = Math.Max(0, Vector3.Dot(p - on.P, t.N) - (h - t.Htop + S.SurfaceOffset + S.Thickness - 0.001f) / Math.Max(Vector3.Dot(on.FaceN, t.N), 0.5f));
                return drop < 0.01f ? p - t.N * drop : p; // (more: the hull breaks off there)
            }
            bool Under(int k) => tuck != null && (tuck[k] > 0 || tuck[(k + m - 1) % m] > 0);
            // 1.6.2 / 1.7.3: no bevel on a tile cut straight by a plane/mask edge or ending right next to a stack seam cut:
            // its top runs flush to the seam, so two parts' tiles meet without a V-groove gap.
            bool nearCut = false;
            if (cuts != null && Array.IndexOf(t.Tags, TagCut) >= 0)
            {
                for (int k = 0; k < m && !nearCut; k++)
                {
                    if (t.Tags[k] != TagCut || tuck != null && tuck[k] > 0) continue;
                    Vector3 ep = OnPlane(t, (o[k] + o[(k + 1) % m]) * 0.5f, 0);
                    foreach (Vector4 cp in cuts)
                        if (Mathf.Abs(cp.x * ep.x + cp.y * ep.y + cp.z * ep.z + cp.w) < 0.08f) { nearCut = true; break; }
                }
            }
            bool straight = false;
            for (int k = 0; k < m; k++) straight |= t.Tags[k] == TagFootprint && (tuck == null || tuck[k] <= 0);
            bool bevel = S.BevelWidth > 0 && S.BevelDepth > 0 && !straight && !nearCut;
            float hOut = bevel ? t.Htop - S.BevelDepth : t.Htop;

            // top: fan over the inset outline
            Vector2[] inner = o, dirs = null;
            if (bevel)
            {
                // narrow or acute pieces (cut tiles at a crease): a narrower bevel, so their joints look like all others;
                // where even that would fold (faces inside out), none
                bevel = false;
                float oSign = Shoelace(o) >= 0 ? 1 : -1;
                for (float w = S.BevelWidth; w >= S.BevelWidth / 4.01f && !bevel; w /= 2)
                {
                    inner = Inset(o, w, out dirs);
                    if (tuck != null) inner = Shift(o, k => tuck[k] > 0 ? tuck[k] : -w);
                    bevel = true;
                    for (int k = 0; k < m && bevel; k++)
                    {
                        int k1 = (k + 1) % m;
                        Vector2 e = o[k1] - o[k];
                        if (tuck != null && tuck[k] > 0) { bevel = Vector2.Dot(inner[k1] - inner[k], e) > 0; continue; }
                        bevel = Vector2.Dot(inner[k1] - inner[k], e) > 0.25f * e.sqrMagnitude &&
                                Mathf.Abs(e.x * (c2.y - o[k].y) - e.y * (c2.x - o[k].x)) > 2.5f * w * e.magnitude &&
                                // both bevel triangles face up: on a tile tilted against its drop direction the outer
                                // ring shifts sideways by more than the inset and the bevel folds
                                BevelUp(t, Top(inner[k], t.Htop, Under(k)), Top(inner[k1], t.Htop, Under(k1)), Top(o[k1], hOut), oSign) &&
                                BevelUp(t, Top(inner[k], t.Htop, Under(k)), Top(o[k1], hOut), Top(o[k], hOut), oSign);
                    }
                }
                if (!bevel) { inner = o; hOut = t.Htop; }
            }
            if (tuck != null && !bevel) { Inset(o, 0, out dirs); inner = Shift(o, k => tuck[k]); }
            // convex full tiles fan from a corner; ragged partial pieces from their centroid
            bool convex = t.State == 1 && !t.Merged;
            int c0 = convex ? -1 : Add(acc, OnPlane(t, c2, t.Htop), n, Uv(t, c2));
            int i0 = acc.V.Count;
            for (int k = 0; k < m; k++) Add(acc, Top(inner[k], t.Htop, Under(k)), n, Uv(t, inner[k]));
            Fan(acc, tris, c0, i0, m, n);

            // bevel: ring from the top edge (shared vertices, smooth shading) down to the outer edge
            var outer = new Vector3[m];
            for (int k = 0; k < m; k++) outer[k] = Top(o[k], hOut);
            if (bevel || tuck != null)
            {
                int o0 = acc.V.Count;
                Vector2[] rim = tuck == null ? o : Shift(o, k => tuck[k] > 0 ? tuck[k] + TuckDepth : 0);
                for (int k = 0; k < m; k++)
                {
                    Vector3 p = tuck == null ? outer[k] : Top(rim[k], hOut);
                    if (tuck != null)
                        foreach (int e in new[] { k, (k + m - 1) % m })
                            if (tuck[e] > 0) p -= t.N * Math.Max(0, (PlaneDistance(rcc[e], p) + 0.003f) / Math.Max(Vector3.Dot((Vector3)rcc[e], t.N), 0.3f)); // below the plate's top
                    Add(acc, p, (n + Dir3(t, -dirs[k])).normalized, Uv(t, o[k]));
                }
                for (int k = 0; k < m; k++)
                {
                    if (!bevel && tuck[k] <= 0) continue;
                    int k1 = (k + 1) % m;
                    Tri(acc, tris, i0 + k, i0 + k1, o0 + k1, 2 * n + acc.N[o0 + k1]);
                    Tri(acc, tris, i0 + k, o0 + k1, o0 + k, n + acc.N[o0 + k1] + acc.N[o0 + k]);
                }
            }

            // side walls, only where no full drawn neighbour hides them
            for (int k = 0; k < m; k++)
            {
                int k1 = (k + 1) % m;
                if (tuck != null && tuck[k] > 0) continue;
                bool proud = false; // wall only because the edge stands above a drawn neighbour: one quad is enough
                if (!NeedsWall(t, t.Tags[k]))
                {
                    if (!StandsProud(t, t.Tags[k], OnPlane(t, (o[k] + o[k1]) * 0.5f, hOut), bevel)) continue;
                    proud = true;
                }
                Vector3 outward = Dir3(t, (o[k] + o[k1]) * 0.5f - c2);
                if (outward == Vector3.zero) continue;
                if (t.Tags[k] == TagStripSide && NextStrip(t, OnPlane(t, (o[k] + o[k1]) * 0.5f, 0) + outward * (S.Gap + 0.002f))) continue;
                // walls meeting in the groove over a strip crease reach into the hull, so its bottom stays closed
                bool sink = t.StripCut != null && t.StripCut[k] || t.Strip && t.Tags[k] == TagStrip;
                Vector2[] sp = t.Seg2[k];
                Vector3[] sh = t.SegHull[k];
                int q = proud ? 1 : sp.Length;
                int w0 = acc.V.Count;
                for (int i = 0; i <= q; i++)
                {
                    Vector2 p2 = i < q ? sp[i] : o[k1];
                    Vector3 hull = i < q ? sh[i] : t.SegHull[k1][0];
                    Vector2 uv = Uv(t, p2 * 0.9f); // 1.13: the side of the tile, not the light filler at the rim of its picture (white steps)
                    Add(acc, Top(p2, hOut), outward, uv);
                    Add(acc, hull + n * (sink ? -0.002f : rings && t.Tags[k] == TagFootprint ? RingFoot(hull, n, S.SurfaceOffset) : S.SurfaceOffset), outward, uv);
                }
                for (int i = 0; i < q; i++)
                {
                    int a = w0 + 2 * i;
                    Tri(acc, tris, a, a + 2, a + 3, outward);
                    Tri(acc, tris, a, a + 3, a + 1, outward);
                }
                if (!proud) EmitApron(t, k, outward, acc, tris);
            }

            // dark joint sheet 1 mm below the outer edge, closing the joints to the neighbours
            Vector3[] joint = null;
            {
                // partial tiles too (watertight underlay), but never past their cut, where the hull falls away, unless
                // a strip lies beyond: then under the strip's edge, closing the crease. Strips: their outline.
                List<Half> halves = t.Halves;
                if (t.State == 2)
                {
                    halves = new List<Half>(t.Halves);
                    float sign = Shoelace(o) >= 0 ? 1 : -1;
                    for (int k = 0; k < m; k++)
                    {
                        if (t.Tags[k] != TagCut && !t.Strip) continue; // (strips: every edge bounds the sheet)
                        Vector2 e = o[(k + 1) % m] - o[k];
                        if (e.sqrMagnitude < 1e-10f) continue;
                        Vector2 nrm = new Vector2(e.y, -e.x).normalized * sign;
                        bool under = t.StripCut != null && t.StripCut[k];
                        float h = Vector2.Dot(o[k], nrm) + (under ? JointReach + 0.0005f : t.Tags[k] == TagStripSide ? S.Gap / 2 + JointReach + 0.0005f : 0);
                        halves.Add(new Half { N = nrm, HTile = h, HMid = h, Raw = h, Tag = TagCut });
                    }
                }
                Vector2[] jp = ClipCell(halves, 2, out _, hp => JointDistance(t, hp, hOut - 0.001f));
                if (jp != null && (t.State == 2 || !AllFull(t)))
                {
                    // at the end of the cover the sheet never reaches past the hull's edge
                    for (int k = 0; k < jp.Length; k++)
                    {
                        if (OverHull(t, jp[k])) continue;
                        float lo = 0, hi = 1;
                        for (int i = 0; i < 8; i++)
                        {
                            float mid = (lo + hi) / 2;
                            if (OverHull(t, Vector2.Lerp(c2, jp[k], mid))) lo = mid; else hi = mid;
                        }
                        jp[k] = Vector2.Lerp(c2, jp[k], lo);
                    }
                }
                if (jp != null)
                {
                    float hj = hOut - 0.001f;
                    joint = new Vector3[jp.Length];
                    int g0 = acc.V.Count;
                    for (int k = 0; k < jp.Length; k++)
                    {
                        joint[k] = Top(jp[k], hj, tuck != null); // 1.13: bent down with the top, it looked out of it as a dark wedge beside the RCC
                        Add(acc, joint[k], n, Uv(t, jp[k]));
                    }
                    Fan(acc, acc.Joint, -1, g0, jp.Length, n);
                }
            }

            // white underside at hull height
            int b0 = convex ? -1 : Add(acc, t.Hit + n * S.SurfaceOffset, -n, Uv(t, c2));
            int r0 = acc.V.Count;
            for (int k = 0; k < m; k++) Add(acc, t.SegHull[k][0] + n * S.SurfaceOffset, -n, Uv(t, o[k]));
            Fan(acc, acc.Back, b0, r0, m, -n);

            if (outlines != null)
            {
                var hullRing = new Vector3[m];
                for (int k = 0; k < m; k++) hullRing[k] = t.SegHull[k][0];
                outlines.Add(new TileOutline
                {
                    A = t.A, B = t.B, Owner = t.Owner, Partial = t.State == 2, Virtual = t.Virtual, Strip = t.Strip, Center = t.Hit, N = n,
                    TopPoint = OnPlane(t, c2, t.Htop), Outline = outer, Joint = joint, Hull = hullRing, Area = t.Area,
                    MaxGap = MaxGap(t, true), MaxSag = MaxGap(t, false)
                });
            }
        }

        // of a part's hull only what lies at the joint: the triangles touching the slice 0 to 8 cm past the cut
        public static IEnumerable<Vector3> AtJoint(List<Vector3> soup, Vector4 cut)
        {
            for (int i = 0; i + 2 < soup.Count; i += 3)
            {
                float a = PlaneDistance(cut, soup[i]), b = PlaneDistance(cut, soup[i + 1]), c = PlaneDistance(cut, soup[i + 2]);
                if (Math.Min(a, Math.Min(b, c)) > 0.08f || Math.Max(a, Math.Max(b, c)) < 0.005f) continue;
                yield return soup[i]; yield return soup[i + 1]; yield return soup[i + 2];
            }
        }

        private SurfaceIndex stackHull;

        // 1.13: where the next part of the stack is slimmer than this one (the belly of a Mk3 to Mk2 adapter lies up to 6 cm deeper than the tank's)
        // or stands at a slight angle (a wedge opens on one side), the bare end faces showed as a light line between the two shields: the tile's
        // wall goes on down over its own, as far as the next hull, or 15 cm where that begins a little way off.
        private void EmitApron(Tile t, int k, Vector3 outward, Acc acc, List<int> tris)
        {
            if (S.StackHull == null || cuts == null) return;
            Vector2[] sp = t.Seg2[k];
            Vector3 mid = t.SegHull[k][sp.Length / 2];
            int c = Array.FindIndex(cuts, q => Vector3.Dot(q, outward) > 0.7f && Math.Abs(PlaneDistance(q, mid)) < S.Gap + 0.003f);
            if (c < 0) return;
            if (stackHull == null) stackHull = new SurfaceIndex(S.StackHull, Enumerable.Range(0, S.StackHull.Length).ToArray(), S.TankCenter, 1e4f, 0.1f, 0.02f);
            Vector3 n = t.TileN, past = cuts[c];
            int w0 = acc.V.Count, rows = sp.Length + 1;
            bool open = false;
            for (int i = 0; i < rows; i++)
            {
                Vector3 h = i < sp.Length ? t.SegHull[k][i] : t.SegHull[(k + 1) % t.O.Length][0];
                h += past * (0.002f - PlaneDistance(cuts[c], h)); // just off the end face
                float deep = stackHull.Raycast(h + past * 0.012f + n * 0.01f, -n, 0.11f, 0.2f, out SurfaceHit next, false) ? Vector3.Dot(h - next.P, n) :
                    stackHull.Closest(h, 0.06f, Vector3.zero, -1.01f, out _, false) ? 0.15f : 0;
                open |= deep > 0.002f;
                Vector2 uv = Uv(t, (i < sp.Length ? sp[i] : t.O[(k + 1) % t.O.Length]) * 0.9f);
                Add(acc, h + n * 0.004f, past, uv);
                Add(acc, h - n * (Math.Max(deep, 0) + 0.008f), past, uv);
            }
            if (!open) { acc.V.RemoveRange(w0, 2 * rows); acc.N.RemoveRange(w0, 2 * rows); acc.Uv.RemoveRange(w0, 2 * rows); return; }
            for (int i = 0; i + 1 < rows; i++)
            {
                Tri(acc, tris, w0 + 2 * i, w0 + 2 * i + 2, w0 + 2 * i + 3, past);
                Tri(acc, tris, w0 + 2 * i, w0 + 2 * i + 3, w0 + 2 * i + 1, past);
            }
        }

        // Air under the tile bottom beyond SurfaceOffset at its outline samples (0 at the highest hull point); border:
        // only edges where the cover ends (no neighbour: border, footprint, cut), else all but mitred crease edges (they reach
        // over the far face under the neighbour's edge, hidden).
        private float MaxGap(Tile t, bool border)
        {
            float bottom = t.Htop - S.Thickness - S.SurfaceOffset, gap = 0;
            int m = t.SegHull.Length;
            for (int k = 0; k < m; k++)
            {
                if (OnCrease(t, t.Tags[k]) || border && GapMode(t, t.Tags[k]) != 1) continue;
                Vector3[] seg = t.SegHull[k];
                for (int i = OnCrease(t, t.Tags[(k + m - 1) % m]) ? 1 : 0; i < seg.Length; i++)
                    gap = Math.Max(gap, bottom - Vector3.Dot(seg[i] - t.C, t.TileN));
            }
            return gap;
        }

        // Polygon ring first..first+count-1: fan from centre (if >= 0) or, for convex rings, from the first corner.
        private static void Fan(Acc acc, List<int> tris, int centre, int first, int count, Vector3 n)
        {
            if (centre >= 0)
                for (int k = 0; k < count; k++) Tri(acc, tris, centre, first + k, first + (k + 1) % count, n);
            else
                for (int k = 1; k + 1 < count; k++) Tri(acc, tris, first, first + k, first + k + 1, n);
        }

        private static int Add(Acc a, Vector3 p, Vector3 n, Vector2 uv)
        {
            a.V.Add(p);
            a.N.Add(n);
            a.Uv.Add(uv);
            return a.V.Count - 1;
        }

        // Adds a triangle whose front face (Unity: Cross(b - a, c - a)) points along reference; drops slivers.
        private static void Tri(Acc acc, List<int> tris, int a, int b, int c, Vector3 reference)
        {
            Vector3 face = Vector3.Cross(acc.V[b] - acc.V[a], acc.V[c] - acc.V[a]);
            if (face.sqrMagnitude < 1e-14f) return;
            tris.Add(a);
            if (Vector3.Dot(face, reference) >= 0) { tris.Add(b); tris.Add(c); }
            else { tris.Add(c); tris.Add(b); }
        }

        // Give the return wall its own UV depth. Reusing the top edge on both sides collapses the
        // texture to a line and leaves RecalculateTangents without a usable normal-map basis.
        private static void CarbonWall(Acc acc, List<int> tris, Vector3 a, Vector3 b, Vector3 footA, Vector3 footB,
            Vector3 outward, Vector2 u, Vector2 v, float repeat)
        {
            Vector2 along = v - u;
            if (along.sqrMagnitude < 1e-10f)
            {
                along = Vector2.right * ((footB - footA).magnitude / repeat);
                v = u + along;
            }
            Vector2 down = new Vector2(along.y, -along.x) / (Math.Max(along.magnitude, 1e-8f) * repeat);
            int w = Add(acc, a, outward, u);
            Add(acc, b, outward, v);
            Add(acc, footA, outward, u + down * (a - footA).magnitude);
            Add(acc, footB, outward, v + down * (b - footB).magnitude);
            Tri(acc, tris, w, w + 1, w + 3, outward);
            Tri(acc, tris, w, w + 3, w + 2, outward);
        }

        // ---------- 1.12.1 Space Shuttle RCC / Carbon-Composite border ----------

        private List<(BorderSeg seg, bool stub)> stubs; // further looks at a wing (below): all stretches of border, and which are too short
        private int looks;

        private bool Stub(Vector3 p)
        {
            if (stubs == null) return false;
            float best = 0.16f;
            bool stub = false;
            foreach (var (q, s) in stubs)
            {
                Vector3 ab = q.B - q.A;
                float d = (q.A + ab * Mathf.Clamp01(Vector3.Dot(p - q.A, ab) / Math.Max(ab.sqrMagnitude, 1e-9f)) - p).sqrMagnitude;
                if (d < best) { best = d; stub = s; }
            }
            return stub;
        }

        // 1.13: a wing's flat bevels (12 deg and more) that run into the bevel of the other side at a sharp edge and are narrower than the strip are
        // bevels like the steep ones, not deck. The tip of winglet3 leans 23 deg and got no RCC, a facet of 17 deg in the corner tore the strip open.
        private void KnifeBevels(float steepCos)
        {
            knife.Clear();
            if (!wingReturn) return;
            var at = new Dictionary<(long, long), List<int>>();
            var flat = new List<(int k, Vector3 n, Vector3[] p)>();
            (long, long) Key(Vector3 p, Vector3 q) { long a = PointKey(p), b = PointKey(q); return a < b ? (a, b) : (b, a); }
            for (int k = 0; k < wrapIn.Length; k++)
            {
                if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out int o) || Obstacle(o)) continue;
                Vector3[] p = { a, b, c };
                for (int e = 0; e < 3; e++)
                {
                    var key = Key(p[e], p[(e + 1) % 3]);
                    if (!at.TryGetValue(key, out List<int> l)) at[key] = l = new List<int>(2);
                    l.Add(flat.Count);
                }
                flat.Add((k, n, p));
            }
            float Lean(Vector3 n) => Math.Abs(Vector3.Dot(n, decalN));
            bool Low(Vector3 n) => Lean(n) >= steepCos && Lean(n) <= 0.978f;
            List<int> Beside(Func<(int k, Vector3 n, Vector3[] p), (int k, Vector3 n, Vector3[] p), int, bool> with, int edges = 1)
            {
                var found = new List<int>();
                foreach (var f in flat)
                {
                    int hits = 0;
                    for (int e = 0; e < 3; e++)
                        foreach (int j in at[Key(f.p[e], f.p[(e + 1) % 3])])
                            if (flat[j].k != f.k && with(f, flat[j], e)) { hits++; break; }
                    if (hits >= edges) found.Add(f.k);
                }
                return found;
            }
            knife.UnionWith(Beside((f, g, e) => Low(f.n) && Low(g.n) && Vector3.Dot(f.n, decalN) * Vector3.Dot(g.n, decalN) < 0 &&
                Vector3.Cross(f.p[(e + 2) % 3] - f.p[e], (f.p[(e + 1) % 3] - f.p[e]).normalized).magnitude < carbonW));
            knife.UnionWith(Beside((f, g, e) => Low(f.n) && knife.Contains(g.k) && Vector3.Dot(f.n, g.n) > 0.9995f)); // the other half of a quad
            // all of a bevel or nothing: not a bit at its end (airlinerTailFin: 4 cm of a bevel 40 cm long, a hole)
            knife.ExceptWith(Beside((f, g, e) => Low(g.n) && !knife.Contains(g.k)));
            knife.UnionWith(Beside((f, g, e) => Lean(f.n) >= steepCos && (Lean(g.n) < steepCos || knife.Contains(g.k)), 3)); // a facet with bevels all round (tip corner of winglet: a hole)
        }

        private void PrepareCarbonBorder()
        {
            // 1.12.2 edge mode (cover edgeRccWidth): the strip runs only along the mask line, see CockpitEdgeBuilder
            edgeMode = (S.EdgeRccWidth > 0 || rings) && HasClip && !S.Overlay && S.CeramicSideDeg <= 0;
            if (!edgeMode && (!S.CarbonBorder || S.Overlay || HasClip || S.CeramicSideDeg > 0)) return;
            carbonW = edgeMode ? Mathf.Clamp(S.EdgeRccWidth, CockpitEdgeBuilder.MinWidth, CockpitEdgeBuilder.MaxWidth) : Mathf.Clamp(S.CarbonBorderWidth, 0.05f, 0.40f);

            // Thin parts (wings, fins, elevons: extent along decalN <= 0.65 m) wrap their steep open-air leading/tip bevels in carbon.
            // Thick fuselages/tanks only apply the carbon border strip along the open-air wrap boundary so curved flanks stay tiled.
            float minN = float.MaxValue, maxN = float.MinValue;
            Vector3 lo = Vector3.one * float.MaxValue, hi = Vector3.one * float.MinValue;
            float area = 0, oblique = 0;
            // mean normal of the cover: a decal on the lip of a small nose cone leans, against its own normal the cone counted as a plate
            Vector3 mean = Vector3.zero;
            for (int k = 0; k < wrapIn.Length; k++)
                if (wrapIn[k] && surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fk, out int o) && !Obstacle(o))
                    mean += fk * (Vector3.Cross(b - a, c - a).magnitude * (Vector3.Dot(fk, decalN) < 0 ? -1 : 1));
            mean = mean.normalized;
            for (int k = 0; k < wrapIn.Length; k++)
            {
                if (!wrapIn[k] || !surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fk, out int o) || Obstacle(o)) continue;
                float ak = Vector3.Cross(b - a, c - a).magnitude, dk = Math.Abs(Vector3.Dot(fk, mean));
                area += ak;
                if (dk > 0.6157f && dk < 0.94f) oblique += ak;
                float da = Vector3.Dot(a, decalN), db = Vector3.Dot(b, decalN), dc = Vector3.Dot(c, decalN);
                minN = Math.Min(minN, Math.Min(da, Math.Min(db, dc)));
                maxN = Math.Max(maxN, Math.Max(da, Math.Max(db, dc)));
                lo = Vector3.Min(lo, Vector3.Min(a, Vector3.Min(b, c)));
                hi = Vector3.Max(hi, Vector3.Max(a, Vector3.Max(b, c)));
            }
            if (lo.x > hi.x) return;
            wingReturn = S.WingEdge && !edgeMode && !S.LimitedTank && S.MaxWrapDeg >= 90f;
            // 1.13: a slim round body (0.625 m nose cones and tanks) is no plate although as thin as one: a quarter of its faces and more
            // stand at 20..52 deg. Its whole flanks came out as RCC, with a handful of tiles left in the middle.
            bool thinPart = wingReturn || !edgeMode && maxN > minN && (maxN - minN) <= 0.65f && (S.WingEdge || oblique < 0.25f * area);
            // 1.12.1 perf: only neighbor triangles within reach of our own hull are indexed (InsideNeighbor reaches the walls of a Mk3 fuselage around a buried root, 2.6 m); with
            // none of them near, every neighbor probe is skipped instead of querying a craft-wide index for each edge sample
            if (S.NeighborPos != null && S.NeighborTri != null && S.NeighborTri.Length >= 3)
            {
                var idx = new SurfaceIndex(S.NeighborPos, S.NeighborTri, (lo + hi) * 0.5f, (hi - lo).magnitude * 0.5f + 2.6f, 0.20f, 0.02f, S.NeighborOwner);
                neighborIndex = besideIndex = idx.TriangleCount > 0 ? idx : null;
                if (neighborIndex != null && !wingReturn && cuts != null && cuts.Any(StackCut))
                {
                    // whole parts: moved together in the editor or scaled, the next part reaches some way into this one (0.2 m on a Mk3 to Mk2 adapter)
                    int[] nt = S.NeighborTri;
                    bool Past(IEnumerable<int> part) => cuts.Any(cp =>
                    {
                        if (!StackCut(cp)) return false;
                        float near = float.MaxValue, far = float.MinValue;
                        foreach (int i in part)
                            for (int e = 0; e < 3; e++)
                            {
                                float d = PlaneDistance(cp, S.NeighborPos[nt[3 * i + e]]);
                                near = Math.Min(near, d); far = Math.Max(far, d);
                            }
                        return near > -0.3f && near + far > 0;
                    });
                    int[] beside = Enumerable.Range(0, nt.Length / 3).GroupBy(i => S.NeighborOwner != null ? S.NeighborOwner[i] : -1 - i).Where(g => !Past(g)).SelectMany(g => g).ToArray();
                    if (beside.Length < nt.Length / 3)
                    {
                        idx = beside.Length == 0 ? null : new SurfaceIndex(S.NeighborPos, beside.SelectMany(i => new[] { nt[3 * i], nt[3 * i + 1], nt[3 * i + 2] }).ToArray(),
                            (lo + hi) * 0.5f, (hi - lo).magnitude * 0.5f + 2.6f, 0.20f, 0.02f, S.NeighborOwner != null ? beside.Select(i => S.NeighborOwner[i]).ToArray() : null);
                        besideIndex = idx != null && idx.TriangleCount > 0 ? idx : null;
                    }
                }
            }

            // 1) Steep open-air edge triangles (wing leading edges, tips, trailing bevels): faces turned 52..152 deg from decalN.
            // 1.12.1 full-edge wrap: at default wrap (>= 95 deg) the carbon runs over the whole rounded leading edge and the upper
            // bevel/shoulder (up to 152 deg) and stops before the flat top deck (> 152 deg), instead of breaking off just past the apex.
            float steepCosMax = Mathf.Cos((wingReturn ? 24f : 52f) * Mathf.Deg2Rad);
            float steepCosMin = wingReturn ? -steepCosMax : S.MaxWrapDeg >= 95f ? Mathf.Cos(152f * Mathf.Deg2Rad) : cosWrap;
            float steepCosIn = Math.Min(steepCosMin, Mathf.Cos(128f * Mathf.Deg2Rad));
            KnifeBevels(steepCosMax);
            carbonSteepTris = new HashSet<int>();
            var steepGhost = new HashSet<int>(); // steep faces at a root/seam/cut-out: internal, no border
            var cornerTris = new HashSet<int>(); // of these, the facets that close a wing's corner after all
            // 1.13: an edge (a face n of it, way: out along it) that ends at p, off the wing or round a corner
            bool Ends(Vector3 p, Vector3 way, Vector3 n) => !surface.Closest(p + way * 0.02f, 0.004f, n, 0.9f, out _, false);
            // a flap of its own, not another part, covers the edge beside p
            bool Flap(Vector3 p, Vector3 outward) => S.Obstacle != null && surface.Closest(p + outward * 0.05f, 0.1f, Vector3.zero, -1.01f, out SurfaceHit h, false) && Obstacle(h.Owner);
            // splits a long face where f changes along axis (false then); null if it is the same all along. off: the way out of a wing's edge, where
            // another part beside it hides or leaves less than a strip width at the edge's end, that bit goes with the rest (slivers of RCC and tiles
            // there): without a split left, what f says of most of the face, so that both triangles of a short one agree
            bool? SplitAlong(int k, Vector3 a, Vector3 b, Vector3 c, Vector3 axis, Func<Vector3, bool> f, Vector3 off = default)
            {
                float ta = Vector3.Dot(a, axis), tb = Vector3.Dot(b, axis), tc = Vector3.Dot(c, axis);
                Vector3 loP = ta <= tb && ta <= tc ? a : tb <= tc ? b : c;
                Vector3 hiP = ta >= tb && ta >= tc ? a : tb >= tc ? b : c;
                float span = Vector3.Dot(hiP - loP, axis);
                int count = Mathf.CeilToInt(span / 0.1f);
                var transitions = new List<Vector4>();
                bool At(float t) => f(Vector3.Lerp(loP, hiP, t));
                float T(int i) => Mathf.Clamp((float)i / count, 0.005f / span, 1 - 0.005f / span); // both ends too: a wing sticks out 5 cm beside an elevon
                bool last = false, first = false;
                for (int i = 0; i <= count && span > 0.01f; i++)
                {
                    bool blocked = At(T(i));
                    if (i == 0) first = blocked;
                    else if (last != blocked)
                        transitions.Add(new Vector4(axis.x, axis.y, axis.z, -Vector3.Dot(loP, axis) - span * Change(T(i - 1), T(i), last, At)));
                    last = blocked;
                }
                if (transitions.Count > 0 && off != default)
                {
                    Vector3 fn = Vector3.Cross(b - a, c - a).normalized;
                    float Along(int i) => -transitions[i].w - Vector3.Dot(loP, axis);
                    bool Short(int i, float length, Vector3 end, Vector3 way) => length < carbonW && Ends(end, way, fn) && !Flap(loP + (hiP - loP) * (Along(i) / span), off);
                    if (Short(0, Along(0), loP, -axis)) { transitions.RemoveAt(0); first = !first; }
                    int z = transitions.Count - 1;
                    if (z >= 0 && Short(z, span - Along(z), hiP, axis)) transitions.RemoveAt(z);
                    if (transitions.Count == 0) { bevelCuts.Remove(k); return first && Enumerable.Range(0, 11).Count(i => At((i + 0.5f) / 11)) > 5; }
                }
                if (transitions.Count == 0) return null;
                bevelCuts[k] = (transitions.ToArray(), first);
                return false;
            }
            if (thinPart)
            {
                for (int k = 0; k < wrapIn.Length; k++)
                {
                    if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fn, out int o) || Obstacle(o)) continue;
                    float dotN = Vector3.Dot(fn, decalN);
                    Vector3 mid = (a + b + c) * (1f / 3f);
                    if (!knife.Contains(k) && (dotN >= steepCosMax || dotN <= (wrapIn[k] ? steepCosIn : steepCosMin)))
                    {
                        // 1.13: the cove in front of an elevon is one face from tip to root; its free ends beside the elevon stayed white
                        if (wingReturn && UnderObstacle(mid, fn))
                        {
                            Vector3 ab = b - a, bc = c - b, ca = a - c;
                            Vector3 ax = (ab.sqrMagnitude > bc.sqrMagnitude ? ab.sqrMagnitude > ca.sqrMagnitude ? ab : ca : bc.sqrMagnitude > ca.sqrMagnitude ? bc : ca).normalized;
                            SplitAlong(k, a, b, c, ax, p => UnderObstacle(p + Vector3.ProjectOnPlane(mid - p, ax), fn));
                        }
                        continue;
                    }
                    Vector3 horizN = fn - decalN * dotN;
                    Vector3 checkDir = horizN.sqrMagnitude > 1e-4f ? horizN.normalized : fn;
                    // A flap or a neighbouring wing can hide only part of a long bevel.
                    // Split at the transitions instead of rejecting the entire face by its centroid.
                    bool hidden = BevelHidden(mid, fn, checkDir);
                    if (wingReturn && (neighborIndex != null || S.Obstacle != null || cuts != null || S.KeepOut != null))
                        hidden = SplitAlong(k, a, b, c, Vector3.Cross(decalN, checkDir).normalized, p => BevelHidden(p, fn, checkDir), checkDir) ?? hidden;
                    if (hidden)
                    { steepGhost.Add(k); continue; }
                    carbonSteepTris.Add(k);
                }
                // the facets of a wing's corner beside another part close the end of the strip (they are hidden only at mid thickness): two rows, up to
                // 20 cm, then the rest of a flat end the second one began (half of a strake's end was left to the tiles)
                for (int row = 0; wingReturn && row < 5; row++)
                {
                    var open = new Dictionary<(long, long), Vector3>();
                    (long, long) Edge(Vector3 p, Vector3 q) { long i = PointKey(p), j = PointKey(q); return i < j ? (i, j) : (j, i); }
                    foreach (int k in carbonSteepTris)
                        if (surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out _))
                            foreach (var (p, q) in new[] { (a, b), (b, c), (c, a) })
                                if (!BevelOff(k, (p + q) / 2)) open[Edge(p, q)] = n;
                    var corner = steepGhost.Where(k =>
                    {
                        if (!surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fn, out _)) return false;
                        float Wide(Vector3 v) => Vector3.ProjectOnPlane(v, decalN).magnitude;
                        bool At(Vector3 p, Vector3 q) => open.TryGetValue(Edge(p, q), out Vector3 n) && (row < 2 || Vector3.Dot(n, fn) > 0.999f);
                        Vector3 mid = (a + b + c) / 3;
                        return Wide(b - a) < 0.2f && Wide(c - b) < 0.2f && Wide(a - c) < 0.2f && (At(a, b) || At(b, c) || At(c, a)) &&
                            !Stub(mid) && !InKeepOut(mid) && !UnderObstacle(mid, fn) && !Flap(mid, fn);
                    }).ToList();
                    steepGhost.ExceptWith(corner);
                    carbonSteepTris.UnionWith(corner);
                    cornerTris.UnionWith(corner);
                }
            }
            // 1.12.3: wrapped past the edge (Max wrap > 152 deg), the back deck of a thin part has a border chain of its own along the
            // same leading edge, with its own arc length: its strip's panel seams did not meet the front ones (double ridge) and the steep
            // faces took either chain's U per triangle (corrugated ribbing). Every carbon U then comes from the decal-side chain.
            frontU = wingReturn || thinPart && S.MaxWrapDeg > 152f;

            // 2) Collect non-steep kept triangles (clipped against cuts/footprint/keep-outs). On thin parts ALL steep side/bevel faces
            // are left out here (open-air carbonSteepTris and suppressed root/seam bevels alike).
            var triPos = new List<Vector3>();
            var triNorm = new List<Vector3>();
            var triVerts = new List<(int a, int b, int c)>();
            var triSrc = new List<int>();
            var vMap = new Dictionary<(int, int, int), int>();
            float keptArea = 0f;
            int WeldV(Vector3 p)
            {
                var key = (Mathf.RoundToInt(p.x * 2000f), Mathf.RoundToInt(p.y * 2000f), Mathf.RoundToInt(p.z * 2000f));
                if (!vMap.TryGetValue(key, out int id)) { vMap[key] = id = triPos.Count; triPos.Add(p); }
                return id;
            }
            void Keep(Vector3 a, Vector3 b, Vector3 c, Vector3 fn, int k)
            {
                int ia = WeldV(a), ib = WeldV(b), ic = WeldV(c);
                if (ia == ib || ib == ic || ic == ia) return;
                triVerts.Add((ia, ib, ic)); triNorm.Add(fn); triSrc.Add(k);
                keptArea += 0.5f * Vector3.Cross(b - a, c - a).magnitude;
            }
            bool hasPolyCuts = (cuts != null && cuts.Length > 0) || S.LimitedTank || S.KeepOut != null || edgeMode; // 1.13: edge mode: a mask alone cuts too
            for (int k = 0; k < wrapIn.Length; k++)
            {
                if ((!wrapIn[k] && !wingReturn) || carbonSteepTris.Contains(k) || !surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fn, out int o) || Obstacle(o)) continue;
                if (thinPart && (Math.Abs(Vector3.Dot(fn, decalN)) < steepCosMax || knife.Contains(k))) continue;
                bool split = bevelCuts.TryGetValue(k, out var bevel);
                if (!hasPolyCuts && !split)
                {
                    if (!UnderObstacle(new[] { a, b, c }, (a + b + c) * (1f / 3f), fn)) Keep(a, b, c, fn, k);
                    continue;
                }
                foreach (var piece in SkinPolygons(a, b, c, bevel.at))
                {
                    Vector3 mid = Vector3.zero;
                    foreach (Vector3 p in piece) mid += p;
                    mid /= piece.Count;
                    if (OutsideCuts(mid) || InKeepOut(mid) || (split ? BevelOff(k, mid) : UnderObstacle(piece, mid, fn)) || (S.LimitedTank && !Inside(mid, 0)) || (edgeMode && !InMaskExact(mid))) continue;
                    for (int j = 1; j + 1 < piece.Count; j++) Keep(piece[0], piece[j], piece[j + 1], fn, k);
                }
            }
            if (triVerts.Count == 0 && carbonSteepTris.Count == 0) return;

            var edgeAdj = new Dictionary<(int, int), List<(int tri, int opp)>>();
            void AddEdge(int u, int v, int ti, int opp)
            {
                var key = u < v ? (u, v) : (v, u);
                if (!edgeAdj.TryGetValue(key, out var list)) edgeAdj[key] = list = new List<(int, int)>();
                list.Add((ti, opp));
            }
            for (int ti = 0; ti < triVerts.Count; ti++)
            {
                var (ia, ib, ic) = triVerts[ti];
                AddEdge(ia, ib, ti, ic);
                AddEdge(ib, ic, ti, ia);
                AddEdge(ic, ia, ti, ib);
            }

            // 3) Faces past Max wrap, grouped into connected pieces (welded at 1 mm, across any bend). A big piece is open air beyond
            // the cover (the far side of a tank, a wing's top deck); a small one enclosed by the cover is a recess in it (hatch well,
            // docking port pocket, window frame): its rim is internal and gets no carbon.
            int slots = surface.TriangleSlots;
            var comp = new int[slots];
            for (int k = 0; k < slots; k++) comp[k] = k;
            int Find(int x) { while (comp[x] != x) { comp[x] = comp[comp[x]]; x = comp[x]; } return x; }
            var edgeTri = new Dictionary<(long, long), int>();
            long VKey(Vector3 p) => HashKey(Mathf.RoundToInt(p.x * 1000f), Mathf.RoundToInt(p.y * 1000f), Mathf.RoundToInt(p.z * 1000f));
            var beyondArea = new Dictionary<int, float>();
            var beyondNorm = new Dictionary<int, Vector3>();
            for (int k = 0; k < slots; k++)
            {
                if (wrapIn[k] || !surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out _, out int o) || Obstacle(o)) continue;
                long ka = VKey(a), kb = VKey(b), kc = VKey(c);
                foreach (var (p, q) in new[] { (ka, kb), (kb, kc), (kc, ka) })
                {
                    var key = p < q ? (p, q) : (q, p);
                    if (edgeTri.TryGetValue(key, out int j)) { int rj = Find(j), rk = Find(k); if (rj != rk) comp[rj] = rk; }
                    else edgeTri[key] = k;
                }
            }
            for (int k = 0; k < slots; k++)
                if (!wrapIn[k] && surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out _, out int o) && !Obstacle(o))
                {
                    int r = Find(k);
                    Vector3 cr = 0.5f * Vector3.Cross(b - a, c - a);
                    beyondArea[r] = (beyondArea.TryGetValue(r, out float ar) ? ar : 0f) + cr.magnitude;
                    beyondNorm[r] = (beyondNorm.TryGetValue(r, out Vector3 nr) ? nr : Vector3.zero) + cr;
                }
            float openArea = Math.Max(0.12f, 0.08f * keptArea);

            // 1.13: area of the connected piece of the cover each kept face belongs to (OutsideBorder)
            var pieceOf = new int[triVerts.Count];
            var pieceArea = new float[triVerts.Count];
            for (int i = 0; i < pieceOf.Length; i++) pieceOf[i] = i;
            int Piece(int x) { while (pieceOf[x] != x) { pieceOf[x] = pieceOf[pieceOf[x]]; x = pieceOf[x]; } return x; }
            foreach (var list in edgeAdj.Values)
                for (int i = 1; i < list.Count; i++) pieceOf[Piece(list[i].tri)] = Piece(list[0].tri);
            for (int i = 0; i < pieceOf.Length; i++)
            {
                var (ia, ib, ic) = triVerts[i];
                pieceArea[Piece(i)] += 0.5f * Vector3.Cross(triPos[ib] - triPos[ia], triPos[ic] - triPos[ia]).magnitude;
            }

            // Is this edge sample on the open-air side of the cover? Looks at the hull just past the edge (2 cm out, 3 mm down).
            bool OpenAir(Vector3 mid, Vector3 outDir, Vector3 fn, int src)
            {
                Vector3 q = mid + outDir * 0.02f - fn * 0.003f;
                if (noses.Exists(e => Math.Abs(PlaneDistance(e.Plane, mid)) < 0.003f && Vector3.Dot(e.Plane, outDir) > 0.3f)) return false; // the nose goes on
                if (surface.Triangle(src, out Vector3 sa, out Vector3 sb, out Vector3 sc, out _, out _))
                {
                    Vector3 own = SurfaceIndex.ClosestPointOnTriangle(q, sa, sb, sc, out _, out _, out _);
                    if ((own - q).sqrMagnitude < 0.0045f * 0.0045f) // the same hull face goes on: a keep-out, cut or footprint split it
                        return OutsideCuts(own) || (S.LimitedTank && !Inside(own, 0));
                }
                if (!surface.Closest(q, 0.05f, Vector3.zero, -1.01f, out SurfaceHit h, false, src)) return true; // open mesh edge
                Vector3 p = h.P;
                if (OutsideCuts(p) || (S.LimitedTank && !Inside(p, 0))) return true;            // stack cut / footprint: the cover's real end
                if (Obstacle(h.Owner) || steepGhost.Contains(h.Triangle)) return false;          // glued part, door, hinge, RCS block, root bevel
                if (carbonSteepTris.Contains(h.Triangle)) return true;                           // the strip runs on over the steep leading edge
                if (wingReturn && Vector3.Dot(fn, h.FaceN) < -0.7f) return true; // sharp trailing edge
                // 1.13: the next face along the same skin, not one beyond the edge: the skin ends here (lip of the Mk1 intake, RCC in bits)
                if (wrapIn[h.Triangle] && !wingReturn && Vector3.Dot(h.FaceN, fn) > 0.9f && Vector3.Dot(p - mid, outDir) < 0.005f) return true;
                if (wrapIn[h.Triangle] || wingReturn) return false;                             // keep-out, under an obstacle, mesh seam
                // 1.13: the same flat face goes on past the wrap line that split it (its rest shares no corner points with the faces round it and
                // counted as a small recess: the strip broke off half way along the flank of the Mk3 to 2.5 m adapter)
                if (wrapCut != null && wrapCut[h.Triangle] && Vector3.Dot(h.FaceN, fn) > 0.9999f && Math.Abs(Vector3.Dot(p - mid, fn)) < 0.004f) return true;
                int br = Find(h.Triangle);
                if (!beyondArea.TryGetValue(br, out float area)) return false;
                if (area >= openArea) return true;
                // Leeward side of small or UV-split cones faces strictly away from decalN (unlike windward hatch/window wells whose walls cancel)
                // 1.13: and is a good part of it: the lower wall of a window and the back of a pipe on a big hull face away too (RCC rings there)
                return area >= Math.Max(0.015f, 0.08f * keptArea) && beyondNorm.TryGetValue(br, out Vector3 bn) && bn.sqrMagnitude > 1e-8f && Vector3.Dot(bn.normalized, decalN) < -0.25f;
            }

            // 4) Open-air boundary edges of the kept faces: never around internal cut-outs (windows, hatches, RCS, obstacles, hinges),
            // recesses or creases; only the true outer wrap/silhouette/cut/footprint boundary and open edges get carbon.
            openBorderSegs = new List<BorderSeg>();
            var caps = new List<Vector3>(); // where the strip runs on to the end of a wing's edge, see SplitAlong
            foreach (var kv in edgeAdj)
            {
                var list = kv.Value;
                if (list.Count != 1) continue;
                int before = openBorderSegs.Count;
                var (ti, opp) = list[0];
                Vector3 pa = triPos[kv.Key.Item1], pb = triPos[kv.Key.Item2];
                float len = (pb - pa).magnitude;
                if (len < (rings ? 1e-3f : 1e-4f)) continue;
                Vector3 edgeDir = (pb - pa) / len;
                int subCount = Math.Max(1, Mathf.CeilToInt(len / 0.10f));
                Vector3 fn = triNorm[ti];
                Vector3 outDir = Vector3.Cross(edgeDir, fn);
                if (outDir.sqrMagnitude < 1e-8f) continue;
                outDir.Normalize();
                if (Vector3.Dot(outDir, (pa + pb) * 0.5f - triPos[opp]) < 0) outDir = -outDir;
                Vector3 horizOut = outDir - decalN * Vector3.Dot(outDir, decalN);
                bool hasHoriz = horizOut.sqrMagnitude > 1e-4f && Math.Abs(Vector3.Dot(outDir, decalN)) > 0.15f;
                if (hasHoriz) horizOut.Normalize();
                // 1.12.1 perf, coarse to fine: every other 10 cm sample (and the last) is tested; a sample between two that agree takes
                // their answer, one between two that differ is tested itself (where a seam or neighbor starts along the edge)
                var open = new sbyte[subCount]; // 0 untested, 1 border, -1 none
                bool OpenAt(float t)
                {
                    Vector3 mid = Vector3.Lerp(pa, pb, t);
                    return edgeMode // the mask line splits a hull face, so no OpenAir probe: only the mask line itself qualifies
                        ? CockpitEdgeBuilder.IsRccEdge(mid, cuts, S.ClipPlanes, S.Regions, rings ? 0.0003f : 0.01f) && !InKeepOut(mid) && !AbutsNeighbor(mid, outDir, edgeDir)
                        : !Stub(mid) && !InKeepOut(mid) && OpenAir(mid, outDir, fn, triSrc[ti]) && (!wingReturn && EndsOnHull(mid, outDir) || !AbutsNeighbor(mid, outDir, edgeDir) && !(hasHoriz && AbutsNeighbor(mid, horizOut, edgeDir)));
                }
                bool Open(int si)
                {
                    if (open[si] == 0) open[si] = (sbyte)(OpenAt((si + 0.5f) / subCount) ? 1 : -1);
                    return open[si] > 0;
                }
                for (int si = 0; si < subCount; si += 2) Open(si);
                Open(subCount - 1);
                for (int si = 1; si < subCount - 1; si += 2)
                    if (open[si] == 0 && open[si - 1] == open[si + 1]) open[si] = open[si - 1];
                void Add(float t0, float t1)
                {
                    Vector3 sm = Vector3.Lerp(pa, pb, (t0 + t1) / 2);
                    SurfaceHit sh = default;
                    bool onto = carbonSteepTris.Count > 0 && surface.Closest(sm + outDir * 0.02f - fn * 0.003f, 0.05f, Vector3.zero, -1.01f, out sh, false, triSrc[ti]) &&
                        carbonSteepTris.Contains(sh.Triangle);
                    if (onto && cornerTris.Contains(sh.Triangle)) return; // no strip of its own beside them, the one along the edge ends there: it hung down as a tongue
                    openBorderSegs.Add(new BorderSeg { A = Vector3.Lerp(pa, pb, t0), B = Vector3.Lerp(pa, pb, t1), Out = outDir, N = fn, OntoSteep = onto, SteepN = onto ? sh.FaceN : fn, Cover = pieceArea[Piece(ti)] });
                }
                // 1.13: the strip on the deck ends where the one on the bevel does, not on a 10 cm grid
                float end = Math.Min(0.25f, 0.005f / len);
                bool openA = wingReturn ? OpenAt(end) : Open(0), openB = wingReturn ? OpenAt(1 - end) : Open(subCount - 1);
                if (openA && !Open(0)) Add(0, Change(end, 0.5f / subCount, true, OpenAt));
                for (int si = 0; si < subCount; si++)
                    if (Open(si))
                    {
                        float t0 = (float)si / subCount, t1 = (float)(si + 1) / subCount;
                        if (wingReturn)
                        {
                            if (si > 0 ? !Open(si - 1) : !openA) t0 = Change(si > 0 ? (si - 0.5f) / subCount : end, (si + 0.5f) / subCount, false, OpenAt);
                            if (si + 1 < subCount ? !Open(si + 1) : !openB) t1 = Change((si + 0.5f) / subCount, si + 1 < subCount ? (si + 1.5f) / subCount : 1 - end, true, OpenAt);
                        }
                        Add(t0, t1);
                    }
                if (openB && !Open(subCount - 1)) Add(Change(1 - 0.5f / subCount, 1 - end, false, OpenAt), 1);
                if (!wingReturn || openBorderSegs.Count == before || openA && openB) continue;
                var mine = openBorderSegs.GetRange(before, openBorderSegs.Count - before).OrderBy(q => Vector3.Dot(q.A, edgeDir)).ToList();
                float gapA = (mine[0].A - pa).magnitude, gapB = (mine[mine.Count - 1].B - pb).magnitude;
                bool Tidy(float bit, Vector3 at, Vector3 tip, Vector3 way) => bit > 0.001f && bit < carbonW && Ends(tip, way, fn) && !Flap(at, outDir);
                if (!openA && Tidy(gapA, mine[0].A, pa, -edgeDir)) { BorderSeg q = mine[0]; q.A = pa; mine[0] = q; caps.Add(pa); }
                if (!openB && Tidy(gapB, mine[mine.Count - 1].B, pb, edgeDir)) { BorderSeg q = mine[mine.Count - 1]; q.B = pb; mine[mine.Count - 1] = q; caps.Add(pb); }
                if (openA != openB && len > carbonW && Tidy(mine.Sum(q => (q.B - q.A).magnitude), openA ? mine[0].B : mine[mine.Count - 1].A, openA ? pa : pb, openA ? -edgeDir : edgeDir)) { mine.Clear(); caps.Add(openA ? pa : pb); }
                openBorderSegs.RemoveRange(before, openBorderSegs.Count - before);
                openBorderSegs.AddRange(mine);
            }

            if (openBorderSegs.Count == 0 && carbonSteepTris.Count == 0) return;

            // 3) Chain connected open-air boundary segments for continuous arc-length U along leading edges & wingtips
            ChainBorderSegments();
            // 1.13: a wing's edge that shows for less than three strip widths between two other parts is no leading edge: tiles, as beside it. The deck
            // and the bevel are judged apart above, so once more from the start with these stretches closed. Not where the height cut ends them.
            // (closing one can leave a bit of the edge round the corner: again, three times at most)
            if (wingReturn && looks++ < 3)
            {
                bool Free(Vector3 p) => cuts == null || cuts.All(cp => Math.Abs(PlaneDistance(cp, p)) > 0.01f);
                var few = new HashSet<int>(openBorderSegs.GroupBy(q => q.Chain).Where(g => g.Max(q => q.U1) < 3 * carbonW).Where(g =>
                {
                    Vector3 first = g.OrderBy(q => q.U0).First().A, last = g.OrderBy(q => q.U1).Last().B;
                    return (first - last).magnitude > 0.1f * g.Max(q => q.U1) && Free(first) && Free(last); // not a ring
                }).Select(g => g.Key));
                if (few.Count > 0)
                {
                    stubs = openBorderSegs.Select(q => (q, few.Contains(q.Chain))).Concat(stubs == null ? new List<(BorderSeg, bool)>() : stubs.Where(q => q.stub)).ToList();
                    openBorderSegs.Clear();
                    bevelCuts.Clear();
                    PrepareCarbonBorder();
                    return;
                }
            }
            // the chain's end is square to the strip, the wing's end mostly not: past the corner, else a wedge of the deck was left to the tiles
            for (int i = 0; i < openBorderSegs.Count && caps.Count > 0; i++)
            {
                BorderSeg sg = openBorderSegs[i];
                Vector3 along = (sg.B - sg.A).normalized;
                bool Cap(Vector3 p) => caps.Exists(q => (q - p).sqrMagnitude < 1e-6f) && openBorderSegs.Count(q => (q.A - p).sqrMagnitude < 2.5e-5f || (q.B - p).sqrMagnitude < 2.5e-5f) == 1;
                if (Cap(sg.A)) { sg.A -= along * carbonW; sg.U0 -= carbonW; }
                if (Cap(sg.B)) { sg.B += along * carbonW; sg.U1 += carbonW; }
                openBorderSegs[i] = sg;
            }
            if (!edgeMode && !wingReturn)
            {
                if (JoinBorders()) ChainBorderSegments();
                // 1.13: a bit of border on a small piece of the cover (the end of a pipe or a nozzle stub on the hull), three strip widths long or so long that
                // the strip would take the whole piece, laid RCC discs round it; so did a bit a centimetre long across a step in the hull, anywhere
                // (nor is a border shorter than the strip is wide one: between a wing's root and the stack joint it was a round blob)
                var stray = new HashSet<int>(openBorderSegs.GroupBy(q => q.Chain).Where(g => g.Max(q => q.U1) < carbonW).Select(g => g.Key));
                openBorderSegs.RemoveAll(q => stray.Contains(q.Chain));
                float whole = openBorderSegs.Count == 0 ? 0 : openBorderSegs.Max(q => q.Cover);
                stray = new HashSet<int>(openBorderSegs.GroupBy(q => q.Chain).Where(g => g.Max(q => q.Cover) < Math.Min(0.05f * whole, g.Max(q => q.U1) < 3 * carbonW ? whole : g.Max(q => q.U1) * carbonW)).Select(g => g.Key));
                openBorderSegs.RemoveAll(q => stray.Contains(q.Chain));
                SmoothBorderStairs();
                foreach (var g in openBorderSegs.GroupBy(q => q.Chain))
                {
                    Vector3 first = g.OrderBy(q => q.U0).First().A, last = g.OrderBy(q => q.U1).Last().B;
                    if ((first - last).sqrMagnitude > 1e-4f) { bandEnds.Add(first); bandEnds.Add(last); }
                }
                // 1.13: a border that meets a stack joint at a slant goes on past it: the strip closed with half a round end there
                if (cuts != null)
                    for (int i = 0; i < openBorderSegs.Count; i++)
                    {
                        BorderSeg sg = openBorderSegs[i];
                        Vector3 along = (sg.B - sg.A).normalized;
                        foreach (Vector4 cp in cuts)
                        {
                            if (!StackCut(cp) || Math.Abs(Vector3.Dot(cp, along)) < 0.4f) continue;
                            if (Math.Abs(PlaneDistance(cp, sg.A)) < 0.003f && Vector3.Dot(cp, along) < 0) { sg.A -= along * carbonW; sg.U0 -= carbonW; }
                            else if (Math.Abs(PlaneDistance(cp, sg.B)) < 0.003f && Vector3.Dot(cp, along) > 0) { sg.B += along * carbonW; sg.U1 += carbonW; }
                        }
                        openBorderSegs[i] = sg;
                    }
                // a strip that runs up to a nose's own tiles ends there in the middle of a panel, not with a joint right beside the seam
                float panel = S.Shape == TileShape.Hex ? 1.20f / 4 : 1.60f / 3;
                var shift = new Dictionary<int, float>();
                foreach (BorderSeg sg in openBorderSegs)
                    foreach (var tip in noses)
                    {
                        float a = PlaneDistance(tip.Plane, sg.A), b = PlaneDistance(tip.Plane, sg.B);
                        if (a > 0.01f != b > 0.01f) shift[sg.Chain] = panel / 2 - Mathf.Repeat(Mathf.LerpUnclamped(sg.U0, sg.U1, a / (a - b)), panel);
                    }
                for (int i = 0; i < openBorderSegs.Count; i++)
                    if (shift.TryGetValue(openBorderSegs[i].Chain, out float by))
                    {
                        BorderSeg sg = openBorderSegs[i];
                        sg.U0 += by; sg.U1 += by;
                        openBorderSegs[i] = sg;
                    }
            }
            if (edgeMode || wingReturn)
            {
                chainRepeat = new Dictionary<int, float>();
                foreach (BorderSeg sg in openBorderSegs) chainRepeat[sg.Chain] = Math.Max(chainRepeat.TryGetValue(sg.Chain, out float l) ? l : 0f, sg.U1);
                chainEnd = new Dictionary<int, float>(chainRepeat);
                float repeat = S.Shape == TileShape.Hex ? 1.20f : 1.60f;
                foreach (int ch in new List<int>(chainRepeat.Keys))
                {
                    float length = chainRepeat[ch];
                    chainRepeat[ch] = edgeMode ? CockpitEdgeBuilder.SnapRepeat(length) :
                        length < repeat ? repeat : length / Mathf.RoundToInt(length / repeat);
                }
            }

            // 4) Build spatial lookup grid over openBorderSegs
            carbonGridCell = Math.Max(carbonW * 1.25f, 0.12f);
            carbonSegGrid = new Dictionary<long, List<int>>();
            float pad = carbonW + 1.2f * s + (frontU ? 0.65f + carbonW : 0f); // frontU: the back strip finds the front chain across the part
            for (int i = 0; i < openBorderSegs.Count; i++)
            {
                BorderSeg seg = openBorderSegs[i];
                Vector3 sLo = Vector3.Min(seg.A, seg.B) - Vector3.one * pad;
                Vector3 sHi = Vector3.Max(seg.A, seg.B) + Vector3.one * pad;
                int x0 = Mathf.FloorToInt(sLo.x / carbonGridCell), x1 = Mathf.FloorToInt(sHi.x / carbonGridCell);
                int y0 = Mathf.FloorToInt(sLo.y / carbonGridCell), y1 = Mathf.FloorToInt(sHi.y / carbonGridCell);
                int z0 = Mathf.FloorToInt(sLo.z / carbonGridCell), z1 = Mathf.FloorToInt(sHi.z / carbonGridCell);
                for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                        for (int z = z0; z <= z1; z++)
                        {
                            long key = HashKey(x, y, z);
                            if (!carbonSegGrid.TryGetValue(key, out List<int> cell)) carbonSegGrid[key] = cell = new List<int>();
                            cell.Add(i);
                        }
            }
            carbonBorderActive = true;
        }

        private bool StackCut(Vector4 cp) => S.TankAxis != Vector3.zero && Math.Abs(Vector3.Dot(cp, S.TankAxis)) > 0.5f; // else the height cut

        private bool OutsideCuts(Vector3 p)
        {
            if (cuts == null) return false;
            foreach (Vector4 cp in cuts)
                if (cp.x * p.x + cp.y * p.y + cp.z * p.z + cp.w > 1e-4f) return true;
            return false;
        }

        // 1.13: the height cut hides no part of a wing's edge, it cuts it off (SkinPolygons): a long face was tested along its diagonal
        // and lost the RCC from where that crossed the height line
        private bool BevelHidden(Vector3 p, Vector3 fn, Vector3 checkDir) =>
            !wingReturn && OutsideCuts(p) || Stub(p) || InKeepOut(p) || UnderObstacle(p, fn) || AbutsNeighbor(p, checkDir) || !wingReturn && AbutsNeighbor(p, fn);

        // where f changes from `before` between a and b (bisection to 1/32)
        private static float Change(float a, float b, bool before, Func<float, bool> f)
        {
            for (int i = 0; i < 5; i++)
            {
                float m = (a + b) / 2;
                if (f(m) == before) a = m; else b = m;
            }
            return (a + b) / 2;
        }

        // 1.13 wings: another part ends the RCC only where it stands across the edge (a root at the fuselage, panel to panel, an elevon) or
        // the edge is buried in it. Judged at mid thickness, so both decks and the bevel between them agree: a tank that touches a
        // deck, or lies past the end of a swept edge, took the band off in pieces (black rectangles, wingShuttleDelta)
        private bool AcrossEdge(Vector3 p, Vector3 dir)
        {
            Vector3 o = Vector3.ProjectOnPlane(dir, decalN);
            if (o.sqrMagnitude < 1e-4f) return false;
            o.Normalize();
            Vector3 mid = p - o * 0.1f;
            float half = 0;
            if (surface.Raycast(mid + decalN * 0.65f, -decalN, 1.3f, 0.1f, out SurfaceHit top, false) && !Obstacle(top.Owner) &&
                surface.Raycast(mid - decalN * 0.65f, decalN, 1.3f, 0.1f, out SurfaceHit low, false) && !Obstacle(low.Owner))
            {
                mid = (top.P + low.P) / 2;
                half = Math.Max(0, Vector3.Dot(top.P - low.P, decalN) / 2);
            }
            float rim = surface.Raycast(mid, o, 0.5f, -1.01f, out SurfaceHit e, false) ? Vector3.Dot(e.P - mid, o) : 0.1f;
            bool Faces(SurfaceHit h)
            {
                Vector3 w = Vector3.ProjectOnPlane(h.FaceN, decalN);
                return w.sqrMagnitude > 0.1f && Vector3.Dot(w.normalized, o) < -0.85f;
            }
            if (half > 0 && !Obstacle(e.Owner) && Faces(e)) return true; // its own rudder and the wing overlap by a millimetre
            for (int i = -1; i <= 1; i++)
            {
                Vector3 q = mid + decalN * (i * 0.6f * half);
                // 1.13: past the wing's own skins (the cove in front of an elevon is a second one, up to 5 cm behind the first): RCC came up in mid hinge
                float far = rim, end = rim + 0.1f;
                while (surface.Raycast(q + o * (far + 0.002f), o, end - far, -1.01f, out SurfaceHit oh, false))
                {
                    if (Faces(oh)) return true; // also the wing's own rudder behind its hinge gap (winglet3): a band ran across the deck there
                    if (Obstacle(oh.Owner)) break;
                    far = Vector3.Dot(oh.P - q, o);
                }
                if (neighborIndex != null && neighborIndex.Raycast(q, o, rim + 0.06f, -1.01f, out SurfaceHit nh, false) && Faces(nh)) return true;
            }
            Vector3 past = mid + o * (rim + 0.01f);
            // an elevon pushed deep into the wing: its front lies far inboard, the wing's edge in its middle
            bool Leaves(Vector3 way) => surface.Raycast(past, way, 1f, -1.01f, out SurfaceHit h, false) && Obstacle(h.Owner) && Vector3.Dot(h.FaceN, way) > 0;
            if (S.Obstacle != null && Leaves(decalN) && Leaves(-decalN)) return true;
            return InsideNeighbor(past, o, neighborIndex);
        }

        private bool InsideNeighbor(Vector3 q, Vector3 outDir, SurfaceIndex neighborIndex)
        {
            if (neighborIndex == null) return false;
            bool hitPosN = neighborIndex.Raycast(q, decalN, 4.5f, -1.01f, out SurfaceHit h1, false);
            bool hitNegN = neighborIndex.Raycast(q, -decalN, 4.5f, -1.01f, out SurfaceHit h2, false);
            // Sandwiched between floor and roof of a neighbor hull (works for BOTH solid tanks AND hollow Mk2/Mk3 cargo bays!)
            // 1.13: both hits on the same part. A free leading edge between two different parts (fuselage behind it, a cockpit or
            // tank somewhere ahead) counted as buried and lost its RCC in pieces (wingShuttleDelta)
            if (hitPosN && hitNegN && h1.Owner == h2.Owner) return true;
            // Sandwiched horizontally between near and far walls of a neighbor hull (e.g. wing root penetrating flush/under a Mk3 belly/chine!)
            for (int lv = 0; lv < 2; lv++)
            {
                Vector3 qMid = q - decalN * (lv == 0 ? 0.08f : 0.24f);
                bool hitPosO = neighborIndex.Raycast(qMid, outDir, 4.5f, -1.01f, out SurfaceHit h3, false);
                bool hitNegO = neighborIndex.Raycast(qMid, -outDir, 2.5f, -1.01f, out SurfaceHit h4, false);
                if (hitPosO && hitNegO && h3.Owner == h4.Owner) return true;
                if (lv == 0)
                {
                    // leaving the same part's hull in two of the four directions: inside it
                    bool e1 = hitPosN && Vector3.Dot(h1.FaceN, decalN) > 0.05f, e2 = hitNegN && Vector3.Dot(h2.FaceN, -decalN) > 0.05f;
                    bool e3 = hitPosO && Vector3.Dot(h3.FaceN, outDir) > 0.05f, e4 = hitNegO && Vector3.Dot(h4.FaceN, -outDir) > 0.05f;
                    if (e1 && (e3 && h1.Owner == h3.Owner || e4 && h1.Owner == h4.Owner) ||
                        e2 && (e3 && h2.Owner == h3.Owner || e4 && h2.Owner == h4.Owner)) return true;
                }
            }
            return false;
        }

        // 1.13: the cover ends in the middle of the hull (height cut, wrap line): the strip lies inside the cover, so a
        // wing 10 cm further round is not in its way. AbutsNeighbor's probes reach 28 cm and took the strip away, or bits of it, all along the wing.
        // Nor is a wing right on the line: the strip runs through it, else it broke up where the skin of a slightly turned wing crossed it.
        private bool EndsOnHull(Vector3 p, Vector3 outDir) =>
            surface.Closest(p + outDir * 0.05f, 0.035f, Vector3.zero, -1.01f, out SurfaceHit on, false) && !Obstacle(on.Owner) && (OutsideCuts(on.P) || !wrapIn[on.Triangle]) &&
            !(cuts != null && cuts.Any(cp => StackCut(cp) && PlaneDistance(cp, on.P) > 0)); // a stack joint, the parts pushed into each other

        // edge: its direction. Only an edge that lies in the joint's plane runs along the joint; outDir does not tell that on a leaning flank
        private bool AbutsNeighbor(Vector3 p, Vector3 outDir, Vector3? edge = null)
        {
            if (wingReturn) return AcrossEdge(p, outDir);
            // Check obstacles belonging to this decal (e.g. glued elevons/flaps/intakes on a wing trailing edge)
            if (S.Obstacle != null)
            {
                if (surface.Closest(p + outDir * 0.06f, 0.055f, Vector3.zero, -1.01f, out SurfaceHit oh, false) && Obstacle(oh.Owner)) return true;
                if (surface.Closest(p + outDir * 0.14f - decalN * 0.05f, 0.085f, Vector3.zero, -1.01f, out SurfaceHit oh2, false) && Obstacle(oh2.Owner)) return true;
                if (surface.Raycast(p + outDir * 0.005f, outDir, 0.24f, -1.01f, out SurfaceHit oray, false) && Obstacle(oray.Owner)) return true;
                if (surface.Raycast(p - decalN * 0.05f + outDir * 0.005f, outDir, 0.24f, -1.01f, out SurfaceHit oray2, false) && Obstacle(oray2.Owner)) return true;
            }
            // 1.13: the next part of the stack ends only the border along the joint. The one that runs into the joint goes on over there: it lost
            // its last 10 cm to every neighbour, and each shield's strip closed with a round end of its own
            SurfaceIndex neighborIndex = cuts != null && cuts.Any(cp => StackCut(cp) && (edge.HasValue ? Vector3.Dot(cp, outDir) > 0.05f && Math.Abs(Vector3.Dot(cp, edge.Value)) < 0.4f : Vector3.Dot(cp, outDir) > 0.7f)) ? this.neighborIndex : besideIndex;
            if (neighborIndex == null) return false;
            // 1.12.1 perf: every probe below stays within 0.4 m of p; with no neighbor surface that close only the containment
            // test of p itself (a root buried deep inside a fuselage) is left
            if (!neighborIndex.Closest(p, 0.42f, Vector3.zero, -1.01f, out SurfaceHit nh, false)) return InsideNeighbor(p, outDir, neighborIndex);
            // Edge point itself is physically touching or embedded in a neighbor surface (catches chamfered wing roots like structuralWing on Mk3)
            if ((nh.P - p).sqrMagnitude <= 0.035f * 0.035f) return true;
            // Probe outward along outDir: radius < 0.65 * step so even a 45-deg swept leading-edge corner never false-triggers!
            Vector3 probe = p + outDir * 0.07f;
            if (neighborIndex.Closest(probe, 0.055f, Vector3.zero, -1.01f, out _, false)) return true;
            // Mid-thickness & far-step probes catch wing-to-wing beveled V-grooves and slight assembly steps (multi-piece wings)
            Vector3 probeMid = p + outDir * 0.14f - decalN * 0.05f;
            if (neighborIndex.Closest(probeMid, 0.085f, Vector3.zero, -1.01f, out _, false)) return true;
            Vector3 probeFar = p + outDir * 0.18f;
            if (neighborIndex.Closest(probeFar, 0.105f, Vector3.zero, -1.01f, out _, false)) return true;
            if (neighborIndex.Raycast(p + outDir * 0.005f, outDir, 0.28f, -1.01f, out _, false)) return true;
            if (neighborIndex.Raycast(p - decalN * 0.05f + outDir * 0.005f, outDir, 0.28f, -1.01f, out _, false)) return true;
            if (neighborIndex.Raycast(p + decalN * 0.04f + outDir * 0.005f, outDir, 0.28f, -1.01f, out _, false)) return true;
            // Wing root tucked directly beneath a sloping fuselage chine (e.g. Mk3 lower chine): 10 cm past the edge sits directly under the fuselage wall
            if (neighborIndex.Raycast(p + outDir * 0.10f, -decalN, 0.35f, -1.01f, out _, false)) return true;
            // Solid containment check (works for any neighbor thickness: thin wing panel OR 5 m wide Mk3 fuselage)
            if (InsideNeighbor(p, outDir, neighborIndex) || InsideNeighbor(probe, outDir, neighborIndex) || InsideNeighbor(probeMid, outDir, neighborIndex)) return true;
            return false;
        }

        private void ChainBorderSegments()
        {
            int n = openBorderSegs.Count;
            if (n == 0) return;
            var ep = new Dictionary<(int, int, int), List<(Vector3 p, int i)>>();
            (int, int, int) Key(Vector3 p) => (Mathf.RoundToInt(p.x * 200f), Mathf.RoundToInt(p.y * 200f), Mathf.RoundToInt(p.z * 200f));
            void AddEp(Vector3 p, int i)
            {
                var k = Key(p);
                if (!ep.TryGetValue(k, out var l)) ep[k] = l = new List<(Vector3, int)>();
                l.Add((p, i));
            }
            for (int i = 0; i < n; i++) { AddEp(openBorderSegs[i].A, i); AddEp(openBorderSegs[i].B, i); }
            // 1.13: the nearest end within 5 mm, not just one in the same 5 mm box: a chain broke wherever its joint lay on a box edge
            int Next(Vector3 p, Func<int, bool> free)
            {
                int best = -1;
                float bd = 0.005f * 0.005f;
                var (kx, ky, kz) = Key(p);
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                        for (int z = -1; z <= 1; z++)
                            if (ep.TryGetValue((kx + x, ky + y, kz + z), out var l))
                                foreach (var (q, i) in l)
                                    if ((q - p).sqrMagnitude < bd && free(i)) { bd = (q - p).sqrMagnitude; best = i; }
                return best;
            }
            var used = new bool[n];
            int chainId = 0;
            float chainDotMin = edgeMode ? -0.05f : 0.25f;
            for (int start = 0; start < n; start++)
            {
                if (used[start]) continue;
                chainId++;
                // Walk backward first to find a chain start (open end)
                int cur = start;
                Vector3 endPt = openBorderSegs[cur].A;
                var seen = new HashSet<int> { cur };
                while (true)
                {
                    int prev = Next(endPt, j => !used[j] && !seen.Contains(j) && Vector3.Dot(openBorderSegs[j].N, openBorderSegs[cur].N) > chainDotMin);
                    if (prev < 0) break;
                    seen.Add(prev);
                    BorderSeg ps = openBorderSegs[prev];
                    endPt = (ps.A - endPt).sqrMagnitude < (ps.B - endPt).sqrMagnitude ? ps.B : ps.A;
                    cur = prev;
                }
                // Walk forward assigning monotonic arc length U0..U1
                float u = 0f;
                Vector3 head = endPt;
                while (cur >= 0)
                {
                    used[cur] = true;
                    BorderSeg seg = openBorderSegs[cur];
                    if ((seg.B - head).sqrMagnitude < (seg.A - head).sqrMagnitude)
                    { Vector3 tmp = seg.A; seg.A = seg.B; seg.B = tmp; }
                    float len = (seg.B - seg.A).magnitude;
                    seg.U0 = u;
                    u += len;
                    seg.U1 = u;
                    seg.Chain = chainId;
                    openBorderSegs[cur] = seg;
                    head = seg.B;
                    cur = Next(head, j => !used[j] && Vector3.Dot(openBorderSegs[j].N, seg.N) > chainDotMin);
                }
            }
        }

        // 1.13: hull panels laid over one another (Mk3 adapters) have the border twice for a stretch, a centimetre apart, or with a gap where one
        // ends: the strip's panels began anew there and tore. The stretch beside a longer chain goes, ends up to 10 cm apart are joined. True if any.
        private bool JoinBorders()
        {
            var length = openBorderSegs.GroupBy(q => q.Chain).ToDictionary(g => g.Key, g => g.Max(q => q.U1));
            bool Twin(Vector3 p, BorderSeg own) => openBorderSegs.Exists(o =>
            {
                if (o.Chain == own.Chain || length[o.Chain] < length[own.Chain] || length[o.Chain] == length[own.Chain] && o.Chain > own.Chain ||
                    Vector3.Dot(o.Out, own.Out) < 0.7f || Vector3.Dot(o.N, own.N) < 0.7f) return false;
                Vector3 ab = o.B - o.A;
                float t = Vector3.Dot(p - o.A, ab) / Math.Max(ab.sqrMagnitude, 1e-12f);
                return t >= 0 && t <= 1 && (o.A + ab * t - p).sqrMagnitude < 0.03f * 0.03f;
            });
            bool any = false;
            if (length.Count > 1)
            {
                var kept = new List<BorderSeg>();
                foreach (BorderSeg sg in openBorderSegs)
                {
                    const int n = 8;
                    int first = 0, last = n;
                    while (first <= n && Twin(Vector3.Lerp(sg.A, sg.B, (float)first / n), sg)) first++;
                    while (last > first && Twin(Vector3.Lerp(sg.A, sg.B, (float)last / n), sg)) last--;
                    any |= first > 0 || last < n;
                    if (first >= last) continue;
                    BorderSeg k = sg;
                    k.A = Vector3.Lerp(sg.A, sg.B, (float)first / n);
                    k.B = Vector3.Lerp(sg.A, sg.B, (float)last / n);
                    kept.Add(k);
                }
                openBorderSegs = kept;
            }
            var ends = new List<(int i, bool b, Vector3 p)>();
            for (int i = 0; i < openBorderSegs.Count; i++) { ends.Add((i, false, openBorderSegs[i].A)); ends.Add((i, true, openBorderSegs[i].B)); }
            ends = ends.Where(e => !ends.Exists(o => o.i != e.i && (o.p - e.p).sqrMagnitude < 0.005f * 0.005f)).ToList();
            var pairs = new List<(float d2, int x, int y)>();
            for (int x = 0; x < ends.Count; x++)
                for (int y = x + 1; y < ends.Count; y++)
                {
                    BorderSeg a = openBorderSegs[ends[x].i], b = openBorderSegs[ends[y].i];
                    float d2 = (ends[x].p - ends[y].p).sqrMagnitude;
                    if (ends[x].i != ends[y].i && d2 < 0.1f * 0.1f && Vector3.Dot(a.N, b.N) > (d2 < 0.05f * 0.05f ? 0.25f : 0.9f)) pairs.Add((d2, x, y));
                }
            var done = new HashSet<int>();
            var gone = new HashSet<int>();
            foreach (var (d2, x, y) in pairs.OrderBy(q => q.d2))
            {
                if (done.Contains(x) || done.Contains(y) || gone.Contains(ends[x].i) || gone.Contains(ends[y].i)) continue;
                done.Add(x); done.Add(y);
                any = true;
                if (d2 > 0.05f * 0.05f)
                {
                    // off the cover on the same side as the border it goes on from, also across a step in it (windows of mk3CrewCabin)
                    BorderSeg sg = openBorderSegs[ends[x].i];
                    Vector3 on = Vector3.Cross(sg.N, ends[x].b ? sg.B - sg.A : sg.A - sg.B), off = Vector3.Cross(sg.N, ends[y].p - ends[x].p).normalized;
                    sg.Out = Vector3.Dot(on, sg.Out) < 0 ? -off : off;
                    sg.A = ends[x].p; sg.B = ends[y].p;
                    openBorderSegs.Add(sg);
                    continue;
                }
                foreach (var end in new[] { ends[x], ends[y] })
                {
                    var (i, b, _) = end;
                    BorderSeg sg = openBorderSegs[i];
                    // bits of a few mm at the end go: turned across the step between the two borders they cut wedges out of the tiles
                    while ((sg.B - sg.A).sqrMagnitude < 0.02f * 0.02f)
                    {
                        Vector3 far = b ? sg.A : sg.B;
                        int j = 0;
                        while (j < openBorderSegs.Count && (j == i || gone.Contains(j) || openBorderSegs[j].Chain != sg.Chain ||
                            (openBorderSegs[j].A - far).sqrMagnitude > 2.5e-5f && (openBorderSegs[j].B - far).sqrMagnitude > 2.5e-5f)) j++;
                        if (j == openBorderSegs.Count || j == ends[x].i || j == ends[y].i) break;
                        gone.Add(i);
                        i = j;
                        sg = openBorderSegs[i];
                        b = (sg.B - far).sqrMagnitude < (sg.A - far).sqrMagnitude;
                    }
                    if (b) sg.B = (ends[x].p + ends[y].p) / 2; else sg.A = (ends[x].p + ends[y].p) / 2;
                    Vector3 off = Vector3.Cross(sg.N, sg.B - sg.A).normalized;
                    if (off != Vector3.zero) sg.Out = Vector3.Dot(off, sg.Out) < 0 ? -off : off;
                    openBorderSegs[i] = sg;
                }
            }
            openBorderSegs = openBorderSegs.Where((_, i) => !gone.Contains(i)).ToList();
            return any;
        }

        // 1.13: the corners of the cover (a tank's end meets the wrap line) as mitres: the corner and the plane between its two borders. The strip's
        // faces are cut there: those lying across it took the panels of both borders, a jagged tear
        private List<(Vector3 p, Vector4 plane)> Mitres()
        {
            var res = new List<(Vector3, Vector4)>();
            if (edgeMode || wingReturn) return res;
            foreach (var chain in openBorderSegs.GroupBy(q => q.Chain))
            {
                var l = chain.OrderBy(q => q.U0).ToList();
                bool closed = l.Count > 2 && (l[0].A - l[l.Count - 1].B).sqrMagnitude < 1e-4f;
                for (int i = closed ? 0 : 1; i < l.Count; i++)
                {
                    BorderSeg a = l[(i + l.Count - 1) % l.Count], b = l[i];
                    Vector3 da = (a.B - a.A).normalized, db = (b.B - b.A).normalized;
                    if (Vector3.Dot(da, db) > 0.87f || Vector3.Dot(a.Out, db) > 0) continue; // the strip overlaps only inside a corner
                    // each border's direction over the strip's width: it may bend right behind the corner (mk2SpacePlaneAdapter)
                    for (int k = 2; k < l.Count && (closed || i - k >= 0) && (a.A - b.A).sqrMagnitude < carbonW * carbonW; k++) a = l[(i + l.Count - k) % l.Count];
                    BorderSeg c = b;
                    for (int k = 1; k < l.Count && (closed || i + k < l.Count) && (c.B - b.A).sqrMagnitude < carbonW * carbonW; k++) c = l[(i + k) % l.Count];
                    Vector3 across = (b.A - a.A).normalized + (c.B - b.A).normalized;
                    if (across.sqrMagnitude < 0.01f) continue;
                    across.Normalize();
                    res.Add((b.A, new Vector4(across.x, across.y, across.z, -Vector3.Dot(across, b.A))));
                }
            }
            return res;
        }

        // 1.12.3: the wrap line is per hull face, so on a curved hull (nose cones towards the tip) the border jumps a face column every
        // few rows: a sawtooth RCC edge with white wedges beside the tiles. Zigzag runs of each chain (turns that cancel out within
        // 35 cm) are pulled straight, inward only (onto the cover, never past its faces) and by at most 15 cm; real corners (wing
        // tips, footprint corners: turning that does not cancel) stay. Strip, tile cut and joint band then follow the smoothed line
        // (OutsideBorder). Arc length U is measured again.
        private void SmoothBorderStairs()
        {
            foreach (var chain in openBorderSegs.Select((sg, i) => (sg, i)).GroupBy(x => x.sg.Chain))
            {
                var idx = chain.OrderBy(x => x.sg.U0).Select(x => x.i).ToList();
                if (idx.Count < 4 || idx.Any(i => openBorderSegs[i].OntoSteep)) continue;
                int m = idx.Count;
                var P = new Vector3[m + 1];
                var O = new Vector3[m + 1];
                var N = new Vector3[m + 1];
                for (int j = 0; j < m; j++)
                {
                    BorderSeg sg = openBorderSegs[idx[j]];
                    P[j] = sg.A;
                    O[j] += sg.Out; O[j + 1] += sg.Out;
                    N[j] += sg.N; N[j + 1] += sg.N;
                }
                P[m] = openBorderSegs[idx[m - 1]].B;
                bool closed = (P[m] - P[0]).sqrMagnitude < 1e-6f;
                if (closed) { O[m] = O[0] = O[0] + O[m]; N[m] = N[0] = N[0] + N[m]; }
                for (int j = 0; j <= m; j++) { O[j] = O[j].normalized; N[j] = N[j].normalized; }
                // signed turn per vertex (about the hull normal) and arc length
                var turn = new float[m + 1];
                var arc = new float[m + 1];
                for (int j = 1; j <= m; j++) arc[j] = arc[j - 1] + (P[j] - P[j - 1]).magnitude;
                for (int j = 0; j <= m; j++)
                {
                    int a = j - 1, b = j + 1;
                    if (closed) { a = (a + m) % m; b %= m; }
                    if (a < 0 || b > m) continue;
                    Vector3 e1 = Vector3.ProjectOnPlane(P[j] - P[a], N[j]), e2 = Vector3.ProjectOnPlane(P[b] - P[j], N[j]);
                    if (e1.sqrMagnitude < 1e-10f || e2.sqrMagnitude < 1e-10f) continue;
                    turn[j] = Vector3.SignedAngle(e1, e2, N[j]);
                }
                // a stair corner has an opposite turn of similar size within 35 cm (the next corner of the step); turns between
                // them are pulled straight. A vertex on a cut plane (stack or height cut: the corner where the wrap line meets it) stays.
                var gate = new bool[m + 1];
                for (int j = 0; j <= m; j++)
                {
                    if (Math.Abs(turn[j]) < 12f) continue;
                    for (int k = 0; k <= m; k++)
                    {
                        float da = Math.Abs(arc[k] - arc[j]);
                        if (closed) da = Math.Min(da, arc[m] - da);
                        if (da > 0.35f || turn[k] * turn[j] >= 0 || Math.Abs(turn[k]) < 0.5f * Math.Abs(turn[j])) continue;
                        int lo = Math.Min(j, k), hi = Math.Max(j, k);
                        // Across the start of a closed chain, mark only the short arc. Marking the
                        // complementary arc rounded unrelated wingtips and every corner between them.
                        if (closed && arc[hi] - arc[lo] > arc[m] * 0.5f)
                        {
                            for (int q = hi - 1; q <= m; q++) gate[q] = true;
                            for (int q = 0; q <= lo + 1; q++) gate[q] = true;
                        }
                        else for (int q = Math.Max(0, lo - 1); q <= Math.Min(m, hi + 1); q++) gate[q] = true;
                    }
                }
                if (closed) gate[m] = gate[0] = gate[0] || gate[m];
                for (int j = 0; j <= m; j++)
                    if (gate[j] && cuts != null)
                        foreach (Vector4 cp in cuts)
                            if (Math.Abs(cp.x * P[j].x + cp.y * P[j].y + cp.z * P[j].z + cp.w) < 0.02f) gate[j] = false;
                var P0 = (Vector3[])P.Clone();
                for (int it = 0; it < 40; it++)
                    for (int j = 0; j <= m; j++)
                    {
                        if (!gate[j] || (!closed && (j == 0 || j == m)) || (closed && j == m)) continue;
                        int a = closed ? (j + m - 1) % m : j - 1, b = closed ? (j + 1) % m : j + 1;
                        Vector3 delta = ((P[a] + P[b]) * 0.5f - P[j]) * 0.5f;
                        float o = Vector3.Dot(delta, O[j]);
                        if (o > 0) delta -= O[j] * o;                                  // inward only
                        Vector3 moved = P[j] + delta - P0[j];
                        if (moved.sqrMagnitude > 0.15f * 0.15f) moved = moved.normalized * 0.15f;
                        P[j] = P0[j] + moved;
                    }
                if (closed) P[m] = P[0];
                float u = 0;
                for (int j = 0; j < m; j++)
                {
                    BorderSeg sg = openBorderSegs[idx[j]];
                    sg.Smoothed = gate[j] || gate[j + 1];
                    sg.A = P[j];
                    sg.B = P[j + 1];
                    Vector3 no = Vector3.Cross(sg.B - sg.A, sg.N);
                    if (no.sqrMagnitude > 1e-12f) sg.Out = Vector3.Dot(no, sg.Out) >= 0 ? no.normalized : -no.normalized; // still pointing off the cover
                    sg.U0 = u;
                    u += (P[j + 1] - P[j]).magnitude;
                    sg.U1 = u;
                    openBorderSegs[idx[j]] = sg;
                }
            }
        }

        // 1.12.3: how far p lies past the (smoothed) border on its open-air side; negative on the cover. Borders running on over
        // the steep band have no outside.
        // 1.12.4: also past another chain's border p lies abreast of within the strip width (not off its ends: concave corners stay):
        // a wrapped face island beyond a thin bare face, outside the next chain in but inside its own outer chain, took a 5 cm RCC
        // flap out onto the white hull (rocketNoseConeSize3)
        private float OutsideBorder(Vector3 p, Vector3 refN)
        {
            // 1.13: nor on a cockpit's strip, the mask line already ends it (another chain running past tore holes into the Mk3 frame)
            if (wingReturn || edgeMode || !QueryCarbonBorder(p, refN, out float dist, out _, out int sg, out Vector3 near) || openBorderSegs[sg].OntoSteep) return -1f;
            // 1.13: smoothing pulls a border in by up to 15 cm, farther off is another face (the cowling of the Mk1 intake over the RCC of
            // the hull behind it lost whole patches of tiles)
            float o = openBorderSegs[sg].Smoothed && dist < 0.16f ? Vector3.Dot(p - near, openBorderSegs[sg].Out) : -1f;
            int gx = Mathf.FloorToInt(p.x / carbonGridCell), gy = Mathf.FloorToInt(p.y / carbonGridCell), gz = Mathf.FloorToInt(p.z / carbonGridCell);
            if (!carbonSegGrid.TryGetValue(HashKey(gx, gy, gz), out List<int> cell)) return o;
            float minDot = edgeMode ? -0.15f : 0.15f;
            foreach (int i in cell)
            {
                BorderSeg b = openBorderSegs[i];
                // 1.13: a smaller piece's border (4 cm chamfer ring of an end cap) does not cut the strip of the cover beside it
                if (b.Chain == openBorderSegs[sg].Chain || b.OntoSteep || b.Cover < openBorderSegs[sg].Cover || refN.sqrMagnitude > 0.25f && Vector3.Dot(b.N, refN) < minDot) continue;
                Vector3 ab = b.B - b.A;
                float ab2 = ab.sqrMagnitude, t = ab2 > 1e-12f ? Vector3.Dot(p - b.A, ab) / ab2 : -1f;
                if (t <= 0.02f || t >= 0.98f) continue;
                Vector3 d = p - (b.A + ab * t);
                if (d.sqrMagnitude < carbonW * carbonW) o = Math.Max(o, Vector3.Dot(d, b.Out));
            }
            return o;
        }

        // longest (1.13): of the borders within the strip's width the longest one, not the nearest: a bar between two borders (Mk3, below
        // the white insert) gets one row of panels right across instead of two half ones torn along its middle.
        private bool QueryCarbonBorder(Vector3 p, Vector3 refN, out float dist, out float uAlong, out int segIdx, out Vector3 nearPt, bool longest = false)
        {
            float bestLen = 0;
            dist = float.MaxValue;
            uAlong = 0f;
            segIdx = -1;
            nearPt = p;
            if (carbonSegGrid == null || openBorderSegs.Count == 0) return false;
            int gx = Mathf.FloorToInt(p.x / carbonGridCell), gy = Mathf.FloorToInt(p.y / carbonGridCell), gz = Mathf.FloorToInt(p.z / carbonGridCell);
            if (!carbonSegGrid.TryGetValue(HashKey(gx, gy, gz), out List<int> cell)) return false;
            float bestD2 = float.MaxValue;
            bool checkN = refN.sqrMagnitude > 0.25f;
            float minDot = edgeMode ? -0.15f : 0.15f;
            for (int ci = 0; ci < cell.Count; ci++)
            {
                int idx = cell[ci];
                BorderSeg seg = openBorderSegs[idx];
                if (checkN && Vector3.Dot(seg.N, refN) < minDot) continue;
                Vector3 ab = seg.B - seg.A;
                float ab2 = ab.sqrMagnitude;
                float tRaw = ab2 > 1e-12f ? Vector3.Dot(p - seg.A, ab) / ab2 : 0f, t = Mathf.Clamp01(tRaw);
                Vector3 q = seg.A + ab * t;
                float d2 = (p - q).sqrMagnitude;
                if (longest)
                {
                    float len = chainEnd[seg.Chain];
                    if (d2 > carbonW * carbonW || len < bestLen - 1e-3f) continue;
                    if (len > bestLen + 1e-3f) { bestLen = len; bestD2 = float.MaxValue; }
                }
                if (d2 < bestD2)
                {
                    bestD2 = d2;
                    segIdx = idx;
                    nearPt = q;
                    uAlong = Mathf.Lerp(seg.U0, seg.U1, t);
                    // 1.12.4 edge mode: past a chain's first/last end U runs on; clamped, the whole corner wedge took one U, right on a
                    // panel seam (whole panels per chain), and showed the dark seam line smeared as blotches on the Mk3 strip corners
                    if (chainEnd != null && (tRaw < 0f && seg.U0 <= 1e-4f || tRaw > 1f && chainEnd.TryGetValue(seg.Chain, out float ce) && seg.U1 >= ce - 1e-4f))
                        uAlong = seg.U0 + (seg.U1 - seg.U0) * tRaw;
                }
            }
            if (segIdx < 0) return false;
            dist = Mathf.Sqrt(bestD2);
            return true;
        }

        // 1.13 edge mode: does the edge of the longest border's strip near mid run between the points (ds: how far each lies beyond it)? Faces
        // are cut there: where two strips meet, that one runs on clean and the other ends on it (Mk3, corners of the white insert).
        private bool LongestStrip(Vector3 mid, Vector3 refN, Vector3[] pts, out float[] ds)
        {
            ds = null;
            var at = HashKey(Mathf.FloorToInt(mid.x / carbonGridCell), Mathf.FloorToInt(mid.y / carbonGridCell), Mathf.FloorToInt(mid.z / carbonGridCell));
            if (!carbonSegGrid.TryGetValue(at, out List<int> cell)) return false;
            int chain = -1;
            bool two = false;
            foreach (int i in cell)
            {
                BorderSeg g = openBorderSegs[i];
                if (g.Chain == chain || Vector3.Dot(g.N, refN) < -0.15f) continue;
                two |= chain >= 0;
                if (chain < 0 || chainEnd[g.Chain] > chainEnd[chain]) chain = g.Chain;
            }
            if (!two) return false;
            ds = new float[pts.Length];
            float lo = float.MaxValue, hi = float.MinValue;
            for (int k = 0; k < pts.Length; k++)
            {
                float d2 = float.MaxValue;
                foreach (int i in cell)
                {
                    BorderSeg g = openBorderSegs[i];
                    if (g.Chain != chain || Vector3.Dot(g.N, refN) < -0.15f) continue;
                    Vector3 ab = g.B - g.A;
                    float t = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector3.Dot(pts[k] - g.A, ab) / ab.sqrMagnitude) : 0f;
                    d2 = Math.Min(d2, (pts[k] - g.A - ab * t).sqrMagnitude);
                }
                ds[k] = Mathf.Sqrt(d2) - carbonW;
                lo = Math.Min(lo, ds[k]);
                hi = Math.Max(hi, ds[k]);
            }
            return lo < -1e-3f && hi > 1e-3f;
        }

        // 1.12.1 perf: a hull triangle touching no border grid cell (cells reach carbonW + 1.2 tiles past every segment) gets neither
        // carbon nor joint band, so it skips SkinPolygons and the subdivision. Huge triangles (> 4096 cells) are not tested.
        private bool NearCarbon(Vector3 a, Vector3 b, Vector3 c)
        {
            if (carbonSegGrid == null || openBorderSegs == null || openBorderSegs.Count == 0) return false;
            Vector3 lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c));
            int x0 = Mathf.FloorToInt(lo.x / carbonGridCell), x1 = Mathf.FloorToInt(hi.x / carbonGridCell);
            int y0 = Mathf.FloorToInt(lo.y / carbonGridCell), y1 = Mathf.FloorToInt(hi.y / carbonGridCell);
            int z0 = Mathf.FloorToInt(lo.z / carbonGridCell), z1 = Mathf.FloorToInt(hi.z / carbonGridCell);
            if ((long)(x1 - x0 + 1) * (y1 - y0 + 1) * (z1 - z0 + 1) > 4096) return true;
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    for (int z = z0; z <= z1; z++)
                        if (carbonSegGrid.ContainsKey(HashKey(x, y, z))) return true;
            return false;
        }

        private bool InCarbonBorder(Vector3 p, int triIdx, Vector3 fn, float tol = 0f)
        {
            if (carbonSteepTris != null && triIdx >= 0 && carbonSteepTris.Contains(triIdx)) return !BevelOff(triIdx, p);
            if (OffStrip(triIdx, fn)) return false;
            return QueryCarbonBorder(p, fn, out float d, out _, out _, out _) && d < carbonW - tol;
        }

        // 1.13: a wing's strip lies on the decks and the RCC bevels only, its other edges keep their tiles right up to it
        private bool OffStrip(int tri, Vector3 fn) => wingReturn && tri >= 0 && Mathf.Abs(Vector3.Dot(fn, decalN)) < Mathf.Cos(24f * Mathf.Deg2Rad);

        // 1.13: the hidden stretch of a bevel that has RCC on the rest gets strip tiles, it stayed black
        private bool BevelOff(int tri, Vector3 p)
        {
            if (!bevelCuts.TryGetValue(tri, out var c)) return false;
            bool hidden = c.hidden;
            foreach (Vector4 pl in c.at) if (PlaneDistance(pl, p) > 0) hidden = !hidden;
            return hidden;
        }

        // Clips tiles cleanly along the inner carbon border contour (dist == carbonW + Gap/2), hiding ugly cut tiles at edges.
        private bool CarbonBorderHalves(Tile t)
        {
            if (!carbonBorderActive || carbonSegGrid == null || openBorderSegs.Count == 0) return false;
            int gx = Mathf.FloorToInt(t.C.x / carbonGridCell), gy = Mathf.FloorToInt(t.C.y / carbonGridCell), gz = Mathf.FloorToInt(t.C.z / carbonGridCell);
            if (!carbonSegGrid.TryGetValue(HashKey(gx, gy, gz), out List<int> cell)) return false;
            float reach = carbonW + 1.15f * s + S.Thickness;
            float reach2 = reach * reach;
            float minDist2 = float.MaxValue;
            var cand = new List<(float d2, Vector3 outDir, Vector3 nearPt, BorderSeg seg)>();
            float minTileDot = edgeMode ? -0.10f : 0.25f;
            for (int ci = 0; ci < cell.Count; ci++)
            {
                BorderSeg seg = openBorderSegs[cell[ci]];
                if (Vector3.Dot(seg.N, t.N) < minTileDot) continue;
                Vector3 ab = seg.B - seg.A;
                float ab2 = ab.sqrMagnitude;
                float u = ab2 > 1e-12f ? Mathf.Clamp01(Vector3.Dot(t.C - seg.A, ab) / ab2) : 0f;
                Vector3 q = seg.A + ab * u;
                Vector3 toQ = q - t.C;
                float d2 = toQ.sqrMagnitude;
                if (d2 < minDist2) minDist2 = d2;
                if (d2 > reach2) continue;
                // 1.12.1: measured in the tile's own plane, so a tile beyond a crease from the border face (Mk2 chine facet) is cut
                // straight along the strip too instead of keeping its hex points in the band (sawtooth, "hex bleed-through")
                Vector3 outT = seg.Out - t.N * Vector3.Dot(seg.Out, t.N);
                if (outT.sqrMagnitude < 0.05f) continue; // border runs across the tile's face
                outT.Normalize();
                Vector3 tq = toQ - t.N * Vector3.Dot(toQ, t.N);
                float tq2 = tq.sqrMagnitude;
                float along = Vector3.Dot(tq, outT);
                // Only clip tiles directly inward of this border segment, not tiles sitting sideways past its end;
                // in edgeMode at convex mask corners (e.g. Mk3 nose white-insert corners), also clip along the radial
                // tangent plane toward the corner vertex so tile corners never poke through the curved RCC strip!
                if (d2 < 1e-6f || (along > 0f && along * along > 0.49f * tq2))
                    cand.Add((d2, outT, t.C + outT * along, seg));
                else if (edgeMode && tq2 > 1e-8f && (u <= 1e-3f || u >= 1f - 1e-3f) && along > 0f)
                {
                    Vector3 radDir = tq / Mathf.Sqrt(tq2);
                    cand.Add((d2, radDir, q, seg));
                }
            }
            float killDist = edgeMode ? carbonW - 0.05f * s : carbonW - 0.55f * s;
            if (killDist > 0f && minDist2 < killDist * killDist) return true;
            if (!edgeMode && OutsideBorder(t.C, t.N) > 0.005f) return true; // 1.12.3: past the smoothed border (a cut-off stair step)
            if (cand.Count == 0) return false;
            cand.Sort((x, y) => x.d2.CompareTo(y.d2));
            bool gone = false;
            var taken = new List<Vector3>();
            var lines = new List<(Vector3 o, float c, Vector3 q)>();
            float cutDist = carbonW + S.Gap * 0.5f + (edgeMode ? 0.004f : 0f);
            foreach (var (_, outDir, q, seg) in cand)
            {
                if (taken.Exists(o => Vector3.Dot(o, outDir) > 0.965f)) continue;
                // 1.13: the strip ends cutDist from the border line in space; a border h off the tile's plane (on the far side of a chine)
                // reaches less far into it. Cut the full width, the Mk2 fuselages kept a dark line beside the chine.
                float h = edgeMode ? 0f : Vector3.Dot(seg.A - t.C, t.N), dist = Mathf.Sqrt(Math.Max(0f, cutDist * cutDist - h * h));
                if (dist <= 0f) continue;
                // 1.13: round an outer corner of the strip the first cut already clears it; the others only tore black wedges into the tiles there
                if (edgeMode && taken.Count > 0 && !Reaches(t, seg, cutDist - 0.004f)) continue;
                taken.Add(outDir);
                float c = Vector3.Dot(outDir, q) - dist;
                // 1.13: where the strip bends away from the tile (kink of the wrap line on the Mk3 adapters) the two cuts took off more than the
                // strip hides, a dark triangle: one cut between them instead, far enough out to end under the strip
                int bend = edgeMode || wingReturn ? -1 : lines.FindIndex(l => Vector3.Dot(l.o, outDir) > 0 && Vector3.Dot((seg.A + seg.B) / 2 - l.q, l.o) > 0.005f);
                if (bend < 0) { lines.Add((outDir, c, q)); continue; }
                float m = (lines[bend].o + outDir).magnitude;
                lines[bend] = ((lines[bend].o + outDir) / m, (lines[bend].c + c) / m + s * (lines[bend].o - outDir).magnitude / 2, lines[bend].q);
            }
            float endReach = carbonW + 1.2f * s;
            Vector2[] whole = edgeMode || !wingReturn && !bandEnds.Exists(e => (e - t.C).sqrMagnitude < endReach * endReach) ? null : ClipCell(t.Halves, 0, out _);
            foreach (var (o, c, _) in lines) gone |= PlaneHalf(t, new Vector4(o.x, o.y, o.z, -(whole != null ? PastStrip(t, whole, o, c) : c)));
            return gone;
        }

        // 1.13: the line runs straight on past the end of its piece of border, the strip does not (a step in the outline near a wing's tip, its round end
        // beside an attached part): the cut goes out until it bares nothing (black triangles). What still reaches into the strip is trimmed when the tile is placed (Drop).
        private float PastStrip(Tile t, Vector2[] cell, Vector3 o, float c)
        {
            var n = new Vector2(Vector3.Dot(o, t.U), Vector3.Dot(o, t.V));
            if (n.sqrMagnitude < 0.25f) return c;
            n.Normalize();
            var along = new Vector2(-n.y, n.x);
            float h = c - Vector3.Dot(o, t.C), far = cell.Max(q => Vector2.Dot(q, n)), lo = cell.Min(q => Vector2.Dot(q, along)), hi = cell.Max(q => Vector2.Dot(q, along));
            bool Bared(Vector2 q)
            {
                Vector3 p = To3(t, q);
                return InOutline(cell, q) && !InCarbonBorder(p, -1, t.N) && surface.Raycast(p + t.N * dropHeight, -t.N, 2 * dropHeight, 0.17f, out SurfaceHit x, false) &&
                       InWrap(x) && !InCarbonBorder(x.P, x.Triangle, x.FaceN);
            }
            for (float at = h; at < far; at += 0.05f * s)
            {
                bool bared = false;
                for (int i = 0; i <= 12 && !bared; i++) bared = Bared(n * (at + 0.04f * s) + along * Mathf.Lerp(lo, hi, i / 12f));
                if (!bared) return at + Vector3.Dot(o, t.C);
            }
            return far + 0.01f + Vector3.Dot(o, t.C);
        }

        // whether the cell, as cut so far, comes closer than d to the border segment (sampled along its outline)
        private bool Reaches(Tile t, BorderSeg seg, float d)
        {
            Vector2[] o = ClipCell(t.Halves, 0, out _);
            if (o == null) return false;
            Vector3 ab = seg.B - seg.A;
            for (int k = 0; k < o.Length; k++)
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = To3(t, Vector2.Lerp(o[k], o[(k + 1) % o.Length], i / 8f));
                    float u = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector3.Dot(p - seg.A, ab) / ab.sqrMagnitude) : 0f;
                    if ((p - seg.A - ab * u).sqrMagnitude < d * d) return true;
                }
            return false;
        }

        private void EmitCarbonBorder(Dictionary<int, Acc> accs, List<int> order, TileResult result)
        {
            if (!carbonBorderActive) return;
            var keep = new List<(Vector3 a, Vector3 b, Vector3 c, int owner, bool steep)>();
            var ids = new List<int>();
            var vp = new List<Vector3>();
            var vn = new List<Vector3>();
            var welded = new Dictionary<(int, int, int), int>();
            int Weld(Vector3 p, Vector3 normal)
            {
                var key = (Mathf.RoundToInt(p.x * 5000f), Mathf.RoundToInt(p.y * 5000f), Mathf.RoundToInt(p.z * 5000f));
                if (!welded.TryGetValue(key, out int id)) { welded[key] = id = vp.Count; vp.Add(p); vn.Add(Vector3.zero); }
                vn[id] += normal;
                return id;
            }
            // 1.12.1 perf: the subdivision shares corners between sub-triangles; border distances are looked up once per corner
            // (per hull triangle, whose face normal steers the query; the joint band reuses them)
            var qCache = new Dictionary<(int, int, int, int), float>();
            int qTri = -1;
            float RawDist(Vector3 p, Vector3 n)
            {
                var key = (Mathf.RoundToInt(p.x * 1e4f), Mathf.RoundToInt(p.y * 1e4f), Mathf.RoundToInt(p.z * 1e4f), qTri);
                if (!qCache.TryGetValue(key, out float d)) qCache[key] = d = QueryCarbonBorder(p, n, out float r, out _, out _, out _) ? r : 1e3f;
                return d;
            }
            var oCache = new Dictionary<(int, int, int, int), float>();
            float OutDist(Vector3 p, Vector3 n)
            {
                var key = (Mathf.RoundToInt(p.x * 1e4f), Mathf.RoundToInt(p.y * 1e4f), Mathf.RoundToInt(p.z * 1e4f), qTri);
                if (!oCache.TryGetValue(key, out float d)) oCache[key] = d = OutsideBorder(p, n);
                return d;
            }
            var mitres = Mitres();
            bool AcrossMitre(Vector3[] q, out float[] ds)
            {
                foreach (var (at, plane) in mitres)
                {
                    if (((q[0] + q[1] + q[2]) / 3 - at).sqrMagnitude > 6.25f * carbonW * carbonW) continue;
                    ds = q.Select(x => { float d = PlaneDistance(plane, x); return Math.Abs(d) < 5e-4f ? 0 : d; }).ToArray();
                    if (ds.Min() < 0 && ds.Max() > 0) return true;
                }
                ds = null;
                return false;
            }
            // 1.13: a face counts at a corner by its angle there, not by the size of the piece it was cut into (pre-made cockpit strips: as baked)
            Vector3 CornerN(Vector3 p, Vector3 q, Vector3 r, Vector3 n) => edgeMode ? n : n * (Vector3.Angle(q - p, r - p) / n.magnitude);
            float bevelW = carbonW * 0.38f;
            void Put(Vector3 a, Vector3 b, Vector3 c, int owner, Vector3 fn, bool split, int row = 0)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-14f) return;
                // 1.13: rows of corners along the rounded outer lip (its foot and a third of the way): it was sampled wherever the subdivision
                // happened to have corners, the highlights ran in zigzags
                for (; row < 2 && !edgeMode && !wingReturn; row++)
                {
                    float at = row == 0 ? bevelW : 0.3f * bevelW;
                    float ra = RawDist(a, fn) - at, rb = RawDist(b, fn) - at, rc = RawDist(c, fn) - at;
                    if (Math.Min(ra, Math.Min(rb, rc)) > -0.002f || Math.Max(ra, Math.Max(rb, rc)) < 0.002f || Math.Max(ra, Math.Max(rb, rc)) > 1f) continue;
                    foreach (var poly in Halves(new[] { a, b, c }, new[] { ra, rb, rc }))
                        for (int j = 1; j + 1 < poly.Count; j++) Put(poly[0], poly[j], poly[j + 1], owner, fn, split, row + 1);
                    return;
                }
                float[] ds = null;
                if (split && LongestStrip((a + b + c) / 3, fn, new[] { a, b, c }, out ds) || mitres.Count > 0 && AcrossMitre(new[] { a, b, c }, out ds))
                {
                    foreach (var poly in Halves(new[] { a, b, c }, ds))
                        for (int j = 1; j + 1 < poly.Count; j++) Put(poly[0], poly[j], poly[j + 1], owner, fn, false, 2);
                    return;
                }
                keep.Add((a, b, c, owner, false));
                ids.Add(Weld(a, CornerN(a, b, c, n))); ids.Add(Weld(b, CornerN(b, c, a, n))); ids.Add(Weld(c, CornerN(c, a, b, n)));
            }
            // a triangle cut in two along ds = 0
            IEnumerable<List<Vector3>> Halves(Vector3[] pts, float[] ds)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    var poly = new List<Vector3>(4);
                    for (int e = 0; e < 3; e++)
                    {
                        int e1 = (e + 1) % 3;
                        if (ds[e] * side >= 0) poly.Add(pts[e]);
                        if (ds[e] * ds[e1] < 0) poly.Add(Vector3.Lerp(pts[e], pts[e1], ds[e] / (ds[e] - ds[e1])));
                    }
                    yield return poly;
                }
            }
            void EmitClipped(Vector3 p0, Vector3 p1, Vector3 p2, int owner, Vector3 fn, bool steep, int depth = 0)
            {
                Vector3 an = Vector3.Cross(p1 - p0, p2 - p0);
                if (an.sqrMagnitude < 1e-14f) return;
                if (steep)
                {
                    keep.Add((p0, p1, p2, owner, true));
                    ids.Add(Weld(p0, CornerN(p0, p1, p2, an))); ids.Add(Weld(p1, CornerN(p1, p2, p0, an))); ids.Add(Weld(p2, CornerN(p2, p0, p1, an)));
                    return;
                }
                // Subdivide large triangles; refine down to 7.5 cm on straddling contours (lean vertex budget, safely < 65k!)
                float maxE2 = Math.Max((p1 - p0).sqrMagnitude, Math.Max((p2 - p1).sqrMagnitude, (p0 - p2).sqrMagnitude));
                float r0 = RawDist(p0, fn), r1 = RawDist(p1, fn), r2 = RawDist(p2, fn);
                // 1.12.3: and not past the smoothed border (OutsideBorder): the strip's outer edge follows it, not the face staircase
                float d0 = r0 >= 1e3f ? 1f : Math.Max(r0 - carbonW, OutDist(p0, fn)), d1 = r1 >= 1e3f ? 1f : Math.Max(r1 - carbonW, OutDist(p1, fn)),
                      d2 = r2 >= 1e3f ? 1f : Math.Max(r2 - carbonW, OutDist(p2, fn));
                bool straddles = (d0 <= 0.02f || d1 <= 0.02f || d2 <= 0.02f) && (d0 > -0.02f || d1 > -0.02f || d2 > -0.02f);
                // 1.12.2 edge mode: refine along the rounded rim lip AND across the whole curved cockpit strip (<= 0.08 m)
                // so doubly-curved nose triangles never chord-sag below adjacent flat tiles or smear corner UVs
                bool rimLip = edgeMode && Math.Min(r0, Math.Min(r1, r2)) < 0.38f * carbonW;
                float maxEdge = straddles ? 0.075f : rimLip ? CockpitEdgeBuilder.RimEdge : edgeMode ? 0.085f : 0.28f;
                Vector3 m01 = (p0 + p1) * 0.5f, m12 = (p1 + p2) * 0.5f, m20 = (p2 + p0) * 0.5f;
                // 1.13: a short border on a face metres long (Mk2 side wall between a wing and a scoop) got half its width: finer where the contour
                // is not straight
                bool Bent(Vector3 m, float mean) { float r = RawDist(m, fn); return Math.Abs((r >= 1e3f ? 1f : Math.Max(r - carbonW, OutDist(m, fn))) - mean) > 0.004f; }
                if (maxE2 > maxEdge * maxEdge && (d0 < maxEdge || d1 < maxEdge || d2 < maxEdge || maxE2 > 0.28f * 0.28f && NearCarbon(p0, p1, p2)) &&
                    (depth < (wingReturn ? 8 : 5) || depth < 8 && !edgeMode && (Bent(m01, (d0 + d1) / 2) || Bent(m12, (d1 + d2) / 2) || Bent(m20, (d2 + d0) / 2))))
                {
                    EmitClipped(p0, m01, m20, owner, fn, false, depth + 1);
                    EmitClipped(m01, p1, m12, owner, fn, false, depth + 1);
                    EmitClipped(m20, m12, p2, owner, fn, false, depth + 1);
                    EmitClipped(m01, m12, m20, owner, fn, false, depth + 1);
                    return;
                }
                if (d0 > 1e-4f && d1 > 1e-4f && d2 > 1e-4f) return;
                if (d0 <= 1e-4f && d1 <= 1e-4f && d2 <= 1e-4f)
                {
                    Put(p0, p1, p2, owner, fn, edgeMode);
                    return;
                }
                // Clip triangle against d <= 0
                Vector3[] pts = { p0, p1, p2 };
                float[] ds = { d0, d1, d2 };
                var poly = new List<Vector3>(4);
                for (int e = 0; e < 3; e++)
                {
                    int e1 = (e + 1) % 3;
                    if (ds[e] <= 0f) poly.Add(pts[e]);
                    if ((ds[e] < 0f) != (ds[e1] < 0f))
                        poly.Add(Vector3.Lerp(pts[e], pts[e1], ds[e] / (ds[e] - ds[e1])));
                }
                for (int j = 1; j + 1 < poly.Count; j++)
                    Put(poly[0], poly[j], poly[j + 1], owner, fn, edgeMode);
            }

            var bandPieces = new List<(int k, int owner, Vector3 fn, List<Vector3> piece)>(); // kept flat pieces, for the joint band
            for (int k = 0; k < wrapIn.Length; k++)
            {
                bool steep = carbonSteepTris != null && carbonSteepTris.Contains(k);
                if ((!wrapIn[k] && !steep && !wingReturn) || !surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 fn, out int owner) || Obstacle(owner)) continue;
                if (wingReturn && !steep && (knife.Contains(k) || OffStrip(k, fn))) continue;
                if (!steep && !NearCarbon(a, b, c)) continue;
                qTri = k;
                bevelCuts.TryGetValue(k, out var bevel);
                foreach (var piece in SkinPolygons(a, b, c, bevel.at))
                {
                    Vector3 mid = Vector3.zero;
                    foreach (Vector3 p in piece) mid += p;
                    mid /= piece.Count;
                    if (BevelOff(k, mid)) continue;
                    if (OutsideCuts(mid) || InKeepOut(mid) || (steep || bevel.at == null) && UnderObstacle(piece, mid, fn) || (S.LimitedTank && !Inside(mid, 0)) || (edgeMode && !InMaskExact(mid))) continue; // edge mode: the distance is two-sided
                    if (!steep && wrapIn[k]) bandPieces.Add((k, owner, fn, piece));
                    for (int j = 1; j + 1 < piece.Count; j++)
                        EmitClipped(piece[0], piece[j], piece[j + 1], owner, fn, steep);
                }
            }
            if (keep.Count == 0) return;

            var edgeUse = new Dictionary<(int, int), int>();
            void CountEdges()
            {
                edgeUse.Clear();
                for (int i = 0; i < ids.Count; i += 3)
                    for (int e = 0; e < 3; e++)
                    {
                        int p = ids[i + e], q = ids[i + (e + 1) % 3];
                        var key = p < q ? (p, q) : (q, p);
                        edgeUse[key] = (edgeUse.TryGetValue(key, out int u0) ? u0 : 0) + 1;
                    }
            }
            CountEdges();
            WeldBand(keep, ids, vp, vn, edgeUse, CountEdges, CornerN);
            CountEdges();

            // Slight proud lip (1.2 mm for Space Shuttle RCC, 0.6 mm for Hex Carbon) frames the tiles with crisp catch-light;
            // on non-steep outer open-air edges (curved hulls/nosecones/fuselages), round the outer 38 % smoothly down into the hull
            // (quarter-ellipse aerodynamic fairing) instead of ending in a blocky vertical step.
            float fullLift = S.SurfaceOffset + S.Thickness + RccProud;
            float rimLift = S.SurfaceOffset + 0.0025f;
            var hasSteepV = new bool[vp.Count];
            for (int i = 0; i < keep.Count; i++)
                if (keep[i].steep) { hasSteepV[ids[3 * i]] = true; hasSteepV[ids[3 * i + 1]] = true; hasSteepV[ids[3 * i + 2]] = true; }
            var top = new Vector3[vp.Count];
            for (int i = 0; i < vp.Count; i++)
            {
                vn[i] = vn[i].sqrMagnitude > 1e-20f ? vn[i].normalized : decalN;
                // 1.13: the hull's own bend, whatever triangles the strip got (faces up to 37 deg apart blend, a sharp edge stays one)
                if (!edgeMode && !hasSteepV[i]) vn[i] = surface.SmoothAt(vp[i], vn[i], 0.15f, 0.8f);
                Vector3 nLift = vn[i];
                // 1.12.3: on a strip-to-steep-band junction both sides (the strip is subdivided there, the band is not) lift along one
                // bisector, so the two tops meet without a step
                if (QueryCarbonBorder(vp[i], Vector3.zero, out float jd, out _, out int js, out _) && jd < 0.0008f && openBorderSegs[js].OntoSteep)
                    nLift = (openBorderSegs[js].N + openBorderSegs[js].SteepN).normalized;
                if (cuts != null)
                {
                    foreach (Vector4 cp in cuts)
                    {
                        var cn = new Vector3(cp.x, cp.y, cp.z);
                        if (Mathf.Abs(Vector3.Dot(cn, vp[i]) + cp.w) < 0.005f)
                        {
                            Vector3 proj = nLift - cn * Vector3.Dot(nLift, cn);
                            if (proj.sqrMagnitude > 1e-6f) nLift = proj.normalized;
                        }
                    }
                }
                float vLift = fullLift;
                if (!hasSteepV[i] && QueryCarbonBorder(vp[i], vn[i], out float bd, out _, out int bs, out Vector3 nearest) && bd < bevelW && !openBorderSegs[bs].OntoSteep)
                {
                    float t = Mathf.Clamp01(bd / Math.Max(bevelW, 1e-4f));
                    float arch = Mathf.Sqrt(Mathf.Clamp01(1f - (1f - t) * (1f - t))); // quarter-ellipse rounded lip
                    vLift = Mathf.Lerp(rimLift, fullLift, arch);
                    // The welded normals describe the bare hull. Follow the ellipse's gradient on
                    // the lip too, with a radial direction where the closest point is a corner.
                    Vector3 outward = Vector3.ProjectOnPlane(bd > 0.0001f ? nearest - vp[i] : openBorderSegs[bs].Out, vn[i]);
                    if (outward.sqrMagnitude > 1e-10f)
                        vn[i] = (vn[i] * (bevelW * Math.Max(arch, 0.04f)) +
                            outward.normalized * ((fullLift - rimLift) * (1 - t))).normalized;
                }
                top[i] = vp[i] + nLift * vLift;
            }

            float uRepeat = S.Shape == TileShape.Hex ? 1.20f : 1.60f;
            float Rep(int seg) => chainRepeat != null && seg >= 0 && chainRepeat.TryGetValue(openBorderSegs[seg].Chain, out float r) ? r : uRepeat;
            float cosBin = Mathf.Cos(S.BinAngleDeg * Mathf.Deg2Rad);
            int maxBins = Math.Max(1, S.MaxBins);

            // 1.12.1 perf: sub-triangles of one hull face share corners and face normal: one border query per corner and normal
            var uvq = new Dictionary<(int, int, int, int), (float d, float u, int s)>();
            (float d, float u, int s) UvQuery(int vid, Vector3 p, Vector3 refN)
            {
                var key = (vid, Mathf.RoundToInt(refN.x * 100f), Mathf.RoundToInt(refN.y * 100f), Mathf.RoundToInt(refN.z * 100f));
                if (!uvq.TryGetValue(key, out var r))
                {
                    if (!edgeMode || !QueryCarbonBorder(p, refN, out r.d, out r.u, out r.s, out _, true)) QueryCarbonBorder(p, refN, out r.d, out r.u, out r.s, out _);
                    if (frontU && QueryCarbonBorder(p, decalN, out _, out float fu, out int fs, out _)) { r.u = fu; r.s = fs; } // U from the decal-side chain
                    uvq[key] = r;
                }
                return r;
            }
            Vector2 CarbonUv(Vector3 p, Vector3 fn, bool steep, int fallbackSeg, float knownDist = -1f)
            {
                if (openBorderSegs.Count == 0) return new Vector2(0.5f, 0.1f);
                if (fallbackSeg >= 0 && fallbackSeg < openBorderSegs.Count)
                {
                    BorderSeg sg = openBorderSegs[fallbackSeg];
                    Vector3 ab = sg.B - sg.A;
                    float len = ab.magnitude;
                    Vector3 dir = len > 1e-6f ? ab / len : Vector3.right;
                    float uAlong = sg.U0 + Vector3.Dot(p - sg.A, dir);
                    float d = knownDist >= 0f ? knownDist : (p - (sg.A + dir * Mathf.Clamp(Vector3.Dot(p - sg.A, dir), 0f, len))).magnitude;
                    float vv = steep ? Mathf.Clamp(0.02f + (d / carbonW) * 0.72f, 0.01f, 0.78f) : Mathf.Clamp(d / carbonW, 0.02f, 0.995f);
                    return new Vector2(uAlong / Rep(fallbackSeg), vv);
                }
                if (QueryCarbonBorder(p, steep ? Vector3.zero : fn, out float dist, out float uA, out int qs, out _))
                {
                    float d = knownDist >= 0f ? knownDist : dist;
                    float vv = steep ? Mathf.Clamp(0.02f + (d / carbonW) * 0.72f, 0.01f, 0.78f) : Mathf.Clamp(d / carbonW, 0.02f, 0.995f);
                    return new Vector2(uA / Rep(qs), vv);
                }
                return new Vector2(0.5f, steep ? 0.04f : 0.5f);
            }

            // 1.13 perf: triangles side by side share their corners (a corner on a change of U gets one vertex per U)
            var shared = new Dictionary<(Acc, int, int, int), int>();
            int Corner(Acc acc, int id, Vector2 uv)
            {
                var key = (acc, id, Mathf.RoundToInt(uv.x * 4096), Mathf.RoundToInt(uv.y * 4096));
                if (!shared.TryGetValue(key, out int v)) shared[key] = v = Add(acc, top[id], vn[id], uv);
                return v;
            }
            for (int i = 0; i < keep.Count; i++)
            {
                var (a, b, c, o, steep) = keep[i];
                Vector3 fn = Vector3.Cross(b - a, c - a);
                float area = 0.5f * fn.magnitude;
                if (area < 1e-10f) continue;
                fn.Normalize();
                if (!accs.TryGetValue(o, out Acc acc)) { accs[o] = acc = new Acc(); order.Add(o); }
                int bin = -1;
                float bestDot = -2f;
                for (int j = 0; j < acc.CarbonBinSum.Count; j++)
                {
                    float d = Vector3.Dot(acc.CarbonBinSum[j].normalized, fn);
                    if (d > bestDot) { bestDot = d; bin = j; }
                }
                if (bin < 0 || (bestDot < cosBin && area > 1e-5f && acc.CarbonBinSum.Count < maxBins))
                {
                    acc.CarbonBins.Add(new List<int>()); acc.CarbonBinSum.Add(Vector3.zero); acc.CarbonBinArea.Add(0f);
                    bin = acc.CarbonBins.Count - 1;
                }
                acc.CarbonBinSum[bin] += fn * area;
                acc.CarbonBinArea[bin] += area;
                acc.AreaVecs.Add(fn * area);
                acc.Covered += area;
                result.CoveredArea += area;

                // Continuous UV lookup without chain-jump stretching
                int ia = ids[3 * i], ib = ids[3 * i + 1], ic = ids[3 * i + 2];
                Vector3 mid = (a + b + c) * (1f / 3f);
                (float da, float ua, int sa) = UvQuery(ia, a, steep ? Vector3.zero : fn);
                (float db, float ub, int sb) = UvQuery(ib, b, steep ? Vector3.zero : fn);
                (float dc, float uc, int sc) = UvQuery(ic, c, steep ? Vector3.zero : fn);
                if (mitres.Count > 0 && !steep && (Math.Abs(ub - ua) > 1.3f * (b - a).magnitude + 0.005f || Math.Abs(uc - ua) > 1.3f * (c - a).magnitude + 0.005f || Math.Abs(uc - ub) > 1.3f * (c - b).magnitude + 0.005f))
                {
                    // 1.13: a corner on a mitre belongs to either border: the one on this face's side of it
                    QueryCarbonBorder(a + (mid - a) * 0.05f, fn, out _, out ua, out sa, out _);
                    QueryCarbonBorder(b + (mid - b) * 0.05f, fn, out _, out ub, out sb, out _);
                    QueryCarbonBorder(c + (mid - c) * 0.05f, fn, out _, out uc, out sc, out _);
                }
                bool sameChain = sa >= 0 && sb >= 0 && sc >= 0 &&
                    openBorderSegs[sa].Chain == openBorderSegs[sb].Chain && openBorderSegs[sb].Chain == openBorderSegs[sc].Chain &&
                    Math.Abs(ub - ua) < Rep(sa) * 0.4f && Math.Abs(uc - ua) < Rep(sa) * 0.4f;
                Vector2 uva, uvb, uvc;
                if (sameChain)
                {
                    float rep = Rep(sa);
                    uva = new Vector2(ua / rep, steep ? Mathf.Clamp(0.02f + (da / carbonW) * 0.72f, 0.01f, 0.78f) : Mathf.Clamp(da / carbonW, 0.02f, 0.995f));
                    uvb = new Vector2(ub / rep, steep ? Mathf.Clamp(0.02f + (db / carbonW) * 0.72f, 0.01f, 0.78f) : Mathf.Clamp(db / carbonW, 0.02f, 0.995f));
                    uvc = new Vector2(uc / rep, steep ? Mathf.Clamp(0.02f + (dc / carbonW) * 0.72f, 0.01f, 0.78f) : Mathf.Clamp(dc / carbonW, 0.02f, 0.995f));
                }
                else
                {
                    if (!edgeMode || !QueryCarbonBorder(mid, fn, out _, out _, out int sm, out _, true))
                        QueryCarbonBorder(mid, frontU ? decalN : steep ? Vector3.zero : fn, out _, out _, out sm, out _);
                    // 1.13 edge mode: all three measured from the one border, or a triangle where two strips meet is smeared (Mk3 corners)
                    uva = CarbonUv(a, fn, steep, sm, sa >= 0 && !edgeMode ? da : -1f);
                    uvb = CarbonUv(b, fn, steep, sm, sb >= 0 && !edgeMode ? db : -1f);
                    uvc = CarbonUv(c, fn, steep, sm, sc >= 0 && !edgeMode ? dc : -1f);
                }

                List<int> tris = acc.CarbonBins[bin];
                Tri(acc, tris, Corner(acc, ia, uva), Corner(acc, ib, uvb), Corner(acc, ic, uvc), fn);

                int[] ci = { ia, ib, ic };
                Vector2[] uvs = { uva, uvb, uvc };
                for (int e = 0; e < 3; e++)
                {
                    int p = ci[e], q = ci[(e + 1) % 3];
                    var key = p < q ? (p, q) : (q, p);
                    if (edgeUse[key] != 1) continue;
                    Vector3 outward = Vector3.Cross(vp[q] - vp[p], fn);
                    if (Vector3.Dot(outward, vp[p] - mid) < 0) outward = -outward;
                    if (outward.sqrMagnitude < 1e-16f) continue;
                    outward.Normalize();
                    CarbonWall(acc, tris, top[p], top[q], vp[p], vp[q], outward, uvs[e], uvs[(e + 1) % 3], Rep(sa));
                }
            }
            if (result.TileCount == 0) result.TileCount = 1;

            // Dark joint underlay right along the carbon-to-tile transition band (sitting well below tile tops so zero Z-fighting)
            // closes any hairline bevel gaps or tiny acute-corner wedges where a partial tile sliver was trimmed away.
            if (!S.SealHull && S.TileLoss == 0 && (S.Occupied == null || S.Occupied.Length == 0) && openBorderSegs.Count > 0)
            {
                float bedLift = Math.Max(0.0015f, S.SurfaceOffset * 0.75f);
                float bandOuter = Math.Max(0f, carbonW - 0.015f);
                float bandInner = carbonW + Math.Max(0.09f, 0.9f * s);
                void EmitJointBand(Vector3 p0, Vector3 p1, Vector3 p2, Acc acc, Vector3 fn, int depth = 0)
                {
                    float e2 = Math.Max((p1 - p0).sqrMagnitude, Math.Max((p2 - p1).sqrMagnitude, (p0 - p2).sqrMagnitude));
                    float q0 = RawDist(p0, fn), q1 = RawDist(p1, fn), q2 = RawDist(p2, fn);
                    if (Math.Min(q0, Math.Min(q1, q2)) > bandInner + Mathf.Sqrt(e2)) return;
                    // 1.12.3: refined to 3 cm where the band edges cross the triangle (the centroid test of a 24 cm piece skipped
                    // wedges at stepped borders, white hull showing between the RCC and the tiles)
                    float qMin = Math.Min(q0, Math.Min(q1, q2)), qMax = Math.Max(q0, Math.Max(q1, q2));
                    bool crossesBand = qMin < bandInner && qMax > bandOuter && (qMin < bandOuter || qMax > bandInner);
                    if (depth < 7 && (e2 > 0.24f * 0.24f || crossesBand && e2 > 0.03f * 0.03f))
                    {
                        Vector3 m01 = (p0 + p1) * 0.5f, m12 = (p1 + p2) * 0.5f, m20 = (p2 + p0) * 0.5f;
                        EmitJointBand(p0, m01, m20, acc, fn, depth + 1);
                        EmitJointBand(m01, p1, m12, acc, fn, depth + 1);
                        EmitJointBand(m20, m12, p2, acc, fn, depth + 1);
                        EmitJointBand(m01, m12, m20, acc, fn, depth + 1);
                        return;
                    }
                    float qm = RawDist((p0 + p1 + p2) * (1f / 3f), fn);
                    if (OutDist((p0 + p1 + p2) * (1f / 3f), fn) > 0.002f) return; // 1.12.3: never past the smoothed border
                    if (Math.Max(q0, Math.Max(q1, Math.Max(q2, qm))) < bandOuter || Math.Min(q0, Math.Min(q1, Math.Min(q2, qm))) > bandInner) return;
                    int i0 = Add(acc, p0 + fn * bedLift, fn, Vector2.zero);
                    Add(acc, p1 + fn * bedLift, fn, Vector2.zero);
                    Add(acc, p2 + fn * bedLift, fn, Vector2.zero);
                    Tri(acc, acc.Joint, i0, i0 + 1, i0 + 2, fn);
                }
                foreach (var (k, owner, fn, piece) in bandPieces)
                {
                    if (!accs.TryGetValue(owner, out Acc acc)) continue;
                    qTri = k;
                    for (int j = 1; j + 1 < piece.Count; j++)
                        EmitJointBand(piece[0], piece[j], piece[j + 1], acc, fn);
                }
            }
        }

        // 1.13: neighbouring triangles of the strip are subdivided to different depths (the bevel not at all), so corners of one lay in the
        // middle of the other's edge: hairline cracks and a wall in each of them, dotted light and dark lines along the RCC. Every open
        // edge is split at the corners lying on it.
        private static void WeldBand(List<(Vector3 a, Vector3 b, Vector3 c, int owner, bool steep)> keep, List<int> ids, List<Vector3> vp, List<Vector3> vn,
            Dictionary<(int, int), int> edgeUse, Action countEdges, Func<Vector3, Vector3, Vector3, Vector3, Vector3> cornerN)
        {
            const float cell = 0.1f, tol = 0.0004f;
            var open = new HashSet<int>();
            foreach (var kv in edgeUse) if (kv.Value == 1) { open.Add(kv.Key.Item1); open.Add(kv.Key.Item2); }
            var grid = new Dictionary<long, List<int>>();
            int C(float x) => Mathf.FloorToInt(x / cell);
            foreach (int i in open)
            {
                long key = HashKey(C(vp[i].x), C(vp[i].y), C(vp[i].z));
                if (!grid.TryGetValue(key, out var l)) grid[key] = l = new List<int>();
                l.Add(i);
            }
            // corners less than 1 mm apart (cuts and contours reckoned per face) become one
            var into = new Dictionary<int, int>();
            foreach (int i in open)
            {
                if (into.ContainsKey(i)) continue;
                for (int o = 0; o < 27; o++)
                    if (grid.TryGetValue(HashKey(C(vp[i].x) + o % 3 - 1, C(vp[i].y) + o / 3 % 3 - 1, C(vp[i].z) + o / 9 - 1), out var l))
                        foreach (int j in l)
                            if (j > i && !into.ContainsKey(j) && (vp[j] - vp[i]).sqrMagnitude < 1e-6f) into[j] = i;
            }
            for (int i = 0; i < ids.Count; i++) if (into.TryGetValue(ids[i], out int to)) ids[i] = to;
            if (into.Count > 0)
            {
                foreach (var l in grid.Values) l.RemoveAll(into.ContainsKey);
                countEdges();
            }
            // corners on the edge p -> q, in order
            List<int> On(int p, int q)
            {
                var on = new List<(float t, int id)>();
                if (!edgeUse.TryGetValue(p < q ? (p, q) : (q, p), out int use) || use != 1) return new List<int>();
                Vector3 a = vp[p], d = vp[q] - a;
                float len = d.magnitude;
                if (len < 4 * tol) return new List<int>();
                d /= len;
                var seen = new HashSet<long>();
                for (float s0 = 0; s0 <= len + cell; s0 += cell / 2)
                {
                    Vector3 m = a + d * Math.Min(s0, len);
                    for (int x = C(m.x - tol); x <= C(m.x + tol); x++)
                        for (int y = C(m.y - tol); y <= C(m.y + tol); y++)
                            for (int z = C(m.z - tol); z <= C(m.z + tol); z++)
                                for (int o = 0; o < 27; o++)
                                {
                                    long key = HashKey(x + o % 3 - 1, y + o / 3 % 3 - 1, z + o / 9 - 1);
                                    if (!seen.Add(key) || !grid.TryGetValue(key, out var l)) continue;
                                    foreach (int i in l)
                                    {
                                        if (i == p || i == q) continue;
                                        float t = Vector3.Dot(vp[i] - a, d);
                                        if (t > 2 * tol && t < len - 2 * tol && (vp[i] - a - d * t).sqrMagnitude < tol * tol) on.Add((t, i));
                                    }
                                }
                }
                return on.OrderBy(x => x.t).Select(x => x.id).ToList();
            }
            var k2 = new List<(Vector3, Vector3, Vector3, int, bool)>();
            var i2 = new List<int>();
            for (int i = 0; i < vn.Count; i++) vn[i] = Vector3.zero;
            for (int i = 0; i < keep.Count; i++)
            {
                void Cut(int a, int b, int c, List<int> ab, List<int> bc, List<int> ca)
                {
                    if (ab.Count == 0 && bc.Count == 0 && ca.Count == 0)
                    {
                        Vector3 an = Vector3.Cross(vp[b] - vp[a], vp[c] - vp[a]);
                        if (an.sqrMagnitude < 1e-16f) return;
                        k2.Add((vp[a], vp[b], vp[c], keep[i].owner, keep[i].steep));
                        i2.Add(a); i2.Add(b); i2.Add(c);
                        vn[a] += cornerN(vp[a], vp[b], vp[c], an); vn[b] += cornerN(vp[b], vp[c], vp[a], an); vn[c] += cornerN(vp[c], vp[a], vp[b], an);
                    }
                    else if (ab.Count == 0) Cut(b, c, a, bc, ca, ab);
                    else
                    {
                        int h = ab.Count / 2, v = ab[h];
                        var none = new List<int>();
                        Cut(a, v, c, ab.GetRange(0, h), none, ca);
                        Cut(v, b, c, ab.GetRange(h + 1, ab.Count - h - 1), bc, none);
                    }
                }
                int p = ids[3 * i], q = ids[3 * i + 1], r = ids[3 * i + 2];
                if (p != q && q != r && r != p) Cut(p, q, r, On(p, q), On(q, r), On(r, p));
            }
            keep.Clear(); keep.AddRange(k2);
            ids.Clear(); ids.AddRange(i2);
        }

        // ---------- physics ----------

        // 1.12.1: thin, normal- and depth-clustered exterior collider boxes. Splitting patches by surface normal (<= 20 deg)
        // and plane depth plus clamping normal thickness guarantees collider boxes hug the outer skin and never protrude
        // into hollow cargo bays or out from curved wing/fin corners.
        private Box[] Colliders()
        {
            if (S.MaxColliders <= 0) return new Box[0];
            List<Tile> drawn = tiles.FindAll(t => t.Drawn && t.Shell == null);
            float patch = Math.Max(S.ColliderPatchSize, s);
            float cosCol = Mathf.Cos(20f * Mathf.Deg2Rad);
            float maxDepth = Math.Max(S.Thickness + S.SurfaceOffset + 0.04f, 0.06f);
            var corners = new Dictionary<Tile, Vector3[]>(drawn.Count);
            float gridCell = Math.Max(4f * s, 0.8f);
            var grid = new Dictionary<long, List<Tile>>();
            foreach (Tile t in drawn)
            {
                long gk = HashKey(Mathf.FloorToInt(t.Hit.x / gridCell), Mathf.FloorToInt(t.Hit.y / gridCell), Mathf.FloorToInt(t.Hit.z / gridCell));
                if (!grid.TryGetValue(gk, out var gl)) grid[gk] = gl = new List<Tile>();
                gl.Add(t);
            }
            int reach = 0; // patches wider than this no longer change with their size
            foreach (Tile t in drawn) reach = Math.Max(reach, Math.Max(Math.Abs(t.A), Math.Abs(t.B)));
            while (true)
            {
                int kp = Math.Max(1, Mathf.RoundToInt(patch / s));
                float wider = kp > reach ? 1000 : patch * 1.5f;
                var groups = new Dictionary<long, List<(Vector3 nSum, Vector3 pSum, List<Tile> list)>>();
                int total = 0;
                foreach (Tile t in drawn)
                {
                    long key = SiteKey(FloorDiv(t.A, kp), FloorDiv(t.B, kp), TileBody(t) + 1);
                    if (!groups.TryGetValue(key, out var subs)) groups[key] = subs = new List<(Vector3, Vector3, List<Tile>)>();
                    int best = -1;
                    float bestDot = cosCol;
                    for (int i = 0; i < subs.Count; i++)
                    {
                        Vector3 cn = subs[i].nSum.normalized;
                        float d = Vector3.Dot(t.TileN, cn);
                        if (d >= bestDot && Mathf.Abs(Vector3.Dot(t.Hit - subs[i].pSum / subs[i].list.Count, cn)) <= maxDepth * 0.75f)
                        { bestDot = d; best = i; }
                    }
                    if (best < 0)
                    {
                        subs.Add((t.TileN * Math.Max(t.Area, 1e-4f), t.Hit, new List<Tile> { t }));
                        total++;
                    }
                    else
                    {
                        var sub = subs[best];
                        sub.list.Add(t);
                        subs[best] = (sub.nSum + t.TileN * Math.Max(t.Area, 1e-4f), sub.pSum + t.Hit, sub.list);
                    }
                }
                if (total > S.MaxColliders && patch < 1000) // cheap count first: the split below runs once per patch size
                {
                    patch = wider;
                    continue;
                }
                // 1.12.3: patches split into convex pieces whose hulls lie on the cover (no prism bridges a gap past its edge, a
                // cut-out or a bay opening); coverage is tested against every drawn tile near the patch, on its side and plane
                var pieces = new List<List<Tile>>(total);
                float tol = S.Gap + 0.012f;
                foreach (var subs in groups.Values)
                    foreach (var sub in subs)
                    {
                        if (pieces.Count > S.MaxColliders && patch < 1000) break; // too many already: laid anew with wider patches
                        if (sub.list.Count <= 1) { pieces.Add(sub.list); continue; }
                        PatchFrame(sub.list, out _, out Vector3 right, out Vector3 up, out Vector3 fwd);
                        var items = sub.list.ConvertAll(t => corners.TryGetValue(t, out Vector3[] c0) ? c0 : corners[t] = TilePoints(t));
                        Vector3 mean = Vector3.zero, blo = Vector3.one * float.MaxValue, bhi = Vector3.one * float.MinValue;
                        foreach (Tile t in sub.list) { mean += t.Hit; blo = Vector3.Min(blo, t.Hit); bhi = Vector3.Max(bhi, t.Hit); }
                        mean /= sub.list.Count;
                        blo -= Vector3.one * (1.2f * s + tol); bhi += Vector3.one * (1.2f * s + tol); // tiles that can touch the patch hull
                        // nearby cover tiles of this side (normal within 35 deg, plane depth within 12 cm), flattened into the patch frame
                        var polys = new List<(List<Vector2> poly, Vector2 lo, Vector2 hi)>();
                        Vector2 gLo = Vector2.one * float.MaxValue, gHi = Vector2.one * float.MinValue;
                        int gx0 = Mathf.FloorToInt(blo.x / gridCell), gx1 = Mathf.FloorToInt(bhi.x / gridCell);
                        int gy0 = Mathf.FloorToInt(blo.y / gridCell), gy1 = Mathf.FloorToInt(bhi.y / gridCell);
                        int gz0 = Mathf.FloorToInt(blo.z / gridCell), gz1 = Mathf.FloorToInt(bhi.z / gridCell);
                        for (int gx = gx0; gx <= gx1; gx++)
                            for (int gy = gy0; gy <= gy1; gy++)
                                for (int gz = gz0; gz <= gz1; gz++)
                                {
                                    if (!grid.TryGetValue(HashKey(gx, gy, gz), out var gl)) continue;
                                    foreach (Tile t in gl)
                                    {
                                        Vector3 th = t.Hit;
                                        if (th.x < blo.x || th.y < blo.y || th.z < blo.z || th.x > bhi.x || th.y > bhi.y || th.z > bhi.z) continue;
                                        if (Vector3.Dot(t.TileN, fwd) < 0.82f || Math.Abs(Vector3.Dot(th - mean, fwd)) > 0.12f) continue;
                                        if (!corners.TryGetValue(t, out Vector3[] tc)) corners[t] = tc = TilePoints(t);
                                        List<Vector2> poly;
                                        if (t.State == 1 && tc.Length >= 3)
                                        {
                                            poly = new List<Vector2>(tc.Length);
                                            for (int ci = 0; ci < tc.Length; ci++) poly.Add(new Vector2(Vector3.Dot(tc[ci], right), Vector3.Dot(tc[ci], up)));
                                            float area2 = 0;
                                            for (int ci = 0; ci < poly.Count; ci++) { Vector2 p0 = poly[ci], p1 = poly[(ci + 1) % poly.Count]; area2 += p0.x * p1.y - p1.x * p0.y; }
                                            if (Math.Abs(area2) < 1e-8f) continue;
                                            if (area2 < 0) poly.Reverse();
                                        }
                                        else
                                        {
                                            var flat = new List<Vector2>(tc.Length);
                                            foreach (Vector3 p in tc) flat.Add(new Vector2(Vector3.Dot(p, right), Vector3.Dot(p, up)));
                                            poly = ColliderHull.Hull(flat);
                                            if (poly.Count < 3) continue;
                                        }
                                        Vector2 plo = poly[0], phi = poly[0];
                                        foreach (Vector2 p in poly) { plo = Vector2.Min(plo, p); phi = Vector2.Max(phi, p); }
                                        plo -= Vector2.one * tol; phi += Vector2.one * tol;
                                        polys.Add((poly, plo, phi));
                                        gLo = Vector2.Min(gLo, plo); gHi = Vector2.Max(gHi, phi);
                                    }
                                }
                        if (polys.Count == 0) { pieces.Add(sub.list); continue; }
                        float pCell = Math.Max(s, 0.05f);
                        int gw = Math.Max(1, Mathf.CeilToInt((gHi.x - gLo.x) / pCell));
                        int gh = Math.Max(1, Mathf.CeilToInt((gHi.y - gLo.y) / pCell));
                        if ((long)gw * gh > 4096)
                        {
                            pCell = Mathf.Sqrt(Math.Max((gHi.x - gLo.x) * (gHi.y - gLo.y), 1e-6f) / 2048f);
                            gw = Math.Max(1, Mathf.CeilToInt((gHi.x - gLo.x) / pCell));
                            gh = Math.Max(1, Mathf.CeilToInt((gHi.y - gLo.y) / pCell));
                        }
                        var buckets = new List<int>[gw * gh];
                        for (int pi = 0; pi < polys.Count; pi++)
                        {
                            var (_, plo, phi) = polys[pi];
                            int cx0 = Mathf.Clamp((int)((plo.x - gLo.x) / pCell), 0, gw - 1), cx1 = Mathf.Clamp((int)((phi.x - gLo.x) / pCell), 0, gw - 1);
                            int cy0 = Mathf.Clamp((int)((plo.y - gLo.y) / pCell), 0, gh - 1), cy1 = Mathf.Clamp((int)((phi.y - gLo.y) / pCell), 0, gh - 1);
                            for (int cy = cy0; cy <= cy1; cy++)
                                for (int cx = cx0; cx <= cx1; cx++)
                                {
                                    int bi = cy * gw + cx;
                                    if (buckets[bi] == null) buckets[bi] = new List<int>(4);
                                    buckets[bi].Add(pi);
                                }
                        }
                        bool Covered(Vector2 q)
                        {
                            int cx = (int)((q.x - gLo.x) / pCell), cy = (int)((q.y - gLo.y) / pCell);
                            if (cx < 0 || cy < 0 || cx >= gw || cy >= gh) return false;
                            List<int> list = buckets[cy * gw + cx];
                            if (list == null) return false;
                            for (int bi = 0; bi < list.Count; bi++)
                            {
                                var (poly, plo, phi) = polys[list[bi]];
                                if (q.x >= plo.x && q.y >= plo.y && q.x <= phi.x && q.y <= phi.y && ColliderHull.Distance(poly, q) <= tol) return true;
                            }
                            return false;
                        }
                        foreach (List<int> idx in ColliderHull.Split(items, right, up, Covered, Math.Max(0.5f * s, 0.03f)))
                            pieces.Add(idx.ConvertAll(i => sub.list[i]));
                    }
                if (pieces.Count > S.MaxColliders && patch < 1000)
                {
                    patch = wider;
                    continue;
                }
                return pieces.ConvertAll(piece => FitBox(piece, corners)).ToArray();
            }
        }

        // a tile's outline corners dropped on the hull (partial tiles end exactly on the edge they were cut at)
        private static Vector3[] TilePoints(Tile t)
        {
            var l = new Vector3[Math.Max(1, t.SegHull.Length)];
            for (int i = 0; i < t.SegHull.Length; i++) l[i] = t.SegHull[i].Length > 0 ? t.SegHull[i][0] : t.Hit;
            if (t.SegHull.Length == 0) l[0] = t.Hit;
            return l;
        }

        // patch plane: area-weighted mean tile normal (fwd = right x up), u from the tile nearest the patch middle
        private void PatchFrame(List<Tile> group, out Tile rep, out Vector3 right, out Vector3 up, out Vector3 fwd)
        {
            Vector3 mean = Vector3.zero, nSum = Vector3.zero;
            foreach (Tile t in group)
            {
                mean += t.Hit;
                nSum += t.TileN * Math.Max(t.Area, 1e-4f);
            }
            mean /= group.Count;
            rep = group[0];
            foreach (Tile t in group)
                if ((t.Hit - mean).sqrMagnitude < (rep.Hit - mean).sqrMagnitude) rep = t;
            fwd = nSum.sqrMagnitude > 1e-12f ? nSum.normalized : rep.TileN;
            Vector3 tu = Tangent(rep.U, fwd);
            if (tu == Vector3.zero) tu = Tangent(Math.Abs(fwd.y) < 0.8f ? Vector3.up : Vector3.right, fwd);
            up = Vector3.Cross(tu, fwd) * vSign;
            right = Vector3.Cross(up, fwd);
        }

        // Box (bounds, for gear tests and old consumers) plus the 1.12.3 convex prism: the 2D hull of every tile outline sample
        // (bottom and top layer) in the patch plane, simplified inwards to <= ColliderHull.MaxRing corners, across the thickness.
        private Box FitBox(List<Tile> group, Dictionary<Tile, Vector3[]> corners)
        {
            PatchFrame(group, out Tile rep, out Vector3 right, out Vector3 up, out Vector3 fwd);
            Vector3 lo = Vector3.one * float.MaxValue, hi = Vector3.one * float.MinValue;
            var flat = new List<Vector2>(group.Count * 12);
            foreach (Tile t in group)
            {
                if (!corners.TryGetValue(t, out Vector3[] pts)) corners[t] = pts = TilePoints(t);
                foreach (Vector3 q in pts)
                        for (int layer = 0; layer < 2; layer++)
                        {
                            Vector3 p = q + t.TileN * (layer == 0 ? 0 : S.SurfaceOffset + S.Thickness) - rep.Hit;
                            var local = new Vector3(Vector3.Dot(p, right), Vector3.Dot(p, up), Vector3.Dot(p, fwd));
                            lo = Vector3.Min(lo, local);
                            hi = Vector3.Max(hi, local);
                            flat.Add(new Vector2(local.x, local.y));
                        }
            }
            if (flat.Count == 0) { lo = hi = Vector3.zero; flat.Add(Vector2.zero); }
            float maxThick = Math.Max(S.Thickness + S.SurfaceOffset + 0.03f, 0.05f);
            if (hi.z - lo.z > maxThick) lo.z = hi.z - maxThick;
            Vector3 mid = (lo + hi) * 0.5f;
            List<Vector2> ring = ColliderHull.Hull(flat);
            ColliderHull.Simplify(ring, ColliderHull.MaxRing);
            return new Box
            {
                Center = rep.Hit + right * mid.x + up * mid.y + fwd * mid.z,
                Forward = fwd,
                Up = up,
                Size = hi - lo,
                Owner = TileBody(group[0]),
                Hull = ring.Count >= 3 ? ColliderHull.Prism(ring, rep.Hit, right, up, fwd, lo.z, hi.z) : null
            };
        }

        private static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);
    }
}
