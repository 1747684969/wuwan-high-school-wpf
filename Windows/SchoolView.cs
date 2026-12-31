using System;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows;
using HighSchoolSimulator.Core;
using Vertex=HighSchoolSimulator.Windows.SchoolGpu.Vertex;

namespace HighSchoolSimulator.Windows
{
    internal sealed class SchoolView : Grid,IDisposable
    {
        readonly SchoolGpu gpu=new SchoolGpu();
        readonly Image image=new Image{Stretch=Stretch.Fill,IsHitTestVisible=false};
        Campus last,actors;
        int lastMinute=-1;
        string lastWeather;
        double lastX,lastZ,lastYaw,lastPitch,lastEye;
        public string Adapter=>gpu.Description;
        public void Dispose(){Campus.UseExternalDesks=false;gpu.Dispose();}
        public SchoolView()
        {
            Campus.UseExternalDesks=true;
            ClipToBounds=true;
            Children.Add(image);
            RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.Linear);
        }

        internal sealed class Sign
        {
            public readonly string Text,Color;
            public readonly double X,Y,Z,Width,Height;
            public readonly bool Reverse;
            public Sign(string text,double x,double y,double z,double w,double h,bool reverse=false,string bg="145A53")
            {Text=text;X=x;Y=y;Z=z;Width=w;Height=h;Reverse=reverse;Color=bg;}
        }
        internal static readonly Sign[] Signs={
            new Sign("梧  湾  高  中",0,4,-11.61,8,.72),
            new Sign("新  生  报  到",0,2.15,-.598,3.6,.82),
            new Sign("高 一   ·   七 班",0,3.8,7.82,4.96,.59),
            new Sign("九月一日    欢迎新同学",1.8,2.1,22.19,5.2,.83,false,"21544B"),
            new Sign("海 桐 街    ·    凉 茶 铺",0,4,-22.43,8.88,1.33,true,"AF4634"),
            new Sign("一 页 文 具",-9,4,-22.43,8.88,1.33,true),
            new Sign("巷 口 旧 书",9,4,-22.43,8.88,1.33,true),
            new Sign("榕 树 食 堂",-18,3.53,-.46,7,.59,false,"AE552D"),
            new Sign("学生公寓",19,3,20.11,5,.61),
            new Sign("海桐街站",18,3.14,-17.84,4,.56,true),
            new Sign("班级服务",-5,2.14,6.81,1.18,.46,false,"993D2E"),
            new Sign("鲜肉肠粉",-22,2.89,10.61,3.15,.66,false,"AF4634"),
            new Sign("今日例餐",-18,2.89,10.61,3.15,.66,false,"AF4634"),
            new Sign("小碗糖水",-14,2.89,10.61,3.15,.66,false,"AF4634")
        };
        static uint Pack(string key)
        {
            uint rgb=uint.Parse(key,NumberStyles.HexNumber,CultureInfo.InvariantCulture);
            uint glow=key=="76ADBD"?160u:key=="FFF2B8"||key=="FCFAE9"?240u:0;
            return (rgb>>16)|(rgb&0xff00)|((rgb&255)<<16)|(glow<<24);
        }

        [DataContract]
        sealed class DeskData
        {
            [DataMember] public int version=0;
            [DataMember] public string source=null;
            [DataMember] public float[] positions=null,normals=null,uv=null;
            [DataMember] public int[] indices=null;
        }
        static readonly Lazy<Vertex[]> Desk=new Lazy<Vertex[]>(LoadDesk);
        static Vertex[] LoadDesk()
        {
            var path=Path.Combine(SchoolType.Root,@"models\classroom\school_desk_mesh.json");
            var data=SaveStore.Decode<DeskData>(File.ReadAllBytes(path));
            if(data==null || data.version!=1 || data.source!="school_desk" || data.positions==null ||
               data.uv==null || data.normals==null || data.indices==null ||
               data.positions.Length==0 || data.positions.Length%3!=0 ||
               data.normals.Length!=data.positions.Length || data.uv.Length!=data.positions.Length/3*2 ||
               data.indices.Length==0 || data.indices.Length%3!=0 ||
               data.indices.Any(i=>i<0 || i>=data.positions.Length/3))
                throw new InvalidDataException("课桌网格数据无效");
            var p=data.positions;
            var n=data.normals;
            var min=new float[]{p[0],p[1],p[2]};
            var max=(float[])min.Clone();
            for(int i=3;i<p.Length;i++)
            {
                min[i%3]=Math.Min(min[i%3],p[i]);max[i%3]=Math.Max(max[i%3],p[i]);
            }
            if(Enumerable.Range(0,3).Any(i=>!(max[i]-min[i]>.1f)))
                throw new InvalidDataException("课桌尺寸无效");
            // Fit the same authored geometry to the same existing centres as Unity.
            float sx=1.13f/(max[0]-min[0]),sy=.869f/(max[1]-min[1]),sz=.747f/(max[2]-min[2]);
            float x0=(max[0]+min[0])*.5f,z0=(max[2]+min[2])*.5f;
            var template=new Vertex[data.indices.Length];
            for(int index=0;index<data.indices.Length;index++)
            {
                int i=data.indices[index],j=i*3;
                template[index]=new Vertex{
                    X=(p[j]-x0)*sx,Y=(p[j+1]-min[1])*sy,Z=(p[j+2]-z0)*sz,
                    Nx=n[j]/sx,Ny=n[j+1]/sy,Nz=n[j+2]/sz,
                    U=-3-data.uv[i*2],V=data.uv[i*2+1],Color=0xffffff};
            }
            return template;
        }

        // Game-space coordinates already have the left-handed convention used by Direct3D.
        // Every batch feeds one immutable scenery buffer or one smaller actor buffer.
        static Vertex[] Build(Campus model,bool signs,bool classmates=false)
        {
            int size=signs?Signs.Length*6:0;
            if(model.DeskCenters.Count>0)size=checked(size+Desk.Value.Length*model.DeskCenters.Count);
            foreach(var part in model.Parts)size+=part.Value.Indices.Count;
            var mesh=new Vertex[size];
            int k=0;
            foreach(var part in model.Parts)
            {
                var color=Pack(part.Key);
                float finish=(float)SchoolSurfaces.For(part.Key,classmates);
                var vertices=part.Value.Vertices;
                var idx=part.Value.Indices;
                for(int i=0;i<idx.Count;i+=3)
                {
                    var a=vertices[idx[i]];var b=vertices[idx[i+1]];var c=vertices[idx[i+2]];
                    float x=b.X-a.X,y=b.Y-a.Y,z=b.Z-a.Z,dx=c.X-a.X,dy=c.Y-a.Y,dz=c.Z-a.Z;
                    float nx=y*dz-z*dy,ny=z*dx-x*dz,nz=x*dy-y*dx;
                    float len=(float)Math.Sqrt(nx*nx+ny*ny+nz*nz);
                    if(len<1e-10)continue;
                    nx/=len;ny/=len;nz/=len;
                    Vertex V(V3 p)=>new Vertex{X=p.X,Y=p.Y,Z=p.Z,Nx=nx,Ny=ny,Nz=nz,Color=color,U=-1,V=finish};
                    mesh[k++]=V(a);mesh[k++]=V(b);mesh[k++]=V(c);
                }
            }
            foreach(var center in model.DeskCenters)
            {
                foreach(var local in Desk.Value)
                {
                    var vertex=local;
                    vertex.X+=center.X;vertex.Y+=center.Y;vertex.Z+=center.Z;
                    mesh[k++]=vertex;
                }
            }
            if(signs)
            for(int i=0;i<Signs.Length;i++)
            {
                var s=Signs[i];int dir=s.Reverse?-1:1;
                Vertex Corner(double u,double v)=>new Vertex{
                    X=(float)(s.X+(u-.5)*s.Width*dir),Y=(float)(s.Y+(.5-v)*s.Height),Z=(float)s.Z,
                    Nz=-dir,Color=Pack(s.Color),
                    U=(float)(u*s.Width/s.Height*(SchoolType.Strip-4)),V=(float)(i*SchoolType.Strip+2+v*(SchoolType.Strip-4))};
                var a=Corner(0,1);var b=Corner(1,1);var c=Corner(1,0);var d=Corner(0,0);
                mesh[k++]=a;mesh[k++]=d;mesh[k++]=c;mesh[k++]=a;mesh[k++]=c;mesh[k++]=b;
            }
            if(k!=size)Array.Resize(ref mesh,k);
            return mesh;
        }

        public void Draw(ViewState view,Interface ui,int? previewMinute=null,string previewWeather=null,SaveSnapshot camera=null)
        {
            if(ActualWidth<2||ActualHeight<2)return;
            double scale=Math.Min(1920/ActualWidth,1080/ActualHeight);
            int w=Math.Max(2,(int)Math.Round(ActualWidth*scale)),h=Math.Max(2,(int)Math.Round(ActualHeight*scale));
            bool resize=gpu.Image==null||gpu.Image.PixelWidth!=w||gpu.Image.PixelHeight!=h;
            var s=camera??view.View;
            int minute=previewMinute??(int)(ui.Game?.Now.TimeOfDay.TotalMinutes??510);
            string weather=previewWeather??ui.S?.Weather??"晴";
            bool changed=last!=view.Scene||actors!=view.Actors||minute!=lastMinute||weather!=lastWeather;
            double eye=camera==null ? view.EyeHeight : 1.64;
            if(!changed&&!resize&&eye==lastEye&&s.X==lastX&&s.Z==lastZ&&s.Yaw==lastYaw&&s.Pitch==lastPitch)return;
            if(resize){gpu.Resize(w,h);image.Source=gpu.Image;}
            if(last!=view.Scene){last=view.Scene;gpu.Upload(Build(last,!last.Room),false);gpu.SetContactMap(SchoolSurfaces.ContactMap(last));}
            if(actors!=view.Actors){actors=view.Actors;gpu.Upload(Build(actors,false,true),true);}
            var d=new Daylight(minute,weather,last.Room);
            const double rad=Math.PI/180;
            float C(double angle)=>(float)Math.Cos(angle*rad);
            float S(double angle)=>(float)Math.Sin(angle*rad);
            double a=s.Yaw,v=s.Pitch,b=d.Azimuth+25,e=d.Elevation;
            gpu.Present(new float[]{
                (float)s.X,(float)eye,(float)s.Z,(float)Math.Tan(43*rad),
                C(a),0,-S(a),(float)w/h,
                -S(a)*S(v),C(v),-C(a)*S(v),0,
                S(a)*C(v),S(v),C(a)*C(v),0,
                S(b)*C(e),S(e),-C(b)*C(e),(float)d.Shadow,
                (float)d.Day,(float)d.Gold,(float)d.Clouds,(float)d.Lamps,
                (float)d.Sun,last.Room?1:0,SchoolType.AtlasSize,SchoolGpu.ShadowEdge},changed);
            lastEye=eye;lastX=s.X;lastZ=s.Z;lastYaw=a;lastPitch=v;lastMinute=minute;lastWeather=weather;
        }
    }
}
