using UnityEngine;

public sealed class DashUI : MonoBehaviour
{
    public DeadlaneRun Host;
    static readonly Color Iron=new Color32(46,42,54,255), Black=new Color32(19,17,26,255),
        Shadow=new Color32(23,23,32,220), Rust=new Color32(125,57,51,255),
        Red=new Color32(255,109,64,255), Brass=new Color32(255,193,78,255),
        Bone=new Color32(255,252,241,255), Steel=new Color32(211,210,222,255),
        Fuel=new Color32(72,219,251,255), Health=new Color32(108,225,136,255);
    static readonly string[] Commands={"Drive","Select vehicle","Select area","Controls","Quit"};
    static readonly string[] Parts={"Autocannon","Reinforced Bumper","Engine Tune"};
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
    PitLettering letters,display;
    DriveAudio bus;
    Texture2D logo,door,dial,hands,items;

    void Awake()
    {
        letters=new PitLettering("ironType","ironMetrics",16);
        display=new PitLettering("ironDisplay","ironDisplayMetrics",32);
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

    internal void TitleAction(int choice)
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
                Center(w/2,h/2+8,"Checking ignition",Bone);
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
    string WordWrap(string text,float width)
    {
        if(letters.Width(text)<=width)return text;
        var result=new System.Text.StringBuilder(text.Length+8);
        int lineWidth=0,space=letters.Width(" ");
        foreach(string word in text.Split(' ')){
            if(word.Length==0)continue;
            int advance=letters.Width(word);
            if(lineWidth>0&&lineWidth+space+advance>width){result.Append('\n');lineWidth=0;}
            if(lineWidth>0){result.Append(' ');lineWidth+=space;}
            result.Append(word);lineWidth+=advance;
        }
        return result.ToString();
    }
    void Text(float x,float y,string value,Color color,float limit=float.PositiveInfinity){
        if(!PitCanvas.Painting)return;
        if(!float.IsPositiveInfinity(limit))value=WordWrap(value,limit);
        letters.Ink(x,y,value,color,limit);
    }
    void Center(float x,float y,string s,Color color)=>Text(x-letters.Width(s)/2f,y,s,color);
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
        if(page==Page.Controls){Sheet("Controls","DRIVER'S HANDBOOK");Controls(16,57);
            if(Line(13,h-36,115,"Back",0))Back();Footer("Enter / Esc  Back to garage");return;}
        float y=Mathf.Max(3,(h-240)/2+4), x=4;
        Tex(door,x,y);Tex(logo,x+3,y+8);
        Text(x+11,y+45,page==Page.Main?"Garage":page==Page.Vehicle?"Select vehicle":"Select area",Brass);
        Box(x+10,y+61,122,1,Rust);
        string[] values=page==Page.Main?Commands:page==Page.Vehicle?
            new[]{DriveMotor.Stats(VehicleKind.Sedan).Name,DriveMotor.Stats(VehicleKind.Bike).Name,DriveMotor.Stats(VehicleKind.Van).Name,"Back"}:
            new[]{"Badlands","Port","Back"};
        for(int i=0;i<values.Length;i++)
            if(Line(x+7,y+66+i*19,130,values[i],i)){TitleAction(i);break;}
        if(page==Page.Stage)Text(x+12,y+130,$"Crusher at {DeadlaneRun.BossTime/60:0}:00\nGate {DeadlaneRun.RoundSeconds/60:0}:00 · {DeadlaneRun.ExtractionGrace:0}s",Steel);
        string loadout=Host.StageName+" / "+Host.Motor.Spec.Name;
        float loadoutInset=Mathf.Min(10,(door.width-letters.Width(loadout))/2f);
        Text(x+loadoutInset,y+171,loadout,Bone);
        var spec=Host.Motor.Spec;
        float right=w-8;
        string speed=$"{spec.TopSpeedKmh:0} KM/H",hp=$"Hull {Host.Motor.MaxHealth:0}   Accel {spec.Acceleration:0.0}";
        float width=Mathf.Max(display.Width(speed),letters.Width(hp))+12;
        Box(right-width,h-68,width,41,Shadow);Box(right-width,h-68,width,1,Brass);
        Right(right-5,h-45,hp,Steel);display.Ink(right-5-display.Width(speed),h-68,speed,Color.white);
        Footer("↑↓ Select  Enter Confirm  ←→ Vehicle  1/2 Area");
    }

    void Footer(string text)
    {
        Box(0,h-18,w,18,Black);Box(0,h-18,w,1,Rust);Text(7,h-16,text,Steel);
    }

    void Sheet(string title,string subtitle)
    {
        Box(0,0,w,h,new Color32(23,21,31,235));
        Box(0,0,w,3,Rust);Box(0,3,w,1,Red);
        display.Ink(12,9,title,Color.white);Text(13,38,subtitle,Brass);
        Box(12,55,w-24,1,Fuel);
        for(int i=0;i<6;i++)Box(w-16-i*5,13+i,2,9,Rust);
    }

    void Controls(float x,float y)
    {
        string[] keys={"W / S","A / D","SPACE","SHIFT","F","ESC","Mouse / Q / R","Wheel / MMB"};
        string[] actions={"Gas / brake / reverse","Steer","Handbrake / drift","Nitro","Trade Scrap for a relic","Pause","Look around","Zoom / reset chase view"};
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
        string tally=$"LV{b.Level}  XP {b.XP}/{b.XPNeeded}   Kills {Host.Kills}   Scrap {b.Scrap}";
        if(letters.Width(tally)>w/2-43){
            tally=$"LV{b.Level}  XP {b.XP}/{b.XPNeeded}";
            string loot=$"Kills {Host.Kills}   Scrap {b.Scrap}";
            Box(3,h-56,letters.Width(loot)+6,16,Shadow);Text(6,h-56,loot,Bone);
        }
        Box(2,6,letters.Width(tally)+6,16,Shadow);Text(5,6,tally,Bone);
        bool open=Host.BossDead&&Host.Remaining<=0;
        string clock=Clock(open?Host.ExtractionRemaining:Host.Remaining);
        float cw=display.Width(clock);
        display.Ink((w-cw)/2,6,clock,Host.Remaining<20?Red:Color.white);
        Box(w-34,6,32,14,Shadow);Text(w-31,7,"ESC",Steel);
        if(Hit(new Rect(w-38,5,37,16)))Host.TogglePause();
        Vector3 delta=DeadlaneRun.Flat(Host.Destination-m.transform.position);
        int a=Wrap(Mathf.RoundToInt((Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg-Yard.CameraYaw)/45),8);
        string target=$"{Arrows[a]} {Host.Objective}  {delta.magnitude:0}m";
        float untilBoss=DeadlaneRun.BossTime-(DeadlaneRun.RoundSeconds-Host.Remaining);
        string objective=Host.BossDead?(open?"Gate open":"Gate opens at 0:00"):Host.AliveBossHP>0?$"Crusher {Host.AliveBossHP}":
            b.Level==1?"Ram at 31 km/h":$"Crusher {Clock(untilBoss)}";
        float tw=Mathf.Max(letters.Width(target),letters.Width(objective))+8;
        float targetY=tw+2>=w/2-cw/2-3?32:23;
        Box(2,targetY,tw,31,Shadow);Box(2,targetY,2,31,Fuel);
        Text(7,targetY,target,Bone);Text(7,targetY+15,objective,Steel);
        float toastY=Mathf.Max(targetY+33,Inventory(Mathf.Max(w/2+3,tw+5))+2);
        Instruments();
        if(PitCanvas.Painting&&Host.ToastLeft>0&&!string.IsNullOrEmpty(Host.Toast)){
            string message=WordWrap(Host.Toast,w-20);
            float size=letters.Width(message)+8;
            var lines=message.Split('\n');
            Box((w-size)/2,toastY,size,2+15*lines.Length,Shadow);
            for(int i=0;i<lines.Length;i++)Center(w/2,toastY+15*i,lines[i],Bone);
        }
        if(Host.NearMachine){
            string prompt=$"F  Trade  {b.Scrap}/{RunBuild.RelicPrice}";
            float pw=letters.Width(prompt)+12;var r=new Rect((w-pw)/2,h-22,pw,17);
            Box(r.x,r.y,r.width,r.height,Shadow);Box(r.x,r.y,2,r.height,Rust);Center(w/2,r.y+1,prompt,b.CanDrawRelic?Bone:Steel);
            if(Hit(r))Host.DrawRelic();
        }
    }

    float Inventory(float left)
    {
        var b=Host.Build;
        int n=(b.WeaponRank>0?1:0)+(b.ArmorRank>0?1:0)+(b.EngineRank>0?1:0)+b.OwnedRelics.Count;
        if(n==0)return 0;
        float right=w-2,y=32;
        void Slot(string key,int count){
            if(count<1)return;
            string number=count>1?"x"+count:"";
            float width=17+letters.Width(number);
            if(right-width<left&&right<w-2){right=w-2;y+=16;}
            right-=width;Box(right,y,width,16,Shadow);Icon(key,right+1,y,15);
            Text(right+16,y+2,number,Bone);
        }
        foreach(var r in b.OwnedRelics)Slot(r.Icon,b.Count(r));
        Slot("engine",b.EngineRank);Slot("bumper",b.ArmorRank);Slot("turret",b.WeaponRank);
        return y+16;
    }

    void Instruments()
    {
        var m=Host.Motor;
        float x=3,y=h-39;
        float barsX=x+5+Mathf.Max(letters.Width("Hull"),letters.Width("Nitro"))+6;
        const int segments=9, segmentPitch=4;
        float valueX=barsX+segments*segmentPitch+6+letters.Width("100");
        float panelWidth=valueX-x+3;
        Box(x,y,panelWidth,36,Shadow);Box(x,y,panelWidth,1,Steel);Box(x,y,2,36,Rust);
        void Meter(float yy,string id,float ratio,Color tint){
            Text(x+5,yy,id,Bone);
            for(int i=0;i<segments;i++){
                Box(barsX+i*segmentPitch,yy+3,3,8,Iron);
                Box(barsX+i*segmentPitch,yy+3,3,Mathf.Ceil(8*Mathf.Clamp01(segments*ratio-i)),tint);
            }
            Right(valueX,yy,Mathf.CeilToInt(ratio*100).ToString(),Bone);
        }
        float hp=Mathf.Clamp01(Host.Health/m.MaxHealth);
        Meter(y+1,"Hull",hp,hp<.3f?Red:Health);Meter(y+18,"Nitro",Mathf.Clamp01(m.Nitro/100),Fuel);
        float dx=w-dial.width-3,dy=h-dial.height-3;
        Tex(dial,dx,dy);
        if(PitCanvas.Painting){
            int n=Mathf.RoundToInt(60*Mathf.Clamp01(m.SpeedKmh/DialMaxKmh));
            // The needle pivot is pixel 28 of its frame, one pixel right of centre on the dial.
            PitCanvas.Draw(new Rect(dx+dial.width/2+1-28,dy+4,57,30),hands,Color.white,new Rect(n%8/8f,1-(n/8+1)/8f,1/8f,1/8f));
        }
        string gear=m.Gear<0?"R":m.Gear==0?"N":"D"+m.Gear;
        Text(dx+4,dy+36,gear,m.Boosting?Red:Brass);
        string speed=Mathf.RoundToInt(m.SpeedKmh).ToString("000");
        float unitX=dx+dial.width-3-letters.Width("km/h");
        // Reserve the same gear width in neutral, reverse and drive so the numerals stay put.
        float speedLeft=dx+4+letters.Width("D1");
        display.Ink((speedLeft+unitX-display.Width(speed))/2,dy+31,speed,Color.white);
        Text(unitX,dy+36,"km/h",Steel);
    }

    void Pause()
    {
        var b=Host.Build;Sheet("Pause",Host.StageName+" / "+Host.Motor.Spec.Name);
        string[] cmd={"Resume","Restart","Garage"};
        for(int i=0;i<3;i++)if(Line(10,69+19*i,109,cmd[i],i))PauseAction(i);
        float x=w<375?120:132;
        Text(x,67,$"Relics  {b.RelicCount}",Brass);
        if(b.RelicCount==0)Text(x,87,$"Collect {RunBuild.RelicPrice} Scrap and trade it for a relic at the exchange.",Steel,w-x-8);
        for(int i=0;i<b.OwnedRelics.Count;i++){
            var relic=b.OwnedRelics[i];float yy=82+i*15;
            Icon(relic.Icon,x,yy,14);
            Text(x+17,yy,relic.Name+" x"+b.Count(relic),i==relicRow?Bone:Steel);
            if(i==relicRow)Box(x-4,yy+3,2,9,Fuel);
            if(Hit(new Rect(x-4,yy,w-x-7,16))){relicRow=i;Sound("nav");}
        }
        if(b.OwnedRelics.Count>0)Text(x,84+b.OwnedRelics.Count*15,b.OwnedRelics[relicRow].Effect,Steel,w-x-6);
        Text(15,137,"W/S  Gas / brake\nA/D  Steer\nSpace  Drift\nShift  Nitro",Steel);
        Footer(b.RelicCount>0?"Esc Resume  R Restart  T Garage  ←→ Relics":"Esc Resume  R Restart  T Garage");
    }

    void Workshop()
    {
        var b=Host.Build;Sheet("Vehicle upgrades",$"Workshop / LV {b.Level:00}");
        for(int i=0;i<3;i++){
            if(Line(10,67+i*34,160,$"{i+1}  {Parts[i]}",i))Host.SelectUpgrade(i);
            Text(25,83+i*34,i==0?"Weapon":"Passive",Brass);
        }
        int index=Mathf.Clamp(row,0,2),now=index==0?b.WeaponRank:index==1?b.ArmorRank:b.EngineRank;
        float x=174;
        Icon(ItemKeys[index],x,64,44);
        Text(x+46,72,index==0?"Weapon":"Passive",Brass);
        Text(x+46,88,index==2&&now>=RunBuild.MaxEngineRank?"Max rank":$"Rank {now} → {now+1}",Bone);
        (display.Width(Parts[index])<=w-x-8?display:letters).Ink(x,117,Parts[index],Color.white);
        string effect=index==0?(now==0?"Automatically fires at nearby infected.":"Increases fire rate and bullet damage."):
            index==1?$"Reduces incoming damage and restores {b.RepairAmount(22):0} Hull.":
            now>=RunBuild.MaxEngineRank?"This upgrade is at max rank.":$"Top speed: {Host.Motor.TopSpeedKmh:0} → {Host.Motor.TopSpeedKmh+13:0} km/h";
        Text(x,149,effect,Steel,w-x-10);
        Footer("↑↓ Select  Enter Equip  1/2/3 Quick equip");
    }

    void Draw()
    {
        var b=Host.Build;Sheet("Relic acquired","Scrap exchange");
        int copies=0;foreach(var r in b.OwnedRelics)if(r.Icon==Host.DrawIcon)copies=b.Count(r);
        Icon(Host.DrawIcon,20,66,78);float x=115;
        (display.Width(Host.DrawName)<=w-x-8?display:letters).Ink(x,72,Host.DrawName,Color.white);
        Text(x,101,$"Owned x{copies}  /  Scrap {b.Scrap}",Brass);
        Text(x,126,Host.DrawEffect,Steel,w-x-12);
        if(Line(12,h-49,114,"Resume",0))Host.ResumeDraw();
        Footer("Enter / F  Resume");
    }

    void Outcome()
    {
        bool won=Host.Phase=="Win";Sheet(won?"Escaped":"Run ended",Host.StageName+" / "+Host.Motor.Spec.Name);
        Text(13,64,won?"Crusher defeated. Extraction reached.":Host.Health<=0?"Hull destroyed.":"The area is sealed.",won?Brass:Red);
        float elapsed=DeadlaneRun.RoundSeconds-Host.Remaining+DeadlaneRun.ExtractionGrace-Host.ExtractionRemaining;
        Text(17,91,$"Run time    {Clock(elapsed)}\nKills      {Host.Kills}\nTop speed    {Host.TravelPeak:0} km/h\nRelics    {Host.Build.RelicCount}",Bone);
        if(Line(13,157,119,"Drive again",0))Host.Begin();
        if(Line(13,178,119,"Garage",1))Host.ShowTitle();
        Footer("Enter Restart  Esc Garage");
    }
}
