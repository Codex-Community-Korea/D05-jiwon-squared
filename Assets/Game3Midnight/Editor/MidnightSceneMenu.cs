using UnityEditor;
using UnityEditor.SceneManagement;
public static class MidnightSceneMenu {
 [MenuItem("EGO/Open Game3 Midnight")]
 static void Open(){
 if(!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
 EditorSceneManager.OpenScene("Assets/Scenes/Game3_midnight.unity");
 }
 [InitializeOnLoadMethod]
 static void Prepare(){EditorApplication.delayCall+=Bake;}
 [MenuItem("EGO/Game3/Create Scene UI")]
 static void Bake(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)return;
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(scene.path!="Assets/Scenes/Game3_midnight.unity"||scene.isDirty)return;
  var game=UnityEngine.Object.FindAnyObjectByType<MidnightPuzzle>();
  if(!game||game.gameObject.scene!=scene||UnityEngine.GameObject.Find("Game3 - Midnight UI"))return;
  game.BuildLayout();
  UnityEditor.EditorUtility.SetDirty(game);
  EditorSceneManager.MarkSceneDirty(scene);
  EditorSceneManager.SaveScene(scene);
  Selection.activeGameObject=UnityEngine.GameObject.Find("Game3 - Midnight UI");
 }
}
