using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    [Serializable]
    public sealed class BiomeDef
    {
        public string Key, Name, Surface, Filler, Tree;
        public float TreeChance, Height, Roughness;
        public BiomeDef(string key, string surface = "grass_block", string filler = "dirt", string tree = "oak", float density = .012f, float height = 0, float roughness = 1)
        {
            Key = key; Name = key.Replace('_', ' '); Surface = surface; Filler = filler; Tree = tree;
            TreeChance = density; Height = height; Roughness = roughness;
        }
    }
    public static class BiomeRegistry
    {
        public static readonly List<BiomeDef> All = new List<BiomeDef>
        {
            new BiomeDef("plains",density:.002f), new BiomeDef("forest",density:.032f),
            new BiomeDef("birch_forest",tree:"birch",density:.032f), new BiomeDef("dark_forest",tree:"dark_oak",density:.036f),
            new BiomeDef("taiga","podzol",tree:"spruce",density:.025f,height:4),
            new BiomeDef("snowy_taiga","snow_block",tree:"spruce",density:.023f,height:5),
            new BiomeDef("snowy_plains","snow_block",tree:"spruce",density:.001f),
            new BiomeDef("desert","sand","sand","",0,1,.7f),
            new BiomeDef("savanna",tree:"acacia",density:.007f,height:2),
            new BiomeDef("jungle",tree:"jungle",density:.033f,height:3),
            new BiomeDef("bamboo_jungle",tree:"jungle",density:.014f,height:2),
            new BiomeDef("swamp","mud","dirt","oak",.012f,-11,.4f),
            new BiomeDef("mangrove_swamp","mud","dirt","mangrove",.02f,-12,.4f),
            new BiomeDef("badlands","red_sand","terracotta","",0,8,1.8f),
            new BiomeDef("meadow",tree:"oak",density:.001f,height:13),
            new BiomeDef("windswept_hills","stone","stone","spruce",.002f,24,2.4f),
            new BiomeDef("jagged_peaks","snow_block","stone","",0,45,2.7f),
            new BiomeDef("frozen_peaks","snow_block","packed_ice","",0,36,2.2f),
            new BiomeDef("stony_peaks","stone","stone","",0,35,2.6f),
            new BiomeDef("cherry_grove",tree:"cherry",density:.026f,height:12),
            new BiomeDef("pale_garden",tree:"pale_oak",density:.03f,height:3),
            new BiomeDef("beach","sand","sand","",0,-15,.2f),
            new BiomeDef("stony_shore","gravel","stone","",0,-12,.5f),
            new BiomeDef("river","gravel","dirt","",0,-21,.2f),
            new BiomeDef("frozen_river","gravel","dirt","",0,-21,.2f),
            new BiomeDef("ocean","gravel","sand","",0,-33,.8f),
            new BiomeDef("warm_ocean","sand","sand","",0,-29,.65f),
            new BiomeDef("frozen_ocean","gravel","sand","",0,-30,.65f),
            new BiomeDef("mushroom_fields","mycelium","dirt","",0,1,.6f),
            new BiomeDef("lush_caves","moss_block","stone","",0),
            new BiomeDef("dripstone_caves","dripstone_block","stone","",0),
            new BiomeDef("deep_dark","sculk","deepslate","",0),
            new BiomeDef("sulfur_caves","sulfur","cinnabar","",0),
            new BiomeDef("nether_wastes","netherrack","netherrack","",0),
            new BiomeDef("crimson_forest","crimson_nylium","netherrack","crimson",.018f),
            new BiomeDef("warped_forest","warped_nylium","netherrack","warped",.02f),
            new BiomeDef("soul_sand_valley","soul_sand","soul_soil","",0),
            new BiomeDef("basalt_deltas","blackstone","basalt","",0),
            new BiomeDef("the_end","end_stone","end_stone","",0),
            new BiomeDef("end_highlands","end_stone","end_stone","",0),
            new BiomeDef("small_end_islands","end_stone","end_stone","",0)
        };
        static readonly Dictionary<string, BiomeDef> byKey = Build();
        static Dictionary<string, BiomeDef> Build()
        {
            var result = new Dictionary<string, BiomeDef>();
            foreach (var b in All) result[b.Key] = b;
            return result;
        }
        public static BiomeDef Get(string key) => byKey.TryGetValue(key, out var b) ? b : All[0];
        public static string Normalize(string value) => (value ?? "plains").Trim().ToLowerInvariant().Replace(' ', '_').Replace('-', '_');
    }
}
