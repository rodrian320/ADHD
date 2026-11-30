foreach(var n in new[]{"Trees","TreesWindow"}){var p="Assets/Screenshots/"+n+".png";System.IO.File.Copy(p,"Library/TreeReplacementBackup/"+n+".png",true);UnityEditor.AssetDatabase.DeleteAsset(p);}
