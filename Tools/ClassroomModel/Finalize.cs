var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var preview=UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/ClassroomModelPreview.unity",UnityEditor.SceneManagement.OpenSceneMode.Additive);
try{
foreach(var root in preview.GetRootGameObjects().Where(g=>g.name=="ClassroomModel"))UnityEngine.Object.DestroyImmediate(root);
var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/ClassroomRuntime/ClassroomModel.prefab"),preview);
var cam=preview.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>()).First();cam.transform.position=new Vector3(0,1.22f,-.75f);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(preview);
}finally{UnityEditor.SceneManagement.EditorSceneManager.CloseScene(preview,true);UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);}
PrototypeConfigurationSetup.ValidateSceneReferences();
var env=GameObject.Find("ClassroomEnvironment");var rs=env.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
long tris=rs.Sum(r=>(long)r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);
var colliders=UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.transform.IsChildOf(GameObject.Find("PlaceholderArt").transform)).ToArray();
return "Environment triangles="+tris+" renderers="+rs.Length+" environment colliders="+env.GetComponentsInChildren<Collider>(true).Length+" retained prop colliders="+string.Join(",",colliders.Select(c=>c.name))+" mainSceneDirty="+original.isDirty;
