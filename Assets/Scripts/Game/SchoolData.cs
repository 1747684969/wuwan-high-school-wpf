using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HighSchoolSimulator.Core
{
    [Serializable]
    public sealed class Registration
    {
        public string Name = "叶知夏", Gender = "女", Style = "松青", Family = "双亲", Temper = "慢热";
        public bool Boarder;
        public int Income = 1, Warmth = 1, Grade = 73, Discipline = 65, Social = 62, Control = 65, Resilience = 64;
        public int Seed = 90721;
        public string Home => Boarder ? "宿舍" : "家";
        public int Allowance => new[] {85, 145, 230}[Income];
        public int Tension => (2 - Warmth) * 14 + (Income == 0 ? 10 : 0) + (Family == "隔代" ? 3 : 0);
    }

    [Serializable]
    public sealed class Term
    {
        public string academicYearStart = "2027-09-01", firstGaokaoExam = "2030-06-07", summerEnd = "2030-08-31";
        private static DateTime Date(string value) =>
            DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).Date;
        public AcademicCalendar Calendar() => new AcademicCalendar(Date(academicYearStart), Date(firstGaokaoExam), Date(summerEnd));
    }

    [Serializable]
    public sealed class Classmate
    {
        public int Score, LastSpoke, Participation, Seat;
        public string Routine;
    }

    [Serializable]
    public sealed class Cooldown
    {
        public string Key;
        public int Day;
    }

    public sealed partial class SaveSnapshot
    {
        public Registration Profile = new Registration();
        public Term Term = new Term();
        public double X, Z, Yaw, Pitch;
        public int Cash, Grade, Demerits, Warnings, DaysRested, Homework, Meals, Outings, RandomCount, Classes;
        public int LateNights, Pages, LastStudy, LastMeal, LastExercise, LastDrink, LastNap, LastHomework, LastVisit;
        public int Seat = 17, PendingActor, FamilyTrust = 50, Mastery = 40, Technique = 40, Nerve = 40;
        public string Pending = "", Club = "未报名", Weather = "晴", Notice = "", LastLesson = "", Coach = "尚未测评";
        public bool Complete, Registered, HasNotebook;
        public List<Classmate> Class = new List<Classmate>();
        public List<Cooldown> Cooldowns = new List<Cooldown>();
        public List<string> Diary = new List<string>();
        public Paper Exam = new Paper();
    }

    public static class Roster
    {
        // First twelve students have individual dialogue, goals and family contexts.
        private const string Names = "林沐晴 周远航 陈嘉禾 许澄 陆予安 唐一川 谢小满 彭可 何向南 邓思齐 张嘉树 麦子青 叶航 宋怡宁 柳欣 孙文心 方亦文 郑涛 吴双 梁舒心 黄正凯 林小榆 段晓丹 姜琪 曹千帆 崔月明 潘笑 李诺 袁嘉 杨之凡 苏樱 罗鑫 陈之远 钟小荷 丘东辉 尹骁 翟思文 梁浩然 覃皓 余小语 徐立新 江汐 陈铭 钟佩珊 陆子桐 熊晗 韦扬 彭辰 赵一凡 莫敏 朱益 孙静 裴时雨 许一帆";
        public static readonly string[] Lines = {
            "你看，窗边能看见凤凰木。我把今天的板书抄了两份，你要一份吗？",
            "我爸排晚班，我总赶最后一班车。放学去跑一圈再走？",
            "这道不等式我有两种做法。要不要各写一种，看看哪种条件更少？",
            "我想录下雨打在连廊顶上的声音，放进广播站的片头。",
            "周末我得带弟弟。小组作业能不能今天先分好工？",
            "下周的三对三还缺一个替补。你愿意来试试吗？",
            "奶奶一早蒸了萝卜糕。放学一起去食堂热一下？",
            "搬来深圳以前，我都没见过这么密的楼。你熟悉这附近吗？",
            "潮水退了，泥滩会留下好多小洞。这周的自然笔记我想写这个。",
            "我从初中就用颜色标错题。蓝色给概念，橘色给计算。",
            "社团要做一个纸桥。最少的纸，最大的承重，你有思路吗？",
            "阿妈讲，落雨记得带遮。门边那把折伞你先拿去。"
        };
        public static readonly NpcProfile[] People = Make();
        private static NpcProfile[] Make()
        {
            string[] goals = "办班刊 进田径队 数学竞赛 广播站 做班长 篮球校队 烘焙社 摄影 自然观察 年级前十 工程社 粤语剧".Split(' ');
            string[] homes = "双职工 夜班家庭 教师家庭 随迁家庭 二孩家庭 寄宿 隔代照顾 新迁入 双职工 单亲家庭 二孩家庭 本地家庭".Split(' ');
            var names = Names.Split(' ');
            return names.Select((name,i)=>new NpcProfile("s"+(i+1).ToString("D2"), name,
                i < 12 ? NpcTier.Core : i < 36 ? NpcTier.Secondary : NpcTier.Background) {
                    Goal = i < 12 ? goals[i] : "适应新学期", FamilyType = i < 12 ? homes[i] : "普通家庭",
                    BaselineScore = 58 + (i * 23 + 14) % 39,
                    ScheduleTemplateId = i == 1 || i == 5 ? "球场" : i % 3 == 0 ? "社团" : "自习"
                }).ToArray();
        }
        public static void Enrol(SaveSnapshot s)
        {
            s.Class = new List<Classmate>();
            foreach (var p in People)
            {
                s.Class.Add(new Classmate {Score=p.BaselineScore, Seat=s.Class.Count + 1, Routine=p.ScheduleTemplateId});
                if (!s.Relationships.Any(r=>r.NpcId==p.Id)) s.Relationships.Add(new RelationshipState(p.Id));
            }
        }
        public static string Location(int i, DateTime now)
        {
            int hour=now.Hour;
            if (hour < 7 || hour >= 19) return "离校";
            if (IsWeekend(now)) return (hour < 16 && (i+now.Day)%3 == 0) ? "街区" : "离校";
            if (hour == 12) return "食堂";
            if (hour == 13 || hour >= 17) return People[i].ScheduleTemplateId == "自习" ? "教室" : "操场";
            return "教室";
        }
        public static bool IsWeekend(DateTime date) => date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday;
        public static void Update(SaveSnapshot s,int day, DateTime date)
        {
            for (int i=0; i<People.Length; i++)
            {
                var peer=s.Class[i];
                if (i>=36 && day%7!=0) continue;
                var rng=new DeterministicRandom(DeterministicRandom.ForDay(s.SaveSeed,date,People[i].Id));
                peer.Score = Math.Max(30,Math.Min(100,peer.Score + rng.NextInt(-2,3) + (peer.LastSpoke==day && s.Relationships[i].Trust>0 ? 1 : 0)));
                if (rng.NextInt(0,4)==0 || peer.LastSpoke==day) peer.Participation++;
            }
        }
    }
}
