using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace UrbanGenesis.EditorTools
{
    /// <summary>
    /// One-click builds from the Urban Genesis menu:
    ///   Windows desktop: everything (real models, textures, sounds).
    ///   Web (WebGL): the plain box buildings (all music and sounds stay), so the download stays smaller. The heavy folders are moved out of the way for
    ///   the build and put back afterwards (the game falls back to box models when a model is missing).
    /// Builds go to the Builds folder next to Assets. From a command line: -executeMethod UrbanGenesis.EditorTools.BuildTools.BuildWindows (or BuildWeb).
    /// </summary>
    public static class BuildTools
    {
        private const string ParkFolderName = "_ExcludedFromWebBuild";
        private const string ParkFolder = "Assets/" + ParkFolderName;
        private const string RunningKey = "UrbanGenesis.WebBuildRunning";

        // Folders that stay out of the web build (only the heavy models; music and sounds stay in) (relative to the project).
        private static readonly string[] WebExcluded = { "Assets/Resources/OBJECTS" };

        [MenuItem("Urban Genesis/Build/Windows desktop (.exe, all assets)")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, "Builds/Windows/UrbanGenesis.exe", false);
        }

        [MenuItem("Urban Genesis/Build/Web (WebGL, box models)")]
        public static void BuildWeb()
        {
            // Uncompressed files load on every host (itch.io, a local server, GitHub Pages) without special server headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = false;
            Build(BuildTarget.WebGL, BuildTargetGroup.WebGL, "Builds/Web", true);
        }

        private static string[] Scenes()
        {
            var list = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled) { list.Add(scene.path); }
            }

            if (list.Count == 0) { list.Add("Assets/Scenes/SampleScene.unity"); }
            return list.ToArray();
        }

        private static void Build(BuildTarget target, BuildTargetGroup group, string relativePath, bool lean)
        {
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
            {
                Debug.LogError("The " + target + " build module is not installed. Add it in Unity Hub (Installs > the editor > Add modules).");
                return;
            }

            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", relativePath));
            if (lean && Directory.Exists(output)) { Directory.Delete(output, true); }
            Directory.CreateDirectory(lean ? output : Path.GetDirectoryName(output));
            var parked = new List<string[]>();
            try
            {
                if (lean)
                {
                    SessionState.SetBool(RunningKey, true);
                    Park(parked);
                }

                var options = new BuildPlayerOptions
                {
                    scenes = Scenes(),
                    locationPathName = output,
                    target = target,
                    targetGroup = group,
                    options = BuildOptions.None
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result == BuildResult.Succeeded)
                {
                    Debug.Log("Build finished: " + output + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB)");
                    EditorUtility.RevealInFinder(output);
                }
                else
                {
                    Debug.LogError("Build " + report.summary.result + ": " + report.summary.totalErrors + " errors. See the console above.");
                }
            }
            finally
            {
                if (lean)
                {
                    Unpark(parked);
                    SessionState.SetBool(RunningKey, false);
                }
            }
        }

        private static void Park(List<string[]> parked)
        {
            if (!AssetDatabase.IsValidFolder(ParkFolder)) { AssetDatabase.CreateFolder("Assets", ParkFolderName); }
            foreach (string source in WebExcluded)
            {
                if (!AssetDatabase.IsValidFolder(source)) { continue; }
                string destination = ParkFolder + "/" + Path.GetFileName(source);
                string error = AssetDatabase.MoveAsset(source, destination);
                if (!string.IsNullOrEmpty(error)) { throw new InvalidOperationException("Could not move " + source + ": " + error); }
                parked.Add(new[] { destination, source });
            }

            AssetDatabase.Refresh();
        }

        private static void Unpark(List<string[]> parked)
        {
            for (int i = parked.Count - 1; i >= 0; i--)
            {
                string error = AssetDatabase.MoveAsset(parked[i][0], parked[i][1]);
                if (!string.IsNullOrEmpty(error)) { Debug.LogError("Could not put " + parked[i][1] + " back: " + error + " (use Urban Genesis > Build > Restore assets)"); }
            }

            AssetDatabase.Refresh();
        }

        /// <summary>Puts the models back if a web build was interrupted before it could.</summary>
        [MenuItem("Urban Genesis/Build/Restore assets moved for a web build")]
        public static void RestoreParked()
        {
            if (!AssetDatabase.IsValidFolder(ParkFolder)) { Debug.Log("Nothing to restore."); return; }
            foreach (string source in WebExcluded)
            {
                string parkedPath = ParkFolder + "/" + Path.GetFileName(source);
                if (AssetDatabase.IsValidFolder(parkedPath) && !AssetDatabase.IsValidFolder(source))
                {
                    string error = AssetDatabase.MoveAsset(parkedPath, source);
                    if (!string.IsNullOrEmpty(error)) { Debug.LogError(error); }
                }
            }

            string[] left = AssetDatabase.FindAssets("", new[] { ParkFolder });
            if (left.Length == 0) { AssetDatabase.DeleteAsset(ParkFolder); }
            AssetDatabase.Refresh();
        }

        [InitializeOnLoadMethod]
        private static void RestoreAfterCrash()
        {
            if (SessionState.GetBool(RunningKey, false)) { return; }
            if (AssetDatabase.IsValidFolder(ParkFolder)) { EditorApplication.delayCall += RestoreParked; }
        }
    }
}
