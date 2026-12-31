using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using HighSchoolSimulator.Core;
namespace HighSchoolSimulator.Tests
{
    public static class MonthTests
    {
        static void Check(bool condition,string label){ if(!condition)throw new InvalidOperationException(label); }
        static SchoolLife New(bool boarder=false,int seed=4401)=>new SchoolLife(new Registration{Boarder=boarder,Seed=seed});
        static void Same(SchoolLife a,SchoolLife b)
        {
            var x=SaveStore.Encode(a.S);var y=SaveStore.Encode(b.S);
            if(!x.SequenceEqual(y))
            {
                int i=0;while(i<x.Length&&i<y.Length&&x[i]==y[i])i++;
                throw new Exception($"diverged at {a.Now} byte {i} {Encoding.UTF8.GetString(x.Skip(Math.Max(0,i-25)).Take(80).ToArray())} / {Encoding.UTF8.GetString(y.Skip(Math.Max(0,i-25)).Take(80).ToArray())}");
            }
        }
        static void Step(SchoolLife g,int path,bool ff)
        {
            switch(g.S.Pending)
            {
                case "":g.Advance(1440,ff);break;
                case "exam":g.ExamAction("auto",path%2);break;
                case "result":g.S.Pending="";break;
                case "night":g.Rest(path%3==1);break;
                case "finish":g.Finish();break;
                default:g.Choose(path%2);break;
            }
        }
        static void End(SchoolLife g,int variant)
        {
            for(int i=0;i<200 && !g.S.Complete;i++)Step(g,variant,true);
            Check(g.Day==30 && g.S.Complete && g.S.DaysRested==29,"did not finish");
            Check(g.S.Flags.Where(x=>x.StartsWith("d")).Distinct().Count()==30,"lost story");
            Check(g.S.Exam.Score>=0 && g.S.RandomCount==15,"exam or encounters");
            Check(g.S.Flags.Contains(g.S.Profile.Boarder?"familyDorm":"familyHome"),"route");
            Check(g.Summary().Contains("十月"),"missing summary");
        }
        public static void DateAndCalendar()
        {
            var g=New();Check(g.Countdown=="高考  D-1010",g.Countdown);
            var cal=SaveStore.Decode<Term>(File.ReadAllBytes("Docs/default-school-calendar.json")).Calendar();
            Check(cal.DaysUntilGaokao(g.Now)==1010,"config");
            var future=new SchoolLife(new Registration(),new Term{academicYearStart="2028-09-01",firstGaokaoExam="2031-06-07",summerEnd="2031-08-31"});
            End(future,0);Check(future.Now.Year==2028,"hardcoded year");
        }
        public static void ClockRestoresMode()
        {
            var c=new GameClock(new DateTime(2027,9,1));c.SetMode(ClockMode.RealTime,2.5);
            var fast=new FastForwardService(c);
            try {fast.AdvanceUntil(c.Current.AddMinutes(20),_=>throw new InvalidOperationException());} catch(InvalidOperationException){}
            Check(c.Mode==ClockMode.RealTime&&c.MinutesPerRealSecond==2.5 && c.Current.Minute==1,"mode");
            bool invalid=false;
            try {fast.AdvanceUntil(c.Current.AddSeconds(10),_=>false);} catch(ArgumentException){invalid=true;}
            Check(invalid,"partial minute");
        }
        public static void ClassAndMonth()
        {
            var g=New();
            Check(Roster.People.Length==54 && g.S.Class.Count==54,"count");
            Check(Roster.People.Select(p=>p.DisplayName).Distinct().Count()==54,"names");
            Check(Roster.People.Count(p=>p.Tier==NpcTier.Core)==12&&Roster.People.Count(p=>p.Tier==NpcTier.Secondary)==24,"tiers");
            Check(Month.Days.Length==30&&Month.Days.Select(x=>x.Title).Distinct().Count()==30,"days");
            g.Skip();Check(g.Day==1&&g.Minute==460&&g.S.Pending=="day","check in");
            g.Choose(0);Check(g.S.CurrentZone=="教室"&&g.Dialogue(0).Contains("窗边"),"seat memory");
            g.Talk(1,2);Check(g.S.Relationships[1].Conflict>0&&g.Dialogue(1).Contains("争执"),"conflict");
            g.Skip();g.Rest(false);g.Talk(1,3);Check(g.S.Relationships[1].Conflict<=0,"repair");
        }
        public static void FullMonthReplayWithEveryCheckpointReloaded()
        {
            foreach(bool boarder in new[]{true,false})
            {
                var a=New(boarder);var b=New(boarder);
                for(int step=0;step<180 && !a.S.Complete;step++)
                {
                    Step(a,step,true);Step(b,step,false);Same(a,b);
                    b=new SchoolLife(SaveStore.Read(SaveStore.Encode(b.S)));Same(a,b);
                }
                Check(b.S.Complete,"stuck "+b.S.Pending);
            }
        }
        public static void TwoHundredMonthRuns()
        {
            for(int i=0;i<200;i++)
            {
                var g=new SchoolLife(new Registration{Seed=17899*i,Income=i%3,Warmth=(i+1)%3,Boarder=i%2==1,Grade=40+i%61,Social=i%101});
                End(g,i/2);Check(g.S.Cash>=0&&g.S.Player.SleepDebtHours<=24,"bounds");
                Check(g.S.Diary.Count<=180,"unbounded log");
            }
        }
        public static void RestAndDiscipline()
        {
            var a=New(); var b=New(true); End(a,0);End(b,1);
            Check(a.S.Player.SleepDebtHours==0&&b.S.Player.SleepDebtHours>0,"sleep outcome");
            Check(a.S.Demerits<b.S.Demerits && a.S.FamilyTrust>b.S.FamilyTrust,"consequences");
            var g=New();g.Skip();g.Choose(1);g.Travel("街区");g.S.Cash=0;
            Check(!g.Action("snack")&&!g.Action("sleep"),"guards");
            g.Advance(400);Check(g.S.Warnings==1,"skipped school");End(g,0);
        }
        public static void PaperSaveReturnAndMark()
        {
            var g=New();for(int i=0;i<160&&g.S.Pending!="exam";i++)Step(g,0,true);
            Check(g.Day==27&&g.S.Pending=="exam","test start");
            g.ExamAction("next");g.ExamAction("back");
            for(int i=0;i<10;i++)
            {
                g.ExamAction("write",Paper.Questions[i].Answer);
                g=new SchoolLife(SaveStore.Read(SaveStore.Encode(g.S)));
                Check(g.S.Exam.Draft[i]>0&&g.S.Exam.Card[i]==0,"draft and answer sheet");
                g.ExamAction("mark");
            }
            g.ExamAction("check");g.ExamAction("submit");Check(g.S.Exam.Score==100&&g.Minute==585,"full marks");
            End(g,0);
        }
        public static void ExamTimeoutAndConsequences()
        {
            var g=New();g.S.Pending="exam";g.ExamAction("look");
            Check(g.S.Exam.Caught,"watched");
            for(int i=0;i<25;i++)g.ExamAction("write",1);
            Check(g.S.Pending=="result"&&g.S.Exam.Missing==10&&g.S.Demerits>0,"time limit");
        }
        public static void MigrationBackupAndFutureVersions()
        {
            var old=SaveSnapshotFactory.Capture(33,new DateTime(2027,9,7,16,54,0),"home",new PlayerState());
            var s=SaveStore.Read(SaveStore.Encode(old));
            Check(s.CurrentZone=="住宅"&&s.SchemaVersion==2&&s.Class.Count==54&&s.SaveSeed==33,"v1");
            string dir=Path.Combine("Build","test-"+Guid.NewGuid().ToString("N"));
            string path=Path.Combine(dir,"trial.json");
            try {
                SaveStore.Write(path,s);s.Cash=60;SaveStore.Write(path,s);
                Check(SaveStore.Load(path,out var backup).Cash==60&&!backup,"current");
                File.WriteAllText(path,"{");Check(SaveStore.Load(path,out backup).Cash==145&&backup,"recovered");
                s.SchemaVersion=66;
                bool caught=false;try{SaveStore.Write(path,s);}catch(InvalidDataException){caught=true;}
                Check(caught,"unknown schema");
            }finally{if(File.Exists(path)) File.Delete(path);if(File.Exists(path+".bak")) File.Delete(path+".bak");if(Directory.Exists(dir)) Directory.Delete(dir);}
        }
        public static void MapFloodFillAllSpawnsAndInteractions()
        {
            foreach(var kind in new[]{0,1,2})
            {
                var geo=new Campus(kind>0,kind==2);
                var positions=World.Areas.Where(a=>(a.Zone=="住宅")==geo.Room).ToArray();
                var signs=geo.Room?World.RoomSigns:World.CampusSigns;
                var open=new Queue<(int x,int z)>();var seen=new HashSet<(int,int)>();
                open.Enqueue(((int)positions[0].X*2,(int)positions[0].Z*2));
                while(open.Count>0)
                {
                    var u=open.Dequeue(); if(seen.Contains(u)||!geo.CanStand(u.x*.5,u.z*.5))continue;
                    seen.Add(u);open.Enqueue((u.x+1,u.z));open.Enqueue((u.x-1,u.z));open.Enqueue((u.x,u.z+1));open.Enqueue((u.x,u.z-1));
                }
                foreach(var a in positions)Check(seen.Contains(((int)a.X*2,(int)a.Z*2)),"unreachable "+a.Zone);
                foreach(var t in signs)Check(seen.Any(u=>Math.Abs(u.Item1*.5-t.X)<1.8&&Math.Abs(u.Item2*.5-t.Z)<1.8),"unreachable "+t.Label);
                foreach(var batch in geo.Parts.Values)Check(batch.Indices.All(j=>j>=0&&j<batch.Vertices.Count),"mesh indices");
            }
        }
    }
}
