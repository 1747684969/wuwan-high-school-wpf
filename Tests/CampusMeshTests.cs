using System;
using System.Linq;
using HighSchoolSimulator.Core;

namespace HighSchoolSimulator.Tests
{
    public static class CampusMeshTests
    {
        static void Check(bool success,string why)
        {
            if(!success) throw new InvalidOperationException(why);
        }

        static int Validate(Campus scene,string label)
        {
            int triangles=0,vertices=0;
            foreach(var item in scene.Parts)
            {
                var points=item.Value.Vertices;
                var indices=item.Value.Indices;
                Check(item.Key.Length==6 && item.Key.All(Uri.IsHexDigit),"Palette: "+item.Key);
                Check(points.Count>0 && indices.Count>0 && indices.Count%3==0,"Empty mesh or incomplete triangle");
                vertices+=points.Count;
                triangles+=indices.Count/3;
                foreach(var v in points)
                    Check(Math.Abs(v.X)<100 && Math.Abs(v.Z)<100 && Math.Abs(v.Y)<40,"Invalid world position");
                for(int k=0;k<indices.Count;k+=3)
                {
                    // Accessing all three vertices also verifies every index.
                    V3 a=points[indices[k]], b=points[indices[k+1]], c=points[indices[k+2]];
                    double x=(b.Y-a.Y)*(c.Z-a.Z)-(b.Z-a.Z)*(c.Y-a.Y);
                    double y=(b.Z-a.Z)*(c.X-a.X)-(b.X-a.X)*(c.Z-a.Z);
                    double z=(b.X-a.X)*(c.Y-a.Y)-(b.Y-a.Y)*(c.X-a.X);
                    if(x*x+y*y+z*z<1e-17)
                        throw new InvalidOperationException($"Degenerate triangle in {label}: {item.Key} at {k/3}");
                }
            }
            Console.WriteLine("Mesh {0}: batches={1} vertices={2} triangles={3}",
                label,scene.Parts.Count,vertices,triangles);
            Check(triangles>0,"No geometry");
            return triangles;
        }

        public static void CampusAndDesktopMeshIntegrity()
        {
            bool initial=Campus.UseExternalDesks;
            try
            {
                Campus.UseExternalDesks=false;
                var builtIn=new Campus(false,false);
                int fullCount=Validate(builtIn,"campus");
                Validate(new Campus(true,false),"home");
                Validate(new Campus(true,true),"dorm");
                Campus.UseExternalDesks=true;
                var imported=new Campus(false,false);
                int importedCount=Validate(imported,"campus without external model");
                Check(fullCount>importedCount,"Double-drawn desks");
                Check(builtIn.Solids.SequenceEqual(imported.Solids),"The desk renderer must not change collisions");
                Check(builtIn.DeskCenters.Count==30 && builtIn.DeskCenters.Distinct().Count()==30 &&
                    builtIn.DeskCenters.SequenceEqual(imported.DeskCenters),"Desk placements differ");
                foreach(var seat in World.Signs(new SchoolLife(new Registration())).Where(p=>p.Student>=0))
                    Check(!imported.DeskCenters.Any(d=>Math.Abs(d.X-seat.X)<.91 && Math.Abs(d.Z-seat.Z)<.54),
                        "Desk overlaps student torso");
            }
            finally { Campus.UseExternalDesks=initial; }
        }

        // Orthographic ray from the south. Reject back faces and then keep the
        // nearest projected triangle, so a hidden eye fails even when it exists.
        static string Visible(Campus scene,double x,double y)
        {
            string color="";
            double nearest=double.PositiveInfinity;
            foreach(var item in scene.Parts)
            {
                var p=item.Value.Vertices; var indices=item.Value.Indices;
                for(int k=0;k<indices.Count;k+=3)
                {
                    V3 a=p[indices[k]], b=p[indices[k+1]], c=p[indices[k+2]];
                    double u=b.X-a.X, v=b.Y-a.Y, m=c.X-a.X, n=c.Y-a.Y;
                    double det=u*n-v*m;
                    if(det>=0) continue;
                    double s=((x-a.X)*n-(y-a.Y)*m)/det;
                    double t=((y-a.Y)*u-(x-a.X)*v)/det;
                    if(s<0||t<0||s+t>1) continue;
                    double z=a.Z+s*(b.Z-a.Z)+t*(c.Z-a.Z);
                    if(z<nearest) {nearest=z;color=item.Key;}
                }
            }
            return color;
        }

        public static void AllStudentFacesAndPoses()
        {
            foreach(bool seated in new[]{false,true})
            {
                var group=new Campus(false,false,true);
                for(int i=0;i<12;i++)
                {
                    var at=new Place(seated?"教室":"操场",i*1.7,12.9,0,"","talk",i);
                    var one=new Campus(false,false,true);
                    group.Student(at); one.Student(at);
                    double dy=seated?-.26:0;
                    foreach(int side in new[]{-1,1})
                    {
                        string color=Visible(one,at.X+side*.079,1.510+dy);
                        Check(color=="25314B",$"Student {i} cannot see eye {side} in {at.Zone}: {color}");
                    }
                    Check(Visible(one,at.X+.014,1.410+dy)=="B3545A","Mouth obscured");
                    var points=one.Parts.Values.SelectMany(p=>p.Vertices);
                    Check(Math.Abs(points.Min(v=>v.Y)-.035)<1e-5,"Floating shoes");
                    Check(Math.Abs(points.Max(v=>v.Y)-1.7645-dy)<1e-5,"Head offset");
                }
                Validate(group,seated?"12 seated":"12 standing");
                Check(group.Solids.Count==0,"Actor collision added");
            }
        }
    }
}