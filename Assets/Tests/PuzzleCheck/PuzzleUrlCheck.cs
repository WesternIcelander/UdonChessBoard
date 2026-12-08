using UdonSharp;
using UnityEngine;
using VRC.SDK3.StringLoading;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

// Throwaway (PLAN.md 16.1): holds the puzzle site's URLs as the Chess Puzzles prefab will (the manifest's and one per
// data slot), downloads the manifest and a few slots one after another, and logs their sizes, line counts and times.
// Logs "[PuzzleUrlCheck] done" at the end. Deleted once 16.1's numbers are recorded.
public class PuzzleUrlCheck : UdonSharpBehaviour {
    public VRCUrl manifestUrl;
    public VRCUrl[] slotUrls = new VRCUrl[0];
    public int[] slotsToFetch = { 0, 4200, 7799 };

    int step = -1;
    float requestedAt;
    float firstRequestAt;

    void Start() {
        Debug.Log("[PuzzleUrlCheck] Start at " + Time.realtimeSinceStartup.ToString("F2") + " s: " + slotUrls.Length
            + " slot URLs, last " + (slotUrls.Length > 0 && slotUrls[slotUrls.Length - 1] != null
                ? slotUrls[slotUrls.Length - 1].Get() : "(none)"));
        firstRequestAt = Time.realtimeSinceStartup;
        Next();
    }

    void Next() {
        step++;
        VRCUrl url = null;
        if (step == 0) {
            url = manifestUrl;
        } else if (step - 1 < slotsToFetch.Length) {
            int slot = slotsToFetch[step - 1];
            if (slot < slotUrls.Length) url = slotUrls[slot];
        }
        if (url == null) {
            Debug.Log("[PuzzleUrlCheck] done: " + step + " requests in "
                + (Time.realtimeSinceStartup - firstRequestAt).ToString("F2") + " s");
            return;
        }
        requestedAt = Time.realtimeSinceStartup;
        VRCStringDownloader.LoadUrl(url, (IUdonEventReceiver)this);
    }

    public override void OnStringLoadSuccess(IVRCStringDownload result) {
        string text = result.Result;
        string[] lines = text.Split('\n');
        int count = lines.Length;
        if (count > 0 && lines[count - 1].Length == 0) count--;
        Debug.Log("[PuzzleUrlCheck] " + result.Url.Get() + ": " + text.Length + " chars, " + count + " lines, "
            + (Time.realtimeSinceStartup - requestedAt).ToString("F2") + " s after asking; first line "
            + (count > 0 ? lines[0].Trim() : "") + (count > 1 ? "; second line " + lines[1].Trim() : ""));
        Next();
    }

    public override void OnStringLoadError(IVRCStringDownload result) {
        Debug.LogError("[PuzzleUrlCheck] " + result.Url.Get() + ": failed (" + result.ErrorCode + ") " + result.Error
            + " after " + (Time.realtimeSinceStartup - requestedAt).ToString("F2") + " s");
        Next();
    }
}

