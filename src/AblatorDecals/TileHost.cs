using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AblatorDecals
{
    // Destroys itself when the part that created it was cloned (the clone's owner field is not serialized, so it is null).
    public class AblativeDecalTilesMarker : MonoBehaviour
    {
        [NonSerialized] private PartModule owner;

        public void SetOwner(PartModule module) => owner = module;

        private void Start()
        {
            if (owner != null) return;
            Part p = GetComponentInParent<Part>();
            transform.SetParent(null, false); // out of the part's hierarchy now, so the cache reset below cannot pick it up
            Destroy(gameObject);
            if (p != null) TileHost.ResetRendererCaches(p);
        }
    }

    // The tile mesh lying on one target part: one GameObject, one mesh, one material per glow bin + joint + back.
    public class TileHost
    {
        private static readonly Color Dark = Color.clear; // no glow: premultiplied black (see ModuleAblativeDecal.GlowColor)
        // 1.13: KSP's own tag for renderers that its drag cube camera skips. In flight the tiles hang on the covered part, and parts
        // with procedural drag cubes (fairings, Procedural Parts, TweakScale) are photographed again there, tiles included
        private const string DragHidden = "Drag_Hidden";

        public readonly Part TargetPart;
        public GameObject Go { get; private set; }

        // false once Unity destroyed the object (target part died) or after Destroy()
        public bool Alive => Go != null && Renderer != null && Mesh != null;
        public MeshRenderer Renderer { get; private set; }
        public Mesh Mesh { get; private set; }
        public Material[] Materials { get; private set; } = new Material[0]; // bins..., joint, back, carbonBins..., glow (while hot)
        public int BinCount { get; private set; }
        public int CarbonBinCount { get; private set; }

        // decal space data, for thermal and glow
        public Vector3[] BinNormals = new Vector3[0];
        public float[] BinAreas = new float[0];
        public Vector3[] CarbonBinNormals = new Vector3[0];
        public float[] CarbonBinAreas = new float[0];
        public Vector3[] TileAreaVectors = new Vector3[0];
        public Color[] CarbonGlowSet = new Color[0]; // colour last written to the carbon bin material

        // host space <-> decal space at build time (a flap host: decal space with the flap in neutral position)
        private Matrix4x4 hostToDecal = Matrix4x4.identity, decalToHostMat = Matrix4x4.identity;
        private int glowPropId, emissiveTexProp, metalTexProp;
        private bool hasBump, hasMetal, hasSmoothness, hasGlossMapScale;
        // 1.9: the template's specular colour; charred tiles fade towards matte scorch
        private Color baseSpecColor = Color.gray;
        private bool hasSpecColor;
        private static readonly Color MatteScorch = new Color(0.04f, 0.035f, 0.03f, 1f);

        // World direction in the space of the decal data above, following the host as it moves (flap deflection, flex).
        public Vector3 DecalDirection(Vector3 world)
        {
            if (Go == null) return Vector3.zero;
            Vector3 local = Go.transform.InverseTransformDirection(world);
            Vector3 d = hostToDecal.MultiplyVector(local);
            return d.sqrMagnitude > 1e-12f ? d.normalized : Vector3.zero;
        }

        // 1.11.3: bin normal in world space, for continuous vessel-space windward charring across part seams
        public Vector3 WorldBinNormal(int bin)
        {
            if (Go == null || bin < 0 || bin >= BinNormals.Length) return Vector3.zero;
            Vector3 local = decalToHostMat.MultiplyVector(BinNormals[bin]);
            Vector3 w = Go.transform.TransformDirection(local);
            return w.sqrMagnitude > 1e-12f ? w.normalized : Vector3.zero;
        }

        public Vector3 WorldCarbonBinNormal(int bin)
        {
            if (Go == null || bin < 0 || bin >= CarbonBinNormals.Length) return Vector3.zero;
            Vector3 local = decalToHostMat.MultiplyVector(CarbonBinNormals[bin]);
            Vector3 w = Go.transform.TransformDirection(local);
            return w.sqrMagnitude > 1e-12f ? w.normalized : Vector3.zero;
        }

        public TileHost(PartModule owner, Part targetPart, Transform parent, int layer, string name)
        {
            TargetPart = targetPart;
            Go = new GameObject(name) { layer = layer, tag = DragHidden };
            Go.transform.SetParent(parent, false);
            Go.AddComponent<AblativeDecalTilesMarker>().SetOwner(owner);
            Go.AddComponent<MeshFilter>();
            Renderer = Go.AddComponent<MeshRenderer>();
            // 1.13: the hull under the tiles casts the same shadow; the tiles' own one cost 1 ms per frame on a shuttle
            Renderer.shadowCastingMode = ShadowCastingMode.Off;
            Renderer.receiveShadows = true;
        }

        // The tiles as a mesh, vertices taken from decal space to the host's.
        public static Mesh MakeMesh(PartTiles t, Matrix4x4 decalToHost)
        {
            int n = t.Vertices.Length;
            var verts = new Vector3[n];
            var norms = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                verts[i] = decalToHost.MultiplyPoint3x4(t.Vertices[i]);
                norms[i] = decalToHost.MultiplyVector(t.Normals[i]).normalized;
            }
            int bins = t.BinTriangles.Length, cBins = t.CarbonBinTriangles != null ? t.CarbonBinTriangles.Length : 0;
            var m = new Mesh { name = "AblativeDecalTiles", indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.vertices = verts;
            m.normals = norms;
            m.uv = t.Uvs;
            m.subMeshCount = bins + 2 + cBins + (t.GlowNormals != null ? 1 : 0);
            for (int i = 0; i < bins; i++) m.SetTriangles(t.BinTriangles[i], i);
            m.SetTriangles(t.JointTriangles, bins);
            m.SetTriangles(t.BackTriangles, bins + 1);
            for (int i = 0; i < cBins; i++) m.SetTriangles(t.CarbonBinTriangles[i], bins + 2 + i);
            // not drawn as long as it has no material (SetTileGlow)
            if (t.GlowNormals != null) m.SetTriangles(t.BinTriangles.SelectMany(b => b).Concat(t.JointTriangles).ToArray(), bins + 2 + cBins);
            m.RecalculateBounds();
            m.RecalculateTangents(); // 1.11: required for PBR tangent-space normal maps (_BumpMap)
            return m;
        }

        // Takes the mesh (made ahead by MakeMesh, else here) and makes fresh materials from the templates.
        public void Apply(PartTiles t, Matrix4x4 decalToHost, Material tile, Material joint, Material back, Material carbon = null,
            Material classic = null, bool carbonClassic = false, Mesh ready = null)
        {
            if (Go == null) return;
            hasSpecColor = tile.HasProperty("_SpecColor");
            baseSpecColor = hasSpecColor ? tile.GetColor("_SpecColor") : Color.gray;
            int bins = t.BinTriangles.Length;
            int cBins = t.CarbonBinTriangles != null ? t.CarbonBinTriangles.Length : 0;
            BinCount = bins;
            CarbonBinCount = cBins;
            BinNormals = t.BinNormals;
            BinAreas = t.BinAreas;
            CarbonBinNormals = t.CarbonBinNormals ?? new Vector3[0];
            CarbonBinAreas = t.CarbonBinAreas ?? new float[0];
            TileAreaVectors = t.TileAreaVectors;
            decalToHostMat = decalToHost;
            hostToDecal = decalToHost.inverse;

            if (Mesh != null) Object.Destroy(Mesh);
            Mesh = ready != null ? ready : MakeMesh(t, decalToHost);
            Go.GetComponent<MeshFilter>().sharedMesh = Mesh;

            DestroyMaterials();
            Materials = new Material[bins + 2 + cBins];
            for (int i = 0; i < bins; i++) Materials[i] = new Material(tile) { name = "AblativeDecalTile" + i };
            Materials[bins] = new Material(joint) { name = "AblativeDecalJoint" };
            Materials[bins + 1] = new Material(back) { name = "AblativeDecalBack" };
            CarbonClassic = carbonClassic && classic != null;
            Material cSrc = CarbonClassic ? classic : carbon != null ? carbon : tile;
            for (int i = 0; i < cBins; i++) Materials[bins + 2 + i] = new Material(cSrc) { name = (CarbonClassic ? "AblativeDecalClassic" : "AblativeDecalCarbon") + i };
            Renderer.sharedMaterials = Materials;

            Material refMat = bins > 0 ? Materials[0] : cBins > 0 ? Materials[bins + 2] : null;
            glowPropId = refMat != null ? GlowProperty(refMat) : 0;
            emissiveTexProp = refMat != null ? EmissiveTexProperty(refMat) : 0;
            metalTexProp = refMat != null ? MetalTexProperty(refMat) : 0;
            hasBump = refMat != null && refMat.HasProperty(BumpMapID);
            hasMetal = refMat != null && refMat.HasProperty(MetalID);
            hasSmoothness = refMat != null && refMat.HasProperty(SmoothnessID);
            hasGlossMapScale = refMat != null && refMat.HasProperty(GlossMapScaleID);

            glowNormals = bins > 0 ? t.GlowNormals : null;
            glowFlow = Vector3.zero;
            CarbonGlowSet = new Color[cBins];
            for (int i = 0; i < cBins; i++) SetCarbonBinGlow(i, Dark);
            streakDirty = true; // 1.10: the streak overlay follows the new tiles on its next EnsureStreaks
            streakAlpha = new float[bins];
            crossAlpha = new float[bins];
        }

        // 1.12.2: the carbon submeshes use the classic (plain ceramic) material instead of RCC
        public bool CarbonClassic { get; private set; }

        // Mk1/Mk2 Shuttle RCC <-> Classic: same mesh, carbon submesh materials swapped in one sharedMaterials write (no rebuild, no flicker)
        public void SetCarbonStyle(bool classic, Material carbon, Material classicMat)
        {
            Material src = classic ? classicMat : carbon;
            if (Go == null || Renderer == null || src == null || CarbonClassic == classic) return;
            CarbonClassic = classic;
            for (int i = 0; i < CarbonBinCount; i++)
            {
                int idx = BinCount + 2 + i;
                if (idx >= Materials.Length) break;
                Material old = Materials[idx];
                Materials[idx] = new Material(src) { name = (classic ? "AblativeDecalClassic" : "AblativeDecalCarbon") + i };
                if (glowPropId != 0 && i < CarbonGlowSet.Length) Materials[idx].SetColor(glowPropId, CarbonGlowSet[i]);
                if (old != null) Object.Destroy(old);
            }
            Renderer.sharedMaterials = Materials;
        }

        // editor: exact (non-convex) collider on the tile mesh for clicks and surface attach; off (removed) on gear hosts
        public void SetMeshCollider(bool want, bool enabled)
        {
            if (Go == null) return;
            MeshCollider mc = Go.GetComponent<MeshCollider>();
            if (!want)
            {
                if (mc != null) Object.Destroy(mc);
                return;
            }
            if (mc == null) mc = Go.AddComponent<MeshCollider>();
            mc.sharedMesh = Mesh; // cooked here, or taken as it is when it was baked ahead
            mc.enabled = enabled;
        }

        public void EnableCollider(bool on)
        {
            MeshCollider mc = Go != null ? Go.GetComponent<MeshCollider>() : null;
            if (mc != null) mc.enabled = on;
        }

        // 1.5 (M1): the glow goes into _EmissiveColor (KSP/Emissive/*, TU/Metallic, Resurfaced/Standard) or _EmissionColor
        // (Unity Standard); a shader without either falls back to _TemperatureColor (flat per bin, as up to 1.4)
        public static readonly int EmissiveColorID = Shader.PropertyToID("_EmissiveColor"), EmissiveID = Shader.PropertyToID("_Emissive");
        public static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor"), EmissionMapID = Shader.PropertyToID("_EmissionMap");
        public static readonly int MetallicGlossMapID = Shader.PropertyToID("_MetallicGlossMap"), MetalMapID = Shader.PropertyToID("_MetalMap");
        public static readonly int BumpMapID = Shader.PropertyToID("_BumpMap"), MetalID = Shader.PropertyToID("_Metal");
        public static readonly int SmoothnessID = Shader.PropertyToID("_Smoothness"), GlossMapScaleID = Shader.PropertyToID("_GlossMapScale");
        public bool HasGlow => BinCount > 0 || CarbonBinCount > 0;
        public static int GlowProperty(Material m) =>
            m.HasProperty(EmissiveColorID) ? EmissiveColorID
            : m.HasProperty(EmissionColorID) ? EmissionColorID
            : m.HasProperty(PhysicsGlobals.TemperaturePropertyID) ? PhysicsGlobals.TemperaturePropertyID : 0;
        public static int EmissiveTexProperty(Material m) =>
            m.HasProperty(EmissiveID) ? EmissiveID
            : m.HasProperty(EmissionMapID) ? EmissionMapID : 0;
        public static int MetalTexProperty(Material m) =>
            m.HasProperty(MetallicGlossMapID) ? MetallicGlossMapID
            : m.HasProperty(MetalMapID) ? MetalMapID : 0;

        // true while the renderer still holds our materials with our textures
        public bool Intact(Texture tex, Texture glow, Texture metal = null, Texture bump = null,
            Texture cTex = null, Texture cGlow = null, Texture cMetal = null, Texture cBump = null)
        {
            if (Renderer == null) return false;
            Material[] now = Renderer.sharedMaterials;
            if (now == null || now.Length != Materials.Length) return false;
            for (int i = 0; i < now.Length; i++)
                if (now[i] != Materials[i]) return false;
            for (int i = 0; i < BinCount; i++)
            {
                if (tex != null && Materials[i].mainTexture != tex) return false;
                if (glow != null && emissiveTexProp != 0 && Materials[i].GetTexture(emissiveTexProp) != glow) return false;
                if (metal != null && metalTexProp != 0 && Materials[i].GetTexture(metalTexProp) != metal) return false;
                if (bump != null && hasBump && Materials[i].GetTexture(BumpMapID) != bump) return false;
            }
            for (int i = 0; i < CarbonBinCount; i++)
            {
                Material cm = Materials[BinCount + 2 + i];
                if (cTex != null && cm.mainTexture != cTex) return false;
                if (cGlow != null && emissiveTexProp != 0 && cm.GetTexture(emissiveTexProp) != cGlow) return false;
                if (cMetal != null && metalTexProp != 0 && cm.GetTexture(metalTexProp) != cMetal) return false;
                if (cBump != null && hasBump && cm.GetTexture(BumpMapID) != cBump) return false;
            }
            return true;
        }

        // what differs (for the log): first slot whose material is not ours, or the texture
        public string Difference(Texture tex)
        {
            if (Renderer == null) return "renderer gone";
            Material[] now = Renderer.sharedMaterials;
            if (now.Length != Materials.Length) return $"{now.Length} materials instead of {Materials.Length}";
            for (int i = 0; i < now.Length; i++)
                if (now[i] != Materials[i])
                    return $"slot {i}: '{(now[i] != null ? now[i].name : "null")}' shader '{(now[i] != null && now[i].shader != null ? now[i].shader.name : "?")}'";
            return $"texture '{(BinCount > 0 && Materials[0].mainTexture != null ? Materials[0].mainTexture.name : "null")}' instead of '{(tex != null ? tex.name : "null")}'";
        }

        public void Restore(Texture tex, Texture glow, Texture metal = null, Texture bump = null,
            Texture cTex = null, Texture cGlow = null, Texture cMetal = null, Texture cBump = null)
        {
            if (Renderer == null) return;
            Material[] old = Renderer.sharedMaterials;
            Renderer.sharedMaterials = Materials;
            if (old != null)
            {
                for (int i = 0; i < old.Length; i++)
                {
                    Material m = old[i];
                    if (m != null && Array.IndexOf(Materials, m) < 0 && m.name != null && m.name.StartsWith("AblativeDecal") && m.name.Contains("(Instance)"))
                        Object.Destroy(m);
                }
            }
            for (int i = 0; i < BinCount; i++)
            {
                Materials[i].mainTexture = tex;
                if (glow != null && emissiveTexProp != 0) Materials[i].SetTexture(emissiveTexProp, glow);
                if (metal != null && metalTexProp != 0) Materials[i].SetTexture(metalTexProp, metal);
                if (bump != null && hasBump) Materials[i].SetTexture(BumpMapID, bump);
            }
            for (int i = 0; i < CarbonBinCount; i++)
            {
                Material cm = Materials[BinCount + 2 + i];
                if (cTex != null) cm.mainTexture = cTex;
                if (cGlow != null && emissiveTexProp != 0) cm.SetTexture(emissiveTexProp, cGlow);
                if (cMetal != null && metalTexProp != 0) cm.SetTexture(metalTexProp, cMetal);
                if (cBump != null && hasBump) cm.SetTexture(BumpMapID, cBump);
            }
        }

        // 1.8: per-bin char (directional soot: windward bins darker); 1.9/1.11: specular and PBR smoothness/metalness fade towards matte scorch with charAmt
        public void SetBinChar(int bin, Color c, float charAmt = 0f)
        {
            if (Go == null || bin < 0 || bin >= BinCount || bin >= Materials.Length) return;
            ApplyMatChar(Materials[bin], c, charAmt);
        }

        public void SetCarbonBinChar(int bin, Color c, float charAmt = 0f)
        {
            int idx = BinCount + 2 + bin;
            if (Go == null || bin < 0 || bin >= CarbonBinCount || idx >= Materials.Length) return;
            ApplyMatChar(Materials[idx], c, charAmt);
        }

        private void ApplyMatChar(Material m, Color c, float charAmt)
        {
            if (m == null) return;
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            float t = Mathf.Clamp01(charAmt * 0.9f);
            if (hasSpecColor && m.HasProperty("_SpecColor")) m.SetColor("_SpecColor", Color.Lerp(baseSpecColor, MatteScorch, t));
            if (hasSmoothness) m.SetFloat(SmoothnessID, Mathf.Lerp(1f, 0.22f, t));
            if (hasGlossMapScale) m.SetFloat(GlossMapScaleID, Mathf.Lerp(1f, 0.22f, t));
            if (hasMetal) m.SetFloat(MetalID, Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(charAmt * 0.85f)));
        }

        // ---------- 1.13 glow of the tiles and joints ----------
        // The last submesh of the tile mesh (GlowSheet), added to the picture: the colour in the material, how much of it in the vertices'
        // alpha. It has a material only while it glows. In the opaque queue and below the soot streaks for the reason given at StreakQueue.
        private Vector3[] glowNormals; // decal space
        private Vector3 glowFlow;      // the direction the vertices were last coloured for
        private float glowShare;       // of the brightest vertex
        private Material glowMat;
        private static Material glowTemplate;
        private static readonly List<Color32> Shares = new List<Color32>();
        private static float shareTime;
        private static int shareRoom;
        public float TileGlowRed { get; private set; }
        public int GlowSubmesh => glowMat != null ? Materials.Length - 1 : -1;

        // Light added with "Hidden/Internal-Colored" (vertex colour x _Color), Unity's own shader. Same vertices, same depth as the tiles: no depth
        // bias, it grows with the slope and let the joint sheet shine through the tiles
        public static Material GlowMaterial()
        {
            if (glowTemplate == null)
            {
                Shader s = Shader.Find("Hidden/Internal-Colored");
                if (s == null) return null;
                glowTemplate = new Material(s) { name = "AblativeDecalGlow", renderQueue = StreakQueue - 1 };
                glowTemplate.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                glowTemplate.SetInt("_DstBlend", (int)BlendMode.One);
                glowTemplate.SetInt("_Cull", (int)CullMode.Back);
                glowTemplate.SetInt("_ZWrite", 0);
            }
            return new Material(glowTemplate) { name = "AblativeDecalGlow" };
        }

        // belly: colour of the tiles facing the flow (glowRamp), hue: of the tiles, flow: in decal space. Returns the red of the brightest vertex, before hue.
        public float SetTileGlow(Color belly, Vector3 hue, Vector3 flow)
        {
            var c = new Color(belly.r * hue.x, belly.g * hue.y, belly.b * hue.z);
            TileGlowRed = belly.r;
            bool hot = glowNormals != null && c.maxColorComponent > 0.002f;
            // new brightness from 1.4 degrees on, for a craft with many shields spread over some physics frames
            if (Time.fixedTime != shareTime) { shareTime = Time.fixedTime; shareRoom = 60000; }
            if (hot && (glowFlow == Vector3.zero || shareRoom > 0 && Vector3.Dot(glowFlow, flow) < 0.9997f))
            {
                glowFlow = flow;
                shareRoom -= glowNormals.Length;
                Shares.Clear();
                byte most = 0;
                foreach (Vector3 n in glowNormals)
                {
                    byte a = (byte)(255 * TileGlow.FacingShare(Vector3.Dot(n, flow)) + 0.5);
                    if (a > most) most = a;
                    Shares.Add(new Color32(255, 255, 255, a));
                }
                Mesh.SetColors(Shares);
                glowShare = most / 255f;
            }
            bool on = hot && glowShare > 0; // not on shields that face away
            if (on != (glowMat != null))
            {
                Material[] rest = Materials.Where(m => m != glowMat).ToArray();
                if (!on) Object.Destroy(glowMat);
                glowMat = on ? GlowMaterial() : null;
                Materials = glowMat != null ? rest.Append(glowMat).ToArray() : rest;
                Renderer.sharedMaterials = Materials;
            }
            if (glowMat == null) return 0;
            if (!ModuleAblativeDecal.SameGlow(c, glowMat.color)) glowMat.color = c;
            return glowShare * belly.r;
        }

        public void SetCarbonBinGlow(int bin, Color c)
        {
            int idx = BinCount + 2 + bin;
            if (bin < 0 || bin >= CarbonBinCount || idx >= Materials.Length) return;
            if (glowPropId != 0) Materials[idx].SetColor(glowPropId, c);
        }

        private void DestroyMaterials()
        {
            foreach (Material m in Materials) if (m != null) Object.Destroy(m);
            Materials = new Material[0];
            glowMat = null;
            glowPropId = 0;
            emissiveTexProp = 0;
            metalTexProp = 0;
            hasBump = hasMetal = hasSmoothness = hasGlossMapScale = false;
        }

        // ---------- 1.10 reentry streaks ----------
        // A child object with the tile tops (lifted 1.2 mm along the normals) and the streak texture, UVs projected in vessel
        // root space along the reentry flow, so streaks run unbroken across module seams. One material per glow bin (alpha =
        // that bin's char). Made on the first non-zero char, kept (only refilled) on rebuilds so no part caches a dead renderer.
        private GameObject streakGo, crossGo;
        private MeshRenderer streakRenderer, crossRenderer;
        private Mesh streakMesh, crossMesh;
        private Material[] streakMats = new Material[0], crossMats = new Material[0];
        private float[] streakAlpha = new float[0], crossAlpha = new float[0];
        private bool streakDirty = true;
        private Vector3[] streakRootPos = new Vector3[0]; // per streak vertex, vessel root space
        private Vector3[] crossRootPos = new Vector3[0];  // 1.12: per cross-streak vertex, vessel root space
        private Vector3[] crossTriCenter = new Vector3[0]; // per vertex: its triangle center in root space (for left/right shift)
        private Vector3 streakFlow, streakBelly;
        private float streakBellyZ;
        private Texture streakTex;
        // 1.11.3/1.11.6: 3.5 mm lift prevents z-fighting at flight camera distances; 4.2 m x 7.5 m scale avoids repeating stamps
        // 1.12: second translucent layer (+0.6 mm, drawn after the first) for Starship-style streaks wrapping outward down tank curves
        // 1.13: both blend like glass but are drawn at the end of the opaque queue (up to 2500). Scatterer's temporal anti-aliasing shifts
        // the camera by up to half a pixel in a cycle of 8 frames, for opaque things only: drawn as transparent (3001, 3002), without
        // that shift, the layers a few mm above the tiles failed the depth test in some of the frames and the streaks blinked.
        private const int StreakQueue = 2499, CrossQueue = 2500;
        private const float StreakLift = 0.0035f, CrossLift = 0.0041f, StreakU = 4.2f, StreakV = 7.5f, CrossU = 3.6f, CrossV = 4.8f;

        public void SetStreakAlpha(int bin, float a)
        {
            if (bin >= 0 && bin < streakAlpha.Length) streakAlpha[bin] = a;
        }

        public void SetCrossStreakAlpha(int bin, float a)
        {
            if (bin >= 0 && bin < crossAlpha.Length) crossAlpha[bin] = a;
        }

        // root: vessel root transform; flow: reentry airflow in root space (unit); belly/bellyPeak: vessel belly normal & outer offset.
        public void EnsureStreaks(Texture tex, Shader shader, Transform root, Vector3 flow, Vector3 belly, float bellyPeak)
        {
            if (Go == null || Mesh == null || root == null || tex == null || shader == null) return;
            if (BinCount == 0) // 1.13: only RCC left on this host: the overlay of the tiles it had before goes
            {
                if (streakRenderer != null) streakRenderer.enabled = false;
                if (crossRenderer != null) crossRenderer.enabled = false;
                return;
            }
            bool anyAxial = false, anyCross = false;
            foreach (float a in streakAlpha) if (a > 0.001f) { anyAxial = true; break; }
            foreach (float a in crossAlpha) if (a > 0.001f) { anyCross = true; break; }
            bool any = anyAxial || anyCross;
            if (streakGo == null)
            {
                if (!any) return;
                streakGo = new GameObject("AblativeDecalStreaks") { layer = Go.layer, tag = DragHidden };
                streakGo.transform.SetParent(Go.transform, false);
                streakGo.AddComponent<MeshFilter>().sharedMesh = streakMesh = new Mesh { name = "AblativeDecalStreaks" };
                streakRenderer = streakGo.AddComponent<MeshRenderer>();
                streakRenderer.shadowCastingMode = ShadowCastingMode.Off;
                // 1.11.6: off to prevent shadow-map acne flickering from the tile mesh sitting 3.5 mm underneath
                streakRenderer.receiveShadows = false;
                streakDirty = true;
                Part holder = Go.GetComponentInParent<Part>();
                if (holder != null) ResetRendererCaches(holder);
            }
            if (crossGo == null && anyCross)
            {
                crossGo = new GameObject("AblativeDecalCrossStreaks") { layer = Go.layer, tag = DragHidden };
                crossGo.transform.SetParent(Go.transform, false);
                crossGo.AddComponent<MeshFilter>().sharedMesh = crossMesh = new Mesh { name = "AblativeDecalCrossStreaks" };
                crossRenderer = crossGo.AddComponent<MeshRenderer>();
                crossRenderer.shadowCastingMode = ShadowCastingMode.Off;
                crossRenderer.receiveShadows = false;
                streakDirty = true;
                Part holder = Go.GetComponentInParent<Part>();
                if (holder != null) ResetRendererCaches(holder);
            }
            streakGo.layer = Go.layer;
            if (crossGo != null) crossGo.layer = Go.layer;
            bool needBuild = streakDirty || streakMats.Length != BinCount || streakTex != tex ||
                (streakMats.Length > 0 && streakMats[0].shader != shader) ||
                (crossGo != null && (crossMats.Length != BinCount || (crossMats.Length > 0 && crossMats[0].shader != shader)));
            if (needBuild)
                BuildStreaks(tex, shader, root, flow, belly, bellyPeak);
            else if (Vector3.Angle(streakFlow, flow) > 10f || Vector3.Angle(streakBelly, belly) > 10f || Mathf.Abs(streakBellyZ - bellyPeak) > 0.25f)
                ProjectStreaks(flow, belly, bellyPeak);
            for (int b = 0; b < streakMats.Length; b++)
            {
                float a = b < streakAlpha.Length ? streakAlpha[b] : 0;
                if (Mathf.Abs(streakMats[b].color.a - a) > 0.002f) streakMats[b].color = new Color(1, 1, 1, a);
            }
            Material[] now = streakRenderer.sharedMaterials;
            bool ours = now.Length == streakMats.Length;
            for (int i = 0; ours && i < now.Length; i++) ours = now[i] == streakMats[i];
            if (!ours) streakRenderer.sharedMaterials = streakMats; // KSP's highlighter may have instanced them
            streakRenderer.enabled = anyAxial;

            if (crossGo != null && crossRenderer != null)
            {
                for (int b = 0; b < crossMats.Length; b++)
                {
                    float a = b < crossAlpha.Length ? crossAlpha[b] : 0;
                    if (Mathf.Abs(crossMats[b].color.a - a) > 0.002f) crossMats[b].color = new Color(1, 1, 1, a);
                }
                Material[] cNow = crossRenderer.sharedMaterials;
                bool cOurs = cNow.Length == crossMats.Length;
                for (int i = 0; cOurs && i < cNow.Length; i++) cOurs = cNow[i] == crossMats[i];
                if (!cOurs) crossRenderer.sharedMaterials = crossMats;
                crossRenderer.enabled = anyCross;
            }
        }

        private void BuildStreaks(Texture tex, Shader shader, Transform root, Vector3 flow, Vector3 belly, float bellyPeak)
        {
            streakDirty = false;
            streakTex = tex;
            Vector3[] hv = Mesh.vertices, hn = Mesh.normals;
            Matrix4x4 toRoot = root.worldToLocalMatrix * Go.transform.localToWorldMatrix;
            var pos = new List<Vector3>();
            var nrm = new List<Vector3>();
            var rootPos = new List<Vector3>();
            var cPos = crossGo != null ? new List<Vector3>() : null;
            var cTriC = crossGo != null ? new List<Vector3>() : null;
            var subs = new int[BinCount][];
            for (int b = 0; b < BinCount; b++)
            {
                int[] tris = Mesh.GetTriangles(b);
                var outTris = new List<int>(tris.Length);
                Vector3 binN = BinNormals != null && b < BinNormals.Length ? BinNormals[b] : Vector3.zero;
                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    Vector3 a = hv[tris[t]], c1 = hv[tris[t + 1]], c2 = hv[tris[t + 2]];
                    Vector3 fn = Vector3.Cross(c1 - a, c2 - a);
                    if (fn.sqrMagnitude < 1e-14f) continue;
                    // tile tops only: walls and bevels turn away from the bin's direction (decal space)
                    if (binN != Vector3.zero && Vector3.Dot(hostToDecal.MultiplyVector(fn).normalized, binN) < 0.6f) continue;
                    Vector3 tcRoot = cTriC != null ? toRoot.MultiplyPoint3x4((a + c1 + c2) * (1f / 3f)) : Vector3.zero;
                    for (int k = 0; k < 3; k++)
                    {
                        int vi = tris[t + k];
                        Vector3 p = hv[vi] + hn[vi] * StreakLift;
                        outTris.Add(pos.Count);
                        pos.Add(p);
                        nrm.Add(hn[vi]);
                        rootPos.Add(toRoot.MultiplyPoint3x4(p));
                        if (cPos != null)
                        {
                            cPos.Add(hv[vi] + hn[vi] * CrossLift);
                            cTriC.Add(tcRoot);
                        }
                    }
                }
                subs[b] = outTris.ToArray();
            }
            streakRootPos = rootPos.ToArray();
            streakMesh.Clear();
            streakMesh.indexFormat = pos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            streakMesh.SetVertices(pos);
            streakMesh.SetNormals(nrm);
            streakMesh.subMeshCount = BinCount;
            for (int b = 0; b < BinCount; b++) streakMesh.SetTriangles(subs[b], b);

            if (crossGo != null && crossMesh != null && cPos != null)
            {
                crossRootPos = streakRootPos;
                crossTriCenter = cTriC.ToArray();
                crossMesh.Clear();
                crossMesh.indexFormat = cPos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                crossMesh.SetVertices(cPos);
                crossMesh.SetNormals(nrm);
                crossMesh.subMeshCount = BinCount;
                for (int b = 0; b < BinCount; b++) crossMesh.SetTriangles(subs[b], b);
            }

            ProjectStreaks(flow, belly, bellyPeak);
            streakMesh.RecalculateBounds();
            if (crossMesh != null) crossMesh.RecalculateBounds();

            if (streakMats.Length != BinCount || (streakMats.Length > 0 && streakMats[0].shader != shader))
            {
                foreach (Material m in streakMats) if (m != null) Object.Destroy(m);
                streakMats = new Material[BinCount];
                for (int b = 0; b < BinCount; b++)
                {
                    var m = new Material(shader) { name = "AblativeDecalStreaks" + b, renderQueue = StreakQueue, color = new Color(1, 1, 1, 0) };
                    if (m.HasProperty("_Opacity")) m.SetFloat("_Opacity", 1f);
                    streakMats[b] = m;
                }
            }
            foreach (Material m in streakMats) m.mainTexture = tex;
            streakRenderer.sharedMaterials = streakMats;

            if (crossGo != null && crossRenderer != null)
            {
                if (crossMats.Length != BinCount || (crossMats.Length > 0 && crossMats[0].shader != shader))
                {
                    foreach (Material m in crossMats) if (m != null) Object.Destroy(m);
                    crossMats = new Material[BinCount];
                    for (int b = 0; b < BinCount; b++)
                    {
                        var m = new Material(shader) { name = "AblativeDecalCrossStreaks" + b, renderQueue = CrossQueue, color = new Color(1, 1, 1, 0) };
                        if (m.HasProperty("_Opacity")) m.SetFloat("_Opacity", 1f);
                        crossMats[b] = m;
                    }
                }
                foreach (Material m in crossMats) m.mainTexture = tex;
                crossRenderer.sharedMaterials = crossMats;
            }
        }

        // 1.11.6: project flow onto the belly plane (flowSurf) so axial streaks run straight nose-to-tail on wings & bellies.
        // 1.12: also project cross-flow UVs on curved flanks sweeping outward from the tank belly centerline down the curvature!
        private void ProjectStreaks(Vector3 flow, Vector3 belly, float bellyPeak)
        {
            streakFlow = flow;
            streakBelly = belly;
            streakBellyZ = bellyPeak;
            Vector3 b = belly.sqrMagnitude > 1e-6f ? belly.normalized : Vector3.forward;
            Vector3 flowSurf = flow - b * Vector3.Dot(flow, b);
            if (flowSurf.sqrMagnitude < 1e-4f)
            {
                Vector3 fb = Mathf.Abs(b.y) < 0.9f ? Vector3.down : Vector3.back;
                flowSurf = fb - b * Vector3.Dot(fb, b);
            }
            flowSurf.Normalize();
            Vector3 span = Vector3.Cross(flowSurf, b).normalized;
            var uv = new Vector2[streakRootPos.Length];
            for (int i = 0; i < uv.Length; i++)
            {
                Vector3 p = streakRootPos[i];
                float x = Vector3.Dot(p, span);
                float recede = Mathf.Max(0f, bellyPeak - Vector3.Dot(p, b));
                float s = x / Mathf.Sqrt(x * x + 0.25f);
                float u = x + 0.65f * recede * s;
                uv[i] = new Vector2(u / StreakU, Vector3.Dot(p, flowSurf) / StreakV);
            }
            streakMesh.uv = uv;

            if (crossMesh != null && crossRootPos.Length == streakRootPos.Length && crossTriCenter.Length == streakRootPos.Length)
            {
                // Streamlines y - 0.65 * absArc = const sweep outward down the tank curvature AND backward toward the tail,
                // with v increasing outward so the feathery tails trail down the flanks like Starship reentry plasma streaks.
                var cuv = new Vector2[crossRootPos.Length];
                for (int i = 0; i < cuv.Length; i++)
                {
                    Vector3 p = crossRootPos[i];
                    float x = Vector3.Dot(p, span);
                    float y = Vector3.Dot(p, flowSurf);
                    float recede = Mathf.Max(0f, bellyPeak - Vector3.Dot(p, b));
                    float absArc = Mathf.Abs(x) + 0.85f * recede;
                    float sideShift = Vector3.Dot(crossTriCenter[i], span) >= 0f ? 0f : 0.37f;
                    cuv[i] = new Vector2((y - 0.65f * absArc) / CrossU + sideShift, (absArc + 0.35f * y) / CrossV);
                }
                crossMesh.uv = cuv;
            }
        }

        // KSP caches a part's renderers: the model caches, Part.HighlightRenderer (Part.SetOpacity calls SetPropertyBlock on
        // every entry without a null check) and the Highlighter. Call after renderers under the part's model came or went;
        // everything is rebuilt from the live hierarchy, so no destroyed renderer can stay in a list.
        public static void ResetRendererCaches(Part p)
        {
            p.ResetModelRenderersCache();
            p.ResetModelMeshRenderersCache();
            p.ResetModelSkinnedMeshRenderersCache();
            List<Renderer> list = p.FindModelRenderersCached(); // a fresh copy
            list.RemoveNonHighlightableRenderers();
            p.HighlightRenderer = list;
            p.RefreshHighlighter();
        }

        public void Destroy()
        {
            DestroyMaterials();
            foreach (Material m in streakMats) if (m != null) Object.Destroy(m);
            streakMats = new Material[0];
            if (streakMesh != null) Object.Destroy(streakMesh);
            streakMesh = null;
            streakRenderer = null; // its GameObject is a child of Go and goes with it
            foreach (Material m in crossMats) if (m != null) Object.Destroy(m);
            crossMats = new Material[0];
            if (crossMesh != null) Object.Destroy(crossMesh);
            crossMesh = null;
            crossRenderer = null; // its GameObject is a child of Go and goes with it
            if (Mesh != null) Object.Destroy(Mesh);
            if (Go != null)
            {
                // Destroy is deferred to the end of the frame, and Part.FindModelComponents walks transforms regardless of
                // the active state: leave the part's hierarchy now so a cache rebuilt this frame cannot hold the dying renderer.
                // 1.13: not while the scene unloads or the part itself goes (another craft loaded in the editor): an error per host in KSP.log
                Transform up = Go.transform.parent;
                bool leave = Go.scene.isLoaded && up != null && up.gameObject.activeInHierarchy;
                Go.SetActive(false);
                if (leave) Go.transform.SetParent(null, false);
                Object.Destroy(Go);
            }
            Mesh = null;
            Go = null;
            Renderer = null;
        }
    }
}
