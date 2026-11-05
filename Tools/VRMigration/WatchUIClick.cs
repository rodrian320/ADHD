using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
public static class WatchUIClick
{
 public static object Start()
 {
  var module=UnityEngine.Object.FindFirstObjectByType<XRUIInputModule>();
  const string path="Logs/VR-click-events.txt";
  Action<string, GameObject, PointerEventData> log=(kind,target,data)=>{
   string row=DateTime.Now.ToString("HH:mm:ss.fff")+" "+kind+" id="+data.pointerId+" target="+(target?target.name:"none")+" hit="+(data.pointerCurrentRaycast.gameObject?data.pointerCurrentRaycast.gameObject.name:"none")+" press="+(data.pointerPress?data.pointerPress.name:"none")+" eligible="+data.eligibleForClick+" dragging="+data.dragging;
   var button=target?target.GetComponentInParent<UnityEngine.UI.Button>():null;
   if(button)row+=" button="+button.name+" interactable="+button.IsInteractable()+" active="+button.IsActive();
   File.AppendAllText(path,row+"\n");
  };
  Action<GameObject,PointerEventData> down=(g,d)=>log("DOWN",g,d), up=(g,d)=>log("UP",g,d), click=(g,d)=>log("CLICK",g,d);
  module.pointerDown+=down; module.pointerUp+=up; module.pointerClick+=click;
  Action<PlayModeStateChange> stop=null;
  stop=s=>{if(s!=PlayModeStateChange.ExitingPlayMode)return;module.pointerDown-=down;module.pointerUp-=up;module.pointerClick-=click;EditorApplication.playModeStateChanged-=stop;};
  EditorApplication.playModeStateChanged+=stop;
  File.AppendAllText(path,"START "+DateTime.Now.ToString("s")+"\n");
  return new {recording=true,buttons=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).Select(b=>new {b.name,interactable=b.IsInteractable(),active=b.IsActive()}).ToArray()};
 }
}
