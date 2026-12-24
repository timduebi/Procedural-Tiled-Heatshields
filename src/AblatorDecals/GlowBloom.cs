using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AblatorDecals
{
    // 1.13: light bloom of the hot tiles: the shield shines into the camera instead of only being bright. Stock KSP has no bloom,
    // and TUFX's would bloom every sunlit hull with it. So only the glowing tiles are drawn a second time, small and with the
    // rest of the vessel in black in front of them; that picture is halved six times, summed up again and added to the screen
    // behind the vessel. So the light spills over the edges of the shield, and its own colour stays what glowRamp says.
    // Sits on the flight camera, costs nothing while nothing glows. Shaders are KSP's own.
    internal sealed class GlowBloom : MonoBehaviour
    {
        private const int Sizes = 7, Shades = 32;
        private const float Hottest = 1.25f; // red of the hottest glow colour (glowRamp)
        private const int Finest = 2;        // the halo is the sum of the pictures from 1/8 to 1/128 of the screen
        private const float Strength = 0.22f; // of each of them, at glowBloom = 1

        private static readonly Dictionary<TileHost, float> Glowing = new Dictionary<TileHost, float>(); // strength per host
        private static GlowBloom instance;

        private readonly CommandBuffer scene = new CommandBuffer { name = "AblatorDecals bloom" };
        private readonly List<(Renderer r, Material m, int submesh)> draws = new List<(Renderer, Material, int)>();
        private readonly Material[] shade = new Material[Shades], sheet = new Material[Shades]; // 0: black; sheet: for the tiles, by vertex
        private readonly List<Material> slots = new List<Material>();
        private Material add;
        private RenderTexture halo;
        private readonly List<(Transform middle, float reach)> ships = new List<(Transform, float)>();
        private float nextBuild;
        private bool failed;

        // every host reports its glow after each update; 0 takes it out
        public static void Report(TileHost h, float strength)
        {
            if (strength <= 0) { Glowing.Remove(h); return; }
            Glowing[h] = strength;
            if (instance == null && FlightCamera.fetch != null && FlightCamera.fetch.mainCamera != null)
                instance = FlightCamera.fetch.mainCamera.gameObject.AddComponent<GlowBloom>();
        }

        private void Awake()
        {
            Shader flat = Shader.Find("Unlit/Color"), plus = Shader.Find("Mobile/Particles/Additive");
            failed = flat == null || plus == null || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float);
            if (failed) { Debug.LogWarning("[AblatorDecals] no glow bloom: shader or texture format missing"); return; }
            add = new Material(plus);
            for (int k = 0; k < Shades; k++)
            {
                // deep red orange, and quadratic: a dull ember hardly shines, a hot belly does
                float heat = Hottest * k / (Shades - 1);
                Color c = new Color(1f, 0.30f, 0.09f) * (heat * heat);
                c.a = 1; // sheet: the vertices' alpha alone says how much
                shade[k] = new Material(flat) { color = c };
                sheet[k] = TileHost.GlowMaterial();
                if (sheet[k] != null) sheet[k].color = c;
            }
        }

        private void OnDestroy()
        {
            scene.Release();
            foreach (Material m in shade) if (m != null) Destroy(m);
            foreach (Material m in sheet) if (m != null) Destroy(m);
            if (add != null) Destroy(add);
        }

        // before the camera draws: nothing of its own render state is touched
        private void OnPreCull()
        {
            if (failed || Glowing.Count == 0) return;
            if (Time.unscaledTime >= nextBuild) { nextBuild = Time.unscaledTime + 0.25f; Build(); }
            if (Glowing.Count == 0) return;

            Camera cam = GetComponent<Camera>();
            RenderTexture before = RenderTexture.active;
            var pic = new RenderTexture[Sizes];
            for (int i = 0; i < Sizes; i++)
            {
                pic[i] = RenderTexture.GetTemporary(Mathf.Max(1, cam.pixelWidth >> i + 1), Mathf.Max(1, cam.pixelHeight >> i + 1), i == 0 ? 24 : 0, RenderTextureFormat.RGB111110Float);
                pic[i].filterMode = FilterMode.Bilinear;
                pic[i].wrapMode = TextureWrapMode.Clamp;
            }
            scene.Clear();
            scene.SetRenderTarget(pic[0]);
            scene.ClearRenderTarget(true, true, Color.black);
            scene.SetViewProjectionMatrices(cam.worldToCameraMatrix, cam.projectionMatrix);
            foreach (var d in draws) if (d.r != null) scene.DrawRenderer(d.r, d.m, d.submesh, 0);
            Graphics.ExecuteCommandBuffer(scene);
            for (int i = 1; i < Sizes; i++) Graphics.Blit(pic[i - 1], pic[i]);
            for (int i = Sizes - 1; i > Finest; i--) { RenderTexture.active = pic[i - 1]; Add(pic[i], 1); }
            halo = pic[Finest];
            for (int i = 0; i < Sizes; i++) if (i != Finest) RenderTexture.ReleaseTemporary(pic[i]);
            RenderTexture.active = before;
        }

        private void OnPostRender()
        {
            if (halo == null) return;
            float strength = 0;
            foreach (float s in Glowing.Values) strength = Mathf.Max(strength, s);
            float behind = 0; // every frame: taken with the draw list it lagged a turning camera, and the halo flashed over the far wing
            foreach (var (middle, reach) in ships)
                if (middle != null) behind = Mathf.Max(behind, Vector3.Dot(middle.position - transform.position, transform.forward) + reach);
            Add(halo, Strength * strength, GetComponent<Camera>(), behind);
            RenderTexture.ReleaseTemporary(halo);
            halo = null;
        }

        // adds the picture times k to the whole render target; with a camera only where nothing is nearer than the distance
        private void Add(Texture picture, float k, Camera cam = null, float distance = 0)
        {
            Vector3 low = Vector3.zero, high = new Vector3(1, 1, 0);
            if (cam != null)
            {
                high.y = distance * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2);
                high.x = high.y * cam.aspect;
                high.z = -distance;
                low = new Vector3(-high.x, -high.y, -distance);
            }
            add.mainTexture = picture;
            add.SetPass(0);
            GL.PushMatrix();
            GL.LoadOrtho();
            if (cam != null) { GL.LoadProjectionMatrix(cam.projectionMatrix); GL.modelview = Matrix4x4.identity; }
            GL.Begin(GL.QUADS);
            GL.Color(new Color(k, k, k, 1));
            GL.TexCoord2(0, 0); GL.Vertex3(low.x, low.y, low.z);
            GL.TexCoord2(0, 1); GL.Vertex3(low.x, high.y, low.z);
            GL.TexCoord2(1, 1); GL.Vertex3(high.x, high.y, low.z);
            GL.TexCoord2(1, 0); GL.Vertex3(high.x, low.y, low.z);
            GL.End();
            GL.PopMatrix();
        }

        // The draw list: the parts in black (they hide what lies behind them), then the glowing tiles. Made anew four times a second,
        // that is often enough for parts lost and for the slowly changing heat.
        private void Build()
        {
            draws.Clear();
            ships.Clear();
            var vessels = new HashSet<Vessel>();
            foreach (TileHost h in new List<TileHost>(Glowing.Keys))
                if (!h.Alive || h.TargetPart == null || h.TargetPart.vessel == null) Glowing.Remove(h);
                else vessels.Add(h.TargetPart.vessel);
            foreach (Vessel v in vessels)
            {
                float reach = 0;
                foreach (Part p in v.parts)
                    foreach (Renderer r in p.FindModelRenderersCached())
                    {
                        if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r.gameObject.layer == 1 || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                        reach = Mathf.Max(reach, (r.bounds.center - v.transform.position).magnitude + r.bounds.extents.magnitude);
                        r.GetSharedMaterials(slots);
                        for (int s = 0; s < slots.Count; s++) draws.Add((r, shade[0], s));
                    }
                ships.Add((v.transform, reach));
            }
            foreach (TileHost h in Glowing.Keys)
            {
                if (!h.Renderer.enabled) continue;
                if (h.GlowSubmesh >= 0)
                {
                    draws.Add((h.Renderer, shade[0], h.GlowSubmesh)); // light is added to it: only what is in front may count
                    Tiles(h, h.GlowSubmesh, h.TileGlowRed, 1, sheet);
                }
                for (int b = 0; b < h.CarbonBinCount; b++) Tiles(h, h.BinCount + 2 + b, h.CarbonGlowSet[b].r, h.CarbonBinAreas[b], shade);
            }
        }

        private void Tiles(TileHost h, int submesh, float glow, float area, Material[] by)
        {
            int k = Mathf.Min(Shades - 1, Mathf.RoundToInt(glow / Hottest * (Shades - 1)));
            if (k > Shades / 5 && area > 0.03f) draws.Add((h.Renderer, by[k], submesh));
        }
    }
}
