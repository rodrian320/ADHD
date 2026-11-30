if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play mode first.");
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new System.InvalidOperationException("Expected ClassroomPrototype scene, got "+scene.path);
var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/NightSkyBox/Sunny01/Sunny 06A.mat");
if(!material||!material.shader||!material.shader.isSupported)throw new System.InvalidOperationException("Sunny01 material unavailable or unsupported.");
foreach(var property in new[]{"_FrontTex","_BackTex","_LeftTex","_RightTex","_UpTex","_DownTex"})if(!material.GetTexture(property))throw new System.InvalidOperationException("Missing skybox face "+property);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,"E:/Unity Projects/ADHD/Tools/Skybox/Backup/ClassroomPrototype.before-sunny01.unity",true);
Undo.RecordObject(Unsupported.GetRenderSettings(),"Set Sunny01 skybox");
RenderSettings.skybox=material;
var cameras=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).Where(c=>c.name=="Main Camera"||c.name=="Head Camera").ToArray();
foreach(var camera in cameras){
Undo.RecordObject(camera,"Show skybox");camera.clearFlags=CameraClearFlags.Skybox;
var sky=camera.GetComponent<Skybox>();if(sky&&sky.enabled){Undo.RecordObject(sky,"Use scene skybox");sky.material=material;}
}
DynamicGI.UpdateEnvironment();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "Skybox="+AssetDatabase.GetAssetPath(RenderSettings.skybox)+" shader="+material.shader.name+" completeFaces=6 cameras="+string.Join(",",cameras.Select(c=>c.name+":"+c.clearFlags));
