using UnityEditor;
using ClassroomPrototype;
public static class UpdateEndingCopy
{
    public static object Run()
    {
        var content = AssetDatabase.LoadAssetAtPath<ExperienceEndingContent>("Assets/Resources/ClassroomEnding.asset");
        content.title = "Thank you for trying OpenTabs!";
        content.completedMessage = "Aaron represents one possible experience with ADHD. Other students may have different kinds of difficulties and need other supports.";
        content.facilitatorPrompt = "";
        EditorUtility.SetDirty(content);
        AssetDatabase.SaveAssets();
        return new { content.title, content.completedMessage };
    }
}
