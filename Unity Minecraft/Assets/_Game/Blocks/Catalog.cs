using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Astra
{
    [Serializable] public sealed class BlockDef
    {
        public ushort Id;
        public string Key, Name, Category, Tool, Drop, Shape = "cube";
        public Color Color = Color.white;
        public bool Solid = true, Transparent, Fluid;
        public float Hardness = 1.5f, BlastResistance = 6;
        public int Tier, Emission;
    }
    [Serializable] public sealed class ItemDef
    {
        public string Key, Name, Category, Tool, Mob, ArmorSlot;
        public ushort Block;
        public int Tier, Durability, MaxStack = 64, Food, Armor;
        public float Damage = 1;
        public Color Color = Color.white;
    }
    [Serializable] public sealed class RecipeDef
    {
        public string Name, Output;
        public int Count = 1;
        public string[] Pattern = Array.Empty<string>();
        public bool Shapeless;
        public string Station = "crafting";
        public string[] Ingredients = Array.Empty<string>();
    }

    /// <summary>Stable, ordered registries. Family generation keeps every decorative variant usable.</summary>
    public static class Catalog
    {
        public static readonly List<BlockDef> Blocks = new List<BlockDef>();
        public static readonly List<ItemDef> Items = new List<ItemDef>();
        public static readonly List<RecipeDef> Recipes = new List<RecipeDef>();
        static readonly Dictionary<string, ushort> blockKeys = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, ItemDef> itemKeys = new Dictionary<string, ItemDef>(StringComparer.OrdinalIgnoreCase);
        static bool ready;
        public static readonly string[] WoodTypes = { "oak", "spruce", "birch", "jungle", "acacia", "dark_oak", "mangrove", "cherry", "pale_oak", "bamboo", "crimson", "warped" };
        public static readonly string[] DyeNames = { "white", "orange", "magenta", "light_blue", "yellow", "lime", "pink", "gray", "light_gray", "cyan", "purple", "blue", "brown", "green", "red", "black" };
        public static readonly string[] DyeHex = { "E6E7DC", "D87827", "BA4CAC", "64B4DB", "EBC341", "80B83F", "E78FA9", "46494F", "A0A19C", "278F99", "774CB3", "3754A2", "785135", "557C35", "AA343A", "29292D" };
        public static string Display(string id) { return CultureInfo.InvariantCulture.TextInfo.ToTitleCase((id ?? "").Replace('_', ' ')); }
        public static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out var c); return c; }
        public static ushort B(string key) { Initialize(); return key != null && blockKeys.TryGetValue(key, out ushort id) ? id : (ushort)0; }
        public static BlockDef Block(ushort id) { Initialize(); return Blocks[id < Blocks.Count ? id : 0]; }
        public static ItemDef Item(string key) { Initialize(); return key != null && itemKeys.TryGetValue(key, out var d) ? d : null; }
        public static bool Matches(string itemId, string ingredient)
        {
            if (string.IsNullOrEmpty(ingredient) || ingredient == "_" || ingredient == ".") return string.IsNullOrEmpty(itemId);
            if (string.IsNullOrEmpty(itemId)) return false;
            if (ingredient[0] != '#') return itemId == ingredient;
            switch (ingredient)
            {
                case "#planks": return itemId.EndsWith("_planks");
                case "#logs": return itemId.EndsWith("_log") || itemId.EndsWith("_stem") || itemId == "bamboo_block";
                case "#stone": return itemId == "cobblestone" || itemId == "cobbled_deepslate" || itemId == "blackstone";
                case "#wool": return itemId.EndsWith("_wool");
                case "#sand": return itemId == "sand" || itemId == "red_sand";
                case "#coal":
                case "#coals": return itemId == "coal" || itemId == "charcoal";
                case "#fuel": return itemId == "coal" || itemId == "charcoal" || itemId == "coal_block" || itemId.EndsWith("_planks") || itemId.EndsWith("_log") || itemId == "stick" || itemId == "lava_bucket";
                case "#flowers": return itemId == "poppy" || itemId == "dandelion" || itemId.EndsWith("_tulip") || itemId == "blue_orchid";
            }
            return false;
        }
        public static RecipeDef Smelt(string input)
        {
            Initialize();
            foreach (var r in Recipes) if (r.Station == "smelting" && r.Ingredients.Length > 0 && Matches(input, r.Ingredients[0])) return r;
            return null;
        }
        public static ItemDef RegisterSpawnEgg(string mobKey, string name, Color color)
        {
            Initialize(); var egg = AddItem(mobKey + "_spawn_egg", ColorUtility.ToHtmlStringRGB(color), "Spawn Eggs");
            egg.Mob = mobKey; egg.Name = name + " Spawn Egg"; return egg;
        }
        static BlockDef AddBlock(string key, string color, string category = "Natural", float hardness = 1.5f, string tool = "pickaxe", int tier = 0, string shape = "cube", bool solid = true, bool transparent = false, bool fluid = false, int emission = 0, string drop = null)
        {
            if (blockKeys.TryGetValue(key, out var existing)) return Blocks[existing];
            var b = new BlockDef { Id = (ushort)Blocks.Count, Key = key, Name = Display(key), Category = category, Color = Hex(color), Hardness = hardness, Tool = tool, Tier = tier, Shape = shape, Solid = solid, Transparent = transparent, Fluid = fluid, Emission = emission, Drop = drop ?? key, BlastResistance = hardness < 0 ? 3600000 : hardness * 3 };
            Blocks.Add(b); blockKeys.Add(key, b.Id);
            if (key != "air") AddItem(key, color, category).Block = b.Id;
            return b;
        }
        static ItemDef AddItem(string key, string color = "DFDFD4", string category = "Ingredients", int maxStack = 64)
        {
            if (itemKeys.TryGetValue(key, out var existing)) return existing;
            var d = new ItemDef { Key = key, Name = Display(key), Color = Hex(color), Category = category, MaxStack = maxStack };
            Items.Add(d); itemKeys.Add(key, d); return d;
        }
        static void Shape(string output, int count, params string[] pattern) { Recipes.Add(new RecipeDef { Name = Display(output), Output = output, Count = count, Pattern = pattern }); }
        static void Mix(string output, int count, params string[] ingredients) { Recipes.Add(new RecipeDef { Name = Display(output), Output = output, Count = count, Shapeless = true, Ingredients = ingredients }); }
        static void Smelting(string output, string input) { Recipes.Add(new RecipeDef { Name = "Smelt " + Display(output), Output = output, Station = "smelting", Ingredients = new[] { input } }); }

        public static void Initialize()
        {
            if (ready) return; ready = true;
            AddBlock("air", "FFFFFF", hardness: 0, tool: "", solid: false, transparent: true, drop: "");
            string[] earth = { "grass_block:688C3F", "dirt:896340", "coarse_dirt:79583D", "podzol:715135", "rooted_dirt:8B654B", "mud:534D42", "packed_mud:866645", "farmland:775032", "dirt_path:9B8450", "mycelium:897482", "sand:D8CA8E", "red_sand:B96A39", "gravel:90867E", "clay:929FA8", "snow_block:E6EEF0", "soul_sand:685342", "soul_soil:584537" };
            foreach (string v in earth) { var p = v.Split(':'); AddBlock(p[0], p[1], hardness: .6f, tool: "shovel"); }
            AddBlock("snow", "E6EEF0", hardness: .1f, tool: "shovel", shape: "slab", solid: false, transparent: true);
            string[] stones = { "stone:87898A", "cobblestone:777D7C", "deepslate:474D53", "cobbled_deepslate:454A51", "granite:AA7563", "diorite:C7C7BD", "andesite:8C9393", "tuff:737D6B", "calcite:DDD6C3", "dripstone_block:96735F", "netherrack:844638", "blackstone:36333D", "basalt:53565D", "smooth_basalt:5A5C61", "end_stone:D9DCA4", "sulfur:D4B647", "potent_sulfur:ECD02E", "cinnabar:B5433A" };
            foreach (string v in stones) { var p = v.Split(':'); AddBlock(p[0], p[1], hardness: p[0].Contains("deep") ? 3 : 1.5f, tier: 1); }
            Blocks[blockKeys["stone"]].Drop = "cobblestone";
            Blocks[blockKeys["deepslate"]].Drop = "cobbled_deepslate";
            AddBlock("bedrock", "37363A", hardness: -1, tier: 9);
            AddBlock("obsidian", "30283F", hardness: 20, tier: 4).BlastResistance = 1200;
            AddBlock("crying_obsidian", "493369", hardness: 20, tier: 4, emission: 8).BlastResistance = 1200;
            foreach (var v in new[] { "ice:A4D5E9", "packed_ice:8EBCDA", "blue_ice:629CD3" }) { var p = v.Split(':'); AddBlock(p[0], p[1], hardness: .5f, transparent: p[0] == "ice"); }
            AddBlock("water", "326CBE", hardness: 100, tool: "", solid: false, transparent: true, fluid: true, drop: "");
            AddBlock("lava", "F58122", hardness: 100, tool: "", solid: false, transparent: true, fluid: true, emission: 15, drop: "");
            AddBlock("nether_portal", "9746D5", "Functional", 100, "", shape: "door", solid: false, transparent: true, emission: 11, drop: "");
            AddBlock("end_portal", "132F38", "Functional", -1, "", shape: "slab", solid: false, transparent: true, emission: 15, drop: "");
            AddBlock("end_gateway", "1C393C", "Functional", -1, "", solid: false, transparent: true, emission: 15, drop: "");
            AddBlock("end_portal_frame", "799A80", "Functional", -1);
            AddBlock("end_portal_frame_eye", "638D72", "Functional", -1, emission: 6, drop: "end_portal_frame");
            AddBlock("fire", "FBA531", "Functional", 0, "", shape: "cross", solid: false, transparent: true, emission: 15, drop: "");
            Resources(); Woods(); Masonry(); Plants(); Colors(); Functional(); Equipment(); Ingredients(); Food(); RecipesBasic(); IntegrationBlocks();
        }
        static void Resources()
        {
            string[] names = { "coal", "copper", "iron", "gold", "redstone", "lapis", "diamond", "emerald" };
            string[] colors = { "303237", "BC7651", "C5BCA5", "E9BC3E", "B33232", "3E65B3", "50D2C1", "3DC16C" };
            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i], col = colors[i]; int tier = i == 6 || i == 7 || i == 3 || i == 4 ? 3 : i == 2 || i == 1 || i == 5 ? 2 : 1;
                string drop = n == "iron" || n == "gold" || n == "copper" ? "raw_" + n : n == "lapis" ? "lapis_lazuli" : n;
                AddBlock(n + "_ore", col, hardness: 3, tier: tier, drop: drop);
                AddBlock("deepslate_" + n + "_ore", col, hardness: 4.5f, tier: tier, drop: drop);
                AddBlock(n + "_block", col, "Building", 5, tier: tier, emission: n == "redstone" ? 3 : 0);
                AddItem(drop, col);
                string resource = n == "iron" || n == "gold" || n == "copper" ? n + "_ingot" : drop;
                AddItem(resource, col);
                Shape(n + "_block", 1, resource + " " + resource + " " + resource, resource + " " + resource + " " + resource, resource + " " + resource + " " + resource);
                Mix(resource, 9, n + "_block");
                Smelting(resource, n + "_ore"); Smelting(resource, "deepslate_" + n + "_ore");
                if (n == "iron" || n == "gold" || n == "copper")
                {
                    AddBlock("raw_" + n + "_block", col, "Building", 5, tier: 2);
                    AddItem(n + "_nugget", col);
                    Smelting(resource, "raw_" + n);
                    Mix(n + "_nugget", 9, resource);
                    Shape(resource, 1, n + "_nugget " + n + "_nugget " + n + "_nugget", n + "_nugget " + n + "_nugget " + n + "_nugget", n + "_nugget " + n + "_nugget " + n + "_nugget");
                    Shape("raw_" + n + "_block", 1, drop + " " + drop + " " + drop, drop + " " + drop + " " + drop, drop + " " + drop + " " + drop); Mix(drop, 9, "raw_" + n + "_block");
                }
            }
            AddBlock("nether_quartz_ore", "E3D3BB", hardness: 3, tier: 1, drop: "quartz");
            AddBlock("nether_gold_ore", "D8A638", hardness: 3, tier: 1, drop: "gold_nugget");
            AddBlock("ancient_debris", "6D4C48", hardness: 15, tier: 4).BlastResistance = 1200;
            AddBlock("netherite_block", "494247", "Building", 50, tier: 4).BlastResistance = 1200;
            AddItem("netherite_scrap", "635A58"); AddItem("netherite_ingot", "574F54"); AddItem("netherite_upgrade_smithing_template", "B94F48");
            AddItem("quartz", "EBE4D5"); Smelting("netherite_scrap", "ancient_debris");
            Mix("netherite_ingot", 1, "netherite_scrap", "netherite_scrap", "netherite_scrap", "netherite_scrap", "gold_ingot", "gold_ingot", "gold_ingot", "gold_ingot");
            foreach (var n in new[] { "copper", "exposed_copper", "weathered_copper", "oxidized_copper" })
            {
                string col = n == "copper" ? "BC7651" : n == "exposed_copper" ? "A3835D" : n == "weathered_copper" ? "69937A" : "4DAD90";
                foreach (var suffix in new[] { "", "cut_", "chiseled_" })
                {
                    string key = suffix + n; if (key == "copper") key = "copper_block";
                    AddBlock(key, col, "Building", 3, tier: 1);
                    AddBlock("waxed_" + key, col, "Building", 3, tier: 1);
                    Mix("waxed_" + key, 1, key, "honeycomb");
                }
                foreach (var suffix in new[] { "stairs", "slab", "grate", "door", "trapdoor", "bulb", "bars", "chain", "chest" })
                {
                    string shape = suffix == "stairs" || suffix == "slab" || suffix == "door" ? suffix : suffix == "bars" || suffix == "chain" ? "fence" : suffix == "trapdoor" ? "slab" : "cube";
                    AddBlock(n + "_" + suffix, col, suffix == "chest" ? "Functional" : "Building", 3, tier: 1, shape: shape, transparent: shape != "cube" || suffix == "grate", emission: suffix == "bulb" ? 8 : 0);
                }
            }
        }
        static void Woods()
        {
            string[] colors = { "AD8752", "765334", "D7C794", "AE7E58", "B76A43", "59412E", "914B43", "DBADA9", "D2CBB7", "C4B34E", "884254", "338F88" };
            string[] leaves = { "5A8738", "3C6947", "71A349", "45913E", "78984C", "3D6937", "518447", "EBAAC7", "ADB49B", "73AA48", "A93246", "29978E" };
            for (int i = 0; i < WoodTypes.Length; i++)
            {
                string wood = WoodTypes[i], col = colors[i]; string log = wood + (i >= 10 ? "_stem" : "_log");
                AddBlock(log, col, hardness: 2, tool: "axe");
                AddBlock("stripped_" + log, col, "Building", 2, "axe");
                AddBlock(wood + "_wood", col, "Building", 2, "axe");
                AddBlock(wood + "_planks", col, "Building", 2, "axe");
                AddBlock(wood + "_leaves", leaves[i], hardness: .2f, tool: "shears", transparent: true, drop: wood + "_sapling");
                AddBlock(wood + "_sapling", leaves[i], hardness: 0, tool: "", shape: "cross", solid: false, transparent: true);
                foreach (string variant in new[] { "stairs", "slab", "door", "trapdoor", "fence", "fence_gate", "button", "pressure_plate", "sign", "shelf" })
                {
                    string shape = variant == "fence_gate" ? "fence" : variant == "trapdoor" || variant == "pressure_plate" || variant == "button" ? "slab" : variant == "sign" ? "door" : variant == "shelf" ? "cube" : variant;
                    AddBlock(wood + "_" + variant, col, variant == "button" || variant == "pressure_plate" ? "Redstone" : "Building", 2, "axe", shape: shape, solid: variant != "button" && variant != "pressure_plate", transparent: variant != "shelf");
                }
                AddBlock(wood + "_door_open", col, "Functional", 2, "axe", shape: "door", solid: false, transparent: true, drop: wood + "_door");
                Mix(wood + "_planks", 4, log); Mix(wood + "_planks", 4, "stripped_" + log);
                string p = wood + "_planks";
                Shape(wood + "_slab", 6, p + " " + p + " " + p);
                Shape(wood + "_stairs", 4, p + " _ _", p + " " + p + " _", p + " " + p + " " + p);
                Shape(wood + "_door", 3, p + " " + p, p + " " + p, p + " " + p);
                Shape(wood + "_trapdoor", 2, p + " " + p + " " + p, p + " " + p + " " + p);
                Shape(wood + "_fence", 3, p + " stick " + p, p + " stick " + p);
                Shape(wood + "_fence_gate", 1, "stick " + p + " stick", "stick " + p + " stick");
                Mix(wood + "_button", 1, p); Shape(wood + "_pressure_plate", 1, p + " " + p);
                Shape(wood + "_sign", 3, p + " " + p + " " + p, p + " " + p + " " + p, "_ stick _");
                Shape(wood + "_shelf", 6, p + " " + p + " " + p, "_ _ _", p + " " + p + " " + p);
                if (i < 10) { AddItem(wood + "_boat", col, "Tools", 1); Shape(wood + "_boat", 1, p + " _ " + p, p + " " + p + " " + p); }
                Smelting("charcoal", log);
            }
            AddBlock("bamboo_block", "BDA64A", "Building", 2, "axe");
            AddBlock("bamboo_mosaic", "C7AF65", "Building", 2, "axe");
            AddBlock("crimson_nylium", "A32F4E", hardness: .4f); AddBlock("warped_nylium", "299C91", hardness: .4f);
            AddBlock("nether_wart_block", "942E36", "Natural", 1, "hoe"); AddBlock("warped_wart_block", "297B79", "Natural", 1, "hoe");
        }
        static void Masonry()
        {
            string[] families = { "stone:858B89", "cobblestone:747D7A", "mossy_cobblestone:748465", "stone_bricks:80877F", "mossy_stone_bricks:798C69", "cracked_stone_bricks:6D7471", "smooth_stone:A2A6A3", "granite:A57362", "polished_granite:AE7D6A", "diorite:CBC9BE", "polished_diorite:D5D1C5", "andesite:8D9692", "polished_andesite:999F99", "cobbled_deepslate:4B5054", "polished_deepslate:505459", "deepslate_bricks:3F464E", "deepslate_tiles:444A50", "tuff:777F70", "polished_tuff:838B7C", "tuff_bricks:7A8275", "bricks:A46753", "mud_bricks:967351", "sandstone:D6BF80", "smooth_sandstone:DAC78C", "cut_sandstone:D0B982", "red_sandstone:B4693A", "smooth_red_sandstone:C17544", "prismarine:65A38B", "prismarine_bricks:66AC9A", "dark_prismarine:3A655B", "nether_bricks:482B34", "red_nether_bricks:873A37", "blackstone:37333C", "polished_blackstone:48404C", "polished_blackstone_bricks:413A46", "end_stone_bricks:D4D5A0", "purpur_block:AB80AB", "purpur_pillar:B98FB3", "quartz_block:E9E4D2", "smooth_quartz:EAE6D6", "quartz_bricks:DAD9CC", "sulfur_bricks:C8A739", "polished_sulfur:DBBA48", "cinnabar_bricks:B14136", "polished_cinnabar:BE4D44" };
            foreach (string value in families)
            {
                var p = value.Split(':'); var b = AddBlock(p[0], p[1], "Building", 2, tier: 1);
                string stem = p[0] == "bricks" ? "brick" : p[0] == "purpur_block" ? "purpur" : p[0] == "quartz_block" ? "quartz" : p[0];
                foreach (string shape in new[] { "stairs", "slab", "wall" })
                {
                    string key = stem + "_" + shape;
                    AddBlock(key, p[1], "Building", b.Hardness, shape: shape == "wall" ? "fence" : shape, transparent: true);
                    if (shape == "slab") Shape(key, 6, p[0] + " " + p[0] + " " + p[0]);
                    else if (shape == "stairs") Shape(key, 4, p[0] + " _ _", p[0] + " " + p[0] + " _", p[0] + " " + p[0] + " " + p[0]);
                    else Shape(key, 6, p[0] + " " + p[0] + " " + p[0], p[0] + " " + p[0] + " " + p[0]);
                }
            }
            foreach (string source in new[] { "granite", "diorite", "andesite", "deepslate", "blackstone", "tuff", "sulfur", "cinnabar" }) Shape("polished_" + source, 4, source + " " + source, source + " " + source);
            foreach (string source in new[] { "stone", "tuff", "deepslate", "end_stone", "sulfur", "cinnabar" }) Shape(source + "_bricks", 4, source + " " + source, source + " " + source);
            AddBlock("chiseled_stone_bricks", "818780", "Building", 1.5f); AddBlock("chiseled_sandstone", "CEB67F", "Building", .8f);
            AddBlock("chiseled_red_sandstone", "B26739", "Building", .8f); AddBlock("chiseled_quartz_block", "DFDFCF", "Building", 1);
            AddBlock("quartz_pillar", "E7E2D0", "Building", 1);
        }
        static void Plants()
        {
            string[] plants = { "tall_grass:63933F", "short_grass:699746", "fern:59864C", "dead_bush:8F7143", "dandelion:ECC548", "poppy:D84435", "blue_orchid:5CB9D0", "allium:B985CA", "azure_bluet:E6E8D5", "red_tulip:D9503C", "orange_tulip:DB964B", "white_tulip:E4E3CE", "pink_tulip:EDAAC1", "oxeye_daisy:ECE9D5", "cornflower:5C72D1", "lily_of_the_valley:E1EAD9", "sunflower:E0B42F", "lilac:B889B7", "rose_bush:C9364F", "peony:E8A4BE", "brown_mushroom:AD9072", "red_mushroom:C34337", "crimson_fungus:D2524D", "warped_fungus:39B6A2", "crimson_roots:AB3856", "warped_roots:359D99", "nether_sprouts:349783", "weeping_vines:AD3545", "twisting_vines:3E9D93", "hanging_roots:987B53", "sugar_cane:83B954", "bamboo:6CA44E", "nether_wart:AA3B40", "chorus_plant:84658A", "chorus_flower:AC85AE", "sweet_berry_bush:4C873D", "glow_lichen:B0BFA0", "sulfur_spike:DAC344", "pointed_dripstone:94745E" };
            foreach (string v in plants) { var p = v.Split(':'); AddBlock(p[0], p[1], hardness: 0, tool: "", shape: "cross", solid: false, transparent: true, emission: p[0] == "glow_lichen" ? 7 : 0); }
            foreach (var v in new[] { "wheat:93AF45", "carrots:64A442", "potatoes:7CA148", "beetroots:856345" })
            {
                var p = v.Split(':'); for (int age = 0; age < 4; age++) AddBlock(p[0] + "_" + age, age == 3 && p[0] == "wheat" ? "C8B153" : p[1], hardness: 0, tool: "", shape: "cross", solid: false, transparent: true, drop: p[0] == "wheat" ? "wheat" : p[0] == "carrots" ? "carrot" : p[0] == "potatoes" ? "potato" : "beetroot");
            }
            AddBlock("wheat_crop", "7A9A46", hardness: 0, tool: "", shape: "cross", solid: false, transparent: true, drop: "wheat_seeds");
            AddBlock("wheat_ripe", "CDB759", hardness: 0, tool: "", shape: "cross", solid: false, transparent: true, drop: "wheat");
            AddBlock("carrot_crop", "65A044", hardness: 0, tool: "", shape: "cross", solid: false, transparent: true, drop: "carrot");
            AddBlock("potato_crop", "75A044", hardness: 0, tool: "", shape: "cross", solid: false, transparent: true, drop: "potato");
            AddBlock("cactus", "618949", hardness: .4f, tool: "axe");
            AddBlock("pumpkin", "CA853D", hardness: 1, tool: "axe"); AddBlock("carved_pumpkin", "BB7733", hardness: 1, tool: "axe");
            AddBlock("jack_o_lantern", "D58B39", hardness: 1, tool: "axe", emission: 15);
            AddBlock("melon", "8DA945", hardness: 1, tool: "axe", drop: "melon_slice");
            AddBlock("hay_block", "C0AD4E", hardness: .5f, tool: "hoe"); AddBlock("moss_block", "637E39", hardness: .1f, tool: "hoe");
            AddBlock("moss_carpet", "638637", hardness: .1f, tool: "hoe", shape: "slab", solid: false, transparent: true);
            AddBlock("pale_moss_block", "A1AC91", hardness: .1f, tool: "hoe"); AddBlock("pale_hanging_moss", "A7B29B", hardness: 0, tool: "shears", shape: "cross", solid: false, transparent: true);
            AddBlock("creaking_heart", "AC6A44", "Functional", 10, "axe", emission: 2);
            AddBlock("sculk", "244C50", hardness: .2f, tool: "hoe"); AddBlock("sculk_catalyst", "497275", hardness: 3, tool: "hoe", emission: 6);
            AddBlock("sculk_sensor", "366C6D", "Redstone", 1.5f, "hoe"); AddBlock("sculk_shrieker", "6D8F8C", "Functional", 3, "hoe");
            AddBlock("mushroom_stem", "CDC6B4", hardness: .2f, tool: "axe"); AddBlock("red_mushroom_block", "BC4339", hardness: .2f, tool: "axe"); AddBlock("brown_mushroom_block", "A08B75", hardness: .2f, tool: "axe");
            AddBlock("sea_lantern", "B4D9C9", "Building", .3f, emission: 15);
            AddBlock("sponge", "C9BD52", "Natural", .6f, "hoe"); AddBlock("wet_sponge", "AFAD49", "Natural", .6f, "hoe");
        }
        static void Colors()
        {
            for (int i = 0; i < DyeNames.Length; i++)
            {
                string c = DyeNames[i], h = DyeHex[i]; AddItem(c + "_dye", h);
                foreach (string family in new[] { "wool", "concrete", "concrete_powder", "terracotta", "glazed_terracotta", "stained_glass", "stained_glass_pane", "carpet", "bed", "shulker_box" })
                {
                    string key = c + "_" + family; string shape = family == "carpet" || family == "bed" ? "slab" : family.Contains("pane") ? "door" : "cube";
                    AddBlock(key, h, family == "bed" || family == "shulker_box" ? "Functional" : "Colored", family.Contains("glass") ? .3f : .8f, family == "wool" || family == "carpet" ? "shears" : "pickaxe", shape: shape, solid: family != "carpet", transparent: family.Contains("glass") || shape != "cube");
                }
                Shape(c + "_carpet", 3, c + "_wool " + c + "_wool");
                Shape(c + "_bed", 1, c + "_wool " + c + "_wool " + c + "_wool", "#planks #planks #planks");
                Mix(c + "_wool", 1, "#wool", c + "_dye");
                Mix(c + "_concrete_powder", 8, "sand", "sand", "sand", "sand", "gravel", "gravel", "gravel", "gravel", c + "_dye");
                Shape(c + "_terracotta", 8, "terracotta terracotta terracotta", "terracotta " + c + "_dye terracotta", "terracotta terracotta terracotta");
                Shape(c + "_stained_glass", 8, "glass glass glass", "glass " + c + "_dye glass", "glass glass glass");
                string g = c + "_stained_glass"; Shape(c + "_stained_glass_pane", 16, g + " " + g + " " + g, g + " " + g + " " + g);
                Mix(c + "_shulker_box", 1, "shulker_box", c + "_dye"); Smelting(c + "_glazed_terracotta", c + "_terracotta");
            }
            AddBlock("terracotta", "AD795F", "Colored", 1.25f);
        }
        static void Functional()
        {
            string[] wood = { "crafting_table:AA7C47", "chest:AA7837", "trapped_chest:A96B35", "barrel:8F713F", "bookshelf:A88553", "chiseled_bookshelf:AB8A58", "loom:A88960", "cartography_table:987146", "fletching_table:C6AE7A", "smithing_table:4F4850", "composter:8B693D", "lectern:AC8753", "jukebox:866143", "note_block:9B704D", "beehive:BE9C56", "bee_nest:C6A656" };
            foreach (string v in wood) { var p = v.Split(':'); AddBlock(p[0], p[1], "Functional", 2.5f, "axe"); }
            string[] stone = { "furnace:7E8280", "blast_furnace:777D7B", "smoker:79745F", "dispenser:7F8582", "dropper:7F8582", "observer:93978E", "piston:A89668", "sticky_piston:84A565", "redstone_lamp:95794B", "target:CAB68E", "hopper:55565B", "anvil:484A4C", "grindstone:989B90", "stonecutter:9B9990", "enchanting_table:713F57", "brewing_stand:8F8872", "ender_chest:344647", "shulker_box:9B739C", "spawner:35484E", "beacon:A7DCD6", "respawn_anchor:554163", "vault:54736E", "trial_spawner:837657" };
            foreach (string v in stone) { var p = v.Split(':'); AddBlock(p[0], p[1], p[0] == "piston" || p[0] == "sticky_piston" || p[0] == "dispenser" || p[0] == "dropper" || p[0] == "observer" || p[0] == "redstone_lamp" || p[0] == "target" || p[0] == "hopper" ? "Redstone" : "Functional", 3, tier: 1, emission: p[0] == "beacon" ? 15 : p[0] == "enchanting_table" || p[0] == "respawn_anchor" ? 4 : 0); }
            AddBlock("tnt", "CA4D36", "Redstone", 0, "");
            AddBlock("glass", "C4E0DB", "Building", .3f, "", transparent: true);
            AddBlock("glass_pane", "C4E0DB", "Building", .3f, "", shape: "door", transparent: true);
            AddBlock("iron_bars", "B4B9B5", "Building", 5, tier: 1, shape: "fence", transparent: true);
            AddBlock("chain", "727979", "Building", 5, tier: 1, shape: "fence", transparent: true);
            AddBlock("iron_door", "B1B9B6", "Redstone", 5, tier: 1, shape: "door", transparent: true);
            AddBlock("iron_trapdoor", "A0AAA5", "Redstone", 5, tier: 1, shape: "slab", transparent: true);
            AddBlock("ladder", "B48A51", "Functional", .4f, "axe", shape: "door", solid: false, transparent: true);
            AddBlock("scaffolding", "B6A05E", "Functional", .6f, "axe", shape: "fence", transparent: true);
            AddBlock("bed", "B44748", "Functional", .2f, "axe", shape: "slab", transparent: true, drop: "red_bed");
            foreach (var v in new[] { "torch:FDD175", "soul_torch:60D5DC", "copper_torch:54DABD", "lantern:F6BF60", "soul_lantern:5ACEDE", "copper_lantern:64D6B7", "campfire:F59E47", "soul_campfire:5AD0CB" })
            { var p = v.Split(':'); AddBlock(p[0], p[1], "Functional", 0, "axe", shape: p[0].Contains("campfire") ? "slab" : "torch", solid: false, transparent: true, emission: 14); }
            foreach (var v in new[] { "glowstone:ECC986", "shroomlight:F1AE73", "magma_block:C57239", "ochre_froglight:E7D394", "verdant_froglight:C5D79E", "pearlescent_froglight:D7BFD5" }) { var p = v.Split(':'); AddBlock(p[0], p[1], hardness: .3f, emission: 13); }
            AddBlock("redstone_wire", "AD342E", "Redstone", 0, "", shape: "wire", solid: false, transparent: true, drop: "redstone");
            AddBlock("redstone_wire_on", "F34C36", "Redstone", 0, "", shape: "wire", solid: false, transparent: true, emission: 5, drop: "redstone");
            AddBlock("redstone_lamp_on", "F3C577", "Redstone", .3f, emission: 15, drop: "redstone_lamp");
            foreach (var k in new[] { "lever", "lever_on", "stone_button", "stone_pressure_plate", "repeater", "comparator", "daylight_detector", "redstone_torch", "redstone_torch_off" }) AddBlock(k, k.Contains("torch") ? "D34332" : "978F7C", "Redstone", .4f, "", shape: k.Contains("torch") || k.Contains("lever") ? "torch" : "wire", solid: false, transparent: true, emission: k == "redstone_torch" ? 7 : 0, drop: k == "lever_on" ? "lever" : k == "redstone_torch_off" ? "redstone_torch" : k);
            foreach (var k in new[] { "rail", "powered_rail", "detector_rail", "activator_rail" }) AddBlock(k, k == "powered_rail" ? "D6AA55" : "B0A28A", "Redstone", .7f, "pickaxe", shape: "rail", solid: false, transparent: true);
            AddBlock("wither_skeleton_skull", "403E44", "Functional", 1, "", shape: "slab", transparent: true);
            AddBlock("skeleton_skull", "C8C9BE", "Building", 1, "", shape: "slab", transparent: true);
            AddBlock("dragon_egg", "3D254B", "Functional", 3, shape: "cube");
            AddBlock("dried_ghast", "BEB7A1", "Functional", .5f);
            AddBlock("slime_block", "79B653", "Redstone", 0, "", transparent: true);
            AddBlock("honey_block", "D89E32", "Redstone", 0, "", transparent: true);
            AddBlock("honeycomb_block", "DEA93D", "Building", .6f);
        }
        static void Equipment()
        {
            string[] tiers = { "wooden", "stone", "copper", "iron", "golden", "diamond", "netherite" };
            string[] colors = { "A78954", "929891", "C78056", "D0D5CB", "EAC44A", "54D3C3", "675C66" };
            string[] materials = { "#planks", "#stone", "copper_ingot", "iron_ingot", "gold_ingot", "diamond", "netherite_ingot" };
            int[] durability = { 59, 131, 190, 250, 32, 1561, 2031 };
            int[] toolTier = { 1, 2, 2, 3, 1, 4, 5 };
            for (int i = 0; i < tiers.Length; i++)
            {
                foreach (var type in new[] { "sword", "pickaxe", "axe", "shovel", "hoe", "spear" })
                {
                    string key = tiers[i] + "_" + type, m = materials[i];
                    var d = AddItem(key, colors[i], type == "sword" || type == "spear" ? "Combat" : "Tools", 1);
                    d.Tool = type; d.Tier = toolTier[i]; d.Durability = durability[i]; d.Damage = type == "sword" ? 3 + toolTier[i] : type == "axe" ? 5 + toolTier[i] : type == "spear" ? 3 + toolTier[i] : 1 + toolTier[i];
                    if (i == 6) Recipes.Add(new RecipeDef { Name = Display(key), Output = key, Station = "smithing", Shapeless = true, Ingredients = new[] { "diamond_" + type, "netherite_ingot" } });
                    else if (type == "sword") Shape(key, 1, m, m, "stick");
                    else if (type == "pickaxe") Shape(key, 1, m + " " + m + " " + m, "_ stick _", "_ stick _");
                    else if (type == "axe") Shape(key, 1, m + " " + m, m + " stick", "_ stick");
                    else if (type == "shovel") Shape(key, 1, m, "stick", "stick");
                    else if (type == "hoe") Shape(key, 1, m + " " + m, "_ stick", "_ stick");
                    else Shape(key, 1, "_ _ " + m, "_ stick _", "stick _ _");
                }
            }
            string[] armorTiers = { "leather", "copper", "golden", "iron", "diamond", "netherite" };
            string[] armorColors = { "A5744E", "C78056", "EAC44A", "D0D5CB", "54D3C3", "675C66" };
            string[] am = { "leather", "copper_ingot", "gold_ingot", "iron_ingot", "diamond", "netherite_ingot" };
            int[,] points = { { 1, 3, 2, 1 }, { 2, 4, 3, 1 }, { 2, 5, 3, 1 }, { 2, 6, 5, 2 }, { 3, 8, 6, 3 }, { 3, 8, 6, 3 } };
            string[] slots = { "helmet", "chestplate", "leggings", "boots" };
            for (int i = 0; i < armorTiers.Length; i++) for (int s = 0; s < slots.Length; s++)
            {
                string key = armorTiers[i] + "_" + slots[s], m = am[i]; var d = AddItem(key, armorColors[i], "Combat", 1);
                d.ArmorSlot = slots[s]; d.Armor = points[i, s]; d.Tier = i; d.Durability = 70 + i * 80;
                if (i == 5) Recipes.Add(new RecipeDef { Name = Display(key), Output = key, Station = "smithing", Shapeless = true, Ingredients = new[] { "diamond_" + slots[s], "netherite_ingot" } });
                else if (s == 0) Shape(key, 1, m + " " + m + " " + m, m + " _ " + m);
                else if (s == 1) Shape(key, 1, m + " _ " + m, m + " " + m + " " + m, m + " " + m + " " + m);
                else if (s == 2) Shape(key, 1, m + " " + m + " " + m, m + " _ " + m, m + " _ " + m);
                else Shape(key, 1, m + " _ " + m, m + " _ " + m);
            }
            foreach (var v in new[] { "bow:9F7848", "crossbow:8F6F46", "shield:B99762", "trident:64C3B2", "mace:818F94", "fishing_rod:A78052", "shears:C9CBC3", "flint_and_steel:777D79" })
            { var p = v.Split(':'); var d = AddItem(p[0], p[1], p[0] == "shears" || p[0] == "flint_and_steel" || p[0] == "fishing_rod" ? "Tools" : "Combat", 1); d.Durability = p[0] == "flint_and_steel" ? 64 : 384; d.Tool = p[0]; d.Damage = p[0] == "trident" ? 9 : p[0] == "mace" ? 8 : 2; }
            AddItem("arrow", "D1CDC0", "Combat"); AddItem("spectral_arrow", "E4C94F", "Combat");
            var elytra = AddItem("elytra", "9C94AB", "Tools", 1); elytra.ArmorSlot = "chestplate"; elytra.Durability = 432;
            AddItem("totem_of_undying", "DBB954", "Combat", 1);
            foreach (var v in new[] { "bucket:C2C8C4", "water_bucket:5A8AC5", "lava_bucket:F49D3F", "milk_bucket:E5E3D3", "powder_snow_bucket:C2DAE0", "compass:A33C36", "clock:E7CB63", "spyglass:B79B62", "brush:B79569", "lead:97724E", "saddle:A77C4D", "harness:BFA080", "firework_rocket:CB4F41", "minecart:A6ADAA", "chest_minecart:A5936F", "carrot_on_a_stick:A9874E", "warped_fungus_on_a_stick:519487", "ender_pearl:329886", "eye_of_ender:76AB70", "end_crystal:D895C4", "glass_bottle:C6DBDA", "water_bottle:6995C0", "potion_healing:E98598", "potion_regeneration:D478B4", "potion_strength:B35442", "potion_swiftness:71BCCC", "potion_fire_resistance:E4AF55", "potion_night_vision:737BB2", "awkward_potion:82729C" })
            { var p = v.Split(':'); AddItem(p[0], p[1], p[0].Contains("potion") || p[0] == "water_bottle" ? "Food" : "Tools", p[0].Contains("bucket") || p[0].Contains("minecart") || p[0].Contains("potion") || p[0].EndsWith("bottle") || p[0] == "saddle" ? 1 : p[0] == "ender_pearl" ? 16 : 64); }
        }
        static void Ingredients()
        {
            string[] values = { "stick:9B7546", "coal:33353A", "charcoal:413D39", "flint:5E6264", "string:DCDBC6", "feather:E6E0D0", "leather:A87751", "bone:D8D4BC", "bone_meal:E7E6D7", "gunpowder:666767", "rotten_flesh:93733C", "spider_eye:A65864", "fermented_spider_eye:81444B", "ender_pearl:329886", "blaze_rod:E8B644", "blaze_powder:E9A138", "ghast_tear:DDE2D9", "magma_cream:C28A43", "slime_ball:85BC61", "shulker_shell:AE83AB", "nether_star:DDECD1", "wheat:CBB666", "wheat_seeds:799C3E", "beetroot_seeds:93764B", "pumpkin_seeds:D3C194", "melon_seeds:86754B", "sugar:E9E4D4", "paper:E3E3D2", "book:A7885C", "enchanted_book:B899BD", "ink_sac:383D4A", "glow_ink_sac:54B7AE", "clay_ball:ACB8BA", "brick:B66B4F", "nether_brick:6A4143", "honeycomb:DBAE44", "honey_bottle:DBAF45", "amethyst_shard:AF83D2", "prismarine_shard:78ADA3", "prismarine_crystals:ABD3C1", "rabbit_hide:C5A77B", "rabbit_foot:CBB78A", "egg:E0D3B0", "snowball:E7ECE5", "experience_bottle:A6B460", "breeze_rod:93BAD3", "heavy_core:718A90", "resin_clump:D7853D", "echo_shard:456569" };
            foreach (var v in values) { var p = v.Split(':'); AddItem(p[0], p[1]); }
            string[] mobs = { "pig", "cow", "sheep", "chicken", "villager", "horse", "wolf", "iron_golem", "zombie", "skeleton", "creeper", "spider", "enderman", "slime", "witch", "drowned", "ghast", "blaze", "piglin", "zombified_piglin", "hoglin", "magma_cube", "wither_skeleton", "strider", "shulker", "ender_dragon", "wither", "allay", "armadillo", "axolotl", "bat", "camel", "cat", "cod", "dolphin", "donkey", "fox", "frog", "glow_squid", "goat", "happy_ghast", "ghastling", "llama", "mooshroom", "mule", "nautilus", "ocelot", "panda", "parrot", "polar_bear", "pufferfish", "rabbit", "salmon", "skeleton_horse", "sniffer", "snow_golem", "squid", "tadpole", "trader_llama", "tropical_fish", "turtle", "wandering_trader", "zombie_horse", "copper_golem", "sulfur_cube", "bee", "bogged", "breeze", "cave_spider", "creaking", "elder_guardian", "endermite", "evoker", "guardian", "husk", "parched", "phantom", "piglin_brute", "pillager", "ravager", "silverfish", "stray", "vex", "vindicator", "warden", "zoglin", "zombie_villager", "zombie_nautilus", "camel_husk" };
            for (int i = 0; i < mobs.Length; i++) { var egg = AddItem(mobs[i] + "_spawn_egg", DyeHex[i % DyeHex.Length], "Spawn Eggs"); egg.Mob = mobs[i]; }
        }
        static void Food()
        {
            string[] f = { "apple:BD4435:4", "bread:C9A35F:5", "beef:B85B4D:3", "cooked_beef:80523B:8", "porkchop:DEA698:3", "cooked_porkchop:A7744F:8", "chicken:E0BEAA:2", "cooked_chicken:B88956:6", "mutton:B46256:2", "cooked_mutton:85523E:6", "rabbit:CBA890:3", "cooked_rabbit:A98250:5", "cod:B8B49C:2", "cooked_cod:B8A26F:5", "salmon:BA7562:2", "cooked_salmon:CEA082:6", "potato:BBA271:1", "baked_potato:BB9660:5", "carrot:DE913E:3", "golden_carrot:E6C340:6", "golden_apple:EAC442:4", "sweet_berries:AC4259:2", "glow_berries:CC9B43:2", "melon_slice:D45D52:2", "beetroot:A94854:1", "cookie:AC804A:2", "pumpkin_pie:C98B46:8", "mushroom_stew:B09066:6", "rabbit_stew:A68D58:10", "beetroot_soup:AF5558:6", "chorus_fruit:B18AAC:4", "dried_kelp:5C7250:1" };
            foreach (string v in f) { var p = v.Split(':'); var d = AddItem(p[0], p[1], "Food", p[0].Contains("stew") || p[0].Contains("soup") ? 1 : 64); d.Food = int.Parse(p[2]); }
            foreach (string raw in new[] { "beef", "porkchop", "chicken", "mutton", "rabbit", "cod", "salmon" }) Smelting("cooked_" + raw, raw);
            foreach (string raw in new[] { "beef", "porkchop", "chicken", "mutton", "rabbit", "cod", "salmon" })
            {
                var original = Item(raw); var alias = AddItem("raw_" + raw, ColorUtility.ToHtmlStringRGB(original.Color), "Food"); alias.Food = original.Food;
                Smelting("cooked_" + raw, "raw_" + raw);
            }
            AddItem("scute", "6C8D5B"); AddItem("armadillo_scute", "A0886D");
            Smelting("baked_potato", "potato");
        }
        static void IntegrationBlocks()
        {
            foreach (string wood in WoodTypes)
            {
                string color = ColorUtility.ToHtmlStringRGB(Blocks[blockKeys[wood + "_planks"]].Color);
                AddBlock(wood + "_trapdoor_open", color, "Functional", 2, "axe", shape: "door", solid: false, transparent: true, drop: wood + "_trapdoor");
                AddBlock(wood + "_fence_gate_open", color, "Functional", 2, "axe", shape: "fence", solid: false, transparent: true, drop: wood + "_fence_gate");
            }
            AddBlock("iron_trapdoor_open", "A0AAA5", "Redstone", 5, tier: 1, shape: "door", solid: false, transparent: true, drop: "iron_trapdoor");
            AddBlock("carrot_ripe", "70A54C", hardness: 0, tool: "", shape: "cross", solid: false, transparent: true, drop: "carrot");
            AddBlock("potato_ripe", "8FA953", hardness: 0, tool: "", shape: "cross", solid: false, transparent: true, drop: "potato");
            AddBlock("redstone_dust", "AD342E", "Redstone", 0, "", shape: "wire", solid: false, transparent: true, drop: "redstone");
            AddBlock("redstone_dust_on", "F34C36", "Redstone", 0, "", shape: "wire", solid: false, transparent: true, emission: 5, drop: "redstone");
            itemKeys["redstone"].Block = blockKeys["redstone_dust"];
            AddBlock("piston_head", "B7A16A", "Redstone", 1.5f, shape: "slab", transparent: true, drop: "piston");
            AddBlock("nether_brick_fence", "482B34", "Building", 2, shape: "fence", transparent: true);
            AddBlock("end_rod", "E3E7CA", "Functional", 0, "", shape: "torch", solid: false, transparent: true, emission: 14);
            AddBlock("soul_fire", "59DBDC", "Functional", 0, "", shape: "cross", solid: false, transparent: true, emission: 12, drop: "");
            AddBlock("cobweb", "E5E4D5", "Natural", 4, "shears", shape: "cross", solid: false, transparent: true, drop: "string");
            AddBlock("bell", "D8B14C", "Functional", 5);
            AddBlock("iron_door_open", "B1B9B6", "Redstone", 5, tier: 1, shape: "door", solid: false, transparent: true, drop: "iron_door");
            AddItem("glowstone_dust", "E6C377"); AddItem("glistering_melon_slice", "DCA645"); AddItem("nautilus_shell", "D1AB84"); AddItem("phantom_membrane", "B8B9C8");
            AddItem("torchflower_seeds", "BD9A57"); AddItem("tropical_fish_bucket", "D5AA62", "Tools", 1);
            AddItem("pufferfish", "D4B961", "Food").Food = 1; AddItem("tropical_fish", "E5AC62", "Food").Food = 1;
            AddItem("potion_speed", "71BCCC", "Food", 1);
            Shape("glistering_melon_slice", 1, "gold_nugget gold_nugget gold_nugget", "gold_nugget melon_slice gold_nugget", "gold_nugget gold_nugget gold_nugget");
            Shape("glowstone", 1, "glowstone_dust glowstone_dust", "glowstone_dust glowstone_dust");
            Shape("netherite_block", 1, "netherite_ingot netherite_ingot netherite_ingot", "netherite_ingot netherite_ingot netherite_ingot", "netherite_ingot netherite_ingot netherite_ingot"); Mix("netherite_ingot", 9, "netherite_block");
            AddItem("popped_chorus_fruit", "C6AAC5"); Smelting("popped_chorus_fruit", "chorus_fruit"); Shape("purpur_block", 4, "popped_chorus_fruit popped_chorus_fruit", "popped_chorus_fruit popped_chorus_fruit");
            AddBlock("amethyst_block", "9D70B9", "Natural", 1.5f); AddBlock("budding_amethyst", "8B63B0", "Natural", 1.5f);
            AddBlock("amethyst_cluster", "B38BD1", "Natural", 1.5f, shape: "cross", solid: false, transparent: true, emission: 5, drop: "amethyst_shard");
            AddBlock("resin_block", "C78038", "Building", .5f, "axe"); AddBlock("resin_bricks", "C67A39", "Building", 1.5f); AddBlock("resin_brick_stairs", "C67A39", "Building", 1.5f, shape: "stairs", transparent: true); AddBlock("resin_brick_slab", "C67A39", "Building", 1.5f, shape: "slab", transparent: true);
            AddBlock("lily_pad", "4F7B42", hardness: 0, tool: "", shape: "slab", solid: false, transparent: true);
            AddBlock("kelp", "5F8244", hardness: 0, tool: "", shape: "cross", solid: false, transparent: true);
            AddBlock("seagrass", "4F8D50", hardness: 0, tool: "shears", shape: "cross", solid: false, transparent: true);
            foreach (var value in new[] { "tube_coral:397CC0", "brain_coral:D785AF", "bubble_coral:A55CC7", "fire_coral:C64A46", "horn_coral:C7B94D" })
            { var p = value.Split(':'); AddBlock(p[0] + "_block", p[1], "Natural", 1.5f); AddBlock(p[0], p[1], hardness: 0, tool: "", shape: "cross", solid: false, transparent: true); }
            Smelting("dried_kelp", "kelp");
            Shape("end_rod", 4, "blaze_rod", "chorus_fruit"); Shape("amethyst_block", 1, "amethyst_shard amethyst_shard", "amethyst_shard amethyst_shard");
            foreach (var item in Items)
            {
                if (item.Key.EndsWith("_door_open") || item.Key.EndsWith("_ripe") || item.Key == "end_portal_frame_eye" || item.Key == "lever_on" || item.Key == "redstone_lamp_on" || item.Key == "redstone_wire_on" || item.Key == "redstone_dust_on") item.Name += " (State)";
            }
        }
        public static string ReferenceMarkdown()
        {
            Initialize();
            var text = new System.Text.StringBuilder("# Item and recipe reference\n\nGenerated from the actual Astra registry. Use `/give <item_key> [count]` in the in-game console, or search the Creative inventory with E. This lists available definitions; decorative blocks and simplified utilities are described honestly in FEATURE_MATRIX.md. Internal open/powered/growth states are also included.\n\n");
            text.Append("Blocks: ").Append(Blocks.Count).Append("; items: ").Append(Items.Count).Append("; recipes: ").Append(Recipes.Count).Append(".\n\n");
            text.Append("## Basic progression\n\nLog → planks → crafting table/sticks → wooden pickaxe → cobblestone/stone tools → raw copper or iron → furnace + coal/wood fuel → ingots → copper/iron tools → diamond tools → ancient debris smelted to scraps → 4 scraps + 4 gold ingots → netherite ingot → smithing table upgrade. Gold tools have a low harvest tier and short durability. Copper sits between stone and iron durability.\n\nObsidian requires a diamond/netherite pickaxe. A rectangular obsidian frame + flint and steel opens the Nether route. Endermen drop pearls; Blazes drop rods; one rod crafts two blaze powder; pearl + blaze powder crafts Eye of Ender. Eyes locate the stronghold and fill its twelve frames.\n\nRedstone resource items place dust directly. Attach a lever, lay dust, then place a redstone lamp to demonstrate a circuit.\n\nTags: #planks = any wood planks; #logs = logs/stems; #stone = cobblestone/cobbled deepslate/blackstone; #wool = any color wool; #coal = coal/charcoal; #sand = sand/red sand. `_` marks an empty crafting-grid slot.\n\n");
            var categories = new List<string>(); foreach (var item in Items) if (!categories.Contains(item.Category)) categories.Add(item.Category);
            foreach (string category in categories)
            {
                text.Append("## ").Append(category).Append("\n\n");
                foreach (var item in Items) if (item.Category == category) text.Append("- `").Append(item.Key).Append("` — ").Append(item.Name).Append(item.Block > 0 ? " (placeable)" : "").Append('\n');
                text.Append('\n');
            }
            text.Append("## Recipes\n\nFor shaped recipes, rows are separated by `/`; layouts can be mirrored. Smelting uses a fuelled furnace. Smithing upgrades use the station interface.\n\n");
            foreach (var recipe in Recipes)
            {
                text.Append("- **").Append(recipe.Output).Append(" × ").Append(recipe.Count).Append("** [").Append(recipe.Station).Append(recipe.Shapeless ? ", shapeless" : "").Append("]: `");
                text.Append(recipe.Pattern != null && recipe.Pattern.Length > 0 ? string.Join(" / ", recipe.Pattern) : string.Join(" + ", recipe.Ingredients ?? Array.Empty<string>())); text.Append("`\n");
            }
            return text.ToString();
        }
        static void RecipesBasic()
        {
            Shape("stick", 4, "#planks", "#planks"); Shape("crafting_table", 1, "#planks #planks", "#planks #planks");
            Shape("chest", 1, "#planks #planks #planks", "#planks _ #planks", "#planks #planks #planks");
            Shape("furnace", 1, "#stone #stone #stone", "#stone _ #stone", "#stone #stone #stone");
            Shape("torch", 4, "#coal", "stick"); Shape("soul_torch", 4, "#coal", "stick", "soul_sand"); Shape("copper_torch", 4, "copper_ingot", "stick");
            Shape("ladder", 3, "stick _ stick", "stick stick stick", "stick _ stick");
            Shape("bucket", 1, "iron_ingot _ iron_ingot", "_ iron_ingot _"); Mix("flint_and_steel", 1, "iron_ingot", "flint");
            Shape("bow", 1, "_ stick string", "stick _ string", "_ stick string");
            Shape("arrow", 4, "flint", "stick", "feather"); Shape("shield", 1, "#planks iron_ingot #planks", "#planks #planks #planks", "_ #planks _");
            Shape("crossbow", 1, "stick iron_ingot stick", "string tripwire_hook string", "_ stick _");
            AddItem("tripwire_hook", "AA957A", "Redstone"); Shape("tripwire_hook", 2, "iron_ingot", "stick", "#planks");
            Shape("shears", 1, "_ iron_ingot", "iron_ingot _"); Shape("fishing_rod", 1, "_ _ stick", "_ stick string", "stick _ string");
            Shape("compass", 1, "_ iron_ingot _", "iron_ingot redstone iron_ingot", "_ iron_ingot _");
            Shape("clock", 1, "_ gold_ingot _", "gold_ingot redstone gold_ingot", "_ gold_ingot _");
            Shape("minecart", 1, "iron_ingot _ iron_ingot", "iron_ingot iron_ingot iron_ingot"); Mix("chest_minecart", 1, "minecart", "chest");
            Shape("rail", 16, "iron_ingot _ iron_ingot", "iron_ingot stick iron_ingot", "iron_ingot _ iron_ingot");
            Shape("powered_rail", 6, "gold_ingot _ gold_ingot", "gold_ingot stick gold_ingot", "gold_ingot redstone gold_ingot");
            Shape("tnt", 1, "gunpowder #sand gunpowder", "#sand gunpowder #sand", "gunpowder #sand gunpowder");
            Mix("eye_of_ender", 1, "ender_pearl", "blaze_powder"); Mix("blaze_powder", 2, "blaze_rod"); Mix("bone_meal", 3, "bone");
            Shape("ender_chest", 1, "obsidian obsidian obsidian", "obsidian eye_of_ender obsidian", "obsidian obsidian obsidian");
            Shape("end_crystal", 1, "glass glass glass", "glass eye_of_ender glass", "glass ghast_tear glass");
            Shape("beacon", 1, "glass glass glass", "glass nether_star glass", "obsidian obsidian obsidian");
            Shape("shulker_box", 1, "shulker_shell", "chest", "shulker_shell");
            Mix("firework_rocket", 3, "paper", "gunpowder"); Shape("paper", 3, "sugar_cane sugar_cane sugar_cane"); Mix("sugar", 1, "sugar_cane");
            Mix("book", 1, "paper", "paper", "paper", "leather");
            Shape("bookshelf", 1, "#planks #planks #planks", "book book book", "#planks #planks #planks");
            Shape("enchanting_table", 1, "_ book _", "diamond obsidian diamond", "obsidian obsidian obsidian");
            Shape("brewing_stand", 1, "_ blaze_rod _", "#stone #stone #stone");
            Shape("anvil", 1, "iron_block iron_block iron_block", "_ iron_ingot _", "iron_ingot iron_ingot iron_ingot");
            Shape("smithing_table", 1, "iron_ingot iron_ingot", "#planks #planks", "#planks #planks");
            Shape("smoker", 1, "_ #logs _", "#logs furnace #logs", "_ #logs _");
            Shape("blast_furnace", 1, "iron_ingot iron_ingot iron_ingot", "iron_ingot furnace iron_ingot", "smooth_stone smooth_stone smooth_stone");
            Shape("stonecutter", 1, "_ iron_ingot _", "stone stone stone");
            Shape("barrel", 1, "#planks #planks #planks", "#planks _ #planks", "#planks #planks #planks");
            Shape("campfire", 1, "_ stick _", "stick #coal stick", "#logs #logs #logs");
            Shape("lantern", 1, "iron_nugget iron_nugget iron_nugget", "iron_nugget torch iron_nugget", "iron_nugget iron_nugget iron_nugget");
            Shape("copper_chest", 1, "copper_ingot copper_ingot copper_ingot", "copper_ingot chest copper_ingot", "copper_ingot copper_ingot copper_ingot");
            Shape("glass_pane", 16, "glass glass glass", "glass glass glass"); Shape("iron_bars", 16, "iron_ingot iron_ingot iron_ingot", "iron_ingot iron_ingot iron_ingot");
            Shape("bread", 1, "wheat wheat wheat"); Shape("hay_block", 1, "wheat wheat wheat", "wheat wheat wheat", "wheat wheat wheat"); Mix("wheat", 9, "hay_block");
            Mix("pumpkin_pie", 1, "pumpkin", "sugar", "egg");
            Shape("golden_apple", 1, "gold_ingot gold_ingot gold_ingot", "gold_ingot apple gold_ingot", "gold_ingot gold_ingot gold_ingot");
            Shape("golden_carrot", 1, "gold_nugget gold_nugget gold_nugget", "gold_nugget carrot gold_nugget", "gold_nugget gold_nugget gold_nugget");
            Shape("white_wool", 1, "string string", "string string"); Mix("yellow_dye", 1, "dandelion"); Mix("red_dye", 1, "poppy"); Mix("white_dye", 1, "bone_meal");
            Mix("orange_dye", 2, "red_dye", "yellow_dye"); Mix("pink_dye", 2, "red_dye", "white_dye"); Mix("purple_dye", 2, "red_dye", "blue_dye"); Mix("blue_dye", 1, "lapis_lazuli"); Mix("black_dye", 1, "ink_sac");
            Shape("lever", 1, "stick", "cobblestone"); Mix("stone_button", 1, "stone"); Shape("stone_pressure_plate", 1, "stone stone");
            Shape("redstone_torch", 1, "redstone", "stick"); Shape("redstone_lamp", 1, "_ redstone _", "redstone glowstone redstone", "_ redstone _");
            Shape("repeater", 1, "redstone_torch redstone redstone_torch", "stone stone stone");
            Shape("comparator", 1, "_ redstone_torch _", "redstone_torch quartz redstone_torch", "stone stone stone");
            Shape("piston", 1, "#planks #planks #planks", "#stone iron_ingot #stone", "#stone redstone #stone"); Mix("sticky_piston", 1, "slime_ball", "piston");
            Shape("hopper", 1, "iron_ingot _ iron_ingot", "iron_ingot chest iron_ingot", "_ iron_ingot _");
            Shape("dispenser", 1, "#stone #stone #stone", "#stone bow #stone", "#stone redstone #stone");
            Shape("dropper", 1, "#stone #stone #stone", "#stone _ #stone", "#stone redstone #stone");
            Shape("observer", 1, "cobblestone cobblestone cobblestone", "redstone redstone quartz", "cobblestone cobblestone cobblestone");
            Shape("target", 1, "_ redstone _", "redstone hay_block redstone", "_ redstone _");
            Shape("glass_bottle", 3, "glass _ glass", "_ glass _");
            Smelting("glass", "#sand"); Smelting("stone", "cobblestone"); Smelting("smooth_stone", "stone"); Smelting("terracotta", "clay"); Smelting("brick", "clay_ball"); Smelting("nether_brick", "netherrack"); Smelting("sponge", "wet_sponge"); Smelting("green_dye", "cactus");
            Shape("bricks", 1, "brick brick", "brick brick"); Shape("nether_bricks", 1, "nether_brick nether_brick", "nether_brick nether_brick");
            Shape("quartz_block", 1, "quartz quartz", "quartz quartz"); Shape("sandstone", 1, "sand sand", "sand sand"); Shape("red_sandstone", 1, "red_sand red_sand", "red_sand red_sand");
            Shape("mace", 1, "heavy_core", "breeze_rod"); Shape("spyglass", 1, "amethyst_shard", "copper_ingot", "copper_ingot");
            Shape("respawn_anchor", 1, "crying_obsidian crying_obsidian crying_obsidian", "glowstone glowstone glowstone", "crying_obsidian crying_obsidian crying_obsidian");
        }
    }
}
