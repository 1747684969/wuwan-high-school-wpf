#if SCHOOL_RENDER_TESTS
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HighSchoolSimulator.Core;
using HighSchoolSimulator.Windows;

namespace HighSchoolSimulator.Tests
{
    // Standalone console regression. No Window, Application, desktop events, cursor or user saves.
    static class RendererChecks
    {
        const int Width=1920, Height=1080;
        static readonly string Folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"RenderTests");
        static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        static void Compare(string name,byte[] a,byte[] b,double minimum)
        {
            int diff=0;
            for(int i=0;i<a.Length;i+=4)
                if(Math.Abs(a[i]-b[i])+Math.Abs(a[i+1]-b[i+1])+Math.Abs(a[i+2]-b[i+2])>18)diff++;
            double ratio=(double)diff/(Width*Height);
            Console.WriteLine("PIXELS {0} {1:P2}", name,ratio);
            Require(minimum==0?diff==0:ratio>minimum,"Pixel threshold "+name);
        }
        // Routed input for a detached visual. Nothing is sent to the desktop.
        sealed class Detached : PresentationSource
        {
            public override Visual RootVisual {get;set;}
            public override bool IsDisposed=>false;
            protected override CompositionTarget GetCompositionTargetCore()=>null;
        }
        static void TestControls(Interface ui)
        {
            using var screen=new GameScreen(ui);
            var source=new Detached {RootVisual=screen};
            void KeyEvent(Key key,bool down)
            {
                var ev=new KeyEventArgs(Keyboard.PrimaryDevice,source,Environment.TickCount,key)
                    {RoutedEvent=down?Keyboard.PreviewKeyDownEvent:Keyboard.PreviewKeyUpEvent};
                screen.RaiseEvent(ev);
            }
            void Tap(Key key){KeyEvent(key,true);KeyEvent(key,false);}
            screen.Measure(new Size(Width,Height));screen.Arrange(new Rect(0,0,Width,Height));
            screen.UpdateLayout();
            ui.Title();screen.Frame(0);
            Tap(Key.Space);screen.Frame(0);
            Require(ui.Current?.NameField==true && !screen.State.IsAirborne,"Space must confirm cover");
            ui.Setup.Seed=1234;ui.Begin();screen.Frame(0);
            KeyEvent(Key.W,true);KeyEvent(Key.LeftShift,true);KeyEvent(Key.Space,true);
            double z=ui.S.Z;
            screen.Frame(.07);
            Require(screen.State.IsAirborne && ui.S.Z-z>.42,"running jump failed");
            Tap(Key.Escape);double h=screen.State.JumpHeight;
            screen.Frame(.12);Tap(Key.Space);screen.Frame(.12);
            Require(!ui.Active && screen.State.JumpHeight==h,"paused jump advanced");
            Tap(Key.Escape);
            for(int i=0;i<12;i++)screen.Frame(.07);
            Require(!screen.State.IsAirborne && screen.State.EyeHeight==1.64,"repeated jump");
            KeyEvent(Key.Space,false);KeyEvent(Key.LeftShift,false);KeyEvent(Key.W,false);
            Tap(Key.Space);screen.Frame(.07);
            Require(screen.State.IsAirborne,"second press failed");
            Tap(Key.Tab);screen.Frame(.12);
            Require(!ui.Active && ui.Current.Title=="校园地图","map input blocked");
            Console.WriteLine("WPF_ROUTED_KEYS_OK title, W + Shift + Space, pause, resume, land, second jump, map");
        }
        [STAThread] public static int Main()
        {
            try
            {
                RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
                Directory.CreateDirectory(Folder);
                var folder=Path.Combine(Folder,"fixture-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(folder);
                try
                {
                var ui=new Interface(folder);
                using var surface=new SchoolView();
                Require(surface.Adapter.StartsWith("NVIDIA GeForce RTX 3050 Laptop GPU"),"Unexpected GPU");
                Console.WriteLine("DEVICE "+surface.Adapter);
                surface.Measure(new Size(Width,Height));
                surface.Arrange(new Rect(0,0,Width,Height));
                var camera=new ViewState();
                ui.Setup.Seed=1234;ui.Begin();
                camera.Rebuild(ui);
                byte[] Capture(string name,int minute=495,string weather="晴",SaveSnapshot point=null)
                {
                    camera.Rebuild(ui);
                    surface.Draw(camera,ui,minute,weather,point);
                    var bitmap=(BitmapSource)((System.Windows.Controls.Image)surface.Children[0]).Source;
                    var bytes=new byte[Width*Height*4];
                    bitmap.CopyPixels(bytes,Width*4,0);
                    int magenta=0,visible=0,white=0;
                    for(int i=0;i<bytes.Length;i+=4)
                    {
                        if(bytes[i]>230 && bytes[i+1]<25 && bytes[i+2]>230)magenta++;
                        if(bytes[i]+bytes[i+1]+bytes[i+2]>95)visible++;
                        if(bytes[i]+bytes[i+1]+bytes[i+2]>751)white++;
                    }
                    Require(magenta<200 && visible>Width*Height*.18 && white<Width*Height*.45,"Invalid scene "+name);
                    var png=new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(bitmap));
                    using(var file=File.Create(Path.Combine(Folder,name+".png")))png.Save(file);
                    Console.WriteLine("FRAME {0} 1920x1080 magenta={1} visible={2}",name,magenta,visible);
                    return bytes;
                }
                SaveSnapshot Pose(double x,double z,double yaw,double pitch) =>
                    new SaveSnapshot{X=x,Z=z,Yaw=yaw,Pitch=pitch};
                var before=Capture("morning");
                camera.Walk(ui,0,0,0,0,0,false,true);
                for(int i=0;i<4;i++)camera.Walk(ui,0,0,0,0,.07,false);
                Require(Math.Abs(camera.JumpHeight-.58)<.001,"Apex");
                var top=Capture("jump");
                Compare("jump",before,top,.22);
                for(int i=0;i<4;i++)camera.Walk(ui,0,0,0,0,.07,false);
                Require(!camera.IsAirborne && Math.Abs(camera.EyeHeight-1.64)<.001,"Landing");
                Compare("landing",before,Capture("landing"),0);
                Compare("rain",before,Capture("rain",720,"雷雨"),.30);
                Compare("sunset",before,Capture("sunset",1070),.20);
                Compare("night",before,Capture("night",1270),.35);
                Capture("gate",525,"晴",Pose(-2.8,-16.8,8,14));
                ui.Key("F");ui.Current.Choices[0].Run();
                camera.Rebuild(ui);
                Capture("classroom",610,"晴",Pose(0,11,0,-3));
                Capture("desk",575,"晴",Pose(-1.66,11.46,-16,-16));
                Capture("cafeteria",720,"晴",Pose(-16.5,1.27,-9,1));
                Capture("court",998,"晴",Pose(12.8,3.61,19,11));
                Capture("street",1074,"晴",Pose(3.1,-14.21,198,8));
                ui.Travel("住宅");
                camera.Rebuild(ui);
                Require(camera.Scene.Room,"Room");
                Capture("room",1250);
                TestControls(ui);
                // The production verification routine only targets in-memory bitmaps.
                Program.Verify(new Term(),null);
                Console.WriteLine("WPF_SCREEN_FLOW_OK");
                Console.WriteLine("RENDER_TEST_OK");
                return 0;
                }
                finally
                {
                    foreach(string file in new[]{"manual.json","manual.json.bak","morning.json","morning.json.bak"})
                        File.Delete(Path.Combine(folder,file));
                    Directory.Delete(folder);
                }
            }
            catch(Exception ex)
            {
                Console.WriteLine("RENDER_TEST_FAILED "+ex.GetBaseException().GetType().Name+" "+ex.GetBaseException().Message);
                return 1;
            }
        }
    }
}
#endif
