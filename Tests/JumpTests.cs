using System;
using System.IO;
using System.Linq;
using HighSchoolSimulator.Core;

namespace HighSchoolSimulator.Tests
{
    public static class JumpTests
    {
        static void Check(bool result,string detail)
        {
            if(!result)throw new InvalidOperationException(detail);
        }

        static void Exercise(Action<Interface,ViewState> test)
        {
            string folder=Path.Combine("Build","jump-test-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var ui=new Interface(folder);
                var view=new ViewState();
                view.Rebuild(ui);
                view.Walk(ui,0,0,0,0,.1,false,true);
                Check(!view.IsAirborne,"title accepted jump");
                ui.Setup.Seed=1234;
                ui.Begin();
                view.Rebuild(ui);
                Check(ui.Active && view.EyeHeight==1.64,"initial viewpoint");
                test(ui,view);
            }
            finally
            {
                foreach(string file in new[]{"manual.json","manual.json.bak","morning.json","morning.json.bak"})
                    File.Delete(Path.Combine(folder,file));
                Directory.Delete(folder);
            }
        }

        public static void JumpIsFrameIndependentAndCannotDoubleJump()
        {
            Exercise((ui,view)=>{
                var saved=SaveStore.Encode(ui.S);
                foreach(int fps in new[]{15,30,60,144})
                {
                    double maximum=0;
                    view.Walk(ui,0,0,0,0,0,false,true);
                    Check(view.IsAirborne,"zero-delta launch");
                    int frames=(int)Math.Ceiling(.56*fps);
                    for(int frame=1;frame<=frames;frame++)
                    {
                        view.Rebuild(ui);
                        view.Walk(ui,0,0,0,0,1d/fps,false,frame==3);
                        Check(view.IsAirborne==(frame<frames),"flight duration at "+fps);
                        Check(view.EyeHeight>=1.64 && view.EyeHeight<=2.220001,"jump bounds");
                        maximum=Math.Max(maximum,view.JumpHeight);
                    }
                    Check(maximum>.57 && view.JumpHeight==0,"apex and landing at "+fps);
                }
                Check(saved.SequenceEqual(SaveStore.Encode(ui.S)),"jump changed save or simulation");
            });
        }

        public static void JumpRetainsHorizontalCollisionAtBothSpeeds()
        {
            Exercise((ui,view)=>{
                foreach(bool run in new[]{false,true})
                {
                    World.Place(ui.S,"校门");
                    var expected=new SaveSnapshot();
                    World.Place(expected,"校门");
                    for(int frame=0;frame<120;frame++)
                    {
                        view.Rebuild(ui);
                        view.Walk(ui,0,1,0,0,1d/60,run,frame%35==0);
                        World.Move(expected,view.Scene,0,1,1d/60,run);
                        Check(ui.S.Z==expected.Z && ui.S.X==expected.X &&
                              view.Scene.CanStand(ui.S.X,ui.S.Z),"airborne collision drift");
                        if(frame==10)Check(view.IsAirborne && ui.S.Z> -6,"jump while moving");
                    }
                    Check(ui.S.Z<0 && ui.Near?.Action=="report","crossed welcome desk");
                    view.Walk(ui,0,0,0,0,.6,run);
                }
            });
        }

        public static void JumpPausesAndResetsOnTravelStoryAndReload()
        {
            Exercise((ui,view)=>{
                void Launch()
                {
                    view.Walk(ui,0,0,0,0,.1,false,true);
                    Check(view.JumpHeight>0,"failed launch");
                }
                void Landed()
                {
                    view.Rebuild(ui);
                    Check(!view.IsAirborne && view.EyeHeight==1.64,"stale jump");
                }
                Launch();
                double h=view.JumpHeight;
                ui.Key("Esc");
                view.Rebuild(ui);
                view.Walk(ui,0,1,0,0,1,true,true);
                Check(view.JumpHeight==h,"pause advanced flight");
                ui.Key("Esc");
                view.Rebuild(ui);
                view.Walk(ui,0,0,0,0,.1,false);
                Check(view.JumpHeight>h,"resume lost jump");
                ui.Travel("校门");Landed();
                Launch();
                Check(ui.Save(false),"manual save");
                var old=ui.S;
                ui.Load(false);
                Check(old!=ui.S,"failed reload");
                Landed();
                Launch();
                World.Place(ui.S,"操场");Landed();
                Launch();
                ui.Travel("住宅");Landed();
                Check(view.Scene.Room,"room");
                Launch();
                ui.Key("F");
                Check(!ui.Active,"story not reached");
                Landed();
            });
        }
    }
}
