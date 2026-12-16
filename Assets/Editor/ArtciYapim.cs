using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Teslim için Windows sürümünü çıkarır: Build/ARTCI/ARTCI.exe</summary>
public static class ArtciYapim
{
    public const string Yol = "Build/ARTCI/ARTCI.exe";

    [MenuItem("ARTCI/8 - Windows exe Yap", false, 8)]
    public static void Yap()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Yol));
        BuildPlayerOptions o = new BuildPlayerOptions
        {
            scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
            locationPathName = Yol,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildSummary r = BuildPipeline.BuildPlayer(o).summary;
        string ozet = "ARTCI yapım: " + r.result + ", hata " + r.totalErrors + ", boyut " + r.totalSize / 1048576 + " MB, süre " + r.totalTime;
        File.WriteAllText("Logs/yapim.txt", ozet);
        if (r.result == BuildResult.Succeeded) Debug.Log(ozet); else Debug.LogError(ozet);
    }
}
