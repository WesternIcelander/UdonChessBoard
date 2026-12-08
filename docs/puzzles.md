# Puzzles

Puzzle mode (PLAN.md section 16): one player at a table solves chess puzzles from the [Lichess puzzle database](https://database.lichess.org/#puzzles), either **rated** (puzzles picked around the player's own puzzle rating, which changes as they solve) or **daily** (Lichess's puzzle of the day, any day they pick from a calendar). Everyone else at the table watches.

## Where the puzzles come from

The puzzles are static text files published with GitHub Pages at `https://westernicelander.github.io/ChessPuzzles/` (the `ChessPuzzles` repository, kept up to date by the `LichessPuzzlePuller` tool, which runs on GitHub Actions: monthly from the Lichess database, daily for the puzzle of the day). Both repositories are checked out under `Puzzles/` in this project (ignored by git, through `.git/info/exclude`) as references, and are never changed from here: only `git pull`. The format is the repository's `README.md`; in short:

- **`m.txt`**, the manifest: `#m1`, then `key args…` lines. `built yyyy-mm-dd`; `source …`; `rating lo hi slots a b [c d …]` (puzzles rated `lo..hi`, inclusive, are in the data files of the inclusive slot ranges listed); `daily first last` (the years of daily files that exist). Unknown keys are ignored.
- **`d/NNNNN.txt`**, data slot `NNNNN` (five digits, `00000` to `39999`: the puller's `slotLimit`, 40,000, which must match the prefab): `#v1`, then one puzzle per line, `id;fen;moves;rating;themes`, about 200 lines (about 26 KB) each. `fen` is the position *before* the opponent's move; `moves` are UCI, space-separated, starting with that move, and the player solves from the second move on. `themes` are Lichess theme names, space-separated. Slots the manifest doesn't list don't exist. Files are rewritten in place monthly (lines can move or vanish).
- **`daily/YYYY.txt`**, the daily puzzles of UTC year `YYYY`: `#d1`, then `YYYY-MM-DD;id;fen;moves;rating;themes`, sorted by day. A day can have no line, or several (the last one is the day's puzzle). About 300 lines (about 50 KB) a year.

**Credit:** the puzzles are CC0, from Lichess. The Puzzle Controls show "Puzzles provided by lichess.org", and a puzzle's id opens at `https://lichess.org/training/<id>`.

### Downloading in VRChat

- **`VRCStringDownloader.LoadUrl(url, receiver)`** downloads a text file. Its `VRCUrl` can't be built at run time: every URL must exist when the world is built. So the **Chess Puzzles** prefab (below) holds them all: the manifest's, one per data slot (40,000) and one per daily year (2020 to 2099), built by an editor script from the prefab's base URL (step 16.4). 16.1 found 40,000 serialized `VRCUrl`s acceptable (under 3 MB of build, no cost to compiling or Play Mode).
- **The base URL is configurable:** `baseUrl` on the Chess Puzzles (`https://westernicelander.github.io/ChessPuzzles/` in the prefab). A world that hosts its own copy of the data (the same files and paths) changes only this. The URLs are rebuilt from it when it changes in the Inspector, by the **Fill URLs** button, and by the build check before every build whenever one doesn't match, so a world never builds with stale URLs. Being `VRCUrl`s, they're fixed once the world is built: changing the host needs a new upload.
- **Trusted URLs:** `*.github.io` is on VRChat's list of trusted string-loading domains, so players don't need "Allow Untrusted URLs". For a base on another host, the build check warns that players would need it (and refuses a base that isn't an `http(s)://` URL).
- **Rate limit:** VRChat allows one string download every 5 seconds per world, queueing the rest, so a download is a wait of up to several seconds. The source therefore keeps what it downloads: the manifest (once per session), the last few data slots and the daily years it has fetched, and picks several puzzles from one slot.
- **Only the player's client downloads.** The board syncs the puzzle itself (below), so watchers never fetch anything.

## The mode

- **Choosing it:** in the lobby the mode button opens a popup list (Standard, Chess960, Puzzle) instead of cycling; choosing closes it, as does pressing the mode button again (step 16.11). **Puzzle is greyed out while both seats are taken**, and in Puzzle mode the other seat can't be joined: a puzzle table holds one player. Puzzle mode can't be forced by an organizer (the forced mode stays Standard or Chess960), and while the mode is forced the popup doesn't open.
- **Which seat:** the player joins either seat. Their seat is their end of the table: their Puzzle Controls, status bar and calendar are the ones at that end. The colour they play is the puzzle's (the side to move after the opponent's first move), whichever seat they took.
- **Orientation:** the board turns so that the colour the player plays has its home ranks at the player's end ([Orientation](#orientation)).
- **Lifecycle:** choosing Puzzle in the lobby and pressing **Start** (the Puzzle Controls' Next button) starts a puzzle session: the board enters `LifecycleInGame` with `mode` `ModePuzzle` and loads the first puzzle. A session runs until the board is reset (Reset, the inactivity timers, an organizer) or the player leaves the instance. Puzzles aren't games: nothing is logged to the archives, and there are no clocks, draws, resignations, takebacks or replay. The game ID stays empty.
- **Panels:** in a puzzle session the In Game UI, Replay Controls and the status display's players and clocks are hidden at both ends; the **Puzzle Controls** and the **No Controls Status Bar** at the player's end take their place (step 16.12). Before Start, in the lobby with Puzzle chosen, the Pre Game UI's Start button is hidden and the Puzzle Controls' Next button says **Start**.

## Solving

Each puzzle goes through these states (`puzzleState`, synced):

| State | Meaning |
|---|---|
| `PuzzleLoading` | waiting for the download; the board shows the previous position (or the starting position) |
| `PuzzleOpponent` | the opponent's first move is about to be played (shown for `PuzzleOpponentDelay`, 0.5 s, then played and animated) |
| `PuzzlePlaying` | the player's turn |
| `PuzzleSolved` | the last move of the solution was played |
| `PuzzleFailed` (flag) | a wrong move was made: the player can still finish the puzzle |

- **A correct move** (the solution's next move, or **any move that checkmates** when the solution's move would, as Lichess accepts) is played, and the opponent's reply follows after `PuzzleReplyDelay` (0.5 s), played by the board on the player's client.
- **A wrong move** is put back (the piece snaps back to its square, as a rejected drop does today), the puzzle is marked failed (once), and the player keeps trying from the same position, as on Lichess.
- **Promotion** works as in a game (the ghost pieces), and only the solution's piece counts as correct.
- **Hint:** highlights the piece to move with the capture diamond (the legal-target mark at full size in `captureMaterial`) on its square. From then on the puzzle is **unrated**: no rating change, whatever happens next, as on Lichess. A result already recorded (a wrong move before the hint) stays.
- **Show Next Move:** draws a line (a check line's bar in the last-move colour) from the piece to move to its target square, and the player then makes the move. Pressing it again before moving plays the move for them. Like Hint, it makes the puzzle **unrated** from then on (not a loss, as Lichess's "View the solution" would be: the user's choice, 2026-12-08).
- **The result counts once**, at the first of: a wrong move (a loss) or the puzzle solved (a win), and only while the puzzle is still rated (no Hint or Show Next Move pressed before it). The board records it in `puzzleResult` (step 16.6): the first of a wrong move (`PuzzleResultLoss`), the puzzle solved (`PuzzleResultWin`), or Hint or Show Next Move (`PuzzleResultUnrated`); a daily puzzle's is always `PuzzleResultUnrated`. **Only a wrong move loses rating.** Skipping a puzzle changes nothing. Daily puzzles are always unrated.
- **Next:** the Puzzle Controls' Next button says **Start** before the first puzzle, **Skip Puzzle** while one is under way, and **Next Puzzle** once it's solved. In daily mode it moves to the next day with a puzzle in the calendar's direction, and is greyed out at the end of the calendar in that direction.

### Hints and the shown move on the board

The hint, the shown move and the puzzle's state are synced with the board, so every client draws them; only the player's client presses the buttons. The view reads them from the board (`PuzzleHintSquare()`, `PuzzleShownMove()`), as it reads the last move.

## Rating

Each player's puzzle rating is theirs across worlds and visits, kept in their VRChat PlayerData (like the [personal archive](archive.md#personal-archive-step-1310)) under keys starting `chess.puzzle.`:

| Key | Type | Meaning |
|---|---|---|
| `chess.puzzle.rating` | float | Glicko-2 rating |
| `chess.puzzle.rd` | float | rating deviation |
| `chess.puzzle.vol` | double | volatility in millionths (0.09 as 90000): PlayerData skips a write that changes a value by less than 0.000001 (found in ClientSim, 16.5), and one puzzle changes the volatility by about half that |
| `chess.puzzle.set` | bool | whether the rating has been set (Start pressed once since the last reset) |
| `chess.puzzle.played` | int | rated puzzles played |
| `chess.puzzle.recent` | string | the ids of the last 200 rated puzzles, space-separated, not given again |
| `chess.puzzle.daily` | string | the last daily date played, `yyyy-mm-dd`, where the calendar opens |
| `chess.puzzle.dir` | int | the calendar's Next direction (−1 earlier, +1 later) |

- **Before the rating is set** (a first-time player, or after Reset), the Puzzle Controls show **1500** (Lichess's starting rating) with **−100, −10, +10, +100** buttons to choose a starting rating (400 to 3000), and no Reset. **Start** sets it: rating as chosen, deviation 500, volatility 0.09 (Lichess's defaults for a new player), and the ± buttons hide and Reset shows.
- **Reset** (once the rating is set) asks **Sure?** (pressed again within `ConfirmSeconds`, as the board's Reset does) and then clears every `chess.puzzle.` key.
- **Updating, as Lichess does** (its `PuzzleFinisher` and the Glicko-2 calculator in `scalachess`): the result is one Glicko-2 game (τ 0.75, one rating period per puzzle, so the deviation grows by one period's volatility each time; no growth with days away) against the puzzle as opponent with its rating and a deviation of `PuzzleDeviation` (80: the data has no deviation, and the puller only publishes puzzles whose deviation is at most 100 to 120). The new rating is then blended with the old one by a weight from the puzzle's themes: `old + w × (new − old)` for the rating (and the same for deviation and volatility), where `w` is 0.1 on a win and 0.4 on a loss for an obvious puzzle (themes `enPassant`, `attackingF2F7`, `doubleCheck`, `mateIn1`, `castling`, any `mate…`), 0.2 / 0.7 for a puzzle with another hinting theme, 0.7 / 0.8 for one with only non-hinting themes (`opening`, `middlegame`, `endgame`, `master…`, length themes), never below 0.1. A puzzle's themes are weighed together: obvious if any of them is, else hinting if any isn't non-hinting (so `crushing`, `advantage` and `equality`, which nearly every puzzle has, make it hinting, as they are in Lichess's lists), else non-hinting. Before blending, the new values are capped as Lichess caps them (rating at least 400, deviation 45 to 500, volatility at most 0.1); after it, the deviation stays within 45 to 500 and the rating within 400 to 4000.
- **Picking puzzles** (rated mode): from the manifest's band holding the player's rating (rounded), a random slot of that band, and from its lines a random puzzle not in `recent`. The slot's lines are kept, so the next puzzle is drawn from the same file while the rating stays in its band.
- **Watchers see the rating:** the board syncs the player's displayed rating (`puzzlePlayerRating`), so the Puzzle Controls at the player's end show it to everyone.

## Daily puzzles and the calendar

- **Daily mode** (the Puzzle Controls' Mode button switches Rated / Daily): the puzzle is the chosen day's, from `daily/YYYY.txt`. The day starts as the last daily played (`chess.puzzle.daily`), or the newest day with a puzzle.
- **The calendar** (`ChessPuzzleCalendar`, its own behaviour, step 16.13) opens from the Calendar button (greyed out in rated mode), only for the player: watchers never see it. Pressing Calendar again closes it without changing the day: **OK is the only way to set the date**. It shows one month: weeks start on **Sunday**, six rows of seven day buttons, the buttons of days outside the month hidden, the days without a puzzle greyed out (a year not yet downloaded shows its days greyed until its file arrives). Month and year buttons step through the months that have daily files (`daily first last` of the manifest). **Next Direction** (`<` or `>`) is the direction Next Puzzle moves in. **OK** plays the selected day's puzzle and closes the calendar.
- **It turns to face its player** as the reset warning does (White's end as placed, turned half round about the UI's origin for Black's), and **hides while the reset warning shows**, coming back when it goes.

## Orientation

- In puzzle mode the view turns the board half round when the colour played isn't the colour of the player's seat (a player in White's seat solving as Black sees Black's home ranks at their end). Outside puzzle mode, and while nobody is seated, it isn't turned.
- **What turns:** the pieces' places (each square drawn at its point reflection through the board's centre, and each piece turned half round about its vertical axis, so knights still face the opponent), the square targets, the highlights, the last-move and check lines, the promotion ghosts and the captured-piece places (the places turned about the board's centre), and the objects a world lists in the view's **`turnWithBoard`** (`Transform[]`, empty in the prefab): each is turned half round about the view's vertical axis through its origin, for a board model with file letters and rank numbers. The package's own board model has no markings, so it needs none.
- **The board decides, the view draws:** `ChessBoard.ViewTurned()` says whether the board is turned (puzzle mode, a seat taken, and the colour played differing from that seat's colour); the view and the 2D view read it. The UI's panels don't turn: they stay at their ends.

## Who sees what

- **The player** (the seated one, on their client): the Puzzle Controls at their end with their buttons, the status bar at their end, and the calendar.
- **Everyone else:** the same Puzzle Controls at the player's end (so nobody stands in them) with no buttons (the rating, title and credit only), the same status bar, the board with its hints and shown move, and no calendar. The other end shows nothing.
- **The status bar** says which colour to find the move for ("Find the best move for White"), then the puzzle's id, and in daily mode its date; after the puzzle, whether it was solved or failed and the rating change; while loading, that it's loading; and why, if a download failed.

## Synced state (per board)

Added to [the board's synced fields](networking.md#synced-fields-per-board), in the same packed arrays:

| Field | Type | Notes |
|---|---|---|
| puzzle id | `string` | Lichess id, `""` for none |
| puzzle date | `string` | `yyyy-mm-dd` in daily mode, `""` in rated |
| puzzle rating, themes | `int`, `string` | the puzzle's own |
| puzzle solution | `int[]` | the solution as packed moves (the opponent's first move first) |
| puzzle progress | `int` | how many of the solution's moves have been played |
| puzzle state, failed, hinted, shown | `int`, `bool` ×3 | see [Solving](#solving) |
| puzzle player rating, change | `int` ×2 | for display |
| puzzle daily mode | `bool` | rated or daily |

The position itself is the board's ordinary position and move history (the puzzle's FEN as the starting position, the moves played as the history), so the view, the 2D view and the move list need nothing new to show it.

## Implementation

- **`ChessPuzzleData`** (static, `Rules/`): parsing the manifest, a data file and a daily file into arrays; converting a puzzle's UCI moves into packed moves by replaying them from its FEN (`ChessFen`, `ChessMoves`), rejecting any illegal one; picking a band and a puzzle; the calendar's date arithmetic (days in a month, the weekday of the 1st, stepping days). All its methods are internal (`_`-prefixed): the files are the site's format, not the package's API. A malformed line is skipped (and counted), not the whole file; a file is refused only for a wrong first line. Castling is read both as the king's move (`e1g1`) and as the king onto its rook (`e1h1`). A day without a daily line has no puzzle (the repository's README suggests showing the nearest earlier day's; the calendar greys it out instead).
- **`ChessGlicko`** (static, `Rules/`): Glicko-2 as above, and the Lichess weights from a puzzle's themes.
- **`ChessPuzzleSource`** (instance-wide, the **Chess Puzzles** prefab, step 16.4, nested in the Chess Arbiter since 16.4a, so every world has one; [prefabs](prefabs.md#chess-puzzles)): the URLs (built in the editor from `baseUrl`, refilled by the build check), the downloads (one at a time, the next on `OnStringLoadSuccess` / `OnStringLoadError`) and the caches: the manifest (once per session), the last `CachedSlots` (4) data slots (least recently used dropped) and every daily year fetched. Requests, queued and answered in order (one answerable from the caches at once, before the call returns): `RequestRatedPuzzle(requester, rating, recent)` (the band holding the rating, else the nearest; a slot of that band already downloaded with a puzzle left, else a random one; a random puzzle whose id isn't in `recent` nor among the last 200 it gave this session, one that doesn't replay skipped), `RequestDailyPuzzle(requester, year, month, day)` and `RequestDailyYear(requester, year)` (for the calendar). The requester is told with `SendCustomEvent`: `_OnPuzzleReady` (the puzzle in `puzzleId`, `puzzleFen`, `puzzleMoves`, `puzzleRating`, `puzzleThemes`, `puzzleDate` (`""` when rated), and converted, `puzzleSolution` and `puzzleColor`), `_OnPuzzleYearReady` (`answerYear`, `yearIds`: one id per day, `""` for none) or `_OnPuzzleFailed` (`failReason`: `FailDownload` with `failError`, `FailNoDay` for a date that isn't one or a year outside the manifest's `daily` range, `FailNoPuzzle` for a day without one or no puzzle left); `answerKind` says which request it was. The answer fields hold until the next answer. A failed download fails only the request waiting for it; the next request tries again. The arbiter references it (`puzzleSource`, its own child in the prefab; the wiring fills an empty one, 14.11).
- **`ChessPuzzleProfile`** (static helpers over PlayerData, step 16.5, an abstract behaviour like `ChessUtil`; every method internal, `_`-prefixed, as the keys are documented but the helpers aren't API): each method takes the key prefix (`KeyPrefix`, `chess.puzzle.`; tests use their own). Readers take the player (`_Rating`, `_Deviation`, `_Volatility`, `_IsSet`, `_Played`, `_Recent`, `_LastDaily`, `_Direction`; the defaults before anything is stored, a stored value out of range read as the nearest in range); writers write the local player's: `_SetStart` (400 to 3000, else refused), `_ApplyResult` (`ChessGlicko._PuzzleResult`, one more played, the id remembered; refused before the rating is set), `_Remember` (`_AddRecent`: an id given again moved last, the oldest dropped beyond `RecentLimit`, 200), `_SetLastDaily`, `_SetDirection`, and `_Reset` (every key written with its default, since PlayerData keys can't be deleted). PlayerData works only once `OnPlayerRestored` has fired for the local player, which the caller waits for (a static class can't receive it).
- **`ChessBoard`** (step 16.6; the fields synced in 16.7): `ChessGame.ModePuzzle`, chosen with `SetModeAs` (`CanChoosePuzzleAs`: the lobby, one seat taken, a puzzle source, not forced; the other seat then can't be joined) and started with `StartPuzzleAs(name)` (`CanStartPuzzleAs`; `LifecycleInGame`, `IsPuzzleSession()`, no game ID, no clock, told as `ChangeStarted`, `puzzleState` `PuzzleLoading`). Its fields: `puzzleId`, `puzzleDate`, `puzzleRating`, `puzzleThemes`, `puzzleSolution` (packed), `puzzleProgress`, `puzzleState`, `puzzleFailed`, `puzzleHinted` and `puzzleShown` (showing for the current move, cleared by the next move), and `puzzleResult` (`PuzzleResultNone`, `Win`, `Loss`, `Unrated`). `LoadPuzzleAs(name, id, fen, solution, rating, themes, date)` (`CanLoadPuzzleAs`: the player, at any point of the session, replacing a puzzle under way) checks the FEN and replays the solution (at least two moves, each legal), makes the FEN the starting position with no moves, sets `PuzzleOpponent` and asks for the opponent's move after `PuzzleOpponentDelay` (`SendCustomEventDelayedSeconds` to `_PuzzleReplyDue`, which acts only for the last one asked and only on the board's owner, playing it with `_PlayPuzzleReply`, public for tests); told as `ChangePuzzle`. The player's moves are checked in `PieceDropped` / `PromotionChosen` ([player input](player-input.md#implementation)); a correct one is `ChangePuzzleMove`, followed by the reply after `PuzzleReplyDelay` or, after the last move or a mate, `PuzzleSolved`. `PuzzleHintAs` (`CanPuzzleHintAs`: the player's turn, no hint yet for the move), `PuzzleShowMoveAs` (`CanPuzzleShowMoveAs`; the second press plays the move as the player's), `PuzzleSkipAs` (`CanPuzzleSkipAs`: a puzzle on the board, under way or solved; back to `PuzzleLoading` with its position still shown, recording nothing; also Next Puzzle). Getters: `PuzzleColor()` (worked out from the position and the moves played, `NoColor` before the first puzzle), `ViewTurned()`, `PuzzleHintSquare()`, `PuzzleShownMove()`. Changes: `ChangePuzzle` (a load, a skip, a hint, the shown move), `ChangePuzzleMove`, `ChangePuzzleResult` (a wrong move: nothing played, sent, and the view puts the piece back as for any change but a move). Listeners read `puzzleResult` rather than relying on the change, since a received update can carry several. `_PlayMoveAt` refuses puzzle mode, and `LogGame` never logs it.
- **`ChessBoardUI`**: the mode popup, the Puzzle Controls and the status bar, the flow (asking the source, rating updates on the player's client).
- **`ChessPuzzleCalendar`**: the calendar.
- **`ChessBoardView`**: orientation, the hint diamond and the shown-move line.
