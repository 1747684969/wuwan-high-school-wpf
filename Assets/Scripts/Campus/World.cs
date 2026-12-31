using System;
using System.Collections.Generic;
using System.Linq;

namespace HighSchoolSimulator.Core
{
    public sealed class Place
    {
        public readonly string Zone, Label, Action;
        public readonly double X,Z,Angle;
        public readonly int Student;
        public Place(string zone,double x,double z,double angle,string label,string action,int student=-1)
        { Zone=zone;X=x;Z=z;Angle=angle;Label=label;Action=action;Student=student; }
    }
    public struct Bounds2
    {
        public double Left,Right,Top,Bottom;
        public Bounds2(double x,double z,double w,double d)
        { Left=x-w/2;Right=x+w/2;Bottom=z-d/2;Top=z+d/2; }
        public bool Contains(double x,double z,double r) => x>Left-r&&x<Right+r&&z>Bottom-r&&z<Top+r;
    }

    public static class World
    {
        public static readonly Place[] Areas={
            new Place("校门",0,-6,0,"梧湾高中","report"),new Place("教室",0,11,0,"高一（7）班","study"),
            new Place("食堂",-18,2,0,"榕树食堂","lunch"),new Place("操场",16,1,0,"风雨球场","court"),
            new Place("街区",0,-17,180,"海桐街","snack"),new Place("住宅",0,-3,0,"住处","sleep"),
            new Place("宿舍入口",19,18,0,"学生公寓","home")};
        public static readonly Place[] CampusSigns={
            new Place("校门",0,-1,0,"新生报到","report"),new Place("教室",0,19,0,"讲台 · 课堂","study"),
            new Place("教室",2.1,14,0,"课桌 · 作业","homework"),new Place("食堂",-18,7,0,"点餐窗口","lunch"),
            new Place("操场",16,5,0,"球场 · 锻炼","court"),new Place("街区",0,-21,180,"糖水铺","snack"),
            new Place("街区",-9,-21,180,"文具店","store"),new Place("街区",10,-21,180,"旧书摊","books"),
            new Place("街区",18,-17,100,"公交站 · 回家","home"),new Place("宿舍入口",19,21,0,"公寓入口","home"),
            new Place("校门",-5,7,0,"班级服务","repair")
        };
        public static readonly Place[] RoomSigns={
            new Place("住宅",-3,2.7,0,"床铺 · 休息","sleep"),new Place("住宅",2.5,3.9,0,"书桌 · 作业","homework"),
            new Place("住宅",0,-4,180,"出门 · 去学校","school"),new Place("住宅",3,-1,90,"晚间谈心","phone")};
        public static bool Has(string zone)=>Areas.Any(a=>a.Zone==zone);
        public static void Place(SaveSnapshot s,string zone)
        {
            var a=Areas.First(p=>p.Zone==zone);
            s.CurrentZone=a.Zone;s.X=a.X;s.Z=a.Z;s.Yaw=a.Angle;s.Pitch=-3;
        }
        public static string Area(double x,double z)
        {
            if(z< -11)return "街区";
            if(x>8 && z>=16)return "宿舍入口";
            if(x>8)return "操场";
            if(x< -10 && z>0)return "食堂";
            if(z>8 && Math.Abs(x)<8.5)return "教室";
            return "校门";
        }
        public static void Move(SaveSnapshot s, Campus mesh,double right,double forward,double seconds,bool run)
        {
            double dist=Math.Min(0.15,Math.Max(0,seconds))*(run?6.7:3.9)/Math.Max(1,Math.Sqrt(right*right+forward*forward));
            double a=s.Yaw*Math.PI/180,dx=(Math.Cos(a)*right+Math.Sin(a)*forward)*dist,dz=(Math.Cos(a)*forward-Math.Sin(a)*right)*dist;
            int steps=Math.Max(1,(int)Math.Ceiling(dist/0.12));
            for(int step=0;step<steps;step++)
            {
                if(mesh.CanStand(s.X+dx/steps,s.Z))s.X+=dx/steps;
                if(mesh.CanStand(s.X,s.Z+dz/steps))s.Z+=dz/steps;
            }
            if(!mesh.Room)s.CurrentZone=Area(s.X,s.Z);
        }
        public static Place Nearby(SaveSnapshot s,IList<Place> signs)
        {
            double best=4.1,a=s.Yaw*Math.PI/180;
            Place found=null;
            foreach(var place in signs)
            {
                double dx=place.X-s.X,dz=place.Z-s.Z,d=Math.Sqrt(dx*dx+dz*dz);
                double dot=(Math.Sin(a)*dx+Math.Cos(a)*dz)/Math.Max(.01,d);
                if(d>1.2 && dot<0.42)continue;
                double score=d+(1-dot)*.9;
                if(score<best){found=place;best=score;}
            }
            return found;
        }
        public static List<Place> Signs(SchoolLife game)
        {
            if(game.S.CurrentZone=="住宅")return new List<Place>(RoomSigns);
            var list=new List<Place>(CampusSigns);
            for(int i=0;i<12;i++)
            {
                string loc=Roster.Location(i,game.Now);
                if (loc=="离校")continue;
                double x,z;
                switch(loc)
                {
                    case "教室":x=(i%2==0?-1:1)*(2.1+(i/2%3)*1.85); z=12.9+(i/6)*3.5;break;
                    case "街区":x=-13+i*2.2;z=-18.1;break;
                    case "食堂":x=-24+(i%6)*2.2;z=2+i/6*3;break;
                    default:x=10+(i%5)*2.8;z=7+i/5*3;break;
                }
                list.Add(new Place(loc,x,z,0,Roster.People[i].DisplayName,"talk",i));
            }
            return list;
        }
    }

    public struct V3
    {
        public readonly float X,Y,Z;
        public V3(double x,double y,double z){X=(float)x;Y=(float)y;Z=(float)z;}
    }
    public sealed class Batch
    {
        public readonly List<V3> Vertices=new List<V3>();
        public readonly List<int> Indices=new List<int>();
        public void Quad(V3 a,V3 b,V3 c,V3 d)
        {
            int n=Vertices.Count;
            Vertices.Add(a);Vertices.Add(b);Vertices.Add(c);Vertices.Add(d);
            Indices.Add(n);Indices.Add(n+1);Indices.Add(n+2);Indices.Add(n);Indices.Add(n+2);Indices.Add(n+3);
        }
    }

    /// <summary>Shared low-poly geometry, measured in metres. Z is north, Y is height.</summary>
    public sealed partial class Campus
    {
        public readonly Dictionary<string,Batch> Parts=new Dictionary<string,Batch>();
        public readonly List<Bounds2> Solids=new List<Bounds2>();
        public readonly bool Room;

        // The renderer opts in only after verifying its external mesh is usable.
        // Capture this once per scene so a retry or another scene can't mix modes.
        public static bool UseExternalDesks { get; set; }
        readonly bool externalDesks = UseExternalDesks;
        public readonly List<V3> DeskCenters = new List<V3>();
        public bool CanStand(double x,double z)
        {
            if(Room?(Math.Abs(x)>4.55||Math.Abs(z)>4.55):(Math.Abs(x)>27.6||z< -22.3||z>22.4))return false;
            for(int i=0;i<Solids.Count;i++) if(Solids[i].Contains(x,z,.27))return false;
            return true;
        }
        public Campus(bool home,bool dorm,bool actors=false)
        {
            Room=home;
            if(actors)return;
            if(home) Bedroom(dorm); else {Grounds();School();Food();Sports();Street();}
        }
        Batch Get(string color)
        {
            if(!Parts.TryGetValue(color,out var step)){step=new Batch();Parts.Add(color,step);}
            return step;
        }
        // Oriented boxes with per-face normals calculated by each renderer.
        void Box(string color,double x,double y,double z,double w,double h,double d,bool solid=false,double angle=0)
        {
            double u=Math.Cos(angle),v=Math.Sin(angle);
            V3 Point(int sx,int sy,int sz)=>new V3(x+(sx*w*u+sz*d*v)/2,y+sy*h/2,z+(sz*d*u-sx*w*v)/2);
            V3 a=Point(-1,-1,-1),b=Point(1,-1,-1),c=Point(1,1,-1),q=Point(-1,1,-1);
            V3 e=Point(-1,-1,1),f=Point(1,-1,1),g=Point(1,1,1),j=Point(-1,1,1);
            var t=Get(color);
            t.Quad(a,q,c,b);t.Quad(e,f,g,j);t.Quad(b,c,g,f);t.Quad(a,e,j,q);t.Quad(q,j,g,c);t.Quad(a,b,f,e);
            if(solid)Solids.Add(new Bounds2(x,z,w,d));
        }
        void Tile(string color,double x,double z,double w,double d,double y=.01)
        {
            Get(color).Quad(new V3(x-w/2,y,z-d/2),new V3(x-w/2,y,z+d/2),new V3(x+w/2,y,z+d/2),new V3(x+w/2,y,z-d/2));
        }
        void Ring(string color,double x,double z,double radius,double width,double height)
        {
            for(int i=0;i<48;i++)
            {
                double t=i*Math.PI/24;
                Box(color,x+Math.Sin(t)*radius,height,z+Math.Cos(t)*radius,radius*.134,.012,width,false,t);
            }
        }
    }
}
