using System;
using System.Globalization;
using System.Linq;

namespace HighSchoolSimulator.Core
{
    /// <summary>One clock and one set of checkpoints for both forms of time advance.</summary>
    public sealed partial class SchoolLife
    {
        public SaveSnapshot S { get; }
        public AcademicCalendar Calendar { get; }
        public GameClock Clock { get; }
        private readonly FastForwardService fast;
        public DateTime Now => Clock.Current;
        public int Day => (Now.Date-Calendar.AcademicYearStart).Days+1;
        public int Minute => Now.Hour*60+Now.Minute;
        public bool Blocked => S.Complete || S.Pending!="";
        public bool Weekend => Roster.IsWeekend(Now);
        public string Countdown => Calendar.IsBeforeGaokao(Now) ? "高考  D-"+Calendar.DaysUntilGaokao(Now) : $"暑假第 {Calendar.SummerDay(Now)} 天";
        public int StoryTime => Day==1 ? 460 : Day==16 ? 1260 : Day==30 ? 1050 : Day==27 ? 540 : Weekend ? 600 : 490;
        public Story Plot => S.Pending=="day" ? Month.Days[Day-1] : S.Pending.StartsWith("r") ? Month.Chance[int.Parse(S.Pending.Substring(1))] : null;
        public string Goal
        {
            get {
                if(!S.Registered) return "向前走到迎新台按 E 报到，或按 F 跳至报到";
                if(S.Complete) return "九月结束 · 查看月报";
                if(!S.Flags.Contains("d"+Day)) return $"{StoryTime/60:D2}:{StoryTime%60:D2}  {Month.Days[Day-1].Title}";
                if(Minute<720 && !Weekend) return "去教室听课，或在班级通讯录找同学";
                if(Minute<840) return "食堂午餐 · 操场散步 · 街区探索";
                if(Minute<1060) return "完成作业或参加社团活动";
                if(Minute<1260) return "放学了，看看海桐街或回"+S.Profile.Home;
                return "回"+S.Profile.Home+"休息，按 T 安排作息";
            }
        }
        public SchoolLife(Registration profile,Term term=null) : this(Create(profile,term??new Term()))
        {
            Morning();
            Log("校门开了。去迎新台找梁老师，领取课表。");
        }
        public SchoolLife(SaveSnapshot state)
        {
            S=state;
            Calendar=S.Term.Calendar();
            Clock=new GameClock(state.GetCurrentTime());
            fast=new FastForwardService(Clock);
            Clock.Advanced+=Tick;
        }
        static SaveSnapshot Create(Registration p, Term term)
        {
            var s=SaveSnapshotFactory.Capture(p.Seed,term.Calendar().AcademicYearStart.AddHours(7).AddMinutes(10),"校门",new PlayerState());
            s.SchemaVersion=SaveStore.Version; s.Profile=p;s.Term=term;s.Cash=p.Allowance;
            s.Grade=p.Grade; s.Mastery=p.Grade; s.FamilyTrust=46+(p.Warmth-1)*14;
            Roster.Enrol(s); World.Place(s,"校门");
            return s;
        }
        public DeterministicRandom Rand(string id) => new DeterministicRandom(DeterministicRandom.ForDay(S.SaveSeed,Now,id));
        public void Log(string line)
        {
            S.Notice=line;
            S.Diary.Add(Now.ToString("MM.dd HH:mm",CultureInfo.InvariantCulture)+"  "+line);
            if(S.Diary.Count>180) S.Diary.RemoveAt(0);
        }
        static int Limit(int n) => Math.Min(100,Math.Max(0,n));
        static double Limit(double n) => Math.Round(Math.Min(100,Math.Max(0,n)),3);
        void Change(int energy,int focus,int stress,int grade=0)
        {
            var p=S.Player;
            p.Energy=Limit(p.Energy+energy);
            p.Focus=Limit(p.Focus+focus);
            p.Stress=Limit(p.Stress+stress*(stress>0 ? 1.3-S.Profile.Resilience/160d : 1));
            S.Grade=Limit(S.Grade+grade);
        }
        void Morning()
        {
            S.Weather=new[]{"晴","晴间多云","阵雨","多云","晴","雷雨"}[Rand("sky").NextInt(0,6)];
            if (Day>1 && (Day-1)%7==0) {S.Cash+=S.Profile.Allowance;Log($"本周生活费到账 {S.Profile.Allowance} 元。");}
        }
        public void Advance(int minutes,bool quick=true)
        {
            if (minutes<0) throw new ArgumentOutOfRangeException(nameof(minutes));
            if(Blocked || minutes==0) return;
            var target=Now.AddMinutes(Math.Min(1440,minutes));
            if(quick) fast.AdvanceUntil(target,_=>Blocked);
            else while(!Blocked&&Now<target) Clock.AdvanceMinutes(1);
            Sync();
        }
        public void Sync() {S.CurrentTimeIso=Now.ToString("O",CultureInfo.InvariantCulture);}
        void Tick(DateTime time)
        {
            int m=Minute;
            if (m==0) {Morning();return;}
            if (m==StoryTime && !S.Flags.Contains("d"+Day))
            {
                if(Day==27)
                {
                    S.Pending="exam"; S.Exam.Started=true;World.Place(S,"教室");Log("诊断考开场，剩余 45 分钟。");
                }
                else {S.Pending="day";S.PendingActor=Month.Days[Day-1].Actor;}
                return;
            }
            if (m==450 && !Weekend && Day>1)
            {
                bool commute=S.CurrentZone=="住宅"||S.CurrentZone=="街区";
                if(commute) {Change(-3,0,S.Weather.Contains("雨")?3:1);S.Outings++;}
                World.Place(S,"教室");
                Log((commute?"乘公交到校":"走进教室")+"，早读开始了。");
            }
            if (m==720 || m==1060)
            {
                if(!Weekend)
                {
                    bool absent=S.CurrentZone=="街区"||S.CurrentZone=="住宅";
                    if(absent)
                    {
                        S.Warnings++;Change(-2,-3,5,-1); Log("缺课记录 +1，老师发来补课提醒。");
                        if (S.Warnings%3==0) S.Demerits++;
                    }
                    else
                    {
                        S.Classes++;
                        var player=new PlayerState(S.Player);
                        player.ApplySchoolDay(m==720?3.5:3, Math.Min(80,S.Relationships.Take(12).Sum(r=>Math.Max(0,r.Trust))/4));
                        S.Player=player.Snapshot();
                        if(S.Player.Focus<25 && Rand("tired"+m).NextInt(0,3)==0) Change(0,0,1,-1);
                    }
                }
                if(m==720 && Day%2==0)
                {
                    int i=Month.Pick(S,Day,Now);
                    if(i>=0)
                    {
                        S.Pending="r"+i; S.PendingActor=Month.Chance[i].Actor;
                        S.Cooldowns.RemoveAll(c=>c.Key==S.Pending);S.Cooldowns.Add(new Cooldown{Key=S.Pending,Day=Day});S.RandomCount++;
                    }
                }
            }
            if(m==840 && S.LastMeal!=Day)
            {
                int price=Math.Min(S.Cash,5);
                S.Cash-=price; S.Meals++; S.LastMeal=Day; Change(5,2,-2);
                Log(price==5?"简餐已结算，花了 5 元。":"今天领取了爱心餐券。");
            }
            if(m==1110)
            {
                if(S.CurrentZone!="街区") World.Place(S,"住宅");
                if(Weekend || S.LastHomework==Day) Change(1,1,-1);
                else if(Rand("study").NextInt(0,100)<S.Profile.Control)
                {S.Homework++;S.LastHomework=Day;Change(-4,0,1);Log("晚自习按计划交了作业。");}
                else {Change(-2,-2,3);Log("作业还差一页，今晚可以补交。");}
            }
            if(m==1320) S.Pending=Day==30?"finish":"night";
            if(m==1439 && Day<30) Sleep(false);
        }
        public void Rest(bool late)
        {
            if(S.Pending!="night" && (Blocked || Minute<1260 || S.CurrentZone!="住宅" || Day==30)) return;
            if(S.Pending=="night") S.Pending="";
            if(late && Minute<=1349) {S.LateNights++;Change(-6,-1,4,S.Player.Focus>55?1:0);Clock.AdvanceMinutes(90);}
            Sleep(true);
        }
        void Sleep(bool log)
        {
            int day=Day;
            if(day>=30) return;
            var next=Now.Date.AddDays(1).AddMinutes(390);
            var p=new PlayerState(S.Player);
            p.ApplySleep((next-Now).TotalHours,S.Profile.Boarder?0.96:1,Math.Max(0,S.Profile.Tension-S.FamilyTrust/6.0));
            S.Player=p.Snapshot(); S.DaysRested++;
            Roster.Update(S,day,Now);
            World.Place(S,"住宅");
            // No event can occur between lights-out and 06:30. Resolve midnight once.
            Clock.SetMode(ClockMode.Sleep,120);
            try {Clock.AdvanceTo(next);} finally {Clock.SetMode(ClockMode.RealTime,1);}
            Morning();Sync();
            if(log) Log($"醒来时是{S.Weather}，睡眠债 {S.Player.SleepDebtHours:F1} 小时。");
        }
        public void Finish()
        {
            if(S.Pending!="finish") return;
            Roster.Update(S,Day,Now);S.Complete=true;S.Pending="";Log("第一月结束，九月记录已整理。");
        }
        public void Skip()
        {
            if(!Blocked) Advance(1440);
        }
        public string StoryText()
        {
            var a=Plot;
            string body=a.Body;
            if(a.Kind=="family") body=S.Profile.Boarder?
                "宿舍将要熄灯，室友还在开外放。明早六点半就得起，你们得商量好晚上的规矩。":
                (S.Profile.Family=="隔代"?"家里老人":"家里人")+"敲了敲门。"+(S.Profile.Warmth==0?"“又没做完？该收手机了。”":"“灯一直亮着，你最近是不是有点累？”");
            if(Day==28&&S.Pending=="day") body+="\n"+S.Exam.Report;
            if(a.Kind=="call"&&S.Profile.Income==0) body+=" 家里这周需要节省开支。";
            if(a.Kind=="clubday") body+=" 你登记的项目是"+S.Club+"。";
            if(a.Kind=="rule"&&S.Profile.Discipline>=75) body+=" 你记得班规，转发也要承担后果。";
            var old=S.Memories.LastOrDefault(m=>m.ActorId==Roster.People[a.Actor].Id);
            if(old!=null && a.Kind!="call"&&a.Kind!="family") body+="\n"+Roster.People[a.Actor].DisplayName+"还记得上次的事，“"+old.Summary+"”。";
            return body;
        }
        void Bond(int i,int trust,int respect,int conflict,string tag,string text)
        {
            var r=S.Relationships[i];
            r.ApplyDelta(S.Profile.Temper=="外向"?6:S.Profile.Temper=="谨慎"?3:4,trust,trust>0?2:trust,respect,conflict);
            S.Class[i].LastSpoke=Day;
            S.Memories.Add(new MemoryRecord("m"+S.Memories.Count,Now,r.NpcId,tag,trust,50,text));
        }
        public void Choose(int choice)
        {
            if(Plot==null||choice<0||choice>2) return;
            var a=Plot;
            bool first=choice==0;
            string line=first?a.A:a.B;
            if(S.Pending=="day") S.Flags.Add("d"+Day);
            S.Pending="";
            if(a.Kind=="club"&&choice==2){line="暂缓报名";S.Club=line;Change(2,1,-2);}
            else switch(a.Kind)
            {
                case "seat":
                    S.Registered=true;S.Seat=first?17:3;World.Place(S,"教室");
                    if(first) Bond(0,6,1,0,"meet",line); else Change(0,6,0,1);
                    line+="。按 T 查看课表，Tab 打开地图。";break;
                case "learn": case "rival":
                    Bond(a.Actor,first?4:0,first?2:6,first?-1:1,first?"study":"rival",line);
                    Change(-4,first?4:2,first?-3:4,first?1:(S.Player.Focus>50?2:0));break;
                case "club":
                    S.Club=first?"广播站":"田径队";Bond(first?3:1,6,4,0,"club",line);break;
                case "family": case "call":
                    S.FamilyTrust=Limit(S.FamilyTrust+(first?9:-6));Change(1,first?3:-2,first?-9:6,first?0:1);
                    if(a.Kind=="family"&&S.Profile.Boarder) Bond(5,first?6:-4,1,first?-2:6,"room",line);
                    S.Flags.Add(a.Kind+(S.Profile.Boarder?"Dorm":"Home"));break;
                case "rule":
                    if(first){Change(0,3,-2);Bond(8,1,5,0,"ethics",line);}
                    else {S.Demerits++;Change(0,-5,12,-2);line="转发被发现，纪律记录 +1。可以在班会申请补救。";}break;
                case "snack":case "book":
                    if(first&&S.Cash>=(a.Kind=="book"?8:6))
                    {
                        S.Cash-=a.Kind=="book"?8:6;S.Outings++;Change(5,4,-4);
                        if(a.Kind=="book") S.HasNotebook=true;
                    }
                    else {if(first)line="余额不足，改为散步。";Change(2,0,-2);}
                    Bond(a.Actor,2,0,0,"street",line);break;
                case "sport":case "clubday":
                    Change(first?-8:-2,4,first?-12:1,first?0:1);Bond(a.Actor,first?5:1,3,0,"team",line);break;
                case "prep":case "extra":
                    Change(first?-3:0,first?6:2,first?1:-5,first?1:0);if(first) S.Technique+=3;break;
                case "walk":
                    if(first)S.Outings++;Change(-2,1,first?-5:2,first?0:1);Bond(a.Actor,first?5:1,1,0,"walk",line);break;
                case "quarrel":
                    Bond(a.Actor,first?5:-8,first?2:-4,first?-5:12,"conflict",line);Change(0,0,first?-4:8);break;
                default:
                    Bond(a.Actor,first?6:0,2,first?-2:1,"help",line);Change(-1,1,first?-4:1);break;
            }
            Log(a.Title+" · "+line);
        }
    }
}
