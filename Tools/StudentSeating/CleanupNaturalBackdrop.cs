System.IO.File.Copy("Assets/Screenshots/NaturalBackdrop.png","Library/ForestMountainBackup/After.png",true);
UnityEditor.AssetDatabase.DeleteAsset("Assets/Screenshots/NaturalBackdrop.png");
return UnityEditor.ShaderUtil.GetShaderMessages(UnityEngine.Shader.Find("Classroom/Comic Look")).Select(m=>m.message).ToArray();
