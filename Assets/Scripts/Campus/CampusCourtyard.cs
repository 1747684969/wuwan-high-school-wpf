using System;

namespace HighSchoolSimulator.Core
{
    public sealed partial class Campus
    {
        void Grounds()
        {
            Tile("B3CD85",0,0,185,185,-.05);
            Tile("E8E6D7",0,1,16,28,0);
            Tile("F4EAD2",0,1,54,4.5,.006);
            for(int side=-1;side<=1;side+=2)
            {
                Tile(Shade,side*3.84,-1, .46,23,.007);
                Tile(Ivory,side*3.84,-1,.24,23,.008);
                Tile(Honey,side*3.84,-1,.048,23,.009);
            }
            for(int i=-4;i<=4;i++)Tile("C6C9B9",i*1.6,-1,.019,23,.012);
            for(int i=-6;i<=4;i++)Tile("C6C9B9",0,i*1.85,16,.021,.013);
            for(int k=-1;k<=1;k+=2)
            {
                for(int i=0;i<4;i++)Tree(k*8.9,-9+i*5,i);
                for(int i=0;i<7;i++)Tree(k*26.5,-9+5*i,i+1);
                for(int i=0;i<3;i++)Tree(k*(12.3+5.6*i),-10,i);
                Fence(k);
                Planter(k*5.75,-1);
                Bench(k*5,4.8);
                for(int j=0;j<3;j++)Lantern(k,-7+j*7,j);
            }
            Box(Teal,0,4,-11,10.8,.76,1.18);
            Box(Ivory,0,4.54,-11,11.6,.33,1.44);
            Box(Sea,0,4.76,-11,11.96,.12,1.7);
            Box(Sun,0,3.65,-11,10.84,.045,1.21);
            WelcomeDesk();
            HorizonBlocks();
        }
        void Fence(int k)
        {
            Box("F2DABA",k*16.3,.43,-11.1,23.5,.86,.44,true);
            Box(Teal,k*16.3,.89,-11.1,23.7,.13,.54);
            for(int i=0;i<23;i++)
            {
                Box(Sea,k*(5.5+i),1.39,-11.1,.064,1.3,.064);
                Box(Sea,k*(6+i),1.39,-11.1,.064,1.3,.064);
                if(i%4==0)
                {
                    Box(Clay,k*(5.5+i),1,-11.1,.49,2,.5);
                    Box(Ivory,k*(5.5+i),2.03,-11.1,.56,.11,.58);
                }
            }
            Box(Teal,k*16.3,1.93,-11.1,23.7,.085,.14);
            Box(Teal,k*16.3,1.71,-11.1,23.7,.04,.09);
            Box(Ivory,k*4.4,2.1,-11,.92,4.2,.94,true);
            Box(Clay,k*4.4,2.12,-11,.68,4.24,1.0);
            Box(Teal,k*4.4,.27,-11,1.02,.54,1.15);
            Box(Ivory,k*4.4,.61,-11,1.09,.14,1.18);
            Box(Sun,k*4.4,3.32,-11,.96,.09,1.03);
            Box(Sea,k*4.4,3.51,-11,1.14,.23,1.09);
        }
        void Planter(double x,double z)
        {
            Box("DF8366",x,.48,z,3.2,.96,1.12,true);
            for(int i=-3;i<=3;i++)Box(Clay,x+i*.42,.47,z,.32,.62,1.136);
            Box(Ochre,x,.11,z,3.3,.19,1.2);
            Box(Ivory,x,.99,z,3.44,.14,1.25);
            Box(Plum,x,1.06,z,3.18,.03,1.01);
            for(int j=0;j<7;j++)
            {
                double a=x+(j-3)*.44,b=1.28+Pulse(j)*.08;
                LeafMass(a,b,z,.48,.46,.49,j,Pine,Fern,Leaf);
                for(int i=0;i<2;i++)
                    LeafMass(a+i*.17,b+i*.14,z-.4+i*.14,.21,.18,.19,j*7+i,Clay,i==0?Bloom:Coral,Sun);
            }
        }
        void Lantern(int k,double z,int row)
        {
            double x=k*7.25;
            Footprint(x,z,.099,.099);
            Stem(Ink,x,0,z,x,3.9,z,.074,.048,8);
            Stem(Navy,x,0,z,x,.61,z,.16,.113,8,true);
            Stem(Steel,x,.58,z,x,.76,z,.136,.072);
            Stem(Teal,x,3.68,z,x,3.84,z,.094,.31,8,true);
            Stem(Lamp,x,3.835,z,x,4.27,z,.29,.34,8,true);
            Stem(Teal,x,4.28,z,x,4.51,z,.44,.055,8,true);
            for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2)
                Stem(Ink,x+i*.19,3.83,z+j*.19,x+i*.237,4.29,z+j*.237,.023,.023,4);
            double a=k*6.78;
            string color=row%2==0?Clay:Sea;
            Box(Ink,a,3.62,z,1.12,.046,.068);
            Box(color,a,2.89,z,.81,1.38,.05);
            Facet(color,new V3(a-.405,2.21,z-.025),new V3(a+.405,2.21,z-.025),new V3(a,1.96,z-.025));
            Rosette(Ivory,a,3.12,z-.029,.257,.257);
            Rosette(color,a,3.12,z-.032,.227,.227);
            for(int i=-1;i<=1;i++)Box(Ivory,a+i*.083,3.09,z-.041,.057,.176+i*.076,.013);
            Box(Sun,a,2.655,z-.036,.48,.042,.025);
            Box(Ivory,a,2.54,z-.036,.22,.048,.025);
        }
        void WelcomeDesk()
        {
            Box(Wood,0,.6,-1,3.05,1.2,.95,true);
            Box(Teal,0,.64,-1.5,2.92,.95,.06);
            for(int j=-9;j<=9;j++)Box(Sea,j*.15,.57,-1.534,.084,.74,.011);
            Box(Sun,0,.98,-1.55,2.62,.055,.04);
            Box(Ivory,0,1.22,-1,3.28,.12,1.11);
            Rosette(Sea,0,.622,-1.549,.28,.28);
            Rosette(Ivory,0,.622,-1.555,.224,.224);
            for(int j=-1;j<=1;j++)Box(Teal,j*.084,.59,-1.564,.064,.192+j*.071,.014);
            for(int side=-1;side<=1;side+=2)
            {
                Box(Teal,side*1.51,.592,-1,.07,1.19,1.01);
                Box(Wood,side*1.43,1.73,-.53,.085,1,.085);
                Box(Oak,side*1.43,1.65,-.53,.093,.14,.095);
                for(int i=0;i<3;i++)Box(i==1?Coral:Honey,side*(.86+i*.14),.57,-1.548,.066,.06+i*.052,.016);
            }
            for(int j=-1;j<=1;j++)
            {
                double x=j*.81;
                Box(j==0?Clay:Teal,x,1.31,-1,.54,.046,.66,false,.12*j);
                Box(Chalk,x,1.346,-1,.512,.046,.623,false,.12*j);
                Box(Sea,x,1.376,-.82,.3,.012,.058);
                for(int i=0;i<4;i++)Tile(Shade,x,-.923-i*.069,.37,.013,1.372);
                Box(j==1?Clay:Ink,x+.168,1.382,-1.19,.024,.026,.31,false,-.32);
            }
            Box(Teal,0,2.15,-.53,3.6,.82,.11);
            Box(Wood,0,2.595,-.53,3.72,.075,.14);
            Box(Honey,0,1.706,-.53,3.72,.075,.14);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Honey,s*1.84,2.15,-.53,.08,.82,.14);
                Rosette(Clay,s*1.82,2.48,-.614,.145,.145,12);
                Rosette(Sun,s*1.82,2.48,-.625,.069,.069,12);
            }
            // Cut paper pennants suspended either side of the reception sign.
            for(int s=-1;s<=1;s+=2)
            {
                V3 Cable(double t)=>new V3(s*(1.81+t*5.44),2.57+1.04*t-1.89*t*(1-t),-.55+t*.55);
                for(int i=0;i<12;i++)
                {
                    var a=Cable(i/12.0);var b=Cable((i+1)/12.0);var m=Cable((i+.5)/12.0);
                    Stem(Plum,a.X,a.Y,a.Z,b.X,b.Y,b.Z,.012,.012,4);
                    var point=new V3(m.X,m.Y-.36,m.Z);
                    string color=i%4==0?Bloom:i%4==1?Ivory:i%4==2?Sea:Sun;
                    Facet(color,a,b,point);Facet(color,b,a,point);
                }
            }
        }
        void HorizonBlocks()
        {
            for(int j=0;j<21;j++)
            {
                double x=-66+6.7*j,h=8+(j*37)%15;
                for(int k=-1;k<=1;k+=2)
                {
                    double z=k*(52+j%3*7);
                    Box(j%2==0?"A9C7D6":"C7DDDF",x,h/2,z,6.3,h,7);
                    Box(Shade,x,h+.7,z,3.4,1.4,3.7);
                    for(int f=0;f<h/3-1;f++)
                        Box("91B0C4",x,1+f*3,z-k*3.52,5.25,1.33,.08);
                }
            }
        }
    }
}
