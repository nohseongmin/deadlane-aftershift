using System.Collections.Generic;
using UnityEngine;

public sealed class DashUI : MonoBehaviour
{
    public DeadlaneRun Host;
    static readonly Color Ink=new Color32(17,21,31,248),Steel=new Color32(47,56,68,255);
    static readonly Color Paper=new Color32(249,241,211,255),Muted=new Color32(184,196,186,255);
    static readonly Color Orange=new Color32(255,146,54,255),Mint=new Color32(218,246,88,255);
    static readonly Color Danger=new Color32(255,100,75,255),Cool=new Color32(91,205,220,255);
    static readonly string[] Arrows = {"↑","↗","→","↘","↓","↙","←","↖"};
    const string DrivingKeys = "W/S 가속·제동·후진     A/D 조향     SPACE 핸드브레이크     SHIFT 니트로";
    const string CameraKeys = "F 유물 교환     ESC 정지     마우스 자유 시점     Q/R 회전     휠 줌 · 클릭 추적 복귀";
    readonly Dictionary<string, Texture2D> art = new Dictionary<string, Texture2D>();
    GUIStyle type;
    Font korean, display;
    float w, h;
    int lastHudLevel=1;
    float levelPulseUntil;
    const int DialMaxKmh=240;
    const float DialScale=2;
    static readonly string[] ItemKeys={"turret","bumper","engine","salvageComb","landingBellows","vaporSpool","copperSuture"};
    const int VehicleCount=3;
    const float BootDuration=1.15f;
    float bootStarted=-1,enteredPhase;
    bool bootSkipped;
    string lastPhase;
    DriveAudio audioBus;

    void Awake()
    {
        korean = Font.CreateDynamicFontFromOSFont(new[] {"Malgun Gothic", "Noto Sans CJK KR", "Apple SD Gothic Neo", "Arial Unicode MS"}, 20);
        display = Font.CreateDynamicFontFromOSFont(new[] {"Impact", "Arial Black", "Arial"}, 48);
        audioBus=GetComponent<DriveAudio>();
        foreach (string id in new[] {"rallyWordmark","rallyBadge","rallyFrame","rallyItems","speedDial","speedNeedles","speedDigits"})
            art[id] = Resources.Load<Texture2D>("Art/" + id);
    }

    void Update()
    {
        if(!Host || !Host.Motor)return;
        string phase=Host.Phase;
        if(lastPhase!=phase){lastPhase=phase;enteredPhase=Time.unscaledTime;}
        if(phase=="Pause"&&Input.GetKeyDown(KeyCode.R)){audioBus.Cue("confirm");Host.Begin();return;}
        if(phase!="Title")return;
        if(Input.anyKeyDown)bootSkipped=true;
        int turn=Input.GetKeyDown(KeyCode.RightArrow)?1:Input.GetKeyDown(KeyCode.LeftArrow)?-1:0;
        if(turn!=0){
            Host.Motor.SetVehicle((VehicleKind)(((int)Host.Motor.Kind+turn+VehicleCount)%VehicleCount));
            audioBus.Cue("nav");
        }
        if(Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Alpha2)||Input.GetKeyDown(KeyCode.Keypad1)||Input.GetKeyDown(KeyCode.Keypad2))audioBus.Cue("nav");
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))audioBus.Cue("confirm");
    }

    void OnGUI()
    {
        if (!Host || Host.Build == null) return;
        if (type == null) type = new GUIStyle(GUI.skin.label) { padding = new RectOffset(), margin = new RectOffset(), wordWrap = true };
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        if (scale <= 0) return;
        w = Screen.width / scale;
        h = Screen.height / scale;
        Matrix4x4 oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        switch (Host.Phase)
        {
            case "Title": Title(); break;
            case "Drive": Hud(); break;
            case "Upgrade": Workshop(); break;
            case "Draw": DrawResult(); break;
            case "Pause": Pause(); break;
            case "Win": case "Lost": Outcome(); break;
        }
        if(Host.Phase=="Title"&&!bootSkipped&&Event.current.type==EventType.Repaint){
            if(bootStarted<0)bootStarted=Time.realtimeSinceStartup;
            float fraction=(Time.realtimeSinceStartup-bootStarted)/BootDuration;
            if(fraction<1)Boot(fraction);
        }
        if(Host.Phase=="Drive"){
            float wipe=Mathf.Clamp01(1-(Time.unscaledTime-enteredPhase)/.22f);
            if(wipe>0){
                Fill(new Rect(0,0,w,8*wipe),Mint);
                Fill(new Rect(0,h-8*wipe,w,8*wipe),Orange);
            }
        }
        GUI.matrix = oldMatrix;
    }

    void Fill(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }

    void Label(Rect rect, string value, int size, Color color, bool bold = false, bool latin = false, TextAnchor align = TextAnchor.MiddleLeft)
    {
        type.font = latin ? display : korean;
        type.fontSize = size;
        type.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        type.alignment = align;
        type.normal.textColor = color;
        GUI.Label(rect, value, type);
    }

    void Icon(string id, Rect rect)
    {
        int item=System.Array.IndexOf(ItemKeys,id);
        if(item>=0){
            float length=Mathf.Min(rect.width,rect.height);
            rect=new Rect(rect.center.x-length/2,rect.center.y-length/2,length,length);
            GUI.DrawTextureWithTexCoords(rect,art["rallyItems"],new Rect(item%4*.25f,(1-item/4)*.5f,.25f,.5f));
        }else GUI.DrawTexture(rect,art[id],ScaleMode.ScaleToFit,true);
    }

    void Frame(Rect r)
    {
        if(Event.current.type!=EventType.Repaint)return;
        const float border=14;
        for(int y=0;y<3;y++)for(int x=0;x<3;x++){
            float left=x==0?r.x:x==1?r.x+border:r.xMax-border;
            float top=y==0?r.y:y==1?r.y+border:r.yMax-border;
            float width=x==1?r.width-2*border:border,height=y==1?r.height-2*border:border;
            float u=x==0?0:x==1?9f/48:39f/48,v=y==0?31f/40:y==1?9f/40:0;
            GUI.DrawTextureWithTexCoords(new Rect(left,top,width,height),art["rallyFrame"],new Rect(u,v,x==1?30f/48:9f/48,y==1?22f/40:9f/40));
        }
    }

    void Checkers(Rect r,Color color)
    {
        float cell=r.height/2;
        int count=Mathf.FloorToInt(r.width/cell);
        for(int i=0;i<count;i++)Fill(new Rect(r.x+i*cell,r.y+(i%2)*cell,cell,cell),color);
    }

    bool Button(Rect r,string value,bool primary=false,string sound="confirm")
    {
        bool over=r.Contains(Event.current.mousePosition);
        Color surface=primary?(over?Paper:Mint):(over?new Color32(73,86,91,255):(Color)Steel);
        Fill(new Rect(r.x+2,r.y+3,r.width,r.height),Ink);
        Fill(r,surface);
        Fill(new Rect(r.x,r.y,r.width,2),primary?Paper:Muted);
        Fill(new Rect(r.x,r.yMax-3,r.width,3),primary?new Color32(112,133,47,255):(Color)Ink);
        if(primary)Fill(new Rect(r.x+5,r.y+7,4,r.height-16),Ink);
        Label(r,value,18,primary?Ink:Paper,true,false,TextAnchor.MiddleCenter);
        bool pressed=GUI.Button(r,GUIContent.none,GUIStyle.none);
        if(pressed){bootSkipped=true;audioBus.Cue(sound);}
        return pressed;
    }

    void Boot(float progress)
    {
        float shutter=Mathf.Clamp01((1-progress)/.28f);
        Fill(new Rect(0,0,w,h*.5f*shutter),Ink);
        Fill(new Rect(0,h-h*.5f*shutter,w,h*.5f*shutter),Ink);
        if(progress>.72f)return;
        float cx=w*.5f,cy=h*.5f;
        float join=Mathf.SmoothStep(0,1,Mathf.Clamp01(progress/.32f));
        var emblem=art["rallyBadge"];
        for(int part=0;part<3;part++){
            float offset=(part-1)*(1-join)*61;
            GUI.DrawTextureWithTexCoords(new Rect(cx-63+42*part+offset,cy-98,42,104),emblem,new Rect(part/3f,0,1/3f,1));
        }
        Label(new Rect(cx-115,cy+17,230,30),"차량 시동 점검",19,Paper,true,false,TextAnchor.MiddleCenter);
        Fill(new Rect(cx-90,cy+61,180,6),Steel);
        Fill(new Rect(cx-90,cy+61,180*Mathf.Clamp01(progress/.7f),6),Mint);
        Label(new Rect(cx-195,cy+83,390,26),"아무 키로 건너뛰기    ·    ENTER 즉시 출발",15,Muted,false,false,TextAnchor.MiddleCenter);
    }

    void Title()
    {
        float x=34,y=Mathf.Max(28,(h-720)*.35f+28);
        Frame(new Rect(x,y,382,117));
        Icon("rallyWordmark",new Rect(x+16,y+12,350,93));
        Frame(new Rect(x,y+127,382,317));
        float inner=x+18;
        Label(new Rect(inner,y+141,336,27),"출발 구역",17,Mint,true);
        if(Button(new Rect(inner,y+176,164,39),"[1]  사막",Host.Desert,"nav"))Host.SelectStage(true);
        if(Button(new Rect(inner+177,y+176,164,39),"[2]  도시",!Host.Desert,"nav"))Host.SelectStage(false);
        Label(new Rect(inner,y+229,348,45),Host.Motor.Spec.Name,31,Paper,true);
        Label(new Rect(inner,y+280,150,30),"최고 속도",17,Muted,true);
        Label(new Rect(inner+120,y+277,220,34),$"{Host.Motor.Spec.TopSpeedKmh:0}  KM/H",26,Paper,false,true,TextAnchor.MiddleRight);
        Label(new Rect(inner,y+318,338,31),$"내구도  {Host.Motor.MaxHealth:0}       가속  {Host.Motor.Spec.Acceleration:0.0} m/s²",16,Paper);
        Fill(new Rect(inner,y+358,340,2),Steel);
        Label(new Rect(inner,y+369,344,58),$"주행 {DeadlaneRun.BossTime/60:0}분 후 파쇄왕을 처치하세요.\n{DeadlaneRun.RoundSeconds/60:0}분을 버티면 탈출로가 {DeadlaneRun.ExtractionGrace:0}초간 열립니다.",16,Muted);
        float baseY=h-139;
        Frame(new Rect(24,baseY,w-48,122));
        Label(new Rect(42,baseY+10,155,25),"차량 선택   ← →",16,Paper,true);
        for(int i=0;i<VehicleCount;i++){
            var kind=(VehicleKind)i;
            if(Button(new Rect(42+i*133,baseY+44,122,47),DriveMotor.Stats(kind).Name,Host.Motor.Kind==kind,"nav"))
                Host.Motor.SetVehicle(kind);
        }
        Label(new Rect(455,baseY+12,w-842,42),"W/S 가속·제동     A/D 조향     SPACE 핸드브레이크",15,Paper);
        Label(new Rect(455,baseY+49,w-842,47),"SHIFT 니트로     F 유물 교환     ESC 정지\n마우스 자유 시점 · 휠 줌",15,Muted);
        if(Button(new Rect(w-354,baseY+39,215,55),"시동 걸기   [ENTER]",true))Host.Begin();
        if(Button(new Rect(w-127,baseY+39,77,55),"종료",false,"cancel"))Application.Quit();
    }

    void Instruments()
    {
        var m=Host.Motor;
        float healthRatio=Mathf.Clamp01(Host.Health/m.MaxHealth);
        var hpColor=healthRatio<.30f?Danger:Mint;
        var left=new Rect(16,h-123,245,105);
        Frame(left);
        Label(new Rect(left.x+15,left.y+8,115,25),m.Spec.Name,16,Paper,true);
        Meter(left.x+15,left.y+37,"차체",healthRatio,hpColor);
        Meter(left.x+15,left.y+68,"니트로",m.Nitro/100f,Cool);

        var dial=new Rect(w-128*DialScale-15,h-96*DialScale-12,128*DialScale,96*DialScale);
        GUI.DrawTexture(dial,art["speedDial"]);
        int frame=Mathf.RoundToInt(60*Mathf.Clamp01(m.SpeedKmh/DialMaxKmh));
        var uv=new Rect(frame%9/9f,1-(frame/9+1)/7f,1/9f,1/7f);
        GUI.DrawTextureWithTexCoords(new Rect(dial.x+14*DialScale,dial.y+DialScale,92*DialScale,74*DialScale),art["speedNeedles"],uv);
        string gear=m.Gear<0?"R":m.Gear==0?"N":"D"+m.Gear;
        Digits(gear,dial.x+12*DialScale,dial.y+77*DialScale,2*DialScale,m.Boosting?Orange:Mint);
        Digits(Mathf.Clamp(Mathf.RoundToInt(m.SpeedKmh),0,999).ToString("000"),dial.x+48*DialScale,dial.y+75*DialScale,3*DialScale,Paper);
    }

    void Meter(float x,float y,string name,float ratio,Color color)
    {
        Label(new Rect(x,y-4,53,24),name,14,Paper,true);
        for(int i=0;i<12;i++){
            var lamp=new Rect(x+56+i*9,y+4,7,9);
            Fill(lamp,Steel);
            float lit=Mathf.Clamp01(12*ratio-i);
            if(lit>0)Fill(new Rect(lamp.x,lamp.y,lamp.width*lit,lamp.height),color);
        }
        Label(new Rect(x+164,y-4,52,26),$"{Mathf.CeilToInt(ratio*100)}%",15,color,true,false,TextAnchor.MiddleRight);
    }

    void Digits(string value,float x,float y,float pixel,Color tint)
    {
        const string glyphs="0123456789DNR";
        Color previous=GUI.color;GUI.color=tint;
        foreach(char c in value){
            int index=glyphs.IndexOf(c);
            GUI.DrawTextureWithTexCoords(new Rect(x,y,4*pixel,5*pixel),art["speedDigits"],new Rect(index/13f,0,1/13f,1));
            x+=4*pixel;
        }
        GUI.color=previous;
    }

    static string Clock(float remaining)
    {
        int seconds=Mathf.Max(0,Mathf.CeilToInt(remaining));
        return $"{seconds/60:00}:{seconds%60:00}";
    }

    void Inventory()
    {
        var b=Host.Build;
        int slots=(b.WeaponRank>0?1:0)+(b.ArmorRank>0?1:0)+(b.EngineRank>0?1:0)+b.OwnedRelics.Count;
        float width=slots==0?168:54+45*slots;
        var plate=new Rect(w-18-width,66,width,48);
        Fill(plate,new Color(.048f,.070f,.10f,.73f));
        Fill(new Rect(plate.x,plate.y,plate.width,2),Muted);
        Label(new Rect(plate.x+9,plate.y,40,48),"장착",14,Paper,true);
        if(slots==0){Label(new Rect(plate.x+52,plate.y,112,48),"기본 차량",14,Muted);return;}
        float x=plate.x+50;
        void Slot(string icon,int count){
            if(count<=0)return;
            Icon(icon,new Rect(x+2,plate.y+4,37,37));
            if(count>=2){
                string amount="x"+count;float textWidth=amount.Length*9+4;
                var number=new Rect(x+43-textWidth,plate.y+26,textWidth,20);
                Fill(number,new Color(.04f,.06f,.07f,.87f));
                Label(number,amount,14,Paper,true,false,TextAnchor.MiddleCenter);
            }
            x+=45;
        }
        Slot("turret",b.WeaponRank);Slot("bumper",b.ArmorRank);Slot("engine",b.EngineRank);
        foreach(var relic in b.OwnedRelics)Slot(relic.Icon,b.Count(relic));
    }

    void Hud()
    {
        var b = Host.Build;
        var m = Host.Motor;
        if(b.Level>lastHudLevel)levelPulseUntil=Time.unscaledTime+.85f;
        if(b.Level<lastHudLevel)levelPulseUntil=0;
        lastHudLevel=b.Level;
        Color xpColor=Color.Lerp(Mint,Paper,Mathf.Clamp01((levelPulseUntil-Time.unscaledTime)/.85f));
        Fill(new Rect(0,0,w,9),Ink);Fill(new Rect(0,0,w*b.XP/b.XPNeeded,7),xpColor);
        int xpSegments=Mathf.Min(b.XPNeeded,24);
        for(int i=1;i<xpSegments;i++)Fill(new Rect(w*i/xpSegments-1,0,2,7),Steel);
        Frame(new Rect(14,13,409,45));
        Label(new Rect(30,17,206,33),$"LV. {b.Level:00}     XP {b.XP} / {b.XPNeeded}",17,xpColor,true);
        Label(new Rect(225,17,181,33),$"처치 {Host.Kills}    고철 {b.Scrap}",16,Paper,true,false,TextAnchor.MiddleRight);
        bool gateOpen=Host.BossDead&&Host.Remaining<=0;
        float timer=gateOpen?Host.ExtractionRemaining:Host.Remaining;
        Frame(new Rect(w/2-86,9,172,51));
        Checkers(new Rect(w/2-70,29,24,10),Orange);
        Label(new Rect(w/2-57,12,115,41),Clock(timer),30,timer<20?Danger:Paper,false,true,TextAnchor.MiddleCenter);
        Checkers(new Rect(w/2+50,29,22,10),Orange);
        if(Button(new Rect(w-125,16,105,36),"정지  ESC",false,"cancel"))Host.TogglePause();
        Inventory();

        Vector3 delta=DeadlaneRun.Flat(Host.Destination-m.transform.position);
        int direction=(Mathf.RoundToInt((Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg-Yard.CameraYaw)/45)+16)%8;
        float y=65;
        Frame(new Rect(14,y,327,70));
        Fill(new Rect(25,y+11,35,30),Host.AliveBossHP>0?Danger:Mint);
        Label(new Rect(25,y+10,35,30),Arrows[direction],21,Ink,true,false,TextAnchor.MiddleCenter);
        Label(new Rect(69,y+8,175,33),Host.Objective,18,Paper,true);
        Label(new Rect(239,y+8,88,33),$"{delta.magnitude:0} m",18,Paper,true,false,TextAnchor.MiddleRight);
        float untilBoss=DeadlaneRun.BossTime-(DeadlaneRun.RoundSeconds-Host.Remaining);
        string phase=Host.BossDead?(gateOpen?"탈출로 개방 · 교환기로 진입":"남은 시간 0:00에 개방 · 교환기로 이동"):Host.AliveBossHP>0?$"파쇄왕 내구도  {Host.AliveBossHP}":$"파쇄왕 출현까지  {Clock(untilBoss)}";
        if(b.Level==1&&!Host.BossDead&&Host.AliveBossHP<=0)phase=$"첫 개조 {b.XP}/{b.XPNeeded}  ·  충돌 공격 31 km/h";
        Label(new Rect(27,y+40,297,24),phase,14,Muted);
        if(Event.current.type==EventType.Repaint)Instruments();
        if (Host.NearMachine) {
            string prompt = $"[F] 유물 교환   고철 {b.Scrap}/{RunBuild.RelicPrice}";
            if (Button(new Rect(w/2-133,h-72,266,47),prompt,b.CanDrawRelic,b.CanDrawRelic?"confirm":"cancel")) Host.DrawRelic();
        }
        if (Host.ToastLeft>0 && !string.IsNullOrEmpty(Host.Toast)) {
            var r = new Rect(w/2-229,67,458,35);
            Fill(r,Ink);Fill(new Rect(r.x,r.y,4,r.height),Orange);Label(r,Host.Toast,15,Paper,true,false,TextAnchor.MiddleCenter);
        }
    }

    Rect Panel(float width, float height, Color accent, string heading)
    {
        Fill(new Rect(0,0,w,h),new Color(.02f,.025f,.04f,.60f));
        Rect p=new Rect((w-width)/2,(h-height)/2,width,height);
        Frame(p);
        Fill(new Rect(p.x+11,p.y+11,p.width-22,52),Steel);
        Fill(new Rect(p.x+11,p.y+11,7,52),accent);
        Checkers(new Rect(p.xMax-97,p.y+24,70,22),accent);
        Label(new Rect(p.x+31,p.y+12,p.width-145,48),heading,29,Paper,true);
        return p;
    }

    void Workshop()
    {
        var b = Host.Build;
        var p=Panel(954,390,Orange,$"차량 개조     LV. {b.Level:00}");
        Label(new Rect(p.x+31,p.y+72,p.width-62,30),"장착할 무기 또는 패시브를 선택하세요.",17,Muted);
        for(int i=0;i<3;i++){
            int rank=i==0?b.WeaponRank:i==1?b.ArmorRank:b.EngineRank;
            bool capped=i==2&&rank>=RunBuild.MaxEngineRank;
            Rect c=new Rect(p.x+28+i*301,p.y+115,294,245);
            Color accent=i==0?Orange:i==1?Cool:Mint;
            Fill(c,c.Contains(Event.current.mousePosition)&&!capped?new Color32(58,70,80,255):(Color)Steel);
            Fill(new Rect(c.x,c.y,c.width,3),accent);
            Fill(new Rect(c.x+9,c.y+12,81,79),Ink);
            Icon(ItemKeys[i],new Rect(c.x+13,c.y+15,75,73));
            Label(new Rect(c.x+102,c.y+14,172,33),i==0?"무기":"패시브",18,accent,true);
            Label(new Rect(c.x+102,c.y+49,175,29),capped?"최대 단계":$"단계 {rank} → {rank+1}",16,Paper,true);
            string name=i==0?"자동포":i==1?"강화 범퍼":"엔진 튜닝";
            Label(new Rect(c.x+15,c.y+96,c.width-30,40),name,24,Paper,true);
            string effect=i==0?(rank==0?"근거리 자동 사격을 시작합니다.":"발사 간격이 줄고 탄환 피해가 증가합니다."):
                i==1?$"받는 피해가 감소하고 내구도를 {b.RepairAmount(22):0} 회복합니다.":
                capped?"최고 단계에 도달했습니다.":$"최고 속도  {Host.Motor.TopSpeedKmh:0} → {Host.Motor.TopSpeedKmh+13:0} km/h";
            Label(new Rect(c.x+15,c.y+138,c.width-30,51),effect,16,Paper);
            Fill(new Rect(c.x+12,c.y+198,c.width-24,35),Ink);
            Label(new Rect(c.x+18,c.y+198,c.width-36,35),capped?"장착 완료":$"[{i+1}]  장착",16,accent,true,false,TextAnchor.MiddleCenter);
            if(!capped&&GUI.Button(c,GUIContent.none,GUIStyle.none))Host.SelectUpgrade(i);
        }
    }

    void DrawResult()
    {
        var p=Panel(610,328,Mint,"유물 획득");
        Fill(new Rect(p.x+31,p.y+87,139,139),Steel);
        Icon(Host.DrawIcon,new Rect(p.x+37,p.y+93,127,127));
        int copies=0;
        foreach(var relic in Host.Build.OwnedRelics)if(relic.Icon==Host.DrawIcon)copies=Host.Build.Count(relic);
        Label(new Rect(p.x+185,p.y+92,390,53),Host.DrawName+(copies>1?"  x"+copies:""),30,Mint,true);
        Label(new Rect(p.x+185,p.y+147,388,72),Host.DrawEffect,19,Paper);
        Label(new Rect(p.x+32,p.y+244,245,55),$"보유 고철  {Host.Build.Scrap}   ·   유물  {Host.Build.RelicCount}개",16,Muted);
        if (Button(new Rect(p.x+312,p.y+244,265,54),"주행 계속    [ENTER]",true)) Host.ResumeDraw();
    }

    void Pause()
    {
        var b=Host.Build;
        var p=Panel(780,460,Mint,Host.StageName+"  /  일시 정지");
        Label(new Rect(p.x+30,p.y+77,720,38),$"보유 유물    {b.RelicCount}",20,Mint,true);
        if (b.RelicCount==0) Label(new Rect(p.x+30,p.y+122,715,49),$"처치한 감염체에서 고철을 모아 교환기에서 {RunBuild.RelicPrice}개로 유물을 획득하세요.",17,Muted);
        for (int i=0;i<b.OwnedRelics.Count;i++) {
            var relic=b.OwnedRelics[i];
            float y=p.y+121+i*40;
            Fill(new Rect(p.x+28,y,722,37),i%2==0?Steel:Ink);
            Icon(relic.Icon,new Rect(p.x+30,y+2,32,32));
            Label(new Rect(p.x+72,y,155,36),relic.Name+(b.Count(relic)>1?" x"+b.Count(relic):""),17,Paper,true);
            Label(new Rect(p.x+228,y,519,36),relic.Effect,16,Muted);
        }
        Label(new Rect(p.x+30,p.y+280,720,45),DrivingKeys,15,Paper);
        Label(new Rect(p.x+30,p.y+325,720,40),CameraKeys,15,Muted);
        if(Button(new Rect(p.x+30,p.y+378,332,52),"주행 계속    [ESC]",true)) Host.TogglePause();
        if(Button(new Rect(p.x+377,p.y+378,180,52),"다시 시작   [R]")) Host.Begin();
        if(Button(new Rect(p.x+571,p.y+378,179,52),"타이틀로  [T]",false,"cancel")) Host.ShowTitle();
    }

    void Outcome()
    {
        bool won=Host.Phase=="Win";
        var p=Panel(724,354,won?Mint:Danger,Host.StageName+(won?"  /  탈출 성공":"  /  주행 종료"));
        string summary=won?"파쇄왕을 처치하고 탈출 지점에 도착했습니다.":Host.Health<=0?"차체가 파손되었습니다.":"탈출 전에 구역이 봉쇄되었습니다.";
        Label(new Rect(p.x+30,p.y+78,664,38),summary,19,Paper);
        float elapsed=DeadlaneRun.RoundSeconds-Host.Remaining+DeadlaneRun.ExtractionGrace-Host.ExtractionRemaining;
        Fill(new Rect(p.x+26,p.y+129,670,94),Steel);
        void ResultField(float x,string name,string value){
            Label(new Rect(x,p.y+140,148,25),name,15,Muted,true);
            Label(new Rect(x,p.y+167,149,43),value,28,Paper,false,true);
        }
        ResultField(p.x+43,"주행 시간",Clock(elapsed));ResultField(p.x+208,"처치",Host.Kills.ToString());
        ResultField(p.x+370,"최고 속도 · km/h",Host.TravelPeak.ToString("0"));ResultField(p.x+538,"회수한 유물",Host.Build.RelicCount.ToString());
        Label(new Rect(p.x+31,p.y+231,652,25),$"{Host.Motor.Spec.Name}   /   차량 레벨 {Host.Build.Level}",16,Muted,true);
        if(Button(new Rect(p.x+28,p.y+269,390,56),"다시 달리기    [ENTER]",true))Host.Begin();
        if(Button(new Rect(p.x+435,p.y+269,260,56),"타이틀로  [ESC]",false,"cancel"))Host.ShowTitle();
    }
}
