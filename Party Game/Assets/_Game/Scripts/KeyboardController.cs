using UnityEngine;
using UnityEngine.InputSystem;

namespace PartyGame
{
    public class KeyboardController : MonoBehaviour
    {
        [SerializeField] TurnManager turns;
        [SerializeField] CameraRig cameraRig;

        static readonly Key[] DigitKeys = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
        static readonly Key[] NumpadKeys = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5 };

        void Awake()
        {
            if (turns == null) turns = FindAnyObjectByType<TurnManager>();
            if (cameraRig == null) cameraRig = FindAnyObjectByType<CameraRig>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || turns == null) return;

            if (cameraRig != null)
            {
                if (kb.tabKey.wasPressedThisFrame)
                {
                    cameraRig.Overview = !cameraRig.Overview;
                    cameraRig.ResetZoom();
                }
                var mouse = Mouse.current;
                if (mouse != null) cameraRig.ZoomBy(mouse.scroll.ReadValue().y);
                if (kb.fKey.wasPressedThisFrame) cameraRig.ResetPan();
                var pan = new Vector2(
                    (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f),
                    (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f));
                if (pan != Vector2.zero) cameraRig.Pan(pan.normalized, kb.shiftKey.isPressed ? 2.5f : 1f);
            }

            if (kb.numpadPlusKey.wasPressedThisFrame || kb.equalsKey.wasPressedThisFrame)
                turns.AdjustChips(turns.ActiveTeam, turns.Config.gameMasterAdjustStep);
            if (kb.numpadMinusKey.wasPressedThisFrame || kb.minusKey.wasPressedThisFrame)
                turns.AdjustChips(turns.ActiveTeam, -turns.Config.gameMasterAdjustStep);

            switch (turns.Phase)
            {
                case TurnPhase.WaitingForRoll:
                    if (kb.spaceKey.wasPressedThisFrame) turns.RequestRoll();
                    break;

                case TurnPhase.ChoosingPath:
                    var arrows = PathArrows.Assign(turns, Camera.main);
                    if (arrows == null) break;
                    for (int i = 0; i < arrows.Length; i++)
                        if (kb[PathArrows.ToKey(arrows[i])].wasPressedThisFrame) { turns.ChoosePath(i); break; }
                    break;

                case TurnPhase.CrownOffer:
                    if (Pressed(kb, Key.T, Key.Y, Key.Enter, Key.NumpadEnter)) turns.BuyCrown(true);
                    if (Pressed(kb, Key.N, Key.Escape)) turns.BuyCrown(false);
                    break;

                case TurnPhase.Landed:
                    if (turns.LandedNeedsResult)
                    {
                        for (int i = 0; i <= Mathf.Min(5, turns.Config.maxCorrectAnswersPlaceholder); i++)
                            if (kb[DigitKeys[i]].wasPressedThisFrame || kb[NumpadKeys[i]].wasPressedThisFrame)
                                turns.SubmitCategoryResult(i);
                    }
                    else if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.EndTurn();
                    break;

                case TurnPhase.Settled:
                    if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.EndTurn();
                    break;
            }
        }

        static bool Pressed(Keyboard kb, params Key[] keys)
        {
            foreach (var k in keys) if (kb[k].wasPressedThisFrame) return true;
            return false;
        }
    }
}
