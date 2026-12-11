using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Build WebGL pour itch.io : Tools → Build → WebGL (itch.io).
// itch.io n'envoie pas les en-têtes Content-Encoding, d'où Gzip + Decompression Fallback
// (sinon page blanche avec Brotli). Le dossier Build/WebGL est ensuite zippé (index.html à la racine du zip).
public static class WebBuildTool
{
    const string OutputDir = "Build/WebGL";

    [MenuItem("Tools/Build/WebGL (itch.io)")]
    public static void Build()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            EditorUtility.DisplayDialog("WebGL Build",
                "Le module WebGL Build Support n'est pas installé.\nUnity Hub → Installs → 6000.4.2f1 → Add modules → WebGL Build Support.",
                "OK");
            return;
        }

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.nameFilesAsHashes = false;
        // Assets/WebGLTemplates/FullWindow : le canvas remplit la page (le modèle Default le fige à 960x600)
        PlayerSettings.WebGL.template = "PROJECT:FullWindow";

        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettingsScenes(),
            locationPathName = OutputDir,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"Build WebGL échoué : {report.summary.result} ({report.summary.totalErrors} erreurs)");
            return;
        }

        string zipPath = Path.GetFullPath("Build/Placeholder-WebGL.zip");
        if (File.Exists(zipPath)) File.Delete(zipPath);
        System.IO.Compression.ZipFile.CreateFromDirectory(Path.GetFullPath(OutputDir), zipPath);

        Debug.Log($"Build WebGL OK ({report.summary.totalSize / (1024f * 1024f):F1} Mo) → {zipPath}");
        EditorUtility.RevealInFinder(zipPath);
    }

    static string[] EditorBuildSettingsScenes()
    {
        var scenes = new System.Collections.Generic.List<string>();
        foreach (var scene in EditorBuildSettings.scenes)
            if (scene.enabled) scenes.Add(scene.path);
        return scenes.ToArray();
    }
}
