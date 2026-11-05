using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;

// Batch-mode bootstrap only. The caller must omit -quit; UPM completes asynchronously.
public static class ClassroomXRPackageBootstrap
{
    private static AddAndRemoveRequest request;
    private static double deadline;
    public static void Install()
    {
        request = Client.AddAndRemove(new[] {
            "com.unity.xr.management@4.6.1",
            "com.unity.xr.openxr@1.19.0",
            "com.unity.xr.interaction.toolkit@3.7.0"
        });
        deadline = EditorApplication.timeSinceStartup + 600;
        EditorApplication.update += Poll;
    }
    private static void Poll()
    {
        if (!request.IsCompleted && EditorApplication.timeSinceStartup < deadline) return;
        EditorApplication.update -= Poll;
        bool success = request.IsCompleted && request.Status == StatusCode.Success;
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/VR-Packages.txt", success
            ? string.Join("\n", request.Result.Where(p => p.name.StartsWith("com.unity.xr.")).Select(p => p.name + "@" + p.version))
            : request.Error?.message ?? "UPM installation timed out.");
        EditorApplication.Exit(success ? 0 : 1);
    }
}
