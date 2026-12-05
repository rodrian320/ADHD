using System;
using System.Linq;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class ApplyDialogueTheme
{
 static Color Ink = new Color32(18,58,67,255), Cream = new Color32(250,245,233,255), Mint = new Color32(142,232,207,255);
 static Sprite rounded, border;
 static Sprite Rounded(bool ring=false) {
  const string folder="Assets/Art/Interface";
  string path=folder+(ring?"/RoundedBorder.png":"/RoundedPanel.png");
  System.IO.Directory.CreateDirectory(folder);
  var texture=new Texture2D(64,64,TextureFormat.RGBA32,false);
  for(int y=0;y<64;y++)for(int x=0;x<64;x++){
   float dx=Mathf.Max(16-(x+.5f),x+.5f-48),dy=Mathf.Max(16-(y+.5f),y+.5f-48);
   float distance=new Vector2(Mathf.Max(0,dx),Mathf.Max(0,dy)).magnitude;
   float alpha=Mathf.Clamp01(16-distance);
   if(ring) alpha*=1-Mathf.Clamp01(Mathf.Min(Mathf.Min(x-3,60-x),Mathf.Min(y-3,60-y)))*Mathf.Clamp01(12-distance);
   texture.SetPixel(x,y,new Color(1,1,1,alpha));
  }
  texture.Apply();System.IO.File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
  AssetDatabase.ImportAsset(path);
  var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spriteBorder=new Vector4(17,17,17,17);importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
  return AssetDatabase.LoadAssetAtPath<Sprite>(path);
 }
 static void Round(UnityEngine.UI.Image image){image.sprite=rounded;image.type=UnityEngine.UI.Image.Type.Sliced;}
 static T Ref<T>(UnityEngine.Object o,string key) where T:UnityEngine.Object => new SerializedObject(o).FindProperty(key).objectReferenceValue as T;
 static void Rect(Transform t,Vector2 a,Vector2 b) { var r=(RectTransform)t; r.anchorMin=a;r.anchorMax=b;r.offsetMin=r.offsetMax=Vector2.zero; }
 static void Button(UnityEngine.UI.Button b) {
  Round(b.GetComponent<UnityEngine.UI.Image>());
  b.GetComponent<UnityEngine.UI.Image>().color=Cream;
  var c=b.colors;c.normalColor=c.highlightedColor=c.selectedColor=Color.white;c.pressedColor=new Color(.88f,.95f,.92f);b.colors=c;
  foreach(var t in b.GetComponentsInChildren<TMP_Text>(true)){t.color=Ink;t.alignment=TextAlignmentOptions.MidlineLeft;}
  var outline=b.GetComponent<UIButtonOutline>();
  if(outline!=null){
   var go=Ref<GameObject>(outline,"outline");
   foreach(var g in go.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) if(g.gameObject!=go) g.enabled=false;
   var edge=go.GetComponent<UnityEngine.UI.Image>()??go.AddComponent<UnityEngine.UI.Image>();
   edge.enabled=true;edge.sprite=border;edge.type=UnityEngine.UI.Image.Type.Sliced;edge.color=Mint;edge.raycastTarget=false;
  }
 }

 static void Surface(GameObject root, bool dark=false) {
  if(root==null)return;
  foreach(var t in root.GetComponentsInChildren<TMP_Text>(true)) t.color=dark?Cream:Ink;
  var images=root.GetComponentsInChildren<UnityEngine.UI.Image>(true);
  foreach(var im in images) {
   if(im.GetComponentInParent<UnityEngine.UI.Button>()!=null || im.color.a<.05f)continue;
   if(im.transform==root.transform || im.name=="Card" || im.name.Contains("Surface") || im.name.Contains("Panel")) {Round(im);im.color=dark?Ink:Color.white;}
  }
  foreach(var b in root.GetComponentsInChildren<UnityEngine.UI.Button>(true)) ActionButton(b,false);
 }
 static void ActionButton(UnityEngine.UI.Button b,bool primary) {
  if(b==null)return;Button(b);
  b.GetComponent<UnityEngine.UI.Image>().color=primary?Ink:Color.white;
  foreach(var t in b.GetComponentsInChildren<TMP_Text>(true)){t.color=primary?Cream:Ink;t.alignment=TextAlignmentOptions.Center;}
  if(!primary){var o=b.GetComponent<UnityEngine.UI.Outline>()??b.gameObject.AddComponent<UnityEngine.UI.Outline>();o.effectColor=new Color32(191,218,216,255);o.effectDistance=new Vector2(1,-1);}
 }
 static void Banner(TMP_Text title) {
  var parent=title.transform.parent;
  var existing=parent.Find("ThemeHeader");
  var go=existing!=null?existing.gameObject:new GameObject("ThemeHeader",typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(UnityEngine.UI.LayoutElement),typeof(UIHeaderGradient));
  go.transform.SetParent(parent,false);go.transform.SetAsFirstSibling();
  go.GetComponent<UnityEngine.UI.LayoutElement>().ignoreLayout=true;
  var rect=(RectTransform)go.transform;var source=title.rectTransform;
  rect.anchorMin=source.anchorMin;rect.anchorMax=source.anchorMax;rect.pivot=source.pivot;rect.sizeDelta=source.sizeDelta+new Vector2(24,12);rect.anchoredPosition=source.anchoredPosition;
  var image=go.GetComponent<UnityEngine.UI.Image>();Round(image);image.color=Color.white;image.raycastTarget=false;
  var data=new SerializedObject(go.GetComponent<UIHeaderGradient>());data.FindProperty("follow").objectReferenceValue=title.rectTransform;data.ApplyModifiedProperties();
  title.color=Ink;title.fontStyle|=FontStyles.Bold;
 }
 static void AllScreens(ClassroomConversationController cc) {
  var session=UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
  var menu=UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();
  var ending=UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();
  var quiz=UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
  var director=UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
  var lecture=UnityEngine.Object.FindFirstObjectByType<LectureSubtitlePresenter>();
  Surface(Ref<GameObject>(session,"sessionPanel"));
  Surface(Ref<GameObject>(menu,"panel"));
  Surface(ending.Panel);Surface(ending.CompletionPanel);Surface(quiz.Panel);
  var task=Ref<GameObject>(session,"hud").transform.Find("Task");
  if(task!=null){var im=task.GetComponent<UnityEngine.UI.Image>();Round(im);im.color=new Color32(218,244,237,255);foreach(var t in task.GetComponentsInChildren<TMP_Text>())t.color=Ink;}
  Surface(Ref<GameObject>(UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>(),"captionPanel"),true);
  var settingsCard=Ref<GameObject>(menu,"panel").transform.Find("Card");
  var settingsImage=settingsCard.GetComponent<UnityEngine.UI.Image>()??settingsCard.gameObject.AddComponent<UnityEngine.UI.Image>();Round(settingsImage);settingsImage.color=Color.white;settingsImage.raycastTarget=false;
  foreach(var field in new[]{"primaryButton"})ActionButton(Ref<UnityEngine.UI.Button>(session,field),true);
  ActionButton(Ref<UnityEngine.UI.Button>(menu,"doneButton"),true);
  foreach(var field in new[]{"nextButton","endButton","reviewNextButton"})ActionButton(Ref<UnityEngine.UI.Button>(ending,field),true);
  ActionButton(Ref<UnityEngine.UI.Button>(quiz,"nextButton"),true);
  foreach(var root in new[]{Ref<GameObject>(quiz,"answers"),Ref<UnityEngine.UI.Button>(ending,"nextButton").transform.parent.parent.Find("Answers")?.gameObject})
   if(root!=null)foreach(var b in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))Button(b);
  // The explanation uses the same surface as choices, so retain its dark theme.
  Surface(cc.InformationPanel,true);
  foreach(var b in Ref<GameObject>(cc,"choices").GetComponentsInChildren<UnityEngine.UI.Button>(true))Button(b);
  ActionButton(Ref<UnityEngine.UI.Button>(cc,"nextButton"),false);
  foreach(var root in new[]{cc.SubtitlePanel,Ref<GameObject>(director,"dialoguePanel"),Ref<GameObject>(director,"innerThoughtPanel"),Ref<GameObject>(lecture,"panel")}) {
   Surface(root,true);
   foreach(var text in root.GetComponentsInChildren<TMP_Text>(true))
    if(text.name.Contains("Speaker")||text.name.Contains("Label")||text.name.Contains("Heading"))text.color=Mint;
  }
  foreach(var root in new[]{Ref<GameObject>(session,"sessionPanel"),Ref<GameObject>(menu,"panel"),ending.Panel,ending.CompletionPanel,quiz.Panel})
   foreach(var text in root.GetComponentsInChildren<TMP_Text>(true))if(text.name=="Title"||text.name=="Question"||text.name=="Heading")text.fontStyle|=FontStyles.Bold;
  Rect(Ref<TMP_Text>(ending,"completionMessage").transform,new Vector2(.05f,.20f),new Vector2(.95f,.70f));
  Banner(Ref<TMP_Text>(session,"title"));Banner(Ref<TMP_Text>(ending,"completionTitle"));
  var endingContent=Ref<ExperienceEndingContent>(ending,"ending");endingContent.finishReviewLabel="Back to summary";EditorUtility.SetDirty(endingContent);
  var reflection=AssetDatabase.LoadAssetAtPath<ReflectionContent>("Assets/Resources/ClassroomReflection.asset");
  if(reflection!=null){reflection.selectedOptionFormat="Selected: {0}";EditorUtility.SetDirty(reflection);}
 }


 static void Compact(UnityEngine.UI.Button button) {
  if(button==null)return;
  if(button.GetComponent<UnityEngine.UI.LayoutElement>()==null)button.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
  if(button.GetComponent<UIActionWidth>()==null)button.gameObject.AddComponent<UIActionWidth>();
  var group=button.transform.parent.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
  if(group!=null){group.childAlignment=TextAnchor.MiddleLeft;group.childForceExpandWidth=false;group.childControlWidth=true;group.spacing=16;}
  else {
   var rect=(RectTransform)button.transform;var min=rect.anchorMin;var max=rect.anchorMax;min.x=max.x=0;rect.anchorMin=min;rect.anchorMax=max;
   rect.pivot=new Vector2(0,rect.pivot.y);rect.anchoredPosition=new Vector2(0,rect.anchoredPosition.y);
  }
 }
 static void Alignment() {
  var session=UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
  var menu=UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();
  var cc=UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
  var ending=UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();
  var quiz=UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
  var lecture=UnityEngine.Object.FindFirstObjectByType<LectureSubtitlePresenter>();
  var director=UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
  foreach(var root in new[]{Ref<GameObject>(session,"sessionPanel"),Ref<GameObject>(menu,"panel"),ending.Panel,ending.CompletionPanel,quiz.Panel,cc.InformationPanel,cc.SubtitlePanel,Ref<GameObject>(lecture,"panel"),Ref<GameObject>(director,"dialoguePanel"),Ref<GameObject>(director,"innerThoughtPanel")})
   foreach(var text in root.GetComponentsInChildren<TMP_Text>(true))if(text.GetComponentInParent<UnityEngine.UI.Button>()==null)text.horizontalAlignment=HorizontalAlignmentOptions.Left;
  foreach(var field in new[]{"primaryButton","endButton"})Compact(Ref<UnityEngine.UI.Button>(session,field));
  foreach(var field in new[]{"settingsButton","exitButton","restartSceneButton","resetViewButton","practiceButton","doneButton"})Compact(Ref<UnityEngine.UI.Button>(menu,field));
  foreach(var field in new[]{"nextButton","skipButton","endButton","reviewButton","restartButton","backButton","reviewNextButton"})Compact(Ref<UnityEngine.UI.Button>(ending,field));
  Compact(Ref<UnityEngine.UI.Button>(quiz,"nextButton"));Compact(Ref<UnityEngine.UI.Button>(cc,"nextButton"));
  Rect(Ref<UnityEngine.UI.Button>(cc,"nextButton").transform.parent,new Vector2(.05f,.035f),new Vector2(.95f,.13f));
  // Primary actions precede secondary actions, both aligned to the content's left edge.
  Ref<UnityEngine.UI.Button>(ending,"nextButton").transform.SetAsFirstSibling();
  Ref<UnityEngine.UI.Button>(ending,"reviewNextButton").transform.SetSiblingIndex(0);
  ActionButton(Ref<UnityEngine.UI.Button>(cc,"nextButton"),true);
 }
 public static void RunAlignment(){
  if(Application.isPlaying)throw new InvalidOperationException("Stop Play first");
  var scene=EditorSceneManager.GetActiveScene();
  if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new InvalidOperationException("Open ClassroomPrototype");
  System.IO.Directory.CreateDirectory("Temp/restore/Alignment");
  EditorSceneManager.SaveScene(scene,"Temp/restore/Alignment/ClassroomPrototype.unity",true);
  rounded=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Interface/RoundedPanel.png");border=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Interface/RoundedBorder.png");Alignment();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 }

 static void TranslucentPanels() {
  var cc=UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
  var session=UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
  var menu=UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();
  var ending=UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();
  var quiz=UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
  var director=UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
  var lecture=UnityEngine.Object.FindFirstObjectByType<LectureSubtitlePresenter>();
  var profile=Ref<ConversationPresentationProfile>(cc,"panelLayout");
  profile.choiceMin=new Vector2(.12f,.53f);profile.choiceMax=new Vector2(.88f,.97f);profile.panelOpacity=.84f;EditorUtility.SetDirty(profile);
  foreach(var root in new[]{Ref<GameObject>(session,"sessionPanel"),Ref<GameObject>(menu,"panel"),ending.Panel,ending.CompletionPanel,quiz.Panel,cc.InformationPanel,cc.SubtitlePanel,Ref<GameObject>(lecture,"panel"),Ref<GameObject>(director,"dialoguePanel"),Ref<GameObject>(director,"innerThoughtPanel")}) {
   var card=root.transform.Find("Card");
   var rootImage=root.GetComponent<UnityEngine.UI.Image>();
   if(rootImage!=null){var c=rootImage.color;c.a=card!=null&&card.GetComponent<UnityEngine.UI.Image>()!=null?0:.84f;rootImage.color=c;}
   if(card!=null){var im=card.GetComponent<UnityEngine.UI.Image>();if(im!=null){var c=im.color;c.a=.84f;im.color=c;}}
  }
 }
 public static void RunTranslucency(){
  if(Application.isPlaying)throw new InvalidOperationException("Stop Play first");
  var scene=EditorSceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new InvalidOperationException("Open ClassroomPrototype");
  System.IO.Directory.CreateDirectory("Temp/restore/Translucency");EditorSceneManager.SaveScene(scene,"Temp/restore/Translucency/ClassroomPrototype.unity",true);
  TranslucentPanels();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 }
 public static void Run(){
  if(Application.isPlaying)throw new Exception("Stop Play first");
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/ClassroomPrototype.unity");
  rounded=Rounded();border=Rounded(true);
  var cc=UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
  var choices=Ref<GameObject>(cc,"choices");var panel=Ref<GameObject>(cc,"informationPanel");
  var old=choices.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();if(old!=null)UnityEngine.Object.DestroyImmediate(old);
  var layout=choices.GetComponent<UnityEngine.UI.VerticalLayoutGroup>()??choices.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
  layout.spacing=16;layout.childControlWidth=layout.childControlHeight=layout.childForceExpandWidth=layout.childForceExpandHeight=true;
  Rect(choices.transform,new Vector2(.045f,.06f),new Vector2(.955f,.77f));
  Rect(Ref<TMP_Text>(cc,"informationHeading").transform,new Vector2(.045f,.80f),new Vector2(.955f,.97f));
  Round(panel.GetComponent<UnityEngine.UI.Image>());
  panel.GetComponent<UnityEngine.UI.Image>().color=Ink;
  foreach(var t in panel.GetComponentsInChildren<TMP_Text>(true))t.color=Cream;
  foreach(var b in choices.GetComponentsInChildren<UnityEngine.UI.Button>(true))Button(b);
  var profile=Ref<ConversationPresentationProfile>(cc,"panelLayout");profile.choiceMin=new Vector2(.02f,.08f);profile.choiceMax=new Vector2(.38f,.88f);EditorUtility.SetDirty(profile);
  var content=Ref<ExperienceUIContent>(cc,"presentation");content.chooseResponse="How do you respond?";EditorUtility.SetDirty(content);
  var quiz=UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
  var card=quiz.Panel.transform.Find("Card");card.GetComponent<UnityEngine.UI.Image>().color=Color.white;
  foreach(var t in card.GetComponentsInChildren<TMP_Text>(true))t.color=Ink;
  foreach(var b in Ref<GameObject>(quiz,"answers").GetComponentsInChildren<UnityEngine.UI.Button>(true))Button(b);
  AllScreens(cc);Alignment();TranslucentPanels();
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 }
}




