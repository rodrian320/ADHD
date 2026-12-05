using System;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using ClassroomPrototype;using TMPro;
public static class AddFourResponses {
 public static object Run(){
 if(Application.isPlaying)throw new Exception("Stop Play");var scene=EditorSceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new Exception("Wrong scene");EditorSceneManager.SaveScene(scene,"Temp/restore/FourResponses/ClassroomPrototype.unity",true);
 var cc=UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();var data=new SerializedObject(cc);var root=(GameObject)data.FindProperty("choices").objectReferenceValue;var buttons=data.FindProperty("responseButtons");var template=(UnityEngine.UI.Button)buttons.GetArrayElementAtIndex(0).objectReferenceValue;
 for(int i=buttons.arraySize;i<4;i++){var clone=UnityEngine.Object.Instantiate(template,root.transform,false);clone.name="Response"+(i+1);buttons.InsertArrayElementAtIndex(i);buttons.GetArrayElementAtIndex(i).objectReferenceValue=clone;}
 data.ApplyModifiedProperties();var vertical=root.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();if(vertical!=null)UnityEngine.Object.DestroyImmediate(vertical);
 var grid=root.GetComponent<UnityEngine.UI.GridLayoutGroup>()??root.AddComponent<UnityEngine.UI.GridLayoutGroup>();grid.spacing=new Vector2(16,16);grid.constraint=UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=2;grid.startCorner=UnityEngine.UI.GridLayoutGroup.Corner.UpperLeft;
 if(root.GetComponent<ResponseGridLayout>()==null)root.AddComponent<ResponseGridLayout>();
 for(int i=0;i<4;i++){var b=(UnityEngine.UI.Button)buttons.GetArrayElementAtIndex(i).objectReferenceValue;b.gameObject.SetActive(true);b.transform.SetSiblingIndex(i);var text=b.GetComponentInChildren<TMP_Text>(true);text.text="Response "+(i+1)+"\nPlaceholder option";text.alignment=TextAlignmentOptions.MidlineLeft;}
 int updated=0;foreach(var guid in AssetDatabase.FindAssets("t:ClassroomConversation",new[]{"Assets/Resources"})){
 var path=AssetDatabase.GUIDToAssetPath(guid);var content=AssetDatabase.LoadAssetAtPath<ClassroomConversation>(path);if(content.mode!=ConversationMode.Choice)continue;
 System.IO.File.Copy(path,"Temp/restore/FourResponses/"+System.IO.Path.GetFileName(path),true);
 var responses=content.responses.ToList();while(responses.Count<4){int number=responses.Count+1;responses.Add(new ConversationResponse{id="placeholder_response_"+number,text="Placeholder response "+number+".",consequence=new[]{new ConversationLine{speaker="Aaron",role=ConversationSpeaker.Aaron,text="Placeholder reply. This response will be written later.",pose=ConversationPose.Neutral}},explanationTitle="Placeholder response",explanation="This option is a placeholder. Continue to return to the response choices.",allowsProgress=false,finalPose=ConversationPose.Neutral});}
 for(int i=0;i<4;i++)responses[i].choiceText="Response "+(i+1)+"\nPlaceholder option";
 content.responses=responses.ToArray();if(!content.Validate(out var reason))throw new Exception(content.name+": "+reason);EditorUtility.SetDirty(content);updated++;}
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return new{buttons=4,conversations=updated};
 }
}
