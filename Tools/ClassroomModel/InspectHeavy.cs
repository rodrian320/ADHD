var root=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/ClassroomRuntime/ClassroomModel.prefab");
var sb=new System.Text.StringBuilder();
foreach(var r in root.GetComponentsInChildren<MeshFilter>(true)){
long count=0;for(int i=0;i<r.sharedMesh.subMeshCount;i++)count+=(long)r.sharedMesh.GetIndexCount(i)/3;
if(count>20000)sb.AppendLine(r.name+" tris="+count+" mesh="+r.sharedMesh.name+" sub="+r.sharedMesh.subMeshCount);
}
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,"E:/Unity Projects/ADHD/Tools/ClassroomModel/Backup/ClassroomPrototype.before-classroom.unity",true);
return sb.ToString();
