using System;
using System.IO;
using System.Linq;

namespace HighSchoolSimulator.Core
{
    /// <summary>Exercises the shared menu actions and disk saves, independently of device input.</summary>
    public static class RouteVerification
    {
        public static void Run(string emptyTempRoot, Term term, bool boarder)
        {
            if (string.IsNullOrWhiteSpace(emptyTempRoot)) throw new ArgumentException(nameof(emptyTempRoot));
            if (term == null) throw new ArgumentNullException(nameof(term));

            // The caller may be using its own slots in the parent directory.
            string folder = Path.Combine(emptyTempRoot, "route-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var ui = new Interface(folder, term);
                Start(ui, boarder);
                for (int step = 0; step < 200 && !ui.S.Complete; step++)
                {
                    if (ui.Active) ui.Key("F");
                    else if (ui.S.Pending == "exam") VerifyExam(ui);
                    else if (ui.S.Pending == "result") Select(ui, "离开考场");
                    else if (ui.S.Pending == "night") Select(ui, "睡 8.5 小时");
                    else if (ui.S.Pending == "finish") Select(ui, "查看九月月报");
                    else
                    {
                        Check(ui.Game.Plot != null, "unexpected decision");
                        Select(ui, ui.Game.Plot.A);
                    }
                }
                VerifyReport(ui, boarder);
            }
            finally
            {
                foreach (string name in new[] { "morning.json", "manual.json" })
                {
                    File.Delete(Path.Combine(folder, name));
                    File.Delete(Path.Combine(folder, name + ".bak"));
                }
                Directory.Delete(folder);
            }
        }

        static void Start(Interface ui, bool boarder)
        {
            Select(ui, "新学期");
            ui.Setup.Seed = 1234;
            if (boarder) Select(ui, "入学方式");
            Select(ui, "家庭与个性");
            Select(ui, "去学校报到");
            Check(ui.Active && ui.S.Profile.Boarder == boarder && ui.S.CurrentZone == "校门", "registration");

            var view = new ViewState();
            view.Rebuild(ui);
            for (int i = 0; i < 10; i++) view.Walk(ui, 0, 1, 0, 0, .1, false);
            Check(ui.Near?.Action == "report", "welcome desk");
            ui.Key("E");
            Check(ui.S.Pending == "day" && ui.Game.Minute == 460, "check-in");
            Select(ui, "选窗边");
            Check(ui.Active && ui.S.Registered && ui.S.CurrentZone == "教室", "seat choice");
            ui.Key("Tab");
            Select(ui, "街区");
            Check(ui.S.CurrentZone == "街区", "street");
            ui.Key("Tab");
            Select(ui, boarder ? "宿舍 " : "家 ");
            view.Rebuild(ui);
            Check(view.Scene.Room && ui.Zone == (boarder ? "宿舍" : "家"), "residence");
            ui.Key("C");
            Check(ui.Current?.Title == "同学录", "classmates");
            ui.Key("Esc");
            Check(ui.Active, "resume");
        }

        static void VerifyExam(Interface ui)
        {
            Check(ui.Game.Day == 27 && ui.S.Exam.Minutes == 45, "exam start");
            Select(ui, "C ");
            ui.Key("F5");
            var saved = SaveStore.Encode(ui.S);
            var previous = ui.Game;
            Select(ui, "A ");
            Check(ui.S.Exam.Draft[0] == 1 && ui.S.Exam.Minutes == 41, "changed draft");
            ui.Key("F9");
            Select(ui, "读取手动存档");
            // Load catches disk errors. A successful return alone cannot prove restoration.
            Check(ui.Game != previous && saved.SequenceEqual(SaveStore.Encode(ui.S)), "manual reload");
            var exam = ui.S.Exam;
            Check(exam.Draft[0] == 3 && exam.Card[0] == 0 && exam.Minutes == 43, "restored draft");
            Select(ui, "涂卡");
            Check(exam.Card[0] == 3 && exam.Index == 1 && exam.Minutes == 42, "answer sheet");
            Select(ui, "答题策略与交卷");
            Select(ui, "先易后难");
            Check(ui.S.Pending == "result" && exam.Score >= 0 && ui.Game.Minute == 585, "exam result");
        }

        static void VerifyReport(Interface ui, bool boarder)
        {
            var state = ui.S;
            Check(state.Complete && ui.Game.Day == 30 && state.DaysRested == 29, "month end");
            Check(state.RandomCount == 15 && Enumerable.Range(1, 30).All(d => state.Flags.Contains("d" + d)),
                "missing events");
            Check(state.Profile.Boarder == boarder && state.Flags.Contains(boarder ? "familyDorm" : "familyHome"),
                "family route");
            Check(ui.Current?.Body == ui.Game.Summary() && state.Exam.Score >= 0, "monthly report");
            var saved = SaveStore.Encode(state);
            Select(ui, "回标题");
            Select(ui, "继续上次的进度");
            Check(ui.S != null && ui.S != state && saved.SequenceEqual(SaveStore.Encode(ui.S))
                && ui.Current?.Body == ui.Game.Summary(), "month-end autosave");
        }

        static void Select(Interface ui, string prefix)
        {
            var choice = ui.Current?.Choices.SingleOrDefault(c => c.Text.StartsWith(prefix, StringComparison.Ordinal));
            Check(choice != null, "missing menu choice " + prefix);
            choice.Run();
        }

        static void Check(bool ok, string stage)
        {
            if (!ok) throw new InvalidOperationException("Route verification failed at " + stage);
        }
    }
}
