using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System;

public class MidnightPuzzle : MonoBehaviour {
 public Texture2D wall,clock,pawn,curse,release,card;
 public TMP_FontAsset body,title;
 Texture2D lockedSeal;
 readonly int[] moves={3,-2,5,-4,1,6,4,-3}, goals={1,2,3,6}, traps={4,8,10};
 readonly List<int> plan=new List<int>();
 readonly HashSet<int> found=new HashSet<int>();
 [SerializeField] RectTransform root,token;
 [SerializeField] TMP_Text timer,status,count;
 [SerializeField] RawImage[] hand=new RawImage[8], seals=new RawImage[12];
 [SerializeField] TMP_Text[] slots=new TMP_Text[6];
 [SerializeField] GameObject modal;
 [SerializeField] TMP_Text headline,detail,action;
 enum Mode {Intro,Plan,Run,Failed,Won,Over}
 Mode mode;
 double end;
 Color gold=new Color32(246,202,132,255), mint=new Color32(91,255,206,255), red=new Color32(255,90,77,255);
 RectTransform Box(string id,float x,float y,float w,float h,Transform parent=null){
  var r=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
  r.SetParent(parent?parent:root,false);
  r.anchoredPosition=new Vector2(x-960,540-y); r.sizeDelta=new Vector2(w,h); return r;
 }
 RawImage Pic(Texture2D t,float x,float y,float w,float h,Color color){
  var i=Box(t?t.name:"Panel",x,y,w,h).gameObject.AddComponent<RawImage>();
  i.texture=t;i.color=color;i.raycastTarget=false;return i;
 }
 TMP_Text Label(string s,float x,float y,float w,float h,int size,Color c,bool header=false){
  var t=Box(s,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
  t.font=header?title:body;t.text=s;t.fontSize=size;t.color=c;t.alignment=TextAlignmentOptions.Center;
  t.raycastTarget=false;return t;
 }
 [SerializeField] List<Button> buttons=new List<Button>();
 void Click(Graphic g){
  g.raycastTarget=true;
  var b=g.gameObject.AddComponent<Button>();b.targetGraphic=g;buttons.Add(b);
  b.navigation=new Navigation{mode=Navigation.Mode.None};
 }
 TMP_Text Key(string s,float x,float y,float w,Color c){
  Click(Pic(null,x,y,w,74,c));
  return Label(s,x,y,w,70,30,Color.black);
 }
 Vector2 Point(float n,float radius=262){
  float a=n*Mathf.PI/6;return new Vector2(475+radius*Mathf.Sin(a),595-radius*Mathf.Cos(a));
 }
 string Command(int i)=> (moves[i]>0?"시계":"반시계")+" "+Math.Abs(moves[i]);
 [SerializeField] RectTransform board;
 void Awake(){
  if(!token)BuildLayout();
  lockedSeal=Resources.Load<Texture2D>("Game3LockedSeal");
  ResetSeals();
  if(!EventSystem.current && !FindAnyObjectByType<EventSystem>())new GameObject("Game3 Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
  sound=gameObject.AddComponent<AudioSource>();
  sound.spatialBlend=0;
  tick=Tone(1060,.085f);bell=Tone(660,.52f);bass=Tone(84,.45f);
  for(int i=0;i<8;i++){
   int j=i;
   buttons[i].onClick.AddListener(()=>{if(mode!=Mode.Plan)return;
    if(!plan.Remove(j)&&plan.Count<6)plan.Add(j);Refresh();});
  }
  for(int i=0;i<6;i++){
   int j=i;
   buttons[8+i].onClick.AddListener(()=>{if(mode==Mode.Plan&&j<plan.Count){plan.RemoveAt(j);Refresh();}});
  }
  buttons[14].onClick.AddListener(()=>{if(mode==Mode.Plan){plan.Clear();Refresh();}});
  buttons[15].onClick.AddListener(()=>{if(mode==Mode.Plan&&plan.Count==6&&Time.unscaledTimeAsDouble<end)StartCoroutine(Run());});
  buttons[16].onClick.AddListener(Continue);
  modal.SetActive(true);
 }
 void Group(string label){root=Box(label,960,540,1920,1080,board);}
 public void BuildLayout(){
  if(board)return;

  var canvas=new GameObject("Game3 - Midnight UI",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
  canvas.renderMode=RenderMode.ScreenSpaceOverlay;root=(RectTransform)canvas.transform;
  var scale=canvas.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
  scale.referenceResolution=new Vector2(1920,1080);scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
  board=root;Group("00 Background");
  Pic(null,960,540,8000,8000,Color.black);
  Pic(wall,960,540,1920,1080,Color.white*.85f);
  Color dark=new Color32(16,17,18,246);
  Group("01 Header");
  Pic(null,960,81,1820,104,dark);
  Label("03    /    CURSE OF MIDNIGHT",535,81,950,94,53,gold,true);
  root=board;timer=Label("03:00",1670,81,350,95,62,mint,true);
  timer.name="Countdown";Group("02 Clock");
  Pic(clock,475,595,846,846,Color.white);
  for(int i=0;i<12;i++){
   var p=Point(i,334);Label((i==0?12:i).ToString(),p.x,p.y,66,55,38,gold);
   p=Point(i);
   if(Array.IndexOf(goals,i)>=0)seals[i]=Pic(release,p.x,p.y,70,70,Color.white);
   if(Array.IndexOf(traps,i)>=0)Pic(curse,p.x,p.y,70,70,Color.white);
  }
  Group("03 Lap Meter");
  Pic(null,475,595,235,102,new Color(0,0,0,.89f));
  lap=Label("",475,595,230,100,30,gold);
  for(int j=0;j<12;j++){
   var pos=Point(j,203);
   marks[j]=Pic(null,pos.x,pos.y,8,19,Color.gray);
   marks[j].rectTransform.localRotation=Quaternion.Euler(0,0,-30*j);
  }
  token=Pic(pawn,475,333,94,94,Color.white).rectTransform;
  Group("04 Commands");
  Pic(null,1400,595,936,846,dark);
  count=Label("",1400,235,880,68,38,mint);
  Label("해방 4곳을 거쳐 한 바퀴를 채우세요. 합계 +12 또는 -12\n붉은 눈에 도착하면 실패합니다. 지나가는 칸은 안전합니다.",1400,330,900,110,29,Color.white);
  for(int i=0;i<8;i++){
   int x=1085+i%4*210,y=487+i/4*194;
   var container=root; root=Box("Card "+(i+1)+"  "+Command(i),960,540,1920,1080);
   hand[i]=Pic(card,x,y,152,191,Color.white);
   Click(hand[i]);
   Label(moves[i]>0?"시계":"반시계",x,y-32,140,54,28,gold);
   Label(moves[i].ToString("+0;-0"),x,y+24,140,74,48,Color.white);root=container;
  }
  Group("05 Sequence");
  status=Label("",1400,803,880,52,27,gold);
  for(int i=0;i<6;i++){
   int j=i;int x=1045+142*i;
   Click(Pic(null,x,866,134,62,new Color32(53,54,52,255)));
   slots[i]=Label("",x,866,134,60,23,mint);
  }
  Group("06 Buttons");
  Key("선택 초기화",1160,954,376,gold);
  Key("실행",1608,954,430,mint);
  root=board;var shade=Pic(null,960,540,1920,1080,new Color(0,0,0,.82f));shade.raycastTarget=true;modal=shade.gameObject;
  modal.name="07 Popup";root=shade.rectTransform;
  Pic(null,960,540,1100,520,gold);Pic(null,960,540,1094,514,dark);
  headline=Label("",960,390,1000,100,54,gold);
  detail=Label("",960,534,1040,180,32,Color.white);
  action=Key("",960,695,440,mint);
  timer.transform.SetAsLastSibling();
  count.name="Progress";status.name="Hint";lap.name="Lap";token.name="Player";
  for(int i=0;i<6;i++)slots[i].name="Slot "+(i+1);
  for(int i=0;i<12;i++)marks[i].name="Tick "+i;
  headline.name="Heading";detail.name="Instructions";action.name="Action";
  Refresh();
  Show(Mode.Intro,"자정의 저주","3분 안에 카드 6장을 순서대로 선택하고 실행하세요.\n해방 4곳을 거쳐 한 바퀴 돌아 12시로 귀환하세요.\n이동 합계는 +12 또는 -12입니다. 실패해도 시간은 흐릅니다.","시작");modal.SetActive(false);
 }
 void Show(Mode m,string a,string b,string c){
  mode=m;headline.text=a;detail.text=b;action.text=c;
  headline.color=m==Mode.Won?mint:(m==Mode.Failed||m==Mode.Over?red:gold);
  modal.SetActive(true);
 }
 public void BeginFromBriefing(){if(mode==Mode.Intro)Continue();}
 void Continue(){
  if(mode==Mode.Won){EgoWorldMap.ReturnToMap("Game4_blackout");return;}
  if(mode==Mode.Intro||mode==Mode.Over)end=Time.unscaledTimeAsDouble+180;
  mode=Mode.Plan;modal.SetActive(false);plan.Clear();found.Clear();Move(0);token.localScale=Vector3.one;
  ResetSeals();
  Refresh();
 }
 void Move(float n){var p=Point(n);token.anchoredPosition=new Vector2(p.x-960,540-p.y);}
 void ResetSeals(){
  foreach(var seal in seals){
   if(!seal)continue;
   seal.texture=lockedSeal?lockedSeal:release;
   seal.color=lockedSeal?Color.white:gold;
  }
 }
 static int Landing(int position,int delta)=>((position+delta)%12+12)%12;
 static bool IsTrap(int position,int[] traps)=>Array.IndexOf(traps,position)>=0;
 static int PreviewLiberations(List<int> plan,int[] moves,int[] goals,int[] traps){
  int position=0,tally=0,visited=0;
  foreach(int index in plan){
   position=Landing(position,moves[index]);
   if(IsTrap(position,traps))break;
   int bit=1<<position;
   if((visited&bit)==0 && Array.IndexOf(goals,position)>=0){visited|=bit;tally++;}
  }
  return tally;
 }
 void SetLiberationCount(bool preview,int value){
  count.text=(preview?"예상 해방":"실제 해방")+"   "+value+" / "+goals.Length+"        |        명령   "+plan.Count+" / "+slots.Length;
 }
 void Refresh(){
  int sum=0;foreach(int i in plan)sum+=moves[i];Progress(sum);
  SetLiberationCount(true,PreviewLiberations(plan,moves,goals,traps));
  for(int i=0;i<8;i++)hand[i].color=plan.Contains(i)?mint:Color.white;
  for(int i=0;i<6;i++){slots[i].text=i<plan.Count?Command(plan[i]):(i+1).ToString();slots[i].color=i<plan.Count?mint:Color.gray;}
  status.text=plan.Count==6?"경로를 확인하고 실행하세요":"카드 6장을 선택하세요. 선택한 카드나 순서 칸을 누르면 취소됩니다.";
 }
 void Update(){
  if(mode==Mode.Intro||mode==Mode.Over||mode==Mode.Won)return;
  double left=end-Time.unscaledTimeAsDouble;int t=Math.Max(0,(int)Math.Ceiling(left));
  timer.text=$"{t/60:00}:{t%60:00}";
  timer.color=t>30?mint:Color.Lerp(red,Color.white,.35f+.35f*Mathf.Sin(Time.unscaledTime*9));
  if(left<=0){StopAllCoroutines();Fail("자정입니다. 시민의 시간 사용 권한을 회수합니다.");}
 }
 [SerializeField] TMP_Text lap;
 [SerializeField] RawImage[] marks=new RawImage[12];
 AudioSource sound;
 AudioClip tick,bell,bass;
 AudioClip Tone(float hz,float length){
  float[] data=new float[(int)(44100*length)];
  for(int i=0;i<data.Length;i++){
   float t=i/44100f,a=t*hz*2*Mathf.PI;
   data[i]=.28f*Mathf.Min(1,t*500)*Mathf.Exp(-7*t/length)*(Mathf.Sin(a)+.4f*Mathf.Sin(a*2.71f));
  }
  var clip=AudioClip.Create("Midnight",data.Length,1,44100,false);clip.SetData(data,0);return clip;
 }
 void OnDestroy(){Destroy(tick);Destroy(bell);Destroy(bass);}
 void Progress(int sum){
  lap.text=(mode==Mode.Run?"현재":"예정")+" 합계\n"+sum.ToString("+0;-0;0")+" / 12";
  lap.color=Math.Abs(sum)==12?mint:Math.Abs(sum)>12?red:gold;
  for(int step=1;step<=12;step++)marks[sum<0?(12-step)%12:step%12].color=step<=Math.Abs(sum)?lap.color:Color.gray;
 }
 IEnumerator Run(){
  mode=Mode.Run;int sum=0;Progress(0);
  SetLiberationCount(false,found.Count);
  for(int k=0;k<6;k++){
   int d=moves[plan[k]],dir=Math.Sign(d),dest=Landing(sum,d);
   bool danger=IsTrap(dest,traps);
   slots[k].color=gold;status.text=$"실행 중   {k+1} / 6     {Command(plan[k])}";
   sound.PlayOneShot(bass);
   yield return new WaitForSecondsRealtime(.18f);
   for(int j=1;j<=Math.Abs(d);j++){
    bool last=j==Math.Abs(d);
    float duration=last?(danger||k==5?.68f:.42f):.19f;
    for(float u=0;u<1;u+=Time.unscaledDeltaTime/duration){
     Move(sum+dir*Mathf.SmoothStep(0,1,u));
     token.localScale=Vector3.one*(1+(last?.26f:.1f)*Mathf.Sin(u*Mathf.PI));
     if(last&&danger)slots[k].color=Color.Lerp(gold,red,u);
     yield return null;
    }
    if(Time.unscaledTimeAsDouble>=end)yield break;
    sum+=dir;Move(sum);Progress(sum);token.localScale=Vector3.one;
    sound.PlayOneShot(tick);
   }
   if(danger){sound.PlayOneShot(bass,1.6f);Fail($"{dest}시 저주 지점에 도착했습니다. EGO가 이동을 차단했습니다.");yield break;}
   if(seals[dest]&&found.Add(dest)){
    seals[dest].texture=release;
    seals[dest].color=Color.white;
    sound.PlayOneShot(bell);
    EgoWorldMap.MarkLiberated(2);
   }
   slots[k].color=mint;
   SetLiberationCount(false,found.Count);
   if(k<5)yield return new WaitForSecondsRealtime(.23f);
  }
  if(Math.Abs(sum)==12&&found.Count==4){
   sound.PlayOneShot(bell);
   Show(Mode.Won,"EGO의 시계가 멎었다","네 봉인이 모두 풀렸다.\n이 도시의 내일은 더 이상 EGO가 정하지 않는다.\n다음 신호: 연결의 도시.",EgoWorldMap.Available?"도시 지도로":"연결의 도시로");
  }else Fail(Math.Abs(sum)!=12?"시계의 한 바퀴가 닫히지 않았습니다. 이동 합계를 +12 또는 -12로 맞추세요.":$"아직 봉인 {goals.Length-found.Count}개가 잠겨 있습니다.");
 }
 void Fail(string reason){
  mode=Mode.Over;
  if(!EgoStoryOverlay.ShowFailure(gameObject.scene))
   Show(Mode.Over,"EGO / 이동 통제 유지",reason,"다시 접속");
 }
}

