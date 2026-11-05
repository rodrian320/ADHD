using System;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;

public static class RetryQuestConnection
{
    public static async Task<object> Run()
    {
        if (!Application.isPlaying) throw new Exception("Enter Play first.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var quest = UnityEngine.Object.FindFirstObjectByType<QuestPreviewViewController>(FindObjectsInactive.Include);
        var desktop = UnityEngine.Object.FindFirstObjectByType<DesktopLookController>(FindObjectsInactive.Include);
        var timeout = typeof(QuestPreviewViewController).GetField("connectionTimeout", BindingFlags.NonPublic | BindingFlags.Instance);
        var oldTimeout = timeout.GetValue(quest);
        mode.enabled = false;
        timeout.SetValue(quest, 30f);
        // Diagnostic only: check whether an enabled XR camera changes session startup.
        desktop.ViewCamera.enabled = false;
        desktop.ViewCamera.GetComponent<AudioListener>().enabled = false;
        quest.ViewCamera.enabled = true;
        quest.ViewCamera.GetComponent<AudioListener>().enabled = true;
        mode.enabled = true;
        try
        {
            float deadline = Time.realtimeSinceStartup + 34;
            while (!mode.IsReady && Time.realtimeSinceStartup < deadline) await Task.Delay(100);
            return new { mode.IsReady, mode.ActiveMode, mode.FallbackReason };
        }
        finally { timeout.SetValue(quest, oldTimeout); }
    }
}
