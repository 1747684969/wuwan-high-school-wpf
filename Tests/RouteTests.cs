using System;
using System.IO;
using HighSchoolSimulator.Core;

namespace HighSchoolSimulator.Tests
{
    public static class RouteTests
    {
        public static void DayStudentMenuAndExamReload() => Verify(false);
        public static void BoarderMenuAndExamReload() => Verify(true);

        static void Verify(bool boarder)
        {
            var term = SaveStore.Decode<Term>(File.ReadAllBytes("Docs/default-school-calendar.json"));
            string root = Path.Combine("Build", "route-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            string sentinel = Path.Combine(root, "morning.json");
            try
            {
                File.WriteAllText(sentinel, "untouched");
                RouteVerification.Run(root, term, boarder);
                if (File.ReadAllText(sentinel) != "untouched" || Directory.GetFileSystemEntries(root).Length != 1)
                    throw new InvalidOperationException("Route verification leaked files or changed the parent slot.");
            }
            finally
            {
                File.Delete(sentinel);
                Directory.Delete(root);
            }
        }
    }
}
