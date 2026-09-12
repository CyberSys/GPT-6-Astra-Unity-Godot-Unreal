#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace Astra.Editor
{
    /// <summary>Runs real data/art invariants in Unity. Does not require NUnit or a hand-built scene.</summary>
    public static class CatalogValidation
    {
        [MenuItem("Tools/Astra Minecraft/Validate Catalog and Visual Assets")]
        public static void MenuRun() { foreach (var line in Run()) Debug.Log(line); }
        public static string[] Run()
        {
            Catalog.Initialize(); VisualAssets.Initialize();
            var errors = new List<string>(); var report = new List<string>();
            var blockKeys = new HashSet<string>(); var itemKeys = new HashSet<string>();
            for (int i = 0; i < Catalog.Blocks.Count; i++)
            {
                var b = Catalog.Blocks[i];
                if (!blockKeys.Add(b.Key)) errors.Add("Duplicate block: " + b.Key);
                if (b.Id != i || Catalog.B(b.Key) != i) errors.Add("Nonstable block ID: " + b.Key);
                if (b.Id != 0 && Catalog.Item(b.Key)?.Block != b.Id) errors.Add("Block item missing: " + b.Key);
                if (!string.IsNullOrEmpty(b.Drop) && Catalog.Item(b.Drop) == null) errors.Add("Missing block drop: " + b.Key + " -> " + b.Drop);
                for (int f = 0; f < 6; f++)
                { var uv = VisualAssets.UV(b.Id, f); if (uv.xMin < 0 || uv.yMin < 0 || uv.xMax > 1 || uv.yMax > 1 || uv.width <= 0 || uv.height <= 0) errors.Add("Invalid UV: " + b.Key + " face " + f); }
            }
            int iconCount = 0, modelCount = 0;
            foreach (var item in Catalog.Items)
            {
                if (!itemKeys.Add(item.Key)) errors.Add("Duplicate item: " + item.Key);
                if (Catalog.Item(item.Key) != item) errors.Add("Item lookup mismatch: " + item.Key);
                if (item.MaxStack < 1 || item.MaxStack > 64) errors.Add("Invalid stack cap: " + item.Key);
                var icon = VisualAssets.Icon(item.Key);
                if (icon == null || icon.width < 16 || icon.GetPixels32().All(p => p.a < 25)) errors.Add("Empty/unusable icon: " + item.Key); else iconCount++;
                if (icon != null && icon.filterMode != FilterMode.Point) errors.Add("Nonpixel filtered icon: " + item.Key);
                if (!string.IsNullOrEmpty(item.Tool) || !string.IsNullOrEmpty(item.ArmorSlot))
                {
                    GameObject held = null;
                    try
                    {
                        held = VisualAssets.CreateHeld(item.Key, null); var mesh = held.GetComponent<MeshFilter>()?.sharedMesh;
                        if (mesh == null || mesh.vertexCount < 24 || mesh.bounds.size.x < .1f || mesh.bounds.size.y < .1f || mesh.bounds.size.z < .03f) errors.Add("Flat/missing held model: " + item.Key);
                        else modelCount++;
                        var mat = held.GetComponent<MeshRenderer>()?.sharedMaterial;
                        if (mat == null || mat.shader == null || mat.shader.name.Contains("InternalError")) errors.Add("Missing held material: " + item.Key);
                    }
                    catch (Exception e) { errors.Add("Held model exception " + item.Key + ": " + e.Message); }
                    finally { if (held != null) UnityEngine.Object.DestroyImmediate(held); }
                }
            }
            int shaped = 0, shapeless = 0, smelting = 0, smithing = 0;
            foreach (var recipe in Catalog.Recipes)
            {
                if (Catalog.Item(recipe.Output) == null) errors.Add("Missing recipe output: " + recipe.Output);
                if (recipe.Count < 1 || recipe.Count > 64) errors.Add("Invalid recipe output count: " + recipe.Name);
                var ingredients = recipe.Shapeless || recipe.Pattern == null || recipe.Pattern.Length == 0 ? recipe.Ingredients : recipe.Pattern.SelectMany(p => p.Split(' ')).ToArray();
                foreach (string ingredient in ingredients)
                {
                    if (string.IsNullOrEmpty(ingredient) || ingredient == "_" || ingredient == ".") continue;
                    if (ingredient.StartsWith("#")) { if (!Catalog.Items.Any(i => Catalog.Matches(i.Key, ingredient))) errors.Add("Empty ingredient tag: " + recipe.Output + " -> " + ingredient); }
                    else if (Catalog.Item(ingredient) == null) errors.Add("Missing recipe ingredient: " + recipe.Output + " -> " + ingredient);
                }
                if (recipe.Station == "smelting") smelting++;
                else if (recipe.Station == "smithing") smithing++;
                else if (recipe.Shapeless) shapeless++;
                else { shaped++; if (recipe.Pattern.Length > 3 || recipe.Pattern.Any(p => p.Split(' ').Length > 3)) errors.Add("Recipe exceeds 3x3 grid: " + recipe.Name); }
            }
            foreach (var mob in MobDefinitions.Create())
            {
                foreach (string drop in mob.Drops) if (Catalog.Item(drop) == null) errors.Add("Missing mob drop: " + mob.Key + " -> " + drop);
                if (!string.IsNullOrEmpty(mob.Food) && Catalog.Item(mob.Food) == null) errors.Add("Missing mob interaction food: " + mob.Key + " -> " + mob.Food);
                if (mob.Key != "end_crystal" && Catalog.Item(mob.Key + "_spawn_egg")?.Mob != mob.Key) errors.Add("Missing spawn egg: " + mob.Key);
            }
            foreach (string key in new[] { "water_bottle", "nether_wart", "blaze_powder", "glistering_melon_slice", "potion_healing", "potion_regeneration", "potion_strength", "potion_speed", "potion_fire_resistance", "potion_night_vision" }) if (Catalog.Item(key) == null) errors.Add("Brewing UI missing item: " + key);
            foreach (string key in new[] { "wheat_crop", "wheat_ripe", "carrot_crop", "carrot_ripe", "potato_crop", "potato_ripe", "redstone_dust", "redstone_dust_on", "piston_head", "lever_on", "redstone_lamp_on", "end_portal_frame_eye", "nether_portal", "end_portal", "end_gateway" }) if (Catalog.B(key) == 0) errors.Add("Gameplay state block missing: " + key);
            if (Catalog.Item("redstone").Block != Catalog.B("redstone_dust")) errors.Add("Gathered redstone must place circuit dust");
            if (VisualAssets.Atlas.filterMode != FilterMode.Point) errors.Add("Atlas is not point filtered");
            if (VisualAssets.VoxelMaterial.shader == null || VisualAssets.VoxelMaterial.shader.name != "Astra/PixelVoxel") errors.Add("PixelVoxel shader missing or fell back");
            if (errors.Count > 0) throw new InvalidOperationException("ASTRA_CATALOG_VALIDATION_FAILED\n" + string.Join("\n", errors.Distinct()));
            report.Add("ASTRA_CATALOG_VALIDATION_PASS");
            report.Add("Blocks=" + Catalog.Blocks.Count + "; Items=" + Catalog.Items.Count + "; Recipes=" + Catalog.Recipes.Count);
            report.Add("Crafting shaped=" + shaped + "; shapeless=" + shapeless + "; smelting=" + smelting + "; smithing=" + smithing);
            report.Add("Nonempty crisp icons=" + iconCount + "; genuine 3D tool/armor meshes=" + modelCount);
            report.Add("Validated block IDs, item IDs, drops, every recipe dependency/tag, mob loot/eggs/interaction food, gameplay state blocks, UV boundaries and shader selection.");
            return report.ToArray();
        }
    }
}
#endif
