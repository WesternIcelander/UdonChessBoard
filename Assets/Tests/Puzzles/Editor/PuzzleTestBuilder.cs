using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static ChessBuilderUtil;

// Adds PuzzleTest (PLAN.md step 16.2) to the open scene with the real files copied into Assets/Tests/Puzzles/. An
// existing PuzzleTest is replaced. Menu: Tools > Chess Board > Create Puzzle Test. Plain editor C#, not Udon.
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
            + (test.dailyFile != null ? "" : ", with no daily file (" + DailyPath + " missing)") + ". Save the scene.");
    }
}
