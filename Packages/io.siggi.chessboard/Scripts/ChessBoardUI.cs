using System;
using UdonSharp;
using TMPro;
using UnityEngine;
using SiggiUSTools;
using UnityEngine.UI;
using VRC.SDKBase;

namespace SiggiChessBoard {
    // The board's UI (docs/architecture.md, docs/player-input.md; PLAN.md 12.1): the button panels, the status
    // display, the PGN box (copying a game out, pasting one in) and Load it here for the arbiter's pick. A
    // listener of its own, holding no game state and no synced fields: it reads the board after each change and acts
    // through the board's methods, never through the physical board (ChessBoardView), which it doesn't know. It plays
    // every sound but the move sounds (step 12.12), so a UI of a world's own replaces them all with it. Placed from
    // the Chess Board UI prefab (step 14.4, docs/prefabs.md), its board set on the instance; the Chess Table prefab
    // (step 14.9) nests it with its board and view, already on that board.
    //
    // Its local space is the view's: it stands at the board's centre, files along +x, White's end at -z, so the PGN box
    // (and _LocalEnd) need nothing from the table. The prefab places its parts around that origin.
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ChessBoardUI : ChessBoardListener {
        // The board shown and acted on; the UI adds itself as a listener on Start.
        public ChessBoard board;
        [Tooltip("The chess system's shared I18n (the Chess Language object), for the UI's text. Left empty: the I18n "
            + "sanity check fills it in on build and before Play Mode.")]
        public I18n i18n;
        // The strings the UI shows, from i18n (LoadTexts), read on first use and again on a language change: the game
        // texts the status lines are written with (_LoadGameTexts), and the UI's own.
        string[] gameTexts;
        string textJoin = "";
        string textLeave = "";
        string textMode = "";
        string textClockCaption = "";
        string textStart = "";
        string textContinue = "";
        string textReset = "";
        string textResign = "";
        string textSure = "";
        string textDraw = "";
        string textDrawNo = "";
        string textDeclineDraw = "";
        string textReplay = "";
        string textBackToGame = "";
        string textTakeBackToHere = "";
        string textAcceptTakeback = "";
        string textDeclineTakeback = "";
        string textLoadHere = "";
        string textPgn = "";
        string textLoadPgn = "";
        string textHidePgn = "";
        string textImHere = "";
        string textResetWarningTitle = "";
        string textResetWarningAuto = "";
        string textResetWarningOthersAuto = "";
        string textResetWarningOthers = "";
        string textPgnCopyHint = "";
        string textPgnPasteHint = "";
        string textPgnImport = "";
        string textPgnClose = "";
        string textImportPasteFirst = "";
        string textImportRunning = "";
        string textImportFailed = "";
        string textImportFailedLoad = "";
        string textImportAbandoned = "";
        string textImportErrorSyntax = "";
        string textImportErrorIllegalMove = "";
        string textImportErrorAmbiguousMove = "";
        string textImportErrorFen = "";
        string textImportErrorTooLong = "";
        // Puzzle mode's (step 16.12).
        string textPuzzleTitle = "";
        string textPuzzleCredit = "";
        string textPuzzleRatingLabel = "";
        string textPuzzleReset = "";
        string textPuzzleResetSure = "";
        string textPuzzleModeRated = "";
        string textPuzzleModeDaily = "";
        string textPuzzleCalendar = "";
        string textPuzzleHint = "";
        string textPuzzleShowMove = "";
        string textPuzzleNextStart = "";
        string textPuzzleNextSkip = "";
        string textPuzzleNextNext = "";
        string textPuzzleStatusLobby = "";
        string textPuzzleStatusProfileLoading = "";
        string textPuzzleStatusLoading = "";
        string textPuzzleStatusFindWhite = "";
        string textPuzzleStatusFindBlack = "";
        string textPuzzleStatusWrong = "";
        string textPuzzleStatusId = "";
        string textPuzzleStatusIdDaily = "";
        string textPuzzleStatusSolved = "";
        string textPuzzleStatusFailed = "";
        string textPuzzleStatusResultRated = "";
        string textPuzzleStatusResultUnrated = "";
        string textPuzzleStatusUnrated = "";
        string textPuzzleErrorDownload = "";
        string textPuzzleErrorNoDay = "";
        string textPuzzleErrorNoPuzzle = "";
        string textPuzzleErrorNoDailyPuzzle = "";
        // The board's buttons (docs/player-input.md, Buttons), by what they do. The prefab's panels at each end of the
        // table act for their own colour (_ButtonColor). Several of them merge what the board has as separate actions:
        // Join/Start, Draw (claim, accept or offer), Takeback (continue, accept or request) and Back (decline a
        // takeback or leave replay, and on a loaded board, which has no game to go back to, join or leave the seat).
        public const int ButtonJoinStartWhite = 0;
        public const int ButtonJoinStartBlack = 1;
        public const int ButtonLeaveWhite = 2;
        public const int ButtonLeaveBlack = 3;
        public const int ButtonLoadPgn = 4;
        public const int ButtonLoadHere = 5;
        public const int ButtonMode = 6;
        public const int ButtonClockMore = 7;
        public const int ButtonClockLess = 8;
        public const int ButtonIncrementMore = 9;
        public const int ButtonIncrementLess = 10;
        public const int ButtonReset = 11;
        public const int ButtonResignWhite = 12;
        public const int ButtonResignBlack = 13;
        public const int ButtonDrawWhite = 14;
        public const int ButtonDrawBlack = 15;
        public const int ButtonDeclineDrawWhite = 16;
        public const int ButtonDeclineDrawBlack = 17;
        public const int ButtonEnterReplay = 18;
        public const int ButtonPgn = 19;
        public const int ButtonStepFirst = 20;
        public const int ButtonStepBack = 21;
        public const int ButtonStepForward = 22;
        public const int ButtonStepLast = 23;
        public const int ButtonTakebackWhite = 24;
        public const int ButtonTakebackBlack = 25;
        public const int ButtonBackWhite = 26;
        public const int ButtonBackBlack = 27;
        public const int ButtonImHere = 28;
        // The mode popup's choices (step 16.11): the Mode button opens the popup, these choose and close it.
        public const int ButtonModeStandard = 29;
        public const int ButtonModeChess960 = 30;
        public const int ButtonModePuzzle = 31;
        // The Puzzle Controls' buttons (step 16.12, docs/puzzles.md): the starting rating's steps, Reset (asking
        // "Sure?"), Rated / Daily, Calendar, Hint, Show Next Move and Next (Start, Skip Puzzle, Next Puzzle). A panel
        // at each end; only the puzzle table's player sees them, at their end.
        public const int ButtonPuzzleRatingMinus100 = 32;
        public const int ButtonPuzzleRatingMinus10 = 33;
        public const int ButtonPuzzleRatingPlus10 = 34;
        public const int ButtonPuzzleRatingPlus100 = 35;
        public const int ButtonPuzzleReset = 36;
        public const int ButtonPuzzleMode = 37;
        public const int ButtonPuzzleCalendar = 38;
        public const int ButtonPuzzleHint = 39;
        public const int ButtonPuzzleShowMove = 40;
        public const int ButtonPuzzleNext = 41;
        public const int ButtonCount = 42;
        // The button objects in the world, with the Button* action of each and its label at the same index. A button's
        // UI Button calls the UI's _Press... event for its action.
        public GameObject[] buttons = new GameObject[0];
        public int[] buttonActions = new int[0];
        public TextMeshProUGUI[] buttonLabels = new TextMeshProUGUI[0];
        // The panels holding them, shown by the board's state (_ModeSetupShown and the like); any number of each.
        public GameObject[] modeSetupPanels = new GameObject[0];
        public GameObject[] resetPanels = new GameObject[0];
        public GameObject[] preGamePanels = new GameObject[0];
        public GameObject[] inGamePanels = new GameObject[0];
        public GameObject[] replayPanels = new GameObject[0];
        // The mode popup (step 16.11, docs/puzzles.md, The mode): the Mode button opens and closes it, a choice in it
        // closes it. Local to the presser (modeOptionsOpen), and closed whenever the local player can't choose the
        // mode (the mode setup hidden, the mode forced).
        public GameObject[] modeOptionsPanels = new GameObject[0];
        [NonSerialized] public bool modeOptionsOpen;
        // Puzzle mode (step 16.12, docs/puzzles.md, Who sees what): the Puzzle Controls and the No Controls Status Bar
        // at each end, shown at the puzzle table's player's end (_PuzzleEnd) to everyone, while the Pre Game panel's
        // Start, the In Game and Replay panels and the status display's players and clocks are hidden. The Puzzle
        // Controls' buttons are among the buttons above (only the player's client shows them); their texts: the
        // rating (the profile's on the player's client, the board's puzzlePlayerRating elsewhere), its caption, the
        // title and the credit; the status bars' text (_PuzzleStatusText).
        public GameObject[] whitePuzzlePanels = new GameObject[0];
        public GameObject[] blackPuzzlePanels = new GameObject[0];
        public GameObject[] whitePuzzleStatusPanels = new GameObject[0];
        public GameObject[] blackPuzzleStatusPanels = new GameObject[0];
        public TextMeshProUGUI[] puzzleRatingLabels = new TextMeshProUGUI[0];
        public TextMeshProUGUI[] puzzleRatingCaptionLabels = new TextMeshProUGUI[0];
        public TextMeshProUGUI[] puzzleTitleLabels = new TextMeshProUGUI[0];
        public TextMeshProUGUI[] puzzleCreditLabels = new TextMeshProUGUI[0];
        public TextMeshProUGUI[] puzzleStatusLabels = new TextMeshProUGUI[0];
        // The player's puzzle profile (ChessPuzzleProfile, under this key prefix; tests use their own), read and
        // written only once their PlayerData has been restored (OnPlayerRestored; until then the Puzzle Controls'
        // buttons are greyed out), and the starting rating chosen with the ± buttons before the rating is set.
        [NonSerialized] public string puzzleProfilePrefix = ChessPuzzleProfile.KeyPrefix;
        [NonSerialized] public bool puzzleProfileReady;
        [NonSerialized] public int puzzleStartRating = (int)ChessGlicko.StartRating;
        // The flow on the player's client (_RequestNextPuzzle): the request waiting for the puzzle source's answer
        // (PuzzleRequest*; the source's answer events below), what a daily year's answer is for, the daily date
        // being played (yyyy-mm-dd, "" for none yet), the last daily year's days (ChessPuzzleSource.yearIds) and the
        // manifest's daily years (puzzleDailyFirst > puzzleDailyLast while unknown). With puzzleRequestsHeld (tests),
        // a request is only recorded (puzzleRequestYear, puzzleRequestDay: the day's index in the year) and the test
        // answers it through _TakePuzzle, _TakePuzzleYear and _TakePuzzleFailure.
        public const int PuzzleRequestNone = 0;
        public const int PuzzleRequestRated = 1;
        public const int PuzzleRequestDaily = 2;
        public const int PuzzleRequestYear = 3;
        [NonSerialized] public int puzzleRequest = PuzzleRequestNone;
        [NonSerialized] public bool puzzleRequestsHeld;
        [NonSerialized] public int puzzleRequestRating;
        [NonSerialized] public int puzzleRequestYear;
        [NonSerialized] public int puzzleRequestDay;
        [NonSerialized] public string puzzleDailyDate = "";
        [NonSerialized] public int puzzleDailyYear;
        [NonSerialized] public string[] puzzleDailyYearIds;
        [NonSerialized] public int puzzleDailyFirst = 1;
        [NonSerialized] public int puzzleDailyLast;
        // A daily year asked for: the day to take from it is the nearest with a puzzle from its end in this direction
        // (-1 from its last day, 1 from its first), or, stepping, from puzzleDailyDate.
        int puzzleYearDirection;
        bool puzzleYearStepping;
        // Why the last request failed (ChessPuzzleSource.Fail*, 0 for none), with its error and the date asked for;
        // shown on the status bar until the next request.
        [NonSerialized] public int puzzleFailReason;
        string puzzleFailError = "";
        string puzzleFailDate = "";
        // The puzzle whose result was last seen on the player's client (applied to the profile once).
        [NonSerialized] public string puzzleResultSeen = "";
        // Whether this UI runs the local player's puzzle table: Puzzle chosen in its mode popup or one of the Puzzle
        // Controls' buttons pressed, until the local player is no longer the puzzle table's player. Only then does it
        // send the rating to the board and apply results to the profile, so a table run by a world's own script
        // (the board's methods called directly) is left to that script.
        [NonSerialized] public bool puzzleFlow;
        // Whether the player has the calendar open (the Calendar button opens it and, pressed again, closes it; OK
        // closes it too). The calendar (step 16.13, ChessPuzzleCalendar, the Puzzle Calendar in the prefab) is shown
        // only on the puzzle table's player's client, in daily mode, while it's open and the reset warning doesn't
        // show (_PuzzleCalendarShown), turned to the player's end.
        [NonSerialized] public bool puzzleCalendarOpen;
        public ChessPuzzleCalendar puzzleCalendar;
        // Mode Setup's clock part beside its buttons: what's hidden while only the mode can be chosen, the caption, and
        // the time control chosen.
        public GameObject[] clockSetupParts = new GameObject[0];
        public TextMeshProUGUI[] clockCaptionLabels = new TextMeshProUGUI[0];
        public TextMeshProUGUI[] clockValueLabels = new TextMeshProUGUI[0];
        // The replay position on the Replay Controls.
        public TextMeshProUGUI[] replayStatusLabels = new TextMeshProUGUI[0];
        [Tooltip("The base times the clock's + and - buttons step through, in seconds, shortest first. Below the "
            + "shortest is no clock.")]
        public int[] clockBaseSteps = { 60, 120, 180, 300, 600, 900, 1200, 1800, 2700, 3600, 5400, 7200 };
        [Tooltip("The increments the clock's ++ and -- buttons step through, in seconds, smallest first.")]
        public int[] clockIncrementSteps = { 0, 1, 2, 3, 5, 10, 15, 20, 30, 45, 60 };
        // The warning the seated players and the loader get before their idle board can be reset (docs/inactivity.md), with its I'm
        // here! button among the buttons above. It faces White's end as the prefab places it, and is turned about the
        // UI's origin to face Black's end for a player only in the black seat.
        public GameObject resetWarning;
        public TextMeshProUGUI resetWarningTitle;
        public TextMeshProUGUI resetWarningText;
        [Tooltip("Seconds before the board resets itself to warn, when nobody can reset it before then.")]
        public int resetWarningAutoSeconds = 30;
        [Tooltip("Seconds before anyone can reset the board to warn.")]
        public int resetWarningOthersSeconds = 15;
        // What the warning says (_ResetWarningKindAt): nothing, the board will reset itself, others may reset it and it
        // will reset itself, others may reset it (it never resets itself).
        public const int ResetWarningNone = 0;
        public const int ResetWarningAuto = 1;
        public const int ResetWarningOthersAuto = 2;
        public const int ResetWarningOthers = 3;
        bool resetWarningPlaced;
        Vector3 resetWarningPosition;
        Quaternion resetWarningRotation;
        // Until when (Time.time) a button's first press holds: Resign and Reset ask "Sure?" and act on a second press
        // within ConfirmSeconds, and Draw says "No!" for DrawNoSeconds where nothing can be done.
        [NonSerialized] public float[] armedUntil = new float[ButtonCount];
        public const float ConfirmSeconds = 3;
        public const float DrawNoSeconds = 1;
        // The status display (step 9.5c): any number of panels (the prefab has one, beside the board), each with a name
        // and a clock text per seat (the clock during and after a game) and a status text (whose turn, check, the
        // result, pending offers and requests, a loaded game's names, the replay position). Brought up to date on every
        // Refresh, every StatusInterval while a clock runs and once a second otherwise.
        public TextMeshProUGUI[] whiteClockLabels = new TextMeshProUGUI[0];
        public TextMeshProUGUI[] whiteNameLabels = new TextMeshProUGUI[0];
        public TextMeshProUGUI[] blackClockLabels = new TextMeshProUGUI[0];
        public TextMeshProUGUI[] blackNameLabels = new TextMeshProUGUI[0];
        public TextMeshProUGUI[] statusLabels = new TextMeshProUGUI[0];
        public const float StatusInterval = 0.1f;
        float nextStatusUpdate;
        // The PGN box (step 11.2a): a child of this UI, shown only to the local player once they open it with the PGN
        // button, with the game's PGN as it stands (ChessBoard.GamePgn) in a read-only text field to copy it from. It
        // stands upright over the far edge of the board, facing the end the player opened it from; the prefab sets its
        // height and distance, the UI only which side of the board it stands on. Kept up to date while it shows, and
        // closed when the game has no moves left (a reset).
        public GameObject pgnBox;
        public TMP_InputField pgnField;
        [NonSerialized] public bool pgnShown;
        // The box's two parts (step 11.2b), one shown at a time: copying (its hint and pgnField) and pasting, opened
        // with Load PGN on a reset board: its hint, an editable field (pgnPasteField), a line saying how the import is
        // going or why it failed or was abandoned (pgnImportLabel), and the Import (pgnImportButton, shown while the
        // board can take an import and none is under way) and Close buttons. pgnPasting is set while the box shows
        // the paste part.
        public GameObject pgnCopyPart;
        public GameObject pgnPastePart;
        public TMP_InputField pgnPasteField;
        public TextMeshProUGUI pgnImportLabel;
        public GameObject pgnImportButton;
        // The box's fixed texts, from the language pack (PLAN.md 13.5): the copy and paste parts' hints, and the Import
        // and Close buttons' labels.
        public TextMeshProUGUI pgnCopyHint;
        public TextMeshProUGUI pgnPasteHint;
        public TextMeshProUGUI pgnImportText;
        public TextMeshProUGUI pgnCloseText;
        [NonSerialized] public bool pgnPasting;
        // Whether the board's import was started from this box (so its progress and outcome are shown here), and whether
        // the box says to paste first (an empty paste), shown instead.
        bool importWatched;
        bool pasteFirstNoted;
        // The UI is brought up to date on the frame after a change, as the view is: a test making thousands of changes
        // in one frame would otherwise run past Udon's time limit.
        bool dirty;
        // When the buttons are next brought up to date without a change: being an organizer and the board's idle time
        // (for Reset) change without the board changing.
        float nextButtonCheck;
        const float ButtonCheckInterval = 1;
        // The label's alpha on a button shown but not pressable (the UI Button's own tint greys its image).
        const float DisabledLabelAlpha = 0.5f;
        // Sound effects (step 12.12): every sound but the move sounds (ChessBoardView's), from audioSource (a spatial
        // source the prefab stands at the UI's origin, the board's centre). clickSound plays for a button pressed, on
        // the presser's client; the rest on every client, for a change as it happens: gameStartSound for Start or
        // Continue from here, notificationSound for a draw offered or a takeback requested, gameEndSound when a game
        // ends (timeOutSound instead for a flag fall), resetSound for a reset, and timeWarningSound as the side to
        // move's clock passes each of timeWarningSeconds. A move that ends the game, or a replay step onto such an end,
        // plays game over once the view's check sound has finished (checkSound, held here for its length only; the
        // view plays the move's sound meanwhile). Nothing plays for a late joiner's first update, during the first
        // StartupSilence seconds, or for changes that come several between two Refreshes (a test's thousands).
        public AudioSource audioSource;
        public AudioClip clickSound;
        public AudioClip gameStartSound;
        public AudioClip notificationSound;
        public AudioClip gameEndSound;
        public AudioClip resetSound;
        public AudioClip timeWarningSound;
        public AudioClip timeOutSound;
        [Tooltip("The board view's Check Sound, for its length only: game over waits for it after a mating move.")]
        public AudioClip checkSound;
        [Tooltip("The times left on the side to move's clock, in seconds, at which the time warning plays.")]
        public int[] timeWarningSeconds = { 60, 30, 10 };
        public const float StartupSilence = 1;
        // For tests: nothing is heard while muted, but lastSound and soundsPlayed follow what would have been.
        [NonSerialized] public bool muted;
        [NonSerialized] public AudioClip lastSound;
        [NonSerialized] public int soundsPlayed;
        // When the waiting game-over sound plays (Time.time; -1 for none).
        [NonSerialized] public float gameEndAt = -1;
        // When sounds may start (Time.time), whether this client has caught up with the board (a change seen after
        // the silence: made here, or a received one, the first of which is silent), the change whose sound the next
        // Refresh plays (ChangeNone for none) and how many changes have come since the last Refresh, and the draw
        // offer and takeback request at the last _Refresh (a ChangeRequest that makes one plays its sound).
        float soundsFrom;
        bool caughtUp;
        int soundChange = ChessBoard.ChangeNone;
        int soundChanges;
        int seenDrawOffer = ChessRules.NoColor;
        int seenTakeback = ChessRules.NoColor;
        // The side to move's clock at the last status update: its colour (NoColor while no clock runs), its turn's
        // start and its time left, for the time warning.
        int warnColor = ChessRules.NoColor;
        double warnTurnStart;
        int warnLeft;

        void Start() {
            soundsFrom = Time.time + StartupSilence;
            if (Utilities.IsValid(i18n)) i18n.AddLanguageChangeListener(this);
            SetFixedTexts();
            if (!Utilities.IsValid(board)) {
                Debug.LogError("[ChessBoardUI] " + gameObject.name + ": the Board field is empty.");
                return;
            }
            board.AddListener(this);
            _Refresh();
        }

        void Update() {
            if (dirty) {
                _Refresh();
            } else if (Time.time >= nextButtonCheck) {
                _UpdateButtons();
            }
            // The clocks run without the board changing.
            if (Time.time >= nextStatusUpdate) _UpdateStatus();
            if (gameEndAt >= 0 && Time.time >= gameEndAt) {
                gameEndAt = -1;
                PlaySound(gameEndSound);
            }
            // An import's progress moves on without the board changing.
            if (pgnShown && pgnPasting && importWatched && Utilities.IsValid(board)
                && board.importStatus == ChessBoard.ImportRunning) {
                _UpdatePgnBox();
            }
        }

        public override void OnBoardChanged() {
            dirty = true;
            if (Utilities.IsValid(board)) {
                ChessUtil._NoteSound(board.lastChange, MakesSound(board.lastChange), board, soundsFrom, ref caughtUp,
                    ref soundChanges, ref soundChange);
            }
        }

        // An import started from the PGN box (step 11.2b) moved on: once loaded the box closes (the board shows the
        // game), and when it fails or is abandoned the box opens again if it was closed meanwhile, to say why.
        public override void OnImportChanged() {
            if (!importWatched || !Utilities.IsValid(board)) return;
            int status = board.importStatus;
            if (status == ChessBoard.ImportLoaded) {
                importWatched = false;
                pgnShown = false;
                pgnPasting = false;
                if (Utilities.IsValid(pgnPasteField)) pgnPasteField.text = "";
            } else if ((status == ChessBoard.ImportFailed || status == ChessBoard.ImportAbandoned)
                && !(pgnShown && pgnPasting)) {
                pgnShown = true;
                pgnPasting = true;
                _PlacePgnBox(_LocalEnd());
            }
            _UpdatePgnBox();
            _UpdateButtons();
        }

        // The board's arbiter changed (step 13.10): a game picked or unpicked on a history wall shows or hides Load it
        // here at once, and a settings change brings the buttons and the PGN box up to date (a game in progress takes
        // the arbiter's PGN Event and Site as they change, step 14.13).
        public override void OnArbiterChanged(ChessBoard changed, int change) {
            if (change == ChessArbiter.ChangeSettings) _UpdatePgnBox();
            _UpdateButtons();
        }

        // Only the move list's text changed: the replay line may name a move it didn't know before, and the PGN box's move
        // text may have had entries missing.
        public override void OnNotationFilled() {
            _UpdateStatus();
            _UpdatePgnBox();
        }

        // Brings the UI up to the board now: the PGN box, the buttons and the status display. Called on the frame after
        // a change; public for tests.
        public void _Refresh() {
            dirty = false;
            int change = soundChange;
            soundChange = ChessBoard.ChangeNone;
            soundChanges = 0;
            if (!Utilities.IsValid(board)) return;
            _UpdatePuzzle();
            _UpdatePgnBox();
            _UpdateButtons();
            _UpdateStatus();
            PlayChangeSound(change);
            seenDrawOffer = board.drawOfferColor;
            seenTakeback = board.takebackColor;
        }

        // ---- Text (PLAN.md 13.5) ----

        // The game texts the status lines are written with (_LoadGameTexts), in the language now; read on first use.
        // Public for tests.
        public string[] _GameTexts() {
            if (gameTexts == null) LoadTexts();
            return gameTexts;
        }

        // The I18n's language changed (its AddLanguageChangeListener): every string is read again and every text
        // written again.
        public void OnLanguageChange() {
            LoadTexts();
            SetFixedTexts();
            if (!Utilities.IsValid(board)) return;
            _UpdatePgnBox();
            _UpdateButtons();
            _UpdateStatus();
        }

        // Reads every string the UI shows from i18n into its fields: one call into the I18n each, here only, so a
        // redraw calls none.
        void LoadTexts() {
            ChessUtil._CheckI18n(i18n, "[ChessBoardUI] " + gameObject.name);
            gameTexts = _LoadGameTexts(i18n);
            textJoin = ChessUtil.Text(i18n, "button_join");
            textLeave = ChessUtil.Text(i18n, "button_leave");
            textMode = ChessUtil.Text(i18n, "button_mode");
            textClockCaption = ChessUtil.Text(i18n, "clock_caption");
            textStart = ChessUtil.Text(i18n, "button_start");
            textContinue = ChessUtil.Text(i18n, "button_continue");
            textReset = ChessUtil.Text(i18n, "button_reset");
            textResign = ChessUtil.Text(i18n, "button_resign");
            textSure = ChessUtil.Text(i18n, "button_sure");
            textDraw = ChessUtil.Text(i18n, "button_draw");
            textDrawNo = ChessUtil.Text(i18n, "button_draw_no");
            textDeclineDraw = ChessUtil.Text(i18n, "button_decline_draw");
            textReplay = ChessUtil.Text(i18n, "button_replay");
            textBackToGame = ChessUtil.Text(i18n, "button_back_to_game");
            textTakeBackToHere = ChessUtil.Text(i18n, "button_take_back_to_here");
            textAcceptTakeback = ChessUtil.Text(i18n, "button_accept_takeback");
            textDeclineTakeback = ChessUtil.Text(i18n, "button_decline_takeback");
            textLoadHere = ChessUtil.Text(i18n, "button_load_here");
            textPgn = ChessUtil.Text(i18n, "button_pgn");
            textLoadPgn = ChessUtil.Text(i18n, "button_load_pgn");
            textHidePgn = ChessUtil.Text(i18n, "button_hide_pgn");
            textImHere = ChessUtil.Text(i18n, "button_im_here");
            textResetWarningTitle = ChessUtil.Text(i18n, "reset_warning_title");
            textResetWarningAuto = ChessUtil.Text(i18n, "reset_warning_auto");
            textResetWarningOthersAuto = ChessUtil.Text(i18n, "reset_warning_others_auto");
            textResetWarningOthers = ChessUtil.Text(i18n, "reset_warning_others");
            textPgnCopyHint = ChessUtil.Text(i18n, "pgn_copy_hint");
            textPgnPasteHint = ChessUtil.Text(i18n, "pgn_paste_hint");
            textPgnImport = ChessUtil.Text(i18n, "pgn_import");
            textPgnClose = ChessUtil.Text(i18n, "pgn_close");
            textImportPasteFirst = ChessUtil.Text(i18n, "import_paste_first");
            textImportRunning = ChessUtil.Text(i18n, "import_running");
            textImportFailed = ChessUtil.Text(i18n, "import_failed");
            textImportFailedLoad = ChessUtil.Text(i18n, "import_failed_load");
            textImportAbandoned = ChessUtil.Text(i18n, "import_abandoned");
            textImportErrorSyntax = ChessUtil.Text(i18n, "import_error_syntax");
            textImportErrorIllegalMove = ChessUtil.Text(i18n, "import_error_illegal_move");
            textImportErrorAmbiguousMove = ChessUtil.Text(i18n, "import_error_ambiguous_move");
            textImportErrorFen = ChessUtil.Text(i18n, "import_error_fen");
            textImportErrorTooLong = ChessUtil.Text(i18n, "import_error_too_long");
            textPuzzleTitle = ChessUtil.Text(i18n, "puzzle_title");
            textPuzzleCredit = ChessUtil.Text(i18n, "puzzle_credit");
            textPuzzleRatingLabel = ChessUtil.Text(i18n, "puzzle_rating_label");
            textPuzzleReset = ChessUtil.Text(i18n, "puzzle_reset_rating");
            textPuzzleResetSure = ChessUtil.Text(i18n, "puzzle_reset_sure");
            textPuzzleModeRated = ChessUtil.Text(i18n, "puzzle_mode_rated");
            textPuzzleModeDaily = ChessUtil.Text(i18n, "puzzle_mode_daily");
            textPuzzleCalendar = ChessUtil.Text(i18n, "puzzle_calendar");
            textPuzzleHint = ChessUtil.Text(i18n, "puzzle_hint");
            textPuzzleShowMove = ChessUtil.Text(i18n, "puzzle_show_move");
            textPuzzleNextStart = ChessUtil.Text(i18n, "puzzle_next_start");
            textPuzzleNextSkip = ChessUtil.Text(i18n, "puzzle_next_skip");
            textPuzzleNextNext = ChessUtil.Text(i18n, "puzzle_next_next");
            textPuzzleStatusLobby = ChessUtil.Text(i18n, "puzzle_status_lobby");
            textPuzzleStatusProfileLoading = ChessUtil.Text(i18n, "puzzle_status_profile_loading");
            textPuzzleStatusLoading = ChessUtil.Text(i18n, "puzzle_status_loading");
            textPuzzleStatusFindWhite = ChessUtil.Text(i18n, "puzzle_status_find_white");
            textPuzzleStatusFindBlack = ChessUtil.Text(i18n, "puzzle_status_find_black");
            textPuzzleStatusWrong = ChessUtil.Text(i18n, "puzzle_status_wrong");
            textPuzzleStatusId = ChessUtil.Text(i18n, "puzzle_status_id");
            textPuzzleStatusIdDaily = ChessUtil.Text(i18n, "puzzle_status_id_daily");
            textPuzzleStatusSolved = ChessUtil.Text(i18n, "puzzle_status_solved");
            textPuzzleStatusFailed = ChessUtil.Text(i18n, "puzzle_status_failed");
            textPuzzleStatusResultRated = ChessUtil.Text(i18n, "puzzle_status_result_rated");
            textPuzzleStatusResultUnrated = ChessUtil.Text(i18n, "puzzle_status_result_unrated");
            textPuzzleStatusUnrated = ChessUtil.Text(i18n, "puzzle_status_unrated");
            textPuzzleErrorDownload = ChessUtil.Text(i18n, "puzzle_status_error_download");
            textPuzzleErrorNoDay = ChessUtil.Text(i18n, "puzzle_status_error_no_day");
            textPuzzleErrorNoPuzzle = ChessUtil.Text(i18n, "puzzle_status_error_no_puzzle");
            textPuzzleErrorNoDailyPuzzle = ChessUtil.Text(i18n, "puzzle_status_error_no_daily_puzzle");
        }

        // The texts that change only with the language: the PGN box's hints and its buttons' labels.
        void SetFixedTexts() {
            if (gameTexts == null) LoadTexts();
            ChessUtil._SetText(pgnCopyHint, textPgnCopyHint);
            ChessUtil._SetText(pgnPasteHint, textPgnPasteHint);
            ChessUtil._SetText(pgnImportText, textPgnImport);
            ChessUtil._SetText(pgnCloseText, textPgnClose);
            ChessUtil._SetText(resetWarningTitle, textResetWarningTitle);
            SetLabels(clockCaptionLabels, textClockCaption);
            SetLabels(puzzleTitleLabels, textPuzzleTitle);
            SetLabels(puzzleCreditLabels, textPuzzleCredit);
            SetLabels(puzzleRatingCaptionLabels, textPuzzleRatingLabel);
        }

        // ---- Game texts ----

        // The game texts (_LoadGameTexts): the strings the status lines are written with, which the 2D view and the
        // history wall write with too, each holding its own copy. By index; the endings follow TextEndings, three to
        // an ending (White's win, Black's, no winner: _EndingText).
        public const int TextColorWhite = 0;
        public const int TextColorBlack = 1;
        public const int TextModeStandard = 2;
        public const int TextModeChess960 = 3;
        public const int TextUnknownName = 4;
        public const int TextBoardNumber = 5;
        public const int TextMovesOne = 6;
        public const int TextMovesMany = 7;
        public const int TextClockNone = 8;
        public const int TextClockMinutes = 9;
        public const int TextClockSeconds = 10;
        public const int TextPlayerLine = 11;
        public const int TextPlayerOpen = 12;
        public const int TextPlayerFlagFallen = 13;
        public const int TextStatusReset = 14;
        public const int TextStatusLobby = 15;
        public const int TextStatusLoaded = 16;
        public const int TextStatusLoadedChess960 = 17;
        public const int TextStatusTimeUp = 18;
        public const int TextStatusToMove = 19;
        public const int TextStatusToMoveInCheck = 20;
        public const int TextStatusPlayingOn = 21;
        public const int TextStatusDrawOffer = 22;
        public const int TextStatusTakebackToHere = 23;
        public const int TextStatusTakeback = 24;
        public const int TextStatusEnding = 25;
        public const int TextStatusUnfinishedGame = 26;
        public const int TextStatusDrawTimeForfeit = 27;
        public const int TextReplayCustom = 28;
        public const int TextReplayStart = 29;
        public const int TextReplayMove = 30;
        public const int TextReplayPanelCustom = 31;
        public const int TextReplayPanelStart = 32;
        public const int TextReplayPanelMove = 33;
        public const int TextModePuzzle = 34;
        public const int TextStatusLobbyPuzzle = 35;
        public const int TextEndings = 36;
        public const int GameTextCount = TextEndings + ChessGame.EndingCount * 3;

        // The language pack's keys of the game texts before TextEndings, by index.
        public static string[] _GameTextKeys() {
            return new string[] {
                "color_white", "color_black", "mode_standard", "mode_chess960", "unknown_name", "board_number",
                "moves_one", "moves_many", "clock_none", "clock_minutes", "clock_seconds", "player_line", "player_open",
                "player_flag_fallen", "status_reset", "status_lobby", "status_loaded", "status_loaded_chess960",
                "status_time_up", "status_to_move", "status_to_move_in_check", "status_playing_on", "status_draw_offer",
                "status_takeback_to_here", "status_takeback", "status_ending", "status_unfinished_game",
                "status_draw_time_forfeit", "replay_custom", "replay_start", "replay_move", "replay_panel_custom",
                "replay_panel_start", "replay_panel_move", "mode_puzzle", "status_lobby_puzzle",
            };
        }

        // The game texts in i18n's language now (each its key with no I18n), for a behaviour to keep in a field and
        // read again on a language change. Each ending's text is ChessGame.EndingKey's, read once however many endings
        // share it.
        public static string[] _LoadGameTexts(I18n i18n) {
            string[] texts = new string[GameTextCount];
            string[] keys = _GameTextKeys();
            for (int i = 0; i < keys.Length && i < TextEndings; i++) texts[i] = ChessUtil.Text(i18n, keys[i]);
            string[] endingKeys = new string[ChessGame.EndingCount * 3];
            for (int slot = 0; slot < endingKeys.Length; slot++) {
                int side = slot % 3;
                int winner = side == 0 ? ChessRules.White : side == 1 ? ChessRules.Black : ChessRules.NoColor;
                string key = ChessGame.EndingKey(slot / 3, winner);
                endingKeys[slot] = key;
                int same = 0;
                while (same < slot && endingKeys[same] != key) same++;
                texts[TextEndings + slot] = same < slot ? texts[TextEndings + same] : ChessUtil.Text(i18n, key);
            }
            return texts;
        }

        public static string _ColorText(string[] texts, int color) {
            return texts[color == ChessRules.White ? TextColorWhite : TextColorBlack];
        }

        public static string _ModeText(string[] texts, int mode) {
            if (mode == ChessGame.ModePuzzle) return texts[TextModePuzzle];
            return texts[mode == ChessGame.ModeChess960 ? TextModeChess960 : TextModeStandard];
        }

        // "Board 2" for board number 1.
        public static string _BoardText(string[] texts, int boardNumber) {
            return I18n.Format(texts[TextBoardNumber], new string[] { "number", (boardNumber + 1).ToString() });
        }

        // How a game ended (ChessGame.EndingKey): "White wins by checkmate", "Unfinished".
        public static string _EndingText(string[] texts, int ending, int winner) {
            if (ending < 0 || ending >= ChessGame.EndingCount) ending = ChessGame.EndingUnknown;
            int side = winner == ChessRules.White ? 0 : winner == ChessRules.Black ? 1 : 2;
            return texts[TextEndings + ending * 3 + side];
        }

        // "1 move", "12 moves".
        public static string _MovesText(string[] texts, int moves) {
            if (moves == 1) return texts[TextMovesOne];
            return I18n.Format(texts[TextMovesMany], new string[] { "count", moves.ToString() });
        }

        // A player's name, or "?" when there's none.
        public static string _NameText(string[] texts, string name) {
            return name != null && name.Length > 0 ? name : texts[TextUnknownName];
        }

        // ---- Sound effects (step 12.12) ----

        // Whether a change has a sound (ChessUtil._NoteSound): a reset, a start or continuation, a request, an ending,
        // a move or a replay step (for a game it ends).
        static bool MakesSound(int change) {
            return change == ChessBoard.ChangeReset || change == ChessBoard.ChangeStarted
                || change == ChessBoard.ChangeContinued || change == ChessBoard.ChangeRequest
                || change == ChessBoard.ChangeEnded || change == ChessBoard.ChangeMove
                || change == ChessBoard.ChangeReplayStep;
        }

        // Plays the sound of change, which Refresh has just brought the UI up to (ChangeNone for none). Any sound
        // change drops a game over still waiting.
        void PlayChangeSound(int change) {
            if (change == ChessBoard.ChangeNone) return;
            gameEndAt = -1;
            if (change == ChessBoard.ChangeReset) {
                PlaySound(resetSound);
            } else if (change == ChessBoard.ChangeStarted || change == ChessBoard.ChangeContinued) {
                PlaySound(gameStartSound);
            } else if (change == ChessBoard.ChangeRequest) {
                bool offered = board.drawOfferColor != ChessRules.NoColor && seenDrawOffer == ChessRules.NoColor;
                bool asked = board.takebackColor != ChessRules.NoColor && seenTakeback == ChessRules.NoColor;
                if (offered || asked) PlaySound(notificationSound);
            } else if (change == ChessBoard.ChangeEnded) {
                PlaySound(_IsFlagFall(board) ? timeOutSound : gameEndSound);
            } else if (_ShowsEndByMove(board)) {
                // The view plays the move's sound first.
                gameEndAt = Time.time + (Utilities.IsValid(checkSound) ? checkSound.length : 0);
            }
        }

        // Whether the board's game has just ended on time (told as ChangeEnded): ended by a time forfeit, or playing on
        // untimed after its flag fell (step 12.9).
        public static bool _IsFlagFall(ChessBoard board) {
            if (board.lifecycle == ChessBoard.LifecycleEnded) return board.ending == ChessGame.EndingTimeForfeit;
            return board.lifecycle == ChessBoard.LifecycleInGame && board.ClocksFromPreviousGame();
        }

        // Whether the position shown is the end of a game (ended or loaded) that its last move ended: checkmate,
        // stalemate, a draw the board makes by itself, the king captured. Not a game resigned, agreed drawn, claimed
        // drawn or lost on time after its last move.
        public static bool _ShowsEndByMove(ChessBoard board) {
            int lifecycle = board.lifecycle;
            if (lifecycle != ChessBoard.LifecycleEnded && lifecycle != ChessBoard.LifecycleLoaded) return false;
            if (board.moveCount == 0) return false;
            if (board.replayMode && (board.replayCustom || board.replayIndex != board.moveCount)) return false;
            int ending = board.ending;
            return ending == ChessGame.EndingCheckmate || ending == ChessGame.EndingStalemate
                || ending == ChessGame.EndingFivefoldRepetition || ending == ChessGame.EndingSeventyFiveMoveRule
                || ending == ChessGame.EndingInsufficientMaterial || ending == ChessGame.EndingKingCaptured;
        }

        // The time warning: timeWarningSound as the side to move's clock passes each of timeWarningSeconds during its
        // turn, at server time now, seen by sampling it on every status update (every StatusInterval while it runs). A
        // turn first seen with less time left (a late joiner, a takeback) warns only for what passes from then on.
        // Public for tests.
        public void _CheckTimeWarningAt(double now) {
            if (!Utilities.IsValid(board) || !board.IsClockRunning()) {
                warnColor = ChessRules.NoColor;
                return;
            }
            int color = board.SideToMove();
            int left = board._RemainingTimeAt(color, now);
            if (color == warnColor && board.turnStart == warnTurnStart && Time.time >= soundsFrom) {
                for (int i = 0; i < timeWarningSeconds.Length; i++) {
                    int at = timeWarningSeconds[i] * 1000;
                    if (warnLeft > at && left <= at) {
                        PlaySound(timeWarningSound);
                        break;
                    }
                }
            }
            warnColor = color;
            warnTurnStart = board.turnStart;
            warnLeft = left;
        }

        // Plays clip from audioSource (nothing for none) unless muted; lastSound and soundsPlayed follow it either way.
        void PlaySound(AudioClip clip) {
            if (!ChessUtil._PlaySound(clip, audioSource, muted)) return;
            lastSound = clip;
            soundsPlayed++;
        }

        // ---- Buttons (docs/player-input.md, Buttons; steps 9.4a and 9.4b) ----
        // Each button is shown only while its action applies to the local player (the board's Can... check), and
        // pressing it calls the board's method, which refuses whenever the check doesn't hold.

        // The UI Buttons' events, one per action.
        public void _PressJoinStartWhite() {
            _PressButton(ButtonJoinStartWhite);
        }

        public void _PressJoinStartBlack() {
            _PressButton(ButtonJoinStartBlack);
        }

        public void _PressLeaveWhite() {
            _PressButton(ButtonLeaveWhite);
        }

        public void _PressLeaveBlack() {
            _PressButton(ButtonLeaveBlack);
        }

        public void _PressLoadPgn() {
            _PressButton(ButtonLoadPgn);
        }

        public void _PressLoadHere() {
            _PressButton(ButtonLoadHere);
        }

        public void _PressMode() {
            _PressButton(ButtonMode);
        }

        public void _PressClockMore() {
            _PressButton(ButtonClockMore);
        }

        public void _PressClockLess() {
            _PressButton(ButtonClockLess);
        }

        public void _PressIncrementMore() {
            _PressButton(ButtonIncrementMore);
        }

        public void _PressIncrementLess() {
            _PressButton(ButtonIncrementLess);
        }

        public void _PressReset() {
            _PressButton(ButtonReset);
        }

        public void _PressResignWhite() {
            _PressButton(ButtonResignWhite);
        }

        public void _PressResignBlack() {
            _PressButton(ButtonResignBlack);
        }

        public void _PressDrawWhite() {
            _PressButton(ButtonDrawWhite);
        }

        public void _PressDrawBlack() {
            _PressButton(ButtonDrawBlack);
        }

        public void _PressDeclineDrawWhite() {
            _PressButton(ButtonDeclineDrawWhite);
        }

        public void _PressDeclineDrawBlack() {
            _PressButton(ButtonDeclineDrawBlack);
        }

        public void _PressEnterReplay() {
            _PressButton(ButtonEnterReplay);
        }

        public void _PressPgn() {
            _PressButton(ButtonPgn);
        }

        public void _PressStepFirst() {
            _PressButton(ButtonStepFirst);
        }

        public void _PressStepBack() {
            _PressButton(ButtonStepBack);
        }

        public void _PressStepForward() {
            _PressButton(ButtonStepForward);
        }

        public void _PressStepLast() {
            _PressButton(ButtonStepLast);
        }

        public void _PressTakebackWhite() {
            _PressButton(ButtonTakebackWhite);
        }

        public void _PressTakebackBlack() {
            _PressButton(ButtonTakebackBlack);
        }

        public void _PressBackWhite() {
            _PressButton(ButtonBackWhite);
        }

        public void _PressBackBlack() {
            _PressButton(ButtonBackBlack);
        }

        public void _PressImHere() {
            _PressButton(ButtonImHere);
        }

        // The mode popup's choices (step 16.11).
        public void _SetModeStandard() {
            _PressButton(ButtonModeStandard);
        }

        public void _SetModeChess960() {
            _PressButton(ButtonModeChess960);
        }

        public void _SetModePuzzle() {
            _PressButton(ButtonModePuzzle);
        }

        // The Puzzle Controls' (step 16.12).
        public void _PressPuzzleRatingMinus100() {
            _PressButton(ButtonPuzzleRatingMinus100);
        }

        public void _PressPuzzleRatingMinus10() {
            _PressButton(ButtonPuzzleRatingMinus10);
        }

        public void _PressPuzzleRatingPlus10() {
            _PressButton(ButtonPuzzleRatingPlus10);
        }

        public void _PressPuzzleRatingPlus100() {
            _PressButton(ButtonPuzzleRatingPlus100);
        }

        public void _PressPuzzleReset() {
            _PressButton(ButtonPuzzleReset);
        }

        public void _PressPuzzleMode() {
            _PressButton(ButtonPuzzleMode);
        }

        public void _PressPuzzleCalendar() {
            _PressButton(ButtonPuzzleCalendar);
        }

        public void _PressPuzzleHint() {
            _PressButton(ButtonPuzzleHint);
        }

        public void _PressPuzzleShowMove() {
            _PressButton(ButtonPuzzleShowMove);
        }

        public void _PressPuzzleNext() {
            _PressButton(ButtonPuzzleNext);
        }

        // The PGN box's own buttons (step 11.2b).
        public void _PressImport() {
            PlaySound(clickSound);
            _ImportPasted();
        }

        public void _PressPgnClose() {
            PlaySound(clickSound);
            OpenPgnBox(false, false);
            _UpdateButtons();
        }

        // The colour the button for action acts for (ChessRules.White or Black), or ChessRules.NoColor for one that
        // acts for no colour.
        public static int _ButtonColor(int action) {
            if (action == ButtonJoinStartWhite || action == ButtonLeaveWhite || action == ButtonResignWhite
                || action == ButtonDrawWhite || action == ButtonDeclineDrawWhite || action == ButtonTakebackWhite
                || action == ButtonBackWhite) {
                return ChessRules.White;
            }
            if (action == ButtonJoinStartBlack || action == ButtonLeaveBlack || action == ButtonResignBlack
                || action == ButtonDrawBlack || action == ButtonDeclineDrawBlack || action == ButtonTakebackBlack
                || action == ButtonBackBlack) {
                return ChessRules.Black;
            }
            return ChessRules.NoColor;
        }

        static bool IsStepButton(int action) {
            return action == ButtonStepFirst || action == ButtonStepBack || action == ButtonStepForward
                || action == ButtonStepLast;
        }

        static bool IsModeChoice(int action) {
            return action == ButtonModeStandard || action == ButtonModeChess960 || action == ButtonModePuzzle;
        }

        // The mode a choice of the mode popup chooses.
        static int ChoiceMode(int action) {
            if (action == ButtonModeChess960) return ChessGame.ModeChess960;
            if (action == ButtonModePuzzle) return ChessGame.ModePuzzle;
            return ChessGame.ModeStandard;
        }

        // The ply a step button for action steps the replay to: the start, one back, one on, or the game's current
        // position. -1 for any other action (and for one back from the start).
        int StepTarget(int action) {
            if (action == ButtonStepFirst) return 0;
            if (action == ButtonStepBack) return board.replayIndex - 1;
            if (action == ButtonStepForward) return board.replayIndex + 1;
            if (action == ButtonStepLast) return board.moveCount;
            return -1;
        }

        // Whether action's first press only asks "Sure?".
        static bool NeedsConfirm(int action) {
            return action == ButtonReset || action == ButtonResignWhite || action == ButtonResignBlack
                || action == ButtonPuzzleReset;
        }

        static bool IsPuzzleRatingStep(int action) {
            return action >= ButtonPuzzleRatingMinus100 && action <= ButtonPuzzleRatingPlus100;
        }

        // The step of a starting-rating button.
        static int PuzzleRatingStep(int action) {
            if (action == ButtonPuzzleRatingMinus100) return -100;
            if (action == ButtonPuzzleRatingMinus10) return -10;
            if (action == ButtonPuzzleRatingPlus10) return 10;
            return 100;
        }

        // Whether action is one of the Puzzle Controls'.
        static bool IsPuzzleButton(int action) {
            return action >= ButtonPuzzleRatingMinus100 && action <= ButtonPuzzleNext;
        }

        // Whether a press of action is holding (armedUntil): for Resign and Reset that the next press acts, for Draw
        // that it's saying "No!".
        bool IsArmed(int action) {
            return armedUntil[action] > Time.time;
        }

        // Does what the button for action does, for the local player: the board's answer (InputRejected for an unknown
        // action, and for a first press of Resign or Reset, which only asks "Sure?"). Plays the click sound here (step
        // 12.12), and the change's own sound follows on the next Refresh; not for the step buttons, whose step plays
        // the shown position's move sound instead.
        public int _PressButton(int action) {
            if (!IsStepButton(action)) PlaySound(clickSound);
            if (!Utilities.IsValid(board)) return ChessBoard.InputRejected;
            if (NeedsConfirm(action) && _ButtonApplies(action) && !IsArmed(action)) {
                armedUntil[action] = Time.time + ConfirmSeconds;
                _UpdateButtons();
                return ChessBoard.InputRejected;
            }
            if (action >= 0 && action < ButtonCount) armedUntil[action] = 0;
            int result = ChessBoard.InputRejected;
            int color = _ButtonColor(action);
            int step = StepTarget(action);
            if (step >= 0) {
                result = board.StepTo(step);
            } else if (action == ButtonJoinStartWhite || action == ButtonJoinStartBlack) {
                // Hidden on a loaded board, which joins with the Back button and continues instead of starting.
                if (_ButtonApplies(action)) result = board.CanJoin(color) ? board.Join(color) : board.StartGame();
            } else if (action == ButtonLeaveWhite || action == ButtonLeaveBlack) {
                if (_ButtonApplies(action)) result = board.LeaveSeat(color);
            } else if (action == ButtonMode) {
                // Local to this player: opens or closes the popup; the board changes only once a mode is chosen.
                if (_ButtonApplies(ButtonMode)) {
                    modeOptionsOpen = !modeOptionsOpen;
                    result = ChessBoard.InputAccepted;
                }
            } else if (IsModeChoice(action)) {
                if (_ButtonApplies(action)) {
                    modeOptionsOpen = false;
                    result = board.SetMode(ChoiceMode(action));
                    if (result == ChessBoard.InputAccepted && action == ButtonModePuzzle) puzzleFlow = true;
                }
            } else if (action == ButtonClockMore || action == ButtonClockLess) {
                int nextBase = NextBase(action == ButtonClockMore);
                if (nextBase != NoStep) {
                    result = board.SetClock(nextBase, nextBase == ChessArbiter.NoClock
                        || board.baseTime == ChessArbiter.NoClock ? 0 : board.increment);
                }
            } else if (action == ButtonIncrementMore || action == ButtonIncrementLess) {
                int nextIncrement = NextIncrement(action == ButtonIncrementMore);
                if (nextIncrement != NoStep) result = board.SetClock(board.baseTime, nextIncrement);
            } else if (action == ButtonReset) {
                result = board.ResetBoard();
            } else if (action == ButtonResignWhite || action == ButtonResignBlack) {
                result = board.Resign(color);
            } else if (action == ButtonDrawWhite || action == ButtonDrawBlack) {
                result = PressDraw(action, color);
            } else if (action == ButtonDeclineDrawWhite || action == ButtonDeclineDrawBlack) {
                result = board.DeclineDraw(color);
            } else if (action == ButtonEnterReplay) {
                result = board.EnterReplay();
            } else if (action == ButtonTakebackWhite || action == ButtonTakebackBlack) {
                if (board.CanContinue()) result = board.ContinueGame();
                else if (board.CanAcceptTakeback(color)) result = board.AcceptTakeback(color);
                else result = board.RequestTakeback(color);
            } else if (action == ButtonBackWhite || action == ButtonBackBlack) {
                if (board.CanDeclineTakeback(color)) result = board.DeclineTakeback(color);
                else if (board.CanLeaveReplay()) result = board.LeaveReplay();
                else if (board.lifecycle == ChessBoard.LifecycleLoaded && board.CanJoin(color)) result = board.Join(color);
                else if (board.lifecycle == ChessBoard.LifecycleLoaded) result = board.LeaveSeat(color);
            } else if (IsPuzzleButton(action)) {
                result = PressPuzzleButton(action);
            } else if (action == ButtonImHere) {
                if (_ButtonApplies(action)) result = board.ConfirmPresence();
            } else if (action == ButtonLoadHere) {
                // The board clears the pick once loaded. A game it has to import (a personal game from an earlier
                // session) shows its progress and failure as a pasted one's: set first, since the board tells its
                // listeners the import started before it returns.
                importWatched = true;
                result = board.LoadSelectedGame();
                if (board.importStatus != ChessBoard.ImportRunning) importWatched = false;
            } else if (action == ButtonPgn) {
                // Local to this player: nothing on the board changes.
                if (_ButtonApplies(ButtonPgn)) {
                    OpenPgnBox(!pgnShown || pgnPasting, false);
                    result = ChessBoard.InputAccepted;
                }
            } else if (action == ButtonLoadPgn) {
                // Local too: the board changes only once an import has finished.
                if (_ButtonApplies(ButtonLoadPgn)) {
                    OpenPgnBox(!pgnShown || !pgnPasting, true);
                    result = ChessBoard.InputAccepted;
                }
            }
            // A refusal tells nobody, so the buttons are brought up to date here too.
            _UpdatePuzzle();
            _UpdateButtons();
            if (IsPuzzleButton(action)) _UpdateStatus();
            return result;
        }

        // A Puzzle Controls button pressed on the player's client (refused where it doesn't apply or is greyed out):
        // a step of the starting rating, Reset (the second press: every profile key cleared), Rated / Daily (the
        // board's puzzleDaily), Calendar (opens and closes it, step 16.13), Hint, Show Next Move, and Next
        // (PressPuzzleNext).
        int PressPuzzleButton(int action) {
            if (!_ButtonApplies(action) || !_ButtonEnabled(action)) return ChessBoard.InputRejected;
            puzzleFlow = true;
            if (IsPuzzleRatingStep(action)) {
                puzzleStartRating += PuzzleRatingStep(action);
                return ChessBoard.InputAccepted;
            }
            if (action == ButtonPuzzleReset) {
                ChessPuzzleProfile._Reset(puzzleProfilePrefix);
                puzzleStartRating = (int)ChessGlicko.StartRating;
                return ChessBoard.InputAccepted;
            }
            if (action == ButtonPuzzleMode) return board.SetPuzzleDaily(!board.puzzleDaily);
            if (action == ButtonPuzzleCalendar) {
                puzzleCalendarOpen = !puzzleCalendarOpen;
                if (puzzleCalendarOpen && Utilities.IsValid(puzzleCalendar)) puzzleCalendar._Open();
                return ChessBoard.InputAccepted;
            }
            if (action == ButtonPuzzleHint) return board.PuzzleHint();
            if (action == ButtonPuzzleShowMove) return board.PuzzleShowMove();
            return PressPuzzleNext();
        }

        // The Draw button: claims when a claim is there; otherwise accepts the other side's offer, or offers; and says
        // "No!" for a moment where it can do none of them.
        int PressDraw(int action, int color) {
            if (board.CanClaimDraw()) return board.ClaimDraw();
            if (board.CanAcceptDraw(color)) return board.AcceptDraw(color);
            if (board.CanOfferDraw(color)) return board.OfferDraw(color);
            if (_ButtonApplies(action)) armedUntil[action] = Time.time + DrawNoSeconds;
            return ChessBoard.InputRejected;
        }

        // No step to take on a clock button (ChessArbiter.NoClock, -1, is a value a step can land on).
        const int NoStep = -2;

        // The base time after the board's in clockBaseSteps, up or down: below the shortest is no clock, above no clock
        // the shortest. A time between two steps (a loaded game's) goes to the nearer one that way. NoStep at either
        // end.
        int NextBase(bool more) {
            int current = board.baseTime;
            if (more) {
                for (int i = 0; i < clockBaseSteps.Length; i++) {
                    if (current == ChessArbiter.NoClock || clockBaseSteps[i] > current) return clockBaseSteps[i];
                }
                return NoStep;
            }
            if (current == ChessArbiter.NoClock) return NoStep;
            for (int i = clockBaseSteps.Length - 1; i >= 0; i--) {
                if (clockBaseSteps[i] < current) return clockBaseSteps[i];
            }
            return ChessArbiter.NoClock;
        }

        // The increment after the board's in clockIncrementSteps, up or down; NoStep at either end and with no clock,
        // which has no increment.
        int NextIncrement(bool more) {
            if (board.baseTime == ChessArbiter.NoClock) return NoStep;
            int current = board.increment;
            if (more) {
                for (int i = 0; i < clockIncrementSteps.Length; i++) {
                    if (clockIncrementSteps[i] > current) return clockIncrementSteps[i];
                }
                return NoStep;
            }
            for (int i = clockIncrementSteps.Length - 1; i >= 0; i--) {
                if (clockIncrementSteps[i] < current) return clockIncrementSteps[i];
            }
            return NoStep;
        }

        // Whether the button for action applies to the local player now, so it's shown.
        public bool _ButtonApplies(int action) {
            if (!Utilities.IsValid(board)) return false;
            int color = _ButtonColor(action);
            int lifecycle = board.lifecycle;
            if (action == ButtonJoinStartWhite || action == ButtonJoinStartBlack) {
                if (lifecycle == ChessBoard.LifecycleLoaded) return false;
                // With Puzzle chosen, the Puzzle Controls' Next starts instead (16.12).
                if (lifecycle == ChessBoard.LifecycleLobby && board.mode == ChessGame.ModePuzzle) {
                    return board.CanJoin(color);
                }
                return board.CanJoin(color)
                    || (lifecycle == ChessBoard.LifecycleLobby && board.IsPlayer(ChessUtil._LocalName("")));
            }
            if (IsPuzzleButton(action)) return PuzzleButtonApplies(action);
            if (action == ButtonLeaveWhite || action == ButtonLeaveBlack) {
                return lifecycle == ChessBoard.LifecycleLobby && board.CanLeaveSeat(color);
            }
            if (action == ButtonMode) return board.CanSetMode();
            if (IsModeChoice(action)) return _ModeOptionsShown();
            if (action == ButtonClockMore || action == ButtonClockLess || action == ButtonIncrementMore
                || action == ButtonIncrementLess) {
                return _ClockSetupShown();
            }
            if (action == ButtonReset) return board.CanReset();
            if (action == ButtonLoadHere) {
                return board.CanLoadGame() && Utilities.IsValid(board.arbiter) && board.arbiter.HasSelection();
            }
            if (action == ButtonPgn) return board.moveCount > 0;
            if (action == ButtonLoadPgn) return board.CanImport();
            if (IsStepButton(action)) return board.CanControlReplay();
            if (action == ButtonResignWhite || action == ButtonResignBlack) return board.CanResign(color);
            if (action == ButtonDrawWhite || action == ButtonDrawBlack) {
                // CanResign: the game is running and the local player has this seat.
                return board.CanResign(color) && (board.IsGameSettingOn(ChessArbiter.SettingDrawAgreement)
                    || board.IsGameSettingOn(ChessArbiter.SettingThreefoldRepetition)
                    || board.IsGameSettingOn(ChessArbiter.SettingFiftyMoveRule));
            }
            if (action == ButtonDeclineDrawWhite || action == ButtonDeclineDrawBlack) {
                return board.CanDeclineDraw(color);
            }
            if (action == ButtonEnterReplay) return board.CanEnterReplay();
            if (action == ButtonTakebackWhite || action == ButtonTakebackBlack) {
                return board.CanContinue() || board.CanAcceptTakeback(color) || board.CanRequestTakeback(color);
            }
            if (action == ButtonBackWhite || action == ButtonBackBlack) {
                return board.CanDeclineTakeback(color) || board.CanLeaveReplay()
                    || (lifecycle == ChessBoard.LifecycleLoaded && (board.CanJoin(color) || board.CanLeaveSeat(color)));
            }
            if (action == ButtonImHere) return _ResetWarningKindAt(board._ServerTime()) != ResetWarningNone;
            return false;
        }

        // The Puzzle Controls' buttons show only on the puzzle table's player's client: the starting rating's steps
        // in rated mode before the rating is set, Reset once it is (both once the profile can be read), Rated / Daily,
        // Calendar and Next always, Hint and Show Next Move in a session.
        bool PuzzleButtonApplies(int action) {
            if (!_IsPuzzlePlayer()) return false;
            if (IsPuzzleRatingStep(action)) return puzzleProfileReady && !board.puzzleDaily && !PuzzleRatingSet();
            if (action == ButtonPuzzleReset) return PuzzleRatingSet();
            if (action == ButtonPuzzleHint || action == ButtonPuzzleShowMove) return board.IsPuzzleSession();
            return true;
        }

        // Whether a shown Puzzle Controls button can be pressed: a rating step only within the starting ratings,
        // Calendar only in daily mode, Hint and Show Next Move on the player's turn (Hint once per move), Next once
        // the profile can be read, not while a puzzle is being fetched, and not at the calendar's end in daily mode.
        bool PuzzleButtonEnabled(int action) {
            if (IsPuzzleRatingStep(action)) {
                int next = puzzleStartRating + PuzzleRatingStep(action);
                return next >= ChessGlicko.MinStartRating && next <= ChessGlicko.MaxStartRating;
            }
            if (action == ButtonPuzzleCalendar) return board.puzzleDaily;
            if (action == ButtonPuzzleHint) return board.CanPuzzleHint();
            if (action == ButtonPuzzleShowMove) return board.CanPuzzleShowMove();
            if (action == ButtonPuzzleNext) {
                if (!puzzleProfileReady) return false;
                if (board.lifecycle == ChessBoard.LifecycleLobby) return board.CanStartPuzzle();
                return board.IsPuzzleSession() && puzzleRequest == PuzzleRequestNone && !_PuzzleAtCalendarEnd();
            }
            return true;
        }

        // Next's label: Start in the lobby (and in a session before its first puzzle), Skip Puzzle while one is under
        // way, Next Puzzle once it's solved or while the next is awaited.
        string PuzzleNextText() {
            if (board.lifecycle == ChessBoard.LifecycleLobby || board.puzzleId.Length == 0) return textPuzzleNextStart;
            int state = board.puzzleState;
            return state == ChessBoard.PuzzleOpponent || state == ChessBoard.PuzzlePlaying
                ? textPuzzleNextSkip : textPuzzleNextNext;
        }

        // Whether the button for action, while shown, can be pressed: a step button only where it steps somewhere, a
        // clock button only where there's a step left, Join/Start's Start only with both seats filled, every other
        // button always (it's hidden otherwise).
        public bool _ButtonEnabled(int action) {
            if (!Utilities.IsValid(board)) return false;
            if (IsStepButton(action)) {
                int step = StepTarget(action);
                return step >= 0 && board.CanStepTo(step);
            }
            if (action == ButtonClockMore) return NextBase(true) != NoStep;
            if (action == ButtonClockLess) return NextBase(false) != NoStep;
            if (action == ButtonIncrementMore) return NextIncrement(true) != NoStep;
            if (action == ButtonIncrementLess) return NextIncrement(false) != NoStep;
            if (action == ButtonJoinStartWhite || action == ButtonJoinStartBlack) {
                return board.CanJoin(_ButtonColor(action)) || board.CanStartGame();
            }
            // Greyed out with both seats taken (or a player in both) and with no puzzle source (CanChoosePuzzle).
            if (action == ButtonModePuzzle) return board.CanChoosePuzzle();
            if (IsPuzzleButton(action)) return PuzzleButtonEnabled(action);
            return true;
        }

        // The label of the button for action. The arrows and the clock's signs are the same in every language.
        public string _ButtonText(int action) {
            string[] texts = _GameTexts();
            bool valid = Utilities.IsValid(board);
            int color = _ButtonColor(action);
            if (action == ButtonJoinStartWhite || action == ButtonJoinStartBlack) {
                return valid && !board.CanJoin(color) ? textStart : textJoin;
            }
            if (action == ButtonLeaveWhite || action == ButtonLeaveBlack) return textLeave;
            if (action == ButtonMode) {
                int mode = valid ? board.mode : ChessGame.ModeStandard;
                return I18n.Format(textMode, new string[] { "mode", _ModeText(texts, mode) });
            }
            if (IsModeChoice(action)) return _ModeText(texts, ChoiceMode(action));
            if (action == ButtonClockMore) return "+";
            if (action == ButtonClockLess) return "-";
            if (action == ButtonIncrementMore) return "++";
            if (action == ButtonIncrementLess) return "--";
            if (action == ButtonReset) return IsArmed(action) ? textSure : textReset;
            if (action == ButtonResignWhite || action == ButtonResignBlack) {
                return IsArmed(action) ? textSure : textResign;
            }
            if (action == ButtonDrawWhite || action == ButtonDrawBlack) return IsArmed(action) ? textDrawNo : textDraw;
            if (action == ButtonDeclineDrawWhite || action == ButtonDeclineDrawBlack) return textDeclineDraw;
            if (action == ButtonEnterReplay) return textReplay;
            if (action == ButtonStepFirst) return "<<";
            if (action == ButtonStepBack) return "<";
            if (action == ButtonStepForward) return ">";
            if (action == ButtonStepLast) return ">>";
            if (action == ButtonTakebackWhite || action == ButtonTakebackBlack) {
                if (!valid || board.CanContinue()) return textContinue;
                return board.CanAcceptTakeback(color) ? textAcceptTakeback : textTakeBackToHere;
            }
            if (action == ButtonBackWhite || action == ButtonBackBlack) {
                if (!valid) return textBackToGame;
                if (board.CanDeclineTakeback(color)) return textDeclineTakeback;
                if (board.CanLeaveReplay()) return textBackToGame;
                return board.CanJoin(color) ? textJoin : textLeave;
            }
            if (action == ButtonLoadHere) return textLoadHere;
            if (action == ButtonPgn) return pgnShown && !pgnPasting ? textHidePgn : textPgn;
            if (action == ButtonLoadPgn) return pgnShown && pgnPasting ? textHidePgn : textLoadPgn;
            if (action == ButtonImHere) return textImHere;
            if (IsPuzzleRatingStep(action)) {
                int step = PuzzleRatingStep(action);
                return step > 0 ? "+" + step : step.ToString();
            }
            if (action == ButtonPuzzleReset) return IsArmed(action) ? textPuzzleResetSure : textPuzzleReset;
            if (action == ButtonPuzzleMode) {
                return I18n.Format(textMode, new string[] {
                    "mode", valid && board.puzzleDaily ? textPuzzleModeDaily : textPuzzleModeRated });
            }
            if (action == ButtonPuzzleCalendar) return textPuzzleCalendar;
            if (action == ButtonPuzzleHint) return textPuzzleHint;
            if (action == ButtonPuzzleShowMove) return textPuzzleShowMove;
            if (action == ButtonPuzzleNext) return valid ? PuzzleNextText() : textPuzzleNextStart;
            return "";
        }

        // A time control as players say it: "No clock", "5+3" (minutes plus seconds), or "45s+0" for a base that
        // isn't whole minutes.
        public string _ClockText(int baseSeconds, int incrementSeconds) {
            return _ClockTextFor(_GameTexts(), baseSeconds, incrementSeconds);
        }

        public static string _ClockTextFor(string[] texts, int baseSeconds, int incrementSeconds) {
            if (baseSeconds == ChessArbiter.NoClock) return texts[TextClockNone];
            string increment = incrementSeconds.ToString();
            if (baseSeconds % 60 == 0) {
                return I18n.Format(texts[TextClockMinutes], new string[] {
                    "minutes", (baseSeconds / 60).ToString(), "increment", increment });
            }
            return I18n.Format(texts[TextClockSeconds], new string[] {
                "seconds", baseSeconds.ToString(), "increment", increment });
        }

        // ---- Panels ----

        // Mode Setup: while the mode or the clock can be chosen.
        public bool _ModeSetupShown() {
            return Utilities.IsValid(board) && (board.CanSetMode() || board.CanSetClock());
        }

        // Mode Setup's clock part and its buttons: while the clock can be chosen, but not with Puzzle chosen (a
        // puzzle session has no clock).
        public bool _ClockSetupShown() {
            return Utilities.IsValid(board) && board.CanSetClock() && board.mode != ChessGame.ModePuzzle;
        }

        // The mode popup: while the local player has opened it and can still choose the mode.
        public bool _ModeOptionsShown() {
            return modeOptionsOpen && Utilities.IsValid(board) && board.CanSetMode();
        }

        // The Reset button's panel: while the board isn't reset and the local player may reset it.
        public bool _ResetPanelShown() {
            return Utilities.IsValid(board) && board.CanReset();
        }

        // Pre-game: before a game, outside replay (a loaded board is always in replay).
        public bool _PreGameShown() {
            if (!Utilities.IsValid(board) || board.replayMode) return false;
            return board.lifecycle == ChessBoard.LifecycleReset || board.lifecycle == ChessBoard.LifecycleLobby;
        }

        // In-game: a game in progress, or ended (Resign and Draw hidden; Replay and Export PGN are still needed),
        // outside replay. Not in a puzzle session, which has the Puzzle Controls instead.
        public bool _InGameShown() {
            if (!Utilities.IsValid(board) || board.replayMode || board.IsPuzzleSession()) return false;
            return board.lifecycle == ChessBoard.LifecycleInGame || board.lifecycle == ChessBoard.LifecycleEnded;
        }

        // The Replay Controls: in replay (never in puzzle mode).
        public bool _ReplayShown() {
            return Utilities.IsValid(board) && board.replayMode && !board.IsPuzzleSession();
        }

        // ---- Puzzle mode (step 16.12; docs/puzzles.md) ----

        // The end of the table whose Puzzle Controls and status bar show, to everyone: the seat of the puzzle table's
        // player (Puzzle chosen in the lobby, or a session, with a seat taken); ChessRules.NoColor otherwise.
        public int _PuzzleEnd() {
            if (!Utilities.IsValid(board) || board.mode != ChessGame.ModePuzzle) return ChessRules.NoColor;
            int lifecycle = board.lifecycle;
            if (lifecycle != ChessBoard.LifecycleLobby && lifecycle != ChessBoard.LifecycleInGame) {
                return ChessRules.NoColor;
            }
            if (board.whitePlayer.Length != 0) return ChessRules.White;
            return board.blackPlayer.Length != 0 ? ChessRules.Black : ChessRules.NoColor;
        }

        // Whether the local player is the puzzle table's player, whose client shows the Puzzle Controls' buttons,
        // asks the puzzle source and keeps the rating.
        public bool _IsPuzzlePlayer() {
            return _PuzzleEnd() != ChessRules.NoColor && board.IsPlayer(ChessUtil._LocalName(""));
        }

        // The local player's PlayerData has been restored, so their puzzle profile can be read and written.
        public override void OnPlayerRestored(VRCPlayerApi player) {
            if (!Utilities.IsValid(player) || !player.isLocal) return;
            puzzleProfileReady = true;
            dirty = true;
        }

        // Whether the local player's puzzle rating has been set (Start pressed since the last reset).
        bool PuzzleRatingSet() {
            return puzzleProfileReady && ChessPuzzleProfile._IsSet(Networking.LocalPlayer, puzzleProfilePrefix);
        }

        // The rating the player's client shows: the profile's once set, else the starting rating being chosen.
        int OwnPuzzleRating() {
            if (!PuzzleRatingSet()) return puzzleStartRating;
            return Mathf.RoundToInt(ChessPuzzleProfile._Rating(Networking.LocalPlayer, puzzleProfilePrefix));
        }

        // The Puzzle Controls' rating: the profile's on the player's client ("" until their PlayerData is restored),
        // the board's puzzlePlayerRating (sent by the player's client) elsewhere ("" until it has been sent).
        public string _PuzzleRatingText() {
            if (_PuzzleEnd() == ChessRules.NoColor) return "";
            if (_IsPuzzlePlayer()) return puzzleProfileReady ? OwnPuzzleRating().ToString() : "";
            return board.puzzlePlayerRating > 0 ? board.puzzlePlayerRating.ToString() : "";
        }

        // The status bars' text (docs/puzzles.md, Who sees what): in the lobby, Press Start (or, on the player's
        // client before their PlayerData is restored, that the rating is loading); in a session, why the last request
        // failed (on the player's client), "loading" while the board waits for a puzzle, otherwise the colour to find
        // the move for (and that the last move was wrong, or that the puzzle is unrated now), or once solved, solved
        // or failed with the rating change or unrated; then the puzzle's id, with its date for a daily one. "" away
        // from a puzzle table.
        public string _PuzzleStatusText() {
            if (_PuzzleEnd() == ChessRules.NoColor) return "";
            bool player = _IsPuzzlePlayer();
            if (!board.IsPuzzleSession()) {
                return player && !puzzleProfileReady ? textPuzzleStatusProfileLoading : textPuzzleStatusLobby;
            }
            int state = board.puzzleState;
            if (state == ChessBoard.PuzzleLoading) {
                if (player && puzzleFailReason != 0 && puzzleRequest == PuzzleRequestNone) return PuzzleFailText();
                return textPuzzleStatusLoading;
            }
            string text;
            bool daily = board.puzzleDate.Length != 0;
            if (state == ChessBoard.PuzzleSolved) {
                string result = board.puzzleFailed ? textPuzzleStatusFailed : textPuzzleStatusSolved;
                int recorded = board.puzzleResult;
                if (!daily && (recorded == ChessBoard.PuzzleResultWin || recorded == ChessBoard.PuzzleResultLoss)) {
                    int change = board.puzzleRatingChange;
                    text = I18n.Format(textPuzzleStatusResultRated, new string[] {
                        "result", result, "change", (change >= 0 ? "+" : "") + change });
                } else {
                    text = I18n.Format(textPuzzleStatusResultUnrated, new string[] { "result", result });
                }
            } else {
                text = board.PuzzleColor() == ChessRules.Black ? textPuzzleStatusFindBlack : textPuzzleStatusFindWhite;
                if (board.puzzleFailed) {
                    text = ChessUtil._AddLine(text, textPuzzleStatusWrong);
                } else if (!daily && board.puzzleResult == ChessBoard.PuzzleResultUnrated) {
                    text = ChessUtil._AddLine(text, textPuzzleStatusUnrated);
                }
            }
            string id = daily
                ? I18n.Format(textPuzzleStatusIdDaily, new string[] { "date", board.puzzleDate, "id", board.puzzleId })
                : I18n.Format(textPuzzleStatusId, new string[] { "id", board.puzzleId });
            return ChessUtil._AddLine(text, id);
        }

        // Why the last request failed, for the status bars.
        string PuzzleFailText() {
            if (puzzleFailReason == ChessPuzzleSource.FailNoDay) {
                return I18n.Format(textPuzzleErrorNoDay, new string[] { "date", puzzleFailDate });
            }
            if (puzzleFailReason == ChessPuzzleSource.FailNoPuzzle) {
                if (puzzleFailDate.Length == 0) return textPuzzleErrorNoPuzzle;
                return I18n.Format(textPuzzleErrorNoDailyPuzzle, new string[] { "date", puzzleFailDate });
            }
            return I18n.Format(textPuzzleErrorDownload, new string[] { "error", puzzleFailError });
        }

        // On the player's client, after every change and press: a result the board has recorded for the puzzle on
        // it is applied to the profile once (a rated puzzle's win or loss through ChessGlicko, its rating and change
        // sent to the board; an unrated one's id only remembered, so it isn't given again), and the rating shown is
        // sent to the board for everyone else (SetPuzzlePlayerRating). A failure is forgotten away from a session.
        public void _UpdatePuzzle() {
            if (!Utilities.IsValid(board)) return;
            if (!board.IsPuzzleSession()) puzzleFailReason = 0;
            if (!_IsPuzzlePlayer() || !board.puzzleDaily) puzzleCalendarOpen = false;
            if (!_IsPuzzlePlayer()) puzzleFlow = false;
            if (!puzzleFlow || !puzzleProfileReady) return;
            string id = board.puzzleId;
            int result = board.puzzleResult;
            if (board.IsPuzzleSession() && id.Length != 0 && id != puzzleResultSeen
                && result != ChessBoard.PuzzleResultNone) {
                puzzleResultSeen = id;
                bool rated = board.puzzleDate.Length == 0;
                if (rated && (result == ChessBoard.PuzzleResultWin || result == ChessBoard.PuzzleResultLoss)) {
                    int before = OwnPuzzleRating();
                    float rating;
                    float deviation;
                    float volatility;
                    if (ChessPuzzleProfile._ApplyResult(puzzleProfilePrefix, id, board.puzzleRating, board.puzzleThemes,
                            result == ChessBoard.PuzzleResultWin, out rating, out deviation, out volatility)) {
                        int after = Mathf.RoundToInt(rating);
                        board.SetPuzzlePlayerRating(after, after - before);
                    }
                } else if (rated) {
                    ChessPuzzleProfile._Remember(puzzleProfilePrefix, id);
                }
            }
            int shown = OwnPuzzleRating();
            if (board.puzzlePlayerRating != shown) board.SetPuzzlePlayerRating(shown, board.puzzleRatingChange);
        }

        // The Puzzle Controls' Next: Start in the lobby (setting the rating first, in rated mode, if it isn't set),
        // then Skip Puzzle or Next Puzzle: the puzzle on the board left as it is (PuzzleSkip) and the next one asked
        // for (_RequestNextPuzzle).
        int PressPuzzleNext() {
            if (!_ButtonApplies(ButtonPuzzleNext) || !_ButtonEnabled(ButtonPuzzleNext)) return ChessBoard.InputRejected;
            if (board.lifecycle == ChessBoard.LifecycleLobby) {
                int started = board.StartPuzzle();
                if (started != ChessBoard.InputAccepted) return started;
            } else if (board.CanPuzzleSkip()) {
                board.PuzzleSkip();
            }
            _RequestNextPuzzle();
            return ChessBoard.InputAccepted;
        }

        // Sets the starting rating chosen (puzzleStartRating) if the rating isn't set yet.
        void SetPuzzleStart() {
            if (puzzleProfileReady && !PuzzleRatingSet()) {
                ChessPuzzleProfile._SetStart(puzzleProfilePrefix, puzzleStartRating);
            }
        }

        // Asks for the next puzzle for the session (on the player's client): a rated one near the player's rating
        // avoiding their recent ones; in daily mode the daily date's (the last daily played, or the newest day with
        // a puzzle), or, when the board shows that date's puzzle already, the nearest day with a puzzle in the
        // calendar's direction (crossing into the next year's file at a year's end). Public for tests.
        public void _RequestNextPuzzle() {
            if (!Utilities.IsValid(board) || !board.IsPuzzleSession()) return;
            puzzleFailReason = 0;
            if (!board.puzzleDaily) {
                SetPuzzleStart();
                VRCPlayerApi local = Networking.LocalPlayer;
                SendPuzzleRequest(PuzzleRequestRated, OwnPuzzleRating(), 0,
                    ChessPuzzleProfile._Recent(local, puzzleProfilePrefix));
                return;
            }
            if (puzzleDailyDate.Length == 0) {
                puzzleDailyDate = ChessPuzzleProfile._LastDaily(Networking.LocalPlayer, puzzleProfilePrefix);
            }
            int year;
            int month;
            int day;
            if (!ChessPuzzleData._ParseDate(puzzleDailyDate, out year, out month, out day)) {
                // No day yet: the newest day with a puzzle, from the newest year's end.
                puzzleDailyDate = "";
                AskPuzzleYear(NewestDailyYear(), -1, false);
                return;
            }
            if (board.puzzleDate != puzzleDailyDate) {
                SendPuzzleRequest(PuzzleRequestDaily, year, ChessPuzzleData._DayIndex(year, month, day), "");
                return;
            }
            int direction = PuzzleDirection();
            if (puzzleDailyYear != year || puzzleDailyYearIds == null) {
                AskPuzzleYear(year, direction, true);
                return;
            }
            TakeDayFrom(year, ChessPuzzleData._DayIndex(year, month, day), direction);
        }

        // The calendar's Next direction (the profile's).
        int PuzzleDirection() {
            return ChessPuzzleProfile._Direction(Networking.LocalPlayer, puzzleProfilePrefix);
        }

        // The newest daily year: the manifest's once known, else this year (UTC).
        int NewestDailyYear() {
            return puzzleDailyFirst <= puzzleDailyLast ? puzzleDailyLast : DateTime.UtcNow.Year;
        }

        // Asks for year's days, to take the nearest day with a puzzle in direction from the daily date (stepping) or
        // from the year's end.
        void AskPuzzleYear(int year, int direction, bool stepping) {
            puzzleYearDirection = direction;
            puzzleYearStepping = stepping;
            SendPuzzleRequest(PuzzleRequestYear, year, 0, "");
        }

        // From the known days of year (puzzleDailyYearIds), the nearest day with a puzzle in direction from the day
        // of index (-1 or the year's length for its ends): asked for, or, with none left in the year, the next year
        // in that direction within the manifest's daily years asked for from its end; with none there either, the
        // request fails as no puzzle.
        void TakeDayFrom(int year, int index, int direction) {
            int found = ChessPuzzleData._StepDay(puzzleDailyYearIds, index, direction);
            if (found >= 0) {
                SendPuzzleRequest(PuzzleRequestDaily, year, found, "");
                return;
            }
            int next = year + direction;
            bool known = puzzleDailyFirst <= puzzleDailyLast;
            if (known ? next >= puzzleDailyFirst && next <= puzzleDailyLast
                : next >= ChessPuzzleSource.FirstDailyYear && next <= DateTime.UtcNow.Year) {
                AskPuzzleYear(next, direction, false);
                return;
            }
            puzzleFailReason = ChessPuzzleSource.FailNoPuzzle;
            puzzleFailError = "";
            puzzleFailDate = puzzleDailyDate;
        }

        // Whether Next can't move on in daily mode: the board shows the daily date's puzzle, and no later (earlier)
        // day has one, in its year or in the manifest's next daily year that way. False while that isn't known yet.
        public bool _PuzzleAtCalendarEnd() {
            if (!Utilities.IsValid(board) || !board.puzzleDaily || puzzleDailyDate.Length == 0
                || board.puzzleDate != puzzleDailyDate) {
                return false;
            }
            int year;
            int month;
            int day;
            if (!ChessPuzzleData._ParseDate(puzzleDailyDate, out year, out month, out day)) return false;
            if (puzzleDailyYear != year || puzzleDailyYearIds == null) return false;
            int direction = PuzzleDirection();
            if (ChessPuzzleData._StepDay(puzzleDailyYearIds, ChessPuzzleData._DayIndex(year, month, day), direction)
                >= 0) {
                return false;
            }
            if (puzzleDailyFirst > puzzleDailyLast) return false;
            int next = year + direction;
            return next < puzzleDailyFirst || next > puzzleDailyLast;
        }

        // Whether the calendar shows: open, on the puzzle table's player's client, in daily mode, and not while the
        // reset warning shows (it comes back once the warning goes).
        public bool _PuzzleCalendarShown() {
            return puzzleCalendarOpen && Utilities.IsValid(board) && _IsPuzzlePlayer() && board.puzzleDaily
                && _ResetWarningKindAt(board._ServerTime()) == ResetWarningNone;
        }

        // Whether the calendar's OK can play a day now: on the player's client, in daily mode, with their profile
        // read, no puzzle being fetched, and the board able to start the session (the lobby) or take a puzzle.
        public bool _CanPlayPuzzleDay() {
            if (!Utilities.IsValid(board) || !_IsPuzzlePlayer() || !board.puzzleDaily || !puzzleProfileReady
                || puzzleRequest != PuzzleRequestNone) {
                return false;
            }
            return board.lifecycle == ChessBoard.LifecycleLobby ? board.CanStartPuzzle() : board.CanLoadPuzzle();
        }

        // The calendar's OK: the day becomes the daily date and its puzzle is asked for (the session started first in
        // the lobby, a puzzle under way skipped as Next does), and the calendar closes. Refused where
        // _CanPlayPuzzleDay says, or for a date that isn't one.
        public int _PlayPuzzleDay(int year, int month, int day) {
            if (!ChessPuzzleData._IsDate(year, month, day) || !_CanPlayPuzzleDay()) return ChessBoard.InputRejected;
            puzzleFlow = true;
            if (board.lifecycle == ChessBoard.LifecycleLobby) {
                int started = board.StartPuzzle();
                if (started != ChessBoard.InputAccepted) return started;
            } else if (board.CanPuzzleSkip()) {
                board.PuzzleSkip();
            }
            puzzleCalendarOpen = false;
            puzzleFailReason = 0;
            puzzleDailyDate = ChessPuzzleData._DateText(year, month, day);
            SendPuzzleRequest(PuzzleRequestDaily, year, ChessPuzzleData._DayIndex(year, month, day), "");
            _UpdatePuzzle();
            _UpdateButtons();
            _UpdateStatus();
            return ChessBoard.InputAccepted;
        }

        // Sends a request to the arbiter's puzzle source (or, held for tests, only records it): a rated puzzle near
        // a (rating) avoiding recent, the daily puzzle of year a's day of index b, or year a's days.
        void SendPuzzleRequest(int kind, int a, int b, string recent) {
            puzzleRequest = kind;
            puzzleRequestRating = kind == PuzzleRequestRated ? a : 0;
            puzzleRequestYear = kind == PuzzleRequestRated ? 0 : a;
            puzzleRequestDay = kind == PuzzleRequestDaily ? b : 0;
            if (kind == PuzzleRequestDaily) {
                int month;
                int day;
                ChessPuzzleData._DateOfDayIndex(a, b, out month, out day);
                puzzleFailDate = ChessPuzzleData._DateText(a, month, day);
            } else {
                puzzleFailDate = kind == PuzzleRequestYear ? a.ToString() : "";
            }
            if (puzzleRequestsHeld) return;
            ChessPuzzleSource source = _PuzzleSource();
            if (!Utilities.IsValid(source)) {
                _TakePuzzleFailure(ChessPuzzleSource.FailDownload, "");
                return;
            }
            if (kind == PuzzleRequestRated) {
                source.RequestRatedPuzzle(this, a, recent);
            } else if (kind == PuzzleRequestDaily) {
                int month;
                int day;
                ChessPuzzleData._DateOfDayIndex(a, b, out month, out day);
                source.RequestDailyPuzzle(this, a, month, day);
            } else {
                source.RequestDailyYear(this, a);
            }
        }

        // The arbiter's puzzle source, null for none. Public for the calendar.
        public ChessPuzzleSource _PuzzleSource() {
            if (!Utilities.IsValid(board) || !Utilities.IsValid(board.arbiter)) return null;
            return board.arbiter.puzzleSource;
        }

        // The puzzle source's answers (ChessPuzzleSource.EventReady, EventYearReady, EventFailed), read from its
        // fields and handed on.
        public void _OnPuzzleReady() {
            ChessPuzzleSource source = _PuzzleSource();
            if (!Utilities.IsValid(source)) return;
            NoteManifest(source);
            _TakePuzzle(source.puzzleId, source.puzzleFen, source.puzzleSolution, source.puzzleRating,
                source.puzzleThemes, source.puzzleDate);
        }

        public void _OnPuzzleYearReady() {
            ChessPuzzleSource source = _PuzzleSource();
            if (!Utilities.IsValid(source)) return;
            NoteManifest(source);
            _TakePuzzleYear(source.answerYear, source.yearIds);
        }

        public void _OnPuzzleFailed() {
            ChessPuzzleSource source = _PuzzleSource();
            if (!Utilities.IsValid(source)) return;
            NoteManifest(source);
            _TakePuzzleFailure(source.failReason, source.failError);
        }

        // The manifest's daily years, once the source has it.
        void NoteManifest(ChessPuzzleSource source) {
            if (!source.manifestLoaded) return;
            puzzleDailyFirst = source.dailyFirst;
            puzzleDailyLast = source.dailyLast;
        }

        // A puzzle answered: loaded onto the board, if the session still waits for one of that kind (an answer of the
        // other kind, after Rated / Daily was switched, asks again). A daily one's date becomes the daily date and the
        // last daily played. Public for tests, which answer held requests with it.
        public void _TakePuzzle(string id, string fen, int[] solution, int rating, string themes, string date) {
            int asked = puzzleRequest;
            puzzleRequest = PuzzleRequestNone;
            if (asked == PuzzleRequestNone || !Utilities.IsValid(board) || !board.CanLoadPuzzle()) return;
            bool daily = date != null && date.Length != 0;
            if (daily != board.puzzleDaily) {
                if (board.puzzleState == ChessBoard.PuzzleLoading) _RequestNextPuzzle();
                return;
            }
            if (board.LoadPuzzle(id, fen, solution, rating, themes, daily ? date : "") != ChessBoard.InputAccepted) {
                puzzleFailReason = ChessPuzzleSource.FailNoPuzzle;
                return;
            }
            if (daily) {
                puzzleDailyDate = date;
                ChessPuzzleProfile._SetLastDaily(puzzleProfilePrefix, date);
            }
            _UpdateButtons();
        }

        // A daily year's days answered: the day it was asked for is taken from them (TakeDayFrom). Public for tests.
        public void _TakePuzzleYear(int year, string[] ids) {
            puzzleRequest = PuzzleRequestNone;
            puzzleDailyYear = year;
            puzzleDailyYearIds = ids;
            if (!Utilities.IsValid(board) || !board.IsPuzzleSession() || !board.puzzleDaily || ids == null) return;
            int index = ids.Length;
            if (puzzleYearDirection > 0) index = -1;
            if (puzzleYearStepping) {
                int y;
                int month;
                int day;
                if (ChessPuzzleData._ParseDate(puzzleDailyDate, out y, out month, out day) && y == year) {
                    index = ChessPuzzleData._DayIndex(year, month, day);
                }
            }
            TakeDayFrom(year, index, puzzleYearDirection);
            _UpdateButtons();
        }

        // A request failed (ChessPuzzleSource.Fail*, with a download's error): said on the status bars until the next
        // request. Public for tests.
        public void _TakePuzzleFailure(int reason, string error) {
            puzzleRequest = PuzzleRequestNone;
            puzzleFailReason = reason == 0 ? ChessPuzzleSource.FailDownload : reason;
            puzzleFailError = error == null ? "" : error;
            _UpdateButtons();
            _UpdateStatus();
        }

        static void SetShown(GameObject[] objects, bool shown) {
            for (int i = 0; i < objects.Length; i++) {
                GameObject shownObject = objects[i];
                if (Utilities.IsValid(shownObject) && shownObject.activeSelf != shown) shownObject.SetActive(shown);
            }
        }

        // ---- Reset warning (docs/inactivity.md) ----

        // What the warning should say to the local player at server time now: nothing unless they're seated, or loaded
        // the game, at a board that isn't reset. When anyone can reset the board before it resets itself, from
        // resetWarningOthersSeconds
        // before that (or resetWarningAutoSeconds before the reset, if that's sooner); otherwise from
        // resetWarningAutoSeconds before the reset. It stays until the board is touched or reset.
        public int _ResetWarningKindAt(double now) {
            if (!Utilities.IsValid(board) || !board.CanConfirmPresence()) {
                return ResetWarningNone;
            }
            double available = board.ResetAvailableTime();
            double auto = board.AutoResetTime();
            bool hasAuto = auto != ChessArbiter.Never;
            if (available == ChessArbiter.Never || (hasAuto && available >= auto)) {
                return hasAuto && now >= auto - resetWarningAutoSeconds ? ResetWarningAuto : ResetWarningNone;
            }
            if (!hasAuto) return now >= available - resetWarningOthersSeconds ? ResetWarningOthers : ResetWarningNone;
            bool shown = now >= available - resetWarningOthersSeconds || now >= auto - resetWarningAutoSeconds;
            return shown ? ResetWarningOthersAuto : ResetWarningNone;
        }

        // Shows the warning for the local player at server time now, with its text, facing their end of the table:
        // Black's for a player only in the black seat, White's otherwise.
        void UpdateResetWarning(double now) {
            if (!Utilities.IsValid(resetWarning)) return;
            int kind = _ResetWarningKindAt(now);
            bool shown = kind != ResetWarningNone;
            if (resetWarning.activeSelf != shown) resetWarning.SetActive(shown);
            if (!shown) return;
            ChessUtil._SetText(resetWarningText, kind == ResetWarningAuto ? textResetWarningAuto
                : kind == ResetWarningOthersAuto ? textResetWarningOthersAuto : textResetWarningOthers);
            _PlaceResetWarning(_ResetWarningEnd());
        }

        // The end the warning faces for the local player.
        public int _ResetWarningEnd() {
            string name = ChessUtil._LocalName("");
            return board.IsSeated(ChessRules.Black, name) && !board.IsSeated(ChessRules.White, name)
                ? ChessRules.Black : ChessRules.White;
        }

        // Stands the warning as the prefab places it for White's end, or turned half way about the UI's origin for
        // Black's.
        public void _PlaceResetWarning(int color) {
            if (!Utilities.IsValid(resetWarning)) return;
            Transform warning = resetWarning.transform;
            if (!resetWarningPlaced) {
                resetWarningPlaced = true;
                resetWarningPosition = warning.localPosition;
                resetWarningRotation = warning.localRotation;
            }
            Quaternion turn = color == ChessRules.Black ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
            warning.localPosition = turn * resetWarningPosition;
            warning.localRotation = turn * resetWarningRotation;
        }

        // Shows the panels, and in them each button whose action applies to the local player, with its label. A shown
        // button is pressable (its UI Button interactable, its label opaque) only where _ButtonEnabled says, greyed out
        // otherwise. Called on every Refresh, after every press, once a second and when a press stops holding.
        public void _UpdateButtons() {
            nextButtonCheck = Time.time + ButtonCheckInterval;
            for (int i = 0; i < armedUntil.Length; i++) {
                if (armedUntil[i] > Time.time && armedUntil[i] < nextButtonCheck) nextButtonCheck = armedUntil[i];
            }
            if (Utilities.IsValid(board)) {
                // A change that takes the choice of mode away closes the popup, so it doesn't open again by itself.
                if (modeOptionsOpen && !board.CanSetMode()) modeOptionsOpen = false;
                SetShown(modeSetupPanels, _ModeSetupShown());
                SetShown(modeOptionsPanels, _ModeOptionsShown());
                SetShown(resetPanels, _ResetPanelShown());
                SetShown(preGamePanels, _PreGameShown());
                SetShown(inGamePanels, _InGameShown());
                SetShown(replayPanels, _ReplayShown());
                int puzzleEnd = _PuzzleEnd();
                SetShown(whitePuzzlePanels, puzzleEnd == ChessRules.White);
                SetShown(blackPuzzlePanels, puzzleEnd == ChessRules.Black);
                // The status bar only in a session: in the lobby the Pre Game UI (kept for Leave) sits in its place.
                int statusEnd = board.IsPuzzleSession() ? puzzleEnd : ChessRules.NoColor;
                SetShown(whitePuzzleStatusPanels, statusEnd == ChessRules.White);
                SetShown(blackPuzzleStatusPanels, statusEnd == ChessRules.Black);
                SetShown(clockSetupParts, _ClockSetupShown());
                SetLabels(clockValueLabels, _ClockText(board.baseTime, board.increment));
                UpdateResetWarning(board._ServerTime());
            }
            if (Utilities.IsValid(puzzleCalendar)) puzzleCalendar._Show(_PuzzleCalendarShown(), _PuzzleEnd());
            for (int i = 0; i < buttons.Length; i++) {
                GameObject button = buttons[i];
                if (!Utilities.IsValid(button) || i >= buttonActions.Length) continue;
                int action = buttonActions[i];
                bool shown = _ButtonApplies(action);
                if (button.activeSelf != shown) button.SetActive(shown);
                if (!shown) continue;
                bool hasLabel = i < buttonLabels.Length && Utilities.IsValid(buttonLabels[i]);
                bool enabled = _ButtonEnabled(action);
                Button uiButton = button.GetComponent<Button>();
                if (Utilities.IsValid(uiButton) && uiButton.interactable != enabled) uiButton.interactable = enabled;
                if (!hasLabel) continue;
                float alpha = enabled ? 1 : DisabledLabelAlpha;
                if (buttonLabels[i].color.a != alpha) {
                    Color color = buttonLabels[i].color;
                    color.a = alpha;
                    buttonLabels[i].color = color;
                }
                string text = _ButtonText(action);
                if (buttonLabels[i].text != text) buttonLabels[i].text = text;
            }
        }

        // Whether the UI Button of buttons[i] is pressable. For tests.
        public bool _IsButtonInteractable(int i) {
            if (i < 0 || i >= buttons.Length || !Utilities.IsValid(buttons[i])) return false;
            Button uiButton = buttons[i].GetComponent<Button>();
            return Utilities.IsValid(uiButton) && uiButton.interactable;
        }

        // ---- PGN box (step 11.2a; docs/pgn.md, Input / output) ----

        // Shows the PGN box while the local player has it open, hides it otherwise. Copying, it holds the game's PGN as
        // it stands (written only when it changed, so a selection survives a redraw that changed nothing), and closes
        // once the game has no moves (a reset), so it doesn't open again by itself on the next game. Pasting (11.2b), it
        // stays open while the board can take an import or while it says how the last one went, and shows Import only
        // while an import can start. Called on every Refresh, when notation is filled in, after the box's buttons and
        // the board's import changes, and every frame while an import from it is under way.
        public void _UpdatePgnBox() {
            if (!Utilities.IsValid(board)) return;
            if (pgnShown && !pgnPasting && !_ButtonApplies(ButtonPgn)) pgnShown = false;
            if (pgnShown && pgnPasting && !board.CanImport() && _ImportText().Length == 0) pgnShown = false;
            if (!pgnShown) pgnPasting = false;
            if (pgnShown && !pgnPasting && Utilities.IsValid(pgnField)) {
                string pgn = board.GamePgn();
                if (pgnField.text != pgn) pgnField.text = pgn;
            }
            if (pgnPasting) {
                string note = _ImportText();
                if (Utilities.IsValid(pgnImportLabel) && pgnImportLabel.text != note) pgnImportLabel.text = note;
                bool canStart = board.CanImport() && board.importStatus != ChessBoard.ImportRunning;
                if (Utilities.IsValid(pgnImportButton) && pgnImportButton.activeSelf != canStart) {
                    pgnImportButton.SetActive(canStart);
                }
            }
            if (Utilities.IsValid(pgnCopyPart) && pgnCopyPart.activeSelf == pgnPasting) {
                pgnCopyPart.SetActive(!pgnPasting);
            }
            if (Utilities.IsValid(pgnPastePart) && pgnPastePart.activeSelf != pgnPasting) {
                pgnPastePart.SetActive(pgnPasting);
            }
            if (Utilities.IsValid(pgnBox) && pgnBox.activeSelf != pgnShown) pgnBox.SetActive(pgnShown);
        }

        // Opens the PGN box for the local player, to copy or (paste) to paste into, standing it over the far side of the
        // board from them; or closes it. Closing it, or opening the paste part afresh, forgets how an earlier import
        // went, unless one is still under way (which opens the box again if it fails).
        void OpenPgnBox(bool open, bool paste) {
            bool forget = !open || (paste && !(pgnShown && pgnPasting));
            pgnShown = open;
            pgnPasting = open && paste;
            if (open) _PlacePgnBox(_LocalEnd());
            if (forget) {
                pasteFirstNoted = false;
                if (!Utilities.IsValid(board) || board.importStatus != ChessBoard.ImportRunning) importWatched = false;
            }
            _UpdatePgnBox();
        }

        // The Import button (step 11.2b): starts importing the text pasted into the box onto the board
        // (ChessBoard.StartImport), which loads it once it has been read over the next frames. Refused with the box
        // closed, with nothing pasted (the box says so) and where the board refuses. Public for tests.
        public int _ImportPasted() {
            if (!Utilities.IsValid(board) || !pgnShown || !pgnPasting || !Utilities.IsValid(pgnPasteField)) {
                return ChessBoard.InputRejected;
            }
            string text = pgnPasteField.text;
            int result = ChessBoard.InputRejected;
            if (text == null || text.Trim().Length == 0) {
                pasteFirstNoted = true;
            } else {
                pasteFirstNoted = false;
                // Set first: the board tells its listeners the import started before it returns.
                importWatched = true;
                result = board.StartImport(text);
                if (result != ChessBoard.InputAccepted) importWatched = false;
            }
            _UpdatePgnBox();
            _UpdateButtons();
            return result;
        }

        // The paste part's line: the box's own note, or how the import started from it is going: the moves read so
        // far, why it failed ("Import failed at move 2.: illegal move", from the board's codes) or that it was
        // abandoned; "" otherwise.
        public string _ImportText() {
            string[] texts = _GameTexts();
            if (pasteFirstNoted) return textImportPasteFirst;
            if (!importWatched || !Utilities.IsValid(board)) return "";
            int status = board.importStatus;
            if (status == ChessBoard.ImportRunning) {
                int read = Utilities.IsValid(board.importer) ? board.importer.MoveCount() : 0;
                return I18n.Format(textImportRunning, new string[] { "moves", _MovesText(texts, read) });
            }
            if (status == ChessBoard.ImportFailed) {
                if (board.importResult == ChessPgn.ImportDone) return textImportFailedLoad;
                return I18n.Format(textImportFailed, new string[] {
                    "move", board.importFailedAt, "reason", ImportErrorText(board.importResult) });
            }
            if (status == ChessBoard.ImportAbandoned) return textImportAbandoned;
            return "";
        }

        // Why an import failed (a ChessPgn.Import* result), for players: "illegal move".
        string ImportErrorText(int result) {
            if (result == ChessPgn.ImportBadSyntax) return textImportErrorSyntax;
            if (result == ChessPgn.ImportIllegalMove) return textImportErrorIllegalMove;
            if (result == ChessPgn.ImportAmbiguousMove) return textImportErrorAmbiguousMove;
            if (result == ChessPgn.ImportBadFen) return textImportErrorFen;
            return textImportErrorTooLong;
        }

        // Stands the PGN box over the far edge of the board from color's end of the table, facing that end (unturned it
        // faces -z, White's end), at the height and distance the prefab gives it.
        public void _PlacePgnBox(int color) {
            if (!Utilities.IsValid(pgnBox)) return;
            Transform box = pgnBox.transform;
            Vector3 position = box.localPosition;
            position.x = 0;
            position.z = Mathf.Abs(position.z) * (color == ChessRules.White ? 1 : -1);
            box.localPosition = position;
            box.localRotation = color == ChessRules.White ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
        }

        // The end of the table the local player stands at: White's (-z) or Black's.
        public int _LocalEnd() {
            VRCPlayerApi local = Networking.LocalPlayer;
            if (!Utilities.IsValid(local)) return ChessRules.White;
            return transform.InverseTransformPoint(local.GetPosition()).z <= 0 ? ChessRules.White : ChessRules.Black;
        }

        // ---- Status display (step 9.5c) ----

        // Brings every status panel up to the board at the server time now, and schedules the next update: soon while
        // a clock runs (the side to move's time counts down, and its flag can fall), once a second otherwise.
        public void _UpdateStatus() {
            bool valid = Utilities.IsValid(board);
            nextStatusUpdate = Time.time + (valid && board.IsClockRunning() ? StatusInterval : 1);
            double now = valid ? board._ServerTime() : 0;
            _CheckTimeWarningAt(now);
            SetLabels(whiteClockLabels, _PlayerClockAt(ChessRules.White, now));
            SetLabels(whiteNameLabels, _PlayerName(ChessRules.White));
            SetLabels(blackClockLabels, _PlayerClockAt(ChessRules.Black, now));
            SetLabels(blackNameLabels, _PlayerName(ChessRules.Black));
            // At a puzzle table (16.12) the players and clocks are hidden, and in a session the status says what the
            // status bars do.
            bool puzzle = _PuzzleEnd() != ChessRules.NoColor;
            ShowLabels(whiteClockLabels, !puzzle);
            ShowLabels(whiteNameLabels, !puzzle);
            ShowLabels(blackClockLabels, !puzzle);
            ShowLabels(blackNameLabels, !puzzle);
            string puzzleStatus = _PuzzleStatusText();
            SetLabels(statusLabels, puzzle && board.IsPuzzleSession() ? puzzleStatus : _StatusTextAt(now));
            SetLabels(replayStatusLabels, valid && board.replayMode ? _ReplayPanelText() : "");
            SetLabels(puzzleStatusLabels, puzzleStatus);
            SetLabels(puzzleRatingLabels, _PuzzleRatingText());
        }

        static void ShowLabels(TextMeshProUGUI[] labels, bool shown) {
            for (int i = 0; i < labels.Length; i++) {
                TextMeshProUGUI label = labels[i];
                if (Utilities.IsValid(label) && label.gameObject.activeSelf != shown) label.gameObject.SetActive(shown);
            }
        }

        static void SetLabels(TextMeshProUGUI[] labels, string text) {
            for (int i = 0; i < labels.Length; i++) {
                TextMeshProUGUI label = labels[i];
                if (Utilities.IsValid(label) && label.text != text) label.text = text;
            }
        }

        public string _PlayerName(int color) {
            return _PlayerNameFor(board, color, _GameTexts());
        }

        public string _PlayerClockAt(int color, double now) {
            return _PlayerClockFor(board, color, now, _GameTexts());
        }

        // Both seats at server time now, White's line first (_PlayerTextAt), as the 2D view shows them. The status texts
        // are static, taking the board and the game texts to write them with (_GameTexts), so the 2D view (step 12.13)
        // writes the same lines with its own copy; the instance forms read this UI's board and texts.
        public string _PlayersTextAt(double now) {
            return _PlayersTextFor(board, now, _GameTexts());
        }

        public string _PlayerTextAt(int color, double now) {
            return _PlayerTextFor(board, color, now, _GameTexts());
        }

        public string _StatusTextAt(double now) {
            return _StatusTextFor(board, now, _GameTexts());
        }

        public string _EndingText() {
            return _EndingTextFor(board, _GameTexts());
        }

        public string _ReplayText() {
            return _ReplayTextFor(board, _GameTexts());
        }

        public string _ReplayPanelText() {
            return _ReplayPanelTextFor(board, _GameTexts());
        }

        public static string _PlayersTextFor(ChessBoard board, double now, string[] texts) {
            return _PlayerTextFor(board, ChessRules.White, now, texts) + "\n"
                + _PlayerTextFor(board, ChessRules.Black, now, texts);
        }

        // A seat's line: "White: Ana", "White: (open)" for an empty seat, with its clock (_PlayerClockFor) when it has
        // one ("White: Ana  4:58").
        public static string _PlayerTextFor(ChessBoard board, int color, double now, string[] texts) {
            if (!Utilities.IsValid(board)) return "";
            string text = I18n.Format(texts[TextPlayerLine], new string[] {
                "color", _ColorText(texts, color), "name", _PlayerNameFor(board, color, texts) });
            string clock = _PlayerClockFor(board, color, now, texts);
            return clock.Length > 0 ? text + "  " + clock : text;
        }

        // A seat's player: their name, "(open)" for an empty seat.
        public static string _PlayerNameFor(ChessBoard board, int color, string[] texts) {
            if (!Utilities.IsValid(board)) return "";
            string name = color == ChessRules.White ? board.whitePlayer : board.blackPlayer;
            return name == null || name.Length == 0 ? texts[TextPlayerOpen] : name;
        }

        // A seat's clock at server time now: during and after a game with a clock, the remaining time; before one
        // (reset, lobby, loaded), the time control it would start with (_ClockSettingDisplay); "" with no clock. In a
        // game played on untimed after a flag fall (step 12.9) the times are the timed game's, and the side out of time
        // shows GG instead of 0:00.
        public static string _PlayerClockFor(ChessBoard board, int color, double now, string[] texts) {
            if (!Utilities.IsValid(board)) return "";
            bool played = board.lifecycle == ChessBoard.LifecycleInGame || board.lifecycle == ChessBoard.LifecycleEnded;
            if (!played) return _ClockSettingDisplay(board._StartingBaseTime(), board._StartingIncrement());
            int left = board._RemainingTimeAt(color, now);
            if (board.ClocksFromPreviousGame()) return left == 0 ? texts[TextPlayerFlagFallen] : _ClockDisplay(left);
            return board.HasClock() ? _ClockDisplay(left) : "";
        }

        // Which side's time ran out before the game played on untimed (step 12.9): the one with no time left, NoColor
        // if the game isn't playing on.
        static int PlayOnFlaggedColor(ChessBoard board) {
            if (!board.ClocksFromPreviousGame()) return ChessRules.NoColor;
            if (board.whiteTime == 0) return ChessRules.White;
            return board.blackTime == 0 ? ChessRules.Black : ChessRules.NoColor;
        }

        // A game text (by index) with ${color} filled in with a side's name: "White to move".
        static string ColorLine(string[] texts, int index, int color) {
            return I18n.Format(texts[index], new string[] { "color", _ColorText(texts, color) });
        }

        // The board's state at server time now, a line each: a reset board's invitation; the lobby's mode and clock; a
        // loaded game's names (and mode, for Chess960); in a game, whose turn it is and whether they're in check, or
        // that their time is up, and, playing on untimed after a flag fall, whose time ran out (12.9); the result of an
        // ended or loaded game (_EndingText); a pending draw offer and takeback request; the replay position
        // (_ReplayText).
        public static string _StatusTextFor(ChessBoard board, double now, string[] texts) {
            string text = _GameStatusTextFor(board, now, texts);
            if (!Utilities.IsValid(board)) return text;
            if (board.takebackColor != ChessRules.NoColor) {
                text = ChessUtil._AddLine(text, ColorLine(texts, TextStatusTakebackToHere, board.takebackColor));
            }
            if (board.replayMode) text = ChessUtil._AddLine(text, _ReplayTextFor(board, texts));
            return text;
        }

        // _StatusTextFor without the lines about the board's replay position (the takeback request, which is for the
        // ply shown, and the replay line), for the 2D view (step 12.14), whose replay is its own.
        public static string _GameStatusTextFor(ChessBoard board, double now, string[] texts) {
            if (!Utilities.IsValid(board)) return "";
            int lifecycle = board.lifecycle;
            if (lifecycle == ChessBoard.LifecycleReset) return texts[TextStatusReset];
            string text = "";
            if (lifecycle == ChessBoard.LifecycleLobby && board.mode == ChessGame.ModePuzzle) {
                // A puzzle session has no clock (16.12).
                text = I18n.Format(texts[TextStatusLobbyPuzzle], new string[] { "mode", _ModeText(texts, board.mode) });
            } else if (lifecycle == ChessBoard.LifecycleLobby) {
                text = I18n.Format(texts[TextStatusLobby], new string[] {
                    "mode", _ModeText(texts, board.mode), "clock", _ClockTextFor(texts, board.baseTime, board.increment) });
            } else if (lifecycle == ChessBoard.LifecycleLoaded) {
                int index = board.mode == ChessGame.ModeChess960 ? TextStatusLoadedChess960 : TextStatusLoaded;
                text = I18n.Format(texts[index], new string[] {
                    "white", _NameText(texts, board.replaySourceWhite), "black", _NameText(texts, board.replaySourceBlack) });
            } else if (lifecycle == ChessBoard.LifecycleInGame) {
                int flagged = board._FlaggedColorAt(now);
                if (flagged != ChessRules.NoColor) {
                    text = ColorLine(texts, TextStatusTimeUp, flagged);
                } else {
                    text = ColorLine(texts, board.IsInCheck() ? TextStatusToMoveInCheck : TextStatusToMove,
                        board.SideToMove());
                }
                int playOnFlagged = PlayOnFlaggedColor(board);
                if (playOnFlagged != ChessRules.NoColor) {
                    text = ChessUtil._AddLine(text, ColorLine(texts, TextStatusPlayingOn, playOnFlagged));
                }
            }
            text = ChessUtil._AddLine(text, _EndingTextFor(board, texts));
            if (board.drawOfferColor != ChessRules.NoColor) {
                text = ChessUtil._AddLine(text, ColorLine(texts, TextStatusDrawOffer, board.drawOfferColor));
            }
            return text;
        }

        // How an ended or loaded game ended, with its PGN result: "White wins by checkmate (1-0)", "Draw by agreement
        // (1/2-1/2)"; "Unfinished game (*)" for a loaded game without a result; "" otherwise.
        public static string _EndingTextFor(ChessBoard board, string[] texts) {
            if (!Utilities.IsValid(board)) return "";
            int lifecycle = board.lifecycle;
            if (lifecycle != ChessBoard.LifecycleEnded && lifecycle != ChessBoard.LifecycleLoaded) return "";
            int ending = board.ending;
            int winner = board.winner;
            if (ending == ChessGame.EndingNone || ending == ChessGame.EndingUnterminated) {
                return lifecycle == ChessBoard.LifecycleLoaded ? texts[TextStatusUnfinishedGame] : "";
            }
            string result = board.ResultText();
            if (ending == ChessGame.EndingTimeForfeit && winner == ChessRules.NoColor) {
                // A time forfeit drawn: the side out of time is the one that was to move, and its opponent couldn't
                // mate.
                int flagged = board.SideToMove();
                return I18n.Format(texts[TextStatusDrawTimeForfeit], new string[] {
                    "flagged", _ColorText(texts, flagged), "other", _ColorText(texts, ChessRules.OtherColor(flagged)),
                    "result", result });
            }
            return I18n.Format(texts[TextStatusEnding], new string[] {
                "ending", _EndingText(texts, ending, winner), "result", result });
        }

        // The replay position: "Replay: 2. Nf3 (3 of 4)" (the move that led to it, numbered as PGN numbers it, "?"
        // while its notation is missing), "Replay: start (0 of 4)", or "Replay: custom position" after free moves.
        public static string _ReplayTextFor(ChessBoard board, string[] texts) {
            if (board.replayCustom) return texts[TextReplayCustom];
            return _PlyTextFor(board, board.replayIndex, texts);
        }

        // The game's position before move ply as the replay line names it: "Replay: 2. Nf3 (3 of 4)", "Replay: start
        // (0 of 4)". For the board's replay (_ReplayTextFor) and the 2D view's own (step 12.14).
        public static string _PlyTextFor(ChessBoard board, int ply, string[] texts) {
            return PlyText(board, ply, texts, TextReplayStart, TextReplayMove);
        }

        // The replay position on the Replay Controls, which say it's a replay themselves, with the ply on a line of its
        // own: "2. Nf3\n(3 of 4)", "Start\n(0 of 4)", or "Custom position" after free moves.
        public static string _ReplayPanelTextFor(ChessBoard board, string[] texts) {
            if (board.replayCustom) return texts[TextReplayPanelCustom];
            return PlyText(board, board.replayIndex, texts, TextReplayPanelStart, TextReplayPanelMove);
        }

        static string PlyText(ChessBoard board, int ply, string[] texts, int startText, int moveText) {
            string plyText = ply.ToString();
            string count = board.moveCount.ToString();
            if (ply <= 0 || ply > board.moveCount) {
                return I18n.Format(texts[startText], new string[] { "ply", plyText, "count", count });
            }
            // The side that made the first move: the side to move now, or the other after an odd number of moves.
            int firstSide = board.SideToMove();
            if (board.moveCount % 2 == 1) firstSide = ChessRules.OtherColor(firstSide);
            string san = board.notation[ply - 1];
            if (san == null || san.Length == 0) san = texts[TextUnknownName];
            return I18n.Format(texts[moveText], new string[] {
                "move", ChessPgn._MoveLabel(board.startMoveNumber, firstSide, ply - 1), "san", san, "ply", plyText,
                "count", count });
        }

        // A clock as players read it: "4:58", "1:02:05" from an hour, tenths under ten seconds ("0:09.8").
        public static string _ClockDisplay(int milliseconds) {
            if (milliseconds < 0) milliseconds = 0;
            string text = WholeSecondsDisplay(milliseconds / 1000);
            if (milliseconds < 10000) text += "." + (milliseconds / 100 % 10);
            return text;
        }

        // A time control on a seat's clock before the game: "10:00", "1:30:00", with "+3" when it has an increment;
        // "" with no clock.
        public static string _ClockSettingDisplay(int baseSeconds, int incrementSeconds) {
            if (baseSeconds < 1) return "";
            string text = WholeSecondsDisplay(baseSeconds);
            return incrementSeconds != 0 ? text + "+" + incrementSeconds : text;
        }

        // m:ss, or h:mm:ss from an hour up.
        static string WholeSecondsDisplay(int seconds) {
            int minutes = seconds / 60;
            if (minutes >= 60) {
                return (minutes / 60) + ":" + ChessUtil._TwoDigits(minutes % 60) + ":"
                    + ChessUtil._TwoDigits(seconds % 60);
            }
            return minutes + ":" + ChessUtil._TwoDigits(seconds % 60);
        }
    }
}
