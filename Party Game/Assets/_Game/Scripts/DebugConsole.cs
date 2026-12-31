using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PartyGame
{
    /// <summary>Debug console (~): a number moves the pawn, a category name starts that category at once.</summary>
    public class DebugConsole : FullScreenView
    {
        public static bool Open { get; private set; }
        static int closedFrame = -10;
        /// <summary>True while keys belong to the console, also right after closing it with Enter.</summary>
        public static bool Blocked => Open || Time.frameCount <= closedFrame + 1;
        /// <summary>For other OnGUI code: skip this event, it was typed into the console.</summary>
        public static bool TakesEvent => Blocked && Event.current.isKey;

        TurnManager turns;
        string line = "", last = "", message = "";

        void Awake() => turns = FindAnyObjectByType<TurnManager>();

        void OnEnable()
        {
            Open = false;
            closedFrame = -10;
            if (Keyboard.current != null) Keyboard.current.onTextInput += OnText;
        }

        void OnDisable()
        {
            Open = false;
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnText;
        }

        void OnText(char ch)
        {
            if (Open && !char.IsControl(ch) && ch != '`' && ch != '~' && line.Length < 40) line += ch;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || turns == null) return;
            if (kb.backquoteKey.wasPressedThisFrame)
            {
                if (Open) Close();
                else { Open = true; line = message = ""; }
                return;
            }
            if (!Open) return;
            if (kb.escapeKey.wasPressedThisFrame) { Close(); return; }
            if (kb.backspaceKey.wasPressedThisFrame && line.Length > 0) line = line.Substring(0, line.Length - 1);
            if (kb.upArrowKey.wasPressedThisFrame) line = last;
            if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && line.Trim().Length > 0)
            {
                last = line.Trim();
                message = turns.DebugCommand(last);
                line = "";
                if (message == null) Close();
            }
        }

        static void Close()
        {
            Open = false;
            closedFrame = Time.frameCount;
        }

        void OnGUI()
        {
            if (!Open || turns == null || turns.Board == null || turns.Board.Data == null) return;
            GUI.depth = -20; // over everything
            BeginLayout();
            float w = Width;
            Fill(new Rect(0, 0, w, 214), new Color(0.05f, 0.05f, 0.08f, 0.96f));
            Fill(new Rect(0, 210, w, 4), new Color(0.8f, 0.2f, 0.2f));
            string shown = line.Replace("<", "").Replace(">", "");
            Label(new Rect(30, 10, w - 60, 60), $"<color=#FF7C7C>DEBUG ></color> {shown}_", 38, TextAnchor.MiddleLeft, true);
            FitLabel(new Rect(30, 70, w - 60, 34), string.IsNullOrEmpty(message)
                ? "<color=#99A0C0>Enter — wykonaj   ·   ↑ — poprzednia komenda   ·   ~ / Esc — zamknij   ·   liczba — ruch o tyle pól   ·   podsumowanie   ·   statystyki   ·   pytania   ·   nowe pytania</color>"
                : $"<color=#FFD24A>{message}</color>", 22, TextAnchor.MiddleLeft);
            FitLabel(new Rect(30, 112, w - 60, 40), "Wspólne: " + string.Join(", ", turns.DebugCommonNames()), 24, TextAnchor.MiddleLeft);
            FitLabel(new Rect(30, 158, w - 60, 40), "Drużyny: " + string.Join(", ", turns.DebugTeamNames()), 24, TextAnchor.MiddleLeft);
        }
    }
}
