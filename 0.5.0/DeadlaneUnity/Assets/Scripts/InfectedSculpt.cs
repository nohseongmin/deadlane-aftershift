using UnityEngine;

static class InfectedSculpt {
    const uint Boot=0x393341, Skin=0x99bf76, Scar=0x6d7358, Bone=0xd7ce98;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static readonly uint[] Shirts={0x4b9193,0xce563d,0x68617e,0x973d36};
    static readonly uint[] Pants={0x3c5060,0x34394e,0x494251,0x4a3944};
    static readonly uint[] Armour={0xeaba59,0xf59c38,0xa589c2,0xe67d3e};
    public static Mesh Build(int kind){
        var b=new FacetBuilder();bool large=kind>=2, boss=kind==3;
        float shoulder=large?.276f:.163f, hip=large?.135f:.079f;
        float hipY=large?.38f:.45f, neck=large?.76f:.81f, headZ=kind==1?.15f:.075f;
        var pelvis=V(0,hipY,0);var sternum=V(0,neck,kind==1?.11f:.018f);
        b.Limb(pelvis,sternum,hip*1.32f,shoulder,.095f,large?.18f:.117f,Shirts[kind],8);
        b.Limb(pelvis, pelvis+Vector3.up*.07f,hip*1.35f,hip*1.44f,.105f,.12f,Pants[kind],8);
        b.Chunk(V(0,hipY+.046f,.12f),V(.092f,.037f,.04f),0xc4ab82);
        // The visible rear carries the worker's reflective braces, the courier's bag or a plate harness.
        if(kind==0){
            for(int s=-1;s<=1;s+=2)b.Limb(V(s*.073f,.53f,-.10f),V(s*.10f,.772f,-.078f),.023f,.030f,.011f,.016f,Armour[kind],5);
            b.Limb(V(-.112f,.65f,.112f),V(.115f,.65f,.112f),.015f,.015f,.019f,.019f,Armour[kind],6);
        }else if(kind==1){
            b.Chunk(V(0,.67f,-.10f),V(.31f,.32f,.19f),0xca833d,1.05f);
            b.Chunk(V(0,.77f,-.19f),V(.29f,.09f,.075f),0xf2c96e,1);
            b.Limb(V(-.065f,.80f,.05f),V(-.16f,.71f,-.29f),.056f,.021f,.045f,.018f,0xe66043,5);
        }else{
            b.Limb(V(0,.56f,.10f),V(0,.72f,.105f),.18f,shoulder,.086f,.106f,Armour[kind],6);
            b.Chunk(V(0,.63f,-.13f),V(shoulder*1.60f,.28f,.17f),boss?0x704040u:0x75618fu);
            if(boss)for(int s=-1;s<=1;s+=2)
                b.Limb(V(s*.16f,.66f,-.16f),V(s*.19f,.87f,-.21f),.053f,.044f,.050f,.039f,0x4c454b,7);
        }
        for(int s=-1;s<=1;s+=2){
            var hipPivot=V(s*hip,hipY,0);
            var knee=V(s*hip*1.19f,hipY*.54f,kind==1?.085f:.029f);
            var ankle=V(s*hip*1.29f,.068f,-.035f);
            float leg=large?.095f:.063f;
            b.Joint(hipPivot,3,s);
            b.Limb(hipPivot,knee,leg,leg*.78f,leg,leg*.80f,Pants[kind]);
            b.Limb(knee,ankle,leg*.78f,leg*.65f,leg*.8f,leg*.60f,kind==0&&s==1?Scar:Pants[kind]);
            b.Chunk(ankle+V(0,-.017f,.029f),V(leg*1.67f,.103f,large?.20f:.145f),Boot,1.02f);
            if(large)b.Chunk(knee+V(0,.004f,.043f),V(leg*1.42f,.09f,.091f),Armour[kind]);
            var shoulderPivot=V(s*shoulder*.88f,neck-.035f,kind==1?.10f:.01f);
            var elbow=V(s*(shoulder+.047f),neck-.17f,s==1?.097f:.018f);
            var fist=V(s*(shoulder+.022f),large?.46f:.57f,s==1?.24f:.185f);
            b.Joint(shoulderPivot,2,-s);
            b.Limb(shoulderPivot,elbow,large?.119f:.061f,large?.093f:.045f,large?.124f:.065f,large?.083f:.045f,Shirts[kind]);
            b.Limb(elbow,fist,large?.090f:.047f,large?.078f:.033f,large?.089f:.042f,large?.055f:.034f,s==1&&large?Armour[kind]:Skin);
            b.Chunk(fist,V(large?.16f:.092f,large?.12f:.072f,large?.14f:.087f),kind==1?Boot:Skin);
            if(large){
                var pad=shoulderPivot+V(s*.043f,.026f,0);
                b.Chunk(pad,V(boss?.36f:.27f,.16f,boss?.35f:.245f),Armour[kind],.74f);
                for(int j=0;j<(boss?3:2);j++){
                    var basePoint=pad+V(s*(j*.026f),.055f,(j-1)*.052f);
                    b.Limb(basePoint,basePoint+V(s*.107f,.105f+j*.023f,-.032f),.040f,.003f,.038f,.003f,boss?Bone:0xccc2d6,4);
                }
            }
            if(boss&&s==-1){
                b.Chunk(fist+V(-.018f,0,.026f),V(.27f,.17f,.19f),0x584650);
                for(int j=0;j<3;j++){
                    var basePoint=fist+V(-.091f+j*.069f,0,.10f);
                    var knuckle=basePoint+V(-.027f,-.034f,.085f);
                    b.Limb(basePoint,knuckle,.034f,.027f,.034f,.027f,0xe3ac69,5);
                    b.Limb(knuckle,knuckle+V(.018f,-.075f,.046f),.027f,.003f,.027f,.003f,Bone,5);
                }
            }
            b.Rigid();
        }
        float face=large?.126f:.106f, head=large?.84f:.887f;
        b.Limb(V(0,neck-.02f,headZ*.75f),V(0,head,headZ),face*.65f,face*.8f,.075f,.089f,Scar);
        b.Limb(V(0,head-.066f,headZ+.017f),V(0,head+.028f,headZ),face*.74f,face,.066f,.092f,Skin,7);
        b.Limb(V(0,head+.028f,headZ),V(0,head+.089f,headZ-.014f),face,face*.80f,.092f,.076f,large?Scar:Skin,7);
        for(int s=-1;s<=1;s+=2){
            b.Chunk(V(s*face*.48f,head+.015f,headZ+.083f),V(.048f,.023f,.025f),boss?0xffbc47u:0xe7d66bu,1);
        }
        b.Chunk(V(.006f,head-.035f,headZ+.083f),V(.095f,.028f,.023f),0x46404b,1);
        if(kind==0){
            b.Limb(V(0,head+.056f,headZ),V(0,head+.107f,headZ-.012f),face*1.06f,face*.76f,.099f,.079f,0x3d5f68,8);
            b.Chunk(V(0,head+.060f,headZ+.091f),V(.19f,.022f,.093f),0x487580);
        }else if(kind==1){
            b.Chunk(V(0,head+.04f,headZ+.081f),V(.19f,.042f,.038f),0xf9ad37,1);
        }else if(boss){
            b.Chunk(V(0,head-.060f,headZ+.062f),V(.232f,.096f,.112f),0x9e6b52);
            b.Limb(V(-.072f,head-.059f,headZ+.12f),V(-.087f,head+.035f,headZ+.13f),.02f,.003f,.022f,.003f,Bone,5);
        }
        return b.Finish(new[]{"Breakwater worker","Sprint courier","Plateback","Scrapyard king"}[kind]);
    }
}
