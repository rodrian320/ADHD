var sb=new System.Text.StringBuilder();
foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) {
if(root.name=="PlaceholderArt"||root.name=="ExperienceSeats"||root.name=="TeacherContextProps")foreach(var t in root.GetComponentsInChildren<Transform>(true)){
 if(t.parent==root.transform||t.parent?.name=="People"||t.parent?.name=="SequenceProps"||t.name=="Top"||t.name=="Paper"||t.name=="Phone"||t.name=="Clock"||t.name.Contains("Seat")||t.name.Contains("Aaron"))
 sb.AppendLine(t.name+" parent="+t.parent?.name+" pos="+t.position+" scale="+t.lossyScale+" active="+t.gameObject.activeSelf);
}}
var p=UnityEngine.Object.FindFirstObjectByType<ClassroomPrototype.ClassroomPerspectiveController>();
var so=new SerializedObject(p);var arr=so.FindProperty("meetingHiddenObjects");
sb.AppendLine("MEETING HIDDEN "+string.Join(",",Enumerable.Range(0,arr.arraySize).Select(i=>arr.GetArrayElementAtIndex(i).objectReferenceValue?.name)));
foreach(var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(c.transform.IsChildOf(GameObject.Find("PlaceholderArt").transform))sb.AppendLine("COLLIDER "+c.name+" parent="+c.transform.parent?.name);
return sb.ToString();
