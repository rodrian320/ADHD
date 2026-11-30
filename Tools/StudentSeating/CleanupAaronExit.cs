foreach(var n in new[]{"AaronStand","AaronWalk"}){var p="Assets/Screenshots/"+n+".png";System.IO.File.Copy(p,"Library/AaronExitBackup/"+n+".png",true);UnityEditor.AssetDatabase.DeleteAsset(p);}
