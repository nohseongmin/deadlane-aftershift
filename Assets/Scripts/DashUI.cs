using UnityEngine;

public sealed class DashUI : MonoBehaviour
{
    public DeadlaneRun Host;
    static readonly Color Iron=new Color32(46,42,54,255), Black=new Color32(19,17,26,255),
        Shadow=new Color32(23,23,32,220), Rust=new Color32(125,57,51,255),
        Red=new Color32(255,109,64,255), Brass=new Color32(255,193,78,255),
        Bone=new Color32(255,252,241,255), Steel=new Color32(211,210,222,255),
        Fuel=new Color32(72,219,251,255);
    static readonly string[] Commands={"Drive","Select vehicle","Select area","Controls","Settings","Quit"};
    static readonly string[] Parts={"Autocannon","Reinforced Bumper","Engine Tune"};
    static readonly string[] ItemKeys={"turret","bumper","engine","salvageComb","landingBellows","vaporSpool","copperSuture"};
    static readonly string[] Arrows={"↑","↗","→","↘","↓","↙","←","↖"};
    const int VehicleCount=3, DialMaxKmh=240;
    enum Page { Main, Vehicle, Stage, Controls, Settings }
    const int MinGui=75, MaxGui=125, GuiStep=5;
    internal const int DefaultGui=85;
#if AFTERSHIFT_TEST
    internal const string GuiPreference="aftershift.test.guiPercent";
#else
    const string GuiPreference="aftershift.guiPercent";
#endif
    internal int GuiPercent {get;private set;}
    Page page;
    int row,relicRow;
    VehicleKind garageVehicle;
    bool garageDesert;
    string phase;
    float w,h,bootAt=-1,flashUntil;
    bool skipped;
    Vector2 pointer;
    bool pointerMoved,pointerReady,overControl;
    int hoveredRow=-1;
    int lastLevel;
    PitLettering letters,display;
    DriveAudio bus;
    Texture2D logo,door,dial,hands,items,status,bars,cardArt,counts;

    internal void LoadGuiScale()=>GuiPercent=Mathf.Clamp(PlayerPrefs.GetInt(GuiPreference,DefaultGui),MinGui,MaxGui);

    void Awake()
    {
        LoadGuiScale();
        letters=new PitLettering("ironType","ironMetrics",16);
        display=new PitLettering("ironDisplay","ironDisplayMetrics",32);
        bus=GetComponent<DriveAudio>();
        logo=Resources.Load<Texture2D>("Art/ironLogo");
        door=Resources.Load<Texture2D>("Art/ironDoor");
        dial=Resources.Load<Texture2D>("Art/pitSpeed");
        hands=Resources.Load<Texture2D>("Art/pitNeedles");
        items=Resources.Load<Texture2D>("Art/rallyItems");
        status=Resources.Load<Texture2D>("Art/pitStatus");
        bars=Resources.Load<Texture2D>("Art/pitBars");
        cardArt=Resources.Load<Texture2D>("Art/pitWorkshop");
        counts=Resources.Load<Texture2D>("Art/pitCount");
    }
    void Start()=>bootAt=Time.realtimeSinceStartup;

    static bool Press(KeyCode code)=>Input.GetKeyDown(code);
    static bool Confirm()=>Press(KeyCode.Return)||Press(KeyCode.KeypadEnter);
    static int Wrap(int value,int count)=>(value%count+count)%count;
    static bool Key(KeyCode a,KeyCode b)=>Press(a)||Press(b);
#if AFTERSHIFT_TEST
    internal int NavCues {get;private set;}
    internal int ConfirmCues {get;private set;}
#endif
    void Sound(string id){
#if AFTERSHIFT_TEST
        if(id=="nav")NavCues++;
        if(id=="confirm")ConfirmCues++;
#endif
        bus.Cue(id);
    }

    internal void FocusRow(int choice){
        if(choice==row)return;
        row=choice;Sound("nav");
        if(Host.Phase!="Title")return;
        if(page==Page.Vehicle&&row<VehicleCount)Host.Motor.SetVehicle((VehicleKind)row);
        if(page==Page.Stage&&row<2)Host.SelectStage(row==0);
    }

    void MoveRow(int delta,int count)=>FocusRow(Wrap(row+delta,count));

    void Update()
    {
        if(!Host||!Host.Motor)return;
        if(phase!=Host.Phase){phase=Host.Phase;page=Page.Main;row=0;relicRow=0;pointerReady=false;hoveredRow=-1;}
        bool esc=Press(KeyCode.Escape);
        int vertical=Key(KeyCode.S,KeyCode.DownArrow)?1:Key(KeyCode.W,KeyCode.UpArrow)?-1:0;
        int horizontal=Key(KeyCode.D,KeyCode.RightArrow)?1:Key(KeyCode.A,KeyCode.LeftArrow)?-1:0;
        if(page==Page.Settings){
            if(esc){Back();return;}
            if(vertical!=0)MoveRow(vertical,3);
            if(horizontal!=0)ChangeGuiScale(horizontal);
            else if(Confirm())SettingsAction(row);
            return;
        }
        switch(phase){
            case "Drive":
                if(esc)Host.TogglePause();
                else if(Press(KeyCode.F)&&!string.IsNullOrEmpty(Host.InteractionPrompt))Interact();
                break;
            case "Title":
                if(Input.anyKeyDown)skipped=true;
                if(page==Page.Controls){if(Confirm()||esc)Back();break;}
                if(page!=Page.Main&&esc){Back();break;}
                int count=page==Page.Vehicle?4:page==Page.Stage?3:Commands.Length;
                if(vertical!=0)MoveRow(vertical,count);
                else if(horizontal!=0){
                    if(page==Page.Stage||(page==Page.Main&&row==2)){
                        Host.SelectStage(!Host.Desert);if(page==Page.Stage)row=Host.Desert?0:1;
                    }else{
                        Host.Motor.SetVehicle((VehicleKind)Wrap((int)Host.Motor.Kind+horizontal,VehicleCount));
                        if(page==Page.Vehicle)row=(int)Host.Motor.Kind;
                    }
                    Sound("nav");
                }
                if(Key(KeyCode.Alpha1,KeyCode.Keypad1)||Key(KeyCode.Alpha2,KeyCode.Keypad2)){
                    bool desert=Key(KeyCode.Alpha1,KeyCode.Keypad1);
                    if(Host.Desert!=desert){Host.SelectStage(desert);Sound("nav");}
                    if(page==Page.Stage)row=desert?0:1;
                }
                if(Confirm())TitleAction(row);
                break;
            case "Pause":
                if(vertical!=0)MoveRow(vertical,4);
                int owned=Host.Build.OwnedRelics.Count;
                if(horizontal!=0&&owned>1)FocusRelic(Wrap(relicRow+horizontal,owned));
                if(esc)PauseAction(0);
                else if(Press(KeyCode.R))PauseAction(1);
                else if(Press(KeyCode.T))PauseAction(2);
                else if(Confirm())PauseAction(row);
                break;
            case "Upgrade":case "Draw":
                if(horizontal!=0||vertical!=0)MoveRow(horizontal!=0?horizontal:vertical,3);
                if(Key(KeyCode.Alpha1,KeyCode.Keypad1))SelectCard(0);
                else if(Key(KeyCode.Alpha2,KeyCode.Keypad2))SelectCard(1);
                else if(Key(KeyCode.Alpha3,KeyCode.Keypad3))SelectCard(2);
                else if(Confirm())SelectCard(row);
                break;
            case "Lost":case "Win":
                if(vertical!=0||horizontal!=0)MoveRow(vertical!=0?vertical:horizontal,2);
                if(esc||Press(KeyCode.T))OutcomeAction(1);
                else if(Press(KeyCode.R))OutcomeAction(0);
                else if(Confirm())OutcomeAction(row);
                break;
        }
    }

    internal void SelectCard(int choice){
        if(Host.Phase=="Draw"){Host.SelectRelic(choice);return;}
        if(Host.Phase!="Upgrade")return;
        if(choice==2&&Host.Build.EngineRank>=RunBuild.MaxEngineRank){Sound("cancel");return;}
        Host.SelectUpgrade(choice);
    }
    void Interact(){if(!Host.CanInteract)Sound("cancel");Host.Interact();}
    internal void OutcomeAction(int choice){Sound(choice==0?"confirm":"cancel");if(choice==0)Host.Begin();else Host.ShowTitle();}

    internal void Back(){
        // Hovering a garage option previews it. Only confirming a choice changes the loadout.
        if(page==Page.Vehicle)Host.Motor.SetVehicle(garageVehicle);
        else if(page==Page.Stage)Host.SelectStage(garageDesert);
        row=page==Page.Vehicle?1:page==Page.Stage?2:page==Page.Settings&&Host.Phase=="Title"?4:3;
        page=Page.Main;Sound("cancel");
    }

    internal void TitleAction(int choice){
        skipped=true;
        if(page==Page.Controls||(page==Page.Stage&&choice==2)||(page==Page.Vehicle&&choice==VehicleCount)){Back();return;}
        Sound("confirm");
        if(page==Page.Vehicle){Host.Motor.SetVehicle((VehicleKind)choice);page=Page.Main;row=1;return;}
        if(page==Page.Stage){Host.SelectStage(choice==0);page=Page.Main;row=2;return;}
        switch(choice){
            case 0:Host.Begin();break;
            case 1:garageVehicle=Host.Motor.Kind;page=Page.Vehicle;row=(int)garageVehicle;break;
            case 2:garageDesert=Host.Desert;page=Page.Stage;row=garageDesert?0:1;break;
            case 3:page=Page.Controls;row=0;break;
            case 4:page=Page.Settings;row=1;break;
            case 5:Application.Quit();break;
        }
    }

    void FocusRelic(int choice){if(relicRow!=choice){relicRow=choice;Sound("nav");}}

    internal void PauseAction(int choice)
    {
        Sound(choice==2?"cancel":"confirm");
        if(choice==0)Host.TogglePause();
        else if(choice==1)Host.Begin();
        else if(choice==2)Host.ShowTitle();
        else {page=Page.Settings;row=1;}
    }

    internal void ChangeGuiScale(int direction){
        int next=Mathf.Clamp(GuiPercent+System.Math.Sign(direction)*GuiStep,MinGui,MaxGui);
        if(next==GuiPercent)return;
        GuiPercent=next;
        PlayerPrefs.SetInt(GuiPreference,next);PlayerPrefs.Save();
        pointerReady=false;Sound("nav");
    }

    void SettingsAction(int choice){
        if(choice==2)Back();
        else ChangeGuiScale(choice==0?-1:1);
    }

    internal Vector2Int LayoutSize(int width,int height){
        float scale=GuiPercent/100f;
        // Full-page lists need room for every control, including Back, on a narrow window.
        bool fullPage=page!=Page.Settings&&(Host.Phase=="Title"||Host.Phase=="Pause"||
            Host.Phase=="Lost"||Host.Phase=="Win");
        if(fullPage)scale=Mathf.Min(scale,Mathf.Min(width/320f,height/216f));
        return new Vector2Int(Mathf.Max(1,Mathf.RoundToInt(width/scale)),Mathf.Max(1,Mathf.RoundToInt(height/scale)));
    }

    void OnGUI()
    {
        if(!Host||Host.Build==null)return;
        int pixels=DiscDisplay.PixelScale(Screen.width,Screen.height);
        int width=Screen.width/pixels,height=Screen.height/pixels;
        if(width<=0||height<=0)return;
        var size=LayoutSize(width,height);
        w=size.x;h=size.y;
        var margin=new Vector3(Mathf.Floor((Screen.width-width*pixels)*.5f),Mathf.Ceil((Screen.height-height*pixels)*.5f),0);
        var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(margin,Quaternion.identity,new Vector3(width*pixels/w,height*pixels/h,1));
        pointerMoved=false;overControl=false;
        if(Event.current.type==EventType.Repaint||Event.current.type==EventType.MouseMove){
            pointerMoved=pointerReady&&Event.current.mousePosition!=pointer;
            pointer=Event.current.mousePosition;pointerReady=true;
        }
        Paint();
        if(pointerMoved&&!overControl)hoveredRow=-1;
        GUI.matrix=old;
    }
    internal void RenderNative(RenderTexture target){
        if(!Host||Host.Build==null)return;
        w=target.width;h=target.height;
        var prior=RenderTexture.active;RenderTexture.active=target;
        PitCanvas.Begin(w,h);
        try{Paint();}finally{PitCanvas.End();RenderTexture.active=prior;}
    }
    void OnDestroy()=>PitCanvas.Dispose();
#if AFTERSHIFT_TEST
    internal void ReplayGarageInputs(){
        var second=new Rect(11,70,130,17);
        int nav=NavCues,confirm=ConfirmCues;
        MoveRow(1,Commands.Length);
        TitleAction(row);
        if(page!=Page.Vehicle||NavCues!=nav+1||ConfirmCues!=confirm+1)
            throw new System.InvalidOperationException("Garage navigation and confirm cues did not fire once.");
        Back();FocusRow(0);
        nav=NavCues;confirm=ConfirmCues;
        PointerRow(second,1,second.center,true,false);
        PointerRow(second,1,second.center,true,false);
        if(PointerRow(second,1,second.center,false,true))TitleAction(1);
        if(page!=Page.Vehicle||NavCues!=nav+1||ConfirmCues!=confirm+1)
            throw new System.InvalidOperationException("Garage hover/click should equal keyboard cue counts.");
        Back();FocusRow(0);
        var previousVehicle=Host.Motor.Kind;
        int nextVehicle=Wrap((int)previousVehicle+1,VehicleCount);
        TitleAction(1);FocusRow(nextVehicle);Back();
        if(Host.Motor.Kind!=previousVehicle)throw new System.InvalidOperationException("Garage Back kept the hovered vehicle.");
        TitleAction(1);TitleAction(nextVehicle);
        if((int)Host.Motor.Kind!=nextVehicle)throw new System.InvalidOperationException("Garage click did not confirm its vehicle.");
        Host.Motor.SetVehicle(previousVehicle);
        bool originalArea=Host.Desert;int otherArea=originalArea?1:0;
        TitleAction(2);FocusRow(otherArea);Back();
        if(Host.Desert!=originalArea)throw new System.InvalidOperationException("Garage Back kept the preview area.");
        TitleAction(2);TitleAction(otherArea);
        if(Host.Desert==originalArea)throw new System.InvalidOperationException("Garage area confirmation was lost.");
        Host.SelectStage(originalArea);FocusRow(0);
        Debug.Log("DEADLANE GARAGE PREVIEW PASS vehicle/area preview cancels and explicit selections persist.");
        Debug.Log("DEADLANE PIT MENU INPUT PASS key move/confirm and repeated hover/click each emitted 1 nav + 1 confirm.");
    }
#endif

    void Paint(){
        if(page==Page.Settings&&(Host.Phase=="Title"||Host.Phase=="Pause")){Settings();return;}
        switch(Host.Phase){
            case "Title":Title();break;
            case "Drive":Hud();break;
            case "Pause":Pause();break;
            case "Upgrade":case "Draw":ChoiceCards();break;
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
    static bool Hit(Rect r){
        if(PitCanvas.Painting)return false;
        // IMGUI may also activate a focused button from the keyboard. Update owns those keys.
        bool release=Event.current.rawType==EventType.MouseUp&&Event.current.button==0;
        return GUI.Button(r,GUIContent.none,GUIStyle.none)&&release;
    }

    bool Hover(Rect r)=>!PitCanvas.Painting&&pointerMoved&&r.Contains(pointer);

    bool PointerRow(Rect bounds,int choice,Vector2 point,bool moved,bool clicked){
        if(moved&&bounds.Contains(point)){
            overControl=true;
            if(choice!=row)FocusRow(choice);
            else if(hoveredRow!=choice)Sound("nav");
            hoveredRow=choice;
        }
        return clicked&&bounds.Contains(point);
    }

    bool Line(float x,float y,float width,string text,int index,bool selectable=true)
    {
        var r=new Rect(x,y,width,17);
        bool clicked=selectable&&!PitCanvas.Painting&&PointerRow(r,index,Event.current.mousePosition,pointerMoved,Hit(r));
        bool active=row==index;
        if(active){
            Box(x+3,y+1,width-7,14,Rust);Box(x+1,y+3,width-4,10,Rust);
            Box(x+4,y,width-11,1,Red);Box(x+3,y+15,width-8,1,Black);
            for(int i=0;i<4;i++)Box(x+5+i,y+4+i,1,7-i*2,Bone);
        }
        Text(x+13,y+1,text,active?Bone:Steel);
        return clicked;
    }

    void Title()
    {
        if(page==Page.Controls){Sheet("Controls","DRIVER'S HANDBOOK");Controls(16,57);
            if(Line(13,h-24,115,"Back",0))Back();return;}
        float y=Mathf.Max(3,(h-240)/2+4), x=4;
        Tex(door,x,y);Tex(logo,x+3,y+8);
        Text(x+11,y+45,page==Page.Main?"Garage":page==Page.Vehicle?"Select vehicle":"Select area",Brass);
        Box(x+10,y+61,122,1,Rust);
        string[] values=page==Page.Main?Commands:page==Page.Vehicle?
            new[]{DriveMotor.Stats(VehicleKind.Sedan).Name,DriveMotor.Stats(VehicleKind.Bike).Name,DriveMotor.Stats(VehicleKind.Van).Name,"Back"}:
            new[]{"Badlands","Port","Back"};
        for(int i=0;i<values.Length;i++)
            if(Line(x+7,y+64+i*17,130,values[i],i)){TitleAction(i);break;}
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
    }

    void Settings()
    {
        Instruments();
        const int width=182,height=97;
        float x=Mathf.Floor((w-width)/2),y=Mathf.Max(4,Mathf.Floor((h-height)/3));
        Box(x+2,y+2,width,height,Shadow);Box(x,y,width,height,Iron);
        Box(x+2,y+2,width-4,height-4,Black);Box(x+3,y+2,width-6,1,Brass);
        Text(x+9,y+7,"Settings",Brass);
        Text(x+9,y+27,"GUI size",Bone);Right(x+width-10,y+27,GuiPercent+"%",Bone);
        const int divisions=(MaxGui-MinGui)/GuiStep+1;
        for(int i=0;i<divisions;i++)
            Box(x+10+i*15,y+46,12,3,MinGui+i*GuiStep<=GuiPercent?Brass:Iron);
        if(Line(x+5,y+54,84,"Smaller",0))SettingsAction(0);
        if(Line(x+92,y+54,84,"Larger",1))SettingsAction(1);
        if(Line(x+5,y+75,78,"Back",2))Back();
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
        string[] actions={"Gas / brake / reverse","Steer","Handbrake / drift","Nitro","Use exchange / repair cache","Pause","Look around","Zoom / reset chase view"};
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
        string tally=$"LV{b.Level}  XP {b.XP}/{b.XPNeeded}";
        Box(2,6,letters.Width(tally)+6,16,Shadow);Text(5,6,tally,Bone);
        bool open=Host.BossDead&&Host.Remaining<=0;
        string clock=Clock(open?Host.ExtractionRemaining:Host.Remaining);
        float cw=display.Width(clock);
        display.Ink((w-cw)/2,6,clock,Host.Remaining<20?Red:Color.white);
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
        string prompt=Host.InteractionPrompt;
        if(!string.IsNullOrEmpty(prompt)){
            float pw=letters.Width(prompt)+12;var r=new Rect((w-pw)/2,h-Mathf.Max(status.height,dial.height)-23,pw,17);
            Box(r.x,r.y,r.width,r.height,Shadow);Box(r.x,r.y,2,r.height,Rust);Center(w/2,r.y+1,prompt,Host.CanInteract?Bone:Steel);
            if(Hit(r))Interact();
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
            float width=Mathf.Max(20,BadgeWidth(count)+2);
            if(right-width<left&&right<w-2){right=w-2;y+=18;}
            right-=width;Box(right,y,width-1,17,Shadow);Icon(key,right+1,y+1,16);
            Stack(count,right+width-1,y);
        }
        foreach(var r in b.OwnedRelics)Slot(r.Icon,b.Count(r));
        Slot("engine",b.EngineRank);Slot("bumper",b.ArmorRank);Slot("turret",b.WeaponRank);
        return y+16;
    }

    static int BadgeWidth(int count)=>count>1?(count.ToString().Length+1)*4+1:0;

    void Stack(int count,float right,float y){
        if(!PitCanvas.Painting||count<2)return;
        string label="x"+count;
        float x=right-BadgeWidth(count);
        Box(x,y,BadgeWidth(count),7,Black);
        for(int i=0;i<label.Length;i++){
            int n=label[i]=='x'?10:label[i]-'0';
            PitCanvas.Draw(new Rect(x+1+4*i,y+1,4,6),counts,Color.white,new Rect(n/11f,0,1/11f,1));
        }
    }

    void Instruments()
    {
        var m=Host.Motor;
        float x=3,y=h-status.height-3;
        Tex(status,x,y);

        void Bar(int left,int row,string label,float fraction,int value,Color color){
            const int levels=16,width=46,height=31;
            int filled=Mathf.CeilToInt(Mathf.Clamp01(fraction)*levels);
            PitCanvas.Draw(new Rect(x+left,y+3,width,height),bars,Color.white,
                new Rect(filled/(levels+1f),(1-row)*.5f,1f/(levels+1),.5f));
            Text(x+left+2,y+14,value.ToString(),Bone);
            Text(x+left+2,y+26,label,color);
        }
        float hull=Host.Phase=="Title"?m.MaxHealth:Host.Health;
        Bar(4,0,"Hull",hull/m.MaxHealth,Mathf.CeilToInt(hull),Brass);
        Bar(57,1,"Nitro",m.Nitro/100f,Mathf.CeilToInt(m.Nitro),Fuel);
        Text(x+6,y+41,"Scrap",Steel);
        Right(x+100,y+41,Host.Build.Scrap.ToString(),Brass);

        float dx=w-dial.width-3,dy=h-dial.height-3;
        Tex(dial,dx,dy);
        int needle=Mathf.RoundToInt(60*Mathf.Clamp01(m.SpeedKmh/DialMaxKmh));
        // The original 57 x 30 needle frames pivot at (28,27); the dial centre is (58,37).
        PitCanvas.Draw(new Rect(dx+30,dy+10,57,30),hands,Color.white,
            new Rect(needle%8/8f,1-(needle/8+1)/8f,1/8f,1/8f));
        string gear=m.Gear<0?"R":m.Gear==0?"N":"D"+m.Gear;
        Text(dx+5,dy+43,gear,m.Boosting?Red:Brass);
        string speed=Mathf.RoundToInt(m.SpeedKmh).ToString("000");
        float unitX=dx+dial.width-4-letters.Width("km/h");
        float speedLeft=dx+7+letters.Width("D1");
        display.Ink((speedLeft+unitX-display.Width(speed))/2,dy+38,speed,Color.white);
        Text(unitX,dy+43,"km/h",Steel);
    }


    void Pause()
    {
        var b=Host.Build;Sheet("Pause",Host.StageName+" / "+Host.Motor.Spec.Name);
        string[] cmd={"Resume","Restart","Garage","Settings"};
        for(int i=0;i<cmd.Length;i++)if(Line(10,69+19*i,109,cmd[i],i))PauseAction(i);
        float x=w<375?120:132;
        Text(x,67,$"Relics  {b.RelicCount}",Brass);
        if(b.RelicCount==0)Text(x,87,$"Collect {RunBuild.RelicPrice} Scrap and trade it for a relic at the exchange.",Steel,w-x-8);
        for(int i=0;i<b.OwnedRelics.Count;i++){
            var relic=b.OwnedRelics[i];float yy=82+i*15;
            Icon(relic.Icon,x,yy+1,14);Stack(b.Count(relic),x+17,yy);
            Text(x+19,yy,relic.Name,i==relicRow?Bone:Steel);
            if(i==relicRow)Box(x-4,yy+3,2,9,Fuel);
            var r=new Rect(x-4,yy,w-x-7,15);
            bool click=Hit(r);
            if(Hover(r)){
                overControl=true;
                if(relicRow==i&&hoveredRow!=cmd.Length+i)Sound("nav");
                hoveredRow=cmd.Length+i;FocusRelic(i);
            }
            if(click)FocusRelic(i);
        }
        if(b.OwnedRelics.Count>0)Text(x,84+b.OwnedRelics.Count*15,b.OwnedRelics[relicRow].Effect,Steel,w-x-6);
    }

    readonly string[] cardBenefits=new string[3];
#if AFTERSHIFT_TEST
    readonly Rect[] measuredCards=new Rect[3];
    internal void ReplayCardClick(int index){
        var bounds=measuredCards[index];
        if(bounds.width<=0||!PointerRow(bounds,index,bounds.center,true,true))
            throw new System.InvalidOperationException("The displayed card did not accept a pointer at its centre.");
        SelectCard(index);
    }
#endif

    void ChoiceCards(){
        var b=Host.Build;
        bool relics=Host.Phase=="Draw";
        if(relics&&b.RelicChoices.Count!=3)return;
        const int gap=5, margin=3, raised=3, shadow=2;
        float width=Mathf.Min(110,Mathf.Floor((w-2*margin-2*gap)/3));
        float firstX=Mathf.Floor((w-3*width-2*gap)/2);
        float inset=width<84?3:5,inside=width-2*inset;
        float artWidth=Mathf.Min(68,inside),artHeight=Mathf.Round(artWidth*26/62);
        float nameY=16+artHeight;
        int lines=2;
        for(int i=0;i<3;i++){
            string benefit;
            if(relics)benefit=b.RelicChoices[i].Effect;
            else if(i==0)benefit=b.WeaponRank==0?"Auto-fire\nat foes":
                letters.Width("Faster fire")>inside?"Rate up\nDMG up":"Faster fire\nDamage up";
            else if(i==1)benefit=$"Less harm\n+{b.RepairAmount(22):0} Hull";
            else benefit=b.EngineRank>=RunBuild.MaxEngineRank?"Max tune":"Top speed\n+13 km/h";
            cardBenefits[i]=WordWrap(benefit,inside);
            int n=1;foreach(char ch in cardBenefits[i])if(ch=='\n')n++;
            lines=Mathf.Max(lines,n);
        }
        float height=nameY+30+15*lines+3;
        float top=Mathf.Floor((h-height-raised-shadow)/2);
        for(int i=0;i<3;i++){
            float x=firstX+i*(width+gap);
            bool selected=i==row;
            float y=top+(selected?0:raised);
            var bounds=new Rect(x,y,width,height);
#if AFTERSHIFT_TEST
            if(PitCanvas.Painting)measuredCards[i]=bounds;
#endif
            bool clicked=!PitCanvas.Painting&&PointerRow(bounds,i,Event.current.mousePosition,pointerMoved,Hit(bounds));
            Color rim=selected?Brass:Steel;
            Box(x+3,y+height,width-4,shadow,Shadow);
            Box(x+2,y,width-4,height,rim);Box(x,y+2,width,height-4,rim);
            Box(x+2,y+2,width-4,height-4,Black);
            Box(x+2,y+2,width-4,12,selected?Rust:Iron);
            var relic=relics?b.RelicChoices[i]:null;
            string type=relics?"Relic":i==0?"Weapon":"Passive";
            int rank=relics?b.Count(relic):i==0?b.WeaponRank:i==1?b.ArmorRank:b.EngineRank;
            bool max=!relics&&i==2&&rank>=RunBuild.MaxEngineRank;
            string next=max?"MAX":$"{rank}→{rank+1}";
            string caption=$"{i+1} {type}";
            if(letters.Width(caption)+letters.Width(next)+3>inside)
                caption=relics?$"{i+1} Relic":i==0?$"{i+1} WPN":$"{i+1} PAS";
            if(!max&&letters.Width(caption)+letters.Width(next)+3>inside)next=$"R{rank+1}";
            Text(x+inset,y,caption,Bone);Right(x+width-inset,y,next,selected?Brass:Steel);
            float artX=x+Mathf.Floor((width-artWidth)/2);
            if(relics)Icon(relic.Icon,x+Mathf.Floor((width-artHeight)/2),y+15,artHeight);
            else PitCanvas.Draw(new Rect(artX,y+15,artWidth,artHeight),cardArt,Color.white,
                new Rect((i*78+8)/234f,5/36f,62/234f,26/36f));
            string name=relics?relic.Name:Parts[i];
            if(!relics&&i==0&&letters.Width(name)>inside)name="Auto-\ncannon";
            if(!relics&&i==1&&letters.Width("Reinforced")>inside)name="Bumper";
            Text(x+inset,y+nameY,name,Bone,inside);
            float effectY=y+nameY+29;
            Box(x+inset,effectY,width-2*inset,1,selected?Rust:Iron);
            Text(x+inset,effectY+1,cardBenefits[i],selected?Bone:Steel);
            if(selected)Box(x+3,y+height-2,width-6,1,Brass);
            if(clicked){SelectCard(i);return;}
        }
    }

    void Outcome()
    {
        bool won=Host.Phase=="Win";Sheet(won?"Escaped":"Run ended",Host.StageName+" / "+Host.Motor.Spec.Name);
        Text(13,64,won?"Crusher defeated. Extraction reached.":Host.Health<=0?"Hull destroyed.":"The area is sealed.",won?Brass:Red);
        float elapsed=DeadlaneRun.RoundSeconds-Host.Remaining+DeadlaneRun.ExtractionGrace-Host.ExtractionRemaining;
        Text(17,91,$"Run time    {Clock(elapsed)}\nTop speed    {Host.TravelPeak:0} km/h\nRelics    {Host.Build.RelicCount}",Bone);
        if(Line(13,157,119,"Drive again",0))OutcomeAction(0);
        if(Line(13,178,119,"Garage",1))OutcomeAction(1);
    }
}
