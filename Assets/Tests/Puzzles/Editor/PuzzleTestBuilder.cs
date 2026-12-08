using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using SiggiChessBoard;
using UnityEngine;
using static ChessBuilderUtil;

// Adds PuzzleTest (PLAN.md step 16.2) to the open scene with the real files copied into Assets/Tests/Puzzles/, and the
// scene's Chess Puzzles (the arbiter's, 16.4a) for its source checks (16.4). An existing PuzzleTest is replaced.
// Menu: Tools > Chess Board > Create Puzzle Test. Plain editor C#, not Udon.
public static class PuzzleTestBuilder {
    const string TestScriptPath = "Assets/Tests/Puzzles/PuzzleTest.cs";
    const string TestProgramPath = "Assets/Tests/Puzzles/PuzzleTest.asset";
    const string SlotPath = "Assets/Tests/Puzzles/slot-04200.txt";
    const string DailyPath = "Assets/Tests/Puzzles/daily-2024.txt";

    [MenuItem("Tools/Chess Board/Create Puzzle Test")]
    static void Create() {
        if (!EnsureProgramAssets("Create Puzzle Test", TestScriptPath, TestProgramPath)) return;
        PuzzleTest[] olds = Object.FindObjectsOfType<PuzzleTest>(true);
        GameObject root = new GameObject("PuzzleTest");
        Undo.RegisterCreatedObjectUndo(root, "Create Puzzle Test");
        PuzzleTest test = UdonSharpUndo.AddComponent<PuzzleTest>(root);
        test.slotFile = AssetDatabase.LoadAssetAtPath<TextAsset>(SlotPath);
        test.dailyFile = AssetDatabase.LoadAssetAtPath<TextAsset>(DailyPath);
        // The source checks (16.4) use the scene's Chess Puzzles: the arbiter's own (16.4a).
        ChessPuzzleSource[] sources = Object.FindObjectsOfType<ChessPuzzleSource>(true);
        test.source = sources.Length > 0 ? sources[0] : null;
        UdonSharpEditorUtility.CopyProxyToUdon(test);

        for (int i = 0; i < olds.Length; i++) {
            if (i == 0) {
                root.transform.SetParent(olds[i].transform.parent, false);
                root.transform.SetSiblingIndex(olds[i].transform.GetSiblingIndex());
            }
            Undo.DestroyObjectImmediate(olds[i].gameObject);
        }
        CreateNetTest(root);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("[PuzzleTestBuilder] " + (olds.Length > 0 ? "Replaced" : "Created") + " PuzzleTest"
            + (test.slotFile != null ? "" : ", with no slot file (" + SlotPath + " missing)")
            + (test.dailyFile != null ? "" : ", with no daily file (" + DailyPath + " missing)")
            + (test.source == null ? ", with no Chess Puzzles (the Chess Arbiter holds one)" : "") + ". Save the scene.");
    }

    // PuzzleNetTest (16.7) beside PuzzleTest, on the debug view of the board of the table named NetTable (or the
    // last debug view found). An existing one is replaced.
    const string NetScriptPath = "Assets/Tests/Puzzles/PuzzleNetTest.cs";
    const string NetProgramPath = "Assets/Tests/Puzzles/PuzzleNetTest.asset";
    const string NetTable = "Chess Table 2";

    static void CreateNetTest(GameObject beside) {
        if (!EnsureProgramAssets("Create Puzzle Test", NetScriptPath, NetProgramPath)) return;
        ChessDebugView view = null;
        ChessDebugView[] views = Object.FindObjectsOfType<ChessDebugView>(true);
        for (int i = 0; i < views.Length; i++) {
            if (views[i].board == null) continue;
            Transform table = views[i].board.transform.parent;
            if (view == null || (table != null && table.name == NetTable)) view = views[i];
        }
        PuzzleNetTest[] olds = Object.FindObjectsOfType<PuzzleNetTest>(true);
        for (int i = 0; i < olds.Length; i++) Undo.DestroyObjectImmediate(olds[i].gameObject);
        if (view == null) {
            Debug.LogWarning("[PuzzleTestBuilder] no debug view in the scene: PuzzleNetTest not placed (Create Debug "
                + "View first)");
            return;
        }
        GameObject root = new GameObject("PuzzleNetTest");
        Undo.RegisterCreatedObjectUndo(root, "Create Puzzle Test");
        root.transform.SetParent(beside.transform.parent, false);
        root.transform.SetSiblingIndex(beside.transform.GetSiblingIndex() + 1);
        PuzzleNetTest test = UdonSharpUndo.AddComponent<PuzzleNetTest>(root);
        test.view = view;
        test.board = view.board;
        UdonSharpEditorUtility.CopyProxyToUdon(test);
        Debug.Log("[PuzzleTestBuilder] PuzzleNetTest on " + view.board.transform.parent.name + "'s board");
    }
}
