using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The pause and the end of a run.</summary>
    public sealed partial class Hud
    {
        readonly Text[] scores = new Text[4];
        Text again,
            back;
        Forged endPart,
            endBar;

        // ---------- Paused ----------
        void MakePause()
        {
            pause = MakePanel("Paused", 12);
            Ui.Title("Title", pause, 50, Ui.White, text: "Paused");
            atStake = Ui.Words("At stake", pause, 16, Ui.Soft);
            lit.Add(
                Ui.Press(
                        "Carry on",
                        pause,
                        "Carry on",
                        true,
                        28,
                        62,
                        () =>
                        {
                            session.Resume();
                            ShowPage();
                        }
                    )
                    .GetComponent<Forged>()
            );
            Ui.Press("Leave", pause, "Leave the run", false, 16, 48, session.ShowMenu);
        }

        // ---------- The end ----------
        void MakeEnd()
        {
            end = MakePanel("End", 12);
            endTitle = Ui.Title("Title", end, 64, Ui.White);
            endPay = Ui.Words("Pay", end, 22, Ui.Ink, true);
            var part = Ui.Group("Part", end);
            Ui.Tall(part, 16);
            endPart = Ui.Track("Bar", part, Ui.Ink).Fill();
            endGain = Ui.Words("Gain", end, 17, Ui.Gold, true);
            endBar = MakeBar(end);
            string[] scoreNames = { "Enemies cut on the run", "Blows parried or dodged", "Combos landed", "Hits taken" };
            var table = Ui.Group("Scores", end);
            Ui.Stack(table, 0, 0, 0, 0);
            for (int i = 0; i < 4; i++)
            {
                var line = Ui.Group(scoreNames[i], table);
                Ui.Tall(line, 32);
                Ui.Block("Rule", line, Ui.Line).Row(0, 1);
                Ui.Words("Name", line, 16, Ui.Soft, false, TextAnchor.MiddleLeft, scoreNames[i]).Fill();
                scores[i] = Ui.Words("Value", line, 17, Ui.Ink, true, TextAnchor.MiddleRight).Fill();
            }
            endWords = Ui.Words("Words", end, 16, Ui.Ink);
            again = Ui.Press(
                    "Again",
                    end,
                    "",
                    true,
                    28,
                    62,
                    () =>
                    {
                        if (session.Run.Mode == Mode.Win)
                            session.GoDeeper();
                        else
                            session.StartRun();
                    }
                )
                .GetComponentInChildren<Text>();
            lit.Add(again.GetComponentInParent<Forged>());
            back = Ui.Press(
                    "Back",
                    end,
                    "",
                    false,
                    16,
                    48,
                    () =>
                    {
                        if (session.Run.Mode == Mode.Win)
                            session.Bank();
                        else
                        {
                            session.ShowMenu();
                            if (session.Save.Points > 0)
                                session.ShowHunter();
                        }
                    }
                )
                .GetComponentInChildren<Text>();
        }

        void ShowEndPage()
        {
            var r = session.Run;
            bool won = r.Mode == Mode.Win;
            var words = new EndWords(r, session.Gain, session.Save);
            endTitle.text = words.Title;
            endPay.text = words.Pay;
            endPay.color = won ? Ui.Gold : Ui.Ink;
            endWords.text = words.Story;
            endPart.Light = won ? Ui.Gold : Ui.Red;
            endPart.Part = won ? r.BasePay / (float)r.Gate.Worth : (float)(r.You.D / r.Course.End);
            endGain.text = words.Gained;
            endBar.Part = (float)session.Sheet.LevelPart;
            scores[0].text = $"{r.Tally.Cuts} of {r.Course.Crowd}";
            scores[1].text = $"{r.Tally.Answered} of {r.Tally.Blows}";
            scores[2].text = r.Tally.Combos.ToString();
            scores[3].text = r.Tally.Hits.ToString();
            again.text = won ? $"Go deeper for {words.NextPayTimes}×" : "Run again";
            back.text =
                won ? $"Bank {r.Pot} coins"
                : session.Save.Points > 0 ? "Spend your points"
                : "Back to the menu";
        }

        void ShowPausePage()
        {
            int pot = session.Run.Pot;
            atStake.text =
                pot > 0
                    ? $"Leave now and you lose the {pot} coins you have at stake."
                    : $"Gate {session.Run.Gate.Name}. A run you leave pays nothing.";
        }
    }
}
