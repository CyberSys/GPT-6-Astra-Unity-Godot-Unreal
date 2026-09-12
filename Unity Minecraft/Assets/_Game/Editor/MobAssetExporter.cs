#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Astra.Editor
{
    /// <summary>Reproducible, persistent visual prefabs for every runtime articulated mob rig.</summary>
    public static class MobAssetExporter
    {
        const string Root = "Assets/_Game/Generated/Mobs";
        static readonly Dictionary<Mesh,Mesh> meshes = new Dictionary<Mesh,Mesh>();
        static readonly Dictionary<Material,Material> materials = new Dictionary<Material,Material>();
        static readonly Dictionary<Texture2D,Texture2D> textures = new Dictionary<Texture2D,Texture2D>();
        [MenuItem("Tools/Astra Minecraft/Rebuild Mob Rigs")]
        public static void ExportAll()
        {
            Catalog.Initialize();VisualAssets.Initialize();
            foreach(string folder in new[]{Root,Root+"/Meshes",Root+"/Materials",Root+"/Textures"})Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();meshes.Clear();materials.Clear();textures.Clear();
            var definitions=MobDefinitions.Create();
            foreach(var def in definitions)
            {
                var go=new GameObject(def.Name+" — original articulated rig");
                try
                {
                    MobRig rig=MobRig.Create(def,go.transform);
                    rig.Animate(0,0,0,0,false,false,0,0);
                    int ordinal=0;
                    foreach(var filter in go.GetComponentsInChildren<MeshFilter>(true))
                    {
                        Mesh source=filter.sharedMesh;if(!source)continue;
                        if(!meshes.TryGetValue(source,out var saved))
                        {
                            string path=Root+"/Meshes/"+(source==MobRig.CubeMesh?"SharedCuboid":def.Key+"_"+ordinal)+".asset";
                            saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                            if(!saved){saved=UnityEngine.Object.Instantiate(source);saved.name=source.name;saved.hideFlags=HideFlags.None;AssetDatabase.CreateAsset(saved,path);}
                            else{EditorUtility.CopySerialized(source,saved);saved.hideFlags=HideFlags.None;EditorUtility.SetDirty(saved);}
                            meshes[source]=saved;
                        }
                        filter.sharedMesh=saved;ordinal++;
                    }
                    foreach(var renderer in go.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats=renderer.sharedMaterials;
                        for(int i=0;i<mats.Length;i++)mats[i]=Persist(mats[i]);
                        renderer.sharedMaterials=mats;
                    }
                    PrefabUtility.SaveAsPrefabAsset(go,Root+"/"+def.Key+".prefab");
                }
                finally{UnityEngine.Object.DestroyImmediate(go);}
            }
            File.WriteAllText(Root+"/RIG_MANIFEST.md","# Original generated mob visual rigs\n\n"+definitions.Count+" articulated cuboid rigs. All pixels, cuboid meshes, wing membranes and equipment are generated from MobDefinitions and MobRig. Runtime MobSystem attaches behavior and drives procedural joint animation; these prefabs preserve the authored visual hierarchies for inspection and reuse. Regenerate with Tools > Astra Minecraft > Rebuild Mob Rigs.\n");
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Debug.Log("ASTRA_MOB_ASSETS rigs="+definitions.Count+" meshes="+meshes.Count+" materials="+materials.Count+" textures="+textures.Count);
        }
        static Material Persist(Material source)
        {
            if(!source)return null;if(materials.TryGetValue(source,out var result))return result;
            string path=Root+"/Materials/"+Safe(source.name)+".mat";
            result=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!result){result=new Material(source);result.hideFlags=HideFlags.None;AssetDatabase.CreateAsset(result,path);}else EditorUtility.CopySerialized(source,result);
            result.hideFlags=HideFlags.None;
            foreach(string property in source.GetTexturePropertyNames())
            {
                var original=source.GetTexture(property) as Texture2D;if(!original)continue;
                if(!textures.TryGetValue(original,out var saved))
                {
                    string texPath=Root+"/Textures/"+Safe(original.name)+".asset";
                    saved=AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                    if(!saved){saved=UnityEngine.Object.Instantiate(original);saved.name=original.name;saved.hideFlags=HideFlags.None;AssetDatabase.CreateAsset(saved,texPath);}else EditorUtility.CopySerialized(original,saved);
                    saved.hideFlags=HideFlags.None;saved.filterMode=FilterMode.Point;saved.wrapMode=TextureWrapMode.Clamp;EditorUtility.SetDirty(saved);textures[original]=saved;
                }
                result.SetTexture(property,saved);
            }
            EditorUtility.SetDirty(result);materials[source]=result;return result;
        }
        static string Safe(string text)
        {
            uint hash=2166136261;
            var chars=text.ToCharArray();
            for(int i=0;i<chars.Length;i++){unchecked{hash=(hash^chars[i])*16777619;}if(!char.IsLetterOrDigit(chars[i])&&chars[i]!='_')chars[i]='_';}
            string clean=new string(chars);if(clean.Length>96)clean=clean.Substring(0,96);
            return clean+"_"+hash.ToString("x8");
        }
    }
}
#endif
