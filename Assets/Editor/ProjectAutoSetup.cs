using System.IO;
using UnityEditor;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// First-open convenience: when the project is opened and the generated scene does not exist yet,
    /// build it automatically (once per editor session) so "clone, open, press Play" just works.
    /// The same thing is available any time from the menu: Slot Game > 1. Setup Project.
    /// </summary>
    internal static class ProjectAutoSetup
    {
        private const string AttemptedKey = "SlotGame.AutoSetupAttempted";

        [InitializeOnLoadMethod]
        private static void RunOnce()
        {
            if (SessionState.GetBool(AttemptedKey, false)) return;
            SessionState.SetBool(AttemptedKey, true);

            // Wait until the editor has finished importing/compiling before touching assets.
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                if (File.Exists(SlotGameSceneBuilder.ScenePath)) return;

                SlotGameSceneBuilder.BuildAll();
                var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SlotGameSceneBuilder.ScenePath);
                if (scene != null) EditorGUIUtility.PingObject(scene);
            };
        }
    }
}
