using System;

namespace HighSchoolSimulator.Core
{
    // Rendering-only kit. Keep collision footprints in original authoring order.
    public sealed partial class Campus
    {
        const string Ivory="FFF3DB", Teal="236966", Window="76ADBD", Wood="D99054", Ink="253F58", Sun="FFC362";
        const string Chalk="FFFDF1", Mist="BCD9D9", Shade="ADBFC9", Sea="418C85", Clay="DE6553",
                     Bloom="FF725E", Honey="F3BA73", Ochre="BB6847", Oak="92553E", Plum="523E49",
                     Leaf="75B85A", Lime="AFD75E", Fern="348D68", Pine="255F57",
                     Steel="618396", Navy="36536B", Coral="F59572", Lamp="FFF2B8";
        const double TauCampus=Math.PI*2;
        const int TreeSlices=7;
        static double Pulse(int seed) => .5+.5*Math.Sin(seed*47.3+12.68);
        void Footprint(double x,double z,double w,double d) => Solids.Add(new Bounds2(x,z,w,d));
        void Facet(string color,V3 a,V3 b,V3 c)
        {
            Batch batch=Get(color);int n=batch.Vertices.Count;
            batch.Vertices.Add(a);batch.Vertices.Add(b);batch.Vertices.Add(c);
            batch.Indices.Add(n);batch.Indices.Add(n+1);batch.Indices.Add(n+2);
        }
        // Tapered tube along an arbitrary segment. End rings use a right-handed local basis.
        void Stem(string color, double x,double y,double z,double a,double b,double c,
            double r,double tip,int sides=6,bool capped=false)
        {
            double u=a-x,v=b-y,w=c-z;
            double length=Math.Sqrt(u*u+v*v+w*w);
            if(length<1e-5)return;
            u/=length;v/=length;w/=length;
            double horizontal=Math.Sqrt(u*u+w*w);
            double sx=horizontal<1e-8?1:w/horizontal,sz=horizontal<1e-8?0:-u/horizontal;
            double tx=-v*sz,ty=sz*u-sx*w,tz=v*sx;
            V3 Point(int index,bool top)
            {
                double ang=index*TauCampus/sides, R=top?tip:r;
                double co=Math.Cos(ang)*R,si=Math.Sin(ang)*R;
                return new V3((top?a:x)+co*sx+si*tx,(top?b:y)+si*ty,(top?c:z)+co*sz+si*tz);
            }
            for(int i=0;i<sides;i++)
            {
                var p=Point(i,false);var q=Point(i+1,false);var t=Point(i,true);var s=Point(i+1,true);
                Get(color).Quad(p,t,s,q);
                if(capped){Facet(color,new V3(x,y,z),p,q);Facet(color,new V3(a,b,c),s,t);}
            }
        }
        void Rosette(string color,double x,double y,double z,double width,double height,int n=20)
        {
            V3 P(int i)=>new V3(x+width*Math.Cos(i*TauCampus/n),y+height*Math.Sin(i*TauCampus/n),z);
            for(int i=0;i<n;i++)Facet(color,new V3(x,y,z),P(i+1),P(i));
        }
        // Broad soft-edged shapes painted on a horizontal surface.
        void Fleck(string color,double x,double z,double y,double rx,double rz,int n=8,double skew=0)
        {
            V3 P(int i)
            {
                double s=Math.Sin(i*TauCampus/n);
                return new V3(x+rx*Math.Cos(i*TauCampus/n)+skew*s,y,z+rz*s);
            }
            for(int i=0;i<n;i++)Facet(color,new V3(x,y,z),P(i+1),P(i));
        }
        void LeafMass(double x,double y,double z,double rx,double h,double rz,int seed,
            string bottom,string body,string glint)
        {
            const int n=TreeSlices;
            V3 P(int i,int level)
            {
                double theta=(i+seed*.19)*TauCampus/n;
                double variation=Pulse(seed*17+i%n);
                double r=(.85+.26*variation)*(level==0?1:.72);
                return new V3(x+rx*r*Math.Cos(theta),y+h*(level*.68+variation*.17),z+rz*r*Math.Sin(theta));
            }
            var top=new V3(x+rx*.11,y+h,z-rz*.12);
            var low=new V3(x,y-h*.64,z);
            for(int i=0;i<n;i++)
            {
                var a=P(i,0);var b=P(i+1,0);var c=P(i,1);var d=P(i+1,1);
                Facet(bottom,low,a,b);
                Get(body).Quad(a,c,d,b);
                Facet(glint,c,top,d);
            }
        }
        void Tree(double x,double z,int type)
        {
            Footprint(x,z,.36,.39);
            int seed=(int)Math.Round(x*100+z*10);
            bool near=Math.Abs(x)<13;
            double height=(near?3.68:4.54)+Pulse(seed)*1.42;
            const string bark="78554C";
            Stem(bark,x,0,z,x+.09,2.07,z,.29,.18,8);
            Stem(Oak,x+.09,2,z,x-.28,height,z+.4,.19,.09,7);
            for(int i=0;i<5;i++)
            {
                double angle=i*2.4+seed;
                double a=Math.Sin(angle),b=Math.Cos(angle);
                Stem(bark,x,.54,z,x+a*.75,.02,z+b*.75,.16,.07,4);
                Stem(bark,x+.07,1.93+i*.15,z,x+a*1.43,height,z+b*1.44,.115,.052,5);
            }
            LeafMass(x,height-.24,z,2.48,1.7,2.33,seed,Pine,Fern,Leaf);
            for(int i=0;i<(near?20:10);i++)
            {
                double angle=i*2.4+seed,scale=Pulse(seed+i);
                double reach=i<8?1.96:i<14?1.54:1;
                double a=x+Math.Sin(angle)*reach,b=z+Math.Cos(angle)*reach;
                double y=height-.15+(i<8?0:i<14?.78:1.45)+scale*.41;
                double s=.72+scale*.75;
                bool sunny=i>=8||i%3==0;
                LeafMass(a,y,b,s,.63*s,s*.9,seed+i,sunny?Fern:Pine,sunny?Leaf:Fern,sunny?Lime:Leaf);
                if((type%3==0||near)&&i%3!=2)
                {
                    double p=a+Math.Sin(angle)*s*.6,q=b+Math.Cos(angle)*s*.6;
                    LeafMass(p,y+.12,q,s*.46,s*.34,s*.43,seed-i,Clay,Bloom,Coral);
                    if(near)LeafMass(p+.42,y+.32,q+.29,.39,.31,.45,seed+3*i,Clay,Bloom,Honey);
                }
            }
            if(!near)return;
            // Fixed colour pooling and fallen petals keep the CPU and URP versions visually related.
            for(int i=0;i<52;i++)
            {
                double dx=Pulse(seed+i*7)*5.6-2.8,dz=Pulse(seed-i*3)*5-2.5;
                double px=x+dx,pz=z+dz;
                if(Math.Abs(px)>8||pz>7.8||pz< -10.55)continue;
                bool petal=i%3==0;
                Fleck(petal?(i%2==0?Bloom:Coral):"D3D9D5",px,pz,.017+i*.00012,
                    petal?.052:.31,petal?.026:.23,6,petal?.025:.11);
            }
        }
        void Bench(double x,double z)
        {
            Footprint(x,z,2.4,.64);
            for(int k=-1;k<=1;k+=2)
            {
                double px=x+k*.99;
                Box(Navy,px,.045,z,.14,.08,.66);
                Box(Steel,px,.25,z,.085,.44,.16);
                Box(Navy,px,.46,z,.12,.074,.63);
                Stem(Steel,px,.37,z+.19,px,1.1,z+.41,.046,.041,5);
            }
            for(int i=0;i<4;i++)Box(i%2==0?Wood:Honey,x,.53,z-.24+.16*i,2.4,.082,.145);
            for(int i=0;i<3;i++)Box(i==1?Wood:Honey,x,.75+i*.14,z+.235+i*.04,2.4,.117,.066);
        }
    }
}
