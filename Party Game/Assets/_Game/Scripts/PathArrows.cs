using UnityEngine;
using UnityEngine.InputSystem;

namespace PartyGame
{
    public enum ArrowDir { Left, Right, Up, Down }

    // Maps fork options to arrow keys by their on-screen direction from the fork tile
    public static class PathArrows
    {
        public static ArrowDir[] Assign(TurnManager turns, Camera cam)
        {
            var options = turns.PathOptions;
            if (options == null) return null;
            var result = new ArrowDir[options.Length];
            if (cam == null)
            {
                for (int i = 0; i < options.Length; i++) result[i] = (ArrowDir)Mathf.Min(i, 3);
                return result;
            }

            Vector2 origin = cam.WorldToScreenPoint(turns.Board.GetTileTop(turns.Pawns[turns.ActiveTeam].TileId));
            var dirs = new Vector2[options.Length];
            for (int i = 0; i < options.Length; i++)
                dirs[i] = (Vector2)cam.WorldToScreenPoint(turns.Board.GetTileTop(options[i])) - origin;

            // Give each option the arrow closest to its on-screen direction,
            // trying every assignment so two options never share an arrow
            int n = Mathf.Min(options.Length, 4);
            var current = new int[n];
            var best = new int[n];
            float bestScore = float.MinValue;
            var used = new bool[4];

            void Search(int i, float score)
            {
                if (i == n)
                {
                    if (score > bestScore) { bestScore = score; System.Array.Copy(current, best, n); }
                    return;
                }
                for (int a = 0; a < 4; a++)
                {
                    if (used[a]) continue;
                    used[a] = true;
                    current[i] = a;
                    Search(i + 1, score + Vector2.Dot(dirs[i].normalized, ToVector((ArrowDir)a)));
                    used[a] = false;
                }
            }
            Search(0, 0f);

            for (int i = 0; i < options.Length; i++) result[i] = i < n ? (ArrowDir)best[i] : ArrowDir.Down;
            return result;
        }

        public static Vector2 ToVector(ArrowDir d) => d switch
        {
            ArrowDir.Left => Vector2.left,
            ArrowDir.Right => Vector2.right,
            ArrowDir.Up => Vector2.up,
            _ => Vector2.down,
        };

        public static Key ToKey(ArrowDir d) => d switch
        {
            ArrowDir.Left => Key.LeftArrow,
            ArrowDir.Right => Key.RightArrow,
            ArrowDir.Up => Key.UpArrow,
            _ => Key.DownArrow,
        };

        public static string ToSymbol(ArrowDir d) => d switch
        {
            ArrowDir.Left => "←",
            ArrowDir.Right => "→",
            ArrowDir.Up => "↑",
            _ => "↓",
        };
    }
}
