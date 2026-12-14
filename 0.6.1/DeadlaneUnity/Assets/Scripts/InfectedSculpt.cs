using UnityEngine;

static class InfectedSculpt {
    const uint Boot=0x312d35, Skin=0xa5a878, Scar=0x74765a, Bone=0xd4bd91;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static readonly uint[] Shirts={0x5b7773,0xab5341,0x6d526b,0x864236};
    static readonly uint[] Pants={0x3c5060,0x34394e,0x494251,0x4a3944};
    static readonly uint[] Armour={0xeaba59,0xf59c38,0xa589c2,0xe67d3e};
    static Vector3[] ChestRing(Vector3 p,float w,float d,float slump){
        return new[]{p+V(-w*.76f,slump,d*.69f),p+V(-w,slump,-d*.26f),p+V(-w*.41f,.008f,-d),
            p+V(w*.48f,0,-d*.88f),p+V(w,-slump,-d*.17f),p+V(w*.75f,-slump,d*.72f),p+V(w*.08f,-.012f,d)};
    }
    static void Rags(FacetBuilder b,Vector3 p,float width,float drop,uint color){
        var a=p+V(-width*.55f,0,0);var c=p+V(width*.61f,-.011f,0);
        b.Panel(a,c,p+V(width*.28f,-drop*.80f,.013f),p+V(-width*.30f,-drop,.009f),color,Vector3.forward);
    }
    public static Mesh Build(int kind){
        var b=new FacetBuilder();bool large=kind>=2, boss=kind==3;
        float shoulder=large?.276f:.163f, hip=large?.135f:.079f;
        float hipY=large?.38f:.45f, neck=large?.76f:.81f, headZ=kind==1?.15f:.075f;
        var pelvis=V(0,hipY,0);var sternum=V(-.012f,neck,kind==1?.11f:.018f);
        var hem=ChestRing(pelvis,hip*1.31f,.096f,.014f);
        var waist=ChestRing(pelvis+V(-.014f,.10f,-.012f),hip*1.06f,.105f,.008f);
        var ribs=ChestRing(sternum+V(-.012f,-.11f,-.018f),shoulder*.95f,large?.176f:.126f,.035f);
        var neckRing=ChestRing(sternum,shoulder*.75f,large?.135f:.087f,.033f);
        b.Connect(hem,waist,Shirts[kind]);b.Connect(waist,ribs,Shirts[kind]);b.Connect(ribs,neckRing,Shirts[kind]);b.Cap(neckRing,Shirts[kind],Vector3.up);
        b.Limb(pelvis, pelvis+Vector3.up*.07f,hip*1.35f,hip*1.44f,.105f,.12f,Pants[kind],8);
        b.Chunk(V(0,hipY+.046f,.12f),V(.092f,.037f,.04f),0xc4ab82);
        // The visible rear carries the worker's reflective braces, the courier's bag or a plate harness.
        if(kind==0){
            b.Limb(V(-.072f,.51f,-.105f),V(-.10f,.79f,-.076f),.018f,.024f,.011f,.012f,0xb49964,5);
            b.Panel(V(-.134f,.72f,.071f),V(-.018f,.68f,.127f),V(.047f,.78f,.083f),V(-.029f,.815f,.077f),0x515448,Vector3.forward);
            Rags(b,V(-.080f,.50f,.080f),.132f,.117f,0x666d58);
            Rags(b,V(.05f,.48f,.091f),.083f,.073f,0x3d5757);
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
            var hipPivot=InfectedGait.Hip(kind,s);
            var knee=V(s*hip*1.19f,hipY*.54f,kind==1?.085f:.029f);
            var ankle=InfectedGait.Ankle(kind,s);
            float leg=large?.095f:.063f;
            b.Bone(hipPivot,knee,3,s);
            b.Limb(hipPivot,knee,leg,leg*.78f,leg,leg*.80f,Pants[kind]);
            b.Bone(knee,ankle,4,s);
            b.Limb(knee,ankle,leg*.78f,leg*.65f,leg*.8f,leg*.60f,kind==0&&s==1?Scar:Pants[kind]);
            if(large)b.Chunk(knee+V(0,.004f,.043f),V(leg*1.42f,.09f,.091f),Armour[kind]);
            b.Joint(ankle,6,s);
            b.Chunk(ankle+V(0,-.024f,.024f),V(leg*1.72f,.088f,large?.191f:.149f),Boot,.83f);
            b.Chunk(ankle+V(0,-.049f,.071f),V(leg*1.65f,.038f,large?.160f:.094f),0x514639,.87f);
            var shoulderPivot=V(s*shoulder*.88f,neck-.035f-s*.033f,kind==1?.10f:.01f);
            var elbow=V(s*(shoulder+.047f),neck-.17f-s*.038f,s==1?.125f:-.021f);
            var fist=V(s*(shoulder+.022f)+(s==1?.04f:0),large?.46f:s==1?.62f:.48f,s==1?.27f:.142f);
            b.Joint(shoulderPivot,2,-s);
            b.Limb(shoulderPivot,elbow,large?.119f:.061f,large?.093f:.045f,large?.124f:.065f,large?.083f:.045f,Shirts[kind]);
            b.Limb(elbow,fist,large?.090f:.047f,large?.078f:.033f,large?.089f:.042f,large?.055f:.034f,s==1&&large?Armour[kind]:Skin);
            b.Limb(fist+V(0,.013f,-.012f),fist+V(s*.012f,-.021f,.052f),large?.075f:.037f,large?.063f:.035f,large?.06f:.029f,.021f,kind==1?Boot:Skin);
            for(int j=0;j<3;j++){
                var knuckle=fist+V((j-1)*(large?.039f:.021f),-.018f,.05f);
                b.Limb(knuckle,knuckle+V(s*.012f,-.032f-j*.006f,.040f-j*.006f),large?.023f:.012f,.006f,.012f,.005f,kind==1?Boot:Bone,5);
            }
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
        float face=large?.126f:.106f, head=large?.84f:.865f;
        headZ+=large?.041f:.062f;
        b.Limb(V(0,neck-.02f,headZ*.75f),V(0,head,headZ),face*.65f,face*.8f,.075f,.089f,Scar);
        b.Limb(V(0,head-.066f,headZ+.017f),V(0,head+.028f,headZ),face*.74f,face,.066f,.092f,Skin,7);
        b.Limb(V(0,head+.028f,headZ),V(0,head+.089f,headZ-.014f),face,face*.80f,.092f,.076f,large?Scar:Skin,7);
        for(int s=-1;s<=1;s+=2){
            var eye=V(s*face*.48f,head+.018f-s*.009f,headZ+.078f);
            b.Chunk(eye,V(.065f,.036f,.033f),0x49483e,.79f);
            b.Chunk(eye+V(s*.006f,-.002f,.018f),V(s<0?.032f:.021f,.015f,.009f),boss?0xffbc47u:0xdfbb6du,1);
            Rags(b,eye+V(0,-.021f,.004f),.052f,s<0?.046f:.021f,s<0?Scar:Skin);
        }
        var mouth=V(.015f,head-.036f,headZ+.086f);
        b.Panel(mouth+V(-.064f,.023f,0),mouth+V(.043f,.002f,.01f),mouth+V(.033f,-.027f,.007f),mouth+V(-.048f,-.015f,0),0x493c3d,Vector3.forward);
        b.Limb(mouth+V(-.037f,.018f,.010f),mouth+V(-.034f,-.002f,.012f),.009f,.006f,.006f,.004f,Bone,4);
        if(kind==0){
            b.Limb(V(0,head+.056f,headZ),V(0,head+.107f,headZ-.012f),face*1.06f,face*.76f,.099f,.079f,0x3d5f68,8);
            var brim=V(-.052f,head+.072f,headZ+.085f);
            b.Panel(brim+V(-.071f,-.002f,-.034f),brim+V(.081f,.008f,-.038f),brim+V(.059f,.006f,.043f),brim+V(-.072f,-.012f,.039f),0x415553,Vector3.up);
        }else if(kind==1){
            b.Chunk(V(0,head+.04f,headZ+.081f),V(.19f,.042f,.038f),0xf9ad37,1);
        }else if(boss){
            b.Chunk(V(0,head-.060f,headZ+.062f),V(.232f,.096f,.112f),0x9e6b52);
            b.Limb(V(-.072f,head-.059f,headZ+.12f),V(-.087f,head+.035f,headZ+.13f),.02f,.003f,.022f,.003f,Bone,5);
        }
        return b.Finish(new[]{"Breakwater worker","Sprint courier","Plateback","Scrapyard king"}[kind]);
    }
}
