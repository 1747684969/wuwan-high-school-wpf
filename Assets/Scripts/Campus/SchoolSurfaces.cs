using System;

namespace HighSchoolSimulator.Core
{
    // Shared with the two HLSL paths. Desk has its own mesh and UVs.
    public enum Finish { Paint, Paving, Plaster, Court, Wood, Desk, Leaf, Metal, Glass, Skin, Hair, Cloth }

    public static class SchoolSurfaces
    {
        public static Finish For(string pigment,bool student)
        {
            if(student)
            {
                switch(pigment)
                {
                    case "FFDAC1":case "EFB38A":case "F3A28A":case "D98671":return Finish.Skin;
                    case "303348":case "573D46":case "935F5D":case "5F6481":return Finish.Hair;
                    case "F3F9F8":case "BFD5E1":case "304569":case "536A89":return Finish.Cloth;
                    default:return Finish.Paint;
                }
            }
            switch(pigment)
            {
                case "E8E6D7":case "F4EAD2":case "E6D9BC":case "687583":return Finish.Paving;
                case "FFF3DB":case "F2DABA":case "F3DDBE":case "F4DFC2":case "DF8366":
                case "F2BD93":case "F2DDC4":case "FAEBD7":case "F2DAAB":case "FEF5DC":
                case "FDEED0":case "E8CA9F":case "F4D5AD":case "F7DDBB":return Finish.Plaster;
                case "CA7155":case "539F8F":case "D67953":return Finish.Court;
                case "DFA66E":case "DEA478":case "E4AD73":case "E9B984":case "DA9966":
                case "C18D63":case "D99054":case "92553E":case "78554C":case "F3BA73":return Finish.Wood;
                case "75B85A":case "AFD75E":case "348D68":case "255F57":case "B3CD85":return Finish.Leaf;
                case "618396":case "36536B":case "236966":case "418C85":return Finish.Metal;
                case "76ADBD":return Finish.Glass;
                default:return Finish.Paint;
            }
        }

        // A 64 m square covers the playable area. The soft floor mask is derived
        // from existing footprints and visible desks, never fed back to collision.
        public const int Edge=1024;
        public static byte[] ContactMap(Campus scene)
        {
            var mask=new byte[Edge*Edge];
            const double scale=Edge/64.0;
            void Patch(double x,double z,double w,double d,double fade,double weight)
            {
                int startX=Math.Max(0,(int)Math.Floor((x-w-fade+32)*scale));
                int endX=Math.Min(Edge,(int)Math.Ceiling((x+w+fade+32)*scale));
                int startZ=Math.Max(0,(int)Math.Floor((z-d-fade+32)*scale));
                int endZ=Math.Min(Edge,(int)Math.Ceiling((z+d+fade+32)*scale));
                for(int j=startZ;j<endZ;j++)
                {
                    double dz=Math.Max(0,Math.Abs((j+.5)/scale-32-z)-d);
                    for(int i=startX;i<endX;i++)
                    {
                        double dx=Math.Max(0,Math.Abs((i+.5)/scale-32-x)-w);
                        double t=Math.Max(0,1-(dx*dx+dz*dz)/(fade*fade));
                        int at=j*Edge+i;
                        mask[at]=Math.Max(mask[at],(byte)(255*weight*t*t));
                    }
                }
            }
            foreach(var b in scene.Solids)
            {
                double x=(b.Left+b.Right)*.5, z=(b.Bottom+b.Top)*.5;
                // The illustrated desk may be shifted forward relative to the seat.
                if(!scene.Room && Math.Abs(b.Right-b.Left-.89)<.001 &&
                   Math.Abs(b.Top-b.Bottom-.55)<.001 && Math.Abs(x)<8 && z>10 && z<20)continue;
                Patch(x,z,(b.Right-b.Left)*.45,(b.Top-b.Bottom)*.45,.58,.90);
            }
            foreach(var p in scene.DeskCenters)
                Patch(p.X,p.Z,.42,.28,.50,.84);
            if(scene.Room)
                for(int k=-1;k<=1;k+=2)
                {
                    Patch(k*5,0,.09,5,.70,.85);
                    Patch(0,k*5,5,.09,.70,.85);
                }
            return mask;
        }
    }
}
