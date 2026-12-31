using System;
using System.Collections;
using System.IO;
using System.Linq;
using HighSchoolSimulator.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HighSchoolSimulator.UnityClient
{
    public sealed partial class SchoolPlayer
    {
        bool verify,checkInput;
        static void Require(bool condition,string detail)
        {
            if(!condition)throw new InvalidOperationException(detail);
        }

        // Surface exceptions to the command line. Unhandled coroutine errors otherwise leave an idle Player.
        IEnumerator RunChecks(IEnumerator checks)
        {
            Application.runInBackground=true;
            yield return null;
            try
            {
                for(;;)
                {
                    try { if(!checks.MoveNext())break; }
                    catch(Exception error)
                    {
                        Debug.LogError("SCHOOL_QA_FAILED "+error);
                        Application.Quit(2);
                        yield break;
                    }
                    yield return checks.Current;
                }
            }
            finally
            {
                (checks as IDisposable)?.Dispose();
                ReleaseCursor();
#if ENABLE_INPUT_SYSTEM
                if(testMouse!=null) UnityEngine.InputSystem.InputSystem.RemoveDevice(testMouse);
                if(testKeyboard!=null) UnityEngine.InputSystem.InputSystem.RemoveDevice(testKeyboard);
#endif
                if(Directory.Exists(ui.Folder))
                {
                    foreach(string slot in new[]{"morning.json","manual.json","morning.json.bak","manual.json.bak"})
                        File.Delete(Path.Combine(ui.Folder,slot));
                    if(Directory.GetFileSystemEntries(ui.Folder).Length==0)Directory.Delete(ui.Folder);
                }
            }
            Debug.Log(verify ? "SCHOOL_QA_OK HD frames and two routes" : "SCHOOL_INPUT_OK");
            Application.Quit(0);
        }

        static Color32[] Capture(string path)
        {
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            Require(frame && frame.width==1920 && frame.height==1080,"expected 1920x1080");
            try
            {
                if(path!=null)File.WriteAllBytes(path,frame.EncodeToPNG());
                var pixels=frame.GetPixels32();
                int samples=0,magenta=0;
                for(int i=0;i<pixels.Length;i+=13)
                {
                    Color32 c=pixels[i];
                    if(c.r+c.g+c.b>90)samples++;
                    if(c.r>230 && c.b>230 && c.g<25)magenta++;
                }
                Require(samples>10000 && magenta<100,"black frame or shader error. Run with the game window visible.");
                return pixels;
            }
            finally { Destroy(frame); }
        }

        // Measure only the scene between the top and bottom HUD panels.
        static void Compare(string name, Color32[] reference, Color32[] changed)
        {
            int different=0,magenta=0;
            long shift=0;
            for(int p=1920*245;p<1920*890;p+=3)
            {
                var a=reference[p];var b=changed[p];
                if(a.r>230 && a.b>230 && a.g<25)magenta++;
                if(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)>16)different++;
                shift+=(a.r+a.g+a.b)-(b.r+b.g+b.b);
            }
            Debug.Log($"SCHOOL_PIXELS {name} changed={different} magenta={magenta} netRGB={shift}");
            Require(magenta<100 && different>500,"insufficient visual difference or missing shader: "+name);
            if(name=="shadow")Require(shift<0,"disabling shadows should brighten the courtyard");
            if(name=="lamp" || name=="night")Require(shift>0,"expected brighter reference: "+name);
        }

        IEnumerator RenderTest()
        {
            var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            Require(pipeline && pipeline.supportsSoftShadows && pipeline.supportsMainLightShadows &&
                prototype && emitter && emitter.IsKeywordEnabled("_EMISSION") && RenderSettings.skybox &&
                prototype.shader.isSupported && RenderSettings.skybox.shader.isSupported &&
                SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,"render device, materials or URP shadows");
            var path=Path.Combine(PlayerRoot,"QA","SchoolRenderTests");
            Directory.CreateDirectory(path);
            Debug.Log($"SCHOOL_GRAPHICS {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName} MSAA={pipeline.msaaSampleCount} cascades={pipeline.shadowCascadeCount}");
            const string sample="高中模拟器梧湾新学期今天日期成绩压力食堂课桌就寝诊断考叶知夏";
            Require(font && sample.All(c=>font.HasCharacter(c)),"missing Chinese glyphs");
            Debug.Log("SCHOOL_FONT_OK "+sample.Length+" Chinese characters");
            var end=new WaitForEndOfFrame();
            for(int j=0;j<10;j++)yield return null;
            yield return end;
            Capture(Path.Combine(path,"title.png"));
            ui.Current.Choices[0].Run();
            yield return null;
            yield return end;
            Capture(Path.Combine(path,"registration.png"));
            ui.Setup.Seed=1234;ui.Begin();
            var initial=ui.Game;
            var saved=SaveStore.Encode(ui.S);
            ui.Load(true);
            Require(ui.Game!=initial && saved.SequenceEqual(SaveStore.Encode(ui.S)),"automatic save reload");
            ui.Key("F");ui.Current.Choices[0].Run();
            string[] names={"morning","classroom","rain","sunset","night","room"};
            int[] minutes={495,610,820,1050,1215,1250};
            Color32[] morning=null;
            for(int i=0;i<names.Length;i++)
            {
                ui.Jump(minutes[i]-ui.Game.Minute);
                Require(ui.Active && ui.Game.Minute==minutes[i],"scene time "+names[i]);
                ui.S.Weather=i==2?"阵雨":"晴";
                World.Place(ui.S,i==1?"教室":i==5?"住宅":"校门");
                view.Rebuild(ui);Present();
                for(int j=0;j<10;j++)yield return null;
                yield return end;
                var pixels=Capture(Path.Combine(path,names[i]+".png"));
                Debug.Log($"SCHOOL_FRAME {names[i]} 1920x1080 minute={ui.Game.Minute}");
                if(i==1)
                {
                    ui.S.X=-1.66;ui.S.Z=11.46;ui.S.Yaw=-16;ui.S.Pitch=-16;
                    view.Rebuild(ui);Present();
                    for(int j=0;j<6;j++)yield return null;
                    yield return end;
                    Capture(Path.Combine(path,"desk.png"));
                }
                if(i==0)
                {
                    morning=pixels;
                    Require(contactMap && contactMap.width==SchoolSurfaces.Edge &&
                        prototype.shader.name=="Wuwan/September Toon","campus material or contact texture");
                    Require(colors.Values.Any(m=>m.GetFloat("_Finish")==(float)Finish.Glass)
                        && colors.Values.Any(m=>m.GetFloat("_Finish")==(float)Finish.Leaf)
                        && colors.Values.Any(m=>m.GetFloat("_Finish")==(float)Finish.Wood),
                        "missing surface groups");
                    view.Walk(ui,0,0,0,0,0,false,true);
                    for(int k=0;k<4;k++)view.Walk(ui,0,0,0,0,.07,false);
                    Present();yield return null;yield return end;
                    Require(Math.Abs(eyes.transform.position.y-2.22f)<.001f,"jump apex");
                    Compare("jump",morning,Capture(Path.Combine(path,"jump.png")));
                    for(int k=0;k<4;k++)view.Walk(ui,0,0,0,0,.07,false);
                    Present();yield return null;yield return end;
                    Require(!view.IsAirborne && Math.Abs(eyes.transform.position.y-1.64f)<.001f,"landing");
                    Capture(Path.Combine(path,"land.png"));
                    Debug.Log("SCHOOL_MATERIALS_OK contact, wood, glass, foliage, jump and landing");
                }
                else if(i==2 || i==3 || i==4)Compare(names[i],morning,pixels);
                if(i==0 || i==4)
                {
                    var sun=RenderSettings.sun;
                    var lamps=GetComponentsInChildren<Light>().Where(l=>l.enabled && l.type==LightType.Point).ToArray();
                    if(i==0){Require(sun.enabled && sun.shadows==LightShadows.Soft,"no sun shadows");sun.shadows=LightShadows.None;}
                    else {Require(lamps.Length>=6,"courtyard lights absent");foreach(var lamp in lamps)lamp.enabled=false;}
                    for(int j=0;j<4;j++)yield return null;
                    yield return end;
                    var unlit=Capture(null);
                    if(i==0)sun.shadows=LightShadows.Soft;
                    else foreach(var lamp in lamps)lamp.enabled=true;
                    Compare(i==0?"shadow":"lamp",pixels,unlit);
                }
            }
            // Exercise the same monthly decisions as the WPF visual check, entirely in QA slots.
            ui.Begin();ui.Key("F");ui.Current.Choices[0].Run();
            bool seenExam=false;
            for(int step=0;step<200 && !ui.S.Complete;step++)
            {
                if(ui.Active)ui.Key("F");
                else if(ui.S.Pending=="exam")
                {
                    view.Rebuild(ui);Present();yield return null;yield return end;
                    Capture(Path.Combine(path,"exam.png"));seenExam=true;
                    ui.Current.Choices.First(c=>c.Text.Contains("策略")).Run();
                    ui.Current.Choices[0].Run();
                }
                else if(ui.S.Pending=="result")ui.Current.Choices.First(c=>c.Text.StartsWith("离开考场")).Run();
                else ui.Current.Choices[0].Run();
            }
            Require(ui.S.Complete && seenExam && ui.Game.Day==30,"monthly UI");
            view.Rebuild(ui);Present();yield return null;yield return end;
            Capture(Path.Combine(path,"report.png"));
            ui.Save(false);ui.Title();view.Rebuild(ui);Present();yield return null;yield return end;
            Require(ui.Current.Choices.Count==5,"both save options");
            Capture(Path.Combine(path,"continue.png"));
            ui.Begin();ui.Key("F");ui.Current.Choices[0].Run();ui.Jump(1215-ui.Game.Minute);
            Require(ui.Game.Minute==1215,"restore night benchmark");
            foreach(bool boarder in new[]{false,true})
            {
                RouteVerification.Run(ui.Folder,ui.S.Term,boarder);
                Debug.Log("SCHOOL_ROUTE_OK "+(boarder?"boarder":"day")+" 30 days with exam reload");
                yield return null;
            }
            foreach(var lighting in new[]{"night","morning"})
            {
                if(lighting=="morning"){ui.Begin();ui.Key("F");ui.Current.Choices[0].Run();ui.Jump(495-ui.Game.Minute);}
                ui.S.Weather="晴";
                var sampleFrames=Benchmark(lighting);
                while(sampleFrames.MoveNext())yield return sampleFrames.Current;
            }
        }

        IEnumerator Benchmark(string lighting)
        {
            // Exclude rendering warm-up, screenshots and disk writes from elapsed time.
            World.Place(ui.S,"校门");view.Rebuild(ui);Present();
            for(int j=0;j<60;j++)yield return null;
            var timings=new double[300];
            double start=Time.realtimeSinceStartupAsDouble,previous=start;
            for(int i=0;i<timings.Length;i++)
            {
                view.Walk(ui,0,0,1.2,0,Time.unscaledDeltaTime,false);Present();
                yield return null;
                double now=Time.realtimeSinceStartupAsDouble;
                timings[i]=(now-previous)*1000;previous=now;
            }
            Array.Sort(timings);
            Debug.Log(FormattableString.Invariant($"SCHOOL_FPS 1920x1080 {lighting} frames={timings.Length} average={timings.Length/(previous-start):F2} p95ms={timings[284]:F2} target={Application.targetFrameRate} vsync={QualitySettings.vSyncCount}"));
        }
    }
}
