using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeBuild
{
    [MenuItem("Prototype/Build Android APK")]
    public static void BuildAndroid()
    {
        if (EditorApplication.isPlaying)
            throw new BuildFailedException("Stop Play mode before building Android.");
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path == ClassroomPrototypeBuilder.ScenePath && scene.isDirty)
        {
            PrototypeConfigurationSetup.ConfigureScene();
            EditorSceneManager.SaveScene(scene);
        }

        string output = "Builds/Android/ClassroomPrototype.apk";
        string[] arguments = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < arguments.Length; i++)
            if (arguments[i] == "-buildOutput")
                output = arguments[i + 1];
        output = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ClassroomPrototypeBuilder.ScenePath },
            locationPathName = output,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = new BuildSummary
        {
            result = report.summary.result.ToString(),
            outputPath = output,
            bytes = report.summary.totalSize,
            seconds = report.summary.totalTime.TotalSeconds,
            warnings = report.summary.totalWarnings,
            errors = report.summary.totalErrors
        };
        File.WriteAllText(Path.ChangeExtension(output, ".build.json"), JsonUtility.ToJson(summary, true));
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Android prototype build failed; see the build log and summary.");
        Debug.Log("Android prototype built: " + output);
    }

    [Serializable]
    private sealed class BuildSummary
    {
        public string result;
        public string outputPath;
        public ulong bytes;
        public double seconds;
        public int warnings;
        public int errors;
    }
}
