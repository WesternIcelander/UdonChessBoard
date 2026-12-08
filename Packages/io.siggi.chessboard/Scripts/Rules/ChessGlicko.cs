using System;
using UdonSharp;

namespace SiggiChessBoard {
    // The puzzle rating (docs/puzzles.md, Rating; PLAN.md 16.3): Glicko-2 as Lichess's calculator in scalachess
    // (RatingCalculator: one rating period per game, the volatility found by the Illinois method to 1e-6), and its
    // puzzle update as Lichess's PuzzleFinisher does it: the puzzle as the opponent, the result capped, then blended
    // with the old values by a weight from the puzzle's themes. Computes in doubles; floats in and out.
    // Every method is internal (the rating is the puzzle UI's, through ChessPuzzleProfile, not part of the API).
    // Holds no state; everything comes in through parameters (see docs/architecture.md).
    // Abstract because it is never placed as a component, only used for its constants and static methods.
    public abstract class ChessGlicko : UdonSharpBehaviour {
        // The system constant (Lichess's Tau.default).
        public const float Tau = 0.75f;
        // The Glicko-2 scale: rating = Multiplier × μ + ScaleCenter, deviation = Multiplier × φ.
        public const double Multiplier = 173.7178;
        public const double ScaleCenter = 1500.0;
        // The volatility search stops when its interval is this small, or fails after IterationMax steps.
        public const double ConvergenceTolerance = 0.000001;
        public const int IterationMax = 1000;

        // The limits (Lichess's Glicko): the rating stays within MinRating..MaxRating, the deviation within
        // MinDeviation..MaxDeviation, the volatility at most MaxVolatility.
        public const float MinRating = 400f;
        public const float MaxRating = 4000f;
        public const float MinDeviation = 45f;
        public const float MaxDeviation = 500f;
        public const float MaxVolatility = 0.1f;
        // A new player's rating, deviation and volatility (the rating is chosen within MinStartRating..MaxStartRating).
        public const float StartRating = 1500f;
        public const float StartDeviation = 500f;
        public const float StartVolatility = 0.09f;
        public const float MinStartRating = 400f;
        public const float MaxStartRating = 3000f;
        // The puzzle's deviation as an opponent: the data has none, and the puller only publishes puzzles whose
        // deviation is at most 100 to 120.
        public const float PuzzleDeviation = 80f;
        // The blending weight is never below this.
        public const float MinWeight = 0.1f;

        // ---- Glicko-2 ----

        // One rating period of Glicko-2 (Glickman's steps 2 to 8) for a player with rating, deviation and volatility
        // against the opponents given (their ratings and deviations, and the player's score against each: 1 a win,
        // 0.5 a draw, 0 a loss), with the system constant tau. The new values are uncapped. False (and the old values)
        // with no opponents, arrays of different lengths, or when the volatility doesn't converge.
        public static bool _Update(float rating, float deviation, float volatility, float[] opponentRatings,
            float[] opponentDeviations, float[] scores, float tau, out float newRating, out float newDeviation,
            out float newVolatility) {
            newRating = rating;
            newDeviation = deviation;
            newVolatility = volatility;
            if (opponentRatings == null || opponentDeviations == null || scores == null) return false;
            int count = opponentRatings.Length;
            if (count == 0 || opponentDeviations.Length != count || scores.Length != count) return false;

            // Steps 2 to 4: the scale, the estimated variance v and the improvement delta.
            double mu = (rating - ScaleCenter) / Multiplier;
            double phi = deviation / Multiplier;
            double sigma = volatility;
            double v = 0;
            double outcome = 0;
            for (int i = 0; i < count; i++) {
                double opponentMu = (opponentRatings[i] - ScaleCenter) / Multiplier;
                double opponentG = G(opponentDeviations[i] / Multiplier);
                double expected = 1.0 / (1.0 + Math.Exp(-opponentG * (mu - opponentMu)));
                v += opponentG * opponentG * expected * (1.0 - expected);
                outcome += opponentG * (scores[i] - expected);
            }
            v = 1.0 / v;
            double delta = v * outcome;

            // Step 5: the new volatility (the Illinois method, as scalachess has it).
            double t = tau;
            double a = Math.Log(sigma * sigma);
            double phi2 = phi * phi;
            double xA = a;
            double xB;
            if (delta * delta > phi2 + v) {
                xB = Math.Log(delta * delta - phi2 - v);
            } else {
                double k = 1;
                xB = a - k * Math.Abs(t);
                while (F(xB, delta, phi2, v, a, t) < 0) {
                    k++;
                    xB = a - k * Math.Abs(t);
                }
            }
            double fA = F(xA, delta, phi2, v, a, t);
            double fB = F(xB, delta, phi2, v, a, t);
            int iterations = 0;
            while (Math.Abs(xB - xA) > ConvergenceTolerance && iterations < IterationMax) {
                iterations++;
                double c = xA + (xA - xB) * fA / (fB - fA);
                double fC = F(c, delta, phi2, v, a, t);
                if (fC * fB <= 0) {
                    xA = xB;
                    fA = fB;
                } else {
                    fA = fA / 2.0;
                }
                xB = c;
                fB = fC;
            }
            if (iterations == IterationMax) return false;
            double newSigma = Math.Exp(xA / 2.0);

            // Steps 6 to 8: one rating period's growth, then the new deviation and rating.
            double phiStar2 = phi2 + newSigma * newSigma;
            double newPhi = 1.0 / Math.Sqrt(1.0 / phiStar2 + 1.0 / v);
            double newMu = mu + newPhi * newPhi * outcome;
            newRating = (float)(newMu * Multiplier + ScaleCenter);
            newDeviation = (float)(newPhi * Multiplier);
            newVolatility = (float)newSigma;
            return true;
        }

        static double G(double phi) {
            return 1.0 / Math.Sqrt(1.0 + 3.0 * phi * phi / (Math.PI * Math.PI));
        }

        static double F(double x, double delta, double phi2, double v, double a, double tau) {
            double ex = Math.Exp(x);
            double d = phi2 + v + ex;
            return ex * (delta * delta - phi2 - v - ex) / (2.0 * d * d) - (x - a) / (tau * tau);
        }

        // ---- Puzzles ----

        // The weight the new values get against the old after a puzzle with these themes (space-separated), as
        // Lichess's PuzzleFinisher weighs its theme: a puzzle with an obvious theme (enPassant, attackingF2F7,
        // doubleCheck, castling, a mate: mate…, …Mate) 0.1 on a win and 0.4 on a loss; else one with a hinting theme
        // (any other than the non-hinting ones) 0.2 / 0.7; else (only non-hinting themes, or none) 0.7 / 0.8. Never
        // below MinWeight.
        public static float _PuzzleWeight(string themes, bool win) {
            bool obvious = false;
            bool hinting = false;
            if (themes != null) {
                string[] words = themes.Split(new char[] { ' ' });
                for (int i = 0; i < words.Length; i++) {
                    string theme = words[i];
                    if (theme.Length == 0) continue;
                    if (IsObvious(theme)) obvious = true;
                    else if (!IsNonHinting(theme)) hinting = true;
                }
            }
            float weight;
            if (obvious) weight = win ? 0.1f : 0.4f;
            else if (hinting) weight = win ? 0.2f : 0.7f;
            else weight = win ? 0.7f : 0.8f;
            return weight < MinWeight ? MinWeight : weight;
        }

        // Lichess's obvious themes, and its mates.
        static bool IsObvious(string theme) {
            return theme == "enPassant" || theme == "attackingF2F7" || theme == "doubleCheck" || theme == "castling"
                || theme.StartsWith("mate") || theme.EndsWith("Mate");
        }

        // Lichess's non-hinting themes (the phases, the endgame kinds and the games' players), and the length themes
        // every puzzle has.
        static bool IsNonHinting(string theme) {
            return theme == "opening" || theme == "middlegame" || theme == "endgame" || theme.EndsWith("Endgame")
                || theme.StartsWith("master") || theme == "superGM"
                || theme == "oneMove" || theme == "short" || theme == "long" || theme == "veryLong";
        }

        // The player's new rating, deviation and volatility after a rated puzzle (its rating and themes; win or
        // loss): one Glicko-2 game against the puzzle (its rating at least MinRating, deviation PuzzleDeviation),
        // the result capped (rating at least MinRating, deviation MinDeviation..MaxDeviation, volatility at most
        // MaxVolatility), then each value old + w × (new − old) with w = _PuzzleWeight, and the rating kept within
        // MinRating..MaxRating and the deviation within MinDeviation..MaxDeviation. False (and the old values) when
        // the calculation fails.
        public static bool _PuzzleResult(float rating, float deviation, float volatility, int puzzleRating,
            string themes, bool win, out float newRating, out float newDeviation, out float newVolatility) {
            newRating = rating;
            newDeviation = deviation;
            newVolatility = volatility;
            float opponent = puzzleRating < MinRating ? MinRating : puzzleRating;
            float r;
            float d;
            float s;
            if (!_Update(rating, deviation, volatility, new float[] { opponent }, new float[] { PuzzleDeviation },
                    new float[] { win ? 1f : 0f }, Tau, out r, out d, out s)) {
                return false;
            }
            r = Clamp(r, MinRating, float.MaxValue);
            d = Clamp(d, MinDeviation, MaxDeviation);
            s = s > MaxVolatility ? MaxVolatility : s;
            float w = _PuzzleWeight(themes, win);
            newRating = Clamp(rating + w * (r - rating), MinRating, MaxRating);
            newDeviation = Clamp(deviation + w * (d - deviation), MinDeviation, MaxDeviation);
            newVolatility = volatility + w * (s - volatility);
            return true;
        }

        static float Clamp(float value, float min, float max) {
            return value < min ? min : value > max ? max : value;
        }
    }
}
