using UnityEngine;

namespace PartyGame
{
    /// <summary>Announces over every category screen that the team has to speak English, and counts down to the start.</summary>
    public class EnglishView : FullScreenView
    {
        TurnManager turns;

        void Awake() => turns = FindAnyObjectByType<TurnManager>();

        void OnGUI()
        {
            int left = turns != null ? turns.EnglishLock : 0;
            if (left <= 0) return;
            GUI.depth = -6; // over the category screens, under the QR code panel
            BeginLayout();
            var team = turns.Config.teams[turns.ActiveTeam];
            var r = new Rect(Width / 2 - 520, 230, 1040, 350);
            Fill(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), new Color(1f, 0.82f, 0.29f));
            Fill(r, new Color(0.06f, 0.07f, 0.16f));
            FitLabel(new Rect(r.x + 30, r.y + 18, r.width - 60, 120), "<color=#FFD24A>PO ANGIELSKU!</color>", 96, TextAnchor.MiddleCenter);
            FitLabel(new Rect(r.x + 30, r.y + 146, r.width - 60, 56), $"<color=#{ColorUtility.ToHtmlStringRGB(team.color)}>{team.name}</color> w tej kategorii mówią TYLKO po angielsku", 38, TextAnchor.MiddleCenter);
            FitLabel(new Rect(r.x + 30, r.y + 220, r.width - 60, 100), $"Start możliwy za {left} s", 60, TextAnchor.MiddleCenter);
        }
    }
}
