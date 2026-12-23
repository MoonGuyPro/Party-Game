using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PartyGame
{
    public enum FamiliadaStage { Ready, PickTeam, Playing, Done }
    public enum FamiliadaResult { None, Correct, AlreadyShown, Wrong }

    /// <summary>One question: teams answer in turns, three wrong answers pass the question on.</summary>
    public class FamiliadaGame
    {
        public FamiliadaQuestion Question { get; }
        public FamiliadaStage Stage { get; private set; } = FamiliadaStage.Ready;
        public int Team { get; private set; } = -1;
        public int Errors { get; private set; }
        public int ErrorLimit => passed ? nextTeamErrors : firstTeamErrors;
        public int Found { get; private set; }
        public FamiliadaResult Last { get; private set; }
        public string LastText { get; private set; } = "";

        readonly bool[] shown;
        readonly List<int> order;
        readonly HashSet<int> outOfGame = new();
        readonly int firstTeamErrors, nextTeamErrors;
        bool passed;

        public FamiliadaGame(FamiliadaQuestion question, IEnumerable<int> teamOrder, int firstTeamErrors, int nextTeamErrors)
        {
            Question = question;
            order = new List<int>(teamOrder);
            shown = new bool[question.answers.Length];
            this.firstTeamErrors = Mathf.Max(1, firstTeamErrors);
            this.nextTeamErrors = Mathf.Max(1, nextTeamErrors);
        }

        public bool IsShown(int answer) => shown[answer];
        public bool IsOut(int team) => outOfGame.Contains(team);

        public bool Start()
        {
            if (Stage != FamiliadaStage.Ready) return false;
            Stage = FamiliadaStage.PickTeam;
            return true;
        }

        public bool PickTeam(int team)
        {
            if (Stage != FamiliadaStage.PickTeam || !order.Contains(team)) return false;
            Team = team;
            Stage = FamiliadaStage.Playing;
            return true;
        }

        public bool Answer(string text)
        {
            if (Stage != FamiliadaStage.Playing || string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim();
            int i = AnswerMatcher.Find(Question.answers, text, shown);
            if (i >= 0 && !shown[i]) return Reveal(i);
            LastText = text;
            if (i >= 0) { Last = FamiliadaResult.AlreadyShown; return true; }
            Last = FamiliadaResult.Wrong;
            Errors++;
            if (Errors >= ErrorLimit) PassOn();
            return true;
        }

        /// <summary>Shows an answer as guessed; also used by the host when the game did not recognise it.</summary>
        public bool Reveal(int answer)
        {
            if (Stage != FamiliadaStage.Playing || answer < 0 || answer >= shown.Length || shown[answer]) return false;
            shown[answer] = true;
            Found++;
            Last = FamiliadaResult.Correct;
            LastText = Question.answers[answer].text;
            if (Found == shown.Length) Stage = FamiliadaStage.Done;
            return true;
        }

        public bool UndoError()
        {
            if (Stage != FamiliadaStage.Playing || Errors == 0) return false;
            Errors--;
            Last = FamiliadaResult.None;
            return true;
        }

        public bool Finish()
        {
            if (Stage is not (FamiliadaStage.PickTeam or FamiliadaStage.Playing)) return false;
            Stage = FamiliadaStage.Done;
            return true;
        }

        void PassOn()
        {
            outOfGame.Add(Team);
            int at = order.IndexOf(Team);
            for (int k = 1; k < order.Count; k++)
            {
                int next = order[(at + k) % order.Count];
                if (outOfGame.Contains(next)) continue;
                Team = next;
                Errors = 0;
                passed = true;
                return;
            }
            Stage = FamiliadaStage.Done;
        }
    }

    /// <summary>Compares typed answers with the board, forgiving Polish spelling mistakes, missing accents and endings.</summary>
    public static class AnswerMatcher
    {
        static readonly HashSet<string> filler = new()
        {
            "a", "i", "w", "f", "z", "ze", "na", "do", "po", "od", "o", "u", "to", "ten", "ta", "te", "sie", "mi", "mnie", "ci", "sobie",
            "jak", "ale", "ja", "bi", "bim", "bis", "ciekafe", "cos", "jakis", "jakas", "jest", "za", "no", "tak", "juz", "moj", "sfoj", "tfoj"
        };

        const float Needed = 0.62f;

        /// <summary>Index of the best matching answer or -1. Hidden answers win ties with the ones already shown.</summary>
        public static int Find(FamiliadaAnswer[] answers, string typed, bool[] shown = null)
        {
            int best = -1;
            float bestScore = Needed;
            for (int i = 0; i < answers.Length; i++)
            {
                float score = Score(answers[i].text, typed);
                if (answers[i].also != null) foreach (var a in answers[i].also) score = Mathf.Max(score, Score(a, typed));
                if (shown != null && shown[i]) score -= 0.001f;
                if (score <= bestScore) continue;
                bestScore = score;
                best = i;
            }
            return best;
        }

        /// <summary>0–1: how well the typed text says the same as the expected one.</summary>
        public static float Score(string expected, string typed)
        {
            var e = Words(expected);
            var t = Words(typed);
            if (e.Count == 0 || t.Count == 0) return 0f;
            string ej = string.Concat(e), tj = string.Concat(t);
            if (ej == tj) return 1f;

            // Written together or split differently ("dresscode" / "dress code")
            float whole = SameWord(ej, tj) ? 0.95f : 0f;

            float expectedLength = 0, typedLength = 0, matched = 0;
            foreach (var w in t) typedLength += w.Length;
            var left = new List<string>(t);
            float typedMatched = 0;
            foreach (var w in e)
            {
                expectedLength += w.Length;
                int k = left.FindIndex(x => x == w);
                if (k < 0) k = left.FindIndex(x => SameWord(w, x));
                int group = k < 0 ? FamiliadaSynonyms.GroupOf(w) : -1;
                if (group >= 0) k = left.FindIndex(x => FamiliadaSynonyms.GroupOf(x) == group);
                if (k < 0) continue;
                matched += w.Length;
                typedMatched += left[k].Length;
                left.RemoveAt(k);
            }
            float covered = matched / expectedLength, relevant = typedMatched / typedLength;
            // Most of the answer has to be there; extra words are forgiven more easily
            float score = covered < Needed || relevant < 0.4f ? 0f : 0.99f * (0.8f * covered + 0.2f * relevant);
            return Mathf.Max(whole, score);
        }

        static List<string> Words(string text)
        {
            var words = new List<string>();
            foreach (var w in Fold(text).Split(' ', StringSplitOptions.RemoveEmptyEntries)) words.Add(w);
            var strong = words.FindAll(w => !filler.Contains(w) && !FamiliadaSynonyms.IsWeak(w));
            return strong.Count > 0 ? strong : words;
        }

        /// <summary>Lower case, no accents, letters that sound alike in Polish made the same (ó/u, rz/ż, ch/h, w/f...).</summary>
        public static string Fold(string text)
        {
            var sb = new StringBuilder(text.Length);
            foreach (char ch in text.ToLowerInvariant())
            {
                sb.Append(ch switch
                {
                    'ą' => 'a', 'ć' => 'c', 'ę' => 'e', 'ł' => 'l', 'ń' => 'n', 'ó' => 'u', 'ś' => 's', 'ź' => 'z', 'ż' => 'z',
                    'y' => 'i', 'w' => 'f', 'v' => 'f',
                    _ => char.IsLetterOrDigit(ch) ? ch : ' ',
                });
            }
            sb.Replace("ch", "h").Replace("rz", "z").Replace("sz", "s").Replace("cz", "c").Replace("ks", "x");
            // Double letters count once
            var result = new StringBuilder(sb.Length);
            foreach (char ch in sb.ToString())
                if (result.Length == 0 || ch == ' ' || char.IsDigit(ch) || result[result.Length - 1] != ch) result.Append(ch);
            return result.ToString();
        }

        /// <summary>Same word despite a typo or a different ending.</summary>
        static bool SameWord(string a, string b)
        {
            if (a == b) return true;
            int max = Mathf.Max(a.Length, b.Length), min = Mathf.Min(a.Length, b.Length);
            if (min < 3 || char.IsDigit(a[0]) || char.IsDigit(b[0])) return false;
            int prefix = 0;
            while (prefix < min && a[prefix] == b[prefix]) prefix++;
            if (prefix >= 4 && prefix >= max * 0.62f) return true;
            if (min < 4) return false;
            // In short words a changed letter usually makes another word (krew / krem), a missing or swapped one is a typo
            if (max <= 4) return a.Length == b.Length && IsSwap(a, b);
            int allowed = max <= 6 ? 1 : max <= 9 ? 2 : 3;
            int distance = Distance(a, b);
            return distance <= allowed && (distance <= 1 || a[0] == b[0]); // różowa / brązowa are not typos
        }

        static bool IsSwap(string a, string b)
        {
            for (int i = 0; i + 1 < a.Length; i++)
                if (a[i] != b[i])
                    return a[i] == b[i + 1] && a[i + 1] == b[i] && string.CompareOrdinal(a, i + 2, b, i + 2, a.Length) == 0;
            return false;
        }

        // Edits needed to turn a into b; swapping two neighbouring letters counts as one
        static int Distance(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Mathf.Min(Mathf.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) d[i, j] = Mathf.Min(d[i, j], d[i - 2, j - 2] + 1);
            }
            return d[a.Length, b.Length];
        }
    }
}
