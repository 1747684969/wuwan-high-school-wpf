using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using HighSchoolSimulator.Core;

namespace HighSchoolSimulator.UnityClient
{
    // The scene is built from the same authored coordinates as the portable desktop build.
    public sealed partial class SchoolPlayer : MonoBehaviour
    {
        Interface ui;
        readonly ViewState view=new ViewState();
        readonly Dictionary<string,Material> colors=new Dictionary<string,Material>();
        readonly List<Mesh> staticMeshes=new List<Mesh>(),movingMeshes=new List<Mesh>();
        Camera eyes;
        readonly SchoolLighting daylight=new SchoolLighting();
        readonly LookControl look=new LookControl();
        bool focused=true;
        GameObject places,students;
        Material prototype,emitter;
        Texture2D contactMap;
        Campus last,actors;
        float messageTime;
        string toast="";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if(FindAnyObjectByType<SchoolPlayer>()==null)new GameObject("Wuwan / September").AddComponent<SchoolPlayer>();
        }
        void Awake()
        {
            var calendar=Resources.Load<TextAsset>("SchoolCalendar");
            var args=Environment.GetCommandLineArgs();
            verify=Array.IndexOf(args,"--school-render-test")>=0 || Array.IndexOf(args,"--school-verify")>=0;
            checkInput=!verify && (Array.IndexOf(args,"--school-input-test")>=0 || Array.IndexOf(args,"--school-input")>=0);
            bool practice=!verify && !checkInput && Array.IndexOf(args,"--school-practice")>=0;
            ui=new Interface(practice ? Path.Combine(PlayerRoot,"QA","PracticeSaves") : SaveFolder(verify || checkInput),
                calendar?SaveStore.Decode<Term>(calendar.bytes):new Term());
            prototype=Resources.Load<Material>("SchoolSurface");
            emitter=Resources.Load<Material>("SchoolEmitter");
            if(!prototype || !emitter || !prototype.shader.isSupported || !emitter.shader.isSupported)
                throw new InvalidOperationException("September materials unavailable. Run School/Prepare September.");
            eyes=Camera.main;
            if(!eyes){eyes=new GameObject("Eyes").AddComponent<Camera>();eyes.tag="MainCamera";}
            eyes.clearFlags=CameraClearFlags.Skybox;eyes.nearClipPlane=.055f;eyes.farClipPlane=170;eyes.fieldOfView=61;
            eyes.allowHDR=true;eyes.allowMSAA=true;eyes.allowDynamicResolution=false;
            QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
            daylight.Create(transform);
            LoadArtwork();
            Require(septemberSky && septemberSky.width==1920 && septemberSky.height==1080,"September poster missing or scaled");
            if(verify)
            {
                foreach(Texture map in new[]{prototype.GetTexture("_PavingColor"),prototype.GetTexture("_PavingNormal"),
                                               prototype.GetTexture("_PavingRoughness"),deskWood})
                {
                    Require(map && map.width==2048 && map.height==2048 && map.mipmapCount==12 &&
                            map.filterMode==FilterMode.Trilinear && map.anisoLevel>=8,"2K surface import or sampling failure");
                    Debug.Log($"SCHOOL_SURFACE {map.name} {map.width}x{map.height} AF={map.anisoLevel} mips={map.mipmapCount}");
                }
            }
            Application.targetFrameRate=60;
            view.Rebuild(ui);Present();
            if(verify || checkInput)StartCoroutine(RunChecks(verify ? RenderTest() : InputTest()));
        }
        static string PlayerRoot => Path.GetDirectoryName(Application.dataPath);
        static string SaveFolder(bool testing)
        {
            if(testing) return Path.Combine(PlayerRoot,"QA","slots-"+Guid.NewGuid().ToString("N"));
            if(Application.isEditor) return Path.Combine(PlayerRoot,".local","EditorSaves");
            // Keep existing profiles available to players who used a previous build.
            var legacy=Path.Combine(Application.persistentDataPath,"Saves");
            var portable=Path.Combine(PlayerRoot,"Saves");
            if(!HasSave(portable) && HasSave(legacy))return legacy;
            return portable;
        }
        static bool HasSave(string folder) => new[]{"morning.json","manual.json","morning.json.bak","manual.json.bak"}
            .Any(name=>File.Exists(Path.Combine(folder,name)));
        Material Mat(string html,bool classmates)
        {
            string key=classmates ? "student/"+html : html;
            if(colors.TryGetValue(key,out var result))return result;
            ColorUtility.TryParseHtmlString("#"+html,out Color tint);
            bool lit=html=="FFF2B8"||html=="FCFAE9"||html=="76ADBD";
            result=new Material(lit && emitter ? emitter : prototype); result.SetColor("_BaseColor",tint); colors[key]=result;
            if(html=="76ADBD")result.SetFloat("_Window",1f);
            result.SetFloat("_Finish",(float)SchoolSurfaces.For(html,classmates));
            if(lit)daylight.AddEmitter(result,html);
            return result;
        }
        GameObject Compose(Campus scene,GameObject old,List<Mesh> buffers)
        {
            if(old){old.SetActive(false);Destroy(old);}
            foreach(var buffer in buffers)Destroy(buffer);
            buffers.Clear();
            var root=new GameObject(scene==view.Actors?"Classmates":scene.Room?"Home":"Campus");
            root.transform.SetParent(transform,false);
            foreach(var part in scene.Parts)
            {
                var item=new GameObject("Surface "+part.Key);
                item.transform.SetParent(root.transform,false);
                var mesh=new Mesh{name="September",indexFormat=IndexFormat.UInt32};
                var source=part.Value.Vertices;
                var positions=new Vector3[source.Count];
                for(int i=0;i<source.Count;i++)positions[i]=new Vector3(source[i].X,source[i].Y,source[i].Z);
                mesh.vertices=positions;
                mesh.SetTriangles(part.Value.Indices,0);mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                item.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=item.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=Mat(part.Key,scene==view.Actors);
                renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;
                buffers.Add(mesh);
            }
            return root;
        }
        void Present()
        {
            if(last!=view.Scene)
            {
                last=view.Scene;
                if(!contactMap)
                {
                    contactMap=new Texture2D(SchoolSurfaces.Edge,SchoolSurfaces.Edge,TextureFormat.R8,true,true)
                        {name="Floor contact",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
                }
                contactMap.SetPixelData(SchoolSurfaces.ContactMap(last),0);
                contactMap.Apply(true,false);
                Shader.SetGlobalTexture("_WuwanContact",contactMap);
                places=Compose(last,places,staticMeshes);
                if(Campus.UseExternalDesks && !last.Room)PlaceDesks(places.transform,prototype);
            }
            if(actors!=view.Actors){actors=view.Actors;students=Compose(actors,students,movingMeshes);}
            var s=view.View;
            eyes.transform.SetPositionAndRotation(new Vector3((float)s.X,(float)view.EyeHeight,(float)s.Z),Quaternion.Euler(-(float)s.Pitch,(float)s.Yaw,0));
            daylight.Apply(ui.Game?.Minute??525,s.Weather,view.Scene.Room);
        }
        void Update()
        {
            if(ui.CloseRequested)
            {
                ui.CloseRequested=false;Application.Quit();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#endif
                return;
            }
            if(verify||!focused)return;
            float dt=Mathf.Min(.12f,Time.unscaledDeltaTime);
            HandleInput(dt);
            Present();
            if(ui.Message!=""){toast=ui.Message;messageTime=3.5f;ui.Message="";}
            messageTime-=dt;
        }
        void OnApplicationFocus(bool hasFocus)
        {
            focused=hasFocus;
            if(!hasFocus && !verify && ui!=null && ui.Active)ui.Pause();
            SyncCursor();
        }
        void OnDisable(){ReleaseCursor();}
        void OnApplicationQuit(){ReleaseCursor();if(!verify&&!checkInput&&ui?.Game!=null)ui.Save(true);}
        void OnDestroy()
        {
            ReleaseCursor();daylight.Dispose();
            foreach(var mat in colors.Values)Destroy(mat);
            foreach(var mesh in staticMeshes)Destroy(mesh);
            foreach(var mesh in movingMeshes)Destroy(mesh);
            if(contactMap)Destroy(contactMap);
            if(sunlight)Destroy(sunlight);
            ReleaseArtwork();
        }
    }
}

