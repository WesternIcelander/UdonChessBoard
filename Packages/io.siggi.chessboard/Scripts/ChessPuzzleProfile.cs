using UdonSharp;
using UnityEngine;
using VRC.SDK3.Persistence;
using VRC.SDKBase;

namespace SiggiChessBoard {
    // A player's puzzle rating and puzzle settings (step 16.5, docs/puzzles.md, Rating), kept in their VRChat
    // PlayerData across worlds and visits under keys starting with KeyPrefix ("chess.puzzle."): the Glicko-2 rating,
    // deviation and volatility, whether the rating has been set, the rated puzzles played, the ids of the last
    // RecentLimit rated puzzles (space-separated), the last daily date played and the calendar's Next direction.
    // Static helpers, no state: every method takes the key prefix (tests use their own), readers the player whose
    // PlayerData they read (any player's can be read), writers write the local player's (the only one that can be
    // written). PlayerData only works once OnPlayerRestored has fired for the player: until then a read gives the
    // defaults and a write may be overwritten by the restored data, so callers wait for it (the Puzzle Controls grey
    // their buttons out until then). PlayerData keys can't be deleted, so Reset writes every key's default.
    // A stored value out of its range (another world writing the same key) is read as the nearest value in range.
    // Every method is internal (_): the keys are documented, the helpers aren't API.
    // Abstract because it is never placed as a component, only used for its constants and static methods.
    public abstract class ChessPuzzleProfile : UdonSharpBehaviour {
        // The start of every key, as docs/puzzles.md lists them.
        public const string KeyPrefix = "chess.puzzle.";
        // How many rated puzzles' ids are kept, so they aren't given again.
        public const int RecentLimit = 200;
        // The calendar's Next direction.
        public const int DirectionEarlier = -1;
        public const int DirectionLater = 1;
        // The volatility key holds the volatility times this (0.09 as 90000).
        public const double VolatilityScale = 1000000.0;

        public static string _RatingKey(string prefix) {
            return prefix + "rating";
        }

        public static string _DeviationKey(string prefix) {
            return prefix + "rd";
        }

        public static string _VolatilityKey(string prefix) {
            return prefix + "vol";
        }

        public static string _SetKey(string prefix) {
            return prefix + "set";
        }

        public static string _PlayedKey(string prefix) {
            return prefix + "played";
        }

        public static string _RecentKey(string prefix) {
            return prefix + "recent";
        }

        public static string _DailyKey(string prefix) {
            return prefix + "daily";
        }

        public static string _DirectionKey(string prefix) {
            return prefix + "dir";
        }

        // ---- Reading ----

        // The rating, ChessGlicko.StartRating until one is stored; within MinRating..MaxRating.
        public static float _Rating(VRCPlayerApi player, string prefix) {
            return ReadFloat(player, _RatingKey(prefix), ChessGlicko.StartRating, ChessGlicko.MinRating,
                ChessGlicko.MaxRating);
        }

        // The rating deviation, ChessGlicko.StartDeviation until one is stored; within MinDeviation..MaxDeviation.
        public static float _Deviation(VRCPlayerApi player, string prefix) {
            return ReadFloat(player, _DeviationKey(prefix), ChessGlicko.StartDeviation, ChessGlicko.MinDeviation,
                ChessGlicko.MaxDeviation);
        }

        // The volatility, ChessGlicko.StartVolatility until one is stored; above 0, at most MaxVolatility. Stored as a
        // double in millionths (VolatilityScale), since PlayerData skips a write that changes a value by less than
        // 0.000001 (found in ClientSim, 16.5), and one puzzle changes the volatility by about half that.
        public static float _Volatility(VRCPlayerApi player, string prefix) {
            double stored;
            if (!Utilities.IsValid(player) || !PlayerData.TryGetDouble(player, _VolatilityKey(prefix), out stored)) {
                return ChessGlicko.StartVolatility;
            }
            float value = (float)(stored / VolatilityScale);
            if (value > ChessGlicko.MaxVolatility) return ChessGlicko.MaxVolatility;
            return value > 0f ? value : ChessGlicko.StartVolatility; // 0, below or not a number otherwise
        }

        static void WriteVolatility(string prefix, float volatility) {
            PlayerData.SetDouble(_VolatilityKey(prefix), volatility * VolatilityScale);
        }

        // Whether the rating has been set (Start pressed once since the last reset).
        public static bool _IsSet(VRCPlayerApi player, string prefix) {
            bool value;
            if (!Utilities.IsValid(player) || !PlayerData.TryGetBool(player, _SetKey(prefix), out value)) return false;
            return value;
        }

        // The rated puzzles played, 0 until one is stored.
        public static int _Played(VRCPlayerApi player, string prefix) {
            int value;
            if (!Utilities.IsValid(player) || !PlayerData.TryGetInt(player, _PlayedKey(prefix), out value)) return 0;
            return value < 0 ? 0 : value;
        }

        // The ids of the last rated puzzles, space-separated, oldest first; "" for none.
        public static string _Recent(VRCPlayerApi player, string prefix) {
            return ReadString(player, _RecentKey(prefix));
        }

        // The last daily date played (yyyy-mm-dd), "" for none or for a stored text that isn't a date.
        public static string _LastDaily(VRCPlayerApi player, string prefix) {
            string value = ReadString(player, _DailyKey(prefix));
            int year;
            int month;
            int day;
            return ChessPuzzleData._ParseDate(value, out year, out month, out day) ? value : "";
        }

        // The calendar's Next direction: DirectionLater if stored, else DirectionEarlier.
        public static int _Direction(VRCPlayerApi player, string prefix) {
            int value;
            if (!Utilities.IsValid(player) || !PlayerData.TryGetInt(player, _DirectionKey(prefix), out value)) {
                return DirectionEarlier;
            }
            return value == DirectionLater ? DirectionLater : DirectionEarlier;
        }

        // ---- Writing (the local player's) ----

        // Sets the starting rating (Start): rating as chosen, ChessGlicko.StartDeviation and StartVolatility, and the
        // set flag. False (nothing written) for a rating outside MinStartRating..MaxStartRating.
        public static bool _SetStart(string prefix, float rating) {
            if (!(rating >= ChessGlicko.MinStartRating && rating <= ChessGlicko.MaxStartRating)) return false;
            PlayerData.SetFloat(_RatingKey(prefix), rating);
            PlayerData.SetFloat(_DeviationKey(prefix), ChessGlicko.StartDeviation);
            WriteVolatility(prefix, ChessGlicko.StartVolatility);
            PlayerData.SetBool(_SetKey(prefix), true);
            return true;
        }

        // Applies a rated puzzle's result (ChessGlicko._PuzzleResult with the puzzle's rating and themes): the new
        // rating, deviation and volatility, one more played, and the puzzle's id remembered (_Remember). False
        // (nothing written) before the rating is set or when the calculation fails. The new values come out.
        public static bool _ApplyResult(string prefix, string puzzleId, int puzzleRating, string themes, bool win,
            out float newRating, out float newDeviation, out float newVolatility) {
            VRCPlayerApi player = Networking.LocalPlayer;
            newRating = _Rating(player, prefix);
            newDeviation = _Deviation(player, prefix);
            newVolatility = _Volatility(player, prefix);
            if (!_IsSet(player, prefix)) return false;
            float r;
            float d;
            float s;
            if (!ChessGlicko._PuzzleResult(newRating, newDeviation, newVolatility, puzzleRating, themes, win, out r,
                    out d, out s)) {
                return false;
            }
            newRating = r;
            newDeviation = d;
            newVolatility = s;
            PlayerData.SetFloat(_RatingKey(prefix), r);
            PlayerData.SetFloat(_DeviationKey(prefix), d);
            WriteVolatility(prefix, s);
            PlayerData.SetInt(_PlayedKey(prefix), _Played(player, prefix) + 1);
            _Remember(prefix, puzzleId);
            return true;
        }

        // Adds a puzzle's id to the recent ids (_AddRecent), so it isn't given again.
        public static void _Remember(string prefix, string puzzleId) {
            string recent = _Recent(Networking.LocalPlayer, prefix);
            string added = _AddRecent(recent, puzzleId);
            if (added != recent) PlayerData.SetString(_RecentKey(prefix), added);
        }

        // Stores the last daily date played (yyyy-mm-dd). False (nothing written) for a text that isn't a date.
        public static bool _SetLastDaily(string prefix, string date) {
            int year;
            int month;
            int day;
            if (!ChessPuzzleData._ParseDate(date, out year, out month, out day)) return false;
            PlayerData.SetString(_DailyKey(prefix), date);
            return true;
        }

        // Stores the calendar's Next direction (any value but DirectionLater as DirectionEarlier).
        public static void _SetDirection(string prefix, int direction) {
            PlayerData.SetInt(_DirectionKey(prefix), direction == DirectionLater ? DirectionLater : DirectionEarlier);
        }

        // Clears every key (Reset): each written with its default, as keys can't be deleted, so every read gives
        // what it gives before anything is stored.
        public static void _Reset(string prefix) {
            PlayerData.SetFloat(_RatingKey(prefix), ChessGlicko.StartRating);
            PlayerData.SetFloat(_DeviationKey(prefix), ChessGlicko.StartDeviation);
            WriteVolatility(prefix, ChessGlicko.StartVolatility);
            PlayerData.SetBool(_SetKey(prefix), false);
            PlayerData.SetInt(_PlayedKey(prefix), 0);
            PlayerData.SetString(_RecentKey(prefix), "");
            PlayerData.SetString(_DailyKey(prefix), "");
            PlayerData.SetInt(_DirectionKey(prefix), DirectionEarlier);
        }

        // ---- Helpers ----

        // recent (space-separated ids, oldest first) with id added last: moved there if it's in it already, and the
        // oldest dropped beyond RecentLimit. recent unchanged for an empty id or one holding a space.
        public static string _AddRecent(string recent, string id) {
            if (id == null || id.Length == 0 || id.IndexOf(' ') >= 0) return recent;
            string[] words = ChessPuzzleData._Words(recent);
            int kept = 0;
            for (int i = 0; i < words.Length; i++) {
                if (words[i] != id) kept++;
            }
            int skip = kept + 1 > RecentLimit ? kept + 1 - RecentLimit : 0;
            System.Text.StringBuilder text = new System.Text.StringBuilder();
            for (int i = 0; i < words.Length; i++) {
                if (words[i] == id) continue;
                if (skip > 0) {
                    skip--;
                    continue;
                }
                text.Append(words[i]);
                text.Append(' ');
            }
            text.Append(id);
            return text.ToString();
        }

        // A float key's value, fallback when there's none or it isn't a number, else kept within min..max.
        static float ReadFloat(VRCPlayerApi player, string key, float fallback, float min, float max) {
            float value;
            if (!Utilities.IsValid(player) || !PlayerData.TryGetFloat(player, key, out value)) return fallback;
            if (value < min) return min;
            if (value > max) return max;
            return value >= min ? value : fallback; // not a number otherwise

        }

        // A string key's value, "" when there's none.
        static string ReadString(VRCPlayerApi player, string key) {
            string value;
            if (!Utilities.IsValid(player) || !PlayerData.TryGetString(player, key, out value) || value == null) {
                return "";
            }
            return value;
        }
    }
}
