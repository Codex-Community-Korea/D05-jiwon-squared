using System;

public sealed class BlackoutSimulation
{
    public enum State { Ready, Playing, Restored, HospitalLost, TimedOut }
    public const int Hospital=0, Shelter=1, Tower=2, A=0, B=1, Off=2;
    public const double Limit=90, TripTime=4, BatteryTime=8, ChargeTime=76, SendTime=3, WarningTime=5;
    public const int BatteryBoost=30;

    public sealed class GridPhase
    {
        public readonly double At;
        public readonly int CapacityA,CapacityB,TowerDemand,ShelterDemand;
        public readonly string Alert,Voice;
        public GridPhase(double at,int a,int b,int tower,int shelter,string alert,string voice)
        {At=at;CapacityA=a;CapacityB=b;TowerDemand=tower;ShelterDemand=shelter;Alert=alert;Voice=voice;}
    }

    static readonly GridPhase[] Phases={
        new GridPhase(0,70,60,35,20,"비상 발전기 연결","발전기가 멈출 때까지 버틸 수 있겠습니까?"),
        new GridPhase(8,55,65,35,20,"A 회선 전압 강하","첫 번째 회선의 공급을 줄입니다."),
        new GridPhase(18,70,45,42,20,"B 회선 출력 제한","같은 선택이 이번에도 통할까요?"),
        new GridPhase(28,55,72,45,22,"대피소·방송탑 수요 급증","대피소의 문은 아직 열려 있습니다."),
        new GridPhase(39,80,43,46,22,"B 회선 차단 직전","병원과 송신탑. 어느 쪽부터 옮기겠습니까?"),
        new GridPhase(50,43,80,50,25,"A 회선 급락 · 전력 수요 증가","이제 주 회선도 내 통제 아래 있습니다."),
        new GridPhase(61,80,44,47,25,"B 회선 재과부하","너희의 대응 순서는 이미 기록했습니다."),
        new GridPhase(72,64,66,46,20,"최종 회선 재분배","신호가 닿기 전에 연결을 끊겠습니다.")
    };

    public int CrisisIndex
    {
        get{for(int i=Phases.Length-1;i>0;i--)if(Elapsed>=Phases[i].At)return i;return 0;}
    }
    public static int CrisisCount=>Phases.Length-1;
    public GridPhase CurrentCrisis=>Phases[CrisisIndex];
    public GridPhase NextCrisis=>CrisisIndex<CrisisCount?Phases[CrisisIndex+1]:null;
    public static string ClockText(double seconds)
    {
        int whole=(int)Math.Ceiling(Math.Max(0,seconds));
        return (whole/60).ToString("00")+":"+(whole%60).ToString("00");
    }

    readonly int[] routes={A,A,B};
    readonly double[] overload={0,0};
    public State Status {get; private set;}
    public double Elapsed {get; private set;}
    public double ShelterSafety {get; private set;}=100;
    public double Charge {get; private set;}
    public double Sent {get; private set;}
    public bool Holding {get; private set;}
    public bool BatteryUsed {get; private set;}
    double batteryUntil;
    public double Remaining => Math.Max(0,Limit-Elapsed);
    public double BatteryLeft => Math.Max(0,batteryUntil-Elapsed);
    public int SafetyScore => (int)Math.Round(ShelterSafety,MidpointRounding.AwayFromZero);
    public bool CanSend => Status==State.Playing && Charge>=ChargeTime && Powered(Tower);
    public string Grade => SafetyScore==100?"S":SafetyScore>=80?"A":SafetyScore>=50?"B":"C";
    public int RouteOf(int facility)=>routes[facility];
    public bool Powered(int facility)=>routes[facility]!=Off;
    public int Demand(int f)=>f==Hospital?40:f==Shelter?CurrentCrisis.ShelterDemand:CurrentCrisis.TowerDemand;
    public int Capacity(int line)=>(line==A?CurrentCrisis.CapacityA:CurrentCrisis.CapacityB)+(BatteryLeft>0?BatteryBoost:0);
    public int Load(int line){int n=0;for(int i=0;i<3;i++)if(routes[i]==line)n+=Demand(i);return n;}
    public bool IsOverloaded(int line)=>Load(line)>Capacity(line);
    public double UntilTrip(int line)=>Math.Max(0,TripTime-overload[line]);
    public void Start(){if(Status==State.Ready)Status=State.Playing;}
    public void Route(int facility,int line)
    {
        if(Status!=State.Playing||facility<0||facility>2||line<0||line>2)return;
        routes[facility]=line;
        for(int i=0;i<2;i++)if(!IsOverloaded(i))overload[i]=0;
        if(!Powered(Tower))EndHold();
        if(!Powered(Hospital))Finish(State.HospitalLost);
    }
    public void Boost()
    {
        if(Status!=State.Playing||BatteryUsed)return;
        BatteryUsed=true;batteryUntil=Elapsed+BatteryTime;
        for(int i=0;i<2;i++)if(!IsOverloaded(i))overload[i]=0;
    }
    public void BeginHold(){if(CanSend&&!Holding){Sent=0;Holding=true;}}
    public void EndHold(){if(Status==State.Restored)return;Sent=0;Holding=false;}
    void Finish(State result){Status=result;Holding=false;if(result!=State.Restored)Sent=0;}

    public void Advance(double seconds)
    {
        while(seconds>0.000001&&Status==State.Playing)
        {
            double nextAt=NextCrisis?.At??Limit;
            double boundary=BatteryLeft>0?Math.Min(nextAt,batteryUntil):nextAt;
            double dt=Math.Min(seconds,Math.Min(0.05,boundary-Elapsed));
            if(Holding&&CanSend)dt=Math.Min(dt,Math.Max(0,SendTime-Sent));
            if(dt<=1e-9)
            {
                if(Holding&&CanSend&&SendTime-Sent<1e-8){Sent=SendTime;Finish(State.Restored);break;}
                if(Remaining<1e-8){Elapsed=Limit;Finish(State.TimedOut);break;}
                if(boundary-Elapsed<1e-8){Elapsed=boundary;continue;}
                break;
            }
            bool tripA=AddOverload(A,dt),tripB=AddOverload(B,dt);
            ShelterSafety=Math.Max(0,Math.Min(100,ShelterSafety+dt*(Powered(Shelter)?1:-5)));
            if(Powered(Tower))Charge=Math.Min(ChargeTime,Charge+dt);
            if(Holding)Sent+=dt;
            Elapsed+=dt;seconds-=dt;
            if(boundary-Elapsed<1e-9)Elapsed=boundary;
            if(tripA)Cut(A);
            if(tripB)Cut(B);
            if(!Powered(Hospital))Finish(State.HospitalLost);
            else if(Holding&&Sent>=SendTime-1e-8){Sent=SendTime;Finish(State.Restored);}
            else if(Remaining<1e-8){Elapsed=Limit;Finish(State.TimedOut);}
        }
    }
    // Used by the Unity scene builder and by the standalone deterministic regression.
    public static void VerifyBalance()
    {
        void Check(bool condition,string message)
        {if(!condition)throw new InvalidOperationException("BLACKOUT regression: "+message);}
        int[][] routesAfter={
            new[]{A,B,B},new[]{A,A,B},new[]{A,B,B},new[]{B,A,A},
            new[]{A,B,B},new[]{B,A,A},new[]{B,B,A}};
        BlackoutSimulation ReachLast()
        {
            var sim=new BlackoutSimulation();sim.Start();
            Check(ClockText(sim.Remaining)=="01:30"&&CrisisCount==7,"clock and schedule");
            for(int i=0;i<CrisisCount;i++)
            {
                var phase=sim.NextCrisis;
                sim.Advance(phase.At-sim.Elapsed+.35);
                Check(sim.CrisisIndex==i+1&&(sim.IsOverloaded(A)||sim.IsOverloaded(B)),"crisis "+(i+1)+" requires action");
                for(int f=0;f<3;f++)sim.Route(f,routesAfter[i][f]);
                Check(sim.Status==State.Playing&&!sim.IsOverloaded(A)&&!sim.IsOverloaded(B),"no-battery route "+(i+1));
            }
            Check(!sim.CanSend&&sim.Charge<ChargeTime,"cannot skip last crisis by broadcasting early");
            sim.Advance(ChargeTime-sim.Elapsed+.15);
            Check(sim.CanSend&&sim.SafetyScore==100,"charged, all facilities intact");
            return sim;
        }
        var success=ReachLast();
        success.BeginHold();success.Advance(1);success.EndHold();
        Check(success.Sent==0&&success.Status==State.Playing,"cancel hold");
        success.BeginHold();success.Advance(SendTime+.05);
        Check(success.Status==State.Restored&&success.Grade=="S"&&!success.BatteryUsed,"no-battery S win");
        var disrupted=ReachLast();
        disrupted.BeginHold();disrupted.Advance(1);disrupted.Route(Tower,Off);
        Check(!disrupted.Holding&&disrupted.Sent==0&&disrupted.Status==State.Playing,"tower cut cancels send");

        var firstFailure=new BlackoutSimulation();firstFailure.Start();firstFailure.Advance(Phases[1].At+TripTime+.05);
        Check(firstFailure.Status==State.HospitalLost,"first overload failure");
        var battery=new BlackoutSimulation();battery.Start();battery.Advance(8.15);battery.Boost();
        Check(battery.BatteryUsed&&!battery.IsOverloaded(A)&&battery.Capacity(A)==55+BatteryBoost,"battery headroom");
        battery.Advance(7.8);Check(battery.BatteryLeft>0,"battery before expiry");
        battery.Advance(.25);battery.Boost();
        Check(battery.BatteryLeft==0&&battery.Capacity(A)==55&&battery.IsOverloaded(A),"battery expires and cannot restart");
        var timeout=new BlackoutSimulation();timeout.Start();timeout.Route(Tower,Off);timeout.Route(Shelter,Off);
        timeout.Advance(Limit+1);
        Check(timeout.Status==State.TimedOut&&timeout.Charge==0&&timeout.Remaining==0,"deadline with tower off");
    }

    bool AddOverload(int line,double dt)
    {
        if(!IsOverloaded(line)){overload[line]=0;return false;}
        overload[line]+=dt;return overload[line]>=TripTime-1e-8;
    }
    void Cut(int line)
    {
        for(int f=0;f<3;f++)if(routes[f]==line)routes[f]=Off;
        overload[line]=0;if(!Powered(Tower))EndHold();
    }
}