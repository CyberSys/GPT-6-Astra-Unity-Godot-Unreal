using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    [Serializable]
    public sealed class MobDef
    {
        public string Key, Name, Rig, Food, Projectile;
        public float Health = 20, Speed = 2, Attack = 3, Range = 1.6f, Width = .7f, Height = 1.5f;
        public bool Hostile, Boss, Neutral, Flying, Aquatic;
        public Color Color, Accent;
        public int XP = 3;
        public string[] Drops;
    }

    public static class MobDefinitions
    {
        public static List<MobDef> Create()
        {
            var list = new List<MobDef>();
            Add(list,"pig","Pig","pig",10,2,false,"e99b9b","b9626e","raw_porkchop","carrot");
            Add(list,"cow","Cow","cow",10,1.8f,false,"695548","eee8da","raw_beef leather","wheat");
            Add(list,"sheep","Sheep","sheep",8,1.8f,false,"e8e3cf","8e7764","raw_mutton white_wool","wheat");
            Add(list,"chicken","Chicken","chicken",4,2,false,"eee9d5","cf3935","raw_chicken feather","wheat_seeds");
            Add(list,"villager","Villager","villager",20,1.7f,false,"946044","b28960","emerald");
            Add(list,"horse","Horse","horse",30,3,false,"8b5733","352b28","leather","wheat");
            Add(list,"wolf","Wolf","wolf",20,3,false,"a6a79f","e3e3d9","","bone",neutral:true);
            Add(list,"iron_golem","Iron Golem","golem",100,1.6f,false,"d0d0bb","607647","iron_ingot",attack:14);
            Add(list,"zombie","Zombie","humanoid",20,2.1f,true,"659555","388891","rotten_flesh");
            Add(list,"skeleton","Skeleton","skeleton",20,2.4f,true,"cfccb2","807d6c","bone arrow",projectile:"arrow");
            Add(list,"creeper","Creeper","creeper",20,2.1f,true,"62994b","34563a","gunpowder");
            Add(list,"spider","Spider","spider",16,3.3f,true,"443b34","d83135","string spider_eye",neutral:true);
            Add(list,"enderman","Enderman","enderman",40,3.5f,true,"24232b","ce4bd5","ender_pearl",neutral:true,attack:7);
            Add(list,"slime","Slime","slime",16,2.1f,true,"80ba5c","335a3c","slime_ball");
            Add(list,"witch","Witch","witch",26,1.8f,true,"67436f","597248","redstone glowstone_dust",projectile:"potion");
            Add(list,"drowned","Drowned","humanoid",20,1.9f,true,"4d9186","76754f","rotten_flesh copper_ingot",projectile:"trident");
            Add(list,"ghast","Ghast","ghast",10,2.4f,true,"e7e4d7","817879","ghast_tear gunpowder",fly:true,projectile:"fireball");
            Add(list,"blaze","Blaze","blaze",20,2.7f,true,"dda82e","70410e","blaze_rod",fly:true,projectile:"flame");
            Add(list,"piglin","Piglin","piglin",16,2.4f,true,"cc9980","746042","gold_nugget",neutral:true);
            Add(list,"zombified_piglin","Zombified Piglin","piglin",20,2.1f,true,"8d9f6c","d39187","rotten_flesh gold_nugget",neutral:true);
            Add(list,"hoglin","Hoglin","hoglin",40,2.6f,true,"a4785c","634730","raw_porkchop leather","crimson_fungus",attack:6);
            Add(list,"magma_cube","Magma Cube","magma",16,2,true,"4a2524","e6a02b","magma_cream");
            Add(list,"wither_skeleton","Wither Skeleton","skeleton",20,2.6f,true,"434342","69665b","bone coal",attack:5);
            Add(list,"strider","Strider","strider",20,2,false,"ad514e","b3988f","string","warped_fungus");
            Add(list,"shulker","Shulker","shulker",30,0,true,"956caa","e3d9a6","shulker_shell",projectile:"shulker_bullet");
            Add(list,"ender_dragon","Ender Dragon","dragon",200,13,true,"292932","8c68ad","",fly:true,projectile:"dragon_breath",boss:true,attack:12);
            Add(list,"wither","Wither","wither",300,4,true,"34363d","acaeaa","nether_star",fly:true,projectile:"wither_skull",boss:true,attack:10);

            Add(list,"allay","Allay","fairy",20,2.8f,false,"63d5e8","dcffff","",fly:true);
            Add(list,"armadillo","Armadillo","armadillo",12,1.6f,false,"a67c70","785647","armadillo_scute","spider_eye");
            Add(list,"axolotl","Axolotl","axolotl",14,2,false,"e9b2cb","b95693","","tropical_fish_bucket",water:true);
            Add(list,"bat","Bat","bat",6,3,false,"524133","916f54","",fly:true);
            Add(list,"camel","Camel","camel",32,2.8f,false,"c4a567","765b35","leather","cactus");
            Add(list,"cat","Cat","cat",10,3,false,"c68e58","ead6af","string","raw_cod");
            Add(list,"cod","Cod","fish",3,2,false,"afa785","725a42","raw_cod",water:true);
            Add(list,"dolphin","Dolphin","dolphin",10,3.8f,false,"799da7","c5d0cd","raw_cod","raw_cod",water:true);
            Add(list,"donkey","Donkey","horse",25,2.6f,false,"8a8274","c2b5a3","leather","wheat");
            Add(list,"fox","Fox","fox",10,3,false,"cd7037","ece1c4","","sweet_berries");
            Add(list,"frog","Frog","frog",10,1.4f,false,"b89067","e1cf96","","slime_ball");
            Add(list,"glow_squid","Glow Squid","squid",10,1.8f,false,"369f9c","b1e4b6","glow_ink_sac",water:true);
            Add(list,"goat","Goat","goat",10,2.6f,false,"e8e5d3","8e8372","","wheat");
            Add(list,"happy_ghast","Happy Ghast","happy_ghast",20,3,false,"e6e4d6","8caaa9","","snowball",fly:true);
            Add(list,"ghastling","Ghastling","happy_ghast",10,2.2f,false,"efece1","a1bdc0","","snowball",fly:true);
            Add(list,"llama","Llama","llama",25,2,false,"d1bb8c","6f4f34","leather","wheat");
            Add(list,"mooshroom","Mooshroom","cow",10,1.8f,false,"b43930","e6dcca","raw_beef leather red_mushroom","wheat");
            Add(list,"mule","Mule","horse",25,2.6f,false,"8e6c4e","443329","leather","wheat");
            Add(list,"nautilus","Nautilus","nautilus",15,2,false,"d8b590","a96f54","nautilus_shell",water:true);
            Add(list,"ocelot","Ocelot","cat",10,3.5f,false,"d8b45a","7e622c","","raw_cod");
            Add(list,"panda","Panda","bear",20,1.5f,false,"e5e3d6","353535","bamboo","bamboo");
            Add(list,"parrot","Parrot","parrot",6,2.4f,false,"cc4840","45a8ac","feather","wheat_seeds",fly:true);
            Add(list,"polar_bear","Polar Bear","bear",30,2.4f,false,"e4e5da","8e9693","raw_cod",neutral:true,attack:6);
            Add(list,"pufferfish","Pufferfish","pufferfish",3,1.4f,false,"d5ba5b","fff0b5","pufferfish",water:true);
            Add(list,"rabbit","Rabbit","rabbit",3,2.8f,false,"aa8b6f","e0c7a3","raw_rabbit rabbit_hide","carrot");
            Add(list,"salmon","Salmon","fish",3,2.8f,false,"b27365","547f70","raw_salmon",water:true);
            Add(list,"skeleton_horse","Skeleton Horse","horse",15,3.5f,false,"dedaca","918d81","bone");
            Add(list,"sniffer","Sniffer","sniffer",14,1.3f,false,"657a3a","a16538","","torchflower_seeds");
            Add(list,"snow_golem","Snow Golem","snow_golem",4,2,false,"e9edf0","b8772f","snowball",projectile:"snowball");
            Add(list,"squid","Squid","squid",10,1.7f,false,"344e69","778da0","ink_sac",water:true);
            Add(list,"tadpole","Tadpole","tadpole",6,1.5f,false,"655338","b2916d","","slime_ball",water:true);
            Add(list,"trader_llama","Trader Llama","llama",25,2,false,"ddd2b3","42678d","leather","wheat");
            Add(list,"tropical_fish","Tropical Fish","fish",3,2,false,"ef9b48","efeee1","tropical_fish",water:true);
            Add(list,"turtle","Turtle","turtle",30,1.2f,false,"657b40","b9b45d","scute","seagrass");
            Add(list,"wandering_trader","Wandering Trader","villager",20,1.8f,false,"466c9a","c8a64e","emerald");
            Add(list,"zombie_horse","Zombie Horse","horse",15,3,false,"677d44","344237","rotten_flesh");
            Add(list,"copper_golem","Copper Golem","copper_golem",20,1.7f,false,"b67950","56927a","copper_ingot");
            Add(list,"sulfur_cube","Sulfur Cube","sulfur",16,1.5f,false,"c6ba43","e6de78","sulfur");

            Add(list,"bee","Bee","bee",10,3,false,"d6ad39","423b32","honeycomb",neutral:true,fly:true);
            Add(list,"bogged","Bogged","skeleton",16,2.2f,true,"869777","556e42","bone arrow red_mushroom",projectile:"arrow");
            Add(list,"breeze","Breeze","breeze",30,3.3f,true,"8aa6b9","d0e3e6","breeze_rod",fly:true,projectile:"wind_charge");
            Add(list,"cave_spider","Cave Spider","spider",12,3.2f,true,"28535b","be383c","string spider_eye");
            Add(list,"creaking","Creaking","creaking",60,3.4f,true,"746b5e","eaae48","pale_oak_log",attack:6);
            Add(list,"elder_guardian","Elder Guardian","guardian",80,2.2f,true,"a39c85","7c7466","prismarine_shard raw_cod",water:true,projectile:"guardian_ray");
            Add(list,"endermite","Endermite","silverfish",8,2.8f,true,"735d94","cc92d8","");
            Add(list,"evoker","Evoker","villager",24,2.2f,true,"454443","b9b8ad","totem_of_undying emerald",projectile:"magic");
            Add(list,"guardian","Guardian","guardian",30,2.8f,true,"658980","d1aa69","prismarine_shard raw_cod",water:true,projectile:"guardian_ray");
            Add(list,"husk","Husk","humanoid",20,2,true,"8d805b","8d8165","rotten_flesh");
            Add(list,"parched","Parched","skeleton",20,2.2f,true,"b9a477","9c6e4c","bone arrow",projectile:"arrow");
            Add(list,"phantom","Phantom","phantom",20,5,true,"496e8b","cad9c8","phantom_membrane",fly:true);
            Add(list,"piglin_brute","Piglin Brute","piglin",50,2.8f,true,"c7957c","51463e","gold_nugget",attack:7);
            Add(list,"pillager","Pillager","villager",24,2.4f,true,"797d7c","795546","arrow emerald",projectile:"arrow");
            Add(list,"ravager","Ravager","ravager",100,2.5f,true,"77716b","aea697","saddle",attack:12);
            Add(list,"silverfish","Silverfish","silverfish",8,2.8f,true,"8d9292","555e5f","");
            Add(list,"stray","Stray","skeleton",20,2.3f,true,"bcc9c9","5e7c8b","bone arrow",projectile:"arrow");
            Add(list,"vex","Vex","fairy",14,4,true,"a2b8c9","dce3ed","",fly:true);
            Add(list,"vindicator","Vindicator","villager",24,2.8f,true,"7d8380","53576b","emerald",attack:7);
            Add(list,"warden","Warden","warden",250,2.8f,true,"274d4d","c8d2b8","sculk",projectile:"sonic",attack:18);
            Add(list,"zoglin","Zoglin","hoglin",40,2.8f,true,"998779","7b9a60","rotten_flesh",attack:6);
            Add(list,"zombie_villager","Zombie Villager","villager",20,2,true,"7a985b","77523c","rotten_flesh");
            Add(list,"zombie_nautilus","Zombie Nautilus","nautilus",20,2.2f,true,"719582","816954","nautilus_shell rotten_flesh",water:true);
            Add(list,"camel_husk","Camel Husk","camel",32,2.7f,true,"a58b5e","655139","rotten_flesh");
            Add(list,"end_crystal","End Crystal","crystal",5,0,false,"d99bda","745595","");
            return list;
        }

        static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        static void Add(List<MobDef> list,string key,string name,string rig,float hp,float speed,bool hostile,
            string color,string accent,string drops,string food="",bool neutral=false,bool fly=false,bool water=false,
            string projectile="",bool boss=false,float attack=3)
        {
            var d = new MobDef {Key=key,Name=name,Rig=rig,Health=hp,Speed=speed,Hostile=hostile,Neutral=neutral,
                Color=Hex(color),Accent=Hex(accent),Drops=drops.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries),Food=food,
                Flying=fly,Aquatic=water,Projectile=projectile,Boss=boss,Attack=attack,XP=boss?200:hostile?5:2};
            switch(rig)
            {
                case "pig": case "wolf": case "cat": case "fox": d.Height=.9f; d.Width=.8f; break;
                case "cow": case "sheep": case "goat": d.Height=1.35f; d.Width=.9f; break;
                case "horse": case "llama": case "camel": d.Height=2; d.Width=1.1f; break;
                case "golem": case "warden": case "creaking": d.Height=2.8f; d.Width=1.3f; break;
                case "enderman": d.Height=2.9f; d.Width=.6f; break;
                case "dragon": d.Height=3; d.Width=5; break;
                case "ghast": case "happy_ghast": d.Height=3.6f; d.Width=3.2f; break;
                case "wither": d.Height=3.2f; d.Width=2.8f; break;
                case "spider": d.Height=.8f; d.Width=1.35f; break;
                case "fish": case "tadpole": case "silverfish": d.Height=.4f; d.Width=.5f; break;
                case "chicken": case "frog": case "rabbit": case "bee": case "bat": case "fairy": case "parrot": d.Height=.8f; d.Width=.45f; break;
                case "turtle": case "axolotl": case "armadillo": d.Height=.65f; d.Width=.8f; break;
                case "hoglin": case "bear": case "ravager": case "sniffer": d.Height=1.6f; d.Width=1.5f; break;
                case "crystal": d.Height=2; d.Width=1.2f; break;
                default: d.Height=1.8f; break;
            }
            if(key=="ghastling") { d.Width=1.4f; d.Height=1.5f; }
            if(key=="cave_spider") { d.Width=.8f; d.Height=.5f; }
            if(key=="elder_guardian") { d.Width=2; d.Height=2; }
            if(rig=="slime"||rig=="magma"||rig=="sulfur") { d.Width=1.2f; d.Height=1.2f; }
            list.Add(d);
        }
    }
}
