using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public sealed class EgoOpeningFlow : MonoBehaviour
{
    public enum Portrait { Ego, None, Commander }
    [Serializable] public sealed class Line
    {
        public string speaker;
        public Portrait portrait;
        [TextArea(2,5)] public string dialogue;
        public Line(string who,Portrait art,string text){speaker=who;portrait=art;dialogue=text;}
    }
    [Header("Editable dialogue")]
    public Line[] lines;
    [Tooltip("Leave blank to use the world map.")]
    public string nextScene="";
    [Header("Panels and Controls")]
    public GameObject titleScreen, dialogueScreen;
    public Button startButton, nextButton, backButton;
    public RawImage portrait;
    public Texture2D ego, commander;
    public Rect egoCrop=new Rect(.20f,.48f,.61f,.51f);
    public Rect commanderCrop=new Rect(.66f,.43f,.28f,.57f);
    public TMP_Text speakerText, dialogueText, nextText, countText;
    int step;
    EgoStoryOverlay.Line[] scriptLines;
    RawImage dialogueWear;
    Graphic dialogueBacking;
    TMP_Text consoleStatus;

    void ApplyTerminalChannel(bool egoChannel)
    {
        if(dialogueBacking)dialogueBacking.color=egoChannel?new Color32(9,18,27,255):new Color32(27,25,28,255);
        EgoTerminalSkin.Surface(dialogueWear,egoChannel);
        EgoTerminalSkin.Tint(dialogueWear,egoChannel?EgoTerminalSkin.Steel:EgoTerminalSkin.Copper);
        if(consoleStatus)
        {
            consoleStatus.text=egoChannel?"EGO  //  시민 감시 방송":"저항군  //  비인가 무전";
            consoleStatus.color=egoChannel?new Color32(156,212,224,255):new Color32(236,194,143,255);
        }
    }
    int LineCount => scriptLines!=null?scriptLines.Length:(lines?.Length??0);
    string Destination => string.IsNullOrWhiteSpace(nextScene)?(EgoWorldMap.Available?EgoWorldMap.SceneName:"Game1_memory"):nextScene;
    bool NextAvailable => Application.CanStreamedLevelBeLoaded(Destination);
    void Awake()
    {
        startButton.onClick.AddListener(Begin);
        nextButton.onClick.AddListener(Advance);
        backButton.onClick.AddListener(ReturnToTitle);
        foreach(var node in dialogueScreen.GetComponentsInChildren<RectTransform>(true))
        {
            if(node.name=="Dialogue Frame")dialogueWear=EgoTerminalSkin.Edge(node,EgoTerminalSkin.Copper);
            else if(node.name=="Dialogue Backplate")dialogueBacking=node.GetComponent<Graphic>();
            else if(node.name=="Console Status")consoleStatus=node.GetComponent<TMP_Text>();
        }
        EgoTerminalSkin.Edge(nextButton.transform as RectTransform,EgoTerminalSkin.Steel,false,.63f);
        EgoTerminalSkin.Edge(backButton.transform as RectTransform,EgoTerminalSkin.Steel,false,.57f);
        ReturnToTitle();
    }
    void Update()
    {
        if(Keyboard.current!=null&&Keyboard.current.enterKey.wasPressedThisFrame&&titleScreen.activeSelf&&
            (UnityEngine.EventSystems.EventSystem.current==null||UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject==null))Begin();
    }
    public void ReturnToTitle(){step=0;dialogueScreen.SetActive(false);titleScreen.SetActive(true);}
    public void Begin()
    {
        scriptLines=EgoStoryOverlay.FindChapter("MainMenu")?.lines;
        if(LineCount==0)return;
        EgoWorldMap.ResetAfterCompletedEnding();
        step=0;titleScreen.SetActive(false);dialogueScreen.SetActive(true);ShowLine();
    }
    public void Advance()
    {
        if(!dialogueScreen.activeSelf)return;
        if(step+1<LineCount){++step;ShowLine();}
        else if(NextAvailable)SceneManager.LoadScene(Destination);
    }
    void ShowLine()
    {
        if(scriptLines!=null)
        {
            var scripted=scriptLines[step];
            speakerText.text=scripted.speaker;
            ApplyTerminalChannel(scripted.speaker=="EGO AI");
            speakerText.color=scripted.speaker=="EGO AI"?new Color32(255,123,112,255):new Color32(243,203,145,255);
            dialogueText.richText=false;dialogueText.text=scripted.text;
            portrait.enabled=EgoStoryOverlay.TryPortrait(scripted.speaker,out var image,out var uv);
            portrait.texture=image;portrait.uvRect=uv;
            ShowNavigation();
            return;
        }
        var line=lines[step];bool isAI=line.portrait==Portrait.Ego;
        ApplyTerminalChannel(isAI);
        speakerText.text=line.speaker;speakerText.color=isAI?new Color32(255,123,112,255):new Color32(243,203,145,255);
        dialogueText.text=line.dialogue;
        portrait.texture=isAI?ego:line.portrait==Portrait.Commander?commander:null;
        portrait.uvRect=isAI?egoCrop:commanderCrop;
        portrait.enabled=portrait.texture!=null;
        ShowNavigation();
    }
    void ShowNavigation()
    {
        countText.text=(step+1).ToString("00")+" / "+LineCount.ToString("00");
        bool last=step+1==LineCount;
        nextButton.interactable=!last||NextAvailable;
        nextText.text=last?(NextAvailable?(Destination==EgoWorldMap.SceneName?"도시 지도  >":"첫 임무  >"):"브리핑 완료"):"다음  >";
    }
}