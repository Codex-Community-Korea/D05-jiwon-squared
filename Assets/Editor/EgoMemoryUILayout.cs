using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace EGO.EditorSetup
{
    internal static class MemoryUILayout
    {
        private const string ScenePath = "Assets/Scenes/Game1_memory.unity";
        private const string SessionKey = "EGO.MemoryUILayout.Setup.v1";
        private static readonly Color Ink = new Color32(236, 243, 255, 255);
        private static readonly Color Night = new Color32(13, 20, 35, 255);
        private static readonly Color Accent = new Color32(42, 91, 166, 255);

        [InitializeOnLoadMethod]
        private static void QueueInitialSetup()
        {
            if (SessionState.GetBool(SessionKey, false) || Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    SceneManager.GetActiveScene().path != ScenePath) return;
                SessionState.SetBool(SessionKey, true);
                Setup();
            };
        }

        [MenuItem("EGO/Game1 - Set Up Memory UI")]
        private static void Setup()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Open Game1_memory in Edit Mode before running Game1 UI setup.");
                return;
            }

            bool wasDirty = scene.isDirty;
            bool changed = false;
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Set up Game1 Memory UI");

            var canvas = FindInScene<Canvas>(scene);
            if (canvas == null)
            {
                var go = Root(scene, "Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = .5f;
                changed = true;
            }
            if (FindInScene<EventSystem>(scene) == null)
            {
                var go = Root(scene, "EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                var module = go.GetComponent<InputSystemUIInputModule>();
                if (module.actionsAsset == null) module.AssignDefaultActions();
                changed = true;
            }
            if (!scene.GetRootGameObjects().Any(x => x.name == "MemoryGameManager"))
            {
                Root(scene, "MemoryGameManager");
                changed = true;
            }

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            var parent = canvas.transform;
            var bg = Child(parent, "Background", Vector2.zero, Vector2.one, out bool bgMade);
            if (bgMade)
            {
                var fill = Undo.AddComponent<Image>(bg.gameObject);
                fill.color = Night;
                fill.raycastTarget = false;
                bg.SetAsFirstSibling();
                changed = true;
            }
            AddLabel(parent, "TitleText", "MEMORY OVERRIDE", 76, .1f,.79f,.9f,.91f,font, ref changed);
            AddLabel(parent, "RoundText", "ROUND 1 / 4", 37, .2f,.72f,.8f,.79f,font, ref changed);
            AddLabel(parent, "StatusText", "Watch the colors, then repeat the sequence.", 33, .1f,.63f,.9f,.71f,font, ref changed);

            var colors = Child(parent, "ColorButtons", new Vector2(.34f,.28f), new Vector2(.66f,.61f), out bool gridMade);
            changed |= gridMade;
            AddButton(colors,"RedButton","RED",new Color32(204,67,82,255),0,.53f,.47f,1,font, ref changed);
            AddButton(colors,"BlueButton","BLUE",new Color32(56,113,212,255),.53f,.53f,1,1,font, ref changed);
            AddButton(colors,"GreenButton","GREEN",new Color32(39,141,104,255),0,0,.47f,.47f,font, ref changed);
            AddButton(colors,"PurpleButton","PURPLE",new Color32(122,72,198,255),.53f,0,1,.47f,font, ref changed);
            AddButton(parent,"StartButton","START",Accent,.41f,.13f,.59f,.22f,font, ref changed);

            var result = Child(parent,"ResultPanel",Vector2.zero,Vector2.one,out bool panelMade);
            if (panelMade)
            {
                Undo.AddComponent<Image>(result.gameObject).color = new Color32(12, 19, 32, 244);
                AddLabel(result,"ResultText","RESULT",66,.2f,.52f,.8f,.67f,font, ref changed);
                AddButton(result,"RetryButton","RETRY",Accent,.41f,.36f,.59f,.45f,font, ref changed);
                result.gameObject.SetActive(false);
                changed = true;
            }

            Undo.CollapseUndoOperations(undoGroup);
            if (!changed)
            {
                Debug.Log("[EGO] Game1 UI already present; no changes.");
                return;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = !wasDirty && EditorSceneManager.SaveScene(scene);
            Debug.Log(saved ? "[EGO] Game1 UI created and saved."
                            : "[EGO] Game1 UI created. Existing unsaved edits preserved; save with Ctrl+S.");
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var item = root.GetComponentInChildren<T>(true);
                if (item != null) return item;
            }
            return null;
        }

        private static GameObject Root(Scene scene, string name, params System.Type[] components)
        {
            var go = new GameObject(name, components);
            if (go.scene != scene) SceneManager.MoveGameObjectToScene(go, scene);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            return go;
        }

        private static RectTransform Child(Transform parent, string name, Vector2 min, Vector2 max, out bool made)
        {
            var existing = parent.Find(name) as RectTransform;
            if (existing != null)
            {
                made = false;
                return existing;
            }
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            made = true;
            return rt;
        }

        private static void AddLabel(Transform parent,string name,string caption,int size,float x0,float y0,float x1,float y1,
                                     TMP_FontAsset font,ref bool changed)
        {
            var rt=Child(parent,name,new Vector2(x0,y0),new Vector2(x1,y1),out bool made);
            if(!made) return;
            changed=true;
            if(font != null)
            {
                var label=Undo.AddComponent<TextMeshProUGUI>(rt.gameObject);
                label.font=font; label.text=caption; label.fontSize=size;
                label.color=Ink; label.alignment=TextAlignmentOptions.Center; label.raycastTarget=false;
            }
            else
            {
                var label=Undo.AddComponent<Text>(rt.gameObject);
                label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.text=caption; label.fontSize=size;
                label.color=Ink; label.alignment=TextAnchor.MiddleCenter; label.raycastTarget=false;
            }
        }

        private static void AddButton(Transform parent,string name,string caption,Color color,float x0,float y0,float x1,float y1,
                                      TMP_FontAsset font,ref bool changed)
        {
            var rt=Child(parent,name,new Vector2(x0,y0),new Vector2(x1,y1),out bool made);
            if(!made) return;
            changed=true;
            var image=Undo.AddComponent<Image>(rt.gameObject);
            image.color=color;
            var button=Undo.AddComponent<Button>(rt.gameObject);
            button.targetGraphic=image;
            var block=button.colors;
            block.highlightedColor=new Color(.92f,.96f,1);
            block.pressedColor=new Color(.64f,.68f,.75f);
            button.colors=block;
            AddLabel(rt,"Label",caption,38,0,0,1,1,font,ref changed);
        }
    }
}
