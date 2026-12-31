using UnityEngine;
using UnityEngine.InputSystem;

namespace PartyGame
{
    public class KeyboardController : MonoBehaviour
    {
        [SerializeField] TurnManager turns;
        [SerializeField] CameraRig cameraRig;
        [SerializeField] PhoneServer phones;
        MenuView menu;

        static readonly Key[] DigitKeys = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        static readonly Key[] NumpadKeys = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };

        void Awake()
        {
            if (turns == null) turns = FindAnyObjectByType<TurnManager>();
            if (cameraRig == null) cameraRig = FindAnyObjectByType<CameraRig>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || turns == null) return;
            if (DebugConsole.Blocked) return;
            if (turns.Summary != null)
            {
                if (Pressed(kb, Key.Escape)) turns.CloseSummary();
                return;
            }

            if (cameraRig != null && turns.Phase != TurnPhase.Setup)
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

            if (turns.Phase == TurnPhase.Setup)
            {
                if (menu == null) menu = FindAnyObjectByType<MenuView>();
                if (menu == null) return;
                if (kb.escapeKey.wasPressedThisFrame) menu.Back();
                return;
            }

            // Text entry phases use the keyboard for typing
            bool typing = turns.Phase is TurnPhase.PointsEntry || turns.IsCommonPoints || turns.Familiada?.Stage == FamiliadaStage.Playing;
            if (typing) return;

            if (kb.qKey.wasPressedThisFrame)
            {
                if (phones == null) phones = FindAnyObjectByType<PhoneServer>();
                if (phones != null) phones.ShowPanel = !phones.ShowPanel;
            }

            if (kb.numpadPlusKey.wasPressedThisFrame || kb.equalsKey.wasPressedThisFrame)
                turns.AdjustChips(turns.ActiveTeam, turns.Config.gameMasterAdjustStep);
            if (kb.numpadMinusKey.wasPressedThisFrame || kb.minusKey.wasPressedThisFrame)
                turns.AdjustChips(turns.ActiveTeam, -turns.Config.gameMasterAdjustStep);

            if (kb.xKey.wasPressedThisFrame && turns.UsableSwapItem >= 0)
            {
                turns.UseItem(turns.UsableSwapItem, turns.ActiveTeam);
                return;
            }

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

                case TurnPhase.ShopOffer:
                    if (Pressed(kb, Key.T, Key.Y, Key.Enter, Key.NumpadEnter)) turns.EnterShop(true);
                    if (Pressed(kb, Key.N, Key.Escape)) turns.EnterShop(false);
                    break;

                case TurnPhase.Shop:
                    for (int i = 1; i < DigitKeys.Length && i <= turns.Config.shopItems.Length; i++)
                        if (kb[DigitKeys[i]].wasPressedThisFrame || kb[NumpadKeys[i]].wasPressedThisFrame) turns.BuyItem(i - 1);
                    if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.LeaveShop();
                    break;

                case TurnPhase.CasinoOffer:
                    if (Pressed(kb, Key.T, Key.Y, Key.Enter, Key.NumpadEnter)) turns.EnterCasino(true);
                    if (Pressed(kb, Key.N, Key.Escape)) turns.EnterCasino(false);
                    break;

                case TurnPhase.MysteryChoice:
                    for (int i = 0; i < turns.MysteryOptions.Count && i + 1 < DigitKeys.Length; i++)
                        if (kb[DigitKeys[i + 1]].wasPressedThisFrame || kb[NumpadKeys[i + 1]].wasPressedThisFrame) { turns.ChooseMysteryCategory(i); break; }
                    break;

                case TurnPhase.CasinoGame:
                    for (int i = 0; i < turns.CasinoGames.Count && i + 1 < DigitKeys.Length; i++)
                        if (kb[DigitKeys[i + 1]].wasPressedThisFrame || kb[NumpadKeys[i + 1]].wasPressedThisFrame) { turns.ChooseCasinoGame(i); break; }
                    break;

                case TurnPhase.Roulette:
                case TurnPhase.CommonRound when turns.Roulette != null:
                    if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.AdvanceRoulette();
                    break;

                case TurnPhase.TheftOffer:
                    if (Pressed(kb, Key.N, Key.Escape)) turns.ChooseTheft(-1);
                    for (int i = 0; i < turns.Config.shopItems.Length && i + 1 < DigitKeys.Length; i++)
                        if (Pressed(kb, DigitKeys[i + 1], NumpadKeys[i + 1])) { turns.ChooseTheft(i); break; }
                    break;

                case TurnPhase.TheftJudge:
                    if (Pressed(kb, Key.T, Key.Y)) turns.JudgeTheft(true);
                    if (Pressed(kb, Key.N)) turns.JudgeTheft(false);
                    break;

                case TurnPhase.CrownOffer:
                    if (Pressed(kb, Key.T, Key.Y, Key.Enter, Key.NumpadEnter)) turns.BuyCrown(true);
                    if (Pressed(kb, Key.N, Key.Escape)) turns.BuyCrown(false);
                    break;

                case TurnPhase.Landed:
                    if (turns.NeedsTopic)
                    {
                        for (int i = 1; i < DigitKeys.Length && i <= turns.Topics.Count; i++)
                            if (kb[DigitKeys[i]].wasPressedThisFrame || kb[NumpadKeys[i]].wasPressedThisFrame)
                                turns.ChooseTopic(i - 1);
                    }
                    else if (turns.Words is WordSource.Choosing or WordSource.Drawn)
                    {
                        if (Pressed(kb, Key.Digit1, Key.Numpad1)) turns.ChooseWordSource(true);
                        if (Pressed(kb, Key.Digit2, Key.Numpad2)) turns.ChooseWordSource(false);
                        if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.StartTimer();
                    }
                    else if (turns.ActiveRule != null)
                    {
                        if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.StartTimer();
                    }
                    else if (turns.LandedNeedsResult) ReadAnswerCount(kb, turns.Config.maxCorrectAnswersPlaceholder);
                    else if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.EndTurn();
                    break;

                case TurnPhase.Timing:
                    if (Pressed(kb, Key.Enter, Key.NumpadEnter)) turns.StopTimer();
                    break;

                case TurnPhase.Scoring:
                    ReadAnswerCount(kb, turns.ActiveRule.maxAnswers);
                    break;

                case TurnPhase.Challenge:
                    if (Pressed(kb, Key.T, Key.Y)) turns.ResolveChallenge(true);
                    if (Pressed(kb, Key.N)) turns.ResolveChallenge(false);
                    if (Pressed(kb, Key.R)) turns.SwapChallenge();
                    break;

                case TurnPhase.Quiz:
                    if (turns.Quiz.Stage != QuizStage.Placing)
                    {
                        if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.QuizNext(turns.Quiz.Number);
                        break;
                    }
                    for (int i = 1; i < DigitKeys.Length && i <= turns.Quiz.Slots; i++)
                        if (kb[DigitKeys[i]].wasPressedThisFrame || kb[NumpadKeys[i]].wasPressedThisFrame) { turns.QuizPlace(turns.Quiz.Number, i - 1); break; }
                    break;

                case TurnPhase.Settled:
                    if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.EndTurn();
                    break;

                case TurnPhase.CommonRound when turns.IsKtoWiecej:
                    switch (turns.KwStage)
                    {
                        case KtoWiecejStage.PickTeam:
                        case KtoWiecejStage.Ready:
                            for (int i = 0; i < turns.TurnOrder.Count; i++)
                                if (kb[DigitKeys[i + 1]].wasPressedThisFrame || kb[NumpadKeys[i + 1]].wasPressedThisFrame)
                                    turns.SelectKtoWiecejTeam(turns.TurnOrder[i]);
                            if (turns.KwStage == KtoWiecejStage.Ready && kb.spaceKey.wasPressedThisFrame) turns.StartKtoWiecejTimer();
                            break;
                        case KtoWiecejStage.Timing:
                            if (Pressed(kb, Key.Enter, Key.NumpadEnter)) turns.StopKtoWiecejTimer();
                            break;
                        case KtoWiecejStage.Result:
                            if (Pressed(kb, Key.T, Key.Y)) turns.ResolveKtoWiecej(true);
                            if (Pressed(kb, Key.N)) turns.ResolveKtoWiecej(false);
                            break;
                        case KtoWiecejStage.Done:
                            if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.FinishCommonRound();
                            break;
                    }
                    break;

                case TurnPhase.CommonRound when turns.CommonItems != null:
                    if (turns.ItemsDone)
                    {
                        if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.FinishCommonRound();
                        break;
                    }
                    for (int i = 0; i < turns.TurnOrder.Count; i++)
                        if (kb[DigitKeys[i + 1]].wasPressedThisFrame || kb[NumpadKeys[i + 1]].wasPressedThisFrame)
                            turns.SubmitItemWinner(turns.TurnOrder[i]);
                    if (Pressed(kb, Key.Digit0, Key.Numpad0)) turns.SubmitItemWinner(-1);
                    break;

                case TurnPhase.CommonRound when turns.NeedsFloorTopic:
                    for (int i = 0; i < turns.FloorOptions.Count && i + 1 < DigitKeys.Length; i++)
                        if (kb[DigitKeys[i + 1]].wasPressedThisFrame || kb[NumpadKeys[i + 1]].wasPressedThisFrame)
                            turns.ChooseFloorTopic(i);
                    break;

                case TurnPhase.CommonRound when turns.FloorDuel != null:
                    if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter))
                    {
                        if (turns.FloorDuel.Stage == FloorStage.Ready) turns.FloorStart();
                        else if (turns.FloorDuel.Stage == FloorStage.Running) turns.FloorCorrect(turns.FloorDuel.Number);
                        else turns.FinishCommonRound();
                    }
                    else if (kb.pKey.wasPressedThisFrame) turns.FloorPass(turns.FloorDuel.Number);
                    break;

                case TurnPhase.CommonRound when turns.Familiada != null:
                    bool next = Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter);
                    if (turns.AwardDone) { if (next) turns.FinishCommonRound(); break; }
                    if (turns.Familiada.Stage == FamiliadaStage.Ready) { if (next) turns.Familiada.Start(); break; }
                    for (int i = 0; i < turns.TurnOrder.Count; i++)
                        if (kb[DigitKeys[i + 1]].wasPressedThisFrame || kb[NumpadKeys[i + 1]].wasPressedThisFrame)
                        {
                            if (turns.Familiada.Stage == FamiliadaStage.PickTeam) turns.Familiada.PickTeam(turns.TurnOrder[i]);
                            else turns.AwardFamiliada(turns.TurnOrder[i]);
                            break;
                        }
                    if (turns.Familiada.Stage == FamiliadaStage.Done && Pressed(kb, Key.Digit0, Key.Numpad0)) turns.AwardFamiliada(-1);
                    break;

                case TurnPhase.CommonRound when turns.CommonAward != null:
                    if (turns.AwardDone)
                    {
                        if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.FinishCommonRound();
                    }
                    else if (turns.AwardTeam < 0)
                    {
                        for (int i = 0; i < turns.TurnOrder.Count; i++)
                            if (kb[DigitKeys[i + 1]].wasPressedThisFrame || kb[NumpadKeys[i + 1]].wasPressedThisFrame)
                                turns.SelectAwardTeam(turns.TurnOrder[i]);
                        if (turns.CommonAward.SingleShot && Pressed(kb, Key.Digit0, Key.Numpad0)) turns.SkipAward();
                    }
                    else ReadAwardAnswers(kb, turns.CommonAward.maxAnswers);
                    break;

                case TurnPhase.CommonRound:
                    if (Pressed(kb, Key.Space, Key.Enter, Key.NumpadEnter)) turns.FinishCommonRound();
                    break;
            }
        }

        void ReadAwardAnswers(Keyboard kb, int max)
        {
            for (int i = 0; i <= Mathf.Min(DigitKeys.Length - 1, max); i++)
                if (kb[DigitKeys[i]].wasPressedThisFrame || kb[NumpadKeys[i]].wasPressedThisFrame)
                    turns.SubmitAward(i);
        }

        void ReadAnswerCount(Keyboard kb, int max)
        {
            for (int i = 0; i <= Mathf.Min(DigitKeys.Length - 1, max); i++)
                if (kb[DigitKeys[i]].wasPressedThisFrame || kb[NumpadKeys[i]].wasPressedThisFrame)
                    turns.SubmitCategoryResult(i);
        }

        static bool Pressed(Keyboard kb, params Key[] keys)
        {
            foreach (var k in keys) if (kb[k].wasPressedThisFrame) return true;
            return false;
        }
    }
}
