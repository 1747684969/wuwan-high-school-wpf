using System;

namespace HighSchoolSimulator.Core
{
    public sealed partial class Campus
    {
        void Street()
        {
            Tile("687583",0,-14.5,63,6.5,.012);
            Tile("E6D9BC",0,-20.6,64,6,.014);
            for(int j=-6;j<=6;j++)Tile("FDE1A2",j*5,-14.5,2.55,.09,.019);
            for(int j=-4;j<=4;j++)Tile(Ivory,0,-14.5+j*.69,6,.31,.022);
            for(int j=-16;j<=16;j++)Tile(Shade,j*1.75,-20.6,.029,6,.016);
            for(int j=0;j<=3;j++)Tile(Shade,0,-18.05-j*1.55,60,.023,.017);
            Tile(Honey,0,-18.523,62,.31,.019);
            for(int i=0;i<3;i++)Tile(Sun,0,-18.62+i*.096,62,.041,.023);
            for(int i=-2;i<=2;i++)Storefront(i);
            for(int i=-1;i<=1;i+=2)
            {
                Box(Ink,18+i*2,1.52,-18.8,.11,3.04,.12,true);
                Box(Sea,18+i*2,.576,-18.8,.16,1.14,.164);
            }
            Box(Teal,18,3.14,-18.8,5,.26,1.86);
            Box(Sun,18,2.98,-18.8,5,.08,1.85);
            Box(Steel,18,1.879,-19.656,3.87,1.82,.078);
            Box(Ivory,18,1.879,-19.584,3.764,1.706,.118);
            for(int i=0;i<3;i++)
            {
                double y=1.47+.411*i;
                Box(i==0?Sea:i==1?Clay:Steel,18,y,-19.507,3.382,.063,.077);
                for(int q=0;q<7;q++)Stem(Teal,16.525+.491*q,y,-19.481,16.525+.491*q,y,-19.434,.086,.086,8,true);
            }
            Bench(18,-19.4);
        }
        void Storefront(int i)
        {
            double x=i*9;
            string color=i==0?Clay:i%2==0?"517697":i==1?Teal:Sea;
            Box(i%2==0?"F6D9A9":"EEDBCC",x,6,-26.5,8.93,12,7,true);
            Box(Ink,x,1.7,-22.91,8.5,3.4,.21);
            Box(color,x,4,-22.65,8.9,1.33,.36);
            Box(Honey,x,4.74,-22.645,8.946,.143,.516);
            Box(Teal,x,12.19,-26.39,9.02,.504,7.92);
            Box(Chalk,x,11.848,-22.82,8.98,.24,.91);
            for(int j=-3;j<=3;j++)
            {
                double a=x+j*1.22;
                string stripe=j%2==0?Ivory:color;
                // Strip awning slopes toward pedestrians. Render both sides with separate normals.
                var l=new V3(a-.61,3.352,-22.883);var r=new V3(a+.61,3.352,-22.883);
                var p=new V3(a-.61,2.931,-20.614);var q=new V3(a+.61,2.931,-20.614);
                Get(stripe).Quad(l,p,q,r);Get(stripe).Quad(l,r,q,p);
                Box(stripe,a,2.829,-20.614,1.215,.213,.049);
                for(int k=-1;k<=1;k+=2)
                {
                    double center=a+k*.303;
                    for(int n=0;n<8;n++)
                    {
                        V3 Edge(int t)=>new V3(center+.303*Math.Cos(Math.PI*t/8),2.727-.159*Math.Sin(Math.PI*t/8),-20.61);
                        var c=new V3(center,2.727,-20.61);
                        Facet(stripe,c,Edge(n+1),Edge(n));Facet(stripe,c,Edge(n),Edge(n+1));
                    }
                }
            }
            Box(Wood,x,.64,-22.07,7.64,1.28,1.11,true);
            Box(color,x,.575,-21.496,7.71,1.137,.062);
            Box(Ivory,x,1.275,-22.019,7.782,.081,1.18);
            Box(Honey,x,1.137,-21.44,7.772,.089,.087);
            Box(Oak,x,.16,-21.475,7.728,.278,.151);
            for(int j=-2;j<=2;j++)
            {
                double a=x+j*1.426;
                for(int f=0;f<2;f++)
                {
                    double b=x+j*1.62,y=6.08+f*3.17;
                    Box(Teal,b,y,-22.86,1.33,2.26,.32);
                    Box(Window,b,y,-22.662,1.218,2.127,.131);
                    Box(Mist,b,y+.601,-22.568,1.186,.687,.079);
                    Box(Sea,b,y,-22.536,.063,2.167,.092);
                    Box(Ivory,b,y-1.072,-22.532,1.531,.15,.55);
                    if((i+j+f)%3==0)
                    {
                        Box(Ochre,b,y-.871,-22.299,1.155,.339,.424);
                        LeafMass(b,y-.574,-22.17,.68,.36,.352,j,Pine,Fern,Leaf);
                    }
                }
                Box(Sea,a,2.018,-22.749,1.278,1.289,.138);
                Box(Lamp,a,2.539,-22.654,1.176,.108,.128);
                Box(Ivory,a,2.114,-22.653,.853,.588,.118);
                for(int k=0;k<3;k++)Box(k==0?color:Steel,a,2.267-.155*k,-22.567,.593-.073*k,.048,.071);
                if(i==0)
                {
                    Box(Wood,a,1.349,-21.931,1.161,.069,.675);
                    for(int k=-1;k<=1;k++)
                    {
                        double b=a+k*.344;
                        Stem(k==0?Coral:Sun,b,1.39,-21.851,b,1.74,-21.851,.103,.139,8,true);
                        Stem(Chalk,b,1.737,-21.851,b,1.774,-21.851,.15,.148,8,true);
                        Stem(Clay,b,1.768,-21.851,b+.068,1.982,-21.851,.016,.016,5,true);
                        Stem(Teal,b,1.49,-21.851,b,1.606,-21.851,.12,.13,8);
                    }
                }
                else if(i==-1)
                {
                    for(int k=-1;k<=1;k++)
                    {
                        double b=a+.363*k;
                        Stem(k==0?Coral:Sea,b,1.326,-21.931,b,1.615,-21.931,.111,.139,9,true);
                        for(int s=-1;s<=1;s++)
                            Stem(s==0?Clay:s==1?Honey:Steel,b+.061*s,1.586,-21.931,b+.146*s,1.851+.079*Pulse(j+s),-21.952,.026,.025,5,true);
                    }
                }
                else
                {
                    for(int k=0;k<4;k++)
                    {
                        double y=1.346+k*.118;
                        Box(k%3==0?Sea:k==1?Clay:Steel,a,y,-21.929,.822,.122,.592);
                        Box(Ivory,a+.06,y,-21.622,.546,.081,.028);
                    }
                    for(int k=0;k<3;k++)
                        Box(k==0?Sun:k==1?Clay:Sea,a+.518+.098*k,1.59,-21.929,.094,.54,.557);
                }
            }
            // A lantern frames each end of the stall without covering the sign.
            for(int k=-1;k<=1;k+=2)
            {
                double a=x+3.9*k;
                Box(Ivory,x+4.27*k,1.66,-22.83,.294,3.32,.447);
                Box(Plum,a,2.646,-21.282,.033,.685,.033);
                Stem(Plum,a,1.926,-21.282,a,2.459,-21.282,.119,.119,10,true);
                Stem(color,a,1.982,-21.282,a,2.097,-21.282,.11,.175,10);
                Stem(color,a,2.097,-21.282,a,2.292,-21.282,.175,.175,10);
                Stem(color,a,2.292,-21.282,a,2.404,-21.282,.175,.11,10);
                Stem(Lamp,a,2.196,-21.282,a,2.242,-21.282,.179,.179,10);
            }
        }
    }
}
