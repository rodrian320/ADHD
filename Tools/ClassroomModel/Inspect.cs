var sb=new System.Text.StringBuilder();
var path="Assets/Art/Models/classroom textured/classroom textured/classroom textured.fbx";
var root=AssetDatabase.LoadAssetAtPath<GameObject>(path);
foreach(var top in root.transform.Cast<Transform>()){
 sb.AppendLine("GROUP "+top.name);
 foreach(var r in top.GetComponentsInChildren<Renderer>(true).Take(25)){
 var mesh=r.GetComponent<MeshFilter>().sharedMesh;long tris=0;for(int i=0;i<mesh.subMeshCount;i++)tris+=(long)mesh.GetIndexCount(i)/3;
 sb.AppendLine(r.name+" center="+r.bounds.center.ToString("F4")+" size="+r.bounds.size.ToString("F4")+" tris="+tris);
 }
}
sb.AppendLine("SCENE");
foreach(var top in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()){
 sb.AppendLine(top.name+" "+top.transform.position);
 if(top.name=="PlaceholderArt"||top.name=="DistractionTargets")foreach(var t in top.GetComponentsInChildren<Transform>(true))if(t.parent==top.transform||t.name.Contains("Desk_")||t.name.Contains("Board")||t.name.Contains("Window")||t.name.Contains("Teacher")||t.name.Contains("Seat"))sb.AppendLine(t.name+" pos="+t.position+" rot="+t.eulerAngles+" scale="+t.lossyScale);
}
foreach(var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None))sb.AppendLine("CAM "+c.name+" pos="+c.transform.position+" rot="+c.transform.eulerAngles);
System.IO.File.WriteAllText("E:/Unity Projects/ADHD/Tools/ClassroomModel/inspection.txt",sb.ToString());
return sb.ToString();
