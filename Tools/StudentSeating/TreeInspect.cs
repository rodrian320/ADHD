using System.Linq;using UnityEngine;using UnityEditor;
public static class TreeInspect{public static object Run(){return new{playing=EditorApplication.isPlaying,objects=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.name=="DistantBuilding"||t.name=="Outdoors").Select(t=>new{t.name,parent=t.parent?t.parent.name:"",pos=t.position.ToString(),scale=t.lossyScale.ToString()}).ToArray()};}}

