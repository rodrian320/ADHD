var view=UnityEngine.GameObject.Find("TreeReviewCamera").GetComponent<UnityEngine.Camera>();
view.farClipPlane=UnityEngine.GameObject.Find("Main Camera").GetComponent<UnityEngine.Camera>().farClipPlane;
