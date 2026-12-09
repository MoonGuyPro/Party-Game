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

            if (kb.tabKey.wasPressedThisFrame && cameraRig != null) cameraRig.Overview = !cameraRig.Overview;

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
                    if (Pressed(kb, Key.Digit1, Key.Numpad1, Key.LeftArrow)) turns.ChoosePath(0);
                    if (Pressed(kb, Key.Digit2, Key.Numpad2, Key.RightArrow)) turns.ChoosePath(1);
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
