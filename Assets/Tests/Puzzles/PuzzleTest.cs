using SiggiChessBoard;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// Step 16 test behaviour (PLAN.md section 16): the puzzle data (16.2) and the rating (16.3) with no world objects, and
// the source (16.4) downloading from the real site through the scene's Chess Puzzles, and the profile (16.5) in the
// local player's PlayerData on test keys once it's restored.
// Logs "[PuzzleTest] PASS: <check>" or "[PuzzleTest] FAIL: <check>: <details>" per check, then a summary line.
// The real files' conversions are spread across frames in Update, the source's answers come over several seconds,
// and the profile waits for OnPlayerRestored, so the summary line comes after all three.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class PuzzleTest : ChessTest {
    protected override string TestName() {
        return "PuzzleTest";
    }

    [Tooltip("A real data slot of the ChessPuzzles site (d/04200.txt, copied as slot-04200.txt).")]
    public TextAsset slotFile;
    [Tooltip("A real daily year of the ChessPuzzles site (daily/2024.txt, copied as daily-2024.txt).")]
    public TextAsset dailyFile;
    [Tooltip("Conversion work done per frame, in milliseconds.")]
    public float msPerFrame = 20f;
    [Tooltip("The scene's Chess Puzzles, for the source checks against the real site (16.4).")]
    public ChessPuzzleSource source;

    // Lines copied from the real files (ChessPuzzles 735be58).
    const string MateInOne = "y0dKQ;r1bk3r/ppp2Qpp/8/2b1p1q1/3nB3/8/PPPP1PPP/RNB1K2R w KQ - 3 10;d2d3 g5c1;1530;"
        + "hangingPiece mate mateIn1 oneMove opening";
    const string UnderPromotion = "ll2pI;6k1/4Q1p1/2p5/P7/3P4/2K2p1P/5q2/8 b - - 1 36;f2e2 e7e2 f3e2 c3d2 e2e1r d2e1;"
        + "1545;crushing endgame long queenEndgame";
    const string Castling = "Q2dmC;4k2r/5ppp/p2qpn2/1B1p4/1P1P4/2r1P2P/5PP1/R2QK2R b KQk - 0 18;"
        + "a6b5 a1a8 e8e7 a8h8 d6b4 e1g1;1515;advantage castling defensiveMove long middlegame skewer";
    const string EnPassant = "84wG7;2r3k1/1b1q1pp1/1B1p3p/4p2P/1p1NP3/1B4Q1/PP3PP1/6K1 b - - 1 28;e5d4 b6d4 g7g5 h5g6;"
        + "1507;crushing enPassant endgame short";
    const string DailyPromotion = "2026-12-07;V2uuI;r3Rr1k/ppp2Ppp/5b2/3b4/2B5/8/PPP3PP/4R1K1 b - - 1 19;"
        + "d5c4 e8a8 f8a8 e1e8 a8e8 f7e8q;1989;advancedPawn advantage clearance endgame long pin promotion";

    void Start() {
        TestManifest();
        TestDataFile();
        TestDailyFile();
        TestConvert();
        TestPicking();
        TestDates();
        TestRating();
        StartSource();
        StartRealFiles();
    }

    // The fields of a data line (id;fen;moves;rating;themes).
    string Field(string line, int index) {
        return line.Split(new char[] { ';' })[index];
    }

    // ---- The manifest ----

    void TestManifest() {
        string text = "#m1\r\nbuilt 2026-12-07\r\nsource lichess_db_puzzle 2026-12-01T20:55:29Z\r\n"
            + "rating 350 399 slots 0 19\r\nrating 1000 1049 slots 10 12 20 21\r\nfuture key 1 2\r\n"
            + "rating 2900 3199 slots 7780 39999\r\ndaily 2020 2026\r\n";
        int[] low, high, ranges, start, end;
        int first, last, skipped;
        string built;
        bool ok = ChessPuzzleData._ParseManifest(text, out low, out high, out ranges, out start, out end, out first,
            out last, out built, out skipped);
        Check(ok, "manifest: parsed (CRLF)", "refused");
        CheckInt(low.Length, 3, "manifest: three bands, the unknown keys skipped");
        CheckInt(skipped, 0, "manifest: nothing malformed");
        CheckString(built, "2026-12-07", "manifest: built");
        CheckInt(first, 2020, "manifest: daily first");
        CheckInt(last, 2026, "manifest: daily last");
        if (low.Length == 3) {
            Check(low[0] == 350 && high[0] == 399 && low[1] == 1000 && high[1] == 1049 && low[2] == 2900
                    && high[2] == 3199, "manifest: band ratings", "got " + low[0] + "-" + high[0] + ", " + low[1] + "-"
                    + high[1] + ", " + low[2] + "-" + high[2]);
            CheckInt(ranges.Length, 4, "manifest: band range index has one more entry than bands");
            Check(ranges[0] == 0 && ranges[1] == 1 && ranges[2] == 3 && ranges[3] == 4, "manifest: band range index",
                "got " + ranges[0] + " " + ranges[1] + " " + ranges[2] + " " + ranges[3]);
            Check(start.Length == 4 && start[0] == 0 && end[0] == 19 && start[1] == 10 && end[1] == 12 && start[2] == 20
                && end[2] == 21 && start[3] == 7780 && end[3] == 39999, "manifest: slot ranges",
                "got " + start.Length + " ranges");
        }

        // LF, and every malformed line of each key it knows.
        text = "#m1\nrating 400 449 slots 20 46\nrating 450 400 slots 1 2\nrating 1 2 slots 5\nrating 1 2 slot 1 2\n"
            + "rating 1 2 slots 3 1\nrating 1 2 slots 0 40000\nrating x 2 slots 1 2\nrating 1 2 slots 1 2 3\n"
            + "rating 1 2\ndaily 2026 2020\ndaily 2020\nbuilt 2026-13-01\nbuilt\n\n";
        ok = ChessPuzzleData._ParseManifest(text, out low, out high, out ranges, out start, out end, out first,
            out last, out built, out skipped);
        Check(ok, "manifest malformed lines: parsed", "refused");
        CheckInt(low.Length, 1, "manifest malformed lines: only the good band");
        CheckInt(skipped, 12, "manifest malformed lines: each malformed line skipped");
        Check(first > last, "manifest malformed lines: no daily years", "got " + first + " to " + last);
        CheckString(built, "", "manifest malformed lines: no built date");

        ok = ChessPuzzleData._ParseManifest("#m2\nrating 400 449 slots 20 46\n", out low, out high, out ranges,
            out start, out end, out first, out last, out built, out skipped);
        Check(!ok && low.Length == 0, "manifest: another format refused", "accepted");
        ok = ChessPuzzleData._ParseManifest("", out low, out high, out ranges, out start, out end, out first,
            out last, out built, out skipped);
        Check(!ok, "manifest: empty text refused", "accepted");
    }

    // ---- Data and daily files ----

    void TestDataFile() {
        string text = "#v1\n" + MateInOne + "\n" + UnderPromotion + "\n" + Castling + "\n" + EnPassant + "\n";
        string[] ids, fens, moves, themes;
        int[] ratings;
        int skipped;
        int count = ChessPuzzleData._ParseData(text, out ids, out fens, out moves, out ratings, out themes, out skipped);
        CheckInt(count, 4, "data: four puzzles");
        CheckInt(skipped, 0, "data: nothing skipped");
        if (count == 4) {
            CheckString(ids[1], "ll2pI", "data: id");
            CheckString(fens[1], "6k1/4Q1p1/2p5/P7/3P4/2K2p1P/5q2/8 b - - 1 36", "data: fen");
            CheckString(moves[1], "f2e2 e7e2 f3e2 c3d2 e2e1r d2e1", "data: moves");
            CheckInt(ratings[1], 1545, "data: rating");
            CheckString(themes[1], "crushing endgame long queenEndgame", "data: themes");
            CheckString(ids[3], "84wG7", "data: the last line");
        }

        // A malformed line of each kind, between good ones; CRLF, no final line end.
        text = "#v1\r\n" + MateInOne + "\r\n"
            + "aaaaa;8/8/8/8/8/8/8/8 w - - 0 1;e2e4 e7e5;1500\r\n" // a field missing
            + "bbbbb;8/8/8/8/8/8/8/8 w - - 0 1;e2e4 e7e5;1500;mate;extra\r\n" // a field too many
            + "ccccc;8/8/8/8/8/8/8/8 w - - 0 1;e2e4 e7e5;15x0;mate\r\n" // rating not a number
            + "ddddd;8/8/8/8/8/8/8/8 w - - 0 1;e2e4 e7e5;-15;mate\r\n" // negative rating
            + ";8/8/8/8/8/8/8/8 w - - 0 1;e2e4 e7e5;1500;mate\r\n" // no id
            + "ee ee;8/8/8/8/8/8/8/8 w - - 0 1;e2e4 e7e5;1500;mate\r\n" // id with a space
            + "fffff;;e2e4 e7e5;1500;mate\r\n" // no fen
            + "ggggg;8/8/8/8/8/8/8/8 w - - 0 1; ;1500;mate\r\n" // no moves
            + "\r\n" // empty line
            + EnPassant;
        count = ChessPuzzleData._ParseData(text, out ids, out fens, out moves, out ratings, out themes, out skipped);
        CheckInt(count, 2, "data malformed lines: the two good puzzles");
        CheckInt(skipped, 9, "data malformed lines: each malformed line skipped");
        Check(count == 2 && ids[0] == "y0dKQ" && ids[1] == "84wG7" && themes[1] == "crushing enPassant endgame short",
            "data malformed lines: the good ones read, CR removed", "got " + count);

        count = ChessPuzzleData._ParseData("#v2\n" + MateInOne + "\n", out ids, out fens, out moves, out ratings,
            out themes, out skipped);
        Check(count == -1 && ids.Length == 0, "data: another format refused", "got " + count);
        count = ChessPuzzleData._ParseData("#v1\n", out ids, out fens, out moves, out ratings, out themes, out skipped);
        CheckInt(count, 0, "data: header only, no puzzles");
    }

    void TestDailyFile() {
        string text = "#d1\n"
            + "2024-01-01;first;" + Field(MateInOne, 1) + ";" + Field(MateInOne, 2) + ";1530;mateIn1\n"
            + "2024-02-29;" + MateInOne + "\n"
            + "2024-06-26;older;" + Field(Castling, 1) + ";" + Field(Castling, 2) + ";1515;castling\n"
            + "2024-06-26;" + Castling + "\n"
            + "2024-02-30;" + EnPassant + "\n" // not a day
            + "2023-06-27;" + EnPassant + "\n" // another year
            + "2024-6-27;" + EnPassant + "\n" // not yyyy-mm-dd
            + "2024-06-28;84wG7;fen;moves\n" // fields missing
            + "2024-12-31;" + UnderPromotion + "\n";
        string[] ids, fens, moves, themes;
        int[] ratings;
        int skipped;
        int count = ChessPuzzleData._ParseDaily(text, 2024, out ids, out fens, out moves, out ratings, out themes,
            out skipped);
        CheckInt(count, 4, "daily: four days with a puzzle");
        CheckInt(skipped, 4, "daily: each malformed line skipped");
        CheckInt(ids.Length, 366, "daily: one entry per day of a leap year");
        if (ids.Length == 366) {
            CheckString(ids[0], "first", "daily: January 1st");
            CheckString(ids[59], "y0dKQ", "daily: February 29th");
            CheckString(ids[ChessPuzzleData._DayIndex(2024, 6, 26)], "Q2dmC", "daily: a day's last line wins");
            CheckString(fens[ChessPuzzleData._DayIndex(2024, 6, 26)], Field(Castling, 1), "daily: the last line's fen");
            CheckInt(ratings[ChessPuzzleData._DayIndex(2024, 6, 26)], 1515, "daily: the last line's rating");
            CheckString(ids[365], "ll2pI", "daily: December 31st");
            CheckString(themes[365], "crushing endgame long queenEndgame", "daily: themes");
            CheckString(ids[ChessPuzzleData._DayIndex(2024, 6, 27)], "", "daily: a day without a line has none");
            CheckInt(ratings[1], -1, "daily: a day without a line has rating -1");
        }

        count = ChessPuzzleData._ParseDaily("#d1\n2023-02-29;" + MateInOne + "\n2023-03-01;" + MateInOne + "\n", 2023,
            out ids, out fens, out moves, out ratings, out themes, out skipped);
        Check(count == 1 && skipped == 1 && ids.Length == 365 && ids[59] == "y0dKQ",
            "daily: February 29th refused in a common year", "got " + count + ", skipped " + skipped);
        count = ChessPuzzleData._ParseDaily(DailyPromotion, 2026, out ids, out fens, out moves, out ratings, out themes,
            out skipped);
        Check(count == -1 && ids.Length == 365 && ids[0] == "", "daily: a file without its header refused",
            "got " + count);
    }

    // ---- Moves ----

    void TestConvert() {
        int[] solution;
        int color;

        // Mate in one: White to move in the FEN, so the player is Black, and the second move mates.
        bool ok = ChessPuzzleData._ConvertMoves(Field(MateInOne, 1), Field(MateInOne, 2), out solution, out color);
        Check(ok && solution.Length == 2, "convert mate in one: two moves", "got " + ok + ", " + solution.Length);
        CheckInt(color, ChessRules.Black, "convert mate in one: solved for Black");
        CheckInt(ChessPuzzleData._PuzzleColor(Field(MateInOne, 1)), ChessRules.Black, "puzzle color: Black");
        if (ok && solution.Length == 2) {
            Check(solution[0] == FindMove(Field(MateInOne, 1), ChessRules.D2, ChessRules.D3, ChessRules.NoPieceType),
                "convert mate in one: the opponent's move", "got " + solution[0]);
            byte[] board = new byte[64];
            int[] state = new int[ChessPosition.StateLength];
            int halfmove, fullmove;
            ChessFen.ParseFen(Field(MateInOne, 1), board, state, out halfmove, out fullmove);
            ChessPosition.MakeMove(board, state, solution[0]);
            ChessPosition.MakeMove(board, state, solution[1]);
            int[] moves = new int[ChessMoves.MaxMoves];
            int legal = ChessMoves.GenerateLegalMoves(board, state, moves, true);
            CheckInt(ChessMoves.PositionStatus(board, state, legal, true), ChessMoves.StatusCheckmate,
                "convert mate in one: the solution mates");
            Check(ChessRules.MoveTo(solution[1]) == ChessRules.C1
                    && ChessRules.MovePieceType(solution[1]) == ChessRules.Queen
                    && ChessRules.MoveCaptured(solution[1]) == ChessRules.Bishop,
                "convert mate in one: the queen takes on c1", "got " + solution[1]);
        }

        // Under-promotion to a rook (the fifth character), Black solving from a position with White to move.
        ok = ChessPuzzleData._ConvertMoves(Field(UnderPromotion, 1), Field(UnderPromotion, 2), out solution, out color);
        Check(ok && solution.Length == 6, "convert promotion: six moves", "got " + ok + ", " + solution.Length);
        CheckInt(color, ChessRules.White, "convert promotion: solved for White");
        if (ok && solution.Length == 6) {
            Check(ChessRules.MoveFrom(solution[4]) == ChessRules.E2 && ChessRules.MoveTo(solution[4]) == ChessRules.E1
                    && ChessRules.MovePromotion(solution[4]) == ChessRules.Rook,
                "convert promotion: e2e1r promotes to a rook", "got promotion " + ChessRules.MovePromotion(solution[4]));
            CheckInt(ChessRules.MovePromotion(solution[0]), ChessRules.NoPieceType, "convert promotion: others don't promote");
        }
        ok = ChessPuzzleData._ConvertMoves(Field(UnderPromotion, 1), "f2e2 e7e2 f3e2 c3d2 e2e1 d2e1", out solution,
            out color);
        Check(!ok && solution.Length == 0 && color == ChessRules.NoColor,
            "convert promotion: refused without the fifth character", "accepted");
        ok = ChessPuzzleData._ConvertMoves(Field(UnderPromotion, 1), "f2e2 e7e2 f3e2 c3d2 e2e1k d2e1", out solution,
            out color);
        Check(!ok, "convert promotion: refused promoting to a king", "accepted");
        ok = ChessPuzzleData._ConvertMoves(Field(UnderPromotion, 1), "f2e2q e7e2", out solution, out color);
        Check(!ok, "convert promotion: refused a fifth character on a move that doesn't promote", "accepted");

        // Promotion to a queen as the last move (the daily puzzle of 2026-12-07).
        string dailyFen = DailyPromotion.Split(new char[] { ';' })[2];
        string dailyMoves = DailyPromotion.Split(new char[] { ';' })[3];
        ok = ChessPuzzleData._ConvertMoves(dailyFen, dailyMoves, out solution, out color);
        Check(ok && solution.Length == 6 && ChessRules.MovePromotion(solution[5]) == ChessRules.Queen
                && ChessRules.MoveCaptured(solution[5]) == ChessRules.Rook,
            "convert daily: f7e8q promotes to a queen, taking a rook", "got " + ok);
        CheckInt(color, ChessRules.White, "convert daily: solved for White");

        // Castling, written as the king's move (e1g1), packed onto the rook's square.
        ok = ChessPuzzleData._ConvertMoves(Field(Castling, 1), Field(Castling, 2), out solution, out color);
        Check(ok && solution.Length == 6, "convert castling: six moves", "got " + ok + ", " + solution.Length);
        CheckInt(color, ChessRules.White, "convert castling: solved for White");
        if (ok && solution.Length == 6) {
            Check(ChessRules.MoveIsCastle(solution[5]) && ChessRules.MoveFrom(solution[5]) == ChessRules.E1
                    && ChessRules.MoveTo(solution[5]) == ChessRules.H1,
                "convert castling: e1g1 is the king-side castle, onto h1", "got " + solution[5]);
            Check(!ChessRules.MoveIsCastle(solution[2]), "convert castling: Ke7 isn't a castle", "is");
        }
        ok = ChessPuzzleData._ConvertMoves(Field(Castling, 1), "a6b5 a1a8 e8e7 a8h8 d6b4 e1h1", out solution, out color);
        Check(ok && ChessRules.MoveIsCastle(solution[5]), "convert castling: the king onto its rook (e1h1) too",
            "refused");
        ok = ChessPuzzleData._ConvertMoves(Field(Castling, 1), "a6b5 a1a8 e8e7 a8h8 d6b4 e1c1", out solution, out color);
        Check(!ok, "convert castling: queen-side refused without its right's rook", "accepted");

        // En passant.
        ok = ChessPuzzleData._ConvertMoves(Field(EnPassant, 1), Field(EnPassant, 2), out solution, out color);
        Check(ok && solution.Length == 4, "convert en passant: four moves", "got " + ok + ", " + solution.Length);
        CheckInt(color, ChessRules.White, "convert en passant: solved for White");
        if (ok && solution.Length == 4) {
            Check(ChessRules.IsEnPassantCapture(solution[3]) && ChessRules.MoveTo(solution[3]) == ChessRules.G6,
                "convert en passant: h5g6 takes en passant", "got " + solution[3]);
            Check(ChessRules.IsDoublePush(solution[2]), "convert en passant: g7g5 is a double push", "isn't");
        }

        // Refused whole: an illegal move anywhere, one move only, a bad FEN, a malformed word.
        ok = ChessPuzzleData._ConvertMoves(Field(EnPassant, 1), "e5d4 b6d4 g7g5 h5h6", out solution, out color);
        Check(!ok && solution.Length == 0, "convert: refused with an illegal last move", "accepted");
        ok = ChessPuzzleData._ConvertMoves(Field(EnPassant, 1), "e5d4 b6d4 f7f6 h5g6", out solution, out color);
        Check(!ok, "convert: refused en passant without the double push", "accepted");
        ok = ChessPuzzleData._ConvertMoves(Field(MateInOne, 1), "d7d6 g5c1", out solution, out color);
        Check(!ok, "convert: refused with the wrong side's first move", "accepted");
        ok = ChessPuzzleData._ConvertMoves(Field(MateInOne, 1), "d2d3", out solution, out color);
        Check(!ok, "convert: refused with one move only", "accepted");
        ok = ChessPuzzleData._ConvertMoves(Field(MateInOne, 1), "", out solution, out color);
        Check(!ok, "convert: refused with no moves", "accepted");
        ok = ChessPuzzleData._ConvertMoves("r1bk3r/ppp2Qpp/8 w KQ - 3 10", Field(MateInOne, 2), out solution, out color);
        Check(!ok && color == ChessRules.NoColor, "convert: refused with a bad FEN", "accepted");
        CheckInt(ChessPuzzleData._PuzzleColor("not a fen"), ChessRules.NoColor, "puzzle color: none for a bad FEN");
        ok = ChessPuzzleData._ConvertMoves(Field(MateInOne, 1), "d2d3 g5c1+", out solution, out color);
        Check(!ok, "convert: refused a word of the wrong length", "accepted");
        ok = ChessPuzzleData._ConvertMoves(Field(MateInOne, 1), "d2d3 i5c1", out solution, out color);
        Check(!ok, "convert: refused a square off the board", "accepted");
        ok = ChessPuzzleData._ConvertMoves(Field(MateInOne, 1), "D2D3 g5c1", out solution, out color);
        Check(!ok, "convert: refused uppercase squares", "accepted");
        ok = ChessPuzzleData._ConvertMoves(Field(MateInOne, 1), "  d2d3   g5c1 ", out solution, out color);
        Check(ok && solution.Length == 2, "convert: extra spaces ignored", "refused");
    }

    // The legal move from from to to (promoting to promotion) in fen's position, 0 for none.
    int FindMove(string fen, int from, int to, int promotion) {
        byte[] board = new byte[64];
        int[] state = new int[ChessPosition.StateLength];
        int halfmove, fullmove;
        if (!ChessFen.ParseFen(fen, board, state, out halfmove, out fullmove)) return 0;
        int[] moves = new int[ChessMoves.MaxMoves];
        int count = ChessMoves.GenerateLegalMoves(board, state, moves, true);
        for (int i = 0; i < count; i++) {
            if (ChessRules.MoveFrom(moves[i]) == from && ChessRules.MoveTo(moves[i]) == to
                && ChessRules.MovePromotion(moves[i]) == promotion) return moves[i];
        }
        return 0;
    }

    // ---- Picking ----

    void TestPicking() {
        int[] low, high, ranges, start, end;
        int first, last, skipped;
        string built;
        ChessPuzzleData._ParseManifest("#m1\nrating 400 449 slots 0 9\nrating 450 499 slots 10 12 20 21 30 30\n"
            + "rating 601 649 slots 40 49\n", out low, out high, out ranges, out start, out end, out first, out last,
            out built, out skipped);
        CheckInt(ChessPuzzleData._BandFor(420, low, high), 0, "band: inside the first");
        CheckInt(ChessPuzzleData._BandFor(450, low, high), 1, "band: a band's lowest rating");
        CheckInt(ChessPuzzleData._BandFor(499, low, high), 1, "band: a band's highest rating");
        CheckInt(ChessPuzzleData._BandFor(100, low, high), 0, "band: below every band, the lowest");
        CheckInt(ChessPuzzleData._BandFor(3000, low, high), 2, "band: above every band, the highest");
        CheckInt(ChessPuzzleData._BandFor(540, low, high), 1, "band: in a gap, the nearer below");
        CheckInt(ChessPuzzleData._BandFor(580, low, high), 2, "band: in a gap, the nearer above");
        CheckInt(ChessPuzzleData._BandFor(550, low, high), 1, "band: in a gap halfway, the lower");
        CheckInt(ChessPuzzleData._BandFor(1500, new int[0], new int[0]), -1, "band: none without bands");

        CheckInt(ChessPuzzleData._SlotCount(1, ranges, start, end), 6, "slots: count over three ranges");
        CheckInt(ChessPuzzleData._SlotAt(1, 0, ranges, start, end), 10, "slots: the first");
        CheckInt(ChessPuzzleData._SlotAt(1, 2, ranges, start, end), 12, "slots: the end of the first range");
        CheckInt(ChessPuzzleData._SlotAt(1, 3, ranges, start, end), 20, "slots: the start of the second range");
        CheckInt(ChessPuzzleData._SlotAt(1, 5, ranges, start, end), 30, "slots: the last");
        CheckInt(ChessPuzzleData._SlotAt(1, 6, ranges, start, end), -1, "slots: none past the last");
        CheckInt(ChessPuzzleData._SlotAt(1, -1, ranges, start, end), -1, "slots: none before the first");
        bool inBand = true;
        bool sawLast = false;
        for (int i = 0; i < 200; i++) {
            int slot = ChessPuzzleData._RandomSlot(1, ranges, start, end);
            if (!((slot >= 10 && slot <= 12) || slot == 20 || slot == 21 || slot == 30)) inBand = false;
            if (slot == 30) sawLast = true;
        }
        Check(inBand, "slots: random slots in the band's ranges", "one outside");
        Check(sawLast, "slots: random slots reach the last", "slot 30 not picked in 200 tries");

        string[] ids = new string[] { "abc", "ab", "xyz", "Q2dmC", "abcd" };
        string recent = "abc Q2dmC zzz";
        Check(ChessPuzzleData._IsRecent(recent, "abc") && ChessPuzzleData._IsRecent(recent, "Q2dmC")
            && ChessPuzzleData._IsRecent(recent, "zzz"), "recent: the ids in it", "one missing");
        Check(!ChessPuzzleData._IsRecent(recent, "ab") && !ChessPuzzleData._IsRecent(recent, "abcd")
            && !ChessPuzzleData._IsRecent(recent, "q2dmc") && !ChessPuzzleData._IsRecent("", "abc"),
            "recent: not a part of an id, nor another case", "found");
        CheckInt(ChessPuzzleData._FreshCount(ids, recent), 3, "fresh: three not recent");
        CheckInt(ChessPuzzleData._FreshAt(ids, recent, 0), 1, "fresh: the first");
        CheckInt(ChessPuzzleData._FreshAt(ids, recent, 1), 2, "fresh: the second");
        CheckInt(ChessPuzzleData._FreshAt(ids, recent, 2), 4, "fresh: the third");
        CheckInt(ChessPuzzleData._FreshAt(ids, recent, 3), -1, "fresh: none past them");
        bool fresh = true;
        bool sawAll = true;
        bool[] seen = new bool[ids.Length];
        for (int i = 0; i < 100; i++) {
            int index = ChessPuzzleData._RandomFresh(ids, recent);
            if (index < 0 || ChessPuzzleData._IsRecent(recent, ids[index])) fresh = false;
            else seen[index] = true;
        }
        if (!seen[1] || !seen[2] || !seen[4]) sawAll = false;
        Check(fresh, "fresh: random picks never recent", "a recent one picked");
        Check(sawAll, "fresh: random picks reach each fresh one", "one never picked in 100 tries");
        CheckInt(ChessPuzzleData._RandomFresh(ids, "abc ab xyz Q2dmC abcd"), -1, "fresh: none when all are recent");
        CheckInt(ChessPuzzleData._RandomFresh(new string[0], ""), -1, "fresh: none from no ids");
    }

    // ---- Dates ----

    void TestDates() {
        Check(ChessPuzzleData._IsLeapYear(2024) && ChessPuzzleData._IsLeapYear(2000) && !ChessPuzzleData._IsLeapYear(1900)
            && !ChessPuzzleData._IsLeapYear(2023) && !ChessPuzzleData._IsLeapYear(2100), "dates: leap years",
            "one wrong");
        CheckInt(ChessPuzzleData._DaysInYear(2024), 366, "dates: days in a leap year");
        CheckInt(ChessPuzzleData._DaysInYear(2025), 365, "dates: days in a common year");
        CheckInt(ChessPuzzleData._DaysInMonth(2024, 2), 29, "dates: February in a leap year");
        CheckInt(ChessPuzzleData._DaysInMonth(2100, 2), 28, "dates: February in 2100");
        CheckInt(ChessPuzzleData._DaysInMonth(2026, 4), 30, "dates: April");
        CheckInt(ChessPuzzleData._DaysInMonth(2026, 12), 31, "dates: December");
        CheckInt(ChessPuzzleData._DaysInMonth(2026, 13), 0, "dates: no month 13");

        CheckInt(ChessPuzzleData._Weekday(1970, 1, 1), 4, "weekday: 1970-01-01 a Thursday");
        CheckInt(ChessPuzzleData._Weekday(2000, 1, 1), 6, "weekday: 2000-01-01 a Saturday");
        CheckInt(ChessPuzzleData._Weekday(2024, 2, 29), 4, "weekday: 2024-02-29 a Thursday");
        CheckInt(ChessPuzzleData._Weekday(2026, 12, 8), 2, "weekday: 2026-12-08 a Tuesday");
        CheckInt(ChessPuzzleData._Weekday(2020, 3, 1), 0, "weekday: 2020-03-01 a Sunday");
        CheckInt(ChessPuzzleData._Weekday(1969, 12, 31), 3, "weekday: 1969-12-31 a Wednesday");
        CheckInt(ChessPuzzleData._FirstWeekday(2026, 12), 2, "weekday: December 2026 starts on a Tuesday");
        CheckInt(ChessPuzzleData._FirstWeekday(2026, 2), 0, "weekday: February 2026 starts on a Sunday");
        CheckInt(ChessPuzzleData._FirstWeekday(2099, 12), 2, "weekday: December 2099 starts on a Tuesday");
        CheckInt(ChessPuzzleData._DaysSinceEpoch(2026, 12, 8) - ChessPuzzleData._DaysSinceEpoch(2024, 12, 8), 730,
            "dates: two years over a common February");

        CheckInt(ChessPuzzleData._DayIndex(2024, 1, 1), 0, "day index: January 1st");
        CheckInt(ChessPuzzleData._DayIndex(2024, 3, 1), 60, "day index: March 1st in a leap year");
        CheckInt(ChessPuzzleData._DayIndex(2023, 3, 1), 59, "day index: March 1st in a common year");
        CheckInt(ChessPuzzleData._DayIndex(2024, 12, 31), 365, "day index: December 31st in a leap year");
        int month, day;
        bool ok = ChessPuzzleData._DateOfDayIndex(2024, 59, out month, out day);
        Check(ok && month == 2 && day == 29, "day index: back to February 29th", "got " + month + "/" + day);
        ok = ChessPuzzleData._DateOfDayIndex(2023, 364, out month, out day);
        Check(ok && month == 12 && day == 31, "day index: back to December 31st", "got " + month + "/" + day);
        ok = ChessPuzzleData._DateOfDayIndex(2023, 365, out month, out day);
        Check(!ok, "day index: none past a common year", "got " + month + "/" + day);
        ok = ChessPuzzleData._DateOfDayIndex(2023, -1, out month, out day);
        Check(!ok, "day index: none before the year", "got " + month + "/" + day);

        int year;
        ok = ChessPuzzleData._ParseDate("2024-02-29", out year, out month, out day);
        Check(ok && year == 2024 && month == 2 && day == 29, "date text: parsed", "got " + ok);
        Check(!ChessPuzzleData._ParseDate("2023-02-29", out year, out month, out day)
            && !ChessPuzzleData._ParseDate("2024-04-31", out year, out month, out day)
            && !ChessPuzzleData._ParseDate("2024-00-10", out year, out month, out day)
            && !ChessPuzzleData._ParseDate("2024-2-09", out year, out month, out day)
            && !ChessPuzzleData._ParseDate("2024/02/09", out year, out month, out day)
            && !ChessPuzzleData._ParseDate("2024-02-0x", out year, out month, out day)
            && !ChessPuzzleData._ParseDate("", out year, out month, out day)
            && !ChessPuzzleData._ParseDate(null, out year, out month, out day),
            "date text: not a day refused", "one accepted");
        CheckString(ChessPuzzleData._DateText(2024, 2, 9), "2024-02-09", "date text: written");

        string[] dayIds = new string[] { "", "a", "", "", "b", "" };
        CheckInt(ChessPuzzleData._StepDay(dayIds, 1, 1), 4, "step day: next with a puzzle");
        CheckInt(ChessPuzzleData._StepDay(dayIds, 4, 1), -1, "step day: none after the last");
        CheckInt(ChessPuzzleData._StepDay(dayIds, 4, -1), 1, "step day: previous with a puzzle");
        CheckInt(ChessPuzzleData._StepDay(dayIds, 1, -1), -1, "step day: none before the first");
        CheckInt(ChessPuzzleData._StepDay(dayIds, -1, 1), 1, "step day: from before the year, the first");
        CheckInt(ChessPuzzleData._StepDay(dayIds, dayIds.Length, -1), 4, "step day: from after the year, the last");
        CheckInt(ChessPuzzleData._StepDay(dayIds, 2, 1), 4, "step day: from a day without one");
    }

    // ---- Rating (16.3) ----

    // Whether rating, deviation and volatility are each within its tolerance of the expected ones.
    void CheckGlicko(bool ok, float r, float d, float s, float er, float ed, float es, float tolerance,
        float volatilityTolerance, string name) {
        Check(ok && Mathf.Abs(r - er) <= tolerance && Mathf.Abs(d - ed) <= tolerance
            && Mathf.Abs(s - es) <= volatilityTolerance, name,
            "got " + ok + ", " + r.ToString("F4") + " / " + d.ToString("F4") + " / " + s.ToString("F7") + ", expected "
            + er.ToString("F4") + " / " + ed.ToString("F4") + " / " + es.ToString("F7"));
    }

    // One rated puzzle, compared with the throwaway Java reference's values (PLAN.md 16.3) to 0.01.
    void CheckPuzzleResult(float rating, float deviation, float volatility, int puzzleRating, string themes, bool win,
        float er, float ed, float es, string name) {
        float r;
        float d;
        float s;
        bool ok = ChessGlicko._PuzzleResult(rating, deviation, volatility, puzzleRating, themes, win, out r, out d,
            out s);
        CheckGlicko(ok, r, d, s, er, ed, es, 0.01f, 0.00001f, name);
    }

    void TestRating() {
        float r;
        float d;
        float s;
        // Glickman's worked example (his paper rounds to 1464.06 / 151.52 / 0.05999; the exact values are
        // 1464.0507 / 151.5165 / 0.0599960), with his tau of 0.5.
        bool ok = ChessGlicko._Update(1500f, 200f, 0.06f, new float[] { 1400f, 1550f, 1700f },
            new float[] { 30f, 100f, 300f }, new float[] { 1f, 0f, 0f }, 0.5f, out r, out d, out s);
        CheckGlicko(ok, r, d, s, 1464.06f, 151.52f, 0.05999f, 0.01f, 0.00001f, "glicko: Glickman's example");
        ok = ChessGlicko._Update(1500f, 500f, 0.09f, new float[] { 1500f }, new float[] { 80f }, new float[] { 1f },
            ChessGlicko.Tau, out r, out d, out s);
        CheckGlicko(ok, r, d, s, 1736.8459f, 291.3753f, 0.0899946f, 0.01f, 0.00001f, "glicko: one win, uncapped");
        ok = ChessGlicko._Update(1500f, 200f, 0.06f, new float[0], new float[0], new float[0], 0.5f, out r, out d,
            out s);
        Check(!ok && r == 1500f && d == 200f && s == 0.06f, "glicko: refused with no opponents", "accepted");
        ok = ChessGlicko._Update(1500f, 200f, 0.06f, new float[] { 1400f }, new float[] { 30f, 40f },
            new float[] { 1f }, 0.5f, out r, out d, out s);
        Check(!ok, "glicko: refused with arrays of different lengths", "accepted");

        // Weights.
        string obvious = "hangingPiece mate mateIn1 oneMove opening";
        string hinting = "crushing endgame long queenEndgame";
        string nonHinting = "endgame long middlegame";
        Check(ChessGlicko._PuzzleWeight(obvious, true) == 0.1f && ChessGlicko._PuzzleWeight(obvious, false) == 0.4f,
            "weight: obvious (mate) 0.1 / 0.4", "got " + ChessGlicko._PuzzleWeight(obvious, true));
        Check(ChessGlicko._PuzzleWeight("advantage castling defensiveMove long middlegame skewer", true) == 0.1f
            && ChessGlicko._PuzzleWeight("crushing enPassant endgame short", false) == 0.4f
            && ChessGlicko._PuzzleWeight("backRankMate long", true) == 0.1f,
            "weight: castling, en passant and a named mate are obvious", "aren't");
        Check(ChessGlicko._PuzzleWeight(hinting, true) == 0.2f && ChessGlicko._PuzzleWeight(hinting, false) == 0.7f,
            "weight: hinting 0.2 / 0.7", "got " + ChessGlicko._PuzzleWeight(hinting, true));
        Check(ChessGlicko._PuzzleWeight(nonHinting, true) == 0.7f
            && ChessGlicko._PuzzleWeight(nonHinting, false) == 0.8f,
            "weight: only non-hinting 0.7 / 0.8", "got " + ChessGlicko._PuzzleWeight(nonHinting, true));
        Check(ChessGlicko._PuzzleWeight("master masterVsMaster superGM rookEndgame veryLong", true) == 0.7f
            && ChessGlicko._PuzzleWeight("", false) == 0.8f && ChessGlicko._PuzzleWeight(null, true) == 0.7f,
            "weight: master, endgame kinds and no themes are non-hinting", "aren't");

        // Single puzzles against the Java reference.
        CheckPuzzleResult(1500f, 500f, 0.09f, 1500, obvious, true, 1523.6846f, 479.1375f, 0.0899995f,
            "puzzle: new player, obvious, win");
        CheckPuzzleResult(1500f, 500f, 0.09f, 1500, obvious, false, 1405.2616f, 416.5501f, 0.0899978f,
            "puzzle: new player, obvious, loss");
        CheckPuzzleResult(1700f, 80f, 0.06f, 1900, hinting, true, 1705.2721f, 79.8398f, 0.0600020f,
            "puzzle: hinting, win against a higher rating");
        CheckPuzzleResult(1700f, 80f, 0.06f, 1900, hinting, false, 1693.9546f, 79.4389f, 0.0599976f,
            "puzzle: hinting, loss against a higher rating");
        CheckPuzzleResult(2000f, 60f, 0.05f, 1200, nonHinting, true, 2000.1633f, 60.4105f, 0.0499999f,
            "puzzle: non-hinting, win against a lower rating");
        CheckPuzzleResult(2000f, 60f, 0.05f, 1200, nonHinting, false, 1983.8020f, 60.4695f, 0.0500127f,
            "puzzle: non-hinting, loss against a lower rating");
        CheckPuzzleResult(420f, 120f, 0.09f, 380, nonHinting, false, 404.0000f, 115.7400f, 0.0900001f,
            "puzzle: the result capped at 400 before blending");
        CheckPuzzleResult(3990f, 45f, 0.06f, 3990, nonHinting, true, 3994.0985f, 45.5688f, 0.0599999f,
            "puzzle: near the top");
        CheckPuzzleResult(1500f, 45f, 0.03f, 1500, nonHinting, true, 1503.9445f, 45.0000f, 0.0300000f,
            "puzzle: deviation kept at 45");
        CheckPuzzleResult(1800f, 50f, 0.1f, 600, nonHinting, false, 1787.5074f, 52.3492f, 0.1000000f,
            "puzzle: volatility capped at 0.1");
        CheckPuzzleResult(3999f, 45f, 0.06f, 3999, nonHinting, true, 4000.0000f, 45.5688f, 0.0599999f,
            "puzzle: rating kept at 4000");
        CheckPuzzleResult(400f, 100f, 0.09f, 400, hinting, false, 400.0000f, 98.1844f, 0.0899989f,
            "puzzle: rating kept at 400");
        CheckPuzzleResult(1500f, 500f, 0.09f, 300, obvious, true, 1500.2961f, 499.6105f, 0.0900000f,
            "puzzle: a puzzle rated below 400 counts as 400");
    }

    // ---- The source, against the real site (16.4) ----

    // The step of the source checks: each request is made when the previous answer has been checked; SourceDone
    // once they're all checked (or skipped, or timed out).
    const int SourceDone = 7;
    int sourceStep = SourceDone;
    bool realDone;
    float sourceStarted;
    int downloadsBefore;
    string firstRatedId = "";
    [Tooltip("Seconds the source checks may take before failing (downloads wait about 5 s each).")]
    public float sourceTimeout = 180f;

    void StartSource() {
        if (!Utilities.IsValid(source)) {
            Check(false, "source: assigned", "no Chess Puzzles (Tools > Chess Board > Create Puzzle Test)");
            sourceStep = SourceDone;
            return;
        }
        sourceStep = 0;
        sourceStarted = Time.realtimeSinceStartup;
        downloadsBefore = source.downloadCount;
        source.RequestRatedPuzzle(this, 1500, "");
    }

    // Logs the summary once the real files and the source are both done.
    void FinishIfDone() {
        if (realDone && sourceStep >= SourceDone && profileDone && !finished) LogSummary();
    }

    void CheckSourceTimeout() {
        if (sourceStep >= SourceDone || Time.realtimeSinceStartup - sourceStarted < sourceTimeout) return;
        Check(false, "source: answered in time", "no answer to step " + sourceStep + " after " + sourceTimeout + " s");
        sourceStep = SourceDone;
        FinishIfDone();
    }

    // The downloads started since the last call.
    int NewDownloads() {
        int count = source.downloadCount - downloadsBefore;
        downloadsBefore = source.downloadCount;
        return count;
    }

    public void _OnPuzzleReady() {
        if (sourceStep == 0) {
            int band = ChessPuzzleData._BandFor(1500, source.bandLow, source.bandHigh);
            Check(source.manifestLoaded && band >= 0, "source: the manifest loaded, with a band for 1500",
                "loaded " + source.manifestLoaded + ", band " + band);
            if (band >= 0) {
                Check(source.bandLow[band] <= 1500 && 1500 <= source.bandHigh[band]
                        && source.bandLow[band] <= source.puzzleRating && source.puzzleRating <= source.bandHigh[band],
                    "source: a rated puzzle for 1500 is in the band holding 1500", "puzzle " + source.puzzleId
                        + " rated " + source.puzzleRating + ", band " + source.bandLow[band] + "-" + source.bandHigh[band]);
            }
            CheckInt(source.answerKind, ChessPuzzleSource.KindRated, "source: rated: answered as rated");
            CheckString(source.puzzleDate, "", "source: rated: no date");
            Check(source.puzzleId.Length > 0 && source.puzzleSolution.Length >= 2
                    && source.puzzleSolution.Length == ChessPuzzleData._Words(source.puzzleMoves).Length
                    && source.puzzleColor == ChessPuzzleData._PuzzleColor(source.puzzleFen),
                "source: rated: the puzzle with its solution and colour", source.puzzleId + ", "
                    + source.puzzleSolution.Length + " moves, colour " + source.puzzleColor);
            CheckInt(NewDownloads(), 2, "source: rated: two downloads (the manifest and a slot)");
            firstRatedId = source.puzzleId;
            sourceStep = 1;
            source.RequestRatedPuzzle(this, 1500, "abcde " + firstRatedId);
        } else if (sourceStep == 1) {
            Check(source.puzzleId.Length > 0 && source.puzzleId != firstRatedId,
                "source: a second rated puzzle, not the recent one", source.puzzleId + " after " + firstRatedId);
            CheckInt(NewDownloads(), 0, "source: the second puzzle of the band needs no download");
            sourceStep = 2;
            source.RequestDailyPuzzle(this, 2026, 12, 7);
        } else if (sourceStep == 2) {
            CheckString(source.puzzleId, "V2uuI", "source: the daily puzzle of 2026-12-07");
            CheckString(source.puzzleDate, "2026-12-07", "source: daily: its date");
            CheckInt(source.puzzleRating, 1989, "source: daily: its rating");
            CheckInt(source.puzzleSolution.Length, 6, "source: daily: its six moves");
            CheckInt(source.puzzleColor, ChessRules.White, "source: daily: solved as White");
            CheckInt(source.answerKind, ChessPuzzleSource.KindDaily, "source: daily: answered as daily");
            CheckInt(NewDownloads(), 1, "source: daily: one download (the year)");
            sourceStep = 3;
            source.RequestDailyPuzzle(this, 2026, 11, 12);
        } else {
            Check(false, "source: step " + sourceStep + " answered with a puzzle", source.puzzleId);
            NextSourceStep();
        }
    }

    public void _OnPuzzleFailed() {
        if (sourceStep == 3) {
            CheckInt(source.failReason, ChessPuzzleSource.FailNoPuzzle, "source: a day without a line: no puzzle");
            CheckInt(NewDownloads(), 0, "source: a day without a line: no download (the year is kept)");
        } else if (sourceStep == 4) {
            CheckInt(source.failReason, ChessPuzzleSource.FailNoDay, "source: a year before the daily files: no such day");
        } else if (sourceStep == 5) {
            CheckInt(source.failReason, ChessPuzzleSource.FailNoDay, "source: February 30th: no such day");
        } else {
            Check(false, "source: step " + sourceStep + " answered", "failed: reason " + source.failReason + " "
                + source.failError);
        }
        NextSourceStep();
    }

    public void _OnPuzzleYearReady() {
        if (sourceStep == 6) {
            CheckInt(source.answerYear, 2026, "source: a daily year: 2026");
            CheckInt(source.yearIds.Length, 365, "source: a daily year: a day each");
            CheckString(source.yearIds.Length == 365 ? source.yearIds[ChessPuzzleData._DayIndex(2026, 12, 7)] : "",
                "V2uuI", "source: a daily year: December 7th");
            CheckInt(source.answerKind, ChessPuzzleSource.KindDailyYear, "source: a daily year: answered as a year");
            CheckInt(NewDownloads(), 0, "source: a daily year: no download (kept)");
        } else {
            Check(false, "source: step " + sourceStep + " answered with a year", source.answerYear.ToString());
        }
        NextSourceStep();
    }

    // Moves on from a step answered (or failed) to the next request, from step 3 on.
    void NextSourceStep() {
        if (sourceStep < 3) sourceStep = 3;
        sourceStep++;
        if (sourceStep == 4) {
            source.RequestDailyPuzzle(this, 2019, 6, 1);
        } else if (sourceStep == 5) {
            source.RequestDailyPuzzle(this, 2026, 2, 30);
        } else if (sourceStep == 6) {
            source.RequestDailyYear(this, 2026);
        } else {
            sourceStep = SourceDone;
            FinishIfDone();
        }
    }

    // ---- The real files, spread across frames ----

    // 0: the slot's puzzles, 1: the daily file's lines (every line, the days' earlier ones too), 2: done.
    int realPhase = 2;
    int realIndex;
    int realConverted;
    int realRefused;
    string realRefusedIds = "";
    string[] slotIds;
    string[] slotFens;
    string[] slotMoves;
    string[] dailyLines;
    bool colorsMatch = true;
    System.Diagnostics.Stopwatch frameWatch;

    void StartRealFiles() {
        if (slotFile == null || dailyFile == null) {
            Check(false, "real files: assigned", "slotFile or dailyFile missing (Tools > Chess Board > Create Puzzle Test)");
            realDone = true;
            FinishIfDone();
            return;
        }
        string[] themes;
        int[] ratings;
        int skipped;
        int count = ChessPuzzleData._ParseData(slotFile.text, out slotIds, out slotFens, out slotMoves, out ratings,
            out themes, out skipped);
        CheckInt(count, ChessPuzzleData._Lines(slotFile.text).Length - 1, "real slot: every line a puzzle");
        CheckInt(skipped, 0, "real slot: nothing skipped");

        string[] dailyIds, dailyFens, dailyMoves, dailyThemes;
        int[] dailyRatings;
        count = ChessPuzzleData._ParseDaily(dailyFile.text, 2024, out dailyIds, out dailyFens, out dailyMoves,
            out dailyRatings, out dailyThemes, out skipped);
        dailyLines = ChessPuzzleData._Lines(dailyFile.text);
        CheckInt(skipped, 0, "real daily 2024: nothing skipped");
        CheckInt(count, 296, "real daily 2024: 296 days with a puzzle (298 lines, two days twice)");
        CheckString(dailyIds[ChessPuzzleData._DayIndex(2024, 6, 26)], "kPTmc", "real daily 2024: June 26th's last line");
        CheckString(dailyIds[ChessPuzzleData._DayIndex(2024, 12, 12)], "FWC24",
            "real daily 2024: December 12th's last line");

        frameWatch = new System.Diagnostics.Stopwatch();
        realPhase = 0;
        realIndex = 0;
    }

    // ---- Profile (16.5) ----

    // The test's own keys, so a player's real puzzle rating is never touched. Each run leaves a known state on them
    // (KeptState), which the next run (another Play Mode run, or a client rejoining) finds again.
    const string ProfilePrefix = "chess.test.puzzle.";
    // Never written, so reading it is reading a player with no puzzle keys.
    const string UnwrittenPrefix = "chess.test.puzzle.unwritten.";
    [Tooltip("Seconds after loading the profile checks wait for the local player's PlayerData.")]
    public float profileTimeout = 120f;
    bool profileRestored;
    bool profileDone;

    public override void OnPlayerRestored(VRCPlayerApi player) {
        if (Utilities.IsValid(player) && player.isLocal) profileRestored = true;
    }

    void UpdateProfile() {
        if (profileDone) return;
        if (profileRestored) {
            TestProfile();
        } else if (Time.timeSinceLevelLoad > profileTimeout) {
            Check(false, "profile: PlayerData restored", "no OnPlayerRestored for the local player after "
                + profileTimeout + " s");
        } else {
            return;
        }
        profileDone = true;
        FinishIfDone();
    }

    // The state a run leaves on the test keys: 1700 set, then MateInOne won.
    void KeptState(out float r, out float d, out float s) {
        ChessGlicko._PuzzleResult(1700f, ChessGlicko.StartDeviation, ChessGlicko.StartVolatility, 1530,
            Field(MateInOne, 4), true, out r, out d, out s);
    }

    string ProfileText(VRCPlayerApi me, string prefix) {
        return ChessPuzzleProfile._Rating(me, prefix).ToString("F4") + " / "
            + ChessPuzzleProfile._Deviation(me, prefix).ToString("F4") + " / "
            + ChessPuzzleProfile._Volatility(me, prefix).ToString("F6") + ", set "
            + ChessPuzzleProfile._IsSet(me, prefix) + ", played " + ChessPuzzleProfile._Played(me, prefix)
            + ", recent \"" + ChessPuzzleProfile._Recent(me, prefix) + "\", daily \""
            + ChessPuzzleProfile._LastDaily(me, prefix) + "\", dir " + ChessPuzzleProfile._Direction(me, prefix);
    }

    bool ProfileIs(VRCPlayerApi me, string prefix, float r, float d, float s, bool set, int played, string recent,
        string daily, int direction) {
        return Mathf.Abs(ChessPuzzleProfile._Rating(me, prefix) - r) < 0.001f
            && Mathf.Abs(ChessPuzzleProfile._Deviation(me, prefix) - d) < 0.001f
            && Mathf.Abs(ChessPuzzleProfile._Volatility(me, prefix) - s) < 0.0000001f
            && ChessPuzzleProfile._IsSet(me, prefix) == set && ChessPuzzleProfile._Played(me, prefix) == played
            && ChessPuzzleProfile._Recent(me, prefix) == recent && ChessPuzzleProfile._LastDaily(me, prefix) == daily
            && ChessPuzzleProfile._Direction(me, prefix) == direction;
    }

    void CheckProfile(VRCPlayerApi me, string prefix, float r, float d, float s, bool set, int played, string recent,
        string daily, int direction, string name) {
        Check(ProfileIs(me, prefix, r, d, s, set, played, recent, daily, direction), name, "got "
            + ProfileText(me, prefix));
    }

    void CheckProfileDefaults(VRCPlayerApi me, string prefix, string name) {
        CheckProfile(me, prefix, 1500f, 500f, 0.09f, false, 0, "", "", ChessPuzzleProfile.DirectionEarlier, name);
    }

    void TestProfile() {
        VRCPlayerApi me = Networking.LocalPlayer;
        string p = ProfilePrefix;
        string mateId = Field(MateInOne, 0);
        string mateThemes = Field(MateInOne, 4);
        string epId = Field(EnPassant, 0);
        string epThemes = Field(EnPassant, 4);
        float kr;
        float kd;
        float ks;
        KeptState(out kr, out kd, out ks);

        // What the previous run left (this Play Mode session, an earlier one, or an earlier visit of this client).
        if (ChessPuzzleProfile._IsSet(me, p)) {
            CheckProfile(me, p, kr, kd, ks, true, 1, mateId, "", ChessPuzzleProfile.DirectionEarlier,
                "profile: the previous run's rating kept (" + kr.ToString("F2") + ")");
        } else {
            Debug.Log("[PuzzleTest] profile: no previous run's rating on the test keys: " + ProfileText(me, p));
        }

        CheckProfileDefaults(me, UnwrittenPrefix, "profile: a first read gives 1500, deviation 500, volatility 0.09, "
            + "not set, nothing played, no recent ids, no daily date, the calendar going earlier");
        ChessPuzzleProfile._Reset(p);
        CheckProfileDefaults(me, p, "profile: Reset gives the first read's values");

        // Before the rating is set, and out-of-range starting ratings.
        float r;
        float d;
        float s;
        Check(!ChessPuzzleProfile._ApplyResult(p, mateId, 1530, mateThemes, true, out r, out d, out s)
            && r == 1500f, "profile: a result before the rating is set refused", "applied, " + r);
        Check(!ChessPuzzleProfile._SetStart(p, 399f) && !ChessPuzzleProfile._SetStart(p, 3001f)
            && !ChessPuzzleProfile._SetStart(p, float.NaN), "profile: a start rating outside 400..3000 refused",
            "accepted");
        CheckProfileDefaults(me, p, "profile: nothing written by the refusals");
        Check(ChessPuzzleProfile._SetStart(p, 400f) && ChessPuzzleProfile._SetStart(p, 3000f),
            "profile: 400 and 3000 accepted as start ratings", "refused");

        // Setting 1700, then a win and a loss, as ChessGlicko says.
        Check(ChessPuzzleProfile._SetStart(p, 1700f), "profile: 1700 set", "refused");
        CheckProfile(me, p, 1700f, 500f, 0.09f, true, 0, "", "", ChessPuzzleProfile.DirectionEarlier,
            "profile: 1700 set with deviation 500 and volatility 0.09");
        float er;
        float ed;
        float es;
        ChessGlicko._PuzzleResult(1700f, 500f, 0.09f, 1530, mateThemes, true, out er, out ed, out es);
        bool ok = ChessPuzzleProfile._ApplyResult(p, mateId, 1530, mateThemes, true, out r, out d, out s);
        Check(ok && r == er && d == ed && s == es, "profile: a win's values as ChessGlicko's",
            "got " + ok + ", " + r + " / " + d + " / " + s + ", expected " + er + " / " + ed + " / " + es);
        CheckProfile(me, p, er, ed, es, true, 1, mateId, "", ChessPuzzleProfile.DirectionEarlier,
            "profile: a win stored (" + er.ToString("F2") + "), one played, its id recent");
        float lr;
        float ld;
        float ls;
        ChessGlicko._PuzzleResult(er, ed, es, 1507, epThemes, false, out lr, out ld, out ls);
        ok = ChessPuzzleProfile._ApplyResult(p, epId, 1507, epThemes, false, out r, out d, out s);
        Check(ok && r == lr && d == ld && s == ls && lr < er, "profile: a loss's values as ChessGlicko's, lower",
            "got " + ok + ", " + r + " / " + d + " / " + s + ", expected " + lr + " / " + ld + " / " + ls);
        CheckProfile(me, p, lr, ld, ls, true, 2, mateId + " " + epId, "", ChessPuzzleProfile.DirectionEarlier,
            "profile: a loss stored (" + lr.ToString("F2") + "), two played, both ids recent");

        // The daily date and the calendar's direction.
        Check(ChessPuzzleProfile._SetLastDaily(p, "2026-12-07"), "profile: a daily date stored", "refused");
        Check(!ChessPuzzleProfile._SetLastDaily(p, "2026-02-30") && !ChessPuzzleProfile._SetLastDaily(p, "")
            && !ChessPuzzleProfile._SetLastDaily(p, "07.12.2026"), "profile: a daily text that isn't a date refused",
            "accepted");
        CheckString(ChessPuzzleProfile._LastDaily(me, p), "2026-12-07", "profile: the daily date read back");
        ChessPuzzleProfile._SetDirection(p, ChessPuzzleProfile.DirectionLater);
        CheckInt(ChessPuzzleProfile._Direction(me, p), ChessPuzzleProfile.DirectionLater,
            "profile: the calendar going later");
        ChessPuzzleProfile._SetDirection(p, 5);
        CheckInt(ChessPuzzleProfile._Direction(me, p), ChessPuzzleProfile.DirectionEarlier,
            "profile: another direction stored as earlier");
        ChessPuzzleProfile._SetDirection(p, ChessPuzzleProfile.DirectionLater);

        // The recent ids keep the last 200, oldest dropped, an id given again moved last.
        CheckString(ChessPuzzleProfile._AddRecent("a b c", "b"), "a c b", "profile: an id given again moved last");
        CheckString(ChessPuzzleProfile._AddRecent("a b", ""), "a b", "profile: an empty id not added");
        CheckString(ChessPuzzleProfile._AddRecent("a b", "c d"), "a b", "profile: an id with a space not added");
        CheckString(ChessPuzzleProfile._AddRecent("", "a"), "a", "profile: the first id");
        for (int i = 0; i < 205; i++) ChessPuzzleProfile._Remember(p, "t" + i);
        string[] recent = ChessPuzzleData._Words(ChessPuzzleProfile._Recent(me, p));
        Check(recent.Length == ChessPuzzleProfile.RecentLimit && recent[0] == "t5" && recent[199] == "t204",
            "profile: the recent ids keep the last 200", "got " + recent.Length + ", first "
            + (recent.Length > 0 ? recent[0] : "none") + ", last " + (recent.Length > 0 ? recent[recent.Length - 1]
            : "none"));
        ChessPuzzleProfile._Remember(p, "t100");
        recent = ChessPuzzleData._Words(ChessPuzzleProfile._Recent(me, p));
        Check(recent.Length == 200 && recent[0] == "t5" && recent[199] == "t100" && recent[95] == "t101",
            "profile: an id remembered again moved last, none dropped", "got " + recent.Length);
        CheckInt(ChessPuzzleProfile._Played(me, p), 2, "profile: remembering doesn't count as playing");

        // Reset clears every key.
        ChessPuzzleProfile._Reset(p);
        CheckProfileDefaults(me, p, "profile: Reset clears every key");

        // The state left for the next run.
        ChessPuzzleProfile._SetStart(p, 1700f);
        ChessPuzzleProfile._ApplyResult(p, mateId, 1530, mateThemes, true, out r, out d, out s);
        CheckProfile(me, p, kr, kd, ks, true, 1, mateId, "", ChessPuzzleProfile.DirectionEarlier,
            "profile: the state for the next run left");
    }

    void Update() {
        CheckSourceTimeout();
        UpdateProfile();
        if (realPhase >= 2) return;
        frameWatch.Reset();
        frameWatch.Start();
        while (realPhase < 2 && frameWatch.Elapsed.TotalMilliseconds < msPerFrame) {
            if (realPhase == 0) {
                if (realIndex >= slotIds.Length) {
                    FinishRealFile("real slot");
                    realPhase = 1;
                    realIndex = 1;
                    continue;
                }
                ConvertReal(slotIds[realIndex], slotFens[realIndex], slotMoves[realIndex]);
            } else {
                if (realIndex >= dailyLines.Length) {
                    FinishRealFile("real daily 2024");
                    realPhase = 2;
                    realDone = true;
                    FinishIfDone();
                    break;
                }
                string[] parts = dailyLines[realIndex].Split(new char[] { ';' });
                if (parts.Length == 6) ConvertReal(parts[1], parts[2], parts[3]);
                else ConvertReal(parts[0], "", "");
            }
            realIndex++;
        }
    }

    void ConvertReal(string id, string fen, string moves) {
        int[] solution;
        int color;
        if (ChessPuzzleData._ConvertMoves(fen, moves, out solution, out color)) {
            realConverted++;
            if (color != ChessPuzzleData._PuzzleColor(fen) || solution.Length != moves.Split(new char[] { ' ' }).Length) {
                colorsMatch = false;
            }
        } else {
            realRefused++;
            if (realRefused <= 10) {
                realRefusedIds += " " + id;
                Debug.Log("[PuzzleTest] refused " + id + ";" + fen + ";" + moves);
            }
        }
    }

    void FinishRealFile(string name) {
        Check(realRefused == 0, name + ": every puzzle converts (" + realConverted + ")",
            realRefused + " refused:" + realRefusedIds);
        Check(colorsMatch, name + ": every solution as long as its moves, for the puzzle's colour", "one differs");
        realConverted = 0;
        realRefused = 0;
        realRefusedIds = "";
        colorsMatch = true;
    }
}
