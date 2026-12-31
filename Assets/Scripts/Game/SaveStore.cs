using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Collections.Generic;

namespace HighSchoolSimulator.Core
{
    public static class SaveStore
    {
        public const int Version = 2;
        // Version 1 did not yet contain any of the fields added to the partial class.
        // Read it independently so its missing fields are never treated as required.
        [DataContract]
        public sealed class Header
        {
            [DataMember] public int SchemaVersion;
        }
        [DataContract]
        public sealed class Legacy
        {
            [DataMember] public int SaveSeed;
            [DataMember] public string CurrentTimeIso, CurrentZone;
            [DataMember] public PlayerSnapshot Player;
            [DataMember] public List<RelationshipState> Relationships;
            [DataMember] public List<MemoryRecord> Memories;
            [DataMember] public List<string> Flags;
        }
        public static byte[] Encode<T>(T data)
        {
            using(var stream=new MemoryStream()) {
                new DataContractJsonSerializer(typeof(T)).WriteObject(stream,data);
                return stream.ToArray();
            }
        }
        public static T Decode<T>(byte[] bytes)
        {
            if (bytes==null || bytes.Length==0 || bytes.Length>4000000) throw new InvalidDataException("存档为空或过大");
            using(var stream=new MemoryStream(bytes))
                return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
        }
        public static bool InRange(double value,double low=0,double high=100) => value>=low && value<=high;
        public static SaveSnapshot Read(byte[] bytes)
        {
            var head=Decode<Header>(bytes);
            if(head==null || head.SchemaVersion<1 || head.SchemaVersion>Version) throw new InvalidDataException("无法识别存档版本");
            SaveSnapshot s;
            if(head.SchemaVersion==1)
            {
                var old=Decode<Legacy>(bytes);
                s=new SaveSnapshot { SchemaVersion=Version,SaveSeed=old.SaveSeed,CurrentTimeIso=old.CurrentTimeIso,Player=old.Player,
                    Profile=new Registration{Seed=old.SaveSeed}, Grade=73, Cash=145, Registered=true,
                    Memories=old.Memories??new List<MemoryRecord>(),Flags=old.Flags??new List<string>() };
                Roster.Enrol(s);
                if(old.Relationships!=null)
                foreach(var r in old.Relationships)
                {
                    int i=Array.FindIndex(Roster.People,p=>p.Id==r.NpcId);
                    if (i>=0) s.Relationships[i]=r;
                    else if (r.NpcId!=null) s.Relationships.Add(r);
                }
                World.Place(s,old.CurrentZone=="home"?"住宅":World.Has(old.CurrentZone)?old.CurrentZone:"校门");
                s.Notice="已导入旧版快照，缺失字段采用默认值。";
            }
            else s=Decode<SaveSnapshot>(bytes);
            var p1=s.Player;
            var r1=s.Profile;
            var e=s.Exam;
            if(p1==null || !InRange(p1.Energy)||!InRange(p1.Focus)||!InRange(p1.Stress)||!InRange(p1.SleepDebtHours,0,24)
              || r1==null || !InRange(r1.Income,0,2)||!InRange(r1.Warmth,0,2)||string.IsNullOrWhiteSpace(r1.Name)
              || s.Term==null||s.Class==null||s.Class.Count!=54||s.Class.Any(c=>c==null)
              || s.Relationships==null||s.Relationships.Count<54||s.Relationships.Any(r=>r==null)
              || s.Memories==null||s.Memories.Any(m=>m==null)||s.Flags==null||s.Diary==null||s.Cooldowns==null
              || s.Cooldowns.Any(c=>c==null) || s.Pending==null || !InRange(s.PendingActor,0,53)
              || !World.Has(s.CurrentZone)||!InRange(s.X,-120,120)||!InRange(s.Z,-120,120)||!InRange(s.Yaw,-360,360)||!InRange(s.Pitch,-85,85)
              || e==null||e.Draft==null||e.Draft.Length!=10||e.Card==null||e.Card.Length!=10
              || !InRange(e.Index,0,9)||!InRange(e.Minutes,0,45)||e.Draft.Concat(e.Card).Any(a=>a<0||a>4))
                throw new InvalidDataException("存档缺少有效的场景、角色或考试数据");
            var date=s.GetCurrentTime(); var day=(date.Date-s.Term.Calendar().AcademicYearStart).Days;
            if(day<0||day>=30||date.Ticks%TimeSpan.TicksPerMinute!=0) throw new InvalidDataException("日期不属于首月");
            if(head.SchemaVersion==1 && date.Hour>=22) s.Pending=day==29?"finish":"night";
            bool known=s.Pending=="" || s.Pending=="day" || s.Pending=="exam" || s.Pending=="result"
                       || s.Pending=="night" || s.Pending=="finish" || Enumerable.Range(0,Month.Chance.Length).Any(i=>s.Pending=="r"+i);
            if(!known || (s.Pending=="night"&&day==29) || (s.Pending=="finish"&&day!=29)
               || (s.Complete&&(day!=29||s.Pending!="")) || (!s.Complete&&s.Pending==""&&date.Hour>=22)
               || (s.Pending=="exam"&&(day!=26||e.Score>=0||e.Minutes==0)) || (s.Pending=="result"&&(day!=26||e.Score<0))
               || !InRange(s.Grade)||s.Cash<0||!InRange(r1.Grade)||!InRange(r1.Discipline)||!InRange(r1.Resilience)
               || !InRange(r1.Social)||!InRange(r1.Control)||string.IsNullOrEmpty(s.Weather)
               || r1.Name.Length>10||r1.Name.Any(char.IsControl)
               || Roster.People.Where((p,i)=>p.Id!=s.Relationships[i].NpcId).Any())
                throw new InvalidDataException("存档阶段或人物状态异常");
            return s;
        }
        public static void Write(string path,SaveSnapshot s)
        {
            byte[] data=Encode(s);
            Read(data);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {f.Write(data,0,data.Length);f.Flush(true);}
                if(!File.Exists(path)) File.Move(temp,path);
                else {
                    bool good=true;
                    try {Read(File.ReadAllBytes(path));} catch(Exception){good=false;}
                    File.Replace(temp,path,good?path+".bak":null);
                }
            } finally { if(File.Exists(temp)) File.Delete(temp); }
        }
        public static SaveSnapshot Load(string path,out bool recovered)
        {
            recovered=false;
            try {return Read(File.ReadAllBytes(path));}
            catch(Exception) when(File.Exists(path+".bak"))
            {
                recovered=true;
                return Read(File.ReadAllBytes(path+".bak"));
            }
        }
    }
}
