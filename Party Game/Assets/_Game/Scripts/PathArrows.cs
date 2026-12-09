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

            if (options.Length == 2)
            {
                Vector2 diff = dirs[1] - dirs[0];
                bool horizontal = Mathf.Abs(diff.x) >= Mathf.Abs(diff.y);
                bool firstIsLowerAxis = horizontal ? diff.x > 0 : diff.y > 0;
                result[0] = horizontal ? (firstIsLowerAxis ? ArrowDir.Left : ArrowDir.Right) : (firstIsLowerAxis ? ArrowDir.Down : ArrowDir.Up);
                result[1] = horizontal ? (firstIsLowerAxis ? ArrowDir.Right : ArrowDir.Left) : (firstIsLowerAxis ? ArrowDir.Up : ArrowDir.Down);
                return result;
            }

            var used = new bool[4];
            for (int i = 0; i < options.Length; i++)
            {
                int best = -1;
                float bestDot = float.MinValue;
                for (int a = 0; a < 4; a++)
                {
                    if (used[a]) continue;
                    float dot = Vector2.Dot(dirs[i].normalized, ToVector((ArrowDir)a));
                    if (dot > bestDot) { bestDot = dot; best = a; }
                }
                if (best < 0) best = 0;
                used[best] = true;
                result[i] = (ArrowDir)best;
            }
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
