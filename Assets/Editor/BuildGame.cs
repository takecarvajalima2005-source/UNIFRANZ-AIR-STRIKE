using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildGame {
    /// <summary>Carpeta del proyecto, sin depender del directorio de trabajo del proceso.</summary>
    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

    [MenuItem("Shmup/Build Windows")]
    public static void BuildWindows() {
        PlayerSettings.productName = "UNIFRANZ AIR STRIKE";
        PlayerSettings.companyName = "UNIFRANZ";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;

        string[] scenes = new string[EditorBuildSettings.scenes.Length];
        for (int i = 0; i < scenes.Length; i++) {
            scenes[i] = EditorBuildSettings.scenes[i].path;
        }

        string folder = Path.Combine(ProjectRoot, "Builds", "Shoot-Em-Up-Juego");
        Directory.CreateDirectory(folder);
        string output = Path.Combine(folder, "Shoot-Em-Up.exe");

        BuildPlayerOptions options = new BuildPlayerOptions {
            scenes = scenes,
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded) {
            Debug.Log("BUILD_OK " + output + " size=" + report.summary.totalSize);
        } else {
            Debug.LogError("BUILD_FAILED " + report.summary.result);
        }
    }
}
