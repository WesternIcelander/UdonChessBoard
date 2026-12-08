using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using SiggiChessBoard;
using UnityEngine;
using static ChessBuilderUtil;

// Adds PuzzleTest (PLAN.md step 16.2) to the open scene with the real files copied into Assets/Tests/Puzzles/, and the
// scene's Chess Puzzles for its source checks (16.4), placed first if there's none. An
// existing PuzzleTest is replaced. Menu: Tools > Chess Board > Create Puzzle Test. Plain editor C#, not Udon.
public static class PuzzleTestBuilder {
    const string TestScriptPath = "Assets/Tests/Puzzles/PuzzleTest.cs";
    const string TestProgramPath = "Assets/Tests/Puzzles/PuzzleTest.asset";
    const string SlotPath = "Assets/Tests/Puzzles/slot-04200.txt";
    const string DailyPath = "Assets/Tests/Puzzles/daily-2024.txt";
    const string PuzzlesPrefabPath = "Packages/io.siggi.chessboard/Prefabs/Chess Puzzles.prefab";

    [MenuItem("Tools/Chess Board/Create Puzzle Test")]
    static void Create() {
        if (!EnsureProgramAssets("Create Puzzle Test", TestScriptPath, TestProgramPath)) return;
        PuzzleTest[] olds = Object.FindObjectsOfType<PuzzleTest>(true);
        GameObject root = new GameObject("PuzzleTest");
        Undo.RegisterCreatedObjectUndo(root, "Create Puzzle Test");
        PuzzleTest test = UdonSharpUndo.AddComponent<PuzzleTest>(root);
        test.slotFile = AssetDatabase.LoadAssetAtPath<TextAsset>(SlotPath);
        test.dailyFile = AssetDatabase.LoadAssetAtPath<TextAsset>(DailyPath);
        // The source checks (16.4) use the scene's Chess Puzzles, placed from the prefab when there's none.
        ChessPuzzleSource[] sources = Object.FindObjectsOfType<ChessPuzzleSource>(true);
        bool placedSource = false;
        if (sources.Length == 0) {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PuzzlesPrefabPath);
            if (prefab != null) {
                GameObject placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.scene);
                Undo.RegisterCreatedObjectUndo(placed, "Create Puzzle Test");
                sources = new[] { placed.GetComponent<ChessPuzzleSource>() };
                placedSource = true;
            }
        }
        test.source = sources.Length > 0 ? sources[0] : null;
        UdonSharpEditorUtility.CopyProxyToUdon(test);

        for (int i = 0; i < olds.Length; i++) {
            if (i == 0) {
                root.transform.SetParent(olds[i].transform.parent, false);
                root.transform.SetSiblingIndex(olds[i].transform.GetSiblingIndex());
            }
            Undo.DestroyObjectImmediate(olds[i].gameObject);
        }
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("[PuzzleTestBuilder] " + (olds.Length > 0 ? "Replaced" : "Created") + " PuzzleTest"
            + (test.slotFile != null ? "" : ", with no slot file (" + SlotPath + " missing)")
            + (test.dailyFile != null ? "" : ", with no daily file (" + DailyPath + " missing)")
            + (test.source == null ? ", with no Chess Puzzles (" + PuzzlesPrefabPath + " missing)"
                : placedSource ? ", and placed a Chess Puzzles" : "") + ". Save the scene.");
    }
}
