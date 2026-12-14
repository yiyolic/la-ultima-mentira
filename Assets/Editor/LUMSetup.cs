using System.Diagnostics;
using System.IO;
using Unity.CodeEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace LUM.EditorSetup
{
    /// <summary>
    /// Menú «La Última Mentira», generación automática la primera vez y
    /// Visual Studio Code como editor de scripts del proyecto.
    /// </summary>
    [InitializeOnLoad]
    public static class LUMSetup
    {
        const string VSCodeApp = "/Applications/Visual Studio Code.app";

        static LUMSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            UseVSCode(false);
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(LUMPrefabBuilder.JuegoPrefabPath) && File.Exists(LUMPrefabBuilder.ScenePath)) return;
            if (SessionState.GetBool("LUM_AutoBuild", false)) return;
            SessionState.SetBool("LUM_AutoBuild", true);
            LUMPrefabBuilder.BuildAll();
        }

        [MenuItem("La Última Mentira/Jugar", false, 1)]
        public static void Play()
        {
            if (!File.Exists(LUMPrefabBuilder.ScenePath)) LUMPrefabBuilder.BuildAll();
            else if (SceneManager.GetActiveScene().path != LUMPrefabBuilder.ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(LUMPrefabBuilder.ScenePath);
            }
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("La Última Mentira/Código/Usar Visual Studio Code como editor", false, 30)]
        static void UseVSCodeMenu() => UseVSCode(true);

        /// <summary>Hace que los scripts (doble clic en Unity) se abran en Visual Studio Code.</summary>
        static void UseVSCode(bool verbose)
        {
            if (!Directory.Exists(VSCodeApp))
            {
                if (verbose) Debug.LogWarning("[Mentiroso] No encontré Visual Studio Code en " + VSCodeApp);
                return;
            }
            if (CodeEditor.CurrentEditorInstallation == VSCodeApp)
            {
                if (verbose) Debug.Log("[Mentiroso] Visual Studio Code ya es el editor de scripts.");
                return;
            }
            CodeEditor.SetExternalScriptEditor(VSCodeApp);
            CodeEditor.CurrentEditor.SyncAll(); // regenera los .csproj para IntelliSense
            Debug.Log("[Mentiroso] Visual Studio Code configurado como editor de scripts.");
        }

        [MenuItem("La Última Mentira/Código/Abrir proyecto en Visual Studio Code", false, 31)]
        static void OpenProjectInVSCode()
        {
            UseVSCode(false);
            string root = Directory.GetParent(Application.dataPath).FullName;
            Process.Start("open", "-a \"Visual Studio Code\" \"" + root + "\"");
        }

        [MenuItem("La Última Mentira/Código/Abrir GameManager.cs", false, 32)]
        static void OpenGameManager()
        {
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/01_Scripts/Gameplay/GameManager.cs");
            if (script != null) AssetDatabase.OpenAsset(script);
        }
    }
}
