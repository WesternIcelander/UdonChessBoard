using SiggiChessBoard;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// Puzzle state over the network (PLAN.md 16.7), on real clients with nobody at the controls. The client named
// playerName, alone in the instance StartDelay seconds after joining, is the puzzle player: it presses the debug
// view's puzzle buttons on its board (phase 1), waits for another player, gives them time to load, and goes on
// (phase 2). Every other client watches: it checks the puzzle as it stands when it joined (a late joiner), what it
// receives during phase 2, and the board reset once the player has left. Each client logs what it sees as
// "[PuzzleNetTest] <role> …: <the board's puzzle state>", and its own checks, ending in "[PuzzleNetTest] done: N
// passed, M failed" (the player once phase 2 is over, a watcher once the player has left). In Play Mode (ClientSim)
// the local player isn't playerName, so it only watches, and logs nothing while the board isn't in Puzzle mode.
// Placed by Tools > Chess Board > Create Puzzle Test, on the second table's board and debug view.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class PuzzleNetTest : ChessBoardListener {
    public ChessBoard board;
    public ChessDebugView view;
    // The display name of the client that plays (profile 2 of the testing setup).
    public string playerName = "Kötturinn";

    const float StartDelay = 60;
    const float StepSeconds = 3;
    // After another player arrives, the seconds the player waits before phase 2 (the late joiner loads the world).
    const float JoinerWait = 25;
    // After the player leaves, the seconds a watcher gives the board's owner to reset it.
    const float LeaveWait = 10;

    bool isPlayer;
    bool started;
    int step;
    int passed;
    int failed;
    string lastSeen = "";

    // A watcher's findings.
    bool joinChecked;
    bool sawTurned;
    bool sawFailed;
    bool sawHint;
    bool sawShown;
    bool sawSolvedLoss;
    bool sawRating;
    bool sawDaily;
    bool sawLoading;
    int opponentMoves;
    bool watcherDone;

    void Start() {
        board.AddListener(this);
        SendCustomEventDelayedSeconds(nameof(_DecideRole), StartDelay);
        SendCustomEventDelayedSeconds(nameof(_PollJoin), 1);
    }

    public void _DecideRole() {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (!Utilities.IsValid(local) || local.displayName != playerName) return;
        if (VRCPlayerApi.GetPlayerCount() != 1) {
            Debug.Log("[PuzzleNetTest] player: not alone after " + StartDelay + " s, not playing");
            return;
        }
        isPlayer = true;
        started = true;
        joinChecked = true;
        Debug.Log("[PuzzleNetTest] player: starting on " + board.gameObject.name + " of "
            + board.transform.parent.name);
        SendCustomEventDelayedSeconds(nameof(_Step), 1);
    }

    // ---- The player ----

    public void _Step() {
        switch (step) {
            case 0:
                if (board.lifecycle != ChessBoard.LifecycleReset) view.ResetBoard();
                view.JoinWhite();
                Check(board.whitePlayer == playerName, "joined White");
                break;
            case 1:
                view.TogglePuzzleMode();
                Check(board.mode == ChessGame.ModePuzzle, "Puzzle chosen");
                break;
            case 2:
                view.StartPuzzleSession();
                Check(board.IsPuzzleSession(), "session started");
                break;
            case 3:
                view.LoadTestPuzzle();
                Check(board.puzzleId == "zICI2", "zICI2 loaded");
                break;
            case 4:
                Check(board.puzzleState == ChessBoard.PuzzlePlaying && board.puzzleProgress == 1,
                    "zICI2: the opponent's first move played");
                view.PuzzleWrongMove();
                Check(board.puzzleFailed && board.puzzleResult == ChessBoard.PuzzleResultLoss, "zICI2: a wrong move");
                break;
            case 5:
                view.PuzzleRightMove();
                Check(board.puzzleProgress == 2, "zICI2: h8=Q played");
                break;
            case 6:
                Check(board.puzzleState == ChessBoard.PuzzlePlaying && board.puzzleProgress == 3,
                    "zICI2: the reply played");
                view.PuzzleHint();
                Check(board.PuzzleHintSquare() == ChessRules.C1, "zICI2: the hint on c1");
                break;
            case 7:
                view.BumpPuzzleRating();
                Check(board.puzzlePlayerRating == 1507, "rating 1507");
                Debug.Log("[PuzzleNetTest] player: phase 1 done, waiting for another player: " + Sig());
                break;
            case 8:
                // Waits here for a late joiner, then gives them time to load and look.
                if (VRCPlayerApi.GetPlayerCount() < 2) {
                    SendCustomEventDelayedSeconds(nameof(_Step), 1);
                    return;
                }
                Debug.Log("[PuzzleNetTest] player: another player is here; phase 2 in " + JoinerWait + " s");
                step++;
                SendCustomEventDelayedSeconds(nameof(_Step), JoinerWait);
                return;
            case 9:
                view.LoadTestPuzzle();
                Check(board.puzzleId == "ctYLN" && board.puzzleRatingChange == 0, "ctYLN loaded, the change cleared");
                break;
            case 10:
                Check(board.puzzleProgress == 1 && board.PuzzleColor() == ChessRules.Black && board.ViewTurned(),
                    "ctYLN: solved as Black from White's seat, turned");
                view.PuzzleWrongMove();
                Check(board.puzzleFailed && board.puzzleResult == ChessBoard.PuzzleResultLoss, "ctYLN: a wrong move");
                break;
            case 11:
                view.PuzzleHint();
                Check(board.PuzzleHintSquare() == ChessRules.E3, "ctYLN: the hint on e3");
                break;
            case 12:
                view.PuzzleShowMove();
                Check(board.PuzzleShownMove() != 0, "ctYLN: the move shown");
                break;
            case 13:
                view.PuzzleShowMove();
                Check(board.puzzleProgress == 2, "ctYLN: the shown move played by the second press");
                break;
            case 14:
                Check(board.puzzleProgress == 3, "ctYLN: the reply played");
                view.PuzzleRightMove();
                Check(board.puzzleState == ChessBoard.PuzzleSolved && board.puzzleResult == ChessBoard.PuzzleResultLoss,
                    "ctYLN: solved, the loss kept");
                break;
            case 15:
                view.BumpPuzzleRating();
                Check(board.puzzlePlayerRating == 1514 && board.puzzleRatingChange == 7, "rating 1514 (+7)");
                break;
            case 16:
                view.TogglePuzzleDaily();
                Check(board.puzzleDaily, "daily");
                break;
            case 17:
                view.LoadTestPuzzle();
                Check(board.puzzleId == "fAmK9" && board.puzzleDate == "2026-12-07", "fAmK9 loaded as a daily puzzle");
                break;
            case 18:
                Check(board.puzzleProgress == 1 && board.puzzleState == ChessBoard.PuzzlePlaying,
                    "fAmK9: the opponent's first move played");
                view.PuzzleSkip();
                Check(board.puzzleState == ChessBoard.PuzzleLoading, "fAmK9 skipped: loading");
                break;
            default:
                Debug.Log("[PuzzleNetTest] player done: " + passed + " passed, " + failed + " failed; last state: "
                    + Sig() + " (now close this client to check the reset)");
                Debug.Log("[PuzzleNetTest] done: " + passed + " passed, " + failed + " failed");
                return;
        }
        Debug.Log("[PuzzleNetTest] player step " + step + ": " + Sig());
        step++;
        SendCustomEventDelayedSeconds(nameof(_Step), StepSeconds);
    }

    // ---- Watchers ----

    // A late joiner: the first time the board is in a puzzle session (received), the state phase 1 left.
    public void _PollJoin() {
        if (joinChecked || isPlayer) return;
        if (!board.IsPuzzleSession() || VRCPlayerApi.GetPlayerCount() < 2) {
            SendCustomEventDelayedSeconds(nameof(_PollJoin), 1);
            return;
        }
        joinChecked = true;
        started = true;
        Debug.Log("[PuzzleNetTest] watcher joined and sees: " + Sig());
        Check(board.puzzleId == "zICI2" && board.puzzleProgress == 3 && board.puzzleState == ChessBoard.PuzzlePlaying,
            "late joiner: zICI2 at its third move, the player's turn");
        Check(board.puzzleFailed && board.puzzleResult == ChessBoard.PuzzleResultLoss, "late joiner: failed, a loss");
        Check(board.PuzzleHintSquare() == ChessRules.C1, "late joiner: the hint on c1");
        Check(board.puzzlePlayerRating == 1507 && board.puzzleRatingChange == 7, "late joiner: rating 1507 (+7)");
        Check(board.whitePlayer == playerName && board.PuzzleColor() == ChessRules.White && !board.ViewTurned(),
            "late joiner: the player in White's seat solving as White, not turned");
        Check(board.moveCount == 3, "late joiner: three moves on the board");
    }

    public override void OnBoardChanged() {
        if (board.mode != ChessGame.ModePuzzle && !started) return;
        string sig = Sig();
        if (isPlayer) {
            // The opponent's moves the player's client played after their delay.
            if (board.lastChange == ChessBoard.ChangePuzzleMove && board.puzzleState != ChessBoard.PuzzleOpponent) {
                Debug.Log("[PuzzleNetTest] player played the opponent's move: " + sig);
            }
            return;
        }
        if (!board.lastChangeReceived || !joinChecked) return;
        if (sig == lastSeen) return;
        lastSeen = sig;
        Debug.Log("[PuzzleNetTest] watcher received " + ChangeName(board.lastChange) + ": " + sig);
        if (board.lastChange == ChessBoard.ChangePuzzleMove && board.puzzleState != ChessBoard.PuzzleOpponent
            && board.puzzleState != ChessBoard.PuzzleSolved) {
            opponentMoves++;
        }
        if (board.puzzleId == "ctYLN") {
            if (board.ViewTurned() && board.PuzzleColor() == ChessRules.Black) sawTurned = true;
            if (board.puzzleFailed) sawFailed = true;
            if (board.PuzzleHintSquare() == ChessRules.E3) sawHint = true;
            int shown = board.PuzzleShownMove();
            if (shown != 0 && ((shown >> ChessRules.MoveFromShift) & ChessRules.MoveSquareMask) == ChessRules.E3
                && ((shown >> ChessRules.MoveToShift) & ChessRules.MoveSquareMask) == ChessRules.F4) {
                sawShown = true;
            }
            if (board.puzzleState == ChessBoard.PuzzleSolved && board.puzzleResult == ChessBoard.PuzzleResultLoss) {
                sawSolvedLoss = true;
            }
            if (board.puzzlePlayerRating == 1514 && board.puzzleRatingChange == 7) sawRating = true;
        }
        if (board.puzzleId == "fAmK9" && board.puzzleDaily && board.puzzleDate == "2026-12-07") {
            sawDaily = true;
            if (board.puzzleState == ChessBoard.PuzzleLoading) sawLoading = true;
        }
    }

    public override void OnPlayerLeft(VRCPlayerApi player) {
        if (isPlayer || watcherDone || !joinChecked || !Utilities.IsValid(player)) return;
        if (player.displayName != playerName) return;
        Debug.Log("[PuzzleNetTest] watcher: the player left; checking the reset in " + LeaveWait + " s");
        SendCustomEventDelayedSeconds(nameof(_CheckAfterLeave), LeaveWait);
    }

    public void _CheckAfterLeave() {
        watcherDone = true;
        Debug.Log("[PuzzleNetTest] watcher after the player left: " + Sig());
        Check(sawTurned, "watcher: saw ctYLN turned, solved as Black");
        Check(sawFailed, "watcher: saw ctYLN failed");
        Check(sawHint, "watcher: saw the hint on e3");
        Check(sawShown, "watcher: saw the shown move e3-f4");
        Check(sawSolvedLoss, "watcher: saw ctYLN solved with the loss kept");
        Check(sawRating, "watcher: saw rating 1514 (+7)");
        Check(sawDaily, "watcher: saw fAmK9 as the daily puzzle of 2026-12-07");
        Check(sawLoading, "watcher: saw it skipped (loading)");
        // ctYLN's g3-h4 and g2-g4, and fAmK9's b4-b3 (e3-f4 is the player's, played by Show Next Move).
        Check(opponentMoves == 3, "watcher: saw the opponent's three moves (" + opponentMoves + ")");
        Check(board.lifecycle == ChessBoard.LifecycleReset && board.mode == ChessGame.ModeStandard
            && board.whitePlayer.Length == 0 && board.puzzleId.Length == 0, "watcher: the board reset after the player left");
        Debug.Log("[PuzzleNetTest] done: " + passed + " passed, " + failed + " failed");
    }

    // ---- Helpers ----

    void Check(bool ok, string name) {
        if (ok) passed++;
        else failed++;
        Debug.Log("[PuzzleNetTest] " + (ok ? "PASS: " : "FAIL: ") + name + (ok ? "" : " (" + Sig() + ")"));
    }

    // The board's puzzle state in one line.
    string Sig() {
        int hint = board.PuzzleHintSquare();
        int shown = board.PuzzleShownMove();
        return "lifecycle " + board.lifecycle + " mode " + board.mode + " seats " + board.whitePlayer + "|"
            + board.blackPlayer + " puzzle " + (board.puzzleId.Length > 0 ? board.puzzleId : "none")
            + (board.puzzleDate.Length > 0 ? " of " + board.puzzleDate : "") + " state " + board.puzzleState + " "
            + board.puzzleProgress + "/" + board.puzzleSolution.Length + (board.puzzleFailed ? " failed" : "")
            + " result " + board.puzzleResult + " colour " + board.PuzzleColor() + (board.ViewTurned() ? " turned" : "")
            + (hint != ChessRules.NoSquare ? " hint " + ChessRules.SquareName(hint) : "")
            + (shown != 0 ? " shown " + ChessRules.SquareName((shown >> ChessRules.MoveFromShift)
                & ChessRules.MoveSquareMask) + ChessRules.SquareName((shown >> ChessRules.MoveToShift)
                & ChessRules.MoveSquareMask) : "")
            + (board.puzzleDaily ? " daily" : " rated") + " rating " + board.puzzlePlayerRating + " ("
            + board.puzzleRatingChange + ") moves " + board.moveCount + " "
            + ChessFen.WriteFen(board.board, board.state, board.halfmoveClock, board.moveNumber) + " owner "
            + ChessUtil._OwnerName(board.gameObject, "nobody");
    }

    static string ChangeName(int change) {
        if (change == ChessBoard.ChangePuzzle) return "puzzle";
        if (change == ChessBoard.ChangePuzzleMove) return "puzzle move";
        if (change == ChessBoard.ChangePuzzleResult) return "puzzle result";
        if (change == ChessBoard.ChangeLeft) return "left";
        if (change == ChessBoard.ChangeReset) return "reset";
        return "change " + change;
    }
}
