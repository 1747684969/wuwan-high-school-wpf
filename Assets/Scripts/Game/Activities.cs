using System;
using System.Linq;
using System.Collections.Generic;

namespace HighSchoolSimulator.Core
{
    public sealed partial class SchoolLife
    {
        public void Travel(string zone)
        {
            if(Blocked||!World.Has(zone)) return;
            int cost=zone==S.CurrentZone?0:(zone=="住宅"||S.CurrentZone=="住宅")&&!S.Profile.Boarder?25:zone=="街区"||S.CurrentZone=="街区"?10:4;
            if(zone=="街区" && S.CurrentZone!="街区") S.Outings++;
            World.Place(S,zone);
            Log(cost==0?"回到"+zone+"入口。":$"抵达{zone}，路程 {cost} 分钟。");
            Advance(cost);
        }
        public string Dialogue(int i)
        {
            var p=Roster.People[i];
            var r=S.Relationships[i];
            var old=S.Memories.LastOrDefault(x=>x.ActorId==p.Id);
            string text=old==null?(i<12?Roster.Lines[i]:"你也在七班呀。下节课一起走吗？"):
                (r.Conflict>4?"上次说话有点冲，我想跟你谈谈。":r.Trust>=9?"又见面啦。上次多亏有你！":"还记得那天吗？")+"\n「"+old.Summary+"」";
            return text+$"\n\n{p.Goal}   ·   {p.FamilyType}   ·   {Roster.Location(i,Now)}   ·   最近成绩 {S.Class[i].Score}\n熟悉 {r.Familiarity}    信任 {r.Trust}    好感 {r.Affection}    尊重 {r.Respect}    冲突 {r.Conflict}";
        }
        public void Talk(int i,int option)
        {
            if(Blocked||i<0||i>=54) return;
            string key="chat."+Day+"."+i;
            if(S.Flags.Contains(key)) {Log("今天聊过了，明天再约。");return;}
            S.Flags.Add(key);
            int b=S.Profile.Social>=70?2:0;
            if(option==3 && S.Relationships[i].Conflict<=0) {Log("你们没有待化解的分歧。");S.Flags.Remove(key);return;}
            string line;
            if(option==0) {line="一起聊社团和放学后的计划";Bond(i,5+b,1,-3,"friend",line);Change(0,2,-6);}
            else if(option==1) {line="约好下次比一比解题速度";Bond(i,1,6,1,"rival",line);Change(-4,4,2,S.Class[i].Score>=S.Grade?1:0);}
            else if(option==2){line="因为座位的事发生争执";Bond(i,-6,-2,10,"quarrel",line);Change(0,-2,5);}
            else {line="就上次的争执道歉";Bond(i,5,3,-15,"repair",line);Change(0,1,-4);}
            Log(Roster.People[i].DisplayName+" · "+line);
            Advance(15);
        }
        public bool Action(string id)
        {
            if(Blocked)return false;
            int cost=0;
            switch(id)
            {
                case "report": if(!S.Registered){Skip();return true;} Log("已经领到课表，座号 "+S.Seat+"。");return false;
                case "study":
                    if(S.LastStudy==Day)break;
                    S.LastStudy=Day;S.LastLesson=Month.Timetable(Now);
                    Change(-6,4,3,S.Player.Energy>25?1:0);Log("整理课堂笔记，专注提高。");cost=40;break;
                case "homework":
                    if(S.LastHomework==Day)break;
                    S.LastHomework=Day;S.Homework++;Change(-5,3,2,S.HasNotebook||S.Player.Focus>=55?1:0);
                    Log("作业已交，错题已归档。");cost=35;break;
                case "court":
                    if(S.LastExercise==Day) break;
                    S.LastExercise=Day;Change(-8,6,-10);Log("沿跑道慢跑，压力减轻。");cost=25;break;
                case "lunch":
                    if(S.LastMeal==Day)break;
                    S.LastMeal=Day;S.Meals++;int bill=Math.Min(9,S.Cash);S.Cash-=bill;
                    Change(12,4,-5);Log(bill<9?"领取爱心餐，今天不用饿肚子。":"食堂 · 番茄炒蛋和例汤，9 元。");cost=20;break;
                case "snack":case "store":case "books":
                    if(id=="books"&&Day<15){Log("旧书摊在第 15 天开张。");return false;}
                    if(id=="snack"?S.LastDrink==Day:S.HasNotebook)break;
                    int amount=id=="snack"?6:id=="store"?12:8;
                    if(S.Cash<amount){Log("余额不足，先逛逛街吧。");return false;}
                    S.Cash-=amount;S.Outings++;
                    if(id=="snack") {S.LastDrink=Day; Change(8,0,-6);Log("“唔该，少冰。” 买了杯柠檬茶，6 元。");}
                    else {S.HasNotebook=true;Change(0,5,0);Log($"买下练习册，花了 {amount} 元。");}
                    cost=10;break;
                case "nap":
                    if(Minute<720||Minute>810){Log("午休开放时间为 12:00 至 13:30。");return false;}
                    if(S.LastNap==Day)break;
                    S.LastNap=Day;Change(8,7,-5);Log("午睡了半小时。");cost=30;break;
                case "repair":
                    if(S.Demerits==0||S.LastVisit==Day)break;
                    S.LastVisit=Day;S.Demerits--;Change(-3,1,-3);Log("完成班级服务，纪律记录减少一次。");cost=35;break;
                case "sleep":
                    if(S.CurrentZone!="住宅"||Minute<1260||Day==30){Log("回到住处后可从 21:00 起睡觉。月末需先结算。");return false;}
                    Rest(false);return true;
                default:return false;
            }
            if(cost<=0){Log("这一项已完成，暂时不用重复。");return false;}
            Advance(cost);return true;
        }

        public void ExamAction(string id,int value=0)
        {
            if(S.Pending!="exam")return;
            var e=S.Exam;
            switch(id)
            {
                case "write":e.Work(value);break;
                case "mark":e.Mark();break;
                case "back":e.Index=(e.Index+9)%10;break;
                case "next":e.Index=(e.Index+1)%10;break;
                case "check":
                    if(!e.Checked&&e.Minutes>=5){e.Checked=true;e.Minutes-=5;}
                    break;
                case "look":
                    if(e.Warned)break;
                    e.Warned=true;
                    e.Caught=e.Watched||Rand("invigilator").NextInt(0,100)<Math.Max(25,80-S.Profile.Discipline/2);
                    if(!e.Caught) e.Draft[e.Index]=Paper.Questions[e.Index].Answer;
                    else {Change(0,-4,8);S.Warnings++;}
                    e.Minutes=Math.Max(0,e.Minutes-3);break;
                case "auto":e.Auto(S,value==0,Rand("auto"));break;
                case "submit":break;
                default: return;
            }
            if(e.Minutes>0&&id!="submit"&&id!="auto")return;
            e.Submit(S,Rand("paper"));
            S.Flags.Add("d"+Day);S.Pending="result";Log("诊断考交卷 · "+e.Score+" 分");
            Clock.AdvanceMinutes(45);Sync();
        }
        public string Summary()
        {
            var peer=S.Relationships.Take(54).OrderByDescending(x=>x.Trust).ThenByDescending(x=>x.Familiarity).First();
            var person=Roster.People.First(p=>p.Id==peer.NpcId);
            return $"{S.Profile.Name}    {S.Profile.Home}    {S.Club}     余额 {S.Cash} 元\n"+
             $"综合成绩 {S.Profile.Grade} → {S.Grade}    诊断考 {S.Exam.Score} 分    作业 {S.Homework} 次\n"+
             $"出勤 {S.Classes} 个半天，纪律记录 {S.Demerits}。课堂投入与卷面成绩共同计入总评。\n"+
             $"压力 20 → {S.Player.Stress:F0}    精力 {S.Player.Energy:F0}    熬夜 {S.LateNights} 晚    睡眠债 {S.Player.SleepDebtHours:F1} 小时\n"+
             $"与{person.DisplayName}的信任 0 → {peer.Trust}，共留下 {S.Memories.Count} 条回忆。\n"+
             $"家庭与宿舍沟通 {S.FamilyTrust}    随机见闻 {S.RandomCount} 次    校外活动 {S.Outings} 次\n"+
             "十月建议　"+(S.Player.SleepDebtHours>3?"先把就寝时间调回十点。":S.Player.Stress>65?"减少加练，给自己留一晚休息。":S.Exam.Score<70?"找同桌一起补齐诊断卷的薄弱点。":"试着担任下一次小组分享的主讲。");
        }
    }
}
