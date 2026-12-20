using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BlackoutSimulation;

public sealed class BlackoutController : MonoBehaviour
{
    [Header("Console UI")]
    public TMP_Text clock, ego, notice, safety, charge, batteryLabel, sendLabel, resultTitle, report, endingLabel;
    public TMP_Text[] facility=new TMP_Text[3], load=new TMP_Text[2];
    public RawImage[] facilityIcon=new RawImage[3];
    public Texture2D[] poweredArt=new Texture2D[3], darkArt=new Texture2D[3];
    public RawImage cityRestored, signalNoise;
    public Image[] circuitFill=new Image[2];
    public Image safetyFill, chargeFill, sendFill;
    public Button[] routes=new Button[9];
    public Button battery, start, ending, send;
    public GameObject intro, result;
    [Header("Ending connections (optional until the ending is ready)")]
    public UnityEvent onRestorationContinue=new UnityEvent(), onFailureContinue=new UnityEvent();
    [Tooltip("Leave blank until the shared ending scene is ready.")]
    public string completedEndingScene="", failedEndingScene="";

    public readonly Color mint=new Color32(112,239,196,255), amber=new Color32(249,196,111,255),
        red=new Color32(255,110,98,255), pale=new Color32(214,223,223,255),
        steel=new Color32(43,58,61,255), off=new Color32(57,57,55,255);
    BlackoutSimulation sim=new BlackoutSimulation();
    float restore;
    bool resultShown, keyboardHeld;
    string lastVoice="";
    RawImage warningFinish;
    AudioSource speaker;
    AudioClip ping, alarm, lift;

    void Awake()
    {
        warningFinish=EgoTerminalSkin.Edge(notice.transform.parent as RectTransform,EgoTerminalSkin.Steel,false,.58f);
        speaker=gameObject.AddComponent<AudioSource>();
        ping=Tone(495,.14f);alarm=Tone(152,.27f);lift=Tone(750,.7f);
        for(int i=0;i<routes.Length;i++){int n=i;routes[i].onClick.AddListener(()=>SelectRoute(n/3,n%3));}
        battery.onClick.AddListener(()=>{sim.Boost();Sound(lift);Render();});
        start.onClick.AddListener(BeginFromBriefing);
        ending.onClick.AddListener(ContinueEnding);
        result.SetActive(false);intro.SetActive(true);Render();
    }
    public void BeginFromBriefing()
    {
        if(sim.Status!=State.Ready)return;
        sim.Start();intro.SetActive(false);Sound(ping);Render();
    }
    void SelectRoute(int f,int next){if(sim.RouteOf(f)==next)return;sim.Route(f,next);Sound(ping);Render();}
    public void PressSignal(){sim.BeginHold();}
    public void ReleaseSignal(){sim.EndHold();}
    void OnApplicationFocus(bool focus){if(!focus){keyboardHeld=false;ReleaseSignal();}}
    void Update()
    {
        var keyboard=Keyboard.current;
        if(keyboard!=null && sim.Status==State.Playing)
        {
            bool held=keyboard.spaceKey.isPressed;
            if(held&&!keyboardHeld)PressSignal();
            if(!held&&keyboardHeld)ReleaseSignal();
            keyboardHeld=held;
        }
        bool live=sim.Status==State.Playing;
        if(live)sim.Advance(Time.unscaledDeltaTime);
        if(live||sim.Status==State.Restored||!resultShown)Render();
        if(sim.Status==State.Restored)
        {
            restore=Mathf.Min(1,restore+Time.unscaledDeltaTime/2.1f);
            var rt=cityRestored.rectTransform;
            var rect=rt.sizeDelta; rect.x=rt.parent.GetComponent<RectTransform>().rect.width*restore;rt.sizeDelta=rect;
            cityRestored.uvRect=new Rect(0,.15f,restore,.56f);
            if(restore>=1 && !resultShown)ShowResult();
        }
        else if(!resultShown && (sim.Status==State.HospitalLost||sim.Status==State.TimedOut))ShowResult();
    }
    void Render()
    {
        var state=sim.Status;
        bool playing=state==State.Playing;
        double t=sim.Elapsed;
        clock.text=ClockText(sim.Remaining);
        clock.color=sim.Remaining<=8?red:amber;
        for(int i=0;i<3;i++)
        {
            bool on=sim.Powered(i);
            var image=on?poweredArt[i]:darkArt[i];
            if(facilityIcon[i].texture!=image)facilityIcon[i].texture=image;
            string line=sim.RouteOf(i)==A?"A 회선":sim.RouteOf(i)==B?"B 회선":"전원 차단";
            string stateText=on?(i==Hospital?"생명 유지":i==Shelter?"조명 가동":sim.CanSend?"송출 준비":"충전 연결"):"전원 차단";
            facility[i].text=sim.Demand(i)+" kW  /  "+(on?line+" · "+stateText:stateText);
            facility[i].color=on?mint:red;
            for(int j=0;j<3;j++)
            {
                var b=routes[i*3+j];b.interactable=playing;
                bool selected=sim.RouteOf(i)==j;
                b.image.color=selected?(j==Off?new Color32(243,103,91,255):new Color32(142,255,214,255)):new Color32(136,144,143,255);
                b.GetComponentInChildren<TMP_Text>().color=selected?Color.white:pale;
            }
        }
        string overload="";
        for(int i=0;i<2;i++)
        {
            bool danger=sim.IsOverloaded(i)&&playing;
            string tag=i==A?"A":"B";
            load[i].text="회선 "+tag+"    "+sim.Load(i)+" / "+sim.Capacity(i)+" kW"+(danger?"   ·   "+sim.UntilTrip(i).ToString("0.0")+"초 후 차단":"");
            load[i].color=danger?red:pale;
            Bar(circuitFill[i],(float)sim.Load(i)/sim.Capacity(i),danger?red:mint);
            if(danger){if(overload.Length>0)overload+="    |    ";overload+="회선 "+tag+" 과부하 · "+sim.UntilTrip(i).ToString("0.0")+"초";}
        }
        int score=sim.SafetyScore;
        safety.text="대피소 안전도  "+score+"%";
        Bar(safetyFill,score/100f,score<50?red:mint);
        int charged=sim.Charge>=ChargeTime?100:(int)(sim.Charge/ChargeTime*100);
        charge.text="방송탑 충전  "+charged+"%";
        Bar(chargeFill,charged/100f,mint);
        Bar(sendFill,(float)(sim.Sent/SendTime),mint);
        send.interactable=sim.CanSend;
        send.image.color=sim.CanSend?Color.white:new Color32(133,164,154,255);
        sendLabel.text=state==State.Restored?"송출 완료":sim.Holding?"송출 중  "+Math.Max(0,SendTime-sim.Sent).ToString("0.0")+"초":
            sim.CanSend?"3초간 누르기  /  신호 송출":"제어권 반환 신호   /   대기";
        battery.interactable=playing&&!sim.BatteryUsed;
        batteryLabel.text=sim.BatteryLeft>0?"배터리 가동  "+sim.BatteryLeft.ToString("0.0")+"초":
            sim.BatteryUsed?"배터리 소진":"비상 배터리 ×1  /  +30 kW";
        string voice=state==State.Restored?"제어권… 반환… 오류…":state==State.Ready?"주 전력망 차단 완료. 인간에게 전력 관리 능력이 있다고 생각하나?":
            !playing?"도시 통제권 유지.":sim.Holding?"강제 송출 감지. 연결 차단 시도 중…":
            sim.CanSend?"경고. 제어권 탈취 시도 감지.":sim.CurrentCrisis.Voice;
        if(lastVoice!=voice){lastVoice=voice;ego.text="EGO  /  "+voice;if(playing)Sound(alarm);}
        var upcoming=sim.NextCrisis;
        bool warning=playing&&upcoming!=null&&upcoming.At-t<=WarningTime;
        var current=sim.CurrentCrisis;
        bool surge=playing&&sim.CrisisIndex>0&&t-current.At<2.3;
        notice.color=overload.Length>0?red:warning||surge?amber:mint;
        float railOpacity=overload.Length>0?.76f+.20f*Mathf.Sin(Time.unscaledTime*4f):warning||surge?.82f:.55f;
        EgoTerminalSkin.Tint(warningFinish,overload.Length>0?EgoTerminalSkin.Warning:warning||surge?EgoTerminalSkin.Copper:EgoTerminalSkin.Steel,railOpacity);
        notice.text=overload.Length>0?overload:!playing?"비상 전력 배분 제어":
            sim.CanSend?$"충전 완료 · 버튼 또는 스페이스바를 {SendTime:0}초간 누르세요.":
            warning?$"{Math.Ceiling(upcoming.At-t)}초 후 · {upcoming.Alert}   |   A {upcoming.CapacityA} / B {upcoming.CapacityB} kW":
            surge?$"위기 {sim.CrisisIndex}/{CrisisCount} · {current.Alert}":
            !sim.Powered(Tower)?"방송탑 전원 차단 · 충전 중단":
            $"병원 전력 유지 · 방송탑 충전 {sim.Charge:0}/{ChargeTime:0}초";
        bool disturb=playing&&(sim.Holding||overload.Length>0||surge);
        var shade=signalNoise.color;shade.a=disturb?0.04f+0.15f*Mathf.Pow(Mathf.Sin(Time.unscaledTime*17f),2):0;signalNoise.color=shade;
    }
    static void Bar(Image image,float value,Color color){image.fillAmount=Mathf.Clamp01(value);image.color=color;}
    void ShowResult()
    {
        resultShown=true;bool won=sim.Status==State.Restored;
        if(!won && EgoStoryOverlay.ShowFailure(gameObject.scene)){Sound(alarm);return;}
        resultTitle.text=won?"제어권 반환 완료":sim.Status==State.HospitalLost?"EGO / 생명 유지 차단":"EGO / 도시 재봉쇄";
        resultTitle.color=won?mint:red;
        report.text=won?$"도시의 불빛이 돌아왔다.  /  최종 등급 {sim.Grade}\n병원 생명 유지  ·  시민 구조율 {sim.SafetyScore}%\n송출 성공  ·  배터리 {(sim.BatteryUsed?"사용":"미사용")}":
            sim.Status==State.HospitalLost?"중앙 병원의 전력이 끊겼다.\nEGO가 연결의 도시를 다시 장악했다.":"비상 발전기가 정지했다.\n제어권 반환 신호는 도시에 닿지 못했다.";
        if(won){PlayerPrefs.SetInt("Game4Cleared",1);PlayerPrefs.SetInt("BlackoutShelterSafety",sim.SafetyScore);EgoWorldMap.MarkLiberated(3);PlayerPrefs.Save();}
        ending.gameObject.SetActive(HasEnding(won));
        endingLabel.text=won?"계속":"기록 확인";
        result.SetActive(true);Sound(won?lift:alarm);
    }
    bool HasEnding(bool won)=>HasListener(won?onRestorationContinue:onFailureContinue)||
        !string.IsNullOrEmpty(won?completedEndingScene:failedEndingScene)&&Application.CanStreamedLevelBeLoaded(won?completedEndingScene:failedEndingScene);
    static bool HasListener(UnityEvent action)
    {
        for(int i=0;i<action.GetPersistentEventCount();i++)
            if(action.GetPersistentTarget(i)&&!string.IsNullOrEmpty(action.GetPersistentMethodName(i))&&action.GetPersistentListenerState(i)!=UnityEventCallState.Off)return true;
        return false;
    }
    void ContinueEnding()
    {
        bool won=sim.Status==State.Restored;
        var hook=won?onRestorationContinue:onFailureContinue;
        string scene=won?completedEndingScene:failedEndingScene;
        if(HasListener(hook)){ending.interactable=false;hook.Invoke();}
        else if(!string.IsNullOrEmpty(scene)&&Application.CanStreamedLevelBeLoaded(scene))SceneManager.LoadScene(scene);
    }
    void Sound(AudioClip clip){if(speaker&&clip)speaker.PlayOneShot(clip,.38f);}
    static AudioClip Tone(float hz,float length)
    {
        var data=new float[(int)(22050*length)];
        for(int i=0;i<data.Length;i++){float x=i/22050f;data[i]=.22f*Mathf.Sin(6.283185f*hz*x)*Mathf.Min(x*180,1)*Mathf.Exp(-8*x/length);}
        var clip=AudioClip.Create("Blackout tone",data.Length,1,22050,false);clip.SetData(data,0);return clip;
    }
    void OnDestroy(){if(ping)Destroy(ping);if(alarm)Destroy(alarm);if(lift)Destroy(lift);}
}