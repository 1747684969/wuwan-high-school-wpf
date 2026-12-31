using System;
using System.Linq;
using HighSchoolSimulator.Core;

namespace HighSchoolSimulator.Tests
{
    public static class SurfaceTests
    {
        public static void ModelFinishesMatchSharedPalette()
        {
            var actors=new Campus(false,false,true);
            for(int i=0;i<12;i++)actors.Student(new Place("教室",i,0,0,"","",i));
            var campus=new Campus(false,false);
            var room=new Campus(true,false);
            var scene=campus.Parts.Keys.Concat(room.Parts.Keys).Select(code=>SchoolSurfaces.For(code,false)).ToList();
            var pupils=actors.Parts.Keys.Select(code=>SchoolSurfaces.For(code,true)).ToList();
            foreach(Finish f in new[]{Finish.Paving,Finish.Plaster,Finish.Court,Finish.Wood,Finish.Glass,Finish.Leaf,Finish.Metal})
                if(!scene.Contains(f)) throw new InvalidOperationException("No "+f+" in scenery");
            foreach(Finish f in new[]{Finish.Skin,Finish.Cloth,Finish.Hair})
                if(!pupils.Contains(f) || scene.Contains(f)) throw new InvalidOperationException("Wrong grouping for "+f);
            if(SchoolSurfaces.For("DFA66E",false)!=Finish.Wood || SchoolSurfaces.For("FAEBD7",false)!=Finish.Plaster ||
               SchoolSurfaces.For("76ADBD",false)!=Finish.Glass || SchoolSurfaces.For("FFFFFF",true)!=Finish.Paint)
                throw new InvalidOperationException("Unexpected grouping");
            Console.WriteLine($"Surface groups: {scene.Distinct().Count()} scenery, {pupils.Distinct().Count()} actors, {campus.DeskCenters.Count} separate desks");
        }

        public static void ContactMapFollowsFurnitureWithoutModifyingCollision()
        {
            const int edge=SchoolSurfaces.Edge;
            foreach(var room in new[]{false,true})
            {
                var scene=new Campus(room,false);
                var before=scene.Solids.ToArray();
                var map=SchoolSurfaces.ContactMap(scene);
                int Coord(double x)=>(int)((x+32)*edge/64);
                int At(double x,double z)=>map[Coord(z)*edge+Coord(x)];
                if(map.Length!=edge*edge || !scene.Solids.SequenceEqual(before) ||
                   !map.SequenceEqual(SchoolSurfaces.ContactMap(scene)))
                    throw new InvalidOperationException("Unstable ambient mask");
                if(room)
                {
                    if(At(4.78,0)<125 || At(0,0)>0)throw new InvalidOperationException("Indoor floor occlusion");
                }
                else
                {
                    if(At(0,-6)!=0 || At(0,-1)<200 || At(0,-1.7)<=At(0,-1.94) ||
                       scene.DeskCenters.Any(p=>At(p.X,p.Z)<180))
                        throw new InvalidOperationException("Outdoor floor occlusion");
                }
            }
        }
    }
}
