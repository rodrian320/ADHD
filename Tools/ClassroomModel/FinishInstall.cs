var context=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().First(g=>g.name=="TeacherContextProps").transform;
Undo.RecordObject(context,"Align context props");context.position=new Vector3(0,.77f,-.10f);
foreach(var pair in new[]{("AaronConversationExit",new Vector3(.66f,0,-3.5f)),("AaronConversationAisle",new Vector3(.66f,0,-.75f))}){
var t=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(t=>t.name==pair.Item1);Undo.RecordObject(t,"Align conversation path");t.position=pair.Item2;
}
AssetDatabase.SaveAssets();var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "Classroom installation saved.";
