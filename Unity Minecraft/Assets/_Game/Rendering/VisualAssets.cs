using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Astra
{
    /// <summary>All pixels and meshes are authored procedurally here, with no external game assets.</summary>
    public static class VisualAssets
    {
        const int Tile = 16, Stride = 18;
        static int grid;
        public static Texture2D Atlas { get; private set; }
        public static Texture2D EmissionAtlas { get; private set; }
        public static Material VoxelMaterial { get; private set; }
        public static Material FluidMaterial { get; private set; }
        public static Material EffectMaterial { get; private set; }
        static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> heldMeshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Texture2D> ui = new Dictionary<string, Texture2D>();
        static bool ready;
        static Color[] tilePixels;
        static int Hash(string s) { unchecked { int h = 12317; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; } }
        static float Noise(int x, int y, int seed)
        { unchecked { uint n = (uint)(x * 374761393 + y * 668265263 + seed * 69069); n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 65535) / 65535f; } }
        static Color Shade(Color c, float factor) { return new Color(Mathf.Clamp01(c.r * factor), Mathf.Clamp01(c.g * factor), Mathf.Clamp01(c.b * factor), c.a); }
        static Texture2D Tex(int w, int h, string name) { return new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, hideFlags = HideFlags.DontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, anisoLevel = 0 }; }
        static Material MaterialFor(string name, Texture2D texture, bool transparent = false)
        {
            var shader = Shader.Find("Astra/PixelVoxel");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var m = new Material(shader) { name = name, hideFlags = HideFlags.DontSave };
            m.SetTexture("_BaseMap", texture); m.SetTexture("_MainTex", texture); m.mainTexture = texture;
            m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", (float)CullMode.Off);
            if (transparent)
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
                m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent");
            }
            return m;
        }
        public static void Initialize()
        {
            if (ready && Atlas != null && VoxelMaterial != null && FluidMaterial != null) return; ready = true; Catalog.Initialize();
            grid = Mathf.CeilToInt(Mathf.Sqrt(Catalog.Blocks.Count * 3)); int size = grid * Stride;
            Atlas = Tex(size, size, "Astra Original 16 Pixel Block Atlas"); EmissionAtlas = Tex(size, size, "Astra Emission Atlas");
            var pixels = new Color32[size * size]; var emission = new Color32[size * size];
            foreach (var b in Catalog.Blocks) for (int f = 0; f < 3; f++)
            {
                int index = b.Id * 3 + f, ox = index % grid * Stride, oy = index / grid * Stride;
                tilePixels = BuildTile(b, f);
                Color fx = b.Emission > 0 ? new Color(b.Emission / 15f, b.Emission / 15f, b.Emission / 15f, b.Fluid || b.Key.Contains("portal") || b.Key == "fire" ? 1 : .2f) : new Color(0, 0, 0, b.Fluid ? 1 : 0);
                for (int y = 0; y < Stride; y++) for (int x = 0; x < Stride; x++)
                { int at = (oy + y) * size + ox + x; pixels[at] = tilePixels[Mathf.Clamp(y - 1, 0, 15) * 16 + Mathf.Clamp(x - 1, 0, 15)]; emission[at] = fx; }
            }
            Atlas.SetPixels32(pixels); Atlas.Apply(false, false); EmissionAtlas.SetPixels32(emission); EmissionAtlas.Apply(false, false);
            VoxelMaterial = MaterialFor("Astra Cutout Voxel Atlas", Atlas); VoxelMaterial.SetTexture("_EmissionMap", EmissionAtlas);
            FluidMaterial = MaterialFor("Astra Translucent Fluid Atlas", Atlas, true); FluidMaterial.SetTexture("_EmissionMap", EmissionAtlas);
            var particle = Tex(8, 8, "Astra Pixel Spark"); var pp = new Color[64]; for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) pp[y * 8 + x] = x > 0 && x < 7 && y > 0 && y < 7 ? Color.white : Color.clear; particle.SetPixels(pp); particle.Apply();
            EffectMaterial = MaterialFor("Astra Particle", particle, true);
        }
        public static Rect UV(ushort block, int face)
        {
            Initialize(); int i = block * 3 + (face == 2 ? 1 : face == 3 ? 2 : 0); float w = Atlas.width;
            return new Rect((i % grid * Stride + 1.05f) / w, (i / grid * Stride + 1.05f) / w, 15.9f / w, 15.9f / w);
        }
        static Color[] BuildTile(BlockDef b, int face)
        {
            var p = new Color[256]; string k = b.Key; int seed = Hash(k); Color basis = b.Color;
            bool log = k.EndsWith("_log") || k.EndsWith("_stem") || k.EndsWith("_wood");
            bool planks = k.Contains("planks") || Array.Exists(Catalog.WoodTypes, w => k.StartsWith(w + "_") && !k.Contains("leaves") && !k.Contains("sapling"));
            bool bricks = k.Contains("bricks") || k.Contains("tiles") || k.Contains("purpur");
            bool leaves = k.EndsWith("leaves") || k.EndsWith("wart_block");
            bool grass = k == "grass_block" || k == "podzol" || k == "mycelium" || k.EndsWith("nylium");
            bool glass = k.Contains("glass") || k.Contains("ice");
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
            {
                float n = Noise(x, y, seed), broad = Noise(x / 2, y / 2, seed + 22), shade = .84f + n * .28f + (broad - .5f) * .12f;
                Color c = Shade(basis, shade);
                if (k == "air") c = Color.clear;
                else if (grass)
                {
                    if (face == 2) c = Shade(Catalog.Hex("876340"), shade);
                    else if (face == 0 && y < 12 - (int)(Noise(x / 2, 3, seed) * 3)) c = Shade(Catalog.Hex(k.EndsWith("nylium") ? "844638" : "886140"), shade);
                    else c = Shade(basis, .78f + n * .36f);
                }
                else if (k.Contains("_ore"))
                {
                    Color rock = Catalog.Hex(k.StartsWith("nether") ? "804A40" : k.StartsWith("deepslate") ? "4A5056" : "858984");
                    bool vein = Noise(x / 3, y / 3, seed + 3) > .65f && Noise(x, y, seed + 1) > .25f;
                    c = vein ? Shade(basis, .8f + n * .38f + (x % 3 == 0 ? .18f : 0)) : Shade(rock, shade);
                }
                else if (log)
                {
                    if (face > 0)
                    {
                        float ring = Mathf.Max(Mathf.Abs(x - 7.5f), Mathf.Abs(y - 7.5f));
                        c = Shade(basis, (int)ring % 3 == 0 ? .66f + n * .1f : 1.06f + n * .11f);
                        if (x == 0 || y == 0 || x == 15 || y == 15) c = Shade(basis, .43f);
                    }
                    else
                    {
                        float grain = Noise(x / 2, y / 6, seed + 8);
                        c = Shade(basis, k.StartsWith("stripped_") ? .86f + grain * .24f : .47f + grain * .38f);
                        if (k.Contains("birch") && !k.StartsWith("stripped")) c = Noise(x / 3, y, seed) > .80f ? Shade(Catalog.Hex("4B453A"), shade) : Shade(Catalog.Hex("DCD8BA"), shade);
                        if (x % 4 == 0 && n > .3f) c = Shade(c, .74f);
                    }
                }
                else if (planks && !k.Contains("door") && !k.Contains("fence") && !k.Contains("button"))
                {
                    int seam = y % 4; c = Shade(basis, seam == 0 ? .60f : .90f + n * .19f);
                    if ((x + (y / 4 % 2) * 7) % 16 == 0) c = Shade(c, .66f);
                    if (seam == 1 && x % 5 < 3) c = Shade(c, 1.08f);
                }
                else if (bricks)
                {
                    int row = y / 4; bool mortar = y % 4 == 0 || (x + row % 2 * 4) % 8 == 0;
                    c = Shade(basis, mortar ? .58f + n * .1f : .83f + Noise((x + row % 2 * 4) / 8, row, seed) * .32f + n * .08f);
                    if (y % 4 == 3 && !mortar) c = Shade(c, 1.11f);
                    if (k.Contains("mossy") && Noise(x / 2, y / 2, seed + 12) > .65f) c = Shade(Catalog.Hex("577046"), shade);
                }
                else if (k.Contains("cobble") || k.Contains("blackstone") || k == "bedrock" || k == "netherrack")
                {
                    int sy = y / 4, sx = (x + (sy % 2) * 2) / 5; float cell = Noise(sx, sy, seed);
                    c = Shade(basis, .69f + cell * .44f + n * .14f);
                    if ((x + (sy % 2) * 2) % 5 == 0 || y % 4 == 0) c = Shade(c, .68f);
                }
                else if (leaves)
                {
                    float cluster = Noise(x / 2, y / 2, seed); c = Shade(basis, .58f + cluster * .62f + n * .2f);
                    if (k.EndsWith("leaves") && cluster < .12f && n < .7f) c.a = 0;
                    if (k.Contains("cherry") && n > .75f) c = Shade(Catalog.Hex("F0C1DA"), shade);
                }
                else if (glass)
                {
                    c = Shade(basis, .82f + n * .14f); bool edge = x == 0 || y == 0 || x == 15 || y == 15;
                    if (k.Contains("glass")) { c.a = edge || (x - y == 4 && x < 11) || (x - y == 6 && x < 13) ? .85f : .08f; if (edge) c = Shade(c, 1.14f); }
                    else { c.a = k == "ice" ? .65f : 1; if ((x + y) % 9 < 2) c = Shade(c, 1.16f); }
                }
                else if (b.Fluid)
                {
                    float wave = Mathf.Sin(x * .9f + Mathf.Sin(y * .8f)) * .12f + Mathf.Cos(y * .6f) * .08f;
                    c = Shade(basis, .8f + n * .20f + wave); c.a = k == "water" ? .66f : 1;
                    if (k == "lava" && n > .8f) c = Catalog.Hex("FFD050");
                }
                else if (k.Contains("portal") || k == "end_gateway")
                {
                    if (k.Contains("frame"))
                    {
                        c = Shade(basis, x < 2 || y < 2 || x > 13 || y > 13 ? .60f : shade);
                        if (face == 1 && x > 4 && x < 11 && y > 4 && y < 11) c = k.EndsWith("eye") ? Catalog.Hex("19332C") : Catalog.Hex("425D4D");
                        if (face == 1 && k.EndsWith("eye") && x > 6 && x < 9 && y > 5 && y < 10) c = Catalog.Hex("B9C980");
                    }
                    else if (k == "nether_portal") c = Shade(basis, .5f + .7f * Mathf.Abs(Mathf.Sin((x * x + y * y) * .067f + n)));
                    else c = n > .975f ? Catalog.Hex("9FDFBC") : Shade(basis, .25f + n * .5f);
                }
                else if (k.Contains("chest") || k == "barrel")
                {
                    bool border = x < 2 || x > 13 || y < 2 || y > 13 || y == 10;
                    c = Shade(basis, border ? .48f + n * .1f : .84f + n * .20f);
                    if (face == 0 && x >= 7 && x <= 9 && y >= 7 && y <= 11) c = Shade(Catalog.Hex("D6C48A"), shade);
                }
                else if (k.Contains("furnace") || k == "smoker" || k == "dispenser" || k == "dropper" || k == "observer")
                {
                    c = Shade(basis, x == 0 || y == 0 || x == 15 || y == 15 ? .64f : shade);
                    if (face == 0 && x > 3 && x < 12 && ((y > 2 && y < 7) || (y > 9 && y < 13))) c = Shade(Catalog.Hex("34383B"), .6f + n * .5f);
                    if (face == 0 && y == 3 && x > 4 && x < 11 && k.Contains("furnace")) c = Catalog.Hex("87673F");
                }
                else if (k == "crafting_table")
                {
                    if (face == 1) c = Shade(basis, x % 5 == 0 || y % 5 == 0 || x == 15 || y == 15 ? .45f : shade);
                    else if (face == 0) { c = Shade(basis, x < 2 || x > 13 || y < 3 || y > 12 ? .50f : .95f); if (x == 4 && y > 4 && y < 11 || y == 10 && x > 3 && x < 8) c = Catalog.Hex("554637"); }
                }
                else if (k.Contains("bookshelf"))
                {
                    if (face == 0 && y > 1 && y < 14 && y != 7 && y != 8) c = Shade(Catalog.Hex(Catalog.DyeHex[(x / 2 + y / 8 * 3) % 16]), .72f + n * .3f);
                    if (x % 3 == 0 && face == 0) c = Shade(c, .7f);
                }
                else if (k == "tnt")
                {
                    c = Shade(basis, x % 4 == 0 ? .63f : .84f + n * .2f);
                    if (face == 0 && y >= 5 && y <= 10)
                    {
                        c = Catalog.Hex("E4D9BE");
                        bool ink = y == 9 && (x >= 1 && x <= 4 || x >= 11 && x <= 14) || y >= 6 && y <= 9 && (x == 2 || x == 12 || x == 6 || x == 9) || x == 7 && y == 8 || x == 8 && y == 7;
                        if (ink) c = Catalog.Hex("544539");
                    }
                    if (face == 1 && x >= 6 && x <= 9 && y >= 6 && y <= 9) c = Catalog.Hex("514A3D");
                }
                else if (k.Contains("door"))
                {
                    c = Shade(basis, x % 8 == 0 || y % 8 == 0 ? .6f : shade);
                    if (x > 3 && x < 12 && y > 8 && y < 14) c.a = 0;
                    if (x == 12 && y == 6) c = Catalog.Hex("DBC17B");
                }
                else if (k.Contains("wool") || k.Contains("carpet")) c = Shade(basis, .82f + (x % 2 == y % 2 ? .13f : 0) + n * .12f);
                else if (k.Contains("concrete") && !k.Contains("powder")) c = Shade(basis, .95f + n * .08f);
                else if (k.Contains("glazed")) c = Shade(basis, (x + y) % 8 < 2 || Mathf.Abs(x - y) < 2 ? .55f : 1.05f + n * .1f);
                else if (k.Contains("bed")) { c = face == 1 && y > 11 ? Shade(Catalog.Hex("E2DDCD"), shade) : Shade(basis, shade); if (face == 0 && y < 5) c = Shade(Catalog.Hex("A68857"), shade); }
                else if (k.Contains("lamp") || k.Contains("glowstone") || k.Contains("shroomlight")) c = Shade(basis, Noise(x / 3, y / 3, seed) > .4f ? .95f + n * .28f : .52f + n * .1f);
                else if (k == "pumpkin" || k.Contains("lantern") || k == "melon" || k == "cactus")
                { c = Shade(basis, x % 4 == 0 ? .67f : shade); if (face == 1 && x > 6 && x < 10 && y > 6 && y < 10) c = Catalog.Hex("6D7240"); }
                else if (k.Contains("skull"))
                {
                    if (face == 0 && (y >= 8 && y <= 10 && (x >= 3 && x <= 5 || x >= 10 && x <= 12) || y >= 3 && y <= 5 && x >= 5 && x <= 10)) c = Shade(basis, .18f);
                }
                else if (k.Contains("obsidian")) { c = Shade(basis, .65f + Noise(x / 3, y / 3, seed) * .6f); if (n > .95f) c = Shade(basis, 1.45f); }
                else if (k == "farmland") c = Shade(basis, x % 4 == 0 ? .52f : shade);
                else if (k.Contains("_block") && (k.Contains("iron") || k.Contains("diamond") || k.Contains("gold") || k.Contains("copper") || k.Contains("emerald")))
                { c = Shade(basis, x == 0 || y == 0 ? .60f : x == 15 || y == 15 ? 1.12f : .92f + n * .12f); }
                if (b.Shape == "cross") c = PlantPixel(b, x, y, seed);
                if (b.Shape == "rail") { bool metal = x == 3 || x == 4 || x == 11 || x == 12; c = metal ? Shade(basis, 1.1f) : y % 5 < 2 ? Catalog.Hex("88704B") : Color.clear; }
                if (b.Shape == "wire") c = x >= 6 && x <= 9 || y >= 6 && y <= 9 ? Shade(basis, shade) : Color.clear;
                if (k == "ladder") c = x == 3 || x == 4 || x == 11 || x == 12 || y % 5 < 2 && x > 3 && x < 12 ? Shade(basis, shade) : Color.clear;
                if (k == "spawner" || k == "trial_spawner" || k.EndsWith("grate") || k.EndsWith("bars") || k == "chain" || k.EndsWith("_chain")) c = x % 5 == 0 || y % 5 == 0 ? Shade(basis, shade) : Color.clear;
                if (b.Shape == "torch") { c = x >= 6 && x <= 9 && y < 12 ? Shade(Catalog.Hex("9C774B"), shade) : Color.clear; if (x >= 5 && x <= 10 && y >= 10 && y <= 14) c = Shade(basis, .85f + n * .4f); }
                if (k == "fire") { float height = 9 + Noise(x / 3, 0, seed) * 6; c = y < height && (x % 4 < 2 || y < 8) ? Shade(basis, .8f + n * .45f) : Color.clear; }
                p[y * 16 + x] = c;
            }
            return p;
        }
        static Color PlantPixel(BlockDef b, int x, int y, int seed)
        {
            string k = b.Key; float n = Noise(x, y, seed); Color green = Catalog.Hex("578942");
            bool flower = k.Contains("tulip") || k == "poppy" || k == "dandelion" || k == "blue_orchid" || k == "allium" || k == "azure_bluet" || k == "oxeye_daisy" || k == "cornflower" || k.Contains("rose") || k == "peony" || k == "lilac" || k == "sunflower";
            if (flower)
            { if (y >= 9 && y <= 13 && x >= 5 && x <= 10 && (x >= 6 && x <= 9 || y >= 10 && y <= 12)) return Shade(b.Color, .85f + n * .25f); return x == 7 && y < 10 || y == 4 && x >= 4 && x <= 7 || y == 7 && x >= 7 && x <= 10 ? Shade(green, .8f + n * .3f) : Color.clear; }
            if (k.Contains("mushroom") || k.Contains("fungus")) return y >= 5 && y <= 10 && x >= 2 && x <= 13 && Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 8) < 8 ? Shade(b.Color, n > .85f ? 1.5f : .85f + n * .15f) : x >= 6 && x <= 9 && y < 7 ? Catalog.Hex("CFC1A2") : Color.clear;
            if (k == "sulfur_spike" || k == "pointed_dripstone") return Mathf.Abs(x - 7.5f) < (16 - y) * .32f ? Shade(b.Color, .7f + n * .4f) : Color.clear;
            if (k == "bamboo" || k == "sugar_cane") return x >= 6 && x <= 9 || k == "sugar_cane" && (x == 2 || x == 13) || y % 5 == 0 && x >= 4 && x <= 11 ? Shade(b.Color, y % 5 == 0 ? .7f : .85f + n * .25f) : Color.clear;
            if (k.Contains("chorus")) return x >= 6 && x <= 9 || y >= 6 && y <= 9 && x >= 2 && x <= 13 ? Shade(b.Color, .8f + n * .3f) : Color.clear;
            if (k.EndsWith("sapling")) return x >= 7 && x <= 8 && y < 8 ? Catalog.Hex("8C6F43") : y >= 5 && y <= 14 && Mathf.Abs(x - 7.5f) < 6 - Mathf.Abs(y - 10) * .65f && n > .16f ? Shade(b.Color, .65f + n * .5f) : Color.clear;
            int height = 7 + (int)(Noise(x / 2, 0, seed) * 9); bool blade = y < height && (x % 3 == 1 || y % 4 == 0 && x % 3 == 2);
            if (k.EndsWith("_0") || k.EndsWith("_crop")) blade = blade && y < 7;
            return blade ? Shade(b.Color, .65f + n * .45f) : Color.clear;
        }
        public static Material PixelMaterial(string key, Color color)
        {
            Initialize(); string cache = key + "_" + ColorUtility.ToHtmlStringRGBA(color);
            if (materials.TryGetValue(cache, out var mat) && mat != null) return mat;
            Texture2D t = Tex(16, 16, "Pixel " + cache); Color[] p = new Color[256]; int seed = Hash(key);
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
            {
                float n = Noise(x, y, seed); Color c = Shade(color, .88f + n * .22f);
                if (key.Contains("cow") || key.Contains("panda") || key.Contains("horse")) c = Noise(x / 3, y / 3, seed + 3) > .65f ? Shade(color, .44f) : c;
                if (key.Contains("skeleton") && y % 5 == 0) c = Shade(c, .72f);
                if (key.Contains("creeper") && Noise(x / 2, y / 2, seed) > .7f) c = Shade(c, .60f);
                if (key.Contains("wing") && x % 4 == 0) c = Shade(c, .62f);
                if (key.Contains("face"))
                {
                    bool eye = y >= 8 && y <= 10 && (x >= 3 && x <= 5 || x >= 10 && x <= 12);
                    if (eye) c = key.Contains("enderman") || key.Contains("dragon") ? Catalog.Hex("C594EE") : Catalog.Hex("262B28");
                    if (y >= 3 && y <= 4 && x >= 6 && x <= 9) c = Shade(color, .37f);
                }
                p[y * 16 + x] = c;
            }
            t.SetPixels(p); t.Apply(); mat = MaterialFor("Pixel " + cache, t, color.a < .95f); materials[cache] = mat; return mat;
        }
        public static Texture2D Icon(string id)
        {
            Initialize(); if (string.IsNullOrEmpty(id)) return null;
            if (icons.TryGetValue(id, out var cached) && cached != null) return cached;
            var item = Catalog.Item(id); if (item == null) return null;
            var t = Tex(32, 32, "Icon " + id); Color[] pixels = new Color[1024];
            if (item.Block != 0 && Catalog.Block(item.Block).Shape == "cube")
            {
                var b = Catalog.Block(item.Block); Color[] side = BuildTile(b, 0), top = BuildTile(b, 1);
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    float u = ((31 - y) / 8f + (x - 16) / 14f) * .5f, v = ((31 - y) / 8f - (x - 16) / 14f) * .5f;
                    Color c = Color.clear;
                    if (u >= 0 && v >= 0 && u <= 1 && v <= 1) c = top[Mathf.Clamp((int)(v * 15), 0, 15) * 16 + Mathf.Clamp((int)(u * 15), 0, 15)];
                    else
                    {
                        u = (x - 2) / 14f; v = (23 - 8 * u - y) / 14f;
                        if (u >= 0 && v >= 0 && u <= 1 && v <= 1) c = Shade(side[Mathf.Clamp(15 - (int)(v * 15), 0, 15) * 16 + Mathf.Clamp((int)(u * 15), 0, 15)], .71f);
                        else { u = (x - 16) / 14f; v = (15 + 8 * u - y) / 14f; if (u >= 0 && v >= 0 && u <= 1 && v <= 1) c = Shade(side[Mathf.Clamp(15 - (int)(v * 15), 0, 15) * 16 + Mathf.Clamp((int)(u * 15), 0, 15)], .87f); }
                    }
                    pixels[y * 32 + x] = c;
                }
            }
            else
            {
                Color[] raw = item.Block != 0 ? BuildTile(Catalog.Block(item.Block), 0) : ItemPixels(item);
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) pixels[y * 32 + x] = raw[(y / 2) * 16 + x / 2];
            }
            t.SetPixels(pixels); t.Apply(false, false); icons[id] = t; return t;
        }
        static Color[] ItemPixels(ItemDef item)
        {
            Color[] p = new Color[256]; string k = item.Key; Color c = item.Color; Color dark = Shade(c, .48f), shine = Shade(c, 1.2f), handle = Catalog.Hex("9C7848"); int seed = Hash(k);
            void Pixel(int x, int y, Color col) { if (x >= 0 && x < 16 && y >= 0 && y < 16) p[y * 16 + x] = col; }
            void Box(int x, int y, int w, int h, Color col) { for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++) Pixel(xx, yy, col); }
            void Line(int x0, int y0, int x1, int y1, Color col, int width = 1)
            { int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)); for (int i = 0; i <= steps; i++) { float f = steps == 0 ? 0 : (float)i / steps; Box(Mathf.RoundToInt(Mathf.Lerp(x0, x1, f)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, f)), width, width, col); } }
            string tool = item.Tool ?? "";
            if (tool == "sword" || tool == "spear" || k == "trident")
            {
                Line(2, 1, 6, 5, Shade(handle, .6f), 2); Line(3, 2, 6, 5, handle);
                if (tool == "spear") { Line(2, 1, 12, 11, handle, 2); Line(11, 10, 14, 13, dark, 2); Line(12, 11, 14, 13, c); Pixel(14, 14, shine); }
                else if (k == "trident") { Line(3, 2, 11, 10, c, 2); Line(8, 12, 12, 8, dark, 2); Line(8, 12, 10, 14, c); Line(12, 8, 14, 10, c); Line(11, 11, 14, 14, shine); }
                else { Line(5, 4, 13, 12, dark, 3); Line(6, 5, 14, 13, c, 2); Line(7, 6, 14, 13, shine); Line(3, 7, 8, 2, dark, 2); Line(3, 8, 8, 3, c); }
            }
            else if (tool == "pickaxe" || tool == "axe" || tool == "shovel" || tool == "hoe")
            {
                Line(2, 1, 10, 9, Shade(handle, .56f), 2); Line(3, 2, 10, 9, handle);
                if (tool == "pickaxe") { Line(5, 12, 11, 12, dark, 2); Line(11, 12, 14, 8, dark, 2); Line(4, 11, 7, 14, c, 2); Line(7, 13, 12, 12, c); Line(12, 12, 14, 9, shine); }
                else if (tool == "axe") { Box(7, 8, 7, 6, dark); Box(7, 10, 6, 4, c); Box(10, 8, 4, 4, c); Line(12, 8, 14, 11, shine); }
                else if (tool == "hoe") { Line(6, 13, 12, 11, dark, 2); Line(7, 14, 12, 12, c, 2); Line(12, 11, 14, 9, c); }
                else { Line(8, 8, 12, 12, dark, 4); Line(9, 9, 13, 13, c, 2); Line(10, 10, 13, 13, shine); }
            }
            else if (k == "bow" || k == "crossbow" || k == "fishing_rod")
            {
                if (k == "bow") { Line(5, 1, 10, 5, handle, 2); Line(10, 5, 10, 9, handle, 2); Line(10, 9, 5, 14, handle, 2); Line(5, 2, 5, 14, Catalog.Hex("DBD6BB")); }
                else if (k == "crossbow") { Line(3, 2, 11, 10, dark, 3); Line(4, 3, 12, 11, handle, 2); Line(3, 12, 12, 3, c, 2); Line(3, 12, 14, 11, Catalog.Hex("D8D4C6")); Line(14, 11, 12, 3, Catalog.Hex("D8D4C6")); }
                else { Line(2, 1, 11, 14, dark, 2); Line(3, 2, 11, 14, handle); Line(12, 14, 13, 4, Catalog.Hex("D4D3C2")); Box(11, 3, 3, 1, Catalog.Hex("999F9E")); }
            }
            else if (k == "shield")
            { for (int y = 2; y < 15; y++) for (int x = 2; x < 14; x++) if (y > 5 || Mathf.Abs(x - 7.5f) < y + .5f) Pixel(x, y, x == 2 || x == 13 || y == 14 || y == 2 ? Catalog.Hex("999F9C") : x % 4 == 1 ? dark : c); }
            else if (k == "elytra")
            {
                // Paired folded wings, with scalloped tips and a visible central harness.
                for (int y = 2; y <= 14; y++) for (int x = 1; x <= 14; x++)
                {
                    float fromCenter = Mathf.Abs(x - 7.5f); float span = 1.4f + (14 - y) * .40f;
                    bool wing = fromCenter >= 1 && fromCenter <= span && y >= 2 + (int)(fromCenter * .6f);
                    if (wing) Pixel(x, y, Shade(c, .66f + y * .025f + (x < 8 ? .12f : 0)));
                    if (wing && (x + y) % 5 == 0) Pixel(x, y, dark);
                }
                Line(6, 13, 2, 6, shine); Line(9, 13, 13, 6, c);
                Box(7, 8, 2, 7, Catalog.Hex("80717E")); Box(6, 13, 4, 2, Catalog.Hex("B8AFBA"));
            }
            else if (!string.IsNullOrEmpty(item.ArmorSlot))
            {
                if (item.ArmorSlot == "helmet") { Box(3, 6, 10, 7, dark); Box(4, 7, 8, 5, c); Box(5, 5, 6, 5, Color.clear); Box(4, 12, 8, 1, shine); }
                else if (item.ArmorSlot == "chestplate") { Box(4, 3, 8, 10, dark); Box(2, 9, 12, 5, c); Box(5, 4, 6, 8, c); Box(6, 12, 4, 3, Color.clear); Box(5, 7, 2, 5, shine); }
                else if (item.ArmorSlot == "leggings") { Box(3, 2, 4, 12, c); Box(9, 2, 4, 12, c); Box(3, 10, 10, 4, dark); Box(4, 11, 8, 2, shine); }
                else { Box(2, 3, 5, 9, c); Box(9, 3, 5, 9, c); Box(1, 2, 6, 3, dark); Box(9, 2, 6, 3, dark); Box(2, 4, 2, 7, shine); Box(10, 4, 2, 7, shine); }
            }
            else if (k.EndsWith("spawn_egg") || k == "egg")
            { for (int y = 1; y < 15; y++) for (int x = 2; x < 14; x++) { float dx = (x - 7.5f) / (y > 9 ? 4.3f : 5.4f), dy = (y - 7) / 6.6f; if (dx * dx + dy * dy < 1) Pixel(x, y, Noise(x / 2, y / 2, seed) > .64f ? dark : Shade(c, .83f + (15 - x) * .023f)); } }
            else if (k.Contains("bucket"))
            { Line(3, 12, 12, 12, Catalog.Hex("DCE0D8"), 2); Line(3, 11, 5, 3, Catalog.Hex("8F9896"), 2); Line(12, 11, 10, 3, Catalog.Hex("C2CBC5"), 2); Box(5, 2, 6, 2, Catalog.Hex("8F9896")); Box(5, 5, 6, 7, k == "bucket" ? Catalog.Hex("535E61") : c); }
            else if (k.Contains("potion") || k.Contains("bottle"))
            { Box(6, 11, 4, 4, Catalog.Hex("B4B9AE")); Box(5, 13, 6, 2, handle); Box(3, 3, 10, 8, Catalog.Hex("BBCEC9")); Box(4, 2, 8, 8, c); Box(5, 8, 2, 3, shine); Box(6, 11, 4, 2, Catalog.Hex("BFCFCD")); }
            else if (k.Contains("ingot") || k == "brick" || k == "nether_brick")
            { Box(2, 5, 12, 6, dark); Box(3, 7, 10, 5, c); Box(4, 11, 8, 1, shine); Box(2, 6, 11, 2, c); }
            else if (k == "stick" || k == "blaze_rod" || k == "breeze_rod" || k == "bone" || k == "arrow")
            { Line(3, 2, 12, 11, dark, 2); Line(4, 3, 13, 12, c); if (k == "arrow") { Line(10, 13, 14, 13, c); Line(14, 9, 14, 13, c); } }
            else if (k == "flint_and_steel" || k == "shears")
            { Line(3, 3, 11, 12, c, 2); Line(5, 12, 12, 3, dark, 2); Box(2, 2, 4, 4, dark); Box(9, 2, 4, 4, c); }
            else if (k.EndsWith("boat") || k.Contains("minecart"))
            { Box(2, 5, 12, 7, dark); Box(3, 6, 10, 5, c); Box(4, 9, 8, 4, Color.clear); Line(1, 7, 5, 3, c, 2); Line(10, 3, 14, 7, c, 2); }
            else if (k == "book" || k.Contains("book"))
            { Box(3, 2, 10, 12, dark); Box(4, 4, 10, 10, c); Box(5, 3, 9, 2, Catalog.Hex("DED6B9")); Box(4, 5, 1, 9, shine); }
            else if (k == "firework_rocket")
            { Line(4, 2, 12, 10, Catalog.Hex("E2D7BD"), 3); Line(5, 3, 13, 11, c); Box(10, 10, 4, 4, c); }
            else
            { for (int y = 2; y < 14; y++) for (int x = 2; x < 14; x++) if (Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f) < (item.Food > 0 ? 9.5f : 8)) Pixel(x, y, Shade(c, .69f + Noise(x, y, seed) * .27f + (15 - x + y) * .009f)); if (item.Food > 0) { Box(7, 13, 2, 2, handle); Box(9, 13, 3, 1, Catalog.Hex("70953F")); } }
            // Crisp one-pixel shadow border is baked into every non-block icon.
            var final = (Color[])p.Clone();
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) if (p[y * 16 + x].a < .1f)
            { if (x < 15 && p[y * 16 + x + 1].a > .5f || y < 15 && p[(y + 1) * 16 + x].a > .5f) final[y * 16 + x] = new Color(.12f, .12f, .14f, 1); }
            return final;
        }
        public static GameObject CreateHeld(string id, Transform parent)
        {
            Initialize(); var def = Catalog.Item(id); if (def == null) return new GameObject("Empty Hand");
            var go = new GameObject("Held " + def.Name); go.transform.SetParent(parent, false);
            Material material;
            if (!heldMeshes.TryGetValue(id, out var mesh) || mesh == null)
            {
                mesh = def.Block != 0 && Catalog.Block(def.Block).Shape != "cross" && Catalog.Block(def.Block).Shape != "torch" && Catalog.Block(def.Block).Shape != "wire" && Catalog.Block(def.Block).Shape != "rail" ? BlockMesh(def.Block) : ExtrudedMesh(def);
                heldMeshes[id] = mesh;
            }
            if (def.Block != 0 && Catalog.Block(def.Block).Shape != "cross" && Catalog.Block(def.Block).Shape != "torch" && Catalog.Block(def.Block).Shape != "wire" && Catalog.Block(def.Block).Shape != "rail") material = Catalog.Block(def.Block).Fluid ? FluidMaterial : VoxelMaterial;
            else
            {
                string key = "held_icon_" + id;
                if (!materials.TryGetValue(key, out material) || material == null) { material = MaterialFor("Held Pixel " + id, Icon(id)); materials[key] = material; }
            }
            go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }
        public static Mesh BlockMesh(ushort id)
        {
            var b = Catalog.Block(id); var verts = new List<Vector3>(); var uv = new List<Vector2>(); var colors = new List<Color>(); var triangles = new List<int>();
            Vector3 size = Vector3.one;
            if (b.Shape == "slab") size.y = .5f; if (b.Shape == "door") size.z = .15f;
            if (b.Shape == "fence") { AppendBox(verts, uv, colors, triangles, new Vector3(0, 0, 0), new Vector3(.25f, 1, .25f), id, null, 1); AppendBox(verts, uv, colors, triangles, new Vector3(0, .22f, 0), new Vector3(1, .15f, .15f), id, null, 1); AppendBox(verts, uv, colors, triangles, new Vector3(0, -.22f, 0), new Vector3(1, .15f, .15f), id, null, 1); }
            else if (b.Shape == "stairs") { AppendBox(verts, uv, colors, triangles, new Vector3(0, -.25f, 0), new Vector3(1, .5f, 1), id, null, 1); AppendBox(verts, uv, colors, triangles, new Vector3(0, .25f, .25f), new Vector3(1, .5f, .5f), id, null, 1); }
            else AppendBox(verts, uv, colors, triangles, Vector3.zero, size, id, null, 1);
            return FinishMesh("Block " + b.Key, verts, uv, colors, triangles);
        }
        static Mesh ExtrudedMesh(ItemDef def)
        {
            Texture2D t = Icon(def.Key); Color[] p = t.GetPixels(); var verts = new List<Vector3>(); var uv = new List<Vector2>(); var colors = new List<Color>(); var triangles = new List<int>();
            float scale = def.Tool == "spear" || def.Key == "trident" ? 1.6f : 1f;
            // Each painted source pixel is a genuine solid prism. Internal prism faces are omitted.
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
            {
                if (p[y * 2 * 32 + x * 2].a < .1f) continue;
                Vector2 sample = new Vector2((x * 2 + 1f) / 32, (y * 2 + 1f) / 32);
                var skip = new bool[6]; skip[0] = x < 15 && p[y * 2 * 32 + (x + 1) * 2].a > .1f; skip[1] = x > 0 && p[y * 2 * 32 + (x - 1) * 2].a > .1f; skip[2] = y < 15 && p[(y + 1) * 2 * 32 + x * 2].a > .1f; skip[3] = y > 0 && p[(y - 1) * 2 * 32 + x * 2].a > .1f;
                AppendBox(verts, uv, colors, triangles, new Vector3((x - 7.5f) / 16 * scale, (y - 7.5f) / 16 * scale, 0), new Vector3(scale / 16, scale / 16, def.Key == "shield" ? .15f : .075f), 0, sample, 1, skip);
            }
            return FinishMesh("Extruded Pixel " + def.Key, verts, uv, colors, triangles);
        }
        static void AppendBox(List<Vector3> v, List<Vector2> uv, List<Color> colors, List<int> t, Vector3 center, Vector3 size, ushort id, Vector2? sample, float shade, bool[] skip = null)
        {
            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            Vector3[] right = { Vector3.back, Vector3.forward, Vector3.right, Vector3.right, Vector3.right, Vector3.left };
            Vector3[] up = { Vector3.up, Vector3.up, Vector3.back, Vector3.forward, Vector3.up, Vector3.up };
            for (int f = 0; f < 6; f++)
            {
                if (skip != null && skip[f]) continue; int start = v.Count; Vector3 normal = normals[f], r = right[f], u = up[f];
                v.Add(center + Vector3.Scale((normal - r - u) * .5f, size)); v.Add(center + Vector3.Scale((normal + r - u) * .5f, size)); v.Add(center + Vector3.Scale((normal + r + u) * .5f, size)); v.Add(center + Vector3.Scale((normal - r + u) * .5f, size));
                Rect rect = sample.HasValue ? new Rect(sample.Value, Vector2.zero) : UV(id, f);
                uv.Add(new Vector2(rect.xMin, rect.yMin)); uv.Add(new Vector2(rect.xMax, rect.yMin)); uv.Add(new Vector2(rect.xMax, rect.yMax)); uv.Add(new Vector2(rect.xMin, rect.yMax));
                Color c = Color.white * shade; c.a = 1; for (int i = 0; i < 4; i++) colors.Add(c);
                t.Add(start); t.Add(start + 1); t.Add(start + 2); t.Add(start); t.Add(start + 2); t.Add(start + 3);
            }
        }
        static Mesh FinishMesh(string name, List<Vector3> v, List<Vector2> uv, List<Color> colors, List<int> t)
        { var m = new Mesh { name = name, hideFlags = HideFlags.DontSave, indexFormat = v.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(colors); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m; }
        public static Texture2D UITexture(string key)
        {
            if (ui.TryGetValue(key, out var t) && t != null) return t; int size = key == "slot" || key == "selected" || key == "button" || key == "panel" ? 24 : 16; t = Tex(size, size, "UI " + key); Color[] p = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                Color c = Color.clear;
                if (key == "crosshair") c = x >= 7 && x <= 8 && y >= 2 && y <= 13 || y >= 7 && y <= 8 && x >= 2 && x <= 13 ? Color.white : Color.clear;
                else if (key == "heart")
                { bool mask = y >= 6 && y <= 11 && (x >= 2 && x <= 6 || x >= 9 && x <= 13) || y >= 3 && y <= 9 && Mathf.Abs(x - 7.5f) < y - 1; if (mask) c = x < 5 && y > 8 ? Catalog.Hex("FF9C8C") : Catalog.Hex("E75045"); }
                else if (key == "hunger") { if (Mathf.Pow((x - 6) / 4f, 2) + Mathf.Pow((y - 9) / 4f, 2) < 1 || x >= 7 && x <= 12 && y >= 3 && y <= 6) c = y > 6 ? Catalog.Hex("BB7C45") : Catalog.Hex("DDD0B2"); }
                else if (key == "armor") { if (x >= 4 && x <= 11 && y >= 3 && y <= 11 || y >= 9 && y <= 12 && x >= 2 && x <= 13) c = x < 7 ? Catalog.Hex("D4E2E3") : Catalog.Hex("8DADBC"); if (x >= 6 && x <= 9 && y >= 11) c = Color.clear; }
                else if (key == "oxygen") { float d = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f)); if (d < 6) c = d > 4 ? Catalog.Hex("98DEEE") : new Color(.34f, .65f, .80f, .5f); }
                else if (key == "xp") c = y == 0 || y == size - 1 ? Catalog.Hex("2D421E") : Catalog.Hex("80B343");
                else
                {
                    bool border = x < 2 || y < 2 || x >= size - 2 || y >= size - 2;
                    bool highlight = x < 2 || y >= size - 2;
                    c = key == "panel" ? Catalog.Hex("C4C0B4") : Catalog.Hex("666B67");
                    if (border) c = key == "selected" ? Catalog.Hex("F4E5BA") : highlight ? Catalog.Hex("CCCFC0") : Catalog.Hex("323E39");
                    else c = Shade(c, .98f + Noise(x, y, Hash(key)) * .035f);
                }
                p[y * size + x] = c;
            }
            t.SetPixels(p); t.Apply(); ui[key] = t; return t;
        }
#if UNITY_EDITOR
        [MenuItem("Tools/Astra Minecraft/Rebuild Generated Assets")]
        public static void RebuildGeneratedAssets() { ExportGeneratedAssets(); }
        public static void ExportGeneratedAssets(string root = "Assets/_Game/Generated")
        {
            Initialize(); Directory.CreateDirectory(root + "/Textures"); Directory.CreateDirectory(root + "/Materials"); Directory.CreateDirectory(root + "/Meshes"); Directory.CreateDirectory(root + "/Items"); Directory.CreateDirectory(root + "/UI");
            SavePNG(Atlas, root + "/Textures/BlockAtlas.png"); SavePNG(EmissionAtlas, root + "/Textures/BlockEmission.png");
            int cols = 32, rows = Mathf.CeilToInt(Catalog.Items.Count / (float)cols); var sheet = Tex(cols * 32, rows * 32, "Astra All Item Icons");
            var allPixels = new Color32[sheet.width * sheet.height];
            for (int i = 0; i < Catalog.Items.Count; i++)
            { Color32[] p = Icon(Catalog.Items[i].Key).GetPixels32(); int ox = i % cols * 32, oy = i / cols * 32; for (int y = 0; y < 32; y++) Array.Copy(p, y * 32, allPixels, (oy + y) * sheet.width + ox, 32); }
            sheet.SetPixels32(allPixels); sheet.Apply(); SavePNG(sheet, root + "/Textures/ItemIcons.png"); UnityEngine.Object.DestroyImmediate(sheet);
            foreach (var key in new[] { "slot", "selected", "panel", "button", "crosshair", "heart", "hunger", "armor", "oxygen", "xp" }) SavePNG(UITexture(key), root + "/UI/" + key + ".png");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "/Textures/BlockAtlas.png"); var fx = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "/Textures/BlockEmission.png");
            foreach (var pair in new[] { new KeyValuePair<string, Material>("Voxel", VoxelMaterial), new KeyValuePair<string, Material>("Fluid", FluidMaterial) })
            {
                string path = root + "/Materials/" + pair.Key + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(pair.Value) { hideFlags = HideFlags.None }; AssetDatabase.CreateAsset(m, path); } else EditorUtility.CopySerialized(pair.Value, m);
                m.hideFlags = HideFlags.None; m.SetTexture("_BaseMap", atlas); m.SetTexture("_MainTex", atlas); m.SetTexture("_EmissionMap", fx); EditorUtility.SetDirty(m);
            }
            var manifest = new System.Text.StringBuilder("# Deterministic generated content\n\nAll art is original, generated by VisualAssets.cs. ItemIcons.png has 32 columns; each icon occupies 32 x 32 pixels, indexed from the bottom-left.\n\nIndex\tItem\tCategory\n");
            for (int i = 0; i < Catalog.Items.Count; i++) manifest.Append(i).Append('\t').Append(Catalog.Items[i].Key).Append('\t').Append(Catalog.Items[i].Category).Append('\n');
            File.WriteAllText(root + "/CONTENT_MANIFEST.md", manifest.ToString());
            File.WriteAllText(root + "/ITEMS_AND_RECIPES.md", Catalog.ReferenceMarkdown());
            foreach (var item in Catalog.Items)
            {
                if (string.IsNullOrEmpty(item.Tool) && string.IsNullOrEmpty(item.ArmorSlot)) continue;
                var go = CreateHeld(item.Key, null); var mesh = go.GetComponent<MeshFilter>().sharedMesh; string meshPath = root + "/Meshes/" + item.Key + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath); if (existing == null) { existing = UnityEngine.Object.Instantiate(mesh); existing.hideFlags = HideFlags.None; AssetDatabase.CreateAsset(existing, meshPath); } else EditorUtility.CopySerialized(mesh, existing);
                existing.hideFlags = HideFlags.None; go.GetComponent<MeshFilter>().sharedMesh = existing;
                string iconPath = root + "/Items/" + item.Key + ".png"; SavePNG(Icon(item.Key), iconPath); AssetDatabase.ImportAsset(iconPath, ImportAssetOptions.ForceSynchronousImport);
                string matPath = root + "/Materials/Item_" + item.Key + ".mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(go.GetComponent<MeshRenderer>().sharedMaterial) { hideFlags = HideFlags.None }; AssetDatabase.CreateAsset(mat, matPath); }
                mat.hideFlags = HideFlags.None; mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath)); mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath));
                go.GetComponent<MeshRenderer>().sharedMaterial = mat; PrefabUtility.SaveAsPrefabAsset(go, root + "/Items/" + item.Key + ".prefab"); UnityEngine.Object.DestroyImmediate(go);
            }
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); Debug.Log("ASTRA_ASSETS blocks=" + Catalog.Blocks.Count + " items=" + Catalog.Items.Count + " recipes=" + Catalog.Recipes.Count);
        }
        static void SavePNG(Texture2D texture, string path)
        {
            File.WriteAllBytes(path, texture.EncodeToPNG()); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null) { importer.textureType = TextureImporterType.Default; importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.alphaIsTransparency = !path.Contains("Emission"); importer.npotScale = TextureImporterNPOTScale.None; importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 4096; importer.isReadable = true; importer.SaveAndReimport(); }
        }
#endif
    }
}
