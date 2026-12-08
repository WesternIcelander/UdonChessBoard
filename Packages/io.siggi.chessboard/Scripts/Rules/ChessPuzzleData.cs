using UdonSharp;

namespace SiggiChessBoard {
    // The puzzle data of the ChessPuzzles site (docs/puzzles.md, PLAN.md 16.2): parsing the manifest (m.txt), a data
    // slot (d/NNNNN.txt) and a daily year (daily/YYYY.txt) into arrays; a puzzle's UCI moves into packed moves; picking
    // a band, a slot and a puzzle; and the calendar's date arithmetic. Every method is internal (the files' format is
    // the site's, not the package's API), for ChessPuzzleSource, the board and the UI.
    // Holds no state; everything comes in through parameters (see docs/architecture.md).
    // Abstract because it is never placed as a component, only used for its constants and static methods.
    public abstract class ChessPuzzleData : UdonSharpBehaviour {
        // The first line of each kind of file.
        public const string ManifestHeader = "#m1";
        public const string DataHeader = "#v1";
        public const string DailyHeader = "#d1";
        // Data slots are numbered 0 to SlotLimit - 1 (the puller's slotLimit, the prefab's URLs).
        public const int SlotLimit = 40000;

        // ---- Lines ----

        // The text's lines, without their line ends ("\r\n" or "\n"); a final empty line (after the last line end)
        // is left out.
        public static string[] _Lines(string text) {
            if (text == null) return new string[0];
            string[] lines = text.Split(new char[] { '\n' });
            int count = lines.Length;
            if (count > 0 && lines[count - 1].Length == 0) count--;
            string[] result = new string[count];
            for (int i = 0; i < count; i++) {
                string line = lines[i];
                result[i] = line.Length > 0 && line[line.Length - 1] == '\r' ? line.Substring(0, line.Length - 1) : line;
            }
            return result;
        }

        // The words of text separated by spaces, empty ones left out.
        public static string[] _Words(string text) {
            string[] parts = text.Split(new char[] { ' ' });
            int count = 0;
            for (int i = 0; i < parts.Length; i++) {
                if (parts[i].Length > 0) count++;
            }
            string[] words = new string[count];
            count = 0;
            for (int i = 0; i < parts.Length; i++) {
                if (parts[i].Length > 0) words[count++] = parts[i];
            }
            return words;
        }

        // ---- The manifest ----

        // Parses m.txt. False (and empty arrays, no daily years: dailyFirst > dailyLast) unless the first line is
        // ManifestHeader. Each "rating lo hi slots a b [c d …]" line is a band: band i holds the puzzles rated
        // bandLow[i]..bandHigh[i] (inclusive), in the slot ranges rangeStart[r]..rangeEnd[r] (inclusive) for r from
        // bandRanges[i] to bandRanges[i + 1] - 1 (so bandRanges has one more entry than there are bands). "daily first
        // last" gives the daily years, "built yyyy-mm-dd" the date the data last changed. Keys it doesn't know are
        // skipped, and so is a malformed line of a key it knows (counted in skipped): lo > hi, a range a > b, a slot
        // outside 0..SlotLimit - 1, an odd number of slot numbers, or anything not a number.
        public static bool _ParseManifest(string text, out int[] bandLow, out int[] bandHigh, out int[] bandRanges,
            out int[] rangeStart, out int[] rangeEnd, out int dailyFirst, out int dailyLast, out string built,
            out int skipped) {
            bandLow = new int[0];
            bandHigh = new int[0];
            bandRanges = new int[] { 0 };
            rangeStart = new int[0];
            rangeEnd = new int[0];
            dailyFirst = 1;
            dailyLast = 0;
            built = "";
            skipped = 0;
            string[] lines = _Lines(text);
            if (lines.Length == 0 || lines[0] != ManifestHeader) return false;

            int[] lows = new int[lines.Length];
            int[] highs = new int[lines.Length];
            int[] firsts = new int[lines.Length + 1];
            int bandCount = 0;
            int[] starts = new int[16];
            int[] ends = new int[16];
            int rangeCount = 0;
            for (int i = 1; i < lines.Length; i++) {
                string[] words = _Words(lines[i]);
                if (words.Length == 0) continue;
                string key = words[0];
                if (key == "rating") {
                    // rating lo hi slots a b [c d …]
                    int pairs = (words.Length - 4) / 2;
                    bool ok = words.Length >= 6 && words.Length % 2 == 0 && words[3] == "slots";
                    int low = ok ? ChessFen._ParseCount(words[1]) : -1;
                    int high = ok ? ChessFen._ParseCount(words[2]) : -1;
                    ok = ok && low >= 0 && high >= low;
                    for (int p = 0; ok && p < pairs; p++) {
                        int a = ChessFen._ParseCount(words[4 + 2 * p]);
                        int b = ChessFen._ParseCount(words[5 + 2 * p]);
                        ok = a >= 0 && b >= a && b < SlotLimit;
                    }
                    if (!ok) {
                        skipped++;
                        continue;
                    }
                    if (rangeCount + pairs > starts.Length) {
                        starts = GrowInts(starts, rangeCount + pairs);
                        ends = GrowInts(ends, rangeCount + pairs);
                    }
                    lows[bandCount] = low;
                    highs[bandCount] = high;
                    firsts[bandCount] = rangeCount;
                    for (int p = 0; p < pairs; p++) {
                        starts[rangeCount] = ChessFen._ParseCount(words[4 + 2 * p]);
                        ends[rangeCount] = ChessFen._ParseCount(words[5 + 2 * p]);
                        rangeCount++;
                    }
                    bandCount++;
                } else if (key == "daily") {
                    int first = words.Length == 3 ? ChessFen._ParseCount(words[1]) : -1;
                    int last = words.Length == 3 ? ChessFen._ParseCount(words[2]) : -1;
                    if (first < 1 || last < first || last > 9999) {
                        skipped++;
                        continue;
                    }
                    dailyFirst = first;
                    dailyLast = last;
                } else if (key == "built") {
                    int y, m, d;
                    if (words.Length != 2 || !_ParseDate(words[1], out y, out m, out d)) {
                        skipped++;
                        continue;
                    }
                    built = words[1];
                }
            }
            firsts[bandCount] = rangeCount;

            bandLow = new int[bandCount];
            bandHigh = new int[bandCount];
            bandRanges = new int[bandCount + 1];
            System.Array.Copy(lows, bandLow, bandCount);
            System.Array.Copy(highs, bandHigh, bandCount);
            System.Array.Copy(firsts, bandRanges, bandCount + 1);
            rangeStart = new int[rangeCount];
            rangeEnd = new int[rangeCount];
            System.Array.Copy(starts, rangeStart, rangeCount);
            System.Array.Copy(ends, rangeEnd, rangeCount);
            return true;
        }

        static int[] GrowInts(int[] array, int needed) {
            int size = array.Length * 2;
            if (size < needed) size = needed;
            int[] grown = new int[size];
            System.Array.Copy(array, grown, array.Length);
            return grown;
        }

        // ---- Data and daily files ----

        // The fields of a puzzle line, "id;fen;moves;rating;themes", starting at field first of parts. False if they
        // aren't all there and well-formed: an id of letters and digits, a non-empty FEN and moves, a rating that's a
        // number. Themes may be empty. The FEN and moves are checked only when the puzzle is converted
        // (_ConvertMoves).
        static bool PuzzleFields(string[] parts, int first, out string id, out string fen, out string moves,
            out int rating, out string themes) {
            id = "";
            fen = "";
            moves = "";
            rating = -1;
            themes = "";
            if (parts.Length != first + 5) return false;
            id = parts[first];
            fen = parts[first + 1];
            moves = parts[first + 2];
            rating = ChessFen._ParseCount(parts[first + 3]);
            themes = parts[first + 4];
            if (id.Length == 0 || fen.Trim().Length == 0 || moves.Trim().Length == 0 || rating < 0) return false;
            for (int i = 0; i < id.Length; i++) {
                char c = id[i];
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) return false;
            }
            return true;
        }

        // Parses a data slot (d/NNNNN.txt): DataHeader, then "id;fen;moves;rating;themes" lines. Returns the number
        // of puzzles, filling the arrays with exactly that many; -1 (and empty arrays) unless the first line is
        // DataHeader. A malformed line (PuzzleFields) is skipped and counted in skipped.
        public static int _ParseData(string text, out string[] ids, out string[] fens, out string[] moves,
            out int[] ratings, out string[] themes, out int skipped) {
            ids = new string[0];
            fens = new string[0];
            moves = new string[0];
            ratings = new int[0];
            themes = new string[0];
            skipped = 0;
            string[] lines = _Lines(text);
            if (lines.Length == 0 || lines[0] != DataHeader) return -1;

            string[] lineIds = new string[lines.Length];
            string[] lineFens = new string[lines.Length];
            string[] lineMoves = new string[lines.Length];
            int[] lineRatings = new int[lines.Length];
            string[] lineThemes = new string[lines.Length];
            int count = 0;
            for (int i = 1; i < lines.Length; i++) {
                string id, fen, solution, puzzleThemes;
                int rating;
                if (!PuzzleFields(lines[i].Split(new char[] { ';' }), 0, out id, out fen, out solution, out rating,
                        out puzzleThemes)) {
                    skipped++;
                    continue;
                }
                lineIds[count] = id;
                lineFens[count] = fen;
                lineMoves[count] = solution;
                lineRatings[count] = rating;
                lineThemes[count] = puzzleThemes;
                count++;
            }
            ids = new string[count];
            fens = new string[count];
            moves = new string[count];
            ratings = new int[count];
            themes = new string[count];
            System.Array.Copy(lineIds, ids, count);
            System.Array.Copy(lineFens, fens, count);
            System.Array.Copy(lineMoves, moves, count);
            System.Array.Copy(lineRatings, ratings, count);
            System.Array.Copy(lineThemes, themes, count);
            return count;
        }

        // Parses a daily year (daily/YYYY.txt) of year: DailyHeader, then "YYYY-MM-DD;id;fen;moves;rating;themes"
        // lines. The arrays get one entry per day of the year (_DayIndex), the day's puzzle or "" (and rating -1) for
        // a day without one; a day with several lines gets the last. Returns the number of days with a puzzle; -1
        // (and arrays of empty days) unless the first line is DailyHeader. A malformed line (PuzzleFields, or a date
        // that isn't a day of year) is skipped and counted in skipped.
        public static int _ParseDaily(string text, int year, out string[] ids, out string[] fens, out string[] moves,
            out int[] ratings, out string[] themes, out int skipped) {
            int days = _DaysInYear(year);
            ids = new string[days];
            fens = new string[days];
            moves = new string[days];
            ratings = new int[days];
            themes = new string[days];
            for (int i = 0; i < days; i++) {
                ids[i] = "";
                fens[i] = "";
                moves[i] = "";
                ratings[i] = -1;
                themes[i] = "";
            }
            skipped = 0;
            string[] lines = _Lines(text);
            if (lines.Length == 0 || lines[0] != DailyHeader) return -1;

            int count = 0;
            for (int i = 1; i < lines.Length; i++) {
                string[] parts = lines[i].Split(new char[] { ';' });
                string id, fen, solution, puzzleThemes;
                int rating, y, m, d;
                if (!PuzzleFields(parts, 1, out id, out fen, out solution, out rating, out puzzleThemes)
                    || !_ParseDate(parts[0], out y, out m, out d) || y != year) {
                    skipped++;
                    continue;
                }
                int day = _DayIndex(y, m, d);
                if (ids[day].Length == 0) count++;
                ids[day] = id;
                fens[day] = fen;
                moves[day] = solution;
                ratings[day] = rating;
                themes[day] = puzzleThemes;
            }
            return count;
        }

        // ---- Moves ----

        // A puzzle's UCI moves (space-separated, "e2e4", "e7e8q", castling as "e1g1" or the king onto its rook)
        // as packed moves, replayed from fen: the opponent's move first, then the solution. False (solution empty,
        // color NoColor) if the FEN doesn't parse, there are fewer than two moves, or any move isn't legal in its
        // position: a puzzle is refused whole. color is the colour the player solves for, the side to move after the
        // opponent's move.
        public static bool _ConvertMoves(string fen, string uci, out int[] solution, out int color) {
            solution = new int[0];
            color = ChessRules.NoColor;
            byte[] board = new byte[64];
            int[] state = new int[ChessPosition.StateLength];
            int halfmoveClock, fullmoveNumber;
            if (!ChessFen.ParseFen(fen, board, state, out halfmoveClock, out fullmoveNumber)) return false;
            string[] words = _Words(uci);
            int side = state[ChessPosition.StateSideToMove];
            if (words.Length < 2) return false;
            int[] moves = new int[ChessMoves.MaxMoves];
            int[] packed = new int[words.Length];
            for (int i = 0; i < words.Length; i++) {
                int count = ChessMoves.GenerateLegalMoves(board, state, moves, true);
                int move = _FindUciMove(words[i], moves, count);
                if (move == 0) return false;
                packed[i] = move;
                ChessPosition.MakeMove(board, state, move);
            }
            solution = packed;
            color = ChessRules.OtherColor(side);
            return true;
        }

        // The legal move among moves[0..count) that the UCI move word names; 0 for none (no legal move packs to 0: its piece
        // type is never NoPieceType). A promotion needs its fifth character (q, r, b or n), and a move without one
        // can't be a promotion.
        public static int _FindUciMove(string word, int[] moves, int count) {
            if (word.Length != 4 && word.Length != 5) return 0;
            int from = ChessRules.ParseSquare(word.Substring(0, 2));
            int to = ChessRules.ParseSquare(word.Substring(2, 2));
            if (from == ChessRules.NoSquare || to == ChessRules.NoSquare) return 0;
            int promotion = ChessRules.NoPieceType;
            if (word.Length == 5) {
                char c = word[4];
                if (c != 'q' && c != 'r' && c != 'b' && c != 'n') return 0;
                promotion = ChessRules.PieceTypeFromLetter((char)(c - 'a' + 'A'));
            }
            for (int i = 0; i < count; i++) {
                int move = moves[i];
                if (ChessRules.MoveFrom(move) != from || ChessRules.MovePromotion(move) != promotion) continue;
                int target = ChessRules.MoveTo(move);
                if (ChessRules.MoveIsCastle(move)) {
                    // Packed: onto the rook's square. UCI: the king's destination, or the rook's square.
                    int kingTo = (from & 56) | (ChessRules.FileOf(target) > ChessRules.FileOf(from)
                        ? ChessPosition.KingSideKingFile : ChessPosition.QueenSideKingFile);
                    if (to == kingTo || to == target) return move;
                } else if (to == target) {
                    return move;
                }
            }
            return 0;
        }

        // The colour the player solves a puzzle starting from fen for (the side not to move in it, since the
        // opponent moves first); NoColor if the FEN doesn't parse.
        public static int _PuzzleColor(string fen) {
            byte[] board = new byte[64];
            int[] state = new int[ChessPosition.StateLength];
            int halfmoveClock, fullmoveNumber;
            if (!ChessFen.ParseFen(fen, board, state, out halfmoveClock, out fullmoveNumber)) return ChessRules.NoColor;
            return ChessRules.OtherColor(state[ChessPosition.StateSideToMove]);
        }

        // ---- Picking ----

        // The band for rating: the one holding it, else the nearest (by rating distance, the lower on a tie); -1 if
        // there are no bands.
        public static int _BandFor(int rating, int[] bandLow, int[] bandHigh) {
            int best = -1;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < bandLow.Length; i++) {
                int distance = rating < bandLow[i] ? bandLow[i] - rating : rating > bandHigh[i] ? rating - bandHigh[i] : 0;
                if (distance < bestDistance || (distance == bestDistance && best >= 0 && bandLow[i] < bandLow[best])) {
                    best = i;
                    bestDistance = distance;
                }
            }
            return best;
        }

        // The number of slots in band (all its ranges).
        public static int _SlotCount(int band, int[] bandRanges, int[] rangeStart, int[] rangeEnd) {
            int count = 0;
            for (int r = bandRanges[band]; r < bandRanges[band + 1]; r++) count += rangeEnd[r] - rangeStart[r] + 1;
            return count;
        }

        // band's index-th slot (0 to _SlotCount - 1), counting through its ranges in order; -1 outside them.
        public static int _SlotAt(int band, int index, int[] bandRanges, int[] rangeStart, int[] rangeEnd) {
            if (index < 0) return -1;
            for (int r = bandRanges[band]; r < bandRanges[band + 1]; r++) {
                int size = rangeEnd[r] - rangeStart[r] + 1;
                if (index < size) return rangeStart[r] + index;
                index -= size;
            }
            return -1;
        }

        // A random slot of band; -1 if it has none.
        public static int _RandomSlot(int band, int[] bandRanges, int[] rangeStart, int[] rangeEnd) {
            int count = _SlotCount(band, bandRanges, rangeStart, rangeEnd);
            if (count == 0) return -1;
            return _SlotAt(band, UnityEngine.Random.Range(0, count), bandRanges, rangeStart, rangeEnd);
        }

        // Whether id is among recent (ids separated by spaces).
        public static bool _IsRecent(string recent, string id) {
            return (" " + recent + " ").Contains(" " + id + " ");
        }

        // The number of ids not among recent.
        public static int _FreshCount(string[] ids, string recent) {
            string padded = " " + recent + " ";
            int count = 0;
            for (int i = 0; i < ids.Length; i++) {
                if (!padded.Contains(" " + ids[i] + " ")) count++;
            }
            return count;
        }

        // The index in ids of the pick-th id (0 to _FreshCount - 1) not among recent; -1 outside them.
        public static int _FreshAt(string[] ids, string recent, int pick) {
            if (pick < 0) return -1;
            string padded = " " + recent + " ";
            for (int i = 0; i < ids.Length; i++) {
                if (padded.Contains(" " + ids[i] + " ")) continue;
                if (pick == 0) return i;
                pick--;
            }
            return -1;
        }

        // A random index in ids whose id isn't among recent; -1 if every one is.
        public static int _RandomFresh(string[] ids, string recent) {
            int count = _FreshCount(ids, recent);
            if (count == 0) return -1;
            return _FreshAt(ids, recent, UnityEngine.Random.Range(0, count));
        }

        // ---- Dates ----

        public static bool _IsLeapYear(int year) {
            return (year % 4 == 0 && year % 100 != 0) || year % 400 == 0;
        }

        public static int _DaysInYear(int year) {
            return _IsLeapYear(year) ? 366 : 365;
        }

        // month 1 to 12; 0 for anything else.
        public static int _DaysInMonth(int year, int month) {
            switch (month) {
                case 1: case 3: case 5: case 7: case 8: case 10: case 12: return 31;
                case 4: case 6: case 9: case 11: return 30;
                case 2: return _IsLeapYear(year) ? 29 : 28;
                default: return 0;
            }
        }

        // Whether year-month-day is a day (years 1 to 9999).
        public static bool _IsDate(int year, int month, int day) {
            return year >= 1 && year <= 9999 && day >= 1 && day <= _DaysInMonth(year, month);
        }

        // "yyyy-mm-dd" (exactly) into its numbers; false (and zeros) if it isn't one or isn't a day.
        public static bool _ParseDate(string text, out int year, out int month, out int day) {
            year = 0;
            month = 0;
            day = 0;
            if (text == null || text.Length != 10 || text[4] != '-' || text[7] != '-') return false;
            int y = ChessFen._ParseCount(text.Substring(0, 4));
            int m = ChessFen._ParseCount(text.Substring(5, 2));
            int d = ChessFen._ParseCount(text.Substring(8, 2));
            if (y < 0 || m < 0 || d < 0 || !_IsDate(y, m, d)) return false;
            year = y;
            month = m;
            day = d;
            return true;
        }

        // "yyyy-mm-dd".
        public static string _DateText(int year, int month, int day) {
            return Pad(year, 4) + "-" + Pad(month, 2) + "-" + Pad(day, 2);
        }

        static string Pad(int value, int digits) {
            string text = value.ToString();
            while (text.Length < digits) text = "0" + text;
            return text;
        }

        // The day's index in its year, 0 for January 1st.
        public static int _DayIndex(int year, int month, int day) {
            int index = day - 1;
            for (int m = 1; m < month; m++) index += _DaysInMonth(year, m);
            return index;
        }

        // The month and day of year's index-th day (_DayIndex); false (and zeros) outside the year.
        public static bool _DateOfDayIndex(int year, int index, out int month, out int day) {
            month = 0;
            day = 0;
            if (index < 0 || index >= _DaysInYear(year)) return false;
            int m = 1;
            while (index >= _DaysInMonth(year, m)) {
                index -= _DaysInMonth(year, m);
                m++;
            }
            month = m;
            day = index + 1;
            return true;
        }

        // Days since 1970-01-01 (negative before it), in the proleptic Gregorian calendar.
        public static int _DaysSinceEpoch(int year, int month, int day) {
            int y = month <= 2 ? year - 1 : year;
            int era = (y >= 0 ? y : y - 399) / 400;
            int yearOfEra = y - era * 400;
            int dayOfYear = (153 * (month > 2 ? month - 3 : month + 9) + 2) / 5 + day - 1;
            int dayOfEra = yearOfEra * 365 + yearOfEra / 4 - yearOfEra / 100 + dayOfYear;
            return era * 146097 + dayOfEra - 719468;
        }

        // The day's weekday, 0 for Sunday to 6 for Saturday (the calendar's weeks start on Sunday).
        public static int _Weekday(int year, int month, int day) {
            // 1970-01-01 was a Thursday (4).
            int weekday = (_DaysSinceEpoch(year, month, day) + 4) % 7;
            return weekday < 0 ? weekday + 7 : weekday;
        }

        // The weekday of the month's 1st (_Weekday): the calendar's column for it.
        public static int _FirstWeekday(int year, int month) {
            return _Weekday(year, month, 1);
        }

        // The nearest day after index (direction 1) or before it (direction -1) whose entry in dayIds (one per day of
        // a year, as _ParseDaily fills them) isn't empty; -1 if there's none in that direction. index may be just
        // outside the year (-1 or dayIds.Length) to start at its first or last day.
        public static int _StepDay(string[] dayIds, int index, int direction) {
            for (int i = index + direction; i >= 0 && i < dayIds.Length; i += direction) {
                if (dayIds[i].Length > 0) return i;
            }
            return -1;
        }
    }
}
