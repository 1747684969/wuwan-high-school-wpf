using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace HighSchoolSimulator.Core
{
    public sealed class Option
    {
        public readonly string Text;
        public readonly Action Run;
        public readonly bool Primary;
        public Option(string text,Action run,bool primary){Text=text;Run=run;Primary=primary;}
    }
    public sealed class Page
    {
        public string Title, Caption, Body;
        public int Columns;
        public bool NameField;
        public readonly List<Option> Choices=new List<Option>();
        public Page(string cap,string title,string body="",int columns=2)
        { Caption=cap;Title=title;Body=body;Columns=columns; }
        public void Add(string text,Action run,bool primary=false)=>Choices.Add(new Option(text,run,primary));
    }

    /// <summary>Engine-independent menu and input state. Never serialize a callback.</summary>
    public sealed partial class Interface
    {
        public SchoolLife Game {get;private set;}
        public SaveSnapshot S => Game?.S;
        public Registration Setup=new Registration();
        public Page Current {get;private set;}
        public readonly string Folder;
        readonly Term term;
        public string Message="";
        public Place Near;
        public int Revision;
        public bool CloseRequested;
        public bool Active=>Game!=null && Current==null && !Game.Blocked;
        public int Speed=2;
        public int Sensitivity=3;
        public bool FreeLook=true;
        public string Zone => S.CurrentZone=="住宅"?S.Profile.Home:S.CurrentZone;
        public string Prompt => Near==null?"WASD 移动    空格 跳跃    "+(FreeLook?"鼠标环顾    Alt 释放光标":"左键拖动环顾")+"    Tab 地图    T 日程    F 快进": "E    "+Near.Label;
        public string DateLine=>Game.Now.ToString("M 月 d 日   ")+"周"+"日一二三四五六"[(int)Game.Now.DayOfWeek]+"    "+Game.Now.ToString("HH:mm")+"    "+S.Weather+"   /   "+Zone;
        public string Status=>$"精力 {S.Player.Energy:F0}    专注 {S.Player.Focus:F0}    压力 {S.Player.Stress:F0}    睡眠债 {S.Player.SleepDebtHours:F1} h    ¥ {S.Cash}";
        private double elapsed;
        public Interface(string folder,Term config=null){Folder=folder;term=config??new Term();Title();}
        public void Show(Page p){Current=p;Revision++;}
        public void Title()
        {
            var p=new Page("深圳   /   梧湾高中       "+term.Calendar().AcademicYearStart.ToString("yyyy.MM"),"高中模拟器","一封录取通知书，一座雨后的南方校园。\n从报到那天起，亲自过完高一的第一个月。",1);
            p.Add("新学期    ›",()=>{Setup=new Registration{Seed=Guid.NewGuid().GetHashCode()};Register();},true);
            if(Exists(true))p.Add("继续上次的进度",()=>Load(true));
            if(Exists(false))p.Add("读取手动存档",()=>Load(false));
            p.Add("操作说明",()=>Help(true));p.Add("退出游戏",()=>CloseRequested=true);Show(p);
        }
        public void Register(bool details=false)
        {
            var u=Setup;
            var p=new Page(details?"入学登记   /   02":"入学登记   /   01",details?"成长环境":"新生档案",
                details?"点击切换选项，家庭情况和个性会影响本月的事件。":"为虚构角色取名，点击下方项目切换。");
            p.NameField=!details;
            if(!details)
            {
                p.Add("性别    "+u.Gender,()=>{u.Gender=Cycle(u.Gender,"女","男","自定义");Register();});
                p.Add("校服配色    "+u.Style,()=>{u.Style=Cycle(u.Style,"松青","海蓝","赤橙");Register();});
                p.Add("入学方式    "+(u.Boarder?"住宿":"走读"),()=>{u.Boarder=!u.Boarder;Register();});
                p.Add("性格    "+u.Temper,()=>{u.Temper=Cycle(u.Temper,"慢热","外向","谨慎");Register();});
                p.Add("成绩 −5     "+u.Grade,()=>{u.Grade=Math.Max(0,u.Grade-5);Register();});
                p.Add("成绩 +5     "+u.Grade,()=>{u.Grade=Math.Min(100,u.Grade+5);Register();});
                p.Add("上一步",Title);p.Add("家庭与个性   ›",()=>Register(true),true);
            }
            else
            {
                void Toggle(string label,int value,Action<int> set){p.Add(label+"    "+value,()=>{set(value>=90?30:value+10);Register(true);});}
                p.Add("家庭    "+u.Family,()=>{u.Family=Cycle(u.Family,"双亲","单亲","隔代");Register(true);});
                p.Add("生活费    ¥"+u.Allowance+" / 周",()=>{u.Income=(u.Income+1)%3;Register(true);});
                p.Add("沟通    "+new[]{"严格","平和","支持"}[u.Warmth],()=>{u.Warmth=(u.Warmth+1)%3;Register(true);});
                Toggle("守纪",u.Discipline,v=>u.Discipline=v);Toggle("社交",u.Social,v=>u.Social=v);
                Toggle("自控",u.Control,v=>u.Control=v);Toggle("抗压",u.Resilience,v=>u.Resilience=v);
                p.Add("重新抽取生活事件",()=>{u.Seed=Guid.NewGuid().GetHashCode();Message="已更换事件序列";Register(true);});
                p.Add("上一步",()=>Register());p.Add("去学校报到   ›",ConfirmStart,true);
            }
            Show(p);
        }
        static string Cycle(string now,params string[] choices)=>choices[(Array.IndexOf(choices,now)+1)%choices.Length];
        void ConfirmStart()
        {
            if(!Exists(true)){Begin();return;}
            var p=new Page("开学前","开始新的学期","开始后会更新自动存档。手动存档保持不变。");
            p.Add("回到登记",()=>Register(true));p.Add("确认开始",Begin,true);Show(p);
        }
        public void Begin()
        {
            Setup.Name=(Setup.Name??"").Trim();
            if(Setup.Name.Length<1||Setup.Name.Length>10||Setup.Name.Any(char.IsControl)){Message="姓名请输入 1 至 10 个字符";Register();return;}
            Game=new SchoolLife(Setup,term);Near=null;Message="";elapsed=0;Resume();Save(true);
        }
        public void Tick(double dt)
        {
            if(!Active)return;
            elapsed+=Math.Max(0,Math.Min(.25,dt))*Speed;
            int n=(int)elapsed;
            if(n==0)return;
            elapsed-=n;Game.Advance(n,false);
            if(Game.Blocked) Resume();
        }
        public void Resume()
        {
            Near=null;
            if(Game==null){Title();return;}
            if(S.Complete){Report();return;}
            var p=new Page("九月纪事   /   "+Game.Now.ToString("MM.dd"),"");
            switch(S.Pending)
            {
                case "":Show(null);return;
                case "night":
                    p.Title="熄灯之前";p.Body=(S.Profile.Boarder?"宿舍的走廊安静下来。":"客厅的电视声渐渐低了。")+
                        $"\n明早 06:30 起床。当前睡眠债 {S.Player.SleepDebtHours:F1} 小时。";
                    p.Add("睡 8.5 小时",()=>{Game.Rest(false);Save(true);Resume();},true);
                    p.Add("再学 90 分钟，睡 7 小时",()=>{Game.Rest(true);Save(true);Resume();});break;
                case "exam":ExamPage();return;
                case "result":
                    p.Title="诊断报告";p.Body=S.Exam.Report;
                    p.Add("逐题复盘",()=>Review(0));p.Add("离开考场",()=>{S.Pending="";Save(true);Resume();},true);break;
                case "finish":
                    p.Title="九月，收好啦";p.Body="教学楼的灯一盏盏熄灭，班级相册里多了一页。";
                    p.Add("查看九月月报",()=>{Game.Finish();Save(true);Resume();},true);break;
                default:
                    var a=Game.Plot;p.Title=a.Title;p.Body=Game.StoryText();p.Columns=1;
                    p.Add(a.A,()=>Choose(0),true);p.Add(a.B,()=>Choose(1));
                    if(a.Kind=="club")p.Add("暂缓报名",()=>Choose(2));
                    break;
            }
            p.Add("保存进度",()=>Save(false));Show(p);
        }
        void Choose(int i){Game.Choose(i);Resume();}
        public void Jump(int minutes=1440){if(Game==null)return;Game.Advance(minutes);Resume();}
        public void Do(string action)
        {
            switch(action)
            {
                case "talk":if(Near!=null)Person(Near.Student);return;
                case "home":Travel("住宅");return;
                case "school":Travel("校门");return;
                case "phone":People(0);return;
                default:Game.Action(action);Resume();return;
            }
        }
        // A same-zone map selection can return to the exact current coordinates.
        internal int TravelRevision { get; private set; }
        public void Travel(string z){Game.Travel(z);TravelRevision++;Resume();}
        public void Map()
        {
            var p=new Page("步行与通勤   /   M","校园地图","北边是教学楼，向南穿过校门可到海桐街。\n选择地点会消耗路程时间。当前位置可重新定位。");
            foreach(var dest in World.Areas)
            {
                string zone=dest.Zone;
                p.Add((zone=="住宅"?S.Profile.Home:zone)+"    "+(zone=="住宅"?(S.Profile.Boarder?"公寓":"公交"):dest.Label),
                    ()=>Travel(zone),S.CurrentZone==zone);
            }
            p.Add("返回",Resume);Show(p);
        }
        public void Schedule()
        {
            var p=new Page("日程   /   T","今天怎么过",Game.Goal+"\n"+Month.Timetable(Game.Now)+
                "    ·    "+S.Profile.Name+"   "+S.Seat+" 号\n07:30 早读   07:40 上午课   12:00 午休\n14:00 下午课   17:40 放学   18:30 自习   22:00 就寝");
            p.Add("下一件要紧事   F",()=>Jump(),true);p.Add("过 30 分钟",()=>Jump(30));
            p.Add("过 2 小时",()=>Jump(120));p.Add("午睡 30 分钟",()=>Do("nap"));
            p.Add("补作业   35 分钟",()=>Do("homework"));p.Add("自主睡觉   21:00 后",()=>Do("sleep"));
            p.Add("日记与成绩",Journal);p.Add("返回",Resume);Show(p);
        }
        public void Journal()
        {
            var p=new Page("班级日记   /   J","九月手记",$"{S.Profile.Name}    {S.Profile.Gender}    {S.Profile.Style}    {S.Profile.Home}    校内成绩 {S.Grade}    {S.Club}\n"+
            $"纪律记录 {S.Demerits}    提醒 {S.Warnings}    作业 {S.Homework}    班级关系记忆 {S.Memories.Count}\n\n"+
            string.Join("\n",S.Diary.AsEnumerable().Reverse().Take(6)));
            p.Add("同学录",()=>People(0));p.Add("返回",Resume,true);Show(p);
        }
        public void People(int page)
        {
            int start=page*12;
            var p=new Page($"高一（7）班    /    {page+1} · 5","同学录",page==0?"常见面的人。点击联系，每人每天可深入交流一次。":"同班同学。点击名字可查看目标与日程。",3);
            for(int index=start;index<Math.Min(54,start+12);index++)
            {
                int i=index;
                p.Add(Roster.People[i].DisplayName+"  "+S.Relationships[i].Trust,()=>Person(i));
            }
            p.Add("上一页",()=>People((page+4)%5));p.Add("下一页",()=>People((page+1)%5));p.Add("返回",Resume);Show(p);
        }
        public void Person(int i)
        {
            var p=new Page("同学录    /    "+(i+1).ToString("D2"),Roster.People[i].DisplayName,Game.Dialogue(i));
            p.Add("聊聊生活",()=>{Game.Talk(i,0);Resume();},true);p.Add("约一场学习挑战",()=>{Game.Talk(i,1);Resume();});
            p.Add("为座位争执",()=>{Game.Talk(i,2);Resume();});p.Add("道歉和好",()=>{Game.Talk(i,3);Resume();});
            p.Add("同学录",()=>People(i/12));p.Add("返回",Resume);Show(p);
        }
        public void Help(bool title)
        {
            var p=new Page("操作指南","在梧湾生活","WASD 移动，Shift 快走，空格跳跃，鼠标或方向键环顾。\n按住 Alt 临时释放光标。Esc 可暂停、调整灵敏度或切换为左键拖动。\n靠近标志或同学时按 E 互动。Tab 或 M 查看地图。\nT 安排日程，F 快进至下一次选择，C 同学录，J 日记。\nF5 手动保存，F9 选择读档。\n\n对话和菜单会暂停时间。22:00 提醒睡觉，首月于 9 月 30 日结束。",1);
            p.Add("知道了",()=>{if(title)Title();else Resume();},true);Show(p);
        }
        public void Pause()
        {
            var p=new Page("系统菜单","暂停中","倒计时和日程已暂停。手动存档和自动存档分开保存。");
            p.Add("继续",Resume,true);p.Add("保存进度",()=>Save(false));
            p.Add("读取存档",LoadMenu);p.Add($"时间速度    ×{Speed}",()=>{Speed=Speed==1?2:Speed==2?5:Speed==5?10:1;Pause();});
            p.Add("鼠标灵敏度    "+Sensitivity+" / 5",()=>{Sensitivity=Sensitivity%5+1;Pause();});
            p.Add("视角    "+(FreeLook?"自由环顾":"左键拖动"),()=>{FreeLook=!FreeLook;Pause();});
            p.Add("操作说明",()=>Help(false));p.Add("保存并回标题",()=>{if(Save(true)){Game=null;Title();}});
            p.Add("保存并退出",()=>{if(Save(true))CloseRequested=true;});Show(p);
        }
        void LoadMenu()
        {
            var p=new Page("读档","选择一份存档","读取后将替换当前进度。",1);
            if(Exists(true))p.Add("读取自动存档",()=>Load(true));
            if(Exists(false))p.Add("读取手动存档",()=>Load(false));
            p.Add("取消",Resume);Show(p);
        }
        public void Key(string key)
        {
            if(Game==null){if(key=="Esc")Title();return;}
            if(key=="F5"){Save(false);return;}
            if(key=="F9"){LoadMenu();return;}
            if(key=="Esc"){if(Current!=null)Resume();else Pause();return;}
            if(!Active)return;
            switch(key)
            {
                case "Tab":case "M":Map();break;
                case "J":Journal();break;
                case "T":Schedule();break;
                case "C":People(0);break;
                case "F":Jump();break;
                case "E":if(Near!=null)Do(Near.Action);else Schedule();break;
            }
        }
        string FileName(bool automatic)=>Path.Combine(Folder,automatic?"morning.json":"manual.json");
        bool Exists(bool automatic)=>File.Exists(FileName(automatic))||File.Exists(FileName(automatic)+".bak");
        public bool Save(bool automatic)
        {
            if(Game==null)return false;
            try
            {
                Game.Sync();SaveStore.Write(FileName(automatic),S);
                if(!automatic)Message="进度已保存   ·   "+Game.Now.ToString("MM.dd  HH:mm");
                return true;
            }
            catch(Exception e){Message="保存失败，请检查磁盘和写入权限。"+e.GetType().Name;return false;}
        }
        public void Load(bool automatic)
        {
            try
            {
                var restored=SaveStore.Load(FileName(automatic),out bool backup);
                Game=new SchoolLife(restored);elapsed=0;
                Message=backup?"存档受损，已从备份恢复":"读档成功";Resume();
            }
            catch(Exception e){Message="读档失败，已保留当前进度。"+e.GetType().Name;}
        }
    }
}
