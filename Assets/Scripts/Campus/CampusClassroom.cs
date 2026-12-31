using System;

namespace HighSchoolSimulator.Core
{
    public sealed partial class Campus
    {
        void School()
        {
            // The inset floor is visual only. Collision uses the original north-facing footprints.
            Tile("DA9966",0,15.6,17,14.9,.027);
            for(int i=0;i<30;i++)
            {
                double z=8.42+i*.49;
                Tile(i%4==0?"E4AD73":"E9B984",0,z,16.83,.48,.029);
                for(int p=-3;p<=3;p++)Tile(Wood,p*2.68+((i%3)-1)*.45,z,.016,.48,.031);
            }
            Box(Ivory,0,2.13,22.66,17,4.26,.37,true);
            Box(Sea,0,.43,22.437,17,.86,.12);
            Box(Teal,0,.84,22.35,17,.064,.08);
            Box(Oak,0,2.03,22.4,10.3,2.5,.15);
            Box("21544B",0,2.04,22.28,10,2.31,.15);
            Box(Honey,0,.81,22.1,10.25,.065,.27);
            for(int i=0;i<6;i++)
            {
                double y=2.78-i*.26;
                Box(Mist,-3.66,y,22.17,1.64-.13*(i%3),.031,.035);
                Box(i==0?Sun:Chalk,-4.7,y,22.17,.107,.065,.035);
                Box(i%2==0?Mist:Chalk,-2.35,y,22.17,.54-.17*(i%3),.03,.035);
            }
            Box(Coral,-3,.876,22.04,.36,.078,.14);
            Box(Ivory,-2.75,.862,22.04,.083,.032,.028);
            for(int i=0;i<3;i++)Box(i==0?Sun:Chalk,3+.16*i,.863,22.04,.115,.037,.034);
            Rosette(Teal,0,3.65,22.284,.32,.32,24);
            Rosette(Chalk,0,3.65,22.26,.277,.277,24);
            Box(Ink,0,3.73,22.24,.019,.17,.034);
            Box(Ink,-.06,3.65,22.24,.121,.019,.034);
            Box("F4DFC2",0,.56,20.57,3.6,1.12,1.02,true);
            Box(Wood,0,1.16,20.57,3.75,.14,1.18);
            Box(Sea,0,.62,20.04,3.42,.86,.062);
            Box(Teal,0,.64,19.997,3.29,.72,.033);
            for(int i=0;i<3;i++)Box(i==1?Ivory:Clay,-1.22,1.265+i*.061,20.54,.41,.061,.57,false,i*.14);
            for(int k=-1;k<=1;k+=2)
            {
                Box(Ivory,k*5.25,.54,8.2,6.38,1.08,.32,true);
                Box(Teal,k*5.25,1.08,8.2,6.48,.12,.42);
                Box(Ivory,k*8.44,.61,15.5,.3,1.22,14.6,true);
                Box(Teal,k*8.44,1.26,15.5,.39,.12,14.6);
                for(int j=0;j<5;j++)
                {
                    double z=8.5+j*3.48;
                    Box(Ivory,k*8.44,2.74,z,.38,3.2,.32);
                    if(j==4)continue;
                    Box(Sea,k*8.44,3.44,z+1.74,.19,.086,3.44);
                    Box(Mist,k*8.44,3.73,z+1.74,.071,.48,3.35);
                    Box(Sea,k*8.44,2.38,z+1.74,.09,2.2,.087);
                    for(int c=0;c<4;c++)
                        Box(c%2==0?Mist:"A6D7CE",k*8.18,2.51,z+.19+c*.134,.122,2.8-.051*(c%2),.141);
                }
                for(int j=0;j<4;j++)Box(Teal,k*(2.1+j*2.06),2.46,8.2,.19,2.85,.3,true);
                for(int j=0;j<5;j++)
                for(int c=0;c<3;c++)
                {
                    double x=k*(2.1+c*1.85),z=10.7+j*2.16;
                    Footprint(x,z,.89,.55);
                    // The original second-row collision centre is inside a pupil's
                    // torso. Keep the combined desk/chair footprint there and tuck the
                    // desk in front of the pupil. Row 3 has its chairs pulled back.
                    double deskZ=j==1?12.315:z;
                    double seatZ=j==1?12.9:j==2?16.4:deskZ+.595;
                    DeskCenters.Add(new V3(x,.032,deskZ));
                    ClassroomDesk(x,deskZ,seatZ,j*3+c+k*11);
                }
                Box(Navy,k*3.7,3.95,14.7,.48,.16,7.74);
                Box("FCFAE9",k*3.7,3.84,14.7,.43,.125,7.7);
                Box(Wood,k*6.63,2.13,22.29,2.44,1.98,.14);
                Box("CE955D",k*6.63,2.13,22.193,2.29,1.82,.069);
                for(int p=0;p<6;p++)
                {
                    double x=k*6.63+(p%3-1)*.689,y=2.507-(p/3)*.758;
                    Box(p%3==0?Mist:p%3==1?Chalk:Ivory,x,y,22.144,.584,.682,.034);
                    Box(Clay,x,y+.308,22.114,.039,.039,.034);
                    for(int i=0;i<4;i++)Box(i==0?Teal:Steel,x,y+.14-i*.098,22.116,.336-.032*(p%2),.024,.037);
                }
            }
            Box("FEF5DC",0,4.24,15,21,.49,16.6);
            for(int j=-4;j<=4;j++)Box(Ivory,j*2,3.95,15,.08,.135,16.5);
            Box(Teal,0,3.8,8,5,.61,.32);
            Box(Honey,0,3.457,8,5.13,.064,.38);
            Box("CB754B",-5,1.4,7,1.19,2.8,.31,true);
            Box(Ivory,-5,1.27,6.826,1.04,1.1,.058);
            for(int i=0;i<4;i++)Box(i==0?Clay:Steel,-5,1.54-i*.165,6.779,.77-.049*(i%3),.058,.078);
            Box(Teal,-5,.35,6.81,1.1,.47,.1);
            Box(Navy,-5,.36,6.746,.74,.117,.049);
            SchoolFacade();
        }
        void ClassroomDesk(double x,double z,double seatZ,int seed)
        {
            // Separate seats and stationery are shared by both render paths. A
            // seat faces -Z, matching the fixed front direction of the pupils.
            for(int k=-1;k<=1;k+=2)
            {
                Box(Steel,x+k*.277,.279,seatZ,.056,.48,.061);
                Box(Steel,x+k*.277,.064,seatZ,.057,.069,.518);
                Box(Navy,x+k*.277,.431,seatZ+.218,.041,.788,.044);
            }
            Box(Wood,x,.445,seatZ,.691,.065,.453);
            Box(Wood,x,.783,seatZ+.218,.716,.181,.061);
            Box(Honey,x,.868,seatZ+.218,.715,.022,.064);
            if(!externalDesks) ClassroomFrame(x,z,seed);
            double angle=.256*(Pulse(seed)-.5);
            Box(seed%3==0?Clay:Sea,x-.09,.918,z-.03,.553,.029,.435,false,angle);
            Box(Chalk,x-.09,.939,z-.03,.53,.017,.419,false,angle);
            Box(Shade,x-.09,.95,z-.03,.009,.005,.409,false,angle);
            for(int i=0;i<3;i++)Tile(i==0?Sea:Mist,x-.216,z+.087-i*.058,.181,.009,.949);
            Box(seed%2==0?Clay:Navy,x+.368,.918,z,.025,.031,.365,false,-.22);
        }

        void ClassroomFrame(double x,double z,int seed)
        {
            for(int k=-1;k<=1;k+=2)
            {
                double p=x+k*.406;
                Box(Steel,p,.087,z,.066,.068,.636);
                Box(Navy,p,.05,z+.268,.086,.078,.102);
                Box(Navy,p,.05,z-.268,.086,.078,.102);
                Box(Steel,p,.415,z-.032,.063,.69,.074);
                Box(Shade,p,.49,z-.077,.035,.404,.028);
                Box(Steel,p,.779,z,.083,.118,.625);
            }
            Box(Steel,x,.389,z-.026,.842,.043,.048);
            Box(Navy,x,.664,z,.948,.043,.542);
            Box(Steel,x,.734,z+.241,.948,.131,.065);
            Box(seed%2==0?Coral:Mist,x-.089,.71,z-.064,.48,.057,.43);
            Box(Ochre,x,.831,z,1.152,.056,.774);
            Box("F7CA8A",x,.877,z,1.18,.051,.78);
            Box(Wood,x,.903,z+.308,.714,.009,.023);
        }
        void SchoolFacade()
        {
            for(int floor=0;floor<3;floor++)
            {
                double y=4.51+floor*3.5;
                Box(Ivory,0,y+1.64,16.5,22,3.28,12);
                Box("F2BD93",0,y+1.7,10.33,22,3.45,.41);
                for(int j=-5;j<=5;j++)
                {
                    double x=j*1.9;
                    Box(Teal,x,y+1.87,10,1.62,2.56,.23);
                    Box(Window,x,y+1.93,9.85,1.42,2.29,.11);
                    Box(Mist,x,y+2.6,9.77,1.44,.65,.05);
                    Box(Sea,x,y+1.93,9.73,.047,2.32,.065);
                    Box(Teal,x,y+2.25,9.73,1.48,.059,.07);
                    Box(Ivory,x,y+1.68,7.6,.135,3.42,.19);
                    Box("F4D5AD",x,y+1.68,7.711,.22,3.42,.14);
                    if((j+floor)%3==0)
                    {
                        Box(Wood,x,y+1.04,6.969,1.41,.26,.348);
                        for(int i=-1;i<=1;i++)
                        {
                            LeafMass(x+.464*i,y+1.276,6.978,.35,.28,.24,j+i,Pine,Fern,Leaf);
                            LeafMass(x+.464*i,y+1.303,6.753,.2,.122,.176,j,Clay,Coral,Honey);
                        }
                    }
                }
                Box(Shade,0,y+.12,9.2,23.6,.32,4.8);
                Box(Ivory,0,y+.189,6.746,23.65,.332,.145);
                Box("F7DDBB",0,y+.422,7.19,23,.395,.21);
                Box(Sea,0,y+.64,7.19,23,.064,.26);
                Box(Teal,0,y+1.15,7.19,23.05,.105,.26);
                for(int j=-33;j<=33;j++)Box(Sea,j*.346,y+.889,7.184,.034,.521,.073);
                for(int k=-1;k<=1;k+=2)
                {
                    Box(Clay,10.97*k,y+1.75,7.51,1.01,3.51,1.13);
                    Box(Ivory,10.97*k,y+1.75,6.903,.21,3.52,.09);
                    for(int i=0;i<4;i++)
                    {
                        Box(Teal,k*11.07,y+1.77,12+i*2.61,.2,2.13,1.98);
                        Box(Window,k*11.207,y+1.77,12+i*2.61,.105,1.96,1.81);
                    }
                }
            }
            Box(Ivory,0,15.1,15,24,.6,17);
            Box(Teal,0,15.57,15,23.5,.37,16.7);
            Box(Sea,0,15.89,6.63,23.72,.33,.27);
            Box(Clay,0,10.53,6.63,3.13,10.77,.61);
            Box(Ivory,0,10.8,6.29,2.75,3.04,.19);
            Box(Teal,0,10.8,6.168,2.61,2.87,.11);
            Rosette(Honey,0,10.8,6.091,1.238,1.238,48);
            Rosette(Chalk,0,10.8,6.075,1.114,1.114,48);
            for(int i=0;i<12;i++)
            {
                double a=i*TauCampus/12;
                Rosette(i%3==0?Clay:Ink,.947*Math.Cos(a),10.8+.947*Math.Sin(a),6.049,i%3==0?.068:.041,i%3==0?.068:.041,8);
            }
            Stem(Ink,0,10.8,6,-.612,10.621,6,.058,.044,6,true);
            Stem(Ink,0,10.8,5.992,.364,11.53,5.992,.041,.026,6,true);
            Rosette(Clay,0,10.8,5.913,.116,.116);
            for(int k=-1;k<=1;k+=2)Box(Ivory,1.517*k,10.531,6.248,.159,10.771,.185);
            Box(Teal,0,15.97,6.64,3.72,.255,1.774);
            Box(Ivory,0,5.237,6.619,3.384,.271,1.047);
        }
    }
}
