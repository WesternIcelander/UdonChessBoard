using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDKBase;
using VRC.SDKBase.Editor.BuildPipeline;

namespace SiggiChessBoard {
    // The Chess Puzzles' URLs (PLAN.md 16.4, docs/puzzles.md, Downloading in VRChat): ChessPuzzleSource's VRCUrls can't
    // be built at run time, so they're built here from its baseUrl: the manifest's, one per data slot
    // (ChessPuzzleData.SlotLimit) and one per daily year (ChessPuzzleSource.FirstDailyYear to LastDailyYear). The
    // Inspector hides them (40,000 rows would make it crawl), shows how many there are and the first slot's, and
    // rebuilds them when baseUrl changes there or on Fill URLs. The build check (ChessPuzzleSourceBuildCheck) rebuilds
    // any that don't match before every build. Plain editor C#, not Udon.
    [CustomEditor(typeof(ChessPuzzleSource))]
    [CanEditMultipleObjects]
    public class ChessPuzzleSourceEditor : Editor {
        // VRChat's trusted string-loading hosts (creators.vrchat.com/worlds/udon/string-loading, 2026-06-17): a
        // leading "*." matches any subdomain.
        public static readonly string[] TrustedHosts = {
            "*.disbridge.com", "*.github.io", "gist.githubusercontent.com", "pastebin.com", "*.vrcdn.cloud",
        };

        // Whether each target's URLs matched its base when last checked (null until checked).
        bool[] matching;

        public override void OnInspectorGUI() {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            SerializedProperty baseProperty = serializedObject.FindProperty("baseUrl");
            // Delayed: the URLs are rebuilt once the field is left or Enter pressed, not on every key.
            EditorGUILayout.DelayedTextField(baseProperty, new GUIContent("Base URL", baseProperty.tooltip));
            bool changed = EditorGUI.EndChangeCheck();
            serializedObject.ApplyModifiedProperties();
            if (changed) {
                foreach (Object each in targets) Fill((ChessPuzzleSource)each, true);
                matching = null;
            }
            if (matching == null || matching.Length != targets.Length) {
                matching = new bool[targets.Length];
                for (int i = 0; i < targets.Length; i++) matching[i] = UrlsMatch((ChessPuzzleSource)targets[i]);
            }

            ChessPuzzleSource source = (ChessPuzzleSource)target;
            string normalized = NormalizeBase(source.baseUrl);
            if (!IsValidBase(normalized)) {
                EditorGUILayout.HelpBox("The base URL must start with https:// or http:// and name a host. Worlds "
                    + "can't be built until it does.", MessageType.Error);
            } else if (!IsTrustedHost(HostOf(normalized))) {
                EditorGUILayout.HelpBox("\"" + HostOf(normalized) + "\" isn't on VRChat's list of trusted hosts for "
                    + "string loading, so players need \"Allow Untrusted URLs\" turned on to get puzzles.",
                    MessageType.Warning);
            }
            int slots = source.slotUrls != null ? source.slotUrls.Length : 0;
            int years = source.dailyUrls != null ? source.dailyUrls.Length : 0;
            EditorGUILayout.LabelField("URLs", (source.manifestUrl != null ? 1 : 0) + slots + years + " (the manifest, "
                + slots + " data slots, " + years + " daily years)");
            EditorGUILayout.LabelField("First slot", slots > 0 && source.slotUrls[0] != null
                ? source.slotUrls[0].Get() : "(none)");
            bool allMatch = true;
            foreach (bool each in matching) allMatch &= each;
            if (!allMatch) {
                EditorGUILayout.HelpBox("The URLs don't match the base URL. Press Fill URLs (the build does it too).",
                    MessageType.Warning);
            }
            if (GUILayout.Button("Fill URLs")) {
                foreach (Object each in targets) Fill((ChessPuzzleSource)each, true);
                matching = null;
            }
        }

        // ---- The URLs ----

        // The base trimmed, with its final "/".
        public static string NormalizeBase(string baseUrl) {
            string trimmed = (baseUrl ?? "").Trim();
            if (trimmed.Length > 0 && !trimmed.EndsWith("/")) trimmed += "/";
            return trimmed;
        }

        // Whether base is an https:// or http:// URL with a host.
        public static bool IsValidBase(string baseUrl) {
            System.Uri uri;
            if (!System.Uri.TryCreate(baseUrl, System.UriKind.Absolute, out uri)) return false;
            return (uri.Scheme == "https" || uri.Scheme == "http") && uri.Host.Length > 0 && !baseUrl.Contains(" ");
        }

        // The host of base, "" if it has none.
        public static string HostOf(string baseUrl) {
            System.Uri uri;
            return System.Uri.TryCreate(baseUrl, System.UriKind.Absolute, out uri) ? uri.Host.ToLowerInvariant() : "";
        }

        // Whether host is one of TrustedHosts.
        public static bool IsTrustedHost(string host) {
            foreach (string trusted in TrustedHosts) {
                if (trusted.StartsWith("*.") ? host.EndsWith(trusted.Substring(1)) : host == trusted) return true;
            }
            return false;
        }

        public static string ManifestUrl(string baseUrl) {
            return baseUrl + "m.txt";
        }

        public static string SlotUrl(string baseUrl, int slot) {
            return baseUrl + "d/" + slot.ToString("D5") + ".txt";
        }

        public static string DailyUrl(string baseUrl, int year) {
            return baseUrl + "daily/" + year + ".txt";
        }

        // Whether source's base is already normalized and every URL is the base plus its path, the arrays at their
        // full lengths.
        public static bool UrlsMatch(ChessPuzzleSource source) {
            string baseUrl = source.baseUrl ?? "";
            if (NormalizeBase(baseUrl) != baseUrl) return false;
            if (source.manifestUrl == null || source.manifestUrl.Get() != ManifestUrl(baseUrl)) return false;
            if (source.slotUrls == null || source.slotUrls.Length != ChessPuzzleData.SlotLimit) return false;
            for (int i = 0; i < source.slotUrls.Length; i++) {
                if (source.slotUrls[i] == null || source.slotUrls[i].Get() != SlotUrl(baseUrl, i)) return false;
            }
            if (source.dailyUrls == null || source.dailyUrls.Length != ChessPuzzleSource.DailyYearCount) return false;
            for (int i = 0; i < source.dailyUrls.Length; i++) {
                VRCUrl url = source.dailyUrls[i];
                if (url == null || url.Get() != DailyUrl(baseUrl, ChessPuzzleSource.FirstDailyYear + i)) return false;
            }
            return true;
        }

        // Normalizes source's base and builds every URL from it, copies them to the Udon data and records them as
        // overrides on a prefab instance. With log, says so in the Console.
        public static void Fill(ChessPuzzleSource source, bool log) {
            string baseUrl = NormalizeBase(source.baseUrl);
            source.baseUrl = baseUrl;
            source.manifestUrl = new VRCUrl(ManifestUrl(baseUrl));
            VRCUrl[] slots = new VRCUrl[ChessPuzzleData.SlotLimit];
            for (int i = 0; i < slots.Length; i++) slots[i] = new VRCUrl(SlotUrl(baseUrl, i));
            source.slotUrls = slots;
            VRCUrl[] years = new VRCUrl[ChessPuzzleSource.DailyYearCount];
            for (int i = 0; i < years.Length; i++) years[i] = new VRCUrl(DailyUrl(baseUrl, ChessPuzzleSource.FirstDailyYear + i));
            source.dailyUrls = years;
            UdonSharpEditorUtility.CopyProxyToUdon(source);
            Object udon = UdonSharpEditorUtility.GetBackingUdonBehaviour(source);
            if (PrefabUtility.IsPartOfPrefabInstance(source)) {
                PrefabUtility.RecordPrefabInstancePropertyModifications(source);
                if (udon != null) PrefabUtility.RecordPrefabInstancePropertyModifications(udon);
            }
            EditorUtility.SetDirty(source);
            if (udon != null) EditorUtility.SetDirty(udon);
            if (source.gameObject.scene.IsValid()) {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(source.gameObject.scene);
            }
            if (log) {
                Debug.Log("[ChessPuzzleSource] " + ChessSceneWiring.PathOf(source.transform) + ": filled "
                    + (1 + slots.Length + years.Length) + " URLs from " + baseUrl + ".", source);
            }
        }
    }

    // Before every world build (PLAN.md 16.4): refills the URLs of each Chess Puzzles in the open scenes whose URLs
    // don't match its base URL (a base changed by a script, an override or a prefab update), logging that it did;
    // warns when the base's host isn't one VRChat trusts for string loading; and cancels the build, with a dialog, when
    // a base isn't an https:// or http:// URL.
    public class ChessPuzzleSourceBuildCheck : IVRCSDKBuildRequestedCallback {
        // Before the wiring (-10) and the arbiter's check (0); independent of both.
        public int callbackOrder => -20;

        public bool OnBuildRequested(VRCSDKRequestedBuildType requestedBuildType) {
            return Run(requestedBuildType, true, null, null, null);
        }

        // Checks and refills every ChessPuzzleSource in the loaded scenes for a build of this type (nothing for an
        // avatar build). Whether the build may go ahead. The paths of the sources refilled, warned about (untrusted
        // host) and refused (not a URL) are added to the lists given (null for none). With report, each is logged, and a refusal
        // also selects the first refused source and explains in a dialog; ChessArbiterBuildCheckTest runs it without.
        public static bool Run(VRCSDKRequestedBuildType requestedBuildType, bool report, List<string> refilled,
            List<string> untrusted, List<string> refused) {
            if (requestedBuildType != VRCSDKRequestedBuildType.Scene) return true;
            ChessPuzzleSource firstRefused = null;
            string refusedList = "";
            foreach (ChessPuzzleSource source in FindAll()) {
                string path = ChessSceneWiring.PathOf(source.transform);
                string baseUrl = ChessPuzzleSourceEditor.NormalizeBase(source.baseUrl);
                if (!ChessPuzzleSourceEditor.IsValidBase(baseUrl)) {
                    if (report) {
                        Debug.LogError("[ChessPuzzleSource] " + path + ": the base URL \"" + source.baseUrl
                            + "\" isn't an https:// or http:// URL. Build cancelled.", source);
                    }
                    if (refused != null) refused.Add(path);
                    if (firstRefused == null) firstRefused = source;
                    refusedList += "\n  • " + path + " (\"" + source.baseUrl + "\")";
                    continue;
                }
                if (!ChessPuzzleSourceEditor.UrlsMatch(source)) {
                    ChessPuzzleSourceEditor.Fill(source, false);
                    if (report) {
                        Debug.Log("[ChessPuzzleSource] " + path + ": its URLs didn't match the base URL " + baseUrl
                            + ", so they were filled again.", source);
                    }
                    if (refilled != null) refilled.Add(path);
                }
                string host = ChessPuzzleSourceEditor.HostOf(baseUrl);
                if (!ChessPuzzleSourceEditor.IsTrustedHost(host)) {
                    if (report) {
                        Debug.LogWarning("[ChessPuzzleSource] " + path + ": " + host + " isn't on VRChat's list of "
                            + "trusted hosts for string loading, so players need \"Allow Untrusted URLs\" turned on to get "
                            + "puzzles.", source);
                    }
                    if (untrusted != null) untrusted.Add(path);
                }
            }
            if (firstRefused == null) return true;
            if (report) {
                Selection.activeObject = firstRefused.gameObject;
                EditorGUIUtility.PingObject(firstRefused.gameObject);
                EditorUtility.DisplayDialog("Chess: build cancelled", "The \"Base URL\" of the chess puzzles isn't a "
                    + "web address on:\n" + refusedList + "\n\nIt must start with https:// (or http://), like the "
                    + "default " + ChessPuzzleSource.DefaultBaseUrl + ". The first one is selected now: fix it in the "
                    + "Inspector, then build again.", "OK");
            }
            return false;
        }

        // Every ChessPuzzleSource (inactive ones included) in the loaded scenes.
        public static List<ChessPuzzleSource> FindAll() {
            List<ChessPuzzleSource> all = new List<ChessPuzzleSource>();
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                all.AddRange(ChessSceneWiring.InScene<ChessPuzzleSource>(scene));
            }
            return all;
        }
    }
}
