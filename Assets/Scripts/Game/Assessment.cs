using System;
using System.Linq;

namespace HighSchoolSimulator.Core
{
    public sealed class Question
    {
        public readonly string Text, Why;
        public readonly string[] Options;
        public readonly int Answer;
        public Question(string text,string options,int correct,string why)
        {
            Text=text; Options=options.Split('|'); Answer=correct; Why=why;
        }
    }

    [Serializable]
    public sealed class Paper
    {
        public int[] Draft = new int[10], Card = new int[10];
        public int Index, Minutes = 45, Score = -1, Missing, Errors, Penalty, Review;
        public bool Started, Warned, Caught, Checked;
        public string Strategy = "自主作答", Report = "";
        public static readonly Question[] Questions = {
            new Question("设 A = {x | x² < 9}，B = [1, 5)。A ∩ B 是哪个区间？","[1, 3]|(1, 3)|[1, 3)|(−3, 1]",3,"A 不含两个端点，B 包含 1。"),
            new Question("函数 f(x) = √(2x − 4) / (x − 3) 的定义域为","[2, 3) ∪ (3, +∞)|(2, +∞)|[2, +∞)|(3, +∞)",1,"根号内非负，分母不能为零。"),
            new Question("已知 a > 0，a + 9/a 取得最小值时，a 等于","1|3|6|9",2,"当两项相等时取到下界，即 a² = 9。"),
            new Question("若 x² − 2kx + 4 = 0 有两个不同的正实根，k 的范围是","k > 0|k ≥ 2|k < −2|k > 2",4,"判别式大于零，根的和大于零且积为正。"),
            new Question("若 f(2x − 1) = 4x² − 4x + 3，则 f(t) 等于","t² + 2|t² − 2|2t + 1|4t² + 3",1,"右侧配方为 (2x − 1)² + 2。"),
            new Question("关于实数 x，条件 x > 1 是 x² > 1 的","必要不充分条件|充要条件|充分不必要条件|既不充分也不必要条件",3,"x < −1 也能使平方大于 1。"),
            new Question("命题“任意实数 x，都有 x² + ax + 1 ≥ 0”为真，a 的范围是","(−2, 2)|[−2, 2]|[2, +∞)|全体实数",2,"开口向上，判别式 a² − 4 ≤ 0。"),
            new Question("集合 {1, 2, 3, 4} 的子集中，含 1 且不含 4 的有几个？","2|3|8|4",4,"2 和 3 各有取与不取两种选择。"),
            new Question("若函数 y = x² − 4x + m 在区间 [0, 3] 上最大值为 7，则 m 为","7|8|10|11",1,"对称轴为 2，离轴最远的端点为 0。"),
            new Question("单价为 x 元的小册子每日销量为 120 − 4x，本钱每本 6 元。忽略其他费用，利润最大时 x 为","12|15|18|21",3,"利润为 (x − 6)(120 − 4x)，对称轴 x = 18。")
        };
        public bool Watched => Minutes % 9 < 4;
        public void Work(int answer)
        {
            if (answer<1 || answer>4 || Minutes<=0) return;
            Draft[Index]=answer;
            Minutes=Math.Max(0, Minutes-2);
        }
        public void Mark()
        {
            if (Minutes<1 || Draft[Index]==0) return;
            Card[Index]=Draft[Index]; Minutes--;
            Index=(Index+1)%10;
        }
        public void Auto(SaveSnapshot s, bool careful, DeterministicRandom random)
        {
            Strategy=careful ? "先易后难 · 留时核对" : "抢答 · 先填完整";
            int[] order=careful ? new[]{0,1,7,2,5,4,8,3,6,9} : Enumerable.Range(0,10).ToArray();
            foreach (int i in order)
            {
                if (Minutes<1 || Card[i]!=0) continue;
                if (Draft[i]==0)
                {
                    if (Minutes<3) break;
                    double chance=(s.Grade*0.62+s.Player.Focus*0.20+s.Mastery*0.18+(careful?8:0)-s.Player.Stress*0.09-i*0.85)/100;
                    int a=Questions[i].Answer;
                    Draft[i]=random.NextUnit()<chance?a:a%4+1;
                    Minutes-=careful?3:2;
                }
                if (Minutes>0) {Card[i]=Draft[i]; Minutes--;}
            }
            if (careful && Minutes>=5) {Checked=true; Minutes-=5;}
        }
        public void Submit(SaveSnapshot s, DeterministicRandom random)
        {
            if (Score>=0) return;
            Score=0;
            double slip=Math.Max(0,(65-s.Player.Focus)*0.0015+s.Player.SleepDebtHours*0.003+s.Player.Stress*0.0005);
            for(int i=0;i<10;i++)
            {
                if(Card[i]==0) {Missing++;continue;}
                if(Card[i]!=Questions[i].Answer) continue;
                if(!Checked && random.NextUnit()<slip) {Errors++;Card[i]=Card[i]%4+1;}
                else Score+=10;
            }
            if (Caught) {Penalty=Math.Min(20,Score);Score-=Penalty;s.Demerits+=2;}
            s.Grade=(s.Grade*3+Score+2)/4;
            s.Mastery=Math.Min(100,s.Mastery+Score/10);
            s.Technique=Math.Min(100,s.Technique+10-Missing);
            s.Nerve=Math.Min(100,s.Nerve+(Checked ? 6 : 2));
            s.Coach=Score>=80 ? "老师邀你做讲题志愿者" : "老师建议用错题本梳理概念";
            Report=$"{Strategy}　{Score} 分\n漏涂 {Missing} 题，粗心错位 {Errors} 题，违纪扣 {Penalty} 分。{s.Coach}。";
        }
    }
}
