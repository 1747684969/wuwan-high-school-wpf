using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HighSchoolSimulator.Core;

namespace HighSchoolSimulator.Windows
{
    static class Program
    {
        static string Base=>AppDomain.CurrentDomain.BaseDirectory;
        static readonly string Notes=Path.Combine(Base,"verify.txt");
        static void Line(string text)=>File.AppendAllText(Notes,text+Environment.NewLine,Encoding.UTF8);
        [STAThread]
        public static int Main(string[] args)
        {
            bool verify=args.Contains("--verify");
            try
            {
                RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
                string cfg=Path.GetFullPath(Path.Combine(Base,"..","Docs","default-school-calendar.json"));
                var term=File.Exists(cfg)?SaveStore.Decode<Term>(File.ReadAllBytes(cfg)):new Term();term.Calendar();
                if(verify)
                {

                    string frame=args.FirstOrDefault(a=>a.StartsWith("--frame=",StringComparison.Ordinal));
                    Verify(term,frame?.Substring(8));
                    return 0;
                }
                var app=new Application();
                var ui=new Interface(Path.Combine(Base,"Saves"),term);
                using var screen=new GameScreen(ui);
                var main=new Window{Title="高中模拟器    /    梧湾高中 · 九月    0.5.1",Width=1280,Height=760,MinWidth=860,MinHeight=540,
                    WindowStartupLocation=WindowStartupLocation.CenterScreen,Content=screen};
                main.Loaded+=(s,e)=>screen.Focus();
                var watch=Stopwatch.StartNew();
                main.Deactivated+=(s,e)=>{screen.ReleaseKeys();if(ui.Active)ui.Pause();};
                main.Closed+=(s,e)=>screen.ReleaseKeys();
                main.Closing+=(s,e)=>{if(ui.Game!=null&&!ui.Save(true))
                    e.Cancel=MessageBox.Show("自动保存失败。仍要退出吗？","高中模拟器",MessageBoxButton.YesNo)==MessageBoxResult.No;};
                CompositionTarget.Rendering+=(s,e)=>{
                    double dt=watch.Elapsed.TotalSeconds;watch.Restart();
                    if(ui.CloseRequested){ui.CloseRequested=false;main.Close();return;}
                    if(main.IsActive)screen.Frame(Math.Min(.12,dt));
                };
                app.Run(main);return 0;
            }
            catch(Exception e)
            {
                if(verify)Line(e.ToString().Replace(Base,"./"));
                else MessageBox.Show("启动或运行失败，请检查独显与 Build 下的 Assets 文件是否完整。\n"+e.GetType().Name+"  "+e.Message,"高中模拟器");
                return 1;
            }
        }
        internal static void Verify(Term term,string frame)
        {
            File.WriteAllText(Notes,"");
            string folder=Path.Combine(Base,"qa-"+Guid.NewGuid().ToString("N"));
            string previews=Path.GetFullPath(Path.Combine(Base,"..","Docs","预览"));
            Directory.CreateDirectory(previews);
            var ui=new Interface(folder,term);
            using var screen=new GameScreen(ui);
            Line(screen.Adapter+" / WPF "+RenderOptions.ProcessRenderMode);
            var watch=Stopwatch.StartNew();
            int rendered=0;
            bool restored=false;
            void Render(string name,int? minute=null,string weather=null,
                        double x=0,double z=-6,double yaw=0,double pitch=-3)
            {
                if(frame!=null&&!name.StartsWith(frame+"_",StringComparison.Ordinal))return;
                const int w=1920,h=1080;
                screen.Measure(new Size(w,h));screen.Arrange(new Rect(0,0,w,h));screen.UpdateLayout();screen.Frame(0);
                var element=minute.HasValue?screen.Study(minute.Value,weather,x,z,yaw,pitch):screen;
                screen.UpdateLayout();
                var target=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
                target.Render(element);
                // Check the real capture before reporting success. A missing device,
                // empty offscreen target or flat clear colour must fail the run.
                var samples=new byte[w*4];
                int low=255,high=0;
                for(int row=32;row<h;row+=53)
                {
                    target.CopyPixels(new Int32Rect(0,row,w,1),samples,w*4,0);
                    for(int col=12;col<w;col+=29)
                    {
                        int luma=(samples[col*4]+2*samples[col*4+1]+samples[col*4+2])/4;
                        low=Math.Min(low,luma);high=Math.Max(high,luma);
                    }
                }
                if(high-low<32)throw new InvalidOperationException(name+" empty capture");
                rendered++;
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(target));
                using(var f=File.Create(Path.Combine(previews,name+".png")))encoder.Save(f);
                Line(name+"   "+(minute.HasValue?"study "+minute+" "+weather:screen.Fits?"fit":"scaled")+
                    "   luma="+low+".."+high+"   "+watch.ElapsedMilliseconds+" ms cumulative");
            }
            try
            {
                Render("01_新学期");ui.Current.Choices[0].Run();Render("02_登记");
                ui.Setup.Seed=1234;ui.Register(true);ui.Current.Choices.Last().Run();Render("03_校门");
                Render("03a_校门雨天",720,"雷雨");Render("03b_校门傍晚",1070,"晴");Render("03c_校门夜间",1270,"晴");
                Render("03d_梧湾高中",525,"晴",-2.8,-16.8,8,14);
                if(frame==null || frame=="03e" || frame=="03f")
                {
                    // Same camera as 03, without advancing the school clock between captures.
                    screen.Frame(0,true);
                    for(int i=0;i<4;i++)screen.State.Walk(ui,0,0,0,0,.07,false);
                    double peak=screen.State.JumpHeight;
                    Render("03e_跳跃");
                    for(int i=0;i<4;i++)screen.State.Walk(ui,0,0,0,0,.07,false);
                    screen.Frame(0);
                    Render("03f_落地");
                    if(peak<.50 || screen.State.IsAirborne || screen.State.EyeHeight!=1.64)
                        throw new InvalidOperationException("Jump preview did not land");
                    Line($"WPF_JUMP_OK peak={peak:F3} eye={screen.State.EyeHeight:F3}");
                }
                ui.Key("F");Render("04_报到");ui.Current.Choices[0].Run();Render("05_教室");
                Render("05a_课堂近景",575,"晴",-1.66,11.46,-16,-16);
                Render("05b_榕树食堂",720,"晴",-16.5,1.27,-9,1);
                Render("05c_风雨球场",998,"晴",12.8,3.61,19,11);
                ui.Key("Tab");Render("06_地图");ui.Current.Choices.First(c=>c.Text.StartsWith("街区")).Run();Render("07_海桐街");
                Render("07a_放学后",1074,"晴",3.1,-14.21,198,8);
                ui.Travel("住宅");Render("08_住处");ui.Key("C");Render("09_同学录");ui.Key("Esc");
                int count=0;
                while(!ui.S.Complete&&++count<200)
                {
                    if(ui.Active)ui.Key("F");
                    else if(ui.S.Pending=="exam")
                    {
                        Render("10_诊断卷");ui.Current.Choices[0].Run();
                        var written=ui.S.Exam;
                        int minute=written.Minutes;
                        ui.Key("F5");ui.Load(false);
                        if(ReferenceEquals(ui.S.Exam,written)||ui.S.Pending!="exam"||
                            ui.S.Exam.Draft[written.Index]!=1||ui.S.Exam.Minutes!=minute)
                            throw new InvalidOperationException("Exam save/load mismatch");
                        restored=true;
                        ui.Current.Choices.First(c=>c.Text.Contains("策略")).Run();ui.Current.Choices[0].Run();
                    }
                    else if(ui.S.Pending=="result")ui.Current.Choices[1].Run();
                    else ui.Current.Choices[0].Run();
                    screen.Frame(0);
                }
                if(!ui.S.Complete||ui.Game.Day!=30||!restored)
                    throw new InvalidOperationException("UI month or exam verification incomplete");
                Render("11_月报");Line("Windows interface reached day "+ui.Game.Day+" in "+count+" interactions");
                if(rendered==0)throw new ArgumentException("Unknown preview frame");
                Line("WPF_VERIFY_OK  frames="+rendered+"  1920x1080  exam=restored");
            }
            finally
            {
                foreach(string slot in new[]{"morning.json","manual.json","morning.json.bak","manual.json.bak"})
                {string path=Path.Combine(folder,slot);if(File.Exists(path))File.Delete(path);}
                if(Directory.Exists(folder))Directory.Delete(folder);
            }
        }
    }
}

