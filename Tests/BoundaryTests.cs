using System;
using System.Linq;
using System.Text;
using System.IO;
using HighSchoolSimulator.Core;

namespace HighSchoolSimulator.Tests
{
    public static class BoundaryTests
    {
        static void Assert(bool ok,string label){if(!ok)throw new InvalidOperationException(label);}
        static void Reject(SaveSnapshot s)
        {
            bool failed=false;
            try{SaveStore.Read(SaveStore.Encode(s));}catch(InvalidDataException){failed=true;}
            Assert(failed,"malformed state accepted");
        }
        public static void ActualVersionOneFieldSet()
        {
            string data=@"{""SchemaVersion"":1,""SaveSeed"":12,""CurrentTimeIso"":""2027-09-12T22:30:00.0000000"",""CurrentZone"":""home"",
              ""Player"":{""Energy"":62,""Focus"":43,""Stress"":15,""SleepDebtHours"":2},
              ""Relationships"":[{""NpcId"":""s02"",""Trust"":9,""Familiarity"":3,""Conflict"":1,""Affection"":1,""Respect"":8}],
              ""Flags"":[""family""],""Memories"":[]}";
            var s=SaveStore.Read(Encoding.UTF8.GetBytes(data));
            Assert(s.CurrentZone=="住宅"&&s.Pending=="night"&&s.SaveSeed==12&&s.Player.Energy==62&&s.Relationships[1].Trust==9,"v1 fields");
            var g=new SchoolLife(s);g.Rest(true);Assert(g.Day==13&&g.Minute==390,"v1 bedtime");
        }
        public static void InvalidPendingAndBoundsAreRejected()
        {
            var s=new SchoolLife(new Registration()).S;
            s.Pending="r19";Reject(s);s.Pending="odd";Reject(s);s.Pending="finish";Reject(s);
            s.Pending="";s.Yaw=double.NaN;Reject(s);s.Yaw=0;s.Profile.Income=-1;Reject(s);
            s.Profile.Income=0;s.Exam.Card[0]=8;Reject(s);s.Exam.Card[0]=0;s.Relationships.Reverse();Reject(s);
        }
        public static void CrossingTimeAndPausing()
        {
            var g=new SchoolLife(new Registration());g.Advance(24);g.Action("study");
            Assert(g.S.Pending=="day"&&g.Minute==460,"crossed event");
            var frozen=SaveStore.Encode(g.S);g.Skip();g.Advance(10,false);
            Assert(frozen.SequenceEqual(SaveStore.Encode(g.S)),"decision mutated");
            g.Choose(0);g.Advance(860);Assert(g.S.Pending=="night","bedtime");g.Rest(false);
            Assert(g.Day==2&&g.Minute==390,"wake time");
        }
        public static void ApproachDeskAndWalkIntoClass()
        {
            var g=new SchoolLife(new Registration());var campus=new Campus(false,false);
            for(int i=0;i<200;i++)World.Move(g.S,campus,0,1,.016,true);
            Assert(g.S.Z< -1.7&&g.S.Z> -2.1&&World.Nearby(g.S,World.Signs(g)).Action=="report","collision");
            g.Action("report");g.Choose(0);
            for(int i=0;i<300;i++)World.Move(g.S,campus,0,1,.016,true);
            Assert(g.S.Z>19&&g.S.Z<20&&World.Nearby(g.S,World.Signs(g)).Action=="study","classroom");
            g.Travel("街区");g.Action("snack");int balance=g.S.Cash;
            Assert(!g.Action("snack")&&g.S.Cash==balance,"daily duplicate");
            g.Travel("住宅");g.S.Yaw=39;g.S.Pitch=12;g.S.X=.42;
            var next=SaveStore.Read(SaveStore.Encode(g.S));
            Assert(next.X==.42&&next.Pitch==12&&next.Yaw==39&&next.Cash==balance&&next.CurrentZone=="住宅","position");
        }
        public static void EventCooldownAndLongTermMemory()
        {
            var g=new SchoolLife(new Registration());
            g.Skip();g.Choose(0);g.Talk(2,0);
            var prior=new int[8];int count=0;
            for(int i=0;i<190&&!g.S.Complete;i++)
            {
                if(!g.Blocked){g.Skip();continue;}
                if(g.S.Pending.StartsWith("r")&&g.S.Pending!="result")
                {
                    int k=int.Parse(g.S.Pending.Substring(1));
                    Assert(prior[k]==0||g.Day-prior[k]>=4,"cooldown");prior[k]=g.Day;count++;g.Choose(0);
                }
                else if(g.S.Pending=="night")g.Rest(false);
                else if(g.S.Pending=="exam")g.ExamAction("auto");
                else if(g.S.Pending=="finish")g.Finish();
                else if(g.S.Pending=="result")g.S.Pending="";
                else {
                    if(g.Day==7)Assert(g.StoryText().Contains("还记得"),"memory");
                    g.Choose(0);
                }
            }
            Assert(count==15&&g.S.Complete,"calendar");
        }
        public static void MorningSleepDoesNotSkipStory()
        {
            var g=new SchoolLife(new Registration());
            g.Skip();g.Choose(0);g.Advance(799);g.Travel("住宅");Assert(g.Minute==1259,"20:59");
            Assert(!g.Action("sleep"),"early sleep");
            g.Advance(1260-g.Minute);Assert(g.Action("sleep")&&g.Day==2&&g.Minute==390,"voluntary sleep");
            g.Skip();Assert(g.S.Pending=="day"&&g.Day==2,"new day interrupted");
        }
    }
}
