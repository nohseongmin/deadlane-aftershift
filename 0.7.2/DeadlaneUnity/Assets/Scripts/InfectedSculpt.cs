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
    static void CoatBand(FacetBuilder b,Vector3[] lower,Vector3[] upper,int tile,float v0,float v1){
        // The front painting spans the two chest facets. The rear and sleeve panels pick up
        // the cloth, leather or armour along its edges, without repeating the whole collar.
        for(int i=0;i<lower.Length;i++){
            int j=(i+1)%lower.Length;
            Vector3 outside=(lower[i]+lower[j]+upper[i]+upper[j])*.25f;outside.y=0;
            float l,r;
            if(i==5){l=0;r=.46f;}else if(i==6){l=.46f;r=1;}
            else if(i==2){l=.09f;r=.83f;}
            else if(i<2){l=.78f;r=.97f;}else{l=.04f;r=.24f;}
            b.Paint(lower[i],lower[j],upper[j],upper[i],tile,outside,l,r,v0,v1);
        }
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
        int cloth=kind==0?8:kind==1?10:kind==2?12:13;
        CoatBand(b,hem,waist,cloth,0,.28f);CoatBand(b,waist,ribs,cloth,.28f,.77f);CoatBand(b,ribs,neckRing,cloth,.77f,1);
        b.Cap(neckRing,Shirts[kind],Vector3.up);
        b.Limb(pelvis, pelvis+Vector3.up*.07f,hip*1.35f,hip*1.44f,.105f,.12f,Pants[kind],8);
        b.Chunk(V(0,hipY+.046f,.12f),V(.092f,.037f,.04f),0xc4ab82);
        // The visible rear carries the worker's reflective braces, the courier's bag or a plate harness.
        if(kind==0){
            b.Limb(V(-.072f,.51f,-.105f),V(-.10f,.79f,-.076f),.018f,.024f,.011f,.012f,0xb49964,5);
            b.Panel(V(-.134f,.72f,.071f),V(-.018f,.68f,.127f),V(.047f,.78f,.083f),V(-.029f,.815f,.077f),0x515448,Vector3.forward);
            Rags(b,V(-.080f,.50f,.080f),.132f,.117f,0x666d58);
            Rags(b,V(.05f,.48f,.091f),.083f,.073f,0x3d5757);
            // A split, weighted mechanic's apron hangs off one hip; its long tail reads in pursuit.
            b.Paint(V(-.167f,.332f,-.109f),V(-.010f,.401f,-.144f),V(.025f,.559f,-.129f),V(-.124f,.568f,-.084f),8,Vector3.back,.55f,.98f,0,.53f);
            b.Limb(V(-.113f,.514f,-.118f),V(-.131f,.369f,-.130f),.017f,.013f,.016f,.013f,0x866b4b,5);
        }else if(kind==1){
            b.Chunk(V(0,.67f,-.10f),V(.31f,.32f,.19f),0xca833d,1.05f);
            b.Chunk(V(0,.77f,-.19f),V(.29f,.09f,.075f),0xf2c96e,1);
            b.Limb(V(-.065f,.80f,.05f),V(-.16f,.71f,-.29f),.056f,.021f,.045f,.018f,0xe66043,5);
            b.Paint(V(-.130f,.543f,-.205f),V(.128f,.547f,-.205f),V(.151f,.784f,-.206f),V(-.147f,.778f,-.206f),7,Vector3.back,.06f,.96f,.18f,.92f);
            b.Panel(V(-.121f,.782f,-.104f),V(.131f,.781f,-.093f),V(.086f,.879f,-.022f),V(-.087f,.853f,-.059f),0xa23e32,Vector3.back);
            b.Panel(V(-.140f,.784f,-.141f),V(-.074f,.77f,-.128f),V(-.158f,.686f,-.359f),V(-.192f,.72f,-.276f),0xb26b4b,Vector3.up);
        }else{
            b.Limb(V(0,.56f,.10f),V(0,.72f,.105f),.18f,shoulder,.086f,.106f,Armour[kind],6);
            b.Chunk(V(0,.63f,-.13f),V(shoulder*1.60f,.28f,.17f),boss?0x704040u:0x75618fu);
            b.Paint(V(-.173f,.538f,.177f),V(.171f,.542f,.177f),V(.231f,.720f,.209f),V(-.222f,.739f,.207f),cloth,Vector3.forward);
            b.Paint(V(-.179f,.525f,-.215f),V(.168f,.528f,-.215f),V(.183f,.747f,-.208f),V(-.184f,.728f,-.208f),boss?15:12,Vector3.back);
            if(boss)for(int s=-1;s<=1;s+=2)
                b.Limb(V(s*.16f,.66f,-.16f),V(s*.19f,.87f,-.21f),.053f,.044f,.050f,.039f,0x4c454b,7);
        }
        for(int s=-1;s<=1;s+=2){
            var hipPivot=InfectedGait.Hip(kind,s);
            var knee=V(s*hip*1.19f,hipY*.54f,kind==1?.085f:.029f);
            var ankle=InfectedGait.Ankle(kind,s);
            float leg=large?.095f:.063f;
            b.Bone(hipPivot,knee,3,s);
            b.Limb(hipPivot,knee,leg,leg*.78f,leg,leg*.80f,Pants[kind],7,20+kind);
            b.Bone(knee,ankle,4,s);
            b.Limb(knee,ankle,leg*.78f,leg*.65f,leg*.8f,leg*.60f,kind==0&&s==1?Scar:Pants[kind],7,kind==0&&s==1?24:20+kind);
            if(large)b.Chunk(knee+V(0,.004f,.043f),V(leg*1.42f,.09f,.091f),Armour[kind]);
            b.Joint(ankle,6,s);
            b.Chunk(ankle+V(0,-.024f,.024f),V(leg*1.72f,.088f,large?.191f:.149f),Boot,.83f,25);
            b.Chunk(ankle+V(0,-.049f,.071f),V(leg*1.65f,.038f,large?.160f:.094f),0x514639,.87f);
            var shoulderPivot=V(s*shoulder*.88f,neck-.035f-s*.033f,kind==1?.10f:.01f);
            var elbow=V(s*(shoulder+.047f),neck-.17f-s*.038f,s==1?.125f:-.021f);
            var fist=V(s*(shoulder+.022f)+(s==1?.04f:0),large?.46f:s==1?.62f:.48f,s==1?.27f:.142f);
            b.Joint(shoulderPivot,2,-s);
            b.Limb(shoulderPivot,elbow,large?.119f:.061f,large?.093f:.045f,large?.124f:.065f,large?.083f:.045f,Shirts[kind],7,cloth);
            b.Limb(elbow,fist,large?.090f:.047f,large?.078f:.033f,large?.089f:.042f,large?.055f:.034f,s==1&&large?Armour[kind]:Skin,7,s==1&&large?cloth:24);
            b.Limb(fist+V(0,.013f,-.012f),fist+V(s*.012f,-.021f,.052f),large?.075f:.037f,large?.063f:.035f,large?.06f:.029f,.021f,kind==1?Boot:Skin);
            for(int j=0;j<3;j++){
                var knuckle=fist+V((j-1)*(large?.039f:.021f),-.018f,.05f);
                b.Limb(knuckle,knuckle+V(s*.012f,-.032f-j*.006f,.040f-j*.006f),large?.023f:.012f,.006f,.012f,.005f,kind==1?Boot:Bone,5);
            }
            if(large){
                var pad=shoulderPivot+V(s*(s<0?.07f:.043f),s<0?.058f:.015f,0);
                float breadth=(boss?.36f:.27f)*(s<0?1.19f:.81f);
                b.Chunk(pad,V(breadth,.16f,boss?.35f:.245f),Armour[kind],.74f,cloth);
                b.Paint(pad+V(-breadth*.46f,-.048f,.101f),pad+V(breadth*.47f,-.038f,.101f),
                    pad+V(breadth*.37f,.063f,.111f),pad+V(-breadth*.33f,.09f,.114f),cloth,Vector3.forward);
                if(s<0){
                    var ridge=pad+V(-.027f,.024f,-.024f);
                    b.Limb(ridge,ridge+V(-.13f,.184f,-.078f),.061f,.007f,.051f,.006f,boss?0xc8a264u:0xc7a6a0u,4);
                }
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
        if(kind==0){
            b.Limb(V(0,head+.056f,headZ),V(0,head+.107f,headZ-.012f),face*1.06f,face*.76f,.099f,.079f,0x3d5f68,8);
            var brim=V(-.052f,head+.072f,headZ+.085f);
            b.Panel(brim+V(-.071f,-.002f,-.034f),brim+V(.081f,.008f,-.038f),brim+V(.059f,.006f,.043f),brim+V(-.072f,-.012f,.039f),0x415553,Vector3.up);
        }else if(kind==1){
            for(int s=-1;s<=1;s+=2)b.Limb(V(s*.094f,head+.041f,headZ+.035f),V(s*.086f,head+.035f,headZ+.081f),.009f,.012f,.011f,.012f,0x9c7244,4);
        }else if(boss){
            b.Chunk(V(0,head-.060f,headZ+.062f),V(.232f,.096f,.112f),0x9e6b52);
            b.Limb(V(-.072f,head-.059f,headZ+.12f),V(-.087f,head+.035f,headZ+.13f),.02f,.003f,.022f,.003f,Bone,5);
        }
        // Bent portrait UVs carry the eyes and jaw over the front and cheek planes.
        // Keep the nose bridge forward and pinch the jaw instead of attaching a flat card.
        float top=head+.077f,low=head-.073f;int portrait=16+kind;
        var chinL=V(-face*.59f,low+.006f,headZ+.087f);var chinC=V(.010f,low,headZ+.108f);var chinR=V(face*.66f,low+.008f,headZ+.080f);
        var browL=V(-face*.85f,top+.005f,headZ+.065f);var browC=V(-.008f,top+.013f,headZ+.109f);var browR=V(face*.86f,top-.008f,headZ+.067f);
        b.Paint(chinL,chinC,browC,browL,portrait,Vector3.forward,0,.49f);
        b.Paint(chinC,chinR,browR,browC,portrait,Vector3.forward,.49f,1);
        b.Paint(V(-face*.80f,low+.027f,headZ+.014f),chinL,browL,V(-face*.98f,top-.009f,headZ+.005f),portrait,Vector3.left,.02f,.12f,.10f,.91f);
        b.Paint(chinR,V(face*.84f,low+.023f,headZ+.012f),V(face*.99f,top-.015f,headZ+.004f),browR,portrait,Vector3.right,.88f,.98f,.10f,.91f);
        if(boss){
            var jaw=V(-.024f,head-.043f,headZ+.115f);
            b.Paint(jaw+V(-.091f,-.034f,-.012f),jaw+V(.092f,-.03f,.009f),jaw+V(.087f,.025f,.015f),jaw+V(-.077f,.032f,0),19,Vector3.forward,.07f,.94f,.01f,.34f);
        }
        return b.Finish(new[]{"Breakwater worker","Sprint courier","Plateback","Scrapyard king"}[kind]);
    }
}
