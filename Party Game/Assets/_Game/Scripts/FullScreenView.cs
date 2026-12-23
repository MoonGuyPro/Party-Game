using UnityEngine;

namespace PartyGame
{
    /// <summary>Drawing helpers for screens that cover the whole HUD. Coordinates are in 1/1080 of the screen height.</summary>
    public abstract class FullScreenView : MonoBehaviour
    {
        protected float s;
        GUIStyle text, bold;

        protected float Width => Screen.width / s;

        protected void BeginLayout()
        {
            s = Screen.height / 1080f;
            if (text != null) return;
            text = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset() };
            text.normal.textColor = Color.white;
            bold = new GUIStyle(text) { fontStyle = FontStyle.Bold };
        }

        protected Rect Px(Rect r) => new(r.x * s, r.y * s, r.width * s, r.height * s);

        protected void Fill(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(Px(r), Texture2D.whiteTexture);
            GUI.color = prev;
        }

        protected void Label(Rect r, string value, float size, TextAnchor anchor, bool strong = false)
        {
            var style = strong ? bold : text;
            style.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s));
            style.alignment = anchor;
            GUI.Label(Px(r), value, style);
        }

        /// <summary>Label whose font shrinks until the text fits in one line.</summary>
        protected void FitLabel(Rect r, string value, float size, TextAnchor anchor)
        {
            bold.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s));
            float width = bold.CalcSize(new GUIContent(value)).x;
            if (width > r.width * s) size *= r.width * s / width * 0.98f;
            Label(r, value, size, anchor, true);
        }

        protected bool Button(Rect r, string caption, Color color, float size = 30)
        {
            Fill(r, r.Contains(Event.current.mousePosition / s) ? Color.Lerp(color, Color.white, 0.25f) : color);
            FitLabel(new Rect(r.x + 8, r.y, r.width - 16, r.height), caption, size, TextAnchor.MiddleCenter);
            return GUI.Button(Px(r), GUIContent.none, GUIStyle.none);
        }
    }
}
