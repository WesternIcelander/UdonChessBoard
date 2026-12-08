using System;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.StringLoading;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

namespace SiggiChessBoard {
    // Where the puzzles come from (docs/puzzles.md, PLAN.md 16.4): the ChessPuzzles site's URLs, the downloads and the
    // caches, on the Chess Puzzles prefab (one per world). A requester (the board's UI, the calendar, a test) asks for a
    // rated puzzle near a rating, a day's daily puzzle, or a daily year's days; the source downloads what it needs
    // (the manifest, a data slot, a daily year), one download at a time, and answers with SendCustomEvent on the
    // requester: _OnPuzzleReady (a puzzle, in the answer fields below), _OnPuzzleYearReady (a year's days, in yearIds)
    // or _OnPuzzleFailed (failReason). The answer fields hold the answer until the next one, so a requester copies what
    // it needs in its event. Requests are answered in the order they were made; one answerable from the caches is
    // answered at once, before the request call returns. Only the local client downloads: the board syncs the puzzle
    // itself, so watchers never ask. Holds no board and touches no world objects.
    // The URLs are VRCUrls, which can't be built at run time: an editor script (ChessPuzzleSourceEditor) builds them
    // from baseUrl, and the build check refills them whenever any doesn't match it.
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ChessPuzzleSource : UdonSharpBehaviour {
        // The daily years the URLs cover (the manifest's daily range is checked too).
        public const int FirstDailyYear = 2020;
        public const int LastDailyYear = 2099;
        public const int DailyYearCount = LastDailyYear - FirstDailyYear + 1;
        // How many data slots are kept, the least recently used dropped first.
        public const int CachedSlots = 4;
        // How many puzzle ids given this session are kept out of rated picks besides the requester's recent ones.
        public const int ServedMemory = 200;

        // What was asked (answerKind).
        public const int KindRated = 1;
        public const int KindDaily = 2;
        public const int KindDailyYear = 3;

        // Why a request failed (failReason).
        public const int FailDownload = 1;   // a download failed (failError says why) or a file didn't parse
        public const int FailNoDay = 2;      // no such day: not a date, or a year the site has no daily file for
        public const int FailNoPuzzle = 3;   // no puzzle: a day without one, no band, or none left that isn't recent

        // The answer events a requester implements (public methods).
        public const string EventReady = "_OnPuzzleReady";
        public const string EventYearReady = "_OnPuzzleYearReady";
        public const string EventFailed = "_OnPuzzleFailed";

        [Tooltip("Where the puzzle files are: the ChessPuzzles site (m.txt, d/NNNNN.txt, daily/YYYY.txt under it). "
            + "Change it only for a copy of the data hosted elsewhere; the URLs are rebuilt from it. A host other than "
            + "*.github.io, gist.githubusercontent.com, pastebin.com, *.disbridge.com or *.vrcdn.cloud needs players to "
            + "allow untrusted URLs.")]
        public string baseUrl = DefaultBaseUrl;
        public const string DefaultBaseUrl = "https://westernicelander.github.io/ChessPuzzles/";

        // Built from baseUrl by the editor (ChessPuzzleSourceEditor), never by hand: m.txt, d/00000.txt to
        // d/<SlotLimit - 1>.txt, daily/<FirstDailyYear>.txt to daily/<LastDailyYear>.txt.
        [HideInInspector] public VRCUrl manifestUrl;
        [HideInInspector] public VRCUrl[] slotUrls = new VRCUrl[0];
        [HideInInspector] public VRCUrl[] dailyUrls = new VRCUrl[0];

        // ---- The answer (until the next) ----

        // The request answered (Request*), and why it failed (Fail*, 0 for an answer); failError is a failed
        // download's error text.
        [NonSerialized] public int answerKind;
        [NonSerialized] public int failReason;
        [NonSerialized] public string failError = "";
        // The puzzle (_OnPuzzleReady): its Lichess id, FEN (before the opponent's move), UCI moves, rating and themes
        // as in the file; its date (yyyy-mm-dd) for a daily one, "" for a rated one; and its moves as packed moves
        // (the opponent's first) with the colour the player solves for (ChessPuzzleData._ConvertMoves).
        [NonSerialized] public string puzzleId = "";
        [NonSerialized] public string puzzleFen = "";
        [NonSerialized] public string puzzleMoves = "";
        [NonSerialized] public int puzzleRating;
        [NonSerialized] public string puzzleThemes = "";
        [NonSerialized] public string puzzleDate = "";
        [NonSerialized] public int[] puzzleSolution = new int[0];
        [NonSerialized] public int puzzleColor = ChessRules.NoColor;
        // A daily year (_OnPuzzleYearReady, and the year of a daily answer): the year and its days' puzzle ids, one per
        // day (ChessPuzzleData._DayIndex), "" for a day without one. The cache's own array: don't change it.
        [NonSerialized] public int answerYear;
        [NonSerialized] public string[] yearIds = new string[0];

        // ---- The manifest, once downloaded ----

        [NonSerialized] public bool manifestLoaded;
        [NonSerialized] public int[] bandLow = new int[0];
        [NonSerialized] public int[] bandHigh = new int[0];
        [NonSerialized] public int[] bandRanges = new int[] { 0 };
        [NonSerialized] public int[] rangeStart = new int[0];
        [NonSerialized] public int[] rangeEnd = new int[0];
        // The years with daily files (dailyFirst > dailyLast for none), and the date the data last changed.
        [NonSerialized] public int dailyFirst = 1;
        [NonSerialized] public int dailyLast;
        [NonSerialized] public string built = "";

        // How many downloads were started (for tests).
        [NonSerialized] public int downloadCount;

        // ---- The requests waiting, oldest first ----

        UdonSharpBehaviour[] queueRequester = new UdonSharpBehaviour[0];
        int[] queueKind = new int[0];
        int[] queueA = new int[0];       // rating, or year
        int[] queueB = new int[0];       // day index of the year (daily)
        string[] queueRecent = new string[0];
        int queueCount;
        // Whether the queue is being worked through (so a request made from an answer event only queues).
        bool processing;

        // ---- The download under way ----

        const int LoadingNone = 0;
        const int LoadingManifest = 1;
        const int LoadingSlot = 2;
        const int LoadingYear = 3;
        int loading = LoadingNone;
        int loadingNumber;

        // ---- The caches ----

        // Data slots: the slot number (-1 for an empty entry), when it was last used, and its puzzles.
        int[] cachedSlot = new int[] { -1, -1, -1, -1 }; // CachedSlots entries
        int[] cachedUse = new int[CachedSlots];
        int useCounter;
        string[][] slotIds = new string[CachedSlots][];
        string[][] slotFens = new string[CachedSlots][];
        string[][] slotMoves = new string[CachedSlots][];
        int[][] slotRatings = new int[CachedSlots][];
        string[][] slotThemes = new string[CachedSlots][];
        // Daily years, by year - FirstDailyYear; null until downloaded.
        string[][] yearIdCache = new string[DailyYearCount][];
        string[][] yearFens = new string[DailyYearCount][];
        string[][] yearMoves = new string[DailyYearCount][];
        int[][] yearRatings = new int[DailyYearCount][];
        string[][] yearThemes = new string[DailyYearCount][];
        // The ids given in rated answers this session, space-separated, the last ServedMemory.
        string served = "";

        // ---- Requests ----

        // Asks for a rated puzzle for a player rated rating: from the manifest's band holding it (else the nearest), a
        // slot of that band already downloaded if one has a puzzle left, otherwise a random one; a random puzzle in it
        // whose id isn't in recent (space-separated ids) nor given before this session. Answers requester with
        // _OnPuzzleReady or _OnPuzzleFailed.
        public void RequestRatedPuzzle(UdonSharpBehaviour requester, int rating, string recent) {
            Enqueue(requester, KindRated, rating, 0, recent);
        }

        // Asks for the daily puzzle of year-month-day (UTC). Answers requester with _OnPuzzleReady (puzzleDate set) or
        // _OnPuzzleFailed: FailNoDay for a date that isn't one or a year without a daily file, FailNoPuzzle for a day
        // without a puzzle.
        public void RequestDailyPuzzle(UdonSharpBehaviour requester, int year, int month, int day) {
            if (!ChessPuzzleData._IsDate(year, month, day)) {
                Enqueue(requester, KindDaily, year, -1, "");
                return;
            }
            Enqueue(requester, KindDaily, year, ChessPuzzleData._DayIndex(year, month, day), "");
        }

        // Asks for a daily year's days (for the calendar). Answers requester with _OnPuzzleYearReady (answerYear,
        // yearIds) or _OnPuzzleFailed (FailNoDay for a year without a daily file).
        public void RequestDailyYear(UdonSharpBehaviour requester, int year) {
            Enqueue(requester, KindDailyYear, year, 0, "");
        }

        // Whether year's daily file is downloaded already (its days can be read at once).
        public bool HasDailyYear(int year) {
            int index = year - FirstDailyYear;
            return index >= 0 && index < DailyYearCount && yearIdCache[index] != null;
        }

        void Enqueue(UdonSharpBehaviour requester, int kind, int a, int b, string recent) {
            if (queueCount == queueKind.Length) {
                int size = queueCount * 2 + 4;
                UdonSharpBehaviour[] requesters = new UdonSharpBehaviour[size];
                int[] kinds = new int[size];
                int[] aValues = new int[size];
                int[] bValues = new int[size];
                string[] recents = new string[size];
                Array.Copy(queueRequester, requesters, queueCount);
                Array.Copy(queueKind, kinds, queueCount);
                Array.Copy(queueA, aValues, queueCount);
                Array.Copy(queueB, bValues, queueCount);
                Array.Copy(queueRecent, recents, queueCount);
                queueRequester = requesters;
                queueKind = kinds;
                queueA = aValues;
                queueB = bValues;
                queueRecent = recents;
            }
            queueRequester[queueCount] = requester;
            queueKind[queueCount] = kind;
            queueA[queueCount] = a;
            queueB[queueCount] = b;
            queueRecent[queueCount] = recent == null ? "" : recent;
            queueCount++;
            Process();
        }

        // Works through the queue until it's empty or the head needs a download (which, when it arrives, calls this
        // again).
        void Process() {
            if (processing) return;
            processing = true;
            while (queueCount > 0 && loading == LoadingNone) {
                if (!TryAnswerHead()) break;
            }
            processing = false;
        }

        // Answers the head request if it can, or starts the download it needs. Whether it was answered (and dropped).
        bool TryAnswerHead() {
            int kind = queueKind[0];
            int a = queueA[0];
            int b = queueB[0];
            string recent = queueRecent[0];
            if (!manifestLoaded) {
                return StartDownload(LoadingManifest, 0, manifestUrl);
            }
            if (kind == KindRated) {
                int band = ChessPuzzleData._BandFor(a, bandLow, bandHigh);
                if (band < 0) return Fail(FailNoPuzzle, "");
                string exclude = recent + " " + served;
                int entry = CachedForBand(band, exclude);
                if (entry < 0) {
                    int slot = ChessPuzzleData._RandomSlot(band, bandRanges, rangeStart, rangeEnd);
                    if (slot < 0 || slot >= slotUrls.Length) return Fail(FailNoPuzzle, "");
                    entry = CachedEntry(slot);
                    if (entry < 0) {
                        return StartDownload(LoadingSlot, slot, slotUrls[slot]);
                    }
                }
                cachedUse[entry] = ++useCounter;
                return AnswerRated(entry, exclude);
            }
            int yearIndex = a - FirstDailyYear;
            if (a < dailyFirst || a > dailyLast || yearIndex < 0 || yearIndex >= DailyYearCount
                || yearIndex >= dailyUrls.Length) {
                return Fail(FailNoDay, "");
            }
            if (kind == KindDaily && b < 0) return Fail(FailNoDay, "");
            if (yearIdCache[yearIndex] == null) {
                return StartDownload(LoadingYear, a, dailyUrls[yearIndex]);
            }
            answerYear = a;
            yearIds = yearIdCache[yearIndex];
            if (kind == KindDailyYear) return Answer(EventYearReady);
            if (yearIds[b].Length == 0) return Fail(FailNoPuzzle, "");
            int[] solution;
            int color;
            if (!ChessPuzzleData._ConvertMoves(yearFens[yearIndex][b], yearMoves[yearIndex][b], out solution,
                    out color)) {
                Debug.LogWarning("[ChessPuzzleSource] The daily puzzle " + yearIds[b] + " doesn't replay; skipped.");
                return Fail(FailNoPuzzle, "");
            }
            int month, day;
            ChessPuzzleData._DateOfDayIndex(a, b, out month, out day);
            SetPuzzle(yearIds[b], yearFens[yearIndex][b], yearMoves[yearIndex][b], yearRatings[yearIndex][b],
                yearThemes[yearIndex][b], ChessPuzzleData._DateText(a, month, day), solution, color);
            return Answer(EventReady);
        }

        // A random puzzle of cache entry that isn't excluded and replays, as the answer; a puzzle that doesn't replay
        // is left out and another tried.
        bool AnswerRated(int entry, string exclude) {
            string[] ids = slotIds[entry];
            while (true) {
                int pick = ChessPuzzleData._RandomFresh(ids, exclude);
                if (pick < 0) return Fail(FailNoPuzzle, "");
                int[] solution;
                int color;
                if (ChessPuzzleData._ConvertMoves(slotFens[entry][pick], slotMoves[entry][pick], out solution,
                        out color)) {
                    SetPuzzle(ids[pick], slotFens[entry][pick], slotMoves[entry][pick], slotRatings[entry][pick],
                        slotThemes[entry][pick], "", solution, color);
                    AddServed(ids[pick]);
                    return Answer(EventReady);
                }
                Debug.LogWarning("[ChessPuzzleSource] Puzzle " + ids[pick] + " doesn't replay; skipped.");
                exclude += " " + ids[pick];
            }
        }

        void SetPuzzle(string id, string fen, string moves, int rating, string themes, string date, int[] solution,
            int color) {
            puzzleId = id;
            puzzleFen = fen;
            puzzleMoves = moves;
            puzzleRating = rating;
            puzzleThemes = themes;
            puzzleDate = date;
            puzzleSolution = solution;
            puzzleColor = color;
        }

        void AddServed(string id) {
            served = served.Length == 0 ? id : served + " " + id;
            string[] words = ChessPuzzleData._Words(served);
            if (words.Length <= ServedMemory) return;
            served = "";
            for (int i = words.Length - ServedMemory; i < words.Length; i++) {
                served = served.Length == 0 ? words[i] : served + " " + words[i];
            }
        }

        // Drops the head request and tells its requester eventName. Always true.
        bool Answer(string eventName) {
            UdonSharpBehaviour requester = queueRequester[0];
            answerKind = queueKind[0];
            failReason = 0;
            failError = "";
            Dequeue();
            if (Utilities.IsValid(requester)) requester.SendCustomEvent(eventName);
            return true;
        }

        // Drops the head request and tells its requester it failed for reason. Always true.
        bool Fail(int reason, string error) {
            UdonSharpBehaviour requester = queueRequester[0];
            answerKind = queueKind[0];
            failReason = reason;
            failError = error;
            Dequeue();
            if (Utilities.IsValid(requester)) requester.SendCustomEvent(EventFailed);
            return true;
        }

        void Dequeue() {
            queueCount--;
            Array.Copy(queueRequester, 1, queueRequester, 0, queueCount);
            Array.Copy(queueKind, 1, queueKind, 0, queueCount);
            Array.Copy(queueA, 1, queueA, 0, queueCount);
            Array.Copy(queueB, 1, queueB, 0, queueCount);
            Array.Copy(queueRecent, 1, queueRecent, 0, queueCount);
            queueRequester[queueCount] = null;
            queueRecent[queueCount] = "";
        }

        // ---- Caches ----

        // The cache entry holding slot, -1 if none.
        int CachedEntry(int slot) {
            for (int i = 0; i < CachedSlots; i++) {
                if (cachedSlot[i] == slot) return i;
            }
            return -1;
        }

        // The most recently used cache entry holding a slot of band with a puzzle not in exclude, -1 if none.
        int CachedForBand(int band, string exclude) {
            int best = -1;
            for (int i = 0; i < CachedSlots; i++) {
                if (cachedSlot[i] < 0 || !InBand(cachedSlot[i], band)) continue;
                if (ChessPuzzleData._FreshCount(slotIds[i], exclude) == 0) continue;
                if (best < 0 || cachedUse[i] > cachedUse[best]) best = i;
            }
            return best;
        }

        bool InBand(int slot, int band) {
            for (int r = bandRanges[band]; r < bandRanges[band + 1]; r++) {
                if (slot >= rangeStart[r] && slot <= rangeEnd[r]) return true;
            }
            return false;
        }

        // ---- Downloads ----

        // Starts downloading url for the head request (what and number say which file), or fails the head request
        // when it has no URL. Whether the head request was answered (failed).
        bool StartDownload(int what, int number, VRCUrl url) {
            loading = what;
            loadingNumber = number;
            if (url == null || url.Get().Length == 0) {
                // The editor fills every URL; an empty one means the build check never ran on this scene.
                Debug.LogError("[ChessPuzzleSource] " + gameObject.name + ": no URL for " + LoadingName()
                    + "; press Fill URLs on it in the Inspector.");
                loading = LoadingNone;
                return Fail(FailDownload, "no URL");
            }
            downloadCount++;
            VRCStringDownloader.LoadUrl(url, (IUdonEventReceiver)this);
            return false;
        }

        public override void OnStringLoadSuccess(IVRCStringDownload result) {
            if (loading == LoadingNone) return;
            string text = result.Result;
            int skipped;
            if (loading == LoadingManifest) {
                if (!ChessPuzzleData._ParseManifest(text, out bandLow, out bandHigh, out bandRanges, out rangeStart,
                        out rangeEnd, out dailyFirst, out dailyLast, out built, out skipped)) {
                    DownloadFailed("not a manifest");
                    return;
                }
                manifestLoaded = true;
            } else if (loading == LoadingSlot) {
                string[] ids, fens, moves, themes;
                int[] ratings;
                if (ChessPuzzleData._ParseData(text, out ids, out fens, out moves, out ratings, out themes,
                        out skipped) < 0) {
                    DownloadFailed("not a data file");
                    return;
                }
                int entry = 0;
                for (int i = 1; i < CachedSlots; i++) {
                    if (cachedSlot[entry] >= 0 && (cachedSlot[i] < 0 || cachedUse[i] < cachedUse[entry])) entry = i;
                }
                cachedSlot[entry] = loadingNumber;
                cachedUse[entry] = ++useCounter;
                slotIds[entry] = ids;
                slotFens[entry] = fens;
                slotMoves[entry] = moves;
                slotRatings[entry] = ratings;
                slotThemes[entry] = themes;
            } else {
                string[] ids, fens, moves, themes;
                int[] ratings;
                if (ChessPuzzleData._ParseDaily(text, loadingNumber, out ids, out fens, out moves, out ratings,
                        out themes, out skipped) < 0) {
                    DownloadFailed("not a daily file");
                    return;
                }
                int index = loadingNumber - FirstDailyYear;
                yearIdCache[index] = ids;
                yearFens[index] = fens;
                yearMoves[index] = moves;
                yearRatings[index] = ratings;
                yearThemes[index] = themes;
            }
            if (skipped > 0) {
                Debug.LogWarning("[ChessPuzzleSource] " + LoadingName() + ": " + skipped + " malformed line(s) skipped.");
            }
            loading = LoadingNone;
            Process();
        }

        public override void OnStringLoadError(IVRCStringDownload result) {
            if (loading == LoadingNone) return;
            DownloadFailed(result.ErrorCode + " " + result.Error);
        }

        // The download under way failed: the request waiting for it fails (the next request tries again).
        void DownloadFailed(string error) {
            Debug.LogWarning("[ChessPuzzleSource] Downloading " + LoadingName() + " failed: " + error);
            loading = LoadingNone;
            if (queueCount > 0) {
                processing = true;
                Fail(FailDownload, error);
                processing = false;
            }
            Process();
        }

        string LoadingName() {
            if (loading == LoadingManifest) return "the manifest";
            if (loading == LoadingSlot) return "slot " + loadingNumber;
            return "the daily puzzles of " + loadingNumber;
        }
    }
}
