using UnityEngine;

public sealed class DashUI : MonoBehaviour
{
    public DeadlaneRun Host;
    static readonly Color Iron=new Color32(46,42,54,255), Black=new Color32(19,17,26,255),
        Shadow=new Color32(23,23,32,220), Rust=new Color32(125,57,51,255),
        Red=new Color32(255,109,64,255), Brass=new Color32(255,193,78,255),
        Bone=new Color32(255,252,241,255), Steel=new Color32(211,210,222,255),
        Fuel=new Color32(72,219,251,255), Health=new Color32(108,225,136,255);
    static readonly string[] Commands={"출격","차량 선택","구역 선택","조작법","종료"};
    static readonly string[] Parts={"자동포","강화 범퍼","엔진 튜닝"};
    static readonly string[] ItemKeys={"turret","bumper","engine","salvageComb","landingBellows","vaporSpool","copperSuture"};
    static readonly string[] Arrows={"↑","↗","→","↘","↓","↙","←","↖"};
    const int VehicleCount=3, DialMaxKmh=240;
    enum Page { Main, Vehicle, Stage, Controls }
    Page page;
    int row,relicRow;
    string phase;
    float w,h,bootAt=-1,flashUntil;
    bool skipped;
    Vector2 pointer;
    bool pointerMoved;
    int lastLevel;
    PitLettering letters;
    DriveAudio bus;
    Texture2D logo,door,dial,hands,items;

    void Awake()
    {
        letters=new PitLettering();
        bus=GetComponent<DriveAudio>();
        logo=Resources.Load<Texture2D>("Art/ironLogo");
        door=Resources.Load<Texture2D>("Art/ironDoor");
        dial=Resources.Load<Texture2D>("Art/ironDial");
        hands=Resources.Load<Texture2D>("Art/ironHands");
        items=Resources.Load<Texture2D>("Art/rallyItems");
    }
    void Start()=>bootAt=Time.realtimeSinceStartup;

    static bool Press(KeyCode code)=>Input.GetKeyDown(code);
    static bool Confirm()=>Press(KeyCode.Return)||Press(KeyCode.KeypadEnter);
    static int Wrap(int value,int count)=>(value%count+count)%count;
    void Sound(string id)=>bus.Cue(id);

    void Update()
    {
        if(!Host||!Host.Motor)return;
        if(phase!=Host.Phase){phase=Host.Phase;page=Page.Main;row=0;relicRow=0;}
        int move=Press(KeyCode.DownArrow)?1:Press(KeyCode.UpArrow)?-1:0;
        bool title=phase=="Title";
        if(title&&Input.anyKeyDown)skipped=true;
        if(title&&page==Page.Controls){
            if(Confirm()||Press(KeyCode.Escape)){page=Page.Main;row=3;Sound("cancel");}
            return;
        }
        if(title){
            if(page!=Page.Main&&Press(KeyCode.Escape)){Back();return;}
            int step=Press(KeyCode.RightArrow)?1:Press(KeyCode.LeftArrow)?-1:0;
            if(step!=0){
                if(page==Page.Stage||(page==Page.Main&&row==2)){
                    Host.SelectStage(!Host.Desert);if(page==Page.Stage)row=Host.Desert?0:1;
                }else{
                    Host.Motor.SetVehicle((VehicleKind)Wrap((int)Host.Motor.Kind+step,VehicleCount));
                    if(page==Page.Vehicle)row=(int)Host.Motor.Kind;
                }
                Sound("nav");
            }
            if(Press(KeyCode.Alpha1)||Press(KeyCode.Keypad1)){Host.SelectStage(true);if(page==Page.Stage)row=0;Sound("nav");}
            if(Press(KeyCode.Alpha2)||Press(KeyCode.Keypad2)){Host.SelectStage(false);if(page==Page.Stage)row=1;Sound("nav");}
        }
        int count=title?(page==Page.Vehicle?4:page==Page.Stage?3:5):
            phase=="Pause"||phase=="Upgrade"?3:0;
        if(count>0&&move!=0){
            row=Wrap(row+move,count);Sound("nav");
            if(title&&page==Page.Vehicle&&row<VehicleCount)Host.Motor.SetVehicle((VehicleKind)row);
            if(title&&page==Page.Stage&&row<2)Host.SelectStage(row==0);
        }
        if(title&&Confirm()){TitleAction(row);return;}
        if(phase=="Pause"){
            int owned=Host.Build.OwnedRelics.Count;
            int delta=Press(KeyCode.RightArrow)?1:Press(KeyCode.LeftArrow)?-1:0;
            if(owned>0&&delta!=0){relicRow=Wrap(relicRow+delta,owned);Sound("nav");}
            if(Press(KeyCode.R)){Sound("confirm");Host.Begin();}
            else if(Confirm())PauseAction(row);
        }
        if(phase=="Upgrade"&&Confirm())Host.SelectUpgrade(row);
    }

    void Back()
    {
        row=page==Page.Vehicle?1:page==Page.Stage?2:3;
        page=Page.Main;Sound("cancel");
    }

    void TitleAction(int choice)
    {
        skipped=true;
        if(page==Page.Vehicle){if(choice<VehicleCount)Host.Motor.SetVehicle((VehicleKind)choice);Back();return;}
        if(page==Page.Stage){if(choice<2)Host.SelectStage(choice==0);Back();return;}
        if(page==Page.Controls){Back();return;}
        Sound("confirm");
        switch(choice){
            case 0:Host.Begin();break;
            case 1:page=Page.Vehicle;row=(int)Host.Motor.Kind;break;
            case 2:page=Page.Stage;row=Host.Desert?0:1;break;
            case 3:page=Page.Controls;row=0;break;
            case 4:Application.Quit();break;
        }
    }

    void PauseAction(int choice)
    {
        Sound(choice==2?"cancel":"confirm");
        if(choice==0)Host.TogglePause();
        else if(choice==1)Host.Begin();
        else Host.ShowTitle();
    }

    void OnGUI()
    {
        if(!Host||Host.Build==null)return;
        float scale=DiscDisplay.PixelScale(Screen.width,Screen.height);
        if(scale<=0)return;
        w=Mathf.Floor(Screen.width/scale);h=Mathf.Floor(Screen.height/scale);
        var margin=new Vector3(Mathf.Floor((Screen.width-w*scale)*.5f),Mathf.Ceil((Screen.height-h*scale)*.5f),0);
        var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(margin,Quaternion.identity,new Vector3(scale,scale,1));
        pointerMoved=Event.current.type==EventType.Repaint&&Event.current.mousePosition!=pointer;
        if(pointerMoved)pointer=Event.current.mousePosition;
        Paint();
        GUI.matrix=old;
    }
    internal void RenderNative(RenderTexture target){
        if(!Host||Host.Build==null)return;
        w=target.width;h=target.height;
        var prior=RenderTexture.active;RenderTexture.active=target;
        PitCanvas.Begin(target.width,target.height);
        try{Paint();}finally{PitCanvas.End();RenderTexture.active=prior;}
    }
    void OnDestroy()=>PitCanvas.Dispose();
    void Paint(){
        switch(Host.Phase){
            case "Title":Title();break;
            case "Drive":Hud();break;
            case "Pause":Pause();break;
            case "Upgrade":Workshop();break;
            case "Draw":Draw();break;
            case "Win":case "Lost":Outcome();break;
        }
        if(Host.Phase=="Title"&&!skipped&&PitCanvas.Painting){
            if(bootAt<0)bootAt=Time.realtimeSinceStartup;
            float t=Time.realtimeSinceStartup-bootAt;
            if(t<.85f){
                Box(0,0,w,h,Black);Tex(logo,Mathf.Round((w-logo.width)/2),h/2-32);
                Center(w/2,h/2+8,"점화 회로 점검",Bone);
                Box(w/2-32,h/2+28,64,2,Rust);Box(w/2-32,h/2+28,Mathf.Floor(64*t/.85f),2,Brass);
            }
        }
    }

    static void Box(float x,float y,float width,float height,Color color)
    {
        if(width<=0||height<=0)return;
        PitCanvas.Draw(new Rect(Mathf.Round(x),Mathf.Round(y),Mathf.Round(width),Mathf.Round(height)),Texture2D.whiteTexture,color);
    }
    static void Tex(Texture2D tex,float x,float y)
    {
        PitCanvas.Draw(new Rect(Mathf.Round(x),Mathf.Round(y),tex.width,tex.height),tex,Color.white);
    }
    void Text(float x,float y,string value,Color color,int size=1,float limit=float.PositiveInfinity)=>letters.Ink(x,y,value,color,size,limit);
    void Center(float x,float y,string s,Color color,int size=1)=>Text(x-letters.Width(s)*size/2,y,s,color,size);
    void Right(float x,float y,string s,Color color)=>Text(x-letters.Width(s),y,s,color);
    static bool Hit(Rect r)=>!PitCanvas.Painting&&GUI.Button(r,GUIContent.none,GUIStyle.none);

    bool Line(float x,float y,float width,string text,int index,bool selectable=true)
    {
        var r=new Rect(x,y,width,17);
        var e=Event.current;
        if(!PitCanvas.Painting&&selectable&&(pointerMoved||e.type==EventType.MouseMove)&&r.Contains(e.mousePosition))row=index;
        bool active=row==index;
        if(active){
            Box(x+3,y+1,width-7,14,Rust);Box(x+1,y+3,width-4,10,Rust);
            Box(x+4,y,width-11,1,Red);Box(x+3,y+15,width-8,1,Black);
            for(int i=0;i<4;i++)Box(x+5+i,y+4+i,1,7-i*2,Bone);
        }
        Text(x+13,y+1,text,active?Bone:Steel);
        return Hit(r)&&selectable;
    }

    void Title()
    {
        if(page==Page.Controls){Sheet("조작법","DRIVER'S HANDBOOK");Controls(16,57);
            if(Line(13,h-36,115,"돌아가기",0))Back();Footer("ENTER / ESC  차고로");return;}
        float y=Mathf.Max(3,(h-240)/2+4), x=4;
        Tex(door,x,y);Tex(logo,x+3,y+8);
        Text(x+11,y+45,page==Page.Main?"출격 명령":page==Page.Vehicle?"차량 선택":"구역 선택",Brass);
        Box(x+10,y+61,122,1,Rust);
        string[] values=page==Page.Main?Commands:page==Page.Vehicle?
            new[]{DriveMotor.Stats(VehicleKind.Sedan).Name,DriveMotor.Stats(VehicleKind.Bike).Name,DriveMotor.Stats(VehicleKind.Van).Name,"돌아가기"}:
            new[]{"사막","도시","돌아가기"};
        for(int i=0;i<values.Length;i++)
            if(Line(x+7,y+66+i*19,130,values[i],i)){TitleAction(i);break;}
        if(page==Page.Stage)Text(x+12,y+130,$"보스 {DeadlaneRun.BossTime/60:0}:00\n탈출 {DeadlaneRun.RoundSeconds/60:0}:00 · {DeadlaneRun.ExtractionGrace:0}초",Steel);
        Text(x+12,y+171,Host.StageName+"   /   "+Host.Motor.Spec.Name,Bone);
        var spec=Host.Motor.Spec;
        float right=w-8;
        string speed=$"{spec.TopSpeedKmh:0} KM/H",hp=$"차체 {Host.Motor.MaxHealth:0}   가속 {spec.Acceleration:0.0}";
        float width=Mathf.Max(letters.Width(speed)*2,letters.Width(hp))+12;
        Box(right-width,h-68,width,41,Shadow);Box(right-width,h-68,width,1,Brass);
        Right(right-5,h-45,hp,Steel);Text(right-5-letters.Width(speed)*2,h-68,speed,Bone,2);
        Footer("↑↓ 선택  ENTER 결정  ←→ 차량  1/2 구역");
    }

    void Footer(string text)
    {
        Box(0,h-18,w,18,Black);Box(0,h-18,w,1,Rust);Text(7,h-16,text,Steel);
    }

    void Sheet(string title,string subtitle)
    {
        Box(0,0,w,h,new Color32(23,21,31,235));
        Box(0,0,w,3,Rust);Box(0,3,w,1,Red);
        Text(12,9,title,Bone,2);Text(13,38,subtitle,Brass);
        Box(12,55,w-24,1,Fuel);
        for(int i=0;i<6;i++)Box(w-16-i*5,13+i,2,9,Rust);
    }

    void Controls(float x,float y)
    {
        string[] keys={"W / S","A / D","SPACE","SHIFT","F","ESC","마우스 / Q / R","휠 / 가운데 클릭"};
        string[] actions={"가속 / 제동 및 후진","조향","핸드브레이크 · 드리프트","니트로","고철로 유물 교환","일시 정지","자유 시점","줌 / 추적 시점 복귀"};
        for(int i=0;i<keys.Length;i++){Text(x,y+i*15,keys[i],Brass);Text(x+105,y+i*15,actions[i],Bone);}
    }

    void Icon(string key,float x,float y,float size)
    {
        if(!PitCanvas.Painting)return;
        int i=System.Array.IndexOf(ItemKeys,key);
        if(i>=0)PitCanvas.Draw(new Rect(x,y,size,size),items,Color.white,new Rect(i%4*.25f,(1-i/4)*.5f,.25f,.5f));
    }

    static string Clock(float t){int n=Mathf.Max(0,Mathf.CeilToInt(t));return $"{n/60:00}:{n%60:00}";}

    void Hud()
    {
        var b=Host.Build;var m=Host.Motor;
        if(b.Level>lastLevel&&lastLevel>0)flashUntil=Time.unscaledTime+.6f;
        lastLevel=b.Level;
        Box(0,0,w,6,Black);Box(1,1,w-2,4,Iron);
        float filled=(w-2)*b.XP/b.XPNeeded;
        Box(1,1,filled,4,Time.unscaledTime<flashUntil?Bone:Brass);Box(1,1,filled,1,Bone);
        for(int i=1;i<Mathf.Min(24,b.XPNeeded);i++)Box(w*i/Mathf.Min(24,b.XPNeeded),1,1,3,Iron);
        string tally=$"LV{b.Level}  XP {b.XP}/{b.XPNeeded}   처치 {Host.Kills}   고철 {b.Scrap}";
        if(letters.Width(tally)>w/2-43){
            tally=$"LV{b.Level}  XP {b.XP}/{b.XPNeeded}";
            string loot=$"처치 {Host.Kills}   고철 {b.Scrap}";
            Box(3,h-56,letters.Width(loot)+6,16,Shadow);Text(6,h-56,loot,Bone);
        }
        Box(2,6,letters.Width(tally)+6,16,Shadow);Text(5,6,tally,Bone);
        bool open=Host.BossDead&&Host.Remaining<=0;
        string clock=Clock(open?Host.ExtractionRemaining:Host.Remaining);
        float cw=letters.Width(clock)*2;
        Box(w/2-cw/2-3,6,cw+6,25,Shadow);Center(w/2,4,clock,Host.Remaining<20?Red:Bone,2);
        Box(w-34,6,32,14,Shadow);Text(w-31,7,"ESC",Steel);
        if(Hit(new Rect(w-38,5,37,16)))Host.TogglePause();
        Inventory();
        Vector3 delta=DeadlaneRun.Flat(Host.Destination-m.transform.position);
        int a=Wrap(Mathf.RoundToInt((Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg-Yard.CameraYaw)/45),8);
        string target=$"{Arrows[a]} {Host.Objective}  {delta.magnitude:0}m";
        float untilBoss=DeadlaneRun.BossTime-(DeadlaneRun.RoundSeconds-Host.Remaining);
        string objective=Host.BossDead?(open?"탈출로 개방":"탈출로 0:00 개방"):Host.AliveBossHP>0?$"파쇄왕 {Host.AliveBossHP}":
            b.Level==1?"충돌 공격 31km/h":$"파쇄왕 {Clock(untilBoss)}";
        float tw=Mathf.Max(letters.Width(target),letters.Width(objective))+8;
        Box(2,23,tw,31,Shadow);Box(2,23,2,31,Fuel);Text(7,23,target,Bone);Text(7,38,objective,Steel);
        Instruments();
        if(Host.ToastLeft>0&&!string.IsNullOrEmpty(Host.Toast)){
            float size=Mathf.Min(w-12,letters.Width(Host.Toast)+8);
            Box((w-size)/2,56,size,17,Shadow);Center(w/2,56,Host.Toast,Bone);
        }
        if(Host.NearMachine){
            string prompt=$"F  유물 교환  {b.Scrap}/{RunBuild.RelicPrice}";
            float pw=letters.Width(prompt)+12;var r=new Rect((w-pw)/2,h-22,pw,17);
            Box(r.x,r.y,r.width,r.height,Shadow);Box(r.x,r.y,2,r.height,Rust);Center(w/2,r.y+1,prompt,b.CanDrawRelic?Bone:Steel);
            if(Hit(r))Host.DrawRelic();
        }
    }

    void Inventory()
    {
        var b=Host.Build;
        int n=(b.WeaponRank>0?1:0)+(b.ArmorRank>0?1:0)+(b.EngineRank>0?1:0)+b.OwnedRelics.Count;
        if(n==0)return;
        float right=w-2;
        void Slot(string key,int count){
            if(count<1)return;
            string number=count>1?"x"+count:"";
            float width=17+letters.Width(number);
            right-=width;Box(right,22,width,16,Shadow);Icon(key,right+1,22,15);
            Text(right+16,24,number,Bone);
        }
        foreach(var r in b.OwnedRelics)Slot(r.Icon,b.Count(r));
        Slot("engine",b.EngineRank);Slot("bumper",b.ArmorRank);Slot("turret",b.WeaponRank);
    }

    void Instruments()
    {
        var m=Host.Motor;
        float x=3,y=h-39;
        Box(x,y,113,36,Shadow);Box(x,y,113,1,Steel);Box(x,y,2,36,Rust);
        void Meter(float yy,string id,float ratio,Color tint){
            Text(x+5,yy,id,Steel);
            for(int i=0;i<9;i++){
                Box(x+50+i*4,yy+3,3,8,Iron);
                Box(x+50+i*4,yy+3,3,Mathf.Ceil(8*Mathf.Clamp01(9*ratio-i)),tint);
            }
            Right(x+110,yy,Mathf.CeilToInt(ratio*100).ToString(),Bone);
        }
        float hp=Mathf.Clamp01(Host.Health/m.MaxHealth);
        Meter(y+1,"차체",hp,hp<.3f?Red:Health);Meter(y+18,"니트로",Mathf.Clamp01(m.Nitro/100),Fuel);
        float dx=w-97,dy=h-57;
        Tex(dial,dx,dy);
        if(PitCanvas.Painting){
            int n=Mathf.RoundToInt(60*Mathf.Clamp01(m.SpeedKmh/DialMaxKmh));
            PitCanvas.Draw(new Rect(dx+20,dy+4,57,30),hands,Color.white,new Rect(n%8/8f,1-(n/8+1)/8f,1/8f,1/8f));
        }
        Text(dx+12,dy+21,"0",Steel);Text(dx+71,dy+19,"240",Steel);
        string gear=m.Gear<0?"R":m.Gear==0?"N":"D"+m.Gear;
        Text(dx+4,dy+36,gear,m.Boosting?Red:Brass);
        Text(dx+22,dy+29,Mathf.RoundToInt(m.SpeedKmh).ToString("000"),Bone,2);
        Text(dx+65,dy+36,"km/h",Steel);
    }

    void Pause()
    {
        var b=Host.Build;Sheet("일시 정지",Host.StageName+" / "+Host.Motor.Spec.Name);
        string[] cmd={"주행 계속","다시 시작","차고로"};
        for(int i=0;i<3;i++)if(Line(10,69+19*i,109,cmd[i],i))PauseAction(i);
        float x=w<375?120:132;
        Text(x,67,$"보유 유물  {b.RelicCount}",Brass);
        if(b.RelicCount==0)Text(x,87,$"고철 {RunBuild.RelicPrice}개를 모아\n교환기에서 유물을 획득하세요.",Steel,1,w-x-8);
        for(int i=0;i<b.OwnedRelics.Count;i++){
            var relic=b.OwnedRelics[i];float yy=84+i*16;
            Icon(relic.Icon,x,yy,14);
            Text(x+17,yy,relic.Name+" x"+b.Count(relic),i==relicRow?Bone:Steel);
            if(i==relicRow)Box(x-4,yy+3,2,9,Fuel);
            if(Hit(new Rect(x-4,yy,w-x-7,16))){relicRow=i;Sound("nav");}
        }
        if(b.OwnedRelics.Count>0)Text(x,86+b.OwnedRelics.Count*16,b.OwnedRelics[relicRow].Effect,Steel,1,w-x-6);
        Text(15,137,"W/S 가속·제동\nA/D 조향\nSPACE 드리프트\nSHIFT 니트로",Steel);
        Footer(b.RelicCount>0?"ESC 계속   R 재시작   T 차고   ←→ 유물":"ESC 계속    R 재시작    T 차고");
    }

    void Workshop()
    {
        var b=Host.Build;Sheet("차량 개조",$"정비소 / LV {b.Level:00}");
        for(int i=0;i<3;i++){
            if(Line(10,67+i*34,119,$"{i+1}  {Parts[i]}",i))Host.SelectUpgrade(i);
            Text(25,83+i*34,i==0?"무기":"패시브",Brass);
        }
        int index=Mathf.Clamp(row,0,2),now=index==0?b.WeaponRank:index==1?b.ArmorRank:b.EngineRank;
        float x=145;
        Icon(ItemKeys[index],x,64,44);
        Text(x+46,72,index==0?"무기":"패시브",Brass);
        Text(x+46,88,index==2&&now>=RunBuild.MaxEngineRank?"최대 단계":$"단계 {now} → {now+1}",Bone);
        Text(x,117,Parts[index],Bone,2);
        string effect=index==0?(now==0?"근거리 감염체에 자동으로 발사한다.":"연사 속도와 탄환 피해가 증가한다."):
            index==1?$"받는 피해가 줄고 차체를 {b.RepairAmount(22):0} 회복한다.":
            now>=RunBuild.MaxEngineRank?"최대 단계에 도달했다.":$"최고 속도 {Host.Motor.TopSpeedKmh:0} → {Host.Motor.TopSpeedKmh+13:0} km/h";
        Text(x,149,effect,Steel,1,w-x-10);
        Footer("↑↓ 개조 선택    ENTER 장착    1/2/3 즉시 장착");
    }

    void Draw()
    {
        var b=Host.Build;Sheet("유물 획득","회수품 교환소");
        int copies=0;foreach(var r in b.OwnedRelics)if(r.Icon==Host.DrawIcon)copies=b.Count(r);
        Icon(Host.DrawIcon,20,66,78);float x=115;
        Text(x,72,Host.DrawName,Bone,2);
        Text(x,101,$"보유 x{copies}  /  고철 {b.Scrap}",Brass);
        Text(x,126,Host.DrawEffect,Steel,1,w-x-12);
        if(Line(12,h-49,114,"주행 계속",0))Host.ResumeDraw();
        Footer("ENTER / F  주행 계속");
    }

    void Outcome()
    {
        bool won=Host.Phase=="Win";Sheet(won?"탈출 성공":"주행 종료",Host.StageName+" / "+Host.Motor.Spec.Name);
        Text(13,64,won?"파쇄왕 격파 · 탈출 지점 도착":Host.Health<=0?"차체 파손":"구역 봉쇄",won?Brass:Red);
        float elapsed=DeadlaneRun.RoundSeconds-Host.Remaining+DeadlaneRun.ExtractionGrace-Host.ExtractionRemaining;
        Text(17,91,$"주행 시간    {Clock(elapsed)}\n격파 수      {Host.Kills}\n최고 속도    {Host.TravelPeak:0} km/h\n회수 유물    {Host.Build.RelicCount}",Bone);
        if(Line(13,157,119,"다시 달리기",0))Host.Begin();
        if(Line(13,178,119,"차고로",1))Host.ShowTitle();
        Footer("ENTER 재시작    ESC 차고");
    }
}
