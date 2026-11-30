var p=UnityEngine.Object.FindFirstObjectByType<ClassroomPrototype.AaronConversationPose>(UnityEngine.FindObjectsInactive.Include);
return p.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true).Select(m=>new{name=m.name,type=m.GetType().Name}).ToArray();
