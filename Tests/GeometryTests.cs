using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using HighSchoolSimulator.Core;

namespace HighSchoolSimulator.Tests
{
    public static class GeometryTests
    {
        static void Check(bool passes, string detail)
        {
            if (!passes) throw new InvalidOperationException(detail);
        }

        // Digests captured by running these methods against the original project.
        // BinaryWriter preserves every bit of the double-precision positions and
        // ordering, including repeated collision footprints (the upper bunk).
        static string Digest(Action<BinaryWriter> write)
        {
            using(var bytes = new MemoryStream())
            using(var hash = SHA256.Create())
            {
                using(var output = new BinaryWriter(bytes)) write(output);
                return BitConverter.ToString(hash.ComputeHash(bytes.ToArray())).Replace("-", "");
            }
        }

        static void Bounds(Campus scene, string label, string expected)
        {
            string actual = Digest(w => {
                w.Write(scene.Room);
                w.Write(scene.Solids.Count);
                foreach(var b in scene.Solids)
                {
                    w.Write(b.Left); w.Write(b.Right); w.Write(b.Top); w.Write(b.Bottom);
                }
                // Include the player radius and exterior limits at different scales.
                for(int i=-281;i<=281;i++)
                for(int j=-230;j<=230;j++)
                    w.Write(scene.CanStand(i*.1,j*.1));
            });
            Console.WriteLine("Geometry {0} solids={1} sha256={2}", label, scene.Solids.Count, actual);
            Check(actual==expected, "Collision changed: "+label);
        }

        public static void CollisionMatchesOriginal()
        {
            Bounds(new Campus(false,false), "campus", "24862DD00F135CCEA3D1FB91FF8F80940B30F38DC8B96007E2F5CAC0DDDEAAAD");
            Bounds(new Campus(true,false), "home", "D6F75DA5A6A73830DF3F4E3C89954D5FAC2F4123754B6CB9F616CF8F762DD7AE");
            Bounds(new Campus(true,true), "dorm", "88F992D9B4C965643779D977A0378C36CACB59E8FD4C1EA19B9BB6570A939EF3");
        }

        static void WritePlace(BinaryWriter w, Place p)
        {
            w.Write(p.Zone); w.Write(p.Label); w.Write(p.Action);
            w.Write(p.X); w.Write(p.Z); w.Write(p.Angle); w.Write(p.Student);
        }

        public static void SpawnsInteractionsAndTimetableMatchOriginal()
        {
            int count=0;
            string actual = Digest(w => {
                foreach(var p in World.Areas)
                {
                    WritePlace(w,p);
                    var save = new SaveSnapshot();
                    World.Place(save,p.Zone);
                    w.Write(save.CurrentZone); w.Write(save.X); w.Write(save.Z);
                    w.Write(save.Yaw); w.Write(save.Pitch);
                }
                foreach(var p in World.CampusSigns) WritePlace(w,p);
                foreach(var p in World.RoomSigns) WritePlace(w,p);
                var game = new SchoolLife(new Registration());
                // Roster.Location uses dates and whole hours. Cover the entire month,
                // including weekend rotations, lunch, offsite and after-class study.
                for(int hour=0;hour<30*24;hour++)
                {
                    game.S.CurrentTimeIso = game.Calendar.AcademicYearStart.AddHours(hour).ToString("O");
                    var signs = World.Signs(new SchoolLife(game.S));
                    w.Write(signs.Count);
                    foreach(var p in signs)
                    {
                        WritePlace(w,p);
                        if(p.Student>=0) count++;
                    }
                }
            });
            Console.WriteLine("Geometry spawns={0} signs={1} scheduled={2} sha256={3}",
                World.Areas.Length,World.RoomSigns.Length+World.CampusSigns.Length,count,actual);
            Check(actual=="2F0F28A92B1058323E4F2A350098370906F1E85AE72DACFF2E6F52DF1C81E6E7","Spawn, sign or student schedule changed");
        }
    }
}