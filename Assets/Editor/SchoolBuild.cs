using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
using HighSchoolSimulator.Core;
using HighSchoolSimulator.UnityClient;

namespace HighSchoolSimulator.Editor
{
    public static class SchoolBuild
    {
        const string ScenePath="Assets/Scenes/September.unity";
        const string Settings="Assets/SchoolSettings/";
        static bool preparing;
        [InitializeOnLoadMethod]
        static void Init()
        {
            if(Application.isBatchMode)return;
            EditorApplication.delayCall+=()=>
            {
                if(!EditorApplication.isPlayingOrWillChangePlaymode && !File.Exists(ScenePath)) Prepare();
            };
        }
        static T Ensure<T>(string path,Func<T> build) where T:UnityEngine.Object
        {
            var obj=AssetDatabase.LoadAssetAtPath<T>(path);
            if(obj!=null)return obj;
            if(File.Exists(path))throw new IOException($"Cannot read {path} as {typeof(T).Name}. Existing file left intact.");
            obj=build();
            AssetDatabase.CreateAsset(obj,path);
            if(!AssetDatabase.Contains(obj))throw new IOException("Asset creation failed: "+path);
            return obj;
        }
        static Shader RequiredShader(string name)
        {
            var shader=Shader.Find(name);
            if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Shader missing, unsupported or failed to compile: "+name);
            return shader;
        }
        static T RequiredAsset<T>(string path) where T:UnityEngine.Object
        {
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!asset)throw new InvalidDataException($"Missing {typeof(T).Name}: {path}");
            return asset;
        }
        // Import C#-generated scene dependencies explicitly. The sRGB world maps and
        // raw linear GL normals use the same UVs and mip chain. Do not repack as DXT5nm.
        static Texture2D ArtTexture(string path,bool srgb,int width=2048,int height=2048,bool poster=false)
        {
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!importer)throw new InvalidDataException("Missing school texture "+path);
            var wrap=poster ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            var filter=poster ? FilterMode.Bilinear : FilterMode.Trilinear;
            int aniso=poster ? 1 : 16;
            if(importer.textureType!=TextureImporterType.Default || importer.sRGBTexture!=srgb ||
               importer.npotScale!=TextureImporterNPOTScale.None || importer.maxTextureSize!=2048 ||
               importer.mipmapEnabled==poster || importer.wrapMode!=wrap || importer.streamingMipmaps ||
               importer.filterMode!=filter || importer.anisoLevel!=aniso ||
               importer.textureCompression!=TextureImporterCompression.Uncompressed ||
               (!poster && (!importer.ignoreMipmapLimit || importer.mipmapFilter!=TextureImporterMipFilter.KaiserFilter)))
            {
                importer.textureType=TextureImporterType.Default;
                importer.sRGBTexture=srgb;
                importer.npotScale=TextureImporterNPOTScale.None;
                importer.maxTextureSize=2048;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.streamingMipmaps=false;
                importer.mipmapEnabled=!poster;
                if(!poster)
                {
                    importer.ignoreMipmapLimit=true;
                    importer.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
                }
                importer.wrapMode=wrap;
                importer.filterMode=filter;
                importer.anisoLevel=aniso;
                importer.SaveAndReimport();
            }
            var texture=RequiredAsset<Texture2D>(path);
            if(texture.width!=width || texture.height!=height || (poster ? texture.mipmapCount!=1 : texture.mipmapCount<2))
                throw new InvalidDataException($"Unexpected image size or mip chain for {path}: {texture.width}x{texture.height}");
            Debug.Log($"SCHOOL_ART {texture.name} {texture.width}x{texture.height} {texture.format} mips={texture.mipmapCount} AF={texture.anisoLevel} sRGB={srgb}");
            return texture;
        }
        static Texture2D Paving(string suffix,bool srgb)
        {
            return ArtTexture("Assets/textures/campus/concrete_049_"+suffix+"_2k.jpg",srgb);
        }
        static void PrepareMaterials()
        {
            var toon=RequiredShader("Wuwan/September Toon");
            var sky=RequiredShader("Wuwan/September Sky");
            var surface=Ensure("Assets/Resources/SchoolSurface.mat",()=>new Material(toon));
            if(surface.shader!=toon)throw new InvalidOperationException("SchoolSurface.mat requires Wuwan/September Toon.");
            surface.SetTexture("_PavingColor",Paving("albedo",true));
            surface.SetTexture("_PavingNormal",Paving("normal_gl",false));
            surface.SetTexture("_PavingRoughness",Paving("roughness",false));
            // Earlier preparations persisted a 3.8-metre repeat for 1K paving.
            if(Mathf.Approximately(surface.GetFloat("_TileMetres"),3.8f))surface.SetFloat("_TileMetres",2.4f);
            EditorUtility.SetDirty(surface);
            var emitter=Ensure("Assets/Resources/SchoolEmitter.mat",()=>new Material(surface));
            if(emitter.shader!=toon || !emitter.HasProperty("_EmissionColor"))
                throw new InvalidOperationException("SchoolEmitter.mat requires September Toon with _EmissionColor.");
            // Reused emitter assets must also drop references to the superseded 1K maps.
            foreach(string key in new[]{"_PavingColor","_PavingNormal","_PavingRoughness"})
                emitter.SetTexture(key,surface.GetTexture(key));
            emitter.EnableKeyword("_EMISSION");
            emitter.globalIlluminationFlags &= ~MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if(emitter.GetColor("_EmissionColor").maxColorComponent<=0)emitter.SetColor("_EmissionColor",Color.white);
            EditorUtility.SetDirty(emitter);
            var skyMaterial=Ensure("Assets/Resources/SchoolSky.mat",()=>new Material(sky));
            if(skyMaterial.shader!=sky)throw new InvalidOperationException("SchoolSky.mat requires Wuwan/September Sky.");
        }
        static void BindSceneAssets(Scene scene)
        {
            SchoolPlayer player=null;
            foreach(var root in scene.GetRootGameObjects())
            foreach(var found in root.GetComponentsInChildren<SchoolPlayer>(true))
            {
                if(player)throw new InvalidOperationException("September needs exactly one SchoolPlayer.");
                player=found;
            }
            if(!player)player=new GameObject("Wuwan / September").AddComponent<SchoolPlayer>();
            const string font="Assets/fonts/noto_sans_sc/noto_sans_sc_";
            const string icon="Assets/icons/hud/hud_";
            const string desk="Assets/models/classroom/";
            player.BindArtwork(
                RequiredAsset<Font>(font+"regular.ttf"),RequiredAsset<Font>(font+"bold.ttf"),
                File.ReadAllText(icon+"calendar.svg"),File.ReadAllText(icon+"clock.svg"),
                RequiredAsset<TextAsset>(desk+"school_desk_mesh.json"),
                ArtTexture(desk+"textures/school_desk_albedo_2k.jpg",true),
                ArtTexture(desk+"textures/school_desk_normal_gl.exr",false,1024,1024),
                ArtTexture(desk+"textures/school_desk_roughness.jpg",false,1024,1024),
                ArtTexture(desk+"textures/school_desk_metallic.exr",false,1024,1024));
            player.BindPoster(ArtTexture("Assets/art/september_sky.jpg",true,1920,1080,poster:true));
            EditorUtility.SetDirty(player);
        }
        static void PrepareScene()
        {
            // Fog stripping inspects the saved scene before SchoolLighting can run.
            var previous=SceneManager.GetActiveScene();
            var scene=SceneManager.GetSceneByPath(ScenePath);
            bool exists=File.Exists(ScenePath);
            bool listed=scene.IsValid();
            bool loaded=listed && scene.isLoaded;
            if(loaded && scene.isDirty)
                throw new InvalidOperationException("Save pending changes to "+ScenePath+" before preparing the build.");
            // A fresh batch import starts with a single untitled scene. Unity refuses
            // additive scene operations until it has a path. Never discard user edits.
            bool replaceBlank = !loaded && SceneManager.sceneCount == 1 && previous.IsValid() &&
                                string.IsNullOrEmpty(previous.path);
            if(replaceBlank && previous.isDirty)
                throw new InvalidOperationException("Save the untitled scene before preparing September.");
            if(!loaded)
                scene=exists ? EditorSceneManager.OpenScene(ScenePath,replaceBlank ? OpenSceneMode.Single : OpenSceneMode.Additive)
                             : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,replaceBlank ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                if(!scene.IsValid() || !scene.isLoaded ||
                    (SceneManager.GetActiveScene()!=scene && !SceneManager.SetActiveScene(scene)))
                    throw new InvalidOperationException("Could not activate "+ScenePath);
                BindSceneAssets(scene);
                RenderSettings.fogMode=FogMode.Linear;
                RenderSettings.fog=true;
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Scene save failed: "+ScenePath);
            }
            finally
            {
                if(previous.IsValid() && previous.isLoaded && previous!=scene)SceneManager.SetActiveScene(previous);
                if(!loaded && !replaceBlank && scene.IsValid() && scene.isLoaded)EditorSceneManager.CloseScene(scene,!listed);
            }
        }
        [MenuItem("School/Prepare September")]
        public static void Prepare()
        {
            if(preparing)throw new InvalidOperationException("September preparation is already running.");
            preparing=true;
            try { PrepareAssets(); }
            finally { preparing=false; }
        }
        static void PrepareAssets()
        {
            foreach(string name in new[]{"Scenes","SchoolSettings","Resources"})
                if(!AssetDatabase.IsValidFolder("Assets/"+name))AssetDatabase.CreateFolder("Assets",name);
            var data=Ensure(Settings+"SchoolRenderer.asset",()=>ScriptableObject.CreateInstance<UniversalRendererData>());
            // Campus meshes are batched by color and span more point lights than Forward allows per object.
            data.renderingMode=RenderingMode.ForwardPlus;
            EditorUtility.SetDirty(data);
            var pipeline=Ensure(Settings+"SchoolURP.asset",()=>UniversalRenderPipelineAsset.Create(data));
            // URP exposes these options with internal setters. Persist them via the editor.
            var serialized=new SerializedObject(pipeline);
            var renderers=serialized.FindProperty("m_RendererDataList");
            int index=serialized.FindProperty("m_DefaultRendererIndex")?.intValue ?? -1;
            if(renderers==null || index<0 || index>=renderers.arraySize ||
                renderers.GetArrayElementAtIndex(index).objectReferenceValue!=data)
                throw new InvalidOperationException("SchoolURP.asset must use SchoolRenderer.asset as its default renderer.");
            void Enable(string key)
            {
                var option=serialized.FindProperty(key);
                if(option==null)throw new InvalidOperationException("Unsupported URP asset field "+key);
                option.boolValue=true;
            }
            Enable("m_MainLightShadowsSupported");
            Enable("m_SoftShadowsSupported");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            pipeline.shadowCascadeCount=2;
            pipeline.cascade2Split=.32f;
            pipeline.shadowDistance=58;
            pipeline.mainLightShadowmapResolution=2048;
            pipeline.shadowDepthBias=.7f;
            pipeline.shadowNormalBias=.5f;
            pipeline.renderScale=1f;
            pipeline.msaaSampleCount=4;
            pipeline.supportsHDR=true;
            if(!pipeline.supportsMainLightShadows || !pipeline.supportsSoftShadows)
                throw new InvalidOperationException("URP shadow support was not saved.");
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline=pipeline;
            QualitySettings.renderPipeline=pipeline;
            PlayerSettings.colorSpace=ColorSpace.Linear;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.productName="高中模拟器";PlayerSettings.companyName="Wuwan";
            PlayerSettings.bundleVersion="0.5.1";
            PlayerSettings.defaultScreenWidth=1920;PlayerSettings.defaultScreenHeight=1080;
            PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
            string config="Docs/default-school-calendar.json";
            if(!File.Exists(config))throw new FileNotFoundException("Missing school calendar: "+config,config);
            SaveStore.Decode<Term>(File.ReadAllBytes(config)).Calendar();
            File.Copy(config,"Assets/Resources/SchoolCalendar.json",true);
            PrepareMaterials();
            PrepareScene();
            // Build() selects only September. Leave any extra editor scenes intact.
            var scenes=EditorBuildSettings.scenes;
            int september=Array.FindIndex(scenes,s=>s.path==ScenePath);
            if(september<0)
            {
                september=scenes.Length;
                Array.Resize(ref scenes,september+1);
                scenes[september]=new EditorBuildSettingsScene(ScenePath,true);
            }
            scenes[september].enabled=true;
            EditorBuildSettings.scenes=scenes;
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Debug.Log("September scene, pipeline and school calendar prepared.");
        }
        [MenuItem("School/Open September")]
        public static void Open()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            Prepare();EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("School/Build Windows x64")]
        public static void Build()
        {
            Prepare();
            const string output="Build/Unity";
            Directory.CreateDirectory(output);
            var options=new BuildPlayerOptions {scenes=new[]{ScenePath},locationPathName=output+"/高中模拟器.exe",
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.StrictMode};
            var report=BuildPipeline.BuildPlayer(options);
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Build failed: "+report.summary.result);
            Debug.Log("SCHOOL_BUILD_OK Windows x64");
        }
    }
}
