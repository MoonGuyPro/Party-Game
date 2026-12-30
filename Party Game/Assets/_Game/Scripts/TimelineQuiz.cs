using System;
using System.Collections.Generic;

namespace PartyGame
{
    /// <summary>Intro: only the first photo is known. Placing: a new photo waits for its place. Result: right or wrong. Done: the end.</summary>
    public enum QuizStage { Intro, Placing, Result, Done }

    /// <summary>One photo in play. The token names it for phones, so the address does not give the month away.</summary>
    public class QuizCard
    {
        public QuizEvent Event;
        public string Path;
        public readonly string Token = Guid.NewGuid().ToString("N");
    }

    /// <summary>Quiz 2026: the team puts a fixed number of events on a timeline.</summary>
    public class TimelineQuiz
    {
        public QuizStage Stage { get; private set; } = QuizStage.Intro;
        /// <summary>Events already on the timeline, from the earliest.</summary>
        public IReadOnlyList<QuizCard> Cards => cards;
        /// <summary>The photo being placed; after an answer the one that was just placed.</summary>
        public QuizCard Current { get; private set; }
        /// <summary>How many photos the team places in one game.</summary>
        public int Photos { get; }
        /// <summary>Photos answered so far, right or wrong.</summary>
        public int Placed => Correct + Wrong;
        public int Correct { get; private set; }
        public int Wrong { get; private set; }
        public bool LastCorrect { get; private set; }
        /// <summary>Counts steps, so a late tap from a phone cannot count for the next photo.</summary>
        public int Number { get; private set; }
        public int Slots => cards.Count + 1;

        readonly List<QuizCard> cards = new();
        readonly HashSet<int> months = new(); // each month appears at most once in a game
        readonly Func<HashSet<int>, QuizCard> draw;
        QuizCard next;

        /// <param name="draw">Gives a photo from a month that is not in the set, or null when there is none.</param>
        public TimelineQuiz(int photos, Func<HashSet<int>, QuizCard> draw)
        {
            Photos = photos;
            this.draw = draw;
            var first = Draw();
            if (first != null) cards.Add(first);
            next = Draw();
            if (next == null) Stage = QuizStage.Done;
        }

        QuizCard Draw()
        {
            var card = draw(months);
            if (card != null) months.Add(card.Event.month);
            return card;
        }

        /// <summary>Shows the next photo.</summary>
        public bool Next()
        {
            if (Stage is not (QuizStage.Intro or QuizStage.Result)) return false;
            Current = next;
            next = null;
            Stage = QuizStage.Placing;
            Number++;
            return true;
        }

        /// <summary>Puts the photo before card number slot (0 = before all of them). A wrong one is discarded.</summary>
        public bool Place(int slot)
        {
            if (Stage != QuizStage.Placing || slot < 0 || slot > cards.Count) return false;
            int month = Current.Event.month;
            LastCorrect = (slot == 0 || cards[slot - 1].Event.month < month) && (slot == cards.Count || cards[slot].Event.month > month);
            if (LastCorrect)
            {
                cards.Insert(slot, Current);
                Correct++;
            }
            else Wrong++;
            if (Placed < Photos) next = Draw();
            Stage = next != null ? QuizStage.Result : QuizStage.Done;
            Number++;
            return true;
        }
    }
}
