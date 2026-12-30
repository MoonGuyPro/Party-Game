using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PartyGame
{
    public enum FloorStage { Ready, Running, Done }

    /// <summary>The Floor on photos: each team has its own clock, which runs only while that team is guessing.</summary>
    public class FloorDuel
    {
        /// <summary>Photos of a topic lie in StreamingAssets/TheFloor/(topic); the file name is the answer.</summary>
        public static List<string> FindPhotos(string topic)
        {
            var photos = new List<string>();
            if (string.IsNullOrWhiteSpace(topic) || topic.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return photos;
            string folder = Path.Combine(Application.streamingAssetsPath, "TheFloor", topic);
            if (!Directory.Exists(folder)) return photos;
            foreach (var file in Directory.GetFiles(folder))
                if (Path.GetExtension(file).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png") photos.Add(file);
            return photos;
        }

        public FloorStage Stage { get; private set; } = FloorStage.Ready;
        public IReadOnlyList<int> Players => players;
        /// <summary>Team that is guessing now; at the end the one that ran out of time.</summary>
        public int Team => players[turn];
        public int Winner => Stage == FloorStage.Done ? players[1 - turn] : -1;
        public string Photo { get; private set; }
        /// <summary>The photo after this one, so the view can load it in advance.</summary>
        public string Upcoming { get; private set; }
        public string Answer => Path.GetFileNameWithoutExtension(Photo);
        public string PreviousAnswer { get; private set; }
        public bool PreviousGuessed { get; private set; }
        /// <summary>After a pass the answer is shown for a moment while the clock keeps running.</summary>
        public bool Passing => passLeft > 0f && Stage == FloorStage.Running;
        /// <summary>Counts answers, so a late tap from a phone cannot count for the next photo.</summary>
        public int Number { get; private set; }

        readonly int[] players;
        readonly float[] left;
        readonly float passSeconds;
        readonly Func<string> draw;
        int turn;
        float passLeft;

        public FloorDuel(int first, int second, float seconds, float passSeconds, Func<string> draw)
        {
            players = new[] { first, second };
            left = new[] { seconds, seconds };
            this.passSeconds = passSeconds;
            this.draw = draw;
            Photo = draw();
            Upcoming = draw();
        }

        public float TimeLeft(int player) => left[player];

        public bool Start()
        {
            if (Stage != FloorStage.Ready) return false;
            Stage = FloorStage.Running;
            return true;
        }

        /// <summary>Guessed: this clock stops and the other team gets the next photo.</summary>
        public bool Correct()
        {
            if (Stage != FloorStage.Running || Passing) return false;
            NextPhoto(true);
            turn = 1 - turn;
            return true;
        }

        public bool Pass()
        {
            if (Stage != FloorStage.Running || Passing) return false;
            passLeft = passSeconds;
            if (passLeft <= 0f) NextPhoto(false);
            return true;
        }

        /// <summary>Moves the running clock. Returns true when something other than the clock changed.</summary>
        public bool Tick(float seconds)
        {
            if (Stage != FloorStage.Running) return false;
            left[turn] -= seconds;
            if (left[turn] <= 0f)
            {
                left[turn] = 0f;
                passLeft = 0f;
                Stage = FloorStage.Done;
                return true;
            }
            if (passLeft <= 0f) return false;
            passLeft -= seconds;
            if (passLeft > 0f) return false;
            NextPhoto(false);
            return true;
        }

        void NextPhoto(bool guessed)
        {
            PreviousAnswer = Answer;
            PreviousGuessed = guessed;
            Photo = Upcoming;
            Upcoming = draw();
            Number++;
        }
    }
}
