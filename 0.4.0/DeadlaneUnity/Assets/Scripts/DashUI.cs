using System.Collections.Generic;
using UnityEngine;

public sealed class DashUI : MonoBehaviour
{
    public DeadlaneRun Host;
    static readonly Color Ink = new Color32(13, 20, 28, 246);
    static readonly Color Steel = new Color32(35, 49, 58, 255);
    static readonly Color Paper = new Color32(247, 237, 207, 255);
    static readonly Color Muted = new Color32(170, 189, 186, 255);
    static readonly Color Orange = new Color32(255, 143, 73, 255);
    static readonly Color Mint = new Color32(112, 227, 196, 255);
    static readonly Color Danger = new Color32(255, 102, 94, 255);
    static readonly string[] Arrows = {"↑","↗","→","↘","↓","↙","←","↖"};
    const string DrivingKeys = "W/S  가속·제동·후진     A/D  조향     SPACE  핸드브레이크     SHIFT  니트로     F  유물 교환     ESC  정지";
    const string CameraKeys = "마우스  자유 시점     Q/R  좌우 회전     휠  줌     휠 클릭  추적 복귀";
    readonly Dictionary<string, Texture2D> art = new Dictionary<string, Texture2D>();
    GUIStyle type;
    Font korean, display;
    float w, h;
    int lastHudLevel=1;
    float levelPulseUntil;
    const int DialMaxKmh=240;
    const float DialScale=2;
    static readonly string[] VehicleArt={"sedan120","bike120","van120"};

    void Awake()
    {
        korean = Font.CreateDynamicFontFromOSFont(new[] {"Malgun Gothic", "Noto Sans CJK KR", "Apple SD Gothic Neo", "Arial Unicode MS"}, 20);
        display = Font.CreateDynamicFontFromOSFont(new[] {"Impact", "Arial Black", "Arial"}, 48);
        foreach (string id in new[] {"title","logo","turret","engine","bumper","speedDial","speedNeedles","speedDigits","sedan120","bike120","van120","salvageComb","landingBellows","vaporSpool","copperSuture"})
            art[id] = Resources.Load<Texture2D>("Art/" + id);
    }

    void Update()
    {
        if (!Host || Host.Phase!="Title" || !Host.Motor)return;
        int turn=Input.GetKeyDown(KeyCode.RightArrow)?1:Input.GetKeyDown(KeyCode.LeftArrow)?-1:0;
        if(turn!=0)Host.Motor.SetVehicle((VehicleKind)(((int)Host.Motor.Kind+turn+VehicleArt.Length)%VehicleArt.Length));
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
        if (art[id]) GUI.DrawTexture(rect, art[id], ScaleMode.ScaleToFit, true);
    }

    bool Button(Rect rect, string label, bool primary = false)
    {
        bool over = rect.Contains(Event.current.mousePosition);
        Fill(rect, primary ? (over ? Paper : Orange) : (over ? Steel : Ink));
        Fill(new Rect(rect.x, rect.yMax - 2, rect.width, 2), primary ? Paper : Muted);
        Label(rect, label, 18, primary ? Ink : Paper, true, false, TextAnchor.MiddleCenter);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    void Title()
    {
        Rect screen = new Rect(0, 0, w, h);
        Fill(screen, Ink);
        if (art["title"]) GUI.DrawTexture(screen, art["title"], ScaleMode.ScaleAndCrop);
        float x=Mathf.Max(56,w*.06f),y=(h-68-566)/2;
        Fill(screen,new Color(.02f,.04f,.07f,.15f));
        Fill(new Rect(x-22,y,510,566),new Color(.036f,.057f,.078f,.92f));
        Fill(new Rect(x-22,y,5,566),Orange);
        Icon("logo",new Rect(x,y+12,316,83));
        Label(new Rect(x,y+95,450,40),"봉쇄 구역 탈출",27,Paper,true);
        Label(new Rect(x,y+140,456,58),$"주행 {DeadlaneRun.BossTime/60:0}분 후 나타나는 파쇄왕을 처치하세요.\n{DeadlaneRun.RoundSeconds/60:0}분을 버티면 탈출로가 {DeadlaneRun.ExtractionGrace:0}초간 열립니다.",17,Muted);
        Label(new Rect(x,y+204,450,27),"스테이지",16,Mint,true);
        if(Button(new Rect(x,y+237,218,39),"[1]  사막",Host.Desert))Host.SelectStage(true);
        if(Button(new Rect(x+227,y+237,218,39),"[2]  도시",!Host.Desert))Host.SelectStage(false);
        Label(new Rect(x,y+289,290,31),"출발 차량",18,Mint,true);
        Label(new Rect(x+295,y+289,150,31),"←   선택   →",16,Muted,false,false,TextAnchor.MiddleRight);
        for(int i=0;i<VehicleArt.Length;i++){
            var kind=(VehicleKind)i;bool selected=Host.Motor.Kind==kind;
            var card=new Rect(x+i*151,y+326,144,82);
            Fill(card,selected?new Color32(60,53,44,255):Steel);
            Fill(new Rect(card.x,card.yMax-3,card.width,3),selected?Orange:Muted);
            Icon(VehicleArt[i],new Rect(card.x+25,card.y+2,94,53));
            Label(new Rect(card.x,card.y+48,card.width,29),DriveMotor.Stats(kind).Name,17,selected?Paper:Muted,true,false,TextAnchor.MiddleCenter);
            if(GUI.Button(card,GUIContent.none,GUIStyle.none))Host.Motor.SetVehicle(kind);
        }
        var stats=DriveMotor.Stats(Host.Motor.Kind);
        Label(new Rect(x,y+420,450,31),$"내구도  {stats.MaxHealth:0}      최고 속도  {stats.TopSpeedKmh:0} km/h",17,Paper,true);
        Label(new Rect(x,y+452,450,27),$"초기 가속  {stats.Acceleration:0.0} m/s²      조향 배율  ×{stats.Handling:0.00}",15,Muted);
        if(Button(new Rect(x,y+494,286,53),"시동 걸기    [ENTER]",true))Host.Begin();
        if(Button(new Rect(x+299,y+494,146,53),"게임 종료"))Application.Quit();
        Fill(new Rect(0,h-67,w,67), Ink);
        Label(new Rect(28,h-64,w-56,28), DrivingKeys, 16, Paper, false, false, TextAnchor.MiddleCenter);
        Label(new Rect(28,h-35,w-56,26), CameraKeys, 15, Muted, false, false, TextAnchor.MiddleCenter);
    }

    void Stroke(Vector2 a,Vector2 b,float width,Color color)
    {
        var d=b-a;
        var saved=GUI.matrix;
        GUI.matrix=saved*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
        Fill(new Rect(0,-width*.5f,d.magnitude,width),color);
        GUI.matrix=saved;
    }

    static Vector2 DialPoint(Vector2 centre,float radius,float degrees)
    {
        float a=degrees*Mathf.Deg2Rad;
        return centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
    }

    void MeterArc(Vector2 centre,float radius,float fraction,Color fill)
    {
        const int steps=30;
        float end=Mathf.Clamp01(fraction)*steps;
        for(int i=0;i<steps;i++){
            float a=135+i*9f;
            var from=DialPoint(centre,radius,a);
            var to=DialPoint(centre,radius,a+7.6f);
            Stroke(from,to,5f,Steel);
            if(i<end)Stroke(from,Vector2.Lerp(from,to,Mathf.Clamp01(end-i)),5f,fill);
        }
    }

    void Instruments()
    {
        var m=Host.Motor;
        float healthRatio=Mathf.Clamp01(Host.Health/m.MaxHealth);
        var hpColor=healthRatio<.30f?Danger:Mint;
        var left=new Vector2(78,h-75);
        Fill(new Rect(18,h-138,244,120),Ink);
        MeterArc(left,43,healthRatio,hpColor);
        MeterArc(left,32,m.Nitro/100f,Orange);
        Label(new Rect(left.x-25,left.y-13,50,26),m.Spec.Name,14,Paper,true,false,TextAnchor.MiddleCenter);
        Fill(new Rect(133,h-108,4,24),hpColor);
        Fill(new Rect(133,h-72,4,24),Orange);
        Label(new Rect(143,h-110,55,28),"차체",15,Paper,true);
        Label(new Rect(195,h-110,54,28),$"{Mathf.CeilToInt(100*healthRatio)}%",16,hpColor,true,false,TextAnchor.MiddleRight);
        Label(new Rect(143,h-74,55,28),"니트로",15,Paper,true);
        Label(new Rect(195,h-74,54,28),$"{Mathf.RoundToInt(m.Nitro)}%",16,Orange,true,false,TextAnchor.MiddleRight);

        var dial=new Rect(w-128*DialScale-15,h-96*DialScale-12,128*DialScale,96*DialScale);
        GUI.DrawTexture(dial,art["speedDial"]);
        int frame=Mathf.RoundToInt(60*Mathf.Clamp01(m.SpeedKmh/DialMaxKmh));
        var uv=new Rect(frame%9/9f,1-(frame/9+1)/7f,1/9f,1/7f);
        GUI.DrawTextureWithTexCoords(new Rect(dial.x+14*DialScale,dial.y+DialScale,92*DialScale,74*DialScale),art["speedNeedles"],uv);
        string gear=m.Gear<0?"R":m.Gear==0?"N":"D"+m.Gear;
        Digits(gear,dial.x+12*DialScale,dial.y+77*DialScale,2*DialScale,m.Boosting?Orange:Mint);
        Digits(Mathf.Clamp(Mathf.RoundToInt(m.SpeedKmh),0,999).ToString("000"),dial.x+48*DialScale,dial.y+75*DialScale,3*DialScale,Paper);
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
        var plate=new Rect(w-18-width,56,width,48);
        Fill(plate,new Color(.035f,.065f,.075f,.68f));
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
        Fill(new Rect(0,0,w,39), Ink);
        if(b.Level>lastHudLevel)levelPulseUntil=Time.unscaledTime+.85f;
        if(b.Level<lastHudLevel)levelPulseUntil=0;
        lastHudLevel=b.Level;
        float pulse=Mathf.Clamp01((levelPulseUntil-Time.unscaledTime)/.85f);
        Color xpColor=Color.Lerp(Mint,Paper,pulse);
        Fill(new Rect(0,39,w,6),Steel);
        Fill(new Rect(0,39,w*b.XP/b.XPNeeded,6),xpColor);
        int xpSegments=Mathf.Min(b.XPNeeded,24);
        for(int i=1;i<xpSegments;i++)Fill(new Rect(w*i/xpSegments-1,39,2,6),Ink);
        if(pulse>0)Fill(new Rect(0,45,w,2),new Color(1,.68f,.36f,pulse));
        Label(new Rect(21,0,245,39), $"LV. {b.Level:00}     XP  {b.XP} / {b.XPNeeded}", 17, xpColor, true);
        Label(new Rect(273,0,260,39), $"처치  {Host.Kills}      고철  {b.Scrap}", 17, Paper, true);
        bool gateOpen=Host.BossDead&&Host.Remaining<=0;
        float timer=gateOpen?Host.ExtractionRemaining:Host.Remaining;
        Label(new Rect(w/2-75,0,150,39),Clock(timer),27,timer<20?Danger:Paper,false,true,TextAnchor.MiddleCenter);
        Inventory();
        if (Button(new Rect(w-119,3,102,32),"정지  ESC")) Host.TogglePause();

        Vector3 delta = DeadlaneRun.Flat(Host.Destination-m.transform.position);
        int direction = (Mathf.RoundToInt((Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg-Yard.CameraYaw)/45)+16)%8;
        Fill(new Rect(18,57,314,61), Ink);
        Fill(new Rect(18,57,4,61), Host.AliveBossHP>0?Danger:Mint);
        Label(new Rect(30,59,26,31), Arrows[direction], 19, Mint, true);
        Label(new Rect(58,59,185,31), Host.Objective, 18, Paper, true);
        Label(new Rect(244,59,75,31), $"{delta.magnitude:0} m", 18, Paper, false, false, TextAnchor.MiddleRight);
        float untilBoss = DeadlaneRun.BossTime-(DeadlaneRun.RoundSeconds-Host.Remaining);
        string phase = Host.BossDead ? (gateOpen?"탈출로 개방 · 교환기로 진입":"남은 시간 0:00에 개방 · 교환기로 이동") : Host.AliveBossHP>0 ? $"파쇄왕 내구도   {Host.AliveBossHP}" : $"파쇄왕 출현까지   {Clock(untilBoss)}";
        if(b.Level==1&&!Host.BossDead&&Host.AliveBossHP<=0)phase=$"첫 개조  {b.XP}/{b.XPNeeded}  ·  충돌 공격 31 km/h";
        Label(new Rect(30,88,287,26), phase, 14, Muted);

        if(Event.current.type==EventType.Repaint)Instruments();
        if (Host.NearMachine) {
            string prompt = $"[F] 유물 교환   고철 {b.Scrap}/{RunBuild.RelicPrice}";
            if (Button(new Rect(w/2-133,h-72,266,47),prompt,b.CanDrawRelic)) Host.DrawRelic();
        }
        if (Host.ToastLeft>0 && !string.IsNullOrEmpty(Host.Toast)) {
            var r = new Rect(w/2-229,56,458,35);
            Fill(r,Ink); Label(r,Host.Toast,15,Paper,true,false,TextAnchor.MiddleCenter);
        }
    }

    Rect Panel(float width, float height, Color accent, string heading)
    {
        Fill(new Rect(0,0,w,h),new Color(.02f,.035f,.05f,.72f));
        Rect p = new Rect((w-width)/2,(h-height)/2,width,height);
        Fill(p,Ink); Fill(new Rect(p.x,p.y,p.width,5),accent);
        Label(new Rect(p.x+29,p.y+18,p.width-58,53),heading,31,Paper,true);
        return p;
    }

    void Workshop()
    {
        var b = Host.Build;
        var p = Panel(904,373,Orange,$"차량 개조   /   LV. {b.Level:00}");
        Label(new Rect(p.x+30,p.y+71,830,30),"장착할 장비를 선택하세요.",17,Muted);
        for (int i=0;i<3;i++) {
            int rank = i==0?b.WeaponRank:i==1?b.ArmorRank:b.EngineRank;
            bool capped = i==2 && rank>=RunBuild.MaxEngineRank;
            Rect c = new Rect(p.x+29+i*285,p.y+117,275,226);
            Color accent = i==0?Orange:i==1?Mint:Paper;
            Fill(c,c.Contains(Event.current.mousePosition)&&!capped?(Color)new Color32(50,66,70,255):Steel);
            Fill(new Rect(c.x,c.y,c.width,3),accent);
            Icon(i==0?"turret":i==1?"bumper":"engine",new Rect(c.x+16,c.y+15,82,75));
            string rankLabel = capped ? "최대 단계" : $"단계  {rank} → {rank+1}";
            Label(new Rect(c.x+107,c.y+22,151,48),rankLabel,16,accent,true);
            string name = i==0?"자동포":i==1?"강화 범퍼":"엔진 튜닝";
            Label(new Rect(c.x+17,c.y+94,c.width-34,37),name,25,Paper,true);
            string effect = i==0?(rank==0?"근거리 자동 사격을 시작합니다.":"발사 간격이 줄고 탄환 피해가 증가합니다.") :
                i==1?$"받는 피해가 감소하고 내구도를 {b.RepairAmount(22):0} 회복합니다." :
                capped?"최고 단계에 도달했습니다.":$"최고 속도  {Host.Motor.TopSpeedKmh:0} → {Host.Motor.TopSpeedKmh+13:0} km/h";
            Label(new Rect(c.x+17,c.y+133,c.width-34,52),effect,16,Paper);
            Label(new Rect(c.x+17,c.y+187,c.width-34,30),capped?"장착 완료":$"[{i+1}]   장착",16,accent,true);
            if (!capped && GUI.Button(c,GUIContent.none,GUIStyle.none)) Host.SelectUpgrade(i);
        }
    }

    void DrawResult()
    {
        var p=Panel(610,328,Mint,"유물 획득");
        Icon(Host.DrawIcon,new Rect(p.x+31,p.y+91,135,130));
        Label(new Rect(p.x+185,p.y+92,390,53),Host.DrawName,30,Mint,true);
        Label(new Rect(p.x+185,p.y+147,388,72),Host.DrawEffect,19,Paper);
        Label(new Rect(p.x+32,p.y+244,245,55),$"보유 고철  {Host.Build.Scrap}   ·   유물  {Host.Build.RelicCount}개",16,Muted);
        if (Button(new Rect(p.x+312,p.y+244,265,54),"주행 계속    [ENTER]",true)) Host.ResumeDraw();
    }

    void Pause()
    {
        var b=Host.Build;
        var p=Panel(780,460,Mint,Host.StageName+"  /  일시 정지");
        Label(new Rect(p.x+30,p.y+77,720,38),"보유 유물",20,Mint,true);
        if (b.RelicCount==0) Label(new Rect(p.x+30,p.y+122,715,49),$"처치한 감염체에서 고철을 모아 교환기에서 {RunBuild.RelicPrice}개로 유물을 획득하세요.",17,Muted);
        for (int i=0;i<b.OwnedRelics.Count;i++) {
            var relic=b.OwnedRelics[i];
            float y=p.y+121+i*40;
            Icon(relic.Icon,new Rect(p.x+30,y+2,32,32));
            Label(new Rect(p.x+72,y,155,36),relic.Name+(b.Count(relic)>1?" x"+b.Count(relic):""),17,Paper,true);
            Label(new Rect(p.x+228,y,519,36),relic.Effect,16,Muted);
        }
        Label(new Rect(p.x+30,p.y+280,720,45),DrivingKeys,15,Paper);
        Label(new Rect(p.x+30,p.y+325,720,40),CameraKeys,15,Muted);
        if(Button(new Rect(p.x+30,p.y+378,332,52),"주행 계속    [ESC]",true)) Host.TogglePause();
        if(Button(new Rect(p.x+377,p.y+378,180,52),"다시 시작")) Host.Begin();
        if(Button(new Rect(p.x+571,p.y+378,179,52),"타이틀로  [T]")) Host.ShowTitle();
    }

    void Outcome()
    {
        bool won=Host.Phase=="Win";
        var p=Panel(642,320,won?Mint:Danger,Host.StageName+(won?"  /  봉쇄 구역 탈출":"  /  주행 종료"));
        string summary=won?"파쇄왕을 처치하고 탈출 지점에 도착했습니다.":Host.Health<=0?"차체가 파손되었습니다.":"탈출 전에 구역이 봉쇄되었습니다.";
        Label(new Rect(p.x+30,p.y+80,580,48),summary,20,Paper);
        Label(new Rect(p.x+30,p.y+139,580,44),$"처치  {Host.Kills}     차량 레벨  {Host.Build.Level}     최고 속도  {Host.TravelPeak:0} km/h",18,Muted);
        Label(new Rect(p.x+30,p.y+181,580,32),$"주행  {Clock(DeadlaneRun.RoundSeconds-Host.Remaining+DeadlaneRun.ExtractionGrace-Host.ExtractionRemaining)}     회수한 유물  {Host.Build.RelicCount}개",16,Muted);
        if(Button(new Rect(p.x+30,p.y+238,336,53),"다시 달리기    [ENTER]",true)) Host.Begin();
        if(Button(new Rect(p.x+382,p.y+238,230,53),"타이틀로  [ESC]")) Host.ShowTitle();
    }
}
