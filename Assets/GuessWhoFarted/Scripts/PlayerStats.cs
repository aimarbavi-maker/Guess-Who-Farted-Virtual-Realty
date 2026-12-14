using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>Personal stats saved on the device, shown on the lobby start card. Written with ChatGPT's help.</summary>
    public static class PlayerStats
    {
        static int Get(string name) => PlayerPrefs.GetInt("Stat_" + name, 0);

        static void Add(string name) => PlayerPrefs.SetInt("Stat_" + name, Get(name) + 1);

        public static void ClassEnded(MatchResult result)
        {
            Add("ClassesPlayed");
            if (Session.Role == PlayerRole.Student &&
                (result == MatchResult.StudentsWinGas || result == MatchResult.StudentsWinFired))
                Add("WinsAsStudent");
            else if (Session.Role == PlayerRole.Teacher &&
                     (result == MatchResult.TeacherWinsTime || result == MatchResult.TeacherWinsTasks))
                Add("WinsAsTeacher");
            PlayerPrefs.Save();
        }

        public static void LimbRipped()
        {
            if (Session.Role == PlayerRole.Teacher) Add("LimbsRipped");
        }

        public static void KnockOut(bool isPlayer)
        {
            if (isPlayer)
            {
                Add("TimesKnockedOut");
                PlayerPrefs.Save();
            }
            else if (Session.Role == PlayerRole.Teacher) Add("KnockOuts");
        }

        public static string Summary() =>
            $"Classes {Get("ClassesPlayed")}   Secrets {SecretCollectible.CollectedCount}/{SecretCollectible.Total}\n" +
            $"Wins: student {Get("WinsAsStudent")}, teacher {Get("WinsAsTeacher")}\n" +
            $"Ripped {Get("LimbsRipped")}   KOs {Get("KnockOuts")}   Got KO {Get("TimesKnockedOut")}";
    }
}
