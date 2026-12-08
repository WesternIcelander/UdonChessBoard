using System.Collections.Generic;
using SiggiChessBoard;
using SiggiUSTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using VRC.SDKBase.Editor.BuildPipeline;

// Step 6.3's check of the build check (ChessArbiterBuildCheck), without building: run it from Tools > Chess Board >
// Test Build Check with the test scene open (it needs at least one ChessArbiter). It empties the arbiters' Simple Auth
// fields (6.3), and empties their Piece Sets or adds an empty entry to them (12.3, 13.6), for a moment, in memory only,
// and puts them back. It runs the check without its error log, selection and dialog, which would otherwise claim that
// the scene's fields are empty.
// 16.4: the Chess Puzzles' check (ChessPuzzleSourceBuildCheck) on a Chess Puzzles of its own, in a scene closed unsaved.
// Logs "[BuildCheckTest] PASS: <check>" or "[BuildCheckTest] FAIL: <check>: <details>" per check, then a summary line.
public static class ChessArbiterBuildCheckTest {
    static int passed;
    static int failed;
    const string PuzzlesPrefabPath = "Packages/io.siggi.chessboard/Prefabs/Chess Puzzles.prefab";

    // The fields emptied, in turn.
    static readonly string[] FieldNames = { "Simple Auth", "Piece Sets (empty list)", "Piece Sets (an empty entry)" };

    [MenuItem("Tools/Chess Board/Test Build Check")]
    public static void Run() {
        passed = 0;
        failed = 0;
        List<ChessArbiter> arbiters = ChessArbiterBuildCheck.FindAll();
        Check(arbiters.Count > 0, "an arbiter in the open scenes", "none found");
        if (arbiters.Count == 0) {
            Summary();
            return;
        }
        SimpleAuth[] savedAuth = new SimpleAuth[arbiters.Count];
        ChessPieceSet[][] savedSets = new ChessPieceSet[arbiters.Count][];
        bool[] savedBlocking = new bool[arbiters.Count];
        for (int i = 0; i < arbiters.Count; i++) {
            savedAuth[i] = arbiters[i].simpleAuth;
            savedSets[i] = arbiters[i].pieceSets;
            string setProblem = ChessArbiterBuildCheck.PieceSetProblem(arbiters[i]);
            savedBlocking[i] = savedAuth[i] == null || setProblem.Length > 0;
            Check(savedAuth[i] != null, "Simple Auth set on " + arbiters[i].name, "it's empty in the scene; the "
                + "checks below treat it as empty");
            Check(setProblem.Length == 0, "Piece Sets set on " + arbiters[i].name, setProblem + " in the scene; the "
                + "checks below treat it so");
        }
        SimpleAuth anyAuth = null;
        ChessPieceSet anySet = null;
        for (int i = 0; i < arbiters.Count; i++) {
            if (anyAuth == null) anyAuth = savedAuth[i];
            for (int j = 0; savedSets[i] != null && j < savedSets[i].Length && anySet == null; j++) {
                anySet = savedSets[i][j];
            }
        }

        bool checkRan = false;
        bool worldAllowed = true;
        bool avatarAllowed = false;
        bool emptyWorldAllowed = true;
        bool entryWorldAllowed = true;
        try {
            // With every field set, nothing blocks and the check lets the build through.
            if (anyAuth != null && anySet != null) {
                for (int i = 0; i < arbiters.Count; i++) {
                    if (arbiters[i].simpleAuth == null) arbiters[i].simpleAuth = anyAuth;
                    if (ChessArbiterBuildCheck.PieceSetProblem(arbiters[i]).Length > 0) {
                        arbiters[i].pieceSets = new[] { anySet };
                    }
                }
                CheckBlocking(VRCSDKRequestedBuildType.Scene, arbiters, new bool[arbiters.Count],
                    "all set: a world build isn't blocked");
                Check(ChessArbiterBuildCheck.Run(VRCSDKRequestedBuildType.Scene, false), "all set: the check allows it",
                    "");
            }

            // Each field emptied on its own blocks a world build, naming only that arbiter; an avatar build isn't
            // blocked.
            for (int field = 0; field < FieldNames.Length; field++) {
                for (int i = 0; i < arbiters.Count; i++) {
                    Restore(arbiters, savedAuth, savedSets);
                    Empty(arbiters[i], field);
                    bool[] expected = new bool[arbiters.Count];
                    for (int j = 0; j < arbiters.Count; j++) expected[j] = j == i || savedBlocking[j];
                    CheckBlocking(VRCSDKRequestedBuildType.Scene, arbiters, expected,
                        arbiters[i].name + " " + FieldNames[field] + ": a world build is blocked by it");
                    CheckBlocking(VRCSDKRequestedBuildType.Avatar, arbiters, new bool[arbiters.Count],
                        arbiters[i].name + " " + FieldNames[field] + ": an avatar build isn't blocked");
                }
            }

            // Every field emptied: all of them are named.
            bool[] allEmpty = new bool[arbiters.Count];
            for (int i = 0; i < arbiters.Count; i++) {
                Empty(arbiters[i], 0);
                Empty(arbiters[i], 1);
                allEmpty[i] = true;
            }
            CheckBlocking(VRCSDKRequestedBuildType.Scene, arbiters, allEmpty, "all emptied: every arbiter blocks");

            // The check cancels a world build with the first one's field emptied, and allows an avatar build.
            Restore(arbiters, savedAuth, savedSets);
            Empty(arbiters[0], 0);
            worldAllowed = ChessArbiterBuildCheck.Run(VRCSDKRequestedBuildType.Scene, false);
            avatarAllowed = ChessArbiterBuildCheck.Run(VRCSDKRequestedBuildType.Avatar, false);
            Restore(arbiters, savedAuth, savedSets);
            Empty(arbiters[0], 1);
            emptyWorldAllowed = ChessArbiterBuildCheck.Run(VRCSDKRequestedBuildType.Scene, false);
            Restore(arbiters, savedAuth, savedSets);
            Empty(arbiters[0], 2);
            entryWorldAllowed = ChessArbiterBuildCheck.Run(VRCSDKRequestedBuildType.Scene, false);
            checkRan = true;
        } finally {
            Restore(arbiters, savedAuth, savedSets);
        }
        Check(checkRan && !worldAllowed, "Simple Auth emptied: the check cancels a world build", "it allowed it");
        Check(checkRan && avatarAllowed, "Simple Auth emptied: the check allows an avatar build", "it cancelled it");
        Check(checkRan && !emptyWorldAllowed, "Piece Sets emptied: the check cancels a world build", "it allowed it");
        Check(checkRan && !entryWorldAllowed, "an empty Piece Sets entry: the check cancels a world build",
            "it allowed it");
        bool restored = true;
        for (int i = 0; i < arbiters.Count; i++) {
            if (arbiters[i].simpleAuth != savedAuth[i] || arbiters[i].pieceSets != savedSets[i]) restored = false;
        }
        Check(restored, "fields restored", "");
        CheckPuzzles();
        Summary();
    }

    // ---- 16.4: the Chess Puzzles' URLs ----

    // In a new scene of its own (closed unsaved), a placed Chess Puzzles: the build check leaves it alone at the
    // default base; refills it after its base changes to another host (every URL then under it, the base given its
    // final "/", a warning for the untrusted host), when some URLs are missing, and back at the default; refuses a base
    // that isn't an http(s) URL, for a world build only.
    static void CheckPuzzles() {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PuzzlesPrefabPath);
        Check(prefab != null, "puzzles: the Chess Puzzles prefab at " + PuzzlesPrefabPath, "missing");
        if (prefab == null) return;
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try {
            ChessPuzzleSource source = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene))
                .GetComponent<ChessPuzzleSource>();
            source.gameObject.name = "Build Check Puzzles";
            string path = ChessSceneWiring.PathOf(source.transform);
            List<string> refilled = new List<string>();
            List<string> untrusted = new List<string>();
            List<string> refused = new List<string>();
            bool allowed = RunPuzzles(VRCSDKRequestedBuildType.Scene, refilled, untrusted, refused);
            Check(allowed && !refilled.Contains(path) && !untrusted.Contains(path) && !refused.Contains(path),
                "puzzles: the default base passes untouched", Lists(allowed, refilled, untrusted, refused, path));

            source.baseUrl = "  https://example.com/chess ";
            allowed = RunPuzzles(VRCSDKRequestedBuildType.Scene, refilled, untrusted, refused);
            Check(allowed && refilled.Contains(path) && untrusted.Contains(path) && !refused.Contains(path),
                "puzzles: another host refilled and warned about, the build allowed",
                Lists(allowed, refilled, untrusted, refused, path));
            CheckUnder(source, "https://example.com/chess/", "puzzles: another host");

            source.slotUrls = new VRC.SDKBase.VRCUrl[10];
            source.dailyUrls = null;
            allowed = RunPuzzles(VRCSDKRequestedBuildType.Scene, refilled, untrusted, refused);
            Check(allowed && refilled.Contains(path), "puzzles: missing URLs refilled",
                Lists(allowed, refilled, untrusted, refused, path));
            CheckUnder(source, "https://example.com/chess/", "puzzles: missing URLs");

            source.baseUrl = ChessPuzzleSource.DefaultBaseUrl;
            allowed = RunPuzzles(VRCSDKRequestedBuildType.Scene, refilled, untrusted, refused);
            Check(allowed && refilled.Contains(path) && !untrusted.Contains(path),
                "puzzles: back at the default base, refilled, no warning",
                Lists(allowed, refilled, untrusted, refused, path));
            CheckUnder(source, ChessPuzzleSource.DefaultBaseUrl, "puzzles: back at the default");
            allowed = RunPuzzles(VRCSDKRequestedBuildType.Scene, refilled, untrusted, refused);
            Check(allowed && !refilled.Contains(path), "puzzles: checked again, nothing refilled",
                Lists(allowed, refilled, untrusted, refused, path));

            string[] bads = { "westernicelander.github.io/ChessPuzzles/", "ftp://example.com/", "", "https://" };
            foreach (string bad in bads) {
                source.baseUrl = bad;
                allowed = RunPuzzles(VRCSDKRequestedBuildType.Scene, refilled, untrusted, refused);
                Check(!allowed && refused.Contains(path), "puzzles: base \"" + bad + "\" refused",
                    Lists(allowed, refilled, untrusted, refused, path));
                Check(RunPuzzles(VRCSDKRequestedBuildType.Avatar, refilled, untrusted, refused),
                    "puzzles: base \"" + bad + "\": an avatar build allowed", "cancelled");
            }
            source.baseUrl = ChessPuzzleSource.DefaultBaseUrl;
            CheckUnder(source, ChessPuzzleSource.DefaultBaseUrl, "puzzles: a refused base leaves the URLs as they were");
        } finally {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    static bool RunPuzzles(VRCSDKRequestedBuildType type, List<string> refilled, List<string> untrusted,
        List<string> refused) {
        refilled.Clear();
        untrusted.Clear();
        refused.Clear();
        return ChessPuzzleSourceBuildCheck.Run(type, false, refilled, untrusted, refused);
    }

    static string Lists(bool allowed, List<string> refilled, List<string> untrusted, List<string> refused,
        string path) {
        return (allowed ? "allowed" : "cancelled") + "; refilled " + refilled.Contains(path) + ", untrusted "
            + untrusted.Contains(path) + ", refused " + refused.Contains(path);
    }

    // Whether source's base is baseUrl and every URL is under it, at its path.
    static void CheckUnder(ChessPuzzleSource source, string baseUrl, string name) {
        bool lengths = source.slotUrls != null && source.slotUrls.Length == ChessPuzzleData.SlotLimit
            && source.dailyUrls != null && source.dailyUrls.Length == ChessPuzzleSource.DailyYearCount;
        Check(source.baseUrl == baseUrl && lengths && ChessPuzzleSourceEditor.UrlsMatch(source)
                && source.manifestUrl.Get() == baseUrl + "m.txt"
                && source.slotUrls[ChessPuzzleData.SlotLimit - 1].Get() == baseUrl + "d/39999.txt"
                && source.dailyUrls[0].Get() == baseUrl + "daily/2020.txt",
            name + ": every URL under " + baseUrl, "base \"" + source.baseUrl + "\", "
                + (lengths ? "URLs " + source.manifestUrl.Get() + ", " + source.slotUrls[0].Get() : "wrong lengths"));
    }

    // Empties one of the fields (FieldNames) on arbiter: Simple Auth, the whole Piece Sets list, or adds an empty
    // entry to a copy of the list.
    static void Empty(ChessArbiter arbiter, int field) {
        if (field == 0) {
            arbiter.simpleAuth = null;
        } else if (field == 1) {
            arbiter.pieceSets = new ChessPieceSet[0];
        } else {
            ChessPieceSet[] sets = arbiter.pieceSets ?? new ChessPieceSet[0];
            ChessPieceSet[] grown = new ChessPieceSet[sets.Length + 1];
            System.Array.Copy(sets, grown, sets.Length);
            arbiter.pieceSets = grown;
        }
    }

    static void Restore(List<ChessArbiter> arbiters, SimpleAuth[] auths, ChessPieceSet[][] sets) {
        for (int i = 0; i < arbiters.Count; i++) {
            arbiters[i].simpleAuth = auths[i];
            arbiters[i].pieceSets = sets[i];
        }
    }

    static void CheckBlocking(VRCSDKRequestedBuildType type, List<ChessArbiter> arbiters, bool[] expected,
            string name) {
        List<ChessArbiter> blocking = ChessArbiterBuildCheck.Blocking(type);
        string problems = "";
        for (int i = 0; i < arbiters.Count; i++) {
            if (blocking.Contains(arbiters[i]) != expected[i]) {
                problems += " " + arbiters[i].name + (expected[i] ? " not blocking;" : " blocking;");
            }
        }
        foreach (ChessArbiter arbiter in blocking) {
            if (!arbiters.Contains(arbiter)) problems += " unknown " + arbiter.name + " blocking;";
        }
        Check(problems.Length == 0, name, problems);
    }

    static void Check(bool ok, string name, string details) {
        if (ok) {
            passed++;
            Debug.Log("[BuildCheckTest] PASS: " + name);
        } else {
            failed++;
            Debug.Log("[BuildCheckTest] FAIL: " + name + ": " + details);
        }
    }

    static void Summary() {
        Debug.Log("[BuildCheckTest] done: " + passed + " passed, " + failed + " failed"
            + (failed == 0 ? " ALL PASS" : " SOME FAIL"));
    }
}
