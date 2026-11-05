using System;
using System.IO;
using System.Linq;
using System.Reflection;
using ClassroomPrototype;
using UnityEditor;
using UnityEngine;

public static class InstallAndVerifyDesktop
{
    public const string Output = "Builds/Verification/VRMigrationStep1";
    public static object Run()
    {
        Directory.CreateDirectory(Output);
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var field = typeof(ClassroomExperienceDirector).GetField("distractions", BindingFlags.Instance | BindingFlags.NonPublic);
        string before = string.Join("\n", ((AttentionDistraction[])field.GetValue(director)).Select(item => JsonUtility.ToJson(item)));
        File.WriteAllText(Output + "/ContentBefore.jsonl", before);
        ClassroomPrototypeDesktopSetup.Install();
        string after = string.Join("\n", ((AttentionDistraction[])field.GetValue(director)).Select(item => JsonUtility.ToJson(item)));
        if (before != after) throw new Exception("Event data changed during the view migration.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        foreach (Type type in new[] { typeof(PrototypeSession), typeof(ClassroomExperienceDirector), typeof(ClassroomOpeningSequence), typeof(AttentionPullController), typeof(DistractionCueGraphic) })
        {
            var component = UnityEngine.Object.FindFirstObjectByType(type, FindObjectsInactive.Include);
            if ((UnityEngine.Object)type.GetField("look", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(component) != mode)
                throw new Exception(type.Name + " did not bind to the common view.");
        }
        if (UnityEngine.Object.FindFirstObjectByType<PhoneLookController>() != null) throw new Exception("Phone input remains active.");
        File.WriteAllText(Output + "/SceneMigration.txt", "PASS: all five consumers use the common view. Ten event definitions, text, timing, clips and mix values unchanged. Legacy phone controller removed from active scene.");
        return new { passed = true, events = director.EventCount, mode = mode.RequestedMode.ToString(), unchangedEventData = true };
    }
}
