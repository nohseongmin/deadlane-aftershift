using UnityEngine;

static class VehicleSculpt {
    const uint Rubber=0x252532, Rim=0xaeb8ae, Glass=0x365368, DarkGlass=0x172d41, Reflection=0x769c9e;
    const uint Blue=0x3e6386, DarkBlue=0x263e5c, Orange=0xf48b34, Cream=0xeee0b9, Teal=0x368e87;
    const uint Red=0xee4944, Lamp=0xffe19a, Steel=0x626f77;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    // A cross section defines one slice of the pressed body, with rolled sills and chamfered shoulders.
    static Vector3[] Section(float z,float width,float low,float high,float roof){
        float lip=(high-low)*.18f;
        return new[]{V(-width*.88f,low,z),V(-width,low+lip,z),V(-width,high-lip,z),V(-roof,high,z),
            V(roof,high,z),V(width,high-lip,z),V(width,low+lip,z),V(width*.88f,low,z)};
    }
    static void Ends(FacetBuilder b,Vector3[] back,Vector3[] front,uint color){
        b.Cap(back,color,Vector3.back);b.Cap(front,color,Vector3.forward);
    }
    static void Fascia(FacetBuilder b,float x,float y,float z,float w,float h,uint color){
        var dx=Vector3.right*(w*.5f);var dy=Vector3.up*(h*.5f);var p=V(x,y,z);
        b.Panel(p-dx-dy,p+dx-dy,p+dx+dy,p-dx+dy,color,z>0?Vector3.forward:Vector3.back);
    }
    static void Stripe(FacetBuilder b,float x,float z0,float y0,float z1,float y1,float width){
        b.Panel(V(x-width,y0,z0),V(x+width,y0,z0),V(x+width,y1,z1),V(x-width,y1,z1),Orange,Vector3.up);
    }
    static void Axle(FacetBuilder b,float x,float z,float radius,float thick,bool bike){
        var p=V(x,radius,z);b.Joint(p,1,0);
        int faces=bike?10:8;
        var axis=Vector3.right;
        b.Limb(p-axis*thick*.50f,p+axis*thick*.50f,radius,radius,radius,radius,Rubber,faces);
        for(int i=0;i<faces;i++){
            float a=(i+.5f)*2*Mathf.PI/faces,beta=(i+1.5f)*2*Mathf.PI/faces;
            var treadA=p+V(0,Mathf.Sin(a),Mathf.Cos(a))*(radius+.003f);
            var treadB=p+V(0,Mathf.Sin(beta),Mathf.Cos(beta))*(radius+.003f);
            var half=axis*thick*.495f;
            b.Paint(treadA-half,treadA+half,treadB+half,treadB-half,14,treadA+treadB-2*p,0,1,i%2*.5f,(i%2+1)*.5f);
        }
        for(int side=-1;side<=1;side+=2){
            if(!bike&&side*x<0)continue;
            var hub=p+axis*(side*thick*.51f);
            b.Limb(hub,hub+axis*side*.022f,radius*.66f,radius*.61f,radius*.66f,radius*.61f,Steel,faces);
            var plane=hub+axis*side*.028f;
            for(int k=0;k<4;k++){
                float a=k*Mathf.PI*.5f;
                var spoke=V(0,Mathf.Cos(a),Mathf.Sin(a));var t=V(0,-spoke.z,spoke.y);
                var v=plane+spoke*(radius*.56f);var u=plane+spoke*(radius*.13f);
                b.Panel(u-t*.021f,u+t*.021f,v+t*.039f,v-t*.039f,Rim,axis*side);
            }
            b.Limb(plane,plane+axis*side*.012f,radius*.21f,radius*.21f,radius*.21f,radius*.21f,bike?Orange:Rubber,8);
        }
        b.Rigid();
    }
    public static Mesh Build(VehicleKind kind){
        var b=new FacetBuilder();
        if(kind==VehicleKind.Bike)Motorcycle(b);else Body(b,kind==VehicleKind.Van);
        return b.Finish(kind.ToString());
    }
    static void Body(FacetBuilder b,bool van){
        float w=van?1.22f:1.13f, z=van?2.32f:2.06f;
        var tail=Section(-z,w*.94f,.39f,.90f,w*.83f);
        var middle=Section(-z*.80f,w,.35f,van?1.15f:1.01f,w*.90f);
        var forward=Section(z*.71f,w,.35f,van?1.13f:.91f,w*.90f);
        var nose=Section(z,w*.90f,.40f,van?.96f:.77f,w*.83f);
        uint body=van?Teal:Blue;
        b.Connect(tail,middle,body);b.Connect(middle,forward,body);b.Connect(forward,nose,body);Ends(b,tail,nose,body);
        // Inset tyres, dark rocker panels, tailgate seam and lamp clusters.
        float r=van?.43f:.38f,axle=van?1.49f:1.36f;
        for(int s=-1;s<=1;s+=2){
            Axle(b,s*(w-.07f),-axle,r,.31f,false);Axle(b,s*(w-.07f),axle,r,.31f,false);
            float side=s*(w+.008f);
            b.Panel(V(side,.44f,-axle+.29f),V(side,.42f,axle-.29f),V(side,.56f,axle-.29f),V(side,.57f,-axle+.29f),van?0x2c615f:DarkBlue,Vector3.right*s);
            Fascia(b,s*w*.66f,.75f,-z-.015f,van?.25f:.54f,van?.31f:.19f,Red);
            Fascia(b,s*w*.69f,.70f,z+.015f,.43f,.17f,Lamp);
            if(!van){
                Fascia(b,s*w*.53f,.75f,-z-.024f,.15f,.12f,0xf89355);
                Fascia(b,s*w*.73f,.75f,-z-.025f,.035f,.19f,DarkBlue);
                b.Panel(V(side,.58f,-.64f),V(side,.60f,-.46f),V(side,.70f,-.32f),V(side,.64f,-.53f),0x748293,s*Vector3.right);
            }
            Fascia(b,s*w*.81f,.68f,z+.022f,.10f,.13f,Orange);
        }
        Fascia(b,0,.57f,-z-.023f,1.96f,.105f,Steel);
        Fascia(b,0,.57f,z+.023f,1.85f,.095f,Steel);
        Fascia(b,0,.69f,z+.021f,.70f,.19f,Rubber);
        for(int slat=-2;slat<=2;slat++)Fascia(b,slat*.12f,.69f,z+.025f,.035f,.13f,Steel);
        Fascia(b,0,.59f,-z-.026f,.38f,.12f,Cream);
        b.Limb(V(-.74f,.38f,-z+.13f),V(-.74f,.38f,-z-.12f),.093f,.093f,.068f,.068f,Steel,8);
        b.Limb(V(-.74f,.38f,-z-.121f),V(-.74f,.38f,-z-.127f),.064f,.064f,.045f,.045f,Rubber,8);
        if(van)VanTop(b,w,z);else SedanTop(b,w,z);
        if(!van){
            // The tail recess and lens covers are one painted pressing between the flared wings.
            b.Paint(V(-1.01f,.475f,-z-.044f),V(1.01f,.475f,-z-.044f),V(.99f,.911f,-z-.044f),V(-.99f,.911f,-z-.044f),0,Vector3.back,0,1,.04f,.72f);
            b.Paint(V(1.0f,.505f,z+.043f),V(-1.0f,.505f,z+.043f),V(-.94f,.773f,z+.043f),V(.94f,.773f,z+.043f),3,Vector3.forward,0,1,.04f,.70f);
        }
    }
    static void SedanTop(FacetBuilder b,float w,float z){
        var rear=Section(-1.48f,.96f,.91f,1.02f,.85f);
        var backTop=Section(-.77f,.91f,.94f,1.54f,.72f);
        var frontTop=Section(.36f,.90f,.93f,1.53f,.73f);
        var cowl=Section(1.08f,.99f,.88f,.99f,.89f);
        b.Connect(rear,backTop,Blue);b.Connect(backTop,frontTop,Blue);b.Connect(frontTop,cowl,Blue);
        Ends(b,rear,cowl,Blue);
        b.Panel(V(-.83f,1.095f,-1.41f),V(.83f,1.095f,-1.41f),V(.67f,1.503f,-.85f),V(-.67f,1.503f,-.85f),DarkGlass,Vector3.back);
        b.Panel(V(-.70f,1.137f,-1.36f),V(.73f,1.137f,-1.36f),V(.66f,1.477f,-.90f),V(-.62f,1.477f,-.90f),Glass,Vector3.back);
        b.Panel(V(-.51f,1.15f,-1.35f),V(-.37f,1.15f,-1.35f),V(-.12f,1.471f,-.915f),V(-.25f,1.471f,-.915f),Reflection,Vector3.back);
        b.Panel(V(-.87f,1.04f,1.04f),V(.87f,1.04f,1.04f),V(.67f,1.527f,.40f),V(-.67f,1.527f,.40f),Glass,Vector3.forward);
        b.Paint(V(-.795f,1.097f,-1.435f),V(.795f,1.097f,-1.435f),V(.642f,1.507f,-.88f),V(-.642f,1.507f,-.88f),1,Vector3.back);
        b.Paint(V(.84f,1.045f,1.06f),V(-.84f,1.045f,1.06f),V(-.635f,1.53f,.42f),V(.635f,1.53f,.42f),1,Vector3.forward,.07f,.91f);
        b.Paint(V(-.70f,1.564f,-.77f),V(.70f,1.564f,-.77f),V(.72f,1.554f,.36f),V(-.72f,1.554f,.36f),4,Vector3.up);
        b.Paint(V(-.91f,.931f,1.46f),V(.91f,.931f,1.46f),V(.84f,.795f,z),V(-.84f,.795f,z),4,Vector3.up,.03f,.96f,0,.58f);
        for(int s=-1;s<=1;s+=2){
            var outwards=s*Vector3.right;
            float x=s*1.148f;
            b.Paint(V(x,.459f,-.98f),V(x,.461f,.98f),V(x,.908f,.90f),V(x,.953f,-.94f),2,outwards);
            float cx=s*1.07f;
            // An actual faceted flare around each wheel changes the rear and side silhouettes.
            foreach(float axle in new[]{-1.36f,1.36f}){
                for(int rib=0;rib<5;rib++){
                    float a=rib*Mathf.PI/5f,beta=(rib+1)*Mathf.PI/5f;
                    var innerA=V(s*1.246f,.39f+.443f*Mathf.Sin(a),axle+.475f*Mathf.Cos(a));
                    var innerB=V(s*1.246f,.39f+.443f*Mathf.Sin(beta),axle+.475f*Mathf.Cos(beta));
                    var crownA=V(s*1.268f,.39f+.537f*Mathf.Sin(a),axle+.566f*Mathf.Cos(a));
                    var crownB=V(s*1.268f,.39f+.537f*Mathf.Sin(beta),axle+.566f*Mathf.Cos(beta));
                    var bodyA=V(cx,.39f+.575f*Mathf.Sin(a),axle+.60f*Mathf.Cos(a));
                    var bodyB=V(cx,.39f+.575f*Mathf.Sin(beta),axle+.60f*Mathf.Cos(beta));
                    b.Panel(innerA,innerB,crownB,crownA,DarkBlue,outwards);
                    b.Panel(crownA,crownB,bodyB,bodyA,rib<2?0x4b7390u:0x3d607bu,outwards+Vector3.up*.7f);
                }
            }
            foreach(float offset in new[]{-.53f,.18f}){
                float xx=s*.933f;
                b.Panel(V(xx,1.05f,offset-.25f),V(xx,1.05f,offset+.28f),
                    V(s*.929f,1.421f,offset+.16f),V(s*.929f,1.421f,offset-.17f),DarkGlass,Vector3.right*s);
                float uv=offset<0?.06f:.50f;
                b.Paint(V(s*.941f,1.082f,offset-.218f),V(s*.941f,1.082f,offset+.249f),
                    V(s*.938f,1.397f,offset+.124f),V(s*.938f,1.397f,offset-.133f),1,Vector3.right*s,uv,uv+.41f,.18f,.82f);
            }
            b.Chunk(V(s*1.095f,1.10f,.51f),V(.19f,.14f,.29f),DarkBlue);
            Stripe(b,s*.205f,-.77f,1.554f,.36f,1.544f,.102f);
            Stripe(b,s*.205f,-z,.902f,-z*.80f,1.015f,.102f);
            Stripe(b,s*.205f,.99f,.947f,z*.71f,.916f,.102f);
            Stripe(b,s*.205f,z*.71f,.916f,z,.778f,.102f);
            Fascia(b,s*.20f,.77f,-z-.018f,.20f,.235f,Orange);
        }
        // Slim lip and its two feet cast an asymmetric shadow across the tail.
        for(int s=-1;s<=1;s+=2)b.Chunk(V(s*.73f,1.00f,-1.82f),V(.10f,.16f,.18f),DarkBlue);
        b.Chunk(V(0,1.085f,-1.84f),V(2.07f,.085f,.28f),DarkBlue,1);
        // Raised end fences and the forward-facing scoop distinguish the rally body in silhouette.
        for(int s=-1;s<=1;s+=2){
            b.Panel(V(s*1.02f,1.04f,-2.04f),V(s*1.02f,1.025f,-1.65f),V(s*1.02f,1.16f,-1.73f),V(s*1.02f,1.235f,-2.02f),0x273a48,s*Vector3.right);
        }
        var scoopBack=Section(.99f,.24f,.965f,.977f,.23f);
        var scoopFront=Section(1.41f,.29f,.937f,1.105f,.23f);
        b.Connect(scoopBack,scoopFront,DarkBlue);b.Cap(scoopFront,Rubber,Vector3.forward);
        b.Paint(V(.245f,.964f,1.42f),V(-.245f,.964f,1.42f),V(-.216f,1.086f,1.42f),V(.216f,1.086f,1.42f),15,Vector3.forward);
    }
    static void VanTop(FacetBuilder b,float w,float z){
        var rear=Section(-z+.025f,1.15f,.87f,2.30f,1.01f);
        var cargo=Section(-1.92f,1.20f,.91f,2.40f,1.04f);
        var cab=Section(.84f,1.18f,.92f,2.36f,1.02f);
        var nose=Section(1.96f,1.08f,.93f,1.31f,.94f);
        b.Connect(rear,cargo,Cream);b.Connect(cargo,cab,Cream);b.Connect(cab,nose,Cream);Ends(b,rear,nose,Cream);
        float back=-z+.019f;
        Fascia(b,0,1.58f,back,.035f,1.38f,Steel);
        for(int s=-1;s<=1;s+=2){
            Fascia(b,s*.52f,1.88f,back-.003f,.79f,.40f,DarkGlass);
            Fascia(b,s*.51f,1.92f,back-.006f,.64f,.23f,Glass);
            Fascia(b,s*.15f,1.44f,back-.005f,.20f,.055f,Steel);
            Fascia(b,s*.99f,1.03f,back-.004f,.15f,.29f,Red);
            float inner=s*.035f,outer=s*.90f;
            b.Paint(V(inner,.933f,back-.014f),V(outer,.933f,back-.014f),V(outer,1.564f,back-.014f),V(inner,1.564f,back-.014f),5,Vector3.back,s<0?.13f:.50f,s<0?.51f:.98f,.035f,.57f);
            b.Paint(V(s*.52f-.34f,1.754f,back-.014f),V(s*.52f+.34f,1.754f,back-.014f),V(s*.52f+.34f,2.021f,back-.014f),V(s*.52f-.34f,2.021f,back-.014f),1,Vector3.back,s<0?.04f:.51f,s<0?.49f:.96f,.13f,.88f);
            float side=s*1.203f;
            b.Panel(V(side,1.06f,-1.9f),V(side,1.06f,.80f),V(side,1.15f,.80f),V(side,1.15f,-1.9f),Orange,s*Vector3.right);
            // Sliding cargo-door pressing, guide rail, recessed handle and rear quarter vents.
            float door=s*1.217f;
            b.Paint(V(s*1.226f,1.22f,-1.87f),V(s*1.226f,1.22f,.62f),V(s*1.226f,2.135f,.62f),V(s*1.226f,2.135f,-1.87f),5,s*Vector3.right);
            b.Panel(V(door,1.28f,-.90f),V(door,1.28f,-.866f),V(door,2.14f,-.866f),V(door,2.14f,-.90f),0xb3a58d,s*Vector3.right);
            b.Panel(V(door,1.28f,.48f),V(door,1.28f,.52f),V(door,2.14f,.52f),V(door,2.14f,.48f),0xb3a58d,s*Vector3.right);
            b.Panel(V(door,2.106f,-.90f),V(door,2.106f,.52f),V(door,2.14f,.52f),V(door,2.14f,-.90f),0xc0b19a,s*Vector3.right);
            b.Panel(V(door,1.62f,.28f),V(door,1.62f,.44f),V(door,1.68f,.44f),V(door,1.68f,.28f),Steel,s*Vector3.right);
            for(int i=0;i<3;i++){
                float height=1.80f+i*.10f;
                b.Panel(V(door,height,-1.70f),V(door,height,-1.18f),V(door,height+.035f,-1.14f),V(door,height+.035f,-1.66f),0xb3a58d,s*Vector3.right);
            }
            b.Panel(V(s*1.19f,1.43f,.69f),V(s*1.117f,1.39f,1.76f),V(s*1.06f,2.12f,1.01f),V(s*1.12f,2.15f,.69f),Glass,s*Vector3.right);
            b.Chunk(V(s*1.25f,1.55f,1.30f),V(.22f,.28f,.26f),Steel);
            // Pressed roof strengthening ribs and rain gutters.
            b.Limb(V(s*.89f,2.40f,-1.86f),V(s*.87f,2.365f,.72f),.035f,.035f,.038f,.038f,Steel,6);
        }
        b.Panel(V(-.99f,1.41f,1.875f),V(.99f,1.41f,1.875f),V(.92f,2.22f,1.010f),V(-.92f,2.22f,1.010f),DarkGlass,Vector3.forward);
        b.Panel(V(-.86f,1.48f,1.81f),V(-.23f,1.48f,1.81f),V(.43f,2.17f,1.065f),V(-.21f,2.17f,1.065f),Reflection,Vector3.forward);
        b.Paint(V(.96f,1.43f,1.906f),V(-.96f,1.43f,1.906f),V(-.903f,2.235f,1.056f),V(.903f,2.235f,1.056f),1,Vector3.forward);
        // A roof extractor with a louvred rear and raised longitudinal rain guards.
        var boxBack=Section(-1.24f,.65f,2.39f,2.65f,.54f);var boxFront=Section(-.27f,.62f,2.39f,2.52f,.56f);
        b.Connect(boxBack,boxFront,0xb0aa95);Ends(b,boxBack,boxFront,Steel);
        b.Paint(V(-.54f,2.418f,-1.25f),V(.54f,2.418f,-1.25f),V(.51f,2.62f,-1.25f),V(-.51f,2.62f,-1.25f),15,Vector3.back);
    }
    static void Motorcycle(FacetBuilder b){
        Axle(b,0,-.86f,.36f,.22f,true);Axle(b,0,.85f,.36f,.18f,true);
        b.Limb(V(0,.39f,-.84f),V(0,.59f,.38f),.10f,.15f,.09f,.12f,Steel);
        for(int s=-1;s<=1;s+=2){
            b.Limb(V(s*.13f,.36f,.85f),V(s*.16f,1.02f,.44f),.04f,.045f,.04f,.045f,Rim);
            b.Limb(V(s*.17f,.50f,-.79f),V(s*.17f,.77f,-.37f),.05f,.05f,.05f,.05f,Orange);
        }
        var rear=Section(-1.15f,.15f,.73f,.86f,.13f);var seat=Section(-.62f,.24f,.71f,.90f,.22f);
        var tank=Section(.22f,.30f,.57f,1.08f,.18f);var nose=Section(.62f,.23f,.65f,.96f,.16f);
        b.Connect(rear,seat,Teal);b.Connect(seat,tank,Teal);b.Connect(tank,nose,Teal);Ends(b,rear,nose,Teal);
        Fascia(b,0,.80f,-1.16f,.24f,.11f,Red);Fascia(b,0,.83f,.63f,.32f,.20f,Lamp);
        b.Chunk(V(0,.92f,-.45f),V(.48f,.12f,.60f),Rubber);
        b.Chunk(V(0,.5f,-.04f),V(.52f,.39f,.48f),Steel);
        b.Limb(V(.26f,.46f,-.15f),V(.31f,.53f,-.92f),.076f,.088f,.076f,.088f,Rim);
        // A forward crouch, visor, articulated knees and gloved hands belong to the rider silhouette.
        b.Limb(V(0,.98f,-.44f),V(0,1.35f,-.10f),.24f,.31f,.17f,.20f,0x287676,8);
        b.Paint(V(-.156f,1.093f,-.577f),V(.156f,1.093f,-.577f),V(.226f,1.449f,-.264f),V(-.226f,1.449f,-.264f),7,Vector3.back);
        for(int s=-1;s<=1;s+=2){
            // Projecting side shrouds and the narrow saddle retain a visible gap over the motor.
            b.Paint(V(s*.259f,.569f,-.34f),V(s*.235f,.545f,.57f),V(s*.238f,.938f,.66f),V(s*.302f,1.052f,.09f),6,s*Vector3.right);
            b.Panel(V(s*.238f,.938f,.66f),V(s*.302f,1.052f,.09f),V(s*.21f,1.17f,.16f),V(s*.173f,1.104f,.63f),Teal,Vector3.up);
            b.Limb(V(s*.21f,.99f,-.43f),V(s*.30f,.66f,.06f),.13f,.095f,.12f,.09f,DarkBlue);
            b.Limb(V(s*.30f,.66f,.06f),V(s*.27f,.52f,-.29f),.09f,.10f,.09f,.10f,Rubber);
            b.Limb(V(s*.25f,1.32f,-.12f),V(s*.33f,1.14f,.11f),.095f,.08f,.09f,.065f,Teal);
            b.Limb(V(s*.33f,1.14f,.11f),V(s*.26f,1.14f,.41f),.075f,.065f,.078f,.068f,Rubber);
        }
        b.Limb(V(0,1.38f,-.08f),V(0,1.55f,-.02f),.20f,.235f,.20f,.23f,0xffb52e,9);
        b.Limb(V(0,1.55f,-.02f),V(0,1.67f,-.01f),.235f,.14f,.23f,.15f,0xffcd46,9);
        b.Panel(V(-.18f,1.47f,.16f),V(.18f,1.47f,.16f),V(.16f,1.57f,.18f),V(-.16f,1.57f,.18f),DarkGlass,Vector3.forward);
        b.Paint(V(.168f,1.475f,.174f),V(-.168f,1.475f,.174f),V(-.149f,1.568f,.195f),V(.149f,1.568f,.195f),1,Vector3.forward,.18f,.86f,.25f,.72f);
    }
}
