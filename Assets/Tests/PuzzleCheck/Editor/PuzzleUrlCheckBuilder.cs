using System.Diagnostics;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDKBase;
using static ChessBuilderUtil;
using Debug = UnityEngine.Debug;

// Throwaway (PLAN.md 16.1): adds a PuzzleUrlCheck with 40,000 slot URLs to the open scene, or removes it, timing
// each part. Deleted with PuzzleUrlCheck once 16.1's numbers are recorded.
public static class PuzzleUrlCheckBuilder {
    const string ScriptPath = "Assets/Tests/PuzzleCheck/PuzzleUrlCheck.cs";
    const string ProgramPath = "Assets/Tests/PuzzleCheck/PuzzleUrlCheck.asset";
    const string BaseUrl = "https://westernicelander.github.io/ChessPuzzles/";
    const int SlotCount = 40000;

    [MenuItem("Tools/Chess Board/Temp/Create Puzzle URL Check")]
    static void Create() {
        if (!EnsureProgramAssets("Temp/Create Puzzle URL Check", ScriptPath, ProgramPath)) return;
        Remove();
        Stopwatch watch = Stopwatch.StartNew();
        GameObject root = new GameObject("PuzzleUrlCheck");
        PuzzleUrlCheck check = UdonSharpUndo.AddComponent<PuzzleUrlCheck>(root);
        check.manifestUrl = new VRCUrl(BaseUrl + "m.txt");
        VRCUrl[] urls = new VRCUrl[SlotCount];
        for (int i = 0; i < SlotCount; i++) urls[i] = new VRCUrl(BaseUrl + "d/" + i.ToString("D5") + ".txt");
        check.slotUrls = urls;
        long filled = watch.ElapsedMilliseconds;
        UdonSharpEditorUtility.CopyProxyToUdon(check);
        long copied = watch.ElapsedMilliseconds;
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("[PuzzleUrlCheckBuilder] Created PuzzleUrlCheck with " + SlotCount + " slot URLs: filled in "
            + filled + " ms, copied to Udon in " + (copied - filled) + " ms. Save the scene.");
    }

    [MenuItem("Tools/Chess Board/Temp/Remove Puzzle URL Check")]
    static void Remove() {
        PuzzleUrlCheck[] olds = Object.FindObjectsOfType<PuzzleUrlCheck>(true);
        for (int i = 0; i < olds.Length; i++) {
            EditorSceneManager.MarkSceneDirty(olds[i].gameObject.scene);
            Object.DestroyImmediate(olds[i].gameObject);
        }
        if (olds.Length > 0) Debug.Log("[PuzzleUrlCheckBuilder] Removed " + olds.Length + " PuzzleUrlCheck.");
    }
}
