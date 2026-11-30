var sb=new System.Text.StringBuilder();
var root=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/ClassroomRuntime/ClassroomModel.prefab");
foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
if(r.name=="polySurface20"||r.sharedMaterials.Any(m=>m.name=="floorwall"||m.name=="wall2")||r.name.Contains("desk_row5")||r.name=="windows1"||r.name=="windows4")
sb.AppendLine(r.name+" bounds="+r.bounds+" materials="+string.Join(",",r.sharedMaterials.Select(m=>m.name)));
}
foreach(var t in GameObject.Find("PlaceholderArt/SequenceProps").GetComponentsInChildren<Transform>(true))if(t.name.Contains("Target"))sb.AppendLine(t.name+" "+t.position);
return sb.ToString();
