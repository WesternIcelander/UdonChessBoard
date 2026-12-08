# Puzzles

Puzzle mode from a world's own scripts: the board's puzzle methods and getters, the changes it tells, the **Chess Puzzles** source's requests and answers, the player's rating, and the view's `turnWithBoard`. The package's **Chess Board UI** runs puzzle mode with exactly this (its Puzzle Controls, status bars and calendar), so a world needs none of it to have puzzles; it's for a world adding to that UI (a sign showing the puzzle to watchers, a leaderboard of ratings) or running a puzzle table of its own. Read the [API index](README.md) first: it explains the numbers (squares, packed moves), the `Input*` return codes, when a call takes effect on a client that doesn't own the board, and the `…As(name)` forms, which a world doesn't use. How puzzle mode looks and behaves for players is in [puzzles](../puzzles.md).

Every method here acts for the **local player**. Each input method answers `ChessBoard.InputAccepted` (0) or `InputRejected` (1), and refuses exactly when its `Can…` check is false (`LoadPuzzle` also refuses a puzzle that doesn't replay, below).

## A puzzle session

A puzzle table holds **one player**, at either seat; the colour they solve for is the puzzle's, whichever seat they took. Everyone else watches. A session isn't a game: no clocks, draws, resignations, takebacks, replay or game ID, and nothing is logged to the archives.

| Step | Call | Check | Told as |
|---|---|---|---|
| Choose Puzzle in the lobby | `SetMode(ChessGame.ModePuzzle)` | `CanChoosePuzzle()`: `CanSetMode()` (a seated player in the lobby, the mode not forced), **exactly one seat taken** (a player holding both seats can't), and the arbiter has a puzzle source (`arbiter.puzzleSource`). Choosing Standard or Chess960 again needs only `CanSetMode()`. | `ChangeSettings` |
| Start the session | `StartPuzzle()` | `CanStartPuzzle()`: the seated player, in the lobby with Puzzle chosen. | `ChangeStarted` |
| Put a puzzle on the board | `LoadPuzzle(id, fen, solution, rating, themes, date)` | `CanLoadPuzzle()`: the player, in the session, at any point of it (a puzzle under way is replaced, recording nothing). | `ChangePuzzle` |
| Ask for a hint | `PuzzleHint()` | `CanPuzzleHint()`: the player's turn (`PuzzlePlaying`), no hint showing for this move yet. | `ChangePuzzle` |
| Show the next move; pressed again, play it | `PuzzleShowMove()` | `CanPuzzleShowMove()`: the player's turn. | `ChangePuzzle`; the second press `ChangePuzzleMove` |
| Skip, or move on after solving | `PuzzleSkip()` | `CanPuzzleSkip()`: a puzzle on the board, under way or solved (not while loading). | `ChangePuzzle` |
| End the session | `ResetBoard()`, or `LeaveSeat(color)` | `CanReset()`, `CanLeaveSeat(color)` (a session can be left, unlike a game) | `ChangeReset`, `ChangeLeft` |

- **While Puzzle is chosen** (lobby or session) the other seat can't be joined (`CanJoin` is false for it, for the player too), and `StartGame()` is refused (`CanStartGame()` is false): Start is `StartPuzzle()`.
- **`StartPuzzle()`** puts the board in `LifecycleInGame` with `mode` `ChessGame.ModePuzzle`, no clock (a forced clock isn't applied) and no game ID, and `puzzleState` `PuzzleLoading`: the board shows the starting position until the first `LoadPuzzle`. **`IsPuzzleSession()`** is `true` from here until the reset.
- **`LoadPuzzle(id, fen, solution, rating, themes, date)`**: `id` the puzzle's Lichess id (not empty); `fen` the position **before the opponent's first move**; `solution` the moves as packed `int`s, the opponent's first move first, then the player's and the opponent's in turn (at least two, each legal in turn from `fen`); `rating` and `themes` (space-separated Lichess themes) for display; `date` `yyyy-mm-dd` for a daily puzzle, `""` for a rated one. Refused, changing nothing, for a FEN that doesn't parse or a solution that doesn't replay. The FEN becomes the board's starting position with no moves played, `puzzleState` `PuzzleOpponent`, and the board's owner plays the opponent's first move `ChessBoard.PuzzleOpponentDelay` (0.5 s) later (`ChangePuzzleMove`). The source's answer has every argument ready ([below](#the-puzzle-source)).
- **The player moves by the pieces**, as in a game ([board input](board-input.md#in-a-puzzle)): a correct move is played (`ChangePuzzleMove`), followed by the opponent's reply after `ChessBoard.PuzzleReplyDelay` (0.5 s), or the puzzle is solved. A wrong move is put back, and the first one fails the puzzle (`ChangePuzzleResult`).
- **`PuzzleHint()`** shows the piece to move (`PuzzleHintSquare()`) until the player's next move; **`PuzzleShowMove()`** shows the solution's next move (`PuzzleShownMove()`) and, pressed again while it shows, plays it as the player's own correct move. Each makes the puzzle unrated, unless a result was already recorded.
- **`PuzzleSkip()`** leaves the puzzle as it is (its position still shown, recording nothing; an opponent's move still due isn't played) and sets `puzzleState` back to `PuzzleLoading`, until the next `LoadPuzzle`. The Chess Board UI's Next button is `StartPuzzle()` before the first puzzle, then `PuzzleSkip()` followed by fetching and loading the next.
- **The player leaving the instance** resets a puzzle table, in the lobby with Puzzle chosen or in a session: whoever owns the board after they've gone resets it (`ChangeLeft`). The board's ownership is as in a game with both seats taken: the player, organizers, and anyone once the player has left or the board is idle ([ownership](../ownership.md)).

The opponent's moves are played by the board's owner (normally the player, who asked for them); a new owner finding one due plays it itself. A world calls nothing for them.

## Reading the puzzle

The puzzle's fields are readable state, like the board's others ([UI](ui.md#readable-state)): read them in `OnBoardChanged`, never write them.

| Field | What it holds |
|---|---|
| `puzzleId` | The Lichess id, `""` before the first puzzle. Its page is `https://lichess.org/training/<id>`. |
| `puzzleDate` | `yyyy-mm-dd` for a daily puzzle, `""` for a rated one. |
| `puzzleRating`, `puzzleThemes` | The puzzle's rating, and its themes (space-separated). |
| `puzzleSolution` | The solution, packed moves, the opponent's first move first. |
| `puzzleProgress` | How many of the solution's moves have been played (the board's `moveCount` too). |
| `puzzleState` | `ChessBoard.PuzzleLoading` (0, waiting for a puzzle; the board shows the last one's position, or the start), `PuzzleOpponent` (1, the opponent's move is about to be played), `PuzzlePlaying` (2, the player's turn), `PuzzleSolved` (3). |
| `puzzleFailed` | A wrong move was made (the player can still finish the puzzle). |
| `puzzleHinted`, `puzzleShown` | The hint, the shown move, showing for the player's current move. |
| `puzzleResult` | Recorded once, at the first of: `PuzzleResultLoss` (2, a wrong move), `PuzzleResultWin` (1, solved), `PuzzleResultUnrated` (3, a hint or the shown move first; always for a daily puzzle); `PuzzleResultNone` (0) until then. |
| `puzzleDaily`, `puzzlePlayerRating`, `puzzleRatingChange` | For display, set by the player's client (below): whether the table plays daily puzzles, the player's rating, and its change from the current puzzle (0 until its result is applied). |

The position is the board's ordinary one: the puzzle's FEN as the starting position and the moves played as the history, so `PieceAt`, `LastMove()`, `moveCount`, `notation` and the rest work as in a game ([board input](board-input.md#reading-the-position)).

Getters:

- **`PuzzleColor()`**: the colour the player solves for (the side to move after the opponent's first move), `ChessRules.NoColor` outside Puzzle mode and before the first puzzle.
- **`PuzzleHintSquare()`**: the square of the piece the hint points at while it shows (in the player's turn), `ChessRules.NoSquare` otherwise.
- **`PuzzleShownMove()`**: the packed move Show Next Move shows while it shows, `0` otherwise.
- **`ViewTurned()`**: whether views draw the board turned half round: in a session with a puzzle loaded, when the colour solved for isn't the colour of the player's seat, so it has its home ranks at the player's end. Never outside Puzzle mode.
- **`IsPuzzleSession()`**: Puzzle mode, started.

### The display fields

The rating isn't the board's: it's the player's own, kept on their client ([below](#the-players-rating)). So that everyone sees it, the player's client sends it to the board:

- **`SetPuzzleDaily(daily)`**: rated (`false`) or daily puzzles, for the table's Mode button and status texts; kept through the session, cleared by a reset.
- **`SetPuzzlePlayerRating(rating, change)`**: the player's rating as shown and its change from the current puzzle (0 for none); a new puzzle sets the change back to 0.

Both check `CanSetPuzzleDaily()`: the player of a puzzle table (Puzzle chosen in the lobby, or the session). Setting what's already there changes nothing (accepted, nobody told); a change is told as `ChangePuzzle`. The Chess Board UI sets both from its Puzzle Controls; a world's script running its own table sets them the same way, or leaves them.

## Being told of changes

Three `lastChange` values are added to [the others](ui.md#being-told-of-changes):

| Constant | Value | Told for |
|---|---|---|
| `ChangePuzzle` | 19 | The puzzle's state changed without a move: a load, a skip, a hint, the shown move, or a display field. |
| `ChangePuzzleMove` | 20 | A move of the puzzle played, the player's or the opponent's (one that solves the puzzle records its result too). |
| `ChangePuzzleResult` | 21 | A wrong move that failed the puzzle: nothing played (put the piece back, as for `ChangeRejected`), `puzzleFailed` set and the result recorded. A later wrong move is a plain `ChangeRejected`, local only. |

A received update can carry several changes with only the last one's `lastChange`, so read the result from `puzzleResult` and the state from `puzzleState`, not from the change: a solved puzzle is `puzzleState == PuzzleSolved`, whichever change brought it. The Chess Board UI applies a result once per puzzle by remembering the id it applied it for.

```csharp
using SiggiChessBoard;
using UdonSharp;
using UnityEngine;

// A sign over a table telling watchers how the puzzle is going.
public class PuzzleSign : ChessBoardListener {
    public ChessBoard board;
    public TMPro.TextMeshPro label;

    void Start() {
        board.AddListener(this);
        OnBoardChanged();
    }

    public override void OnBoardChanged() {
        if (!board.IsPuzzleSession() || board.puzzleId.Length == 0) {
            label.text = "";
            return;
        }
        string side = board.PuzzleColor() == ChessRules.White ? "White" : "Black";
        if (board.puzzleState == ChessBoard.PuzzleSolved) {
            label.text = board.puzzleFailed ? "Finished, with a mistake" : "Solved!";
        } else if (board.puzzleState == ChessBoard.PuzzleLoading) {
            label.text = "Loading the next puzzle…";
        } else {
            label.text = "Find the best move for " + side + " (rated " + board.puzzleRating + ")";
        }
    }
}
```

## The puzzle source

`ChessPuzzleSource`, on the **Chess Puzzles** object nested in the **Chess Arbiter** ([prefabs](../prefabs.md#chess-puzzles)), is where the puzzles come from: it downloads the puzzle files from its `baseUrl` ([customizing](../customizing.md)) and keeps what it downloaded. The board's `arbiter.puzzleSource` is it (empty: no puzzle mode). It holds no board: a requester asks it for a puzzle and loads the answer onto a board itself, as the Chess Board UI does. Only the local client downloads, so only the player's client asks; the board syncs the puzzle to everyone else.

### Requests

| Call | Asks for |
|---|---|
| `RequestRatedPuzzle(requester, rating, recent)` | A rated puzzle for a player rated `rating`: from the puzzle data's band holding the rating (else the nearest), a random puzzle whose id isn't in `recent` (space-separated ids, `""` for none) nor among the last `ChessPuzzleSource.ServedMemory` (200) the source gave this session. |
| `RequestDailyPuzzle(requester, year, month, day)` | The daily puzzle of that UTC day. |
| `RequestDailyYear(requester, year)` | Which days of a year have a daily puzzle (for a calendar). |
| `HasDailyYear(year)` | Not a request: whether that year's days are already downloaded, so a request for them would be answered at once. |

The `requester` is any `UdonSharpBehaviour` of the world's, usually `this`. Requests are answered **in the order they were made**, one download at a time (VRChat allows one string download every 5 seconds per world, so an answer can take several seconds); one the source can answer from what it has already downloaded is answered at once, before the call returns. A failed download fails only the request waiting for it, and the next request tries again. There's no cancelling: a requester that no longer wants an answer ignores it.

### Answers

The source answers by calling a public method of the requester (`SendCustomEvent`), with the answer in its own readable fields, which hold until its next answer: copy what you need in the event.

| Event (constant) | When | Read |
|---|---|---|
| `_OnPuzzleReady` (`ChessPuzzleSource.EventReady`) | A puzzle for `RequestRatedPuzzle` or `RequestDailyPuzzle`. | `puzzleId`, `puzzleFen`, `puzzleMoves` (the file's UCI moves), `puzzleRating`, `puzzleThemes`, `puzzleDate` (`""` for a rated one), and converted for the board: `puzzleSolution` (packed moves) and `puzzleColor` (the colour solved for). |
| `_OnPuzzleYearReady` (`EventYearReady`) | A year's days for `RequestDailyYear`. | `answerYear`, `yearIds`: one entry per day of the year, January 1st first, the day's puzzle id or `""` for a day without one. It's the source's own array: don't change it. |
| `_OnPuzzleFailed` (`EventFailed`) | Any request that can't be answered. | `failReason`: `ChessPuzzleSource.FailDownload` (1, a download failed, `failError` says why, or a file didn't read), `FailNoDay` (2, not a date, or a year without daily puzzles), `FailNoPuzzle` (3, a day without a puzzle, or no puzzle left that isn't recent). |

Every answer sets `answerKind`, the request it answers: `ChessPuzzleSource.KindRated` (1), `KindDaily` (2) or `KindDailyYear` (3). A requester making more than one kind of request tells them apart by it.

These three event names start with `_` because they're called by `SendCustomEvent`, as the package's internal methods are ([conventions](README.md#whats-supported)), but they're API: a requester implements them with exactly these names.

Once the source has downloaded its index (on the first request), `dailyFirst` and `dailyLast` are the years with daily puzzles (`dailyFirst > dailyLast` for none) and `manifestLoaded` is `true`; before that they say nothing.

### A puzzle table run by a script

A world's own Next button: asks for a rated puzzle around a fixed rating and loads it onto the board, for a world that runs its table without the Puzzle Controls.

```csharp
using SiggiChessBoard;
using UdonSharp;
using UnityEngine;

public class MyPuzzleNext : UdonSharpBehaviour {
    public ChessBoard board;
    public int rating = 1500;
    bool waiting;

    // The button's event, on the player's client.
    public void Press() {
        if (waiting) return;
        if (board.CanStartPuzzle()) board.StartPuzzle();        // the lobby, Puzzle chosen
        else if (board.CanPuzzleSkip()) board.PuzzleSkip();     // a puzzle on the board
        if (!board.CanLoadPuzzle()) return;                     // not this player's session
        waiting = true;
        board.arbiter.puzzleSource.RequestRatedPuzzle(this, rating, board.puzzleId);
    }

    public void _OnPuzzleReady() {
        waiting = false;
        ChessPuzzleSource source = board.arbiter.puzzleSource;
        board.LoadPuzzle(source.puzzleId, source.puzzleFen, source.puzzleSolution, source.puzzleRating,
            source.puzzleThemes, source.puzzleDate);
    }

    public void _OnPuzzleFailed() {
        waiting = false;
        Debug.Log("[MyPuzzleNext] no puzzle: " + board.arbiter.puzzleSource.failReason);
    }
}
```

The Chess Board UI also runs a table started through the board's methods by a world's own script (its panels follow the board), but it applies results to the player's rating only on a table it runs itself (Puzzle chosen in its popup, or one of its Puzzle Controls pressed), so a script's table leaves the rating alone.

## The player's rating

Each player's puzzle rating is theirs across worlds and visits, kept in their VRChat **PlayerData** under keys starting `chess.puzzle.` ([puzzles](../puzzles.md#rating) lists them: `chess.puzzle.rating`, `.rd`, `.vol`, `.set`, `.played`, `.recent`, `.daily`, `.dir`). The Chess Board UI writes them on the player's client: the starting rating, each rated result as Lichess computes it (Glicko-2, weighted by the puzzle's themes), and a reset.

The keys are API to **read**: a world's leaderboard or badge reads any player's with VRChat's PlayerData, once `OnPlayerRestored` has fired for that player (before it, nothing is stored yet). `chess.puzzle.set` says whether the player has a rating at all; without it, `chess.puzzle.rating` isn't theirs.

```csharp
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Persistence;
using VRC.SDKBase;

public class PuzzleRatingBadge : UdonSharpBehaviour {
    public TMPro.TextMeshPro label;

    public override void OnPlayerRestored(VRCPlayerApi player) {
        if (!player.isLocal) return;
        bool set;
        float rating;
        if (PlayerData.TryGetBool(player, "chess.puzzle.set", out set) && set
            && PlayerData.TryGetFloat(player, "chess.puzzle.rating", out rating)) {
            label.text = "Puzzle rating: " + Mathf.RoundToInt(rating);
        } else {
            label.text = "No puzzle rating yet";
        }
    }
}
```

Writing them is the package's: a world writing these keys changes the player's rating in every world that uses the package. A world keeping its own rating uses keys of its own.

### `ChessPuzzleProfile`, `ChessGlicko`, `ChessPuzzleData`

The static helpers behind puzzle mode are internal: every method is `_`-prefixed, and may change in any release.

- **`ChessPuzzleProfile`** reads and writes the PlayerData keys above. Its constants are API: `KeyPrefix` (`"chess.puzzle."`), `RecentLimit` (200, the recent ids kept), `DirectionEarlier` (−1) and `DirectionLater` (1) (the calendar's `chess.puzzle.dir`), `VolatilityScale` (1000000: `chess.puzzle.vol` is the volatility in millionths).
- **`ChessGlicko`** is the Glicko-2 calculation and the Lichess weights. Its constants are API: `StartRating` (1500), `StartDeviation` (500), `StartVolatility` (0.09), `MinStartRating` and `MaxStartRating` (400 and 3000, the starting ratings a player can choose), `MinRating` and `MaxRating` (400 and 4000, the range a rating stays in), `MinDeviation` and `MaxDeviation` (45 and 500), `MaxVolatility` (0.1), `PuzzleDeviation` (80, the deviation a puzzle is rated with), `Tau` (0.75).
- **`ChessPuzzleData`** reads the puzzle site's files (its format is the site's, not the package's API) and does the calendar's date arithmetic. Its constant `SlotLimit` (40000, the data files the URLs cover) is API.

A world that needs chess rules for puzzles of its own uses the [rules](rules.md), which are API.

## Turning the board

In a puzzle session the views draw the board turned half round when `ViewTurned()` says so: the pieces, highlights, lines, ghosts and captured places of the **Chess Board View**, and the **2D Chess Board View**'s squares ([puzzles](../puzzles.md#orientation)). Nothing on the board turns: squares and moves are the same numbers, only drawn elsewhere.

- **`ChessBoardView.turnWithBoard`** (`Transform[]`, an Inspector field, empty in the prefab): objects the view turns with the board, each half round about the view's vertical axis through its origin, and back. For a board model of the world's own with file letters and rank numbers, so they stay with their squares ([customizing](../customizing.md)); the package's own model has no markings.
- **A world's own presentation** reads `ViewTurned()` in `OnBoardChanged` and draws square `s` where it would draw `63 - s` (the point reflection through the board's centre), turning each piece half round so knights still face the opponent. A world's own 3D presentation also maps its input back the same way: the square under a drop is `63 -` the square it would read.
