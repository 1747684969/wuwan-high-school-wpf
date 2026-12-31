using System;

namespace HighSchoolSimulator.Core
{
    public sealed partial class Campus
    {
        // The input place owns both the anchor and the schedule. The illustrator
        // only writes render batches, never solids or simulation state.
        public void Student(Place at) => new StudentIllustration(this, at).Draw();

        sealed class StudentIllustration
        {
            const double Tau = Math.PI * 2;
            const string Ink = "25314B", White = "FFFDF2", Shirt = "F3F9F8", Cool = "BFD5E1",
                Navy = "304569", Fold = "536A89", Rose = "B3545A", Coral = "F47661",
                Gold = "FFCA67", Mint = "56C4B2", Sea = "197E81", Blue = "396DA6";
            readonly Campus mesh;
            readonly int id;
            readonly double originX, originZ, dy;
            readonly string hair, sheen, skin, blush, trim, iris;
            readonly bool longHair, sporty;
            readonly int part;

            internal StudentIllustration(Campus mesh, Place place)
            {
                this.mesh = mesh;
                originX = place.X;
                originZ = place.Z;
                dy = place.Zone == "教室" ? -.26 : 0;
                id = place.Student;
                longHair = id % 2 == 0;
                sporty = id == 1 || id == 5;
                bool chestnut = id % 3 == 1, tan = id % 3 == 2;
                hair = chestnut ? "573D46" : "303348";
                sheen = chestnut ? "935F5D" : "5F6481";
                skin = tan ? "EFB38A" : "FFDAC1";
                blush = tan ? "D98671" : "F3A28A";
                trim = id % 4 == 1 ? Sea : Blue;
                iris = id % 3 == 0 ? Sea : chestnut ? "9A5B3F" : Blue;
                part = id % 4 < 2 ? 1 : -1;
            }

            // Local y is measured in standing pose. Shoes remain planted when
            // the original seated upper-body offset is applied.
            V3 P(double x, double y, double z) => new V3(originX+x, y+dy, originZ+z);
            void Tri(string color, V3 a, V3 b, V3 c)
            {
                var batch = mesh.Get(color);
                int v = batch.Vertices.Count;
                batch.Vertices.Add(a); batch.Vertices.Add(b); batch.Vertices.Add(c);
                batch.Indices.Add(v); batch.Indices.Add(v+1); batch.Indices.Add(v+2);
            }

            readonly struct Section
            {
                public readonly double Y, Width, Depth, Z, X;
                public Section(double y, double width, double depth, double z=0, double x=0)
                { Y=y; Width=width; Depth=depth; Z=z; X=x; }
            }
            V3 Edge(Section ring, double angle) =>
                P(ring.X + ring.Width*Math.Sin(angle), ring.Y, ring.Z - ring.Depth*Math.Cos(angle));

            // Profiles run bottom to top. The front meridian looks along -Z.
            // Duplicated face vertices give each panel a cel-like flat normal.
            void Shape(string color, int sides, params Section[] profile)
            {
                var bottom=profile[0];
                var top=profile[profile.Length-1];
                var batch=mesh.Get(color);
                for(int k=0;k<sides;k++)
                {
                    double a=Tau*k/sides, b=Tau*(k+1)/sides;
                    var left=Edge(bottom,a);
                    var right=Edge(bottom,b);
                    Tri(color,P(bottom.X,bottom.Y,bottom.Z),left,right);
                    for(int j=1;j<profile.Length;j++)
                    {
                        var nextLeft=Edge(profile[j],a);
                        var nextRight=Edge(profile[j],b);
                        batch.Quad(left,nextLeft,nextRight,right);
                        left=nextLeft; right=nextRight;
                    }
                    Tri(color,P(top.X,top.Y,top.Z),right,left);
                }
            }

            // Project small patches onto the ring profile, including its flat
            // facets, so the face stays coherent from oblique camera angles.
            static double Front(Section[] profile, int sides, double x, double y)
            {
                int k=1;
                while(k<profile.Length-1 && profile[k].Y<y)k++;
                var a=profile[k-1]; var b=profile[k];
                double t=Math.Max(0,Math.Min(1,(y-a.Y)/(b.Y-a.Y)));
                double rx=a.Width+(b.Width-a.Width)*t;
                double rz=a.Depth+(b.Depth-a.Depth)*t;
                double center=a.Z+(b.Z-a.Z)*t;
                double u=Math.Min(1,Math.Abs(x-a.X-(b.X-a.X)*t)/rx);
                double angle=Tau/sides;
                double mid=(Math.Min(sides/4-1,(int)(Math.Asin(u)/angle))+.5)*angle;
                return center-rz*(Math.Cos(angle*.5)-u*Math.Sin(mid))/Math.Cos(mid);
            }

            // A cut-paper patch may be reflected across the midline. Correct its
            // facing here instead of duplicating both sides of every triangle.
            void Patch(string color, V3 a, V3 b, V3 c)
            {
                double cross=(b.X-a.X)*(c.Y-a.Y)-(c.X-a.X)*(b.Y-a.Y);
                if(cross<0)Tri(color,a,b,c);
                else if(cross>0)Tri(color,a,c,b);
            }
            void Patch(string color, V3 a, V3 b, V3 c, V3 d)
            { Patch(color,a,b,c); Patch(color,a,c,d); }

            static readonly Section[] Face = {
                new Section(1.315,.038,.042,-.051),
                new Section(1.350,.096,.100,-.032),
                new Section(1.423,.152,.145,-.016),
                new Section(1.485,.173,.163,-.004),
                new Section(1.560,.177,.164),
                new Section(1.631,.167,.145),
                new Section(1.693,.120,.110)
            };
            const int FaceSides=20;
            V3 F(double x,double y,double relief=0) => P(x,y,Front(Face,FaceSides,x,y)-.002-relief);
            void Dot(string color,double x,double y,double w,double h,double relief,int sides=10)
            {
                var center=F(x,y,relief);
                V3 DotEdge(int k) => F(x+w*Math.Cos(k*Tau/sides),y+h*Math.Sin(k*Tau/sides),relief);
                for(int k=0;k<sides;k++)Patch(color,center,DotEdge(k),DotEdge(k+1));
            }

            void Expression(int side)
            {
                // Inner and outer corners share the same coordinates on each
                // side. Brow pitch and lid height are independent of the iris.
                double h=sporty?.94:id==6||id==7?1.12:1;
                double lift=id==4||id==5||id==9?.008:id==3||id==7?-.005:.002;
                V3 Eye(double x,double y,double z) => F(side*x,1.510+y*h,z);
                Dot(blush,side*.114,1.458,.023,.007,0);
                Dot(White,side*.080,1.506,.042,.029*h,.002,14);
                Dot(Ink,side*.079,1.507,.026,.031*h,.005,12);
                Dot(iris,side*.079,1.505,.021,.025*h,.007,12);
                Dot(Ink,side*.079,1.514,.014,.020*h,.009);
                Dot(iris==Sea?Mint:iris==Blue?Cool:Gold,side*.080,1.490,.011,.005,.009);
                Dot(White,side*.079-.010,1.520,.0077,.008,.012,8);
                Dot(White,side*.079+.009,1.499,.0034,.0032,.012,6);
                Patch(Ink,Eye(.034,.001,.010),Eye(.050,.021,.011),Eye(.052,.015,.010));
                Patch(Ink,Eye(.050,.021,.011),Eye(.078,.034,.011),Eye(.078,.022,.011),Eye(.052,.015,.010));
                Patch(Ink,Eye(.078,.034,.011),Eye(.110,.031,.011),Eye(.109,.020,.011),Eye(.078,.022,.011));
                Patch(Ink,Eye(.110,.031,.011),Eye(.132,.014,.010),Eye(.122,-.008,.010),Eye(.109,.020,.011));
                if(longHair)Patch(Ink,Eye(.105,.021,.012),Eye(.140,.030,.010),Eye(.119,.006,.011));
                Patch(hair,Eye(.041,.057-lift,.003),Eye(.081,.067,.003),Eye(.080,.075,.003),Eye(.041,.067-lift,.003));
                Patch(hair,Eye(.081,.067,.003),Eye(.122,.055+lift,.003),Eye(.080,.075,.003));

                if(id==2 || id==9 || id==10)
                {
                    string frame=id==9?Rose:Ink;
                    V3 Lens(int k,double r) => Eye(.079+.057*r*Math.Cos(Tau*k/16),.044*r*Math.Sin(Tau*k/16),.022);
                    for(int j=0;j<16;j++)
                        Patch(frame,Lens(j,1),Lens(j+1,1),Lens(j+1,.905),Lens(j,.905));
                    Patch(frame,Eye(0,.006,.022),Eye(0,.010,.022),Eye(.026,.010,.022),Eye(.026,.006,.022));
                    mesh.Box(frame,originX+side*.161,1.519+dy,originZ-.065,.006,.008,.127,false,side*.39);
                }
            }

            void Head()
            {
                Shape(skin,FaceSides,Face);
                for(int side=-1;side<=1;side+=2)
                {
                    Expression(side);
                    Shape(skin,8,new Section(1.437,.011,.010,.004,side*.170),
                        new Section(1.476,.026,.028,.003,side*.169),
                        new Section(1.513,.017,.019,.006,side*.170));
                    double lift=sporty || id==0 || id==6?.011:id==7?.001:.005;
                    var inner=F(side*.021,1.414,.002);
                    var outer=F(side*.022,1.408,.002);
                    Patch(Rose,F(0,1.412,.002),inner,outer,F(0,1.405,.002));
                    Patch(Rose,inner,F(side*.037,1.415+lift,.002),outer);
                }
                Patch(blush,F(-.006,1.463),F(.006,1.452),F(-.005,1.453,.009));
                Haircut();
            }

            static readonly Section[] Cap = {
                new Section(1.601,.191,.180,.008),
                new Section(1.638,.191,.184,.006),
                new Section(1.682,.174,.175,.004),
                new Section(1.726,.134,.149,.005),
                new Section(1.751,.084,.102,.007),
                new Section(1.7645,.028,.032,.007)
            };
            void Haircut()
            {
                const int n=20;
                Shape(hair,n,Cap);
                double hem=longHair ? (id==0 || id==4 ? 1.189 : id==8 ? 1.235 : 1.319) :
                    sporty ? 1.460 : 1.417;
                // Open arc around the ears. A separate inner surface protects
                // the silhouette when the observer looks up from below.
                V3 Root(int i) => Edge(Cap[0],Tau*i/n);
                V3 Arc(int i,int layer,double inset=0)
                {
                    double a=Tau*i/n;
                    double radius=(layer==0?.194:longHair?.185:.152)-inset;
                    double z=layer==0?.014:longHair?.081:.039;
                    double y=layer==0?1.501:hem+.051;
                    double fall=longHair?.025:.015;
                    return P(radius*Math.Sin(a),y+fall*Math.Cos(3*a),
                        z-(radius-.009)*Math.Cos(a));
                }
                for(int j=5;j<15;j++)
                {
                    var endA=Arc(j,1); var endB=Arc(j+1,1);
                    var middleA=Arc(j,0); var middleB=Arc(j+1,0);
                    mesh.Get(hair).Quad(middleA,Root(j),Root(j+1),middleB);
                    mesh.Get(hair).Quad(endA,middleA,middleB,endB);
                    double angle=Tau*(j+.52)/n;
                    double r=longHair?.180:.154;
                    var tip=P(r*Math.Sin(angle),hem+(j%3)*.013,(longHair?.083:.043)-(r-.017)*Math.Cos(angle));
                    Tri(hair,endA,endB,tip);
                    var innerA=Arc(j,1,.025); var innerB=Arc(j+1,1,.025);
                    Tri(hair,innerB,innerA,tip);
                    mesh.Get(hair).Quad(innerB,middleB,middleA,innerA);
                    if(j%3!=0)continue;
                    var v=Edge(Cap[2],Tau*(j+.52)/n);
                    var w=Edge(Cap[1],Tau*(j+.64)/n);
                    Tri(sheen,Edge(Cap[1],Tau*(j+.17)/n),v,w);
                }

                // Different fringe partings, temple lengths and stepped light bands.
                V3 Fringe(double x,double y,double bias=0)
                {
                    double xc=x*part;
                    var plane=y>=1.601?Front(Cap,20,xc,y):Front(Face,FaceSides,xc,y)-.007;
                    return P(xc,y,plane-.009-bias);
                }
                for(int k=0;k<6;k++)
                {
                    double x0=-.174+.058*k,x1=x0+.058, mid=x0+.029;
                    double end=1.575+.015*Math.Cos((k+id)*2.13)+(sporty?.022:0);
                    double sweep=k<4?-.020:.013;
                    var left=Fringe(x0,1.623);
                    var right=Fringe(x1,1.623);
                    var crease=Fringe(mid,1.646,.004);
                    var knee=Fringe(mid+sweep*.48,1.608,.006);
                    var tip=Fringe(mid+sweep,end,.010);
                    Patch(hair,left,crease,knee);
                    Patch(hair,crease,right,knee);
                    Patch(hair,left,knee,tip);
                    Patch(hair,knee,right,tip);
                    if(k==0 || k==5)continue;
                    double y=1.681-.014*Math.Abs(k-2.5);
                    Patch(sheen,Fringe(x0+.006,y-.009),Fringe(x0+.017,y+.003),
                        Fringe(x1-.004,y+.010),Fringe(x1-.014,y-.004));
                }

                for(int s=-1;s<=1;s+=2)
                {
                    double tip=longHair?1.388+.018*part*s:1.489;
                    Shape(hair,6,new Section(tip,.004,.006,-.075,s*.155),
                        new Section(1.530,.021,.045,-.068,s*.167),
                        new Section(1.608,.022,.047,-.053,s*.168),
                        new Section(1.652,.019,.024,-.043,s*.162));
                    Patch(sheen,P(s*.178,1.542,-.099),P(s*.169,1.586,-.109),P(s*.163,1.537,-.114));
                }
                if(id==0 || id==6 || id==8 || id==9)
                {
                    // Phoenix petals for the class editor, mint leaf for the
                    // nature notebook and paired correction colours for Siqi.
                    var color=id==8?Mint:id==9?Blue:Coral;
                    Patch(color,Fringe(.106,1.617,.016),Fringe(.132,1.639,.016),
                        Fringe(.159,1.639,.016),Fringe(.142,1.624,.016));
                    Patch(id==9?Coral:Gold,Fringe(.115,1.609,.016),Fringe(.145,1.613,.016),
                        Fringe(.163,1.631,.016),Fringe(.162,1.617,.016));
                }
            }

            static readonly Section[] Body = {
                new Section(.765,.193,.133),
                new Section(.811,.211,.142),
                new Section(.982,.196,.133),
                new Section(1.17,.208,.146),
                new Section(1.275,.219,.137),
                new Section(1.314,.170,.115),
                new Section(1.343,.090,.088)
            };
            V3 Cloth(double x,double y,double relief=.004) => P(x,y,Front(Body,12,x,y)-relief);
            void Uniform()
            {
                Shape(skin,10,new Section(1.279,.074,.067),
                    new Section(1.363,.065,.057),new Section(1.413,.070,.056));
                Shape(Shirt,12,Body);
                Shape(trim,12,new Section(.764,.197,.136),new Section(.783,.203,.141));
                Shape(Cool,12,new Section(.784,.204,.142),new Section(.795,.209,.144));
                for(int s=-1;s<=1;s+=2)
                {
                    V3 C(double x,double y,double depth=.004) => Cloth(s*x,y,depth);
                    Patch(Cool,C(.032,1.109),C(.035,.985),C(.105,.842));
                    Patch(Cool,C(.123,.828),C(.177,.875),C(.182,1.082));
                    Patch(trim,C(0,1.215),C(.078,1.332),C(.156,1.292),C(.072,1.204));
                    Patch(Cool,C(.012,1.242,.009),C(.074,1.337,.009),C(.127,1.292,.009),C(.066,1.215,.009));
                    Patch(White,C(.014,1.251,.013),C(.071,1.332,.013),C(.112,1.296,.013),C(.063,1.231,.013));
                    Patch(trim,C(.077,1.305,.014),C(.080,1.326,.014),C(.181,1.296,.014),C(.196,1.274,.014));
                    // Back yoke in the school's two uniform colours.
                    V3 Back(double x,double y) => P(s*x,y,-Front(Body,12,x,y)+.006);
                    V3 a=Back(0,1.231),b=Back(.10,1.25),c=Back(.10,1.29),d=Back(0,1.266);
                    if(s==1)mesh.Get(trim).Quad(a,b,c,d);
                    else mesh.Get(trim).Quad(d,c,b,a);
                    Patch(trim,C(0,1.171,.013),C(.037,1.219,.013),C(.014,1.253,.013),C(0,1.246,.013));
                    Sleeve(s);
                }
                // Stitched shield and two-tone book, kept readable at close range.
                Patch(Cool,Cloth(.073,1.067),Cloth(.073,1.178),Cloth(.162,1.178),Cloth(.162,1.084));
                Patch(White,Cloth(.077,1.074,.008),Cloth(.077,1.174,.008),
                    Cloth(.157,1.174,.008),Cloth(.157,1.087,.008));
                Patch(trim,Cloth(.089,1.125,.011),Cloth(.089,1.167,.011),
                    Cloth(.142,1.166,.011),Cloth(.142,1.127,.011));
                Patch(trim,Cloth(.089,1.125,.011),Cloth(.142,1.127,.011),Cloth(.116,1.108,.011));
                Patch(Gold,Cloth(.097,1.153,.014),Cloth(.115,1.145,.014),
                    Cloth(.134,1.153,.014),Cloth(.116,1.121,.014));
                for(int i=0;i<3;i++)
                {
                    double y=1.097-i*.096;
                    Patch(Fold,Cloth(-.007,y),Cloth(0,y+.007),Cloth(.007,y),Cloth(0,y-.007));
                }
                if(id==0 || id==2 || id==4 || id==9 || id==10)
                {
                    for(int k=0;k<2;k++)
                    {
                        double x=.084+k*.016;
                        Patch(k==0?Blue:id==9?Coral:Gold,Cloth(x,1.171,.010),Cloth(x,1.204,.010),
                            Cloth(x+.009,1.204,.010),Cloth(x+.009,1.171,.010));
                    }
                }
                else if(id==3 || id==7 || id==11)
                {
                    // Club pass for broadcast, photography and drama.
                    for(int s=-1;s<=1;s+=2)
                        Patch(Navy,Cloth(s*.010,1.065,.019),Cloth(s*.088,1.314,.019),
                            Cloth(s*.096,1.314,.019),Cloth(s*.017,1.065,.019));
                    mesh.Box(trim,originX,1.051+dy,originZ-.168,.114,.073,.010);
                    mesh.Box(White,originX,1.045+dy,originZ-.176,.100,.040,.005);
                    mesh.Box(id==3?Coral:id==7?Sea:Gold,originX-.029,1.045+dy,originZ-.180,.023,.024,.004);
                }
            }

            void Sleeve(int s)
            {
                Section Arm(double y,double rx,double rz,double x,double z=0) =>
                    new Section(y,rx,rz,z,s*x);
                Shape(Shirt,10,Arm(1.045,.066,.113,.254),Arm(1.152,.065,.115,.248),
                    Arm(1.235,.070,.123,.232),Arm(1.282,.058,.091,.218),Arm(1.304,.042,.064,.198));
                Shape(trim,10,Arm(1.013,.066,.116,.254),Arm(1.055,.067,.118,.254));
                Shape(White,10,Arm(1.023,.067,.117,.254),Arm(1.032,.068,.118,.254));
                Shape(skin,8,Arm(.805,.031,.041,.260,-.045),Arm(.848,.046,.051,.263,-.035),
                    Arm(.901,.037,.046,.262,-.023),Arm(.967,.050,.061,.258,-.005),
                    Arm(1.046,.052,.069,.254));
                Shape(skin,6,Arm(.827,.009,.018,.240,-.077),Arm(.861,.016,.017,.233,-.072),
                    Arm(.882,.010,.012,.240,-.045));
                if(sporty || (s==1 && id==4))
                {
                    Shape(id==5?Coral:Ink,8,Arm(.885,.043,.052,.262,-.026),
                        Arm(.919,.047,.055,.260,-.018));
                    if(id==4)mesh.Box(Gold,originX+.299,.902+dy,originZ-.051,.018,.028,.036);
                    else Shape(White,8,Arm(.894,.045,.055,.262,-.024),Arm(.901,.046,.056,.261,-.022));
                }
            }

            void TrouserAndShoe(int side)
            {
                double x=side*.105;
                Section Leg(double y,double rx,double rz,double z=0) =>
                    new Section(y,rx,rz,z,x);
                double hem=.201-dy;
                double knee=.453-dy*.5;
                Shape(Navy,10,Leg(hem,.070,.083),Leg(knee-.039,.080,.098,.002),
                    Leg(knee,.081,.107,-.009),Leg(knee+.051,.083,.102,-.002),
                    Leg(.715,.096,.114),Leg(.816,.103,.118));
                Shape(Fold,10,Leg(hem-.014,.073,.085),Leg(hem+.021,.073,.087));
                double seam=side*.070;
                var a=P(x+seam,hem+.020,-.021);
                var b=P(x+side*.082,knee,-.030);
                var c=P(x+side*.082,knee,.008);
                var d=P(x+seam,hem+.020,.012);
                if(side>0)mesh.Get(trim).Quad(a,b,c,d);
                else mesh.Get(trim).Quad(d,c,b,a);
                Shape(White,8,Leg(.115-dy,.057,.061),Leg(hem,.060,.072));
                Shape(trim,8,Leg(.163-dy,.059,.069),Leg(.174-dy,.060,.071));
                Shape(Ink,12,Leg(.035-dy,.085,.149,-.065),Leg(.053-dy,.095,.160,-.065));
                Shape(White,12,Leg(.052-dy,.095,.160,-.065),Leg(.077-dy,.095,.159,-.065),
                    Leg(.112-dy,.085,.145,-.065),Leg(.145-dy,.071,.102,-.027),
                    Leg(.156-dy,.064,.079,-.010));
                mesh.Box(trim,originX+x,.108,originZ+.072,.108,.046,.010);
                for(int j=0;j<2;j++)
                    mesh.Box(j==0?Cool:trim,originX+x,.141-j*.014,originZ-.133-j*.029,.099,.008,.016);
            }

            public void Draw()
            {
                TrouserAndShoe(-1);
                TrouserAndShoe(1);
                Shape(Navy,12,new Section(.715,.180,.105),new Section(.794,.202,.124));
                Uniform();
                Head();
            }
        }
    }
}
