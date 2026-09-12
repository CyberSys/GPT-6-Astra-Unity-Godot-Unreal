#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Astra.Editor
{
    public static class Automation
    {
        const string ScenePath = "Assets/_Game/Generated/Scenes/Blocklands.unity";
        [MenuItem("Tools/Astra Minecraft/Prepare Project and Validate")]
        public static void Prepare()
        {
            Catalog.Initialize(); VisualAssets.Initialize();
            VisualAssets.ExportGeneratedAssets();
            InvokeOptional("Astra.Editor.MobAssetExporter", "ExportAll");
            Directory.CreateDirectory("Assets/_Game/Generated/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Astra Blocklands — press Play"); root.AddComponent<Game>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Astra Original Worlds";
            PlayerSettings.productName = "Astra Blocklands";
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true; PlayerSettings.resizableWindow = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(UnityEditor.Build.NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
            EnsureShader("Astra/PixelVoxel"); EnsureShader("Universal Render Pipeline/Unlit"); EnsureShader("Sprites/Default");
            EnsureShader("Hidden/Universal Render Pipeline/GaussianDepthOfField");
            EnsureShader("Hidden/Universal Render Pipeline/BokehDepthOfField");
            EnsureShader("Hidden/Universal Render Pipeline/PaniniProjection");
            // URP's existing PC asset remains active; warm extra light counts for torches.
            var pipeline = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (pipeline != null)
            {
                GraphicsSettings.defaultRenderPipeline = pipeline;
                QualitySettings.renderPipeline = pipeline;
                pipeline.supportsHDR = false; pipeline.msaaSampleCount = 1;
                EditorUtility.SetDirty(pipeline);
            }
            AssetDatabase.SaveAssets();
            Validate();
            Debug.Log("ASTRA_PREPARE_SUCCESS");
        }
        static void EnsureShader(string name)
        {
            var shader = Shader.Find(name); if (shader == null) throw new Exception("Missing shader: " + name);
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var shaders = settings.FindProperty("m_AlwaysIncludedShaders");
            for (int i = 0; i < shaders.arraySize; i++) if (shaders.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            shaders.arraySize++; shaders.GetArrayElementAtIndex(shaders.arraySize - 1).objectReferenceValue = shader; settings.ApplyModifiedProperties();
        }
        static object InvokeOptional(string typeName, string method)
        {
            var type = typeof(Automation).Assembly.GetType(typeName) ?? typeof(Game).Assembly.GetType(typeName);
            if (type == null) { Debug.Log("Optional validation/export pending: " + typeName); return null; }
            return type.GetMethod(method, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public)?.Invoke(null, null);
        }
        [MenuItem("Tools/Astra Minecraft/Run Validation")]
        public static void Validate()
        {
            var results = new List<string>(); Catalog.Initialize(); VisualAssets.Initialize();
            Check(Catalog.Blocks.Count > 150,"Broad block registry",results);
            Check(Catalog.Items.Count > Catalog.Blocks.Count,"Items and blocks catalog",results);
            Check(Catalog.Recipes.Count > 100,"Generated recipe families",results);
            var inv = new Inventory(); Check(inv.Add("oak_log",64)==0,"Inventory adds stack",results);
            Check(inv.Remove("oak_log",20) && inv.Count("oak_log")==44,"Inventory count/removal",results);
            Check(!inv.Remove("diamond",1),"Inventory rejects missing item",results);
            var grid = new ItemStack[4] {new ItemStack("oak_planks"),new ItemStack("oak_planks"),new ItemStack("oak_planks"),new ItemStack("oak_planks")};
            Check(CraftingLogic.MatchGrid(grid,2)?.Output=="crafting_table","2x2 crafting table recipe",results);
            grid = new ItemStack[4] {new ItemStack("oak_log"),new ItemStack(),new ItemStack(),new ItemStack()};
            Check(CraftingLogic.MatchGrid(grid,2)?.Output=="oak_planks","Log to planks progression",results);
            var catalogTests=InvokeOptional("Astra.Editor.CatalogValidation","Run");if(catalogTests is string[] ct)results.AddRange(ct);
            var worldTests=InvokeOptional("Astra.Editor.WorldValidation","Run");if(worldTests is string[] wt)results.AddRange(wt);
            Directory.CreateDirectory(".astra-run");File.WriteAllLines(".astra-run/editor-validation.txt",results);
            Debug.Log("ASTRA_EDITOR_VALIDATION_SUCCESS checks="+results.Count);
        }
        static void Check(bool test,string name,List<string> results){if(!test)throw new Exception("ASTRA_VALIDATION_FAILED "+name);results.Add("PASS "+name);}
        [MenuItem("Tools/Astra Minecraft/Build Windows Player")]
        public static void BuildWindows()
        {
            if(!File.Exists(ScenePath))Prepare();else Validate();
            Directory.CreateDirectory("Builds/Windows");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=new[]{ScenePath},locationPathName="Builds/Windows/AstraBlocklands.exe",target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.None
            });
            File.WriteAllText(".astra-run/build-result.txt",$"Result: {report.summary.result}\nSize bytes: {report.summary.totalSize}\nDuration: {report.summary.totalTime}\nErrors: {report.summary.totalErrors}\nWarnings: {report.summary.totalWarnings}\n");
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Windows build failed");
            Debug.Log("ASTRA_BUILD_SUCCESS");
        }
        [MenuItem("Tools/Astra Minecraft/Build macOS Player")]
        public static void BuildMacOS()
        {
            if(!File.Exists(ScenePath))Prepare();else Validate();
            EditorUserBuildSettings.SetPlatformSettings(BuildPipeline.GetBuildTargetName(BuildTarget.StandaloneOSX),"Architecture","x64ARM64");
            PlayerSettings.SetArchitecture(UnityEditor.Build.NamedBuildTarget.Standalone, 2); // Universal: Intel 64-bit + Apple Silicon
            Directory.CreateDirectory("Play Builds/macOS");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=new[]{ScenePath},locationPathName="Play Builds/macOS/Astra Blocklands.app",target=BuildTarget.StandaloneOSX,
                options=BuildOptions.None
            });
            Directory.CreateDirectory(".astra-run");
            File.WriteAllText(".astra-run/build-macos-result.txt",$"Result: {report.summary.result}\nSize bytes: {report.summary.totalSize}\nDuration: {report.summary.totalTime}\nErrors: {report.summary.totalErrors}\nWarnings: {report.summary.totalWarnings}\n");
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("macOS build failed");
            Debug.Log("ASTRA_MACOS_BUILD_SUCCESS");
        }
        public static void Batch()
        {
            try{Prepare();BuildWindows();EditorApplication.Exit(0);}
            catch(Exception e){Debug.LogException(e);File.WriteAllText(".astra-run/automation-error.txt",e.ToString());EditorApplication.Exit(1);}
        }
    }
}
#endif
