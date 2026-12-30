using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PartyGame
{
    /// <summary>Full-screen The Floor duel: the photo in the middle, a clock for each team at the sides.</summary>
    public class FloorView : FullScreenView
    {
        static readonly Color Green = new(0.18f, 0.58f, 0.28f);
        static readonly Color Grey = new(0.28f, 0.28f, 0.33f);

        TurnManager turns;
        readonly Dictionary<string, Texture2D> loaded = new();

        void Awake() => turns = FindAnyObjectByType<TurnManager>();

        void OnDestroy() => Keep(null, null);

        void Update()
        {
            var d = turns != null ? turns.FloorDuel : null;
            Keep(d?.Photo, d?.Upcoming);
        }

        // Only the current and the next photo stay in memory
        void Keep(string photo, string next)
        {
            if (loaded.Count > 0)
                foreach (var path in new List<string>(loaded.Keys))
                    if (path != photo && path != next)
                    {
                        if (loaded[path] != null) Destroy(loaded[path]);
                        loaded.Remove(path);
                    }
            Load(photo);
            Load(next);
        }

        void Load(string path)
        {
            if (path == null || loaded.ContainsKey(path)) return;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            try
            {
                if (tex.LoadImage(File.ReadAllBytes(path), true)) { loaded[path] = tex; return; }
            }
            catch (IOException e) { Debug.LogWarning($"[FloorView] {path}: {e.Message}"); }
            Destroy(tex);
            loaded[path] = null;
        }

        void OnGUI()
        {
            var d = turns != null ? turns.FloorDuel : null;
            if (d == null || DebugConsole.TakesEvent) return;
            GUI.depth = -5; // over the HUD, under the QR code panel
            BeginLayout();

            float w = Width;
            Fill(new Rect(0, 0, w, 1080), new Color(0.06f, 0.05f, 0.1f));
            Fill(new Rect(0, 0, w, 96), new Color(0, 0, 0, 0.45f));
            Label(new Rect(40, 14, 600, 70), "<color=#FF9A4A>THE FLOOR</color>", 52, TextAnchor.MiddleLeft, true);
            Label(new Rect(w - 640, 14, 600, 70), turns.FloorTopic, 44, TextAnchor.MiddleRight, true);

            const float side = 300f;
            DrawTeam(d, 0, new Rect(30, 120, side, 400));
            DrawTeam(d, 1, new Rect(w - 30 - side, 120, side, 400));

            var photo = new Rect(side + 60, 116, w - 2 * (side + 60), 720);
            var below = new Rect(photo.x, 850, photo.width, 60);
            var buttons = new Rect(photo.x, 930, photo.width, 110);

            if (d.Stage == FloorStage.Ready)
            {
                Label(new Rect(photo.x, 300, photo.width, 60), $"Zaczyna {TeamName(d.Team)}", 48, TextAnchor.MiddleCenter, true);
                Label(new Rect(photo.x, 370, photo.width, 50), "Zgadliście? Kliknijcie ZGADLIŚMY na telefonie.", 32, TextAnchor.MiddleCenter);
                Label(new Rect(photo.x, 415, photo.width, 50), "Wtedy wasz czas staje, a rusza przeciwnikom.", 32, TextAnchor.MiddleCenter);
                if (Button(new Rect(photo.center.x - 230, 520, 460, 130), "START (Spacja)", Green, 48)) turns.FloorStart();
                return;
            }

            Fill(photo, new Color(0, 0, 0, 0.5f));
            if (loaded.TryGetValue(d.Photo, out var tex) && tex != null) GUI.DrawTexture(Px(photo), tex, ScaleMode.ScaleToFit);
            else Label(photo, "Nie udało się wczytać zdjęcia — PAS", 36, TextAnchor.MiddleCenter);

            if (d.Stage == FloorStage.Done)
            {
                FitLabel(below, $"To: {d.Answer}", 44, TextAnchor.MiddleCenter);
                int gain = turns.AwardTeam >= 0 ? turns.Teams[turns.AwardTeam].lastGain : 0;
                FitLabel(new Rect(buttons.x, buttons.y, buttons.width - 460, buttons.height), $"Wygrywa {TeamName(d.Winner)}: +{gain} pkt", 48, TextAnchor.MiddleCenter);
                if (Button(new Rect(buttons.xMax - 440, buttons.y + 10, 440, 90), "NASTĘPNA RUNDA (Spacja)", Green)) turns.FinishCommonRound();
                return;
            }

            if (d.Passing) FitLabel(below, $"<color=#FF7C7C>PAS — to: {d.Answer}</color>", 44, TextAnchor.MiddleCenter);
            else if (d.PreviousAnswer != null)
                FitLabel(below, $"<color=#99A0C0>Poprzednie zdjęcie:</color> <color={(d.PreviousGuessed ? "#7CFF7C" : "#FF7C7C")}>{d.PreviousAnswer}</color>", 34, TextAnchor.MiddleCenter);
            float bw = (buttons.width - 20) / 2f;
            if (Button(new Rect(buttons.x, buttons.y, bw, 100), "DOBRZE (Spacja)", d.Passing ? Grey : Green, 40)) turns.FloorCorrect(d.Number);
            if (Button(new Rect(buttons.x + bw + 20, buttons.y, bw, 100), "PAS (P)", d.Passing ? Grey : new Color(0.65f, 0.22f, 0.2f), 40)) turns.FloorPass(d.Number);
        }

        string TeamName(int team) => $"<color=#{ColorUtility.ToHtmlStringRGB(turns.Config.teams[team].color)}>{turns.Config.teams[team].name}</color>";

        void DrawTeam(FloorDuel d, int player, Rect r)
        {
            int team = d.Players[player];
            bool active = d.Stage != FloorStage.Done && d.Team == team;
            var color = turns.Config.teams[team].color;
            Fill(r, active ? color : new Color(0.2f, 0.2f, 0.25f));
            Fill(new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - 16), active ? color * 0.35f + new Color(0, 0, 0, 0.65f) : new Color(0.1f, 0.1f, 0.13f));
            FitLabel(new Rect(r.x + 20, r.y + 24, r.width - 40, 60), TeamName(team), 44, TextAnchor.MiddleCenter);
            float left = d.TimeLeft(player);
            string clock = left > 0f && left < 10f ? left.ToString("0.0") : Mathf.CeilToInt(left).ToString();
            Label(new Rect(r.x, r.y + 110, r.width, 170), left <= 10f ? $"<color=#FF5A5A>{clock}</color>" : clock, 130, TextAnchor.MiddleCenter, true);
            string state = d.Stage == FloorStage.Done ? (d.Winner == team ? "WYGRANA" : "KONIEC CZASU") : active ? "ZGADUJE" : "czeka";
            FitLabel(new Rect(r.x + 20, r.y + 310, r.width - 40, 50), state, 32, TextAnchor.MiddleCenter);
        }
    }
}
