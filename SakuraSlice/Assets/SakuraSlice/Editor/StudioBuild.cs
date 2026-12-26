using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SakuraSlice.Editor
{
    public static class StudioBuild
    {
        private const string ScenePath="Assets/SakuraSlice/Scenes/Restaurant.unity";
        private const string PipelineFolder="Assets/SakuraSlice/Art/RenderPipeline";
        private const string RulesPath="Assets/Resources/SakuraSlice/Config/RestaurantRules.asset";

        [InitializeOnLoadMethod]
        private static void FirstImport()
        {
            if(Application.isBatchMode)return;
            EditorApplication.delayCall+=delegate
            {
                if(EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode)return;
                if(AssetDatabase.LoadAssetAtPath<RestaurantConfig>(RulesPath)==null||
                    AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Resources/SakuraSlice/Animations/Chibi.controller")==null)
                {
                    PrepareProject();
                }
            };
        }

        [MenuItem("Sakura Slice/Prepare editable project")]
        public static void PrepareProject()
        {
            PreparePipeline();
            PreparePlayers();
            AnimationAssets.Ensure();
            RestaurantConfig config=AssetDatabase.LoadAssetAtPath<RestaurantConfig>(RulesPath);
            if(config==null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(RulesPath));
                config=ScriptableObject.CreateInstance<RestaurantConfig>();
                AssetDatabase.CreateAsset(config,RulesPath);
            }
            if(!File.Exists(ScenePath))
            {
                Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                GameObject root=new GameObject("Sakura Slice Restaurant");
                root.AddComponent<RestaurantManager>().SetConfig(config);
                EditorSceneManager.SaveScene(scene,ScenePath);
            }
            else
            {
                Scene scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                RestaurantManager manager=UnityEngine.Object.FindFirstObjectByType<RestaurantManager>();
                if(manager==null)manager=new GameObject("Sakura Slice Restaurant").AddComponent<RestaurantManager>();
                manager.SetConfig(config);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            PrepareAudioImport();
            AssetDatabase.SaveAssets();
            Debug.Log("Sakura Slice project prepared. Open Restaurant.unity and press Play.");
        }

        private static void PreparePipeline()
        {
            Directory.CreateDirectory(PipelineFolder);
            AssetDatabase.Refresh();
            string rendererPath=PipelineFolder+"/SakuraRenderer.asset",pipelinePath=PipelineFolder+"/SakuraURP.asset";
            UniversalRendererData renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if(renderer==null)
            {
                renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.name="Sakura forward renderer";
                AssetDatabase.CreateAsset(renderer,rendererPath);
            }
            UniversalRenderPipelineAsset pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if(pipeline==null)
            {
                pipeline=UniversalRenderPipelineAsset.Create(renderer);
                pipeline.name="Sakura URP";
                AssetDatabase.CreateAsset(pipeline,pipelinePath);
            }
            pipeline.supportsHDR=true;
            pipeline.msaaSampleCount=4;
            pipeline.shadowDistance=36;
            SerializedObject serialized=new SerializedObject(pipeline);
            SetInteger(serialized,"m_MainLightShadowmapResolution",2048);
            SetBoolean(serialized,"m_MainLightShadowsSupported",true);
            SetBoolean(serialized,"m_SoftShadowsSupported",true);
            SetBoolean(serialized,"m_UseSRPBatcher",true);
            SetInteger(serialized,"m_ShadowCascadeCount",2);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline=pipeline;
            QualitySettings.renderPipeline=pipeline;
            EditorUtility.SetDirty(pipeline);
        }

        private static void SetInteger(SerializedObject target,string name,int value)
        {SerializedProperty p=target.FindProperty(name);if(p!=null)p.intValue=value;}
        private static void SetBoolean(SerializedObject target,string name,bool value)
        {SerializedProperty p=target.FindProperty(name);if(p!=null)p.boolValue=value;}

        private static void PreparePlayers()
        {
            PlayerSettings.companyName="Sakura Slice Studio";
            PlayerSettings.productName="Sakura Slice";
            PlayerSettings.bundleVersion="0.1.0";
            PlayerSettings.colorSpace=ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
            PlayerSettings.resizableWindow=true;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.runInBackground=true;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            QualitySettings.vSyncCount=0;
        }

        private static void PrepareAudioImport()
        {
            string[] guids=AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Resources/SakuraSlice/Audio"});
            foreach(string guid in guids)
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                AudioImporter importer=AssetImporter.GetAtPath(path) as AudioImporter;
                if(importer==null)continue;
                AudioImporterSampleSettings settings=importer.defaultSampleSettings;
                bool music=path.EndsWith("/music.wav",StringComparison.OrdinalIgnoreCase);
                settings.loadType=music?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat=music?AudioCompressionFormat.Vorbis:AudioCompressionFormat.ADPCM;
                settings.quality=music?.68f:1f;
                importer.defaultSampleSettings=settings;
                importer.SaveAndReimport();
            }
        }

        [MenuItem("Sakura Slice/Generate visual editing scene")]
        public static void GenerateArtPreview()
        {
            Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var art=new ArtPalette();
            var sim=new RestaurantSimulation(new GameRules());
            Transform root=new GameObject("Editable Sakura Slice art assembly").transform;
            var view=new RestaurantView(root,art,sim.Rules);
            view.Sync(sim);view.Tick(sim,0);
            CharacterArt.Build(art,art.Group("Hana editable character rig",root,ArtPalette.World(RestaurantLayout.Start)),CharacterDesign.Player(),3);
            CharacterArt.Build(art,art.Group("Mei editable customer rig",root,new Vector3(3,0,-3)),CharacterDesign.Customer(0),0);
            Transform cam=art.Group("Preview camera",root,new Vector3(11.4f,19.9f,-17.4f));
            cam.rotation=Quaternion.LookRotation(new Vector3(-11.4f,-19.2f,17.8f));
            Camera camera=cam.gameObject.AddComponent<Camera>();
            camera.orthographic=true;camera.orthographicSize=8.65f;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=ArtPalette.ColorOf("#E1EDE6");
            Transform light=art.Group("Afternoon key light",root,Vector3.zero);
            light.rotation=Quaternion.Euler(48,-31,0);
            Light sun=light.gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.17f;sun.shadows=LightShadows.Soft;
            SavePreviewMaterials(root);
            EditorSceneManager.SaveScene(scene,"Assets/SakuraSlice/Scenes/ArtPreview.unity");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            Debug.Log("Generated ArtPreview.unity. The playable scene uses the same editable mesh and material assets.");
        }

        private static void SavePreviewMaterials(Transform root)
        {
            const string path="Assets/SakuraSlice/Art/PreviewMaterials";
            Directory.CreateDirectory(path);AssetDatabase.Refresh();
            var saved=new Dictionary<Material,Material>();
            foreach(Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material original=renderer.sharedMaterial;
                if(original==null||AssetDatabase.Contains(original))continue;
                Material existing;
                if(!saved.TryGetValue(original,out existing))
                {
                    string materialPath=AssetDatabase.GenerateUniqueAssetPath(path+"/Preview-"+saved.Count+".mat");
                    existing=new Material(original);AssetDatabase.CreateAsset(existing,materialPath);saved[original]=existing;
                }
                renderer.sharedMaterial=existing;
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Sakura Slice/Build Windows prototype")]
        public static void BuildWindows()
        {
            PrepareProject();
            string output=Argument("-sakura-build");
            if(string.IsNullOrEmpty(output))output="Builds/Windows/Sakura Slice.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            BuildPlayerOptions options=new BuildPlayerOptions{
                scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.None};
            BuildReport report=BuildPipeline.BuildPlayer(options);
            Debug.Log("Sakura Slice build: "+report.summary.result+" · "+report.summary.totalSize+" bytes.");
            if(report.summary.result!=BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build failed: "+report.summary.result);
        }

        private static string Argument(string key)
        {
            string[] args=Environment.GetCommandLineArgs();
            for(int i=0;i<args.Length-1;i++)if(args[i]==key)return args[i+1];
            return null;
        }
    }
}
