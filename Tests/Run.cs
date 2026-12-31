using System;
using System.Reflection;
using System.Diagnostics;
using System.Linq;
namespace HighSchoolSimulator.Tests
{
    internal static class Run
    {
        public static int Main()
        {
            var watch = Stopwatch.StartNew();
            int total = 0, errors = 0;
            var suites = typeof(Run).Assembly.GetTypes().Where(t => t.Namespace == typeof(Run).Namespace && t.Name.EndsWith("Tests"));
            foreach (var suite in suites)
            foreach (var test in suite.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                total++;
                try { test.Invoke(null,null); Console.WriteLine("PASS " + test.Name); }
                catch (Exception e) { errors++; Console.WriteLine("FAIL " + test.Name + " " + e.GetBaseException()); }
            }
            Console.WriteLine("{0}/{1} passed in {2} ms",total-errors,total,watch.ElapsedMilliseconds);
            return errors == 0 ? 0 : 1;
        }
    }
}
