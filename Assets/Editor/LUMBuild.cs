using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LUM
{
    /// <summary>Compila el juego para Windows (64 bits) en la carpeta «Build Windows v2» del proyecto.</summary>
    public static class LUMBuild
    {
        [MenuItem("La Última Mentira/Build Windows v2", false, 200)]
        public static void WindowsV2() => Compilar("0.2.0", "Build Windows v2", "build_v2.txt");

        [MenuItem("La Última Mentira/Build Windows v3", false, 201)]
        public static void WindowsV3() => Compilar("0.3.0", "Build Windows v3", "build_v3.txt");

        static void Compilar(string Version, string Carpeta, string log)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Build] Detén el modo Play antes de compilar."); return; }
            var escenas = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray();
            string raiz = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string dir = Path.Combine(raiz, Carpeta);
            Directory.CreateDirectory(dir);
            string exe = Path.Combine(dir, PlayerSettings.productName + ".exe");
            string prev = PlayerSettings.bundleVersion;
            PlayerSettings.bundleVersion = Version;

            var op = new BuildPlayerOptions
            {
                scenes = escenas,
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            Debug.Log("[Build] Compilando Windows v" + Version + " con " + escenas.Length + " escenas → " + exe);
            var rep = BuildPipeline.BuildPlayer(op);
            var s = rep.summary;
            string res = "[Build] Resultado: " + s.result + " · " + (s.totalSize / (1024f * 1024f)).ToString("0.0") + " MB · " +
                         s.totalTime.TotalSeconds.ToString("0") + " s · errores: " + s.totalErrors + " · " + exe;
            Debug.Log(res);
            File.WriteAllText(Path.Combine(raiz, "Logs", log), res + "\n");
            if (s.result != BuildResult.Succeeded) PlayerSettings.bundleVersion = prev;
        }
    }
}
