using System;
using System.Linq;

namespace HighSchoolSimulator.Core
{
    public sealed class Story
    {
        public readonly string Title, Body, A, B, Kind;
        public readonly int Actor;
        public Story(string title,string body,string a,string b,string kind,int actor=0)
        {
            Title=title; Body=body; A=a; B=b; Kind=kind; Actor=actor;
        }
    }
    public static class Month
    {
        public static readonly Story[] Days = {
            new Story("窗边的空位","梁老师递给你一张课程表。高一（7）班还剩两个空位。靠窗能看见凤凰木，前排离黑板更近。","选窗边，跟林沐晴打招呼","坐前排，记下明早的课表","seat"),
            new Story("长廊的另一头","午后有雷阵雨。班长在找人画从食堂到教学楼的避雨路线。","陪她走一趟连廊","回教室整理笔记","walk",4),
            new Story("第一张听写纸","英语早读只给了十分钟。周远航在背最后一段，手里还攥着单词卡。","互相抽查","独自默写整段","learn",1),
            new Story("值日表上的铅笔字","陆予安周一要接弟弟，在群里问有没有人能替她。","跟她换班","请班长另找时间","help",4),
            new Story("街角那笼热气","早餐摊掀开竹笼。小满问你要不要拼一份肠粉。","一起吃，付 6 元","去公园散步","snack",6),
            new Story("早读领读人","语文老师请两位同学带读。站在讲台上，能看见整面墙的校服白。","和许澄一起领读","留在座位上标注停顿","learn",3),
            new Story("周测排名","陈嘉禾把分数折进了试卷背面。“下次比谁的错题少，怎么样？”","约定互相讲题","接受挑战，各自准备","rival",2),
            new Story("麦克风和跑鞋","广播站在连廊收报名表，隔壁是田径队。两边的活动时间撞在了一起。","报名广播站","加入田径队","club",3),
            new Story("饭卡落在教室","午休快结束了，麦子青在窗口翻书包。身后还排着十几个人。","把备用餐券给她","帮忙一起找饭卡","help",11),
            new Story("留给老师的便签","今天班干部在收便签。你想起梁老师把没带伞的同学送到连廊。","写下一句感谢","帮忙装订成册","walk",4),
            new Story("桥下的涂鸦墙","彭可发来一张照片。新刷的墙刚好漏出旧街名，她想拍一组城市变迁。","一起去街边取景","整理旧资料","walk",7),
            new Story("写到哪一页","群里突然多出三十条消息，大家对数学作业的页码各执一词。","整理清单发到群里","先完成确定的部分","learn",9),
            new Story("换座位之前","同桌把上周的错题纸推向你，折起的纸角像一只小船。","讲清你的解题步骤","拿不同解法互相挑战","rival",0),
            new Story("风雨球场","体育课改在架空层进行。远航说折返跑最后一组要不要一起撑下来。","一起跑完","做拉伸，留点体力","sport",1),
            new Story("纸桥的承重","张嘉树把两本字典摞起来，纸桥歪了一截。还有二十分钟就要展示。","帮他折一道加强筋","分别做测试","learn",10),
            new Story("十点后的灯","","先听完，再约定安静时间","坚持按自己的安排复习","family",5),
            new Story("群里的答案照片","晚自习前，手机上出现一张号称是下周练习答案的照片。","退出转发，问老师复习范围","跟着转发，承担纪律风险","rule",8),
            new Story("巷口的旧书桌","街区雨棚下多了一排旧书。书脊上有很多往届学生的手写标记。","买一本二手题册，花 8 元","听店主讲故事","book",9),
            new Story("要交的自然笔记","何向南在整理海边的照片，冲洗出来却少了一张。潮汐记录还在。","一起按时间重排","建议删掉那一段","help",8),
            new Story("社团第一次集合","活动室门口贴着名单。操场吹来的风让纸张簌簌响。","留下排练或训练","回教室补作业","clubday",3),
            new Story("函数图像","数学老师把两条抛物线画在同一组坐标轴上，让人上台讲对称轴。","请同学帮忙检查草图","上台独立推导","learn",2),
            new Story("雨后晚高峰","群里有人发来积水照片。大家在讨论今晚还要不要留在学校复习。","约同伴走有顶棚的路","先把明天的题做完","walk",11),
            new Story("答题卡的边角","模拟填涂训练，老师提醒大家要给核对题号留时间。","练一遍填涂和复核","再做两道压轴题","prep",9),
            new Story("半场之后","唐一川举着球朝你招手，教学楼里，晚自习还没有开始。","上场打十分钟","坐在场边记比分","sport",5),
            new Story("周末的消息","家里发来一段语音。对方先问了天气，最后才问下周的考试。","说说最近的压力","只汇报复习计划","call",0),
            new Story("准考证放哪里","桌面上摊着橡皮、铅笔和准考证。明早诊断考，群里渐渐安静。","收好书包，早点休息","再做一轮限时题","prep",9),
            new Story("九月诊断考","数学诊断卷共 10 题，限时 45 分钟。作答后记得涂卡。","亲自作答","使用策略","exam",2),
            new Story("试卷发回来了","梁老师没有念排名，只让大家写下最想重新做的一道题。","和同桌一起订正","自己整理错题本","learn",0),
            new Story("未寄出的班刊","林沐晴把第一版班刊拿给你。末页还差一行字，她想把这个月留下来。","写下最感谢的一个人","写下给十月的目标","help",0),
            new Story("九月的最后一盏灯","最后一节班会，窗外的凤凰木投下一片影子。这个月，你想带走什么？","把同学的留言夹进书里","把十月的计划贴上书桌","last",0)
        };
        public static readonly Story[] Chance = {
            new Story("只剩一把伞","连廊外雨脚很密，麦子青把伞挪向了你这一边。","和她一起走","自己等雨停","help",11),
            new Story("借一下笔记","邓思齐今天在医务室待了一节课，想借一份课堂笔记。","把要点圈出来给她","请她找课代表","help",9),
            new Story("午休的争执","一把椅子拖过地板，刚睡着的同学被吵醒了。","提议给椅脚垫上旧布","跟对方争论谁更吵","quarrel",5),
            new Story("加练一题","陈嘉禾发来一道挑战题。你也许需要先休息一下。","一起推导十分钟","放下笔，去喝水","extra",2),
            new Story("热气腾腾的糖水","小满在群里问有没有人拼一份绿豆沙。","一起买，付 6 元","留着生活费，去树下聊天","snack",6),
            new Story("晚风里的语音","家里传来语音，问你最近有没有按时吃饭。","聊聊近况","简短回复","call",0),
            new Story("陌生的街名","彭可正在收集街道名字的来历，刚好认出了你。","跟她走一段","推荐一本地方志","walk",7),
            new Story("篮球擦过书包","落地的球带着泥点。远航一路小跑过来道歉。","一起擦干净","当众发脾气","quarrel",1)
        };
        public static string Timetable(DateTime time)
        {
            if (Roster.IsWeekend(time)) return "周末自由安排";
            int h=time.Hour*60+time.Minute;
            string[] am={"语文 · 数学","英语 · 物理","数学 · 英语","化学 · 语文","物理 · 数学"};
            string[] pm={"历史 · 体育","生物 · 地理","语文 · 社团","英语 · 体育","政治 · 班会"};
            int n=(int)time.DayOfWeek-1;
            return h<450?"早餐与通勤":h<460?"早读":h<720?am[n]:h<840?"午餐与午休":h<1060?pm[n]:h<1110?"放学":h<1320?"晚间自习":"就寝";
        }
        public static int Pick(SaveSnapshot s,int day,DateTime now)
        {
            int[] weights = { s.Weather.Contains("雨")?42:0, 8+s.Grade/8, s.Profile.Boarder?16:5, s.Grade<80?18:8,
                              s.Profile.Income*5+4, 6+s.Profile.Tension/3, Roster.IsWeekend(now)?28:6, 7+s.Demerits };
            for(int i=0;i<weights.Length;i++)
            {
                int actor=Chance[i].Actor;
                if (s.Cooldowns.Any(c=>c.Key=="r"+i&&day-c.Day<4)) weights[i]=0;
                if (weights[i]>0)
                    weights[i]+=Math.Max(0,(int)s.Relationships[actor].Trust/5)+(s.Class[actor].LastSpoke>=day-1?5:0)+s.Profile.Social/15;
            }
            int sum=weights.Sum();
            if (sum<=0) return -1;
            int roll=new DeterministicRandom(DeterministicRandom.ForDay(s.SaveSeed,now,"noon:"+s.CurrentZone)).NextInt(0,sum);
            for(int i=0;i<weights.Length;i++) if((roll-=weights[i])<0) return i;
            return -1;
        }
    }
}
