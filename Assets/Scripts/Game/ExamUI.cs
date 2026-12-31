using System;
using System.Linq;

namespace HighSchoolSimulator.Core
{
    public sealed partial class Interface
    {
        static string Letter(int n)=>"·ABCD"[n].ToString();
        void ExamPage()
        {
            var e=S.Exam;
            var q=Paper.Questions[e.Index];
            var p=new Page($"数学诊断   /   {e.Index+1:D2} · 10     剩余 {e.Minutes} 分钟      监考巡视 {(e.Watched?"近":"远")}",
                "九月诊断考",q.Text+"\n"+"答题卡   "+string.Join("   ",e.Card.Select(Letter))+
                "     "+(e.Checked?"已复核":"未复核")+(e.Caught?"    违纪将扣分":""));
            void Act(string id,int value=0){Game.ExamAction(id,value);Resume();}
            for(int a=1;a<=4;a++)
            {
                int answer=a;
                p.Add(Letter(a)+"    "+q.Options[a-1],()=>Act("write",answer),e.Draft[e.Index]==a);
            }
            p.Add("上一题",()=>Act("back"));p.Add("跳过 / 下一题",()=>Act("next"));
            p.Add("涂卡   "+Letter(e.Draft[e.Index])+"    −1 分钟",()=>Act("mark"),true);
            p.Add(e.Checked?"已核对":"核对题号   −5 分钟",()=>Act("check"));
            p.Add(e.Warned?"已被提醒":"偷看邻座   有风险",()=>Act("look"));p.Add("答题策略与交卷",SubmitPage);
            p.Add("保存进度",()=>Save(false));p.Add("规则",ExamGuide);Show(p);
        }
        void ExamGuide()
        {
            var p=new Page("考试说明","动笔和填涂","每次在草稿上作答消耗 2 分钟。涂卡再用 1 分钟，只有卡上的答案计分。可回到之前的题目改涂，时间耗尽自动交卷。\n\n核对题号能避免因疲惫产生的涂错行。偷看可能被记录并扣分。策略只代答剩余的空格。");
            p.Add("返回考场",Resume,true);Show(p);
        }
        void SubmitPage()
        {
            var p=new Page("考场   /   策略","准备交卷", $"还剩 {S.Exam.Card.Count(a=>a==0)} 个空格。选择策略会完成可答的部分并直接交卷。",1);
            p.Add("先易后难，留出复核时间",()=>{Game.ExamAction("auto",0);Resume();},true);
            p.Add("快速作答，优先涂完",()=>{Game.ExamAction("auto",1);Resume();});
            p.Add("按答题卡现状交卷",()=>{Game.ExamAction("submit");Resume();});p.Add("继续亲自答题",Resume);Show(p);
        }
        void Review(int i)
        {
            var q=Paper.Questions[i];int a=S.Exam.Card[i];
            var p=new Page($"试卷复盘   /   {i+1} · 10",a==q.Answer?"答对了":a==0?"本题漏涂":"再看一步",
                q.Text+"\n\n你的选择   "+Letter(a)+"      正确答案   "+Letter(q.Answer)+"   "+q.Options[q.Answer-1]+"\n"+q.Why);
            p.Add("上一题",()=>Review((i+9)%10));p.Add("下一题",()=>Review((i+1)%10),true);
            p.Add("返回报告",Resume);Show(p);
        }
        public void Report()
        {
            var p=new Page("九月月报   /   30 天","第一月 · 留下的事",Game.Summary());
            p.Add("诊断卷复盘",()=>Review(0));p.Add("存档",()=>Save(false));
            p.Add("回标题",()=>{Game=null;Title();},true);p.Add("退出",()=>CloseRequested=true);Show(p);
        }
    }

    public sealed class ViewState
    {
        public Campus Scene, Actors;
        public readonly SaveSnapshot Demo=new SaveSnapshot {X=-1.15,Z=-7.7,Yaw=9,Pitch=10,CurrentZone="校门"};
        public SaveSnapshot View;
        public System.Collections.Generic.List<Place> Points=new System.Collections.Generic.List<Place>();
        private string key,people;

        // The flat walkable plane has no platforms. Vertical motion belongs to this
        // first-person controller, not the persistent snapshot or the simulation clock.
        const double FlightSeconds=.56, ApexMetres=.58;
        double flight=-1, lastX, lastZ;
        int travelRevision;
        public bool IsAirborne => flight>=0;
        public double JumpHeight
        {
            get
            {
                if(!IsAirborne)return 0;
                double phase=flight/FlightSeconds;
                return 4*ApexMetres*phase*(1-phase);
            }
        }
        public double EyeHeight => 1.64+JumpHeight;

        void StepJump(double seconds,bool pressed)
        {
            if(pressed && !IsAirborne)flight=0;
            if(!IsAirborne)return;
            // Evaluate the parabola directly to avoid frame-dependent Euler drift.
            flight+=Math.Max(0,seconds);
            if(flight>=FlightSeconds-1e-9)flight=-1;
            lastX=View.X; lastZ=View.Z;
        }

        public bool Rebuild(Interface ui)
        {
            var next=ui.S??Demo;
            // Pause and resume preserve the arc. A load, story transition or
            // relocation (including automatic school travel) starts on the ground.
            if(IsAirborne && (View!=next || ui.Game==null || ui.Game.Blocked ||
                travelRevision!=ui.TravelRevision || next.X!=lastX || next.Z!=lastZ))
                flight=-1;
            travelRevision=ui.TravelRevision;
            View=next;
            var current=View.CurrentZone=="住宅"?(View.Profile.Boarder?"dorm":"home"):"campus";
            bool change=key!=current;
            if(change)
            {
                flight=-1;
                Scene=new Campus(current!="campus",current=="dorm");key=current;
                if(!Scene.CanStand(View.X,View.Z)) World.Place(View,View.CurrentZone);
            }
            string group=current+(ui.Game==null?"intro":ui.Game.Day+"."+ui.Game.Now.Hour);
            bool update=people!=group;
            if(update)
            {
                people=group;
                Actors=new Campus(false,false,true);
                Points=ui.Game==null?World.CampusSigns.ToList():World.Signs(ui.Game);
                foreach(var point in Points)if(point.Student>=0)Actors.Student(point);
            }
            ui.Near=World.Nearby(View,Points);
            return change||update;
        }
        public void Walk(Interface ui,double x,double z,double turn,double tilt,double seconds,bool run,bool jumpPressed=false)
        {
            if(!ui.Active)return;
            View.Yaw=(View.Yaw+turn)%360;View.Pitch=Math.Max(-72,Math.Min(72,View.Pitch+tilt));
            if(x!=0||z!=0)World.Move(View,Scene,x,z,seconds,run);
            StepJump(seconds,jumpPressed);
            ui.Near=World.Nearby(View,Points);
        }
    }
}
