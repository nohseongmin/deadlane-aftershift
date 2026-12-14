"use strict";
const TILE=640, WALL=142, TAU=2*Math.PI;
const clamp=(value,lo,hi)=>Math.max(lo,Math.min(value,hi));
const mod=(value,period)=>(value%period+period)%period;
const breeds=[
  {size:1,speed:66,health:1,coat:0x59867c,skin:0xbcd891},
  {size:.92,speed:132,health:1,coat:0xbb554e,skin:0xe8bc81},
  {size:1.5,speed:54,health:3,coat:0x87619e,skin:0xc8c2a8}
];
const streetCanvas=document.querySelector("#street");
let renderer;
try{
  renderer=new THREE.WebGLRenderer({canvas:streetCanvas,antialias:true,alpha:true,powerPreference:"high-performance"});
}catch(error){
  document.getElementById("intro").querySelector("p").textContent="3D 그래픽을 시작할 수 없습니다. 하드웨어 가속이 켜진 Edge 또는 Chrome에서 열어 주세요.";
  document.getElementById("start").disabled=true;throw error;
}
const world=new THREE.Scene(),eye=new THREE.PerspectiveCamera(62,1,1,3500);
world.fog=new THREE.FogExp2(0x9f8299,.00077);
const hemi=new THREE.HemisphereLight(0xffe3ce,0x828db8,1.65);
const sun=new THREE.DirectionalLight(0xffdec1,2.15);sun.position.set(-400,680,-230);
world.add(hemi,sun);
const painted=new THREE.MeshLambertMaterial({color:0x53657a,flatShading:true});
const solid=new THREE.MeshLambertMaterial({flatShading:true});
const luminous=new THREE.MeshBasicMaterial();
const box=new THREE.BoxGeometry(1,1,1),gemShape=new THREE.OctahedronGeometry(1);
const wheelShape=new THREE.CylinderGeometry(1,1,1,12);
const pose=new THREE.Object3D(),tint=new THREE.Color();
function batch(geometry,material,capacity){
  const mesh=new THREE.InstancedMesh(geometry,material,capacity);
  mesh.count=0;mesh.frustumCulled=false;mesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage);world.add(mesh);
  return mesh;
}
function put(mesh,x,h,z,w,height,d,yaw=0,color=0xffffff,tilt=0,roll=0){
  if(mesh.count>=mesh.instanceMatrix.count)return;
  pose.position.set(x,h,z);pose.rotation.set(tilt,yaw,roll,"YXZ");pose.scale.set(w,height,d);pose.updateMatrix();
  mesh.setMatrixAt(mesh.count,pose.matrix);mesh.setColorAt(mesh.count,tint.setHex(color));mesh.count++;
}
function updated(mesh){
  mesh.instanceMatrix.needsUpdate=true;if(mesh.instanceColor)mesh.instanceColor.needsUpdate=true;
}
const storefrontNames=["ARCADE","NIGHT OIL","RADIO 09","NOVA","MOTOR CLUB","LUNAR"];
const storeColors=["#ffaf79","#72efdd","#ff92bd","#a8b9ff","#ffe192","#80dfed"];
const signs=storefrontNames.map((word,i)=>{
  const c=document.createElement("canvas");c.width=256;c.height=48;const g=c.getContext("2d");
  g.fillStyle="#142638";g.fillRect(0,0,256,48);g.fillStyle=storeColors[i];g.fillRect(0,1,256,3);
  g.font="bold 31px Consolas, monospace";g.textAlign="center";g.fillText(word,128,35);
  const tex=new THREE.CanvasTexture(c);tex.colorSpace=THREE.SRGBColorSpace;
  return batch(new THREE.PlaneGeometry(1,1),new THREE.MeshBasicMaterial({map:tex}),50);
});
const buildings=["Hotel","House_03","Office","House_12","Pizza","AutoService","Donuts"];
buildings.forEach((name,index)=>{
  const height=.74+index*.16;
  models[name]=new THREE.BoxGeometry(.93,height,.93).translate(0,height/2,0);
});
const blocks=Object.fromEntries(buildings.map(name=>[name,batch(models[name],painted,65)]));
const lamps=batch(models.Light_01,painted,110);
const plinth=batch(box,solid,160),staticParts=batch(box,solid,1100),lightStrips=batch(box,luminous,900);
const dynamic=batch(box,solid,3400),glow=batch(box,luminous,1400),gems=batch(gemShape,luminous,600);
const relicPrisms=batch(new THREE.TetrahedronGeometry(1),solid,16);
const forkLabels={};
for(const [kind,title,color] of [["relic","유물","#ffce68"],["engine","엔진","#6affeb"],["relicService","정비","#ffce68"],["engineService","정비","#6affeb"]]){
  const c=document.createElement("canvas");c.width=320;c.height=112;
  const g=c.getContext("2d");
  g.beginPath();g.moveTo(18,4);g.lineTo(316,4);g.lineTo(316,88);g.lineTo(296,108);g.lineTo(4,108);g.lineTo(4,18);g.closePath();
  g.fillStyle="#14232d";g.fill();g.lineWidth=6;g.strokeStyle=color;g.stroke();
  g.fillStyle=color;g.fillRect(21,26,8,63);
  g.font='900 82px "Malgun Gothic",sans-serif';g.textAlign="center";g.textBaseline="middle";g.fillText(title,170,59);
  const map=new THREE.CanvasTexture(c);map.colorSpace=THREE.SRGBColorSpace;
  forkLabels[kind]=batch(new THREE.PlaneGeometry(1,1),new THREE.MeshBasicMaterial({map,transparent:true,alphaTest:.2,fog:false}),16);
}
const carMesh=new THREE.Group();world.add(carMesh);
// A small reflection map gives the paint, glass and brightwork distinct finishes.
const reflection=new THREE.CubeTexture(Array.from({length:6},(_,face)=>{
  const c=document.createElement("canvas");c.width=c.height=128;const g=c.getContext("2d");
  const sky=g.createLinearGradient(0,0,0,128);sky.addColorStop(0,"#759fcb");sky.addColorStop(.46,"#f0b4a5");sky.addColorStop(.54,"#526778");sky.addColorStop(1,"#1a2732");
  g.fillStyle=sky;g.fillRect(0,0,128,128);
  if(face!==2&&face!==3)for(let i=0;i<10;i++){
    const y=30+(i*19+face*11)%29;g.fillStyle=i%2?"#4a566b":"#354257";g.fillRect(i*15,y,15,73-y);
    g.fillStyle="#b5b1a7";g.fillRect(i*15+2,y+5,8,1);
  }
  return c;
}));reflection.colorSpace=THREE.SRGBColorSpace;reflection.needsUpdate=true;
const bodyPaint=new THREE.MeshPhongMaterial({color:0x667fbd,envMap:reflection,combine:THREE.MixOperation,reflectivity:.14,specular:0xffcca4,shininess:74,flatShading:true,side:THREE.DoubleSide});
const bodyGlass=new THREE.MeshPhongMaterial({color:0x375972,envMap:reflection,combine:THREE.MixOperation,reflectivity:.52,shininess:92,side:THREE.DoubleSide});
const brightwork=new THREE.MeshPhongMaterial({color:0xa9b4ba,envMap:reflection,combine:THREE.MixOperation,reflectivity:.47,specular:0xecf7ff,shininess:82,side:THREE.DoubleSide});
const body=new THREE.Mesh(models.Car_07,bodyPaint);body.scale.setScalar(49);body.rotation.y=Math.PI;body.position.y=1.7;carMesh.add(body);

function carPart(geometry,material,x,h,z,w,height,d,parent=carMesh){
  const m=new THREE.Mesh(geometry,material);m.position.set(x,h,z);m.scale.set(w,height,d);parent.add(m);return m;
}
carPart(box,bodyGlass,0,15,2,20,9,24);
const darkMetal=new THREE.MeshLambertMaterial({color:0x212b39});
const lightMetal=new THREE.MeshLambertMaterial({color:0x99a5a4});
const wheels=[];
models.Wheel_01.translate(0,-.5,0);
for(const x of [-11.1,11.1])for(const z of [-15,17]){
  const wheel=carPart(models.Wheel_01,painted,x,4.45,z,9,9,9);
  wheel.userData.baseYaw=x<0?Math.PI:0;
  wheel.rotation.order="YXZ";wheels.push(wheel);
}
carPart(box,darkMetal,0,7,23.2,23,2.1,2);
const lampRed=new THREE.MeshBasicMaterial({color:0xff404b}),frontLight=new THREE.MeshBasicMaterial({color:0xffefb0});
for(const x of [-9,9]){
  carPart(box,lampRed,x,8.7,22.7,5.7,1.8,1);
  carPart(box,frontLight,x,7.5,-22.6,5.7,1.6,1);
}
const ink=new THREE.MeshPhongMaterial({color:0x263340,shininess:40});
function rearPlate(w,h,thickness,cut){
  const shape=new THREE.Shape(),x=w/2,y=h/2;
  shape.moveTo(-x+cut,-y);shape.lineTo(x-cut,-y);shape.lineTo(x,-y+cut);shape.lineTo(x,y-cut);shape.lineTo(x-cut,y);shape.lineTo(-x+cut,y);shape.lineTo(-x,y-cut);shape.lineTo(-x,-y+cut);shape.closePath();
  return new THREE.ExtrudeGeometry(shape,{depth:thickness,bevelEnabled:false});
}
const rearTrim=rearPlate(25,5.4,.45,.9);
carPart(rearTrim,ink,0,8.7,23.8,1,1,1);
const tailLens=new THREE.MeshBasicMaterial({color:0xfa4139});
const tailShape=rearPlate(6.1,.68,.2,.27);
for(const side of [-1,1]){
  for(const h of [8.65,10.05])carPart(tailShape,tailLens,side*8.5,h,24.33,1,1,1);
  carPart(box,brightwork,side*14.5,11.7,-4.8,2.6,.7,.9);
  carPart(rearPlate(2.9,1.85,1.55,.4),ink,side*15.6,12,-5.15,1,1,1);
}
carPart(wheelShape,brightwork,-8.2,3.5,23.5,.9,3.1,.9).rotation.x=Math.PI/2;
const tag=document.createElement("canvas");tag.width=160;tag.height=48;
const tg=tag.getContext("2d");tg.fillStyle="#e1cf9d";tg.fillRect(0,0,160,48);tg.fillStyle="#273141";tg.textAlign="center";tg.font="bold 39px Consolas";tg.fillText("R–09",80,37);
const tagMap=new THREE.CanvasTexture(tag);tagMap.colorSpace=THREE.SRGBColorSpace;
carPart(new THREE.PlaneGeometry(7.1,2.35),new THREE.MeshBasicMaterial({map:tagMap}),0,8.98,25.05,1,1,1);
const equipment={};
for(const slot of ["cannon","pulse","arc","armor","turbo","magnet","engine"]){
  const group=new THREE.Group();group.visible=false;carMesh.add(group);equipment[slot]=group;
}
const {cannon:turret,pulse,arc,armor,turbo,magnet}=equipment;
const teal=new THREE.MeshBasicMaterial({color:0x67e7d2}),violet=new THREE.MeshBasicMaterial({color:0xc49bff});
const copper=new THREE.MeshLambertMaterial({color:0xbd7443}),redEnamel=new THREE.MeshLambertMaterial({color:0xba4840});
turret.position.set(0,18.95,0);
carPart(wheelShape,darkMetal,0,0,0,3.7,1.9,3.7,turret);
carPart(rearPlate(4.7,3.1,5.3,.55),ink,0,1.85,-3,1,1,1,turret);
const nozzle=carPart(wheelShape,lightMetal,0,1.9,-5.1,.85,6.8,.85,turret);nozzle.rotation.x=Math.PI/2;
carPart(box,copper,3,1.8,.2,2.3,3.1,3.7,turret).userData.tier=2;
const auxiliaryBarrel=carPart(wheelShape,ink,-2,1.9,-4.2,.78,7.9,.78,turret);
auxiliaryBarrel.rotation.x=Math.PI/2;auxiliaryBarrel.userData.tier=3;
const flash=carPart(gemShape,new THREE.MeshBasicMaterial({color:0xffdd84}),0,1.9,-9.2,1.5,1.5,3.1,turret);
flash.visible=false;

// The two trunk corners and the center drum remain legible together in the chase camera.
pulse.position.set(0,12.1,19);
for(const [height,radius,metal] of [[.3,4.8,darkMetal],[1.7,4.4,teal],[2.7,4.7,ink],[3.5,3.7,brightwork]]){
  carPart(wheelShape,metal,0,height,0,radius,1.1,radius,pulse);
}
carPart(wheelShape,teal,0,4.6,0,2.9,1.35,2.9,pulse).userData.tier=2;
carPart(wheelShape,ink,0,5.5,0,2,1,2,pulse).userData.tier=3;

arc.position.set(-8.8,12,17.7);
carPart(wheelShape,darkMetal,0,1.3,0,2.9,2.5,2.9,arc);
carPart(wheelShape,copper,0,5.2,0,1.15,7.2,1.15,arc);
for(let i=0;i<4;i++)carPart(wheelShape,i%2?violet:ink,0,3.4+i*1.25,0,2.4,.7,2.4,arc);
carPart(gemShape,violet,0,8.8,0,1.8,1.8,1.8,arc);
for(let i=0;i<2;i++){
  const terminal=carPart(box,lightMetal,i?1.8:-1.8,9.1,0,.65,4,.65,arc);
  terminal.rotation.z=i?-.32:.32;terminal.userData.tier=2+i;
}

armor.position.set(0,6,0);
carPart(rearPlate(29,3.4,2,1),darkMetal,0,0,24.7,1,1,1,armor);
for(const side of [-1,1]){
  carPart(box,darkMetal,side*13.5,1,1,2.2,4.9,19,armor);
  carPart(box,lightMetal,side*10,0,26.7,3.4,4.3,1.3,armor);
  carPart(box,ink,side*13.8,2.7,12,2.4,4.8,7,armor).userData.tier=2;
  carPart(box,lightMetal,side*8,1,-23.8,1.8,7.2,2,armor).userData.tier=3;
}

turbo.position.set(0,10.6,0);
for(const side of [-1,1]){
  const x=side*13.2;
  carPart(wheelShape,copper,x,0,11,2.6,14,2.6,turbo).rotation.x=Math.PI/2;
  for(const z of [6,15])carPart(wheelShape,darkMetal,x,0,z,2.73,1.1,2.73,turbo).rotation.x=Math.PI/2;
  carPart(wheelShape,brightwork,x,0,19.1,2.05,3,2.05,turbo).rotation.x=Math.PI/2;
  const exhaust=carPart(wheelShape,ink,x,0,20.7,1.5,.3,1.5,turbo);
  exhaust.rotation.x=Math.PI/2;exhaust.userData.exhaust=true;
  carPart(box,ink,x,2.5,11,1.6,1,8,turbo).userData.tier=2;
  carPart(box,copper,x+side*2.3,.8,12,1.1,1.1,9,turbo).userData.tier=3;
}

magnet.position.set(8.9,11.8,18);
carPart(box,darkMetal,0,1.1,0,6,2.2,3.1,magnet);
const horseshoe=carPart(new THREE.TorusGeometry(2.6,.97,6,12,Math.PI),redEnamel,0,4,0,1,1,1,magnet);
horseshoe.rotation.z=Math.PI;
for(const side of [-1,1]){
  carPart(box,redEnamel,side*2.6,5.4,0,1.85,3.1,2,magnet);
  carPart(box,lightMetal,side*2.6,7.3,0,1.85,1.2,2,magnet);
  carPart(box,copper,side*2.6,5,0,2.3,.75,2.35,magnet).userData.tier=2;
  carPart(box,copper,side*2.6,6.2,0,2.3,.75,2.35,magnet).userData.tier=3;
}
// A hood-mounted induction assembly and a rear cooling vent make the tune visible from both cameras.
const motorKit=equipment.engine;
carPart(box,darkMetal,0,12.5,-14,10.4,2.2,9.7,motorKit);
for(const side of [-1,1]){
  const bank=carPart(box,brightwork,3.1*side,14.5,-14,4.5,3.3,8.9,motorKit);bank.rotation.z=-side*.35;
  for(let i=0;i<3;i++){
    const pipe=carPart(wheelShape,copper,side*5.3,13.8,-16+i*2.2,.66,2.8,.66,motorKit);
    pipe.rotation.z=side*.6;pipe.userData.tier=2;
  }
  const inlet=carPart(wheelShape,brightwork,side*2.4,18.8,-14,1.85,2.9,1.85,motorKit);
  inlet.userData.tier=3;
  carPart(box,ink,side*4.2,16.8,-15,2.2,2.1,9.3,motorKit).userData.tier=4;
}
carPart(box,teal,0,16.9,-14,5.8,1.6,7.5,motorKit);
carPart(rearPlate(9,3.3,7,.7),darkMetal,0,21.1,-18,1,1,1,motorKit).userData.tier=5;
carPart(box,ink,0,12.2,24.6,10,.95,1,motorKit);
for(let i=0;i<5;i++){
  carPart(box,teal,-3.7+i*1.85,12.2,25.16,1.18,.53,.22,motorKit).userData.tier=i+1;
}
function fitEquipment(ranks){
  for(const id in equipment){
    const group=equipment[id],rank=ranks?.[id]||0;
    if(group.userData.rank===rank)continue;
    group.userData.rank=rank;group.visible=rank>0;
    for(const part of group.children)if(part.userData.tier)part.visible=rank>=part.userData.tier;
    // Beyond the extra hardware, higher output calls for larger housings.
    const growth=id==="engine"?1:1+.15*(1-Math.exp(-Math.max(0,rank-1)*.28));
    group.scale.set(id==="turbo"||id==="armor"?1:growth,growth,id==="armor"?1:growth);
  }
}

const pavement=new THREE.ShaderMaterial({
 uniforms:{tile:{value:TILE},curb:{value:WALL-17},carPos:{value:new THREE.Vector2()},head:{value:new THREE.Vector2(0,-1)}},
 vertexShader:`varying vec3 at;void main(){at=(modelMatrix*vec4(position,1.)).xyz;gl_Position=projectionMatrix*viewMatrix*vec4(at,1.);}`,
 fragmentShader:`varying vec3 at;uniform float tile,curb;uniform vec2 carPos,head;
 float band(float d,float w){return 1.-smoothstep(w,w+0.8,d);}
 void main(){
  vec2 p=at.xz,cell=abs(mod(p+tile*.5,tile)-tile*.5);float s=min(cell.x,cell.y),t=max(cell.x,cell.y);
  float road=step(s,curb),along=cell.x<cell.y?p.y:p.x;
  vec3 col=mix(vec3(.30,.32,.38),vec3(.18,.215,.285),road);
  col+=.006*sin(along*.031)*smoothstep(curb+14.,curb+25.,t)*road;
  float straight=smoothstep(curb+14.,curb+20.,t);
  col=mix(col,vec3(.88,.62,.24),band(abs(s-2.),.9)*straight);
  col=mix(col,vec3(.73,.73,.67),band(abs(s-60.),1.35)*step(mod(along,54.),23.)*straight);
  col=mix(col,vec3(.84,.80,.66),band(abs(s-curb+5.),1.1)*straight);
  float cross=band(abs(t-curb-4.),5.)*step(9.,s)*step(s,curb-9.)*step(mod(s,17.),10.);
  col=mix(col,vec3(.72,.72,.68),cross*.88);
  vec2 delta=p-carPos;float f=dot(delta,head);float side=abs(dot(delta,vec2(-head.y,head.x)));
  col+=vec3(.23,.17,.065)*step(0.,f)*(1.-smoothstep(8.,155.,f))*(1.-smoothstep(10.,20.+f*.20,side));
  float fog=1.-exp(-pow(length(cameraPosition-at)*.00077,2.));col=mix(col,vec3(.64,.52,.61),fog);
  gl_FragColor=vec4(col,1.);}`
});
const floor=new THREE.Mesh(new THREE.PlaneGeometry(7200,7200),pavement);
floor.rotation.x=-Math.PI/2;world.add(floor);
function cityHash(x,z){let n=Math.imul(x+41,2654435761)^Math.imul(z-71,1597334677);return (n^(n>>>16))>>>0;}
let cityKey="";
function cityAt(x,z,yaw){
  const ix=Math.floor(x/TILE),iz=Math.floor(z/TILE),sector=Math.round(yaw*8/TAU);
  const key=ix+","+iz+","+mod(sector,8);if(key===cityKey)return;cityKey=key;
  const batches=[...Object.values(blocks),lamps,plinth,staticParts,lightStrips,...signs];
  for(const m of batches)m.count=0;
  floor.position.set(ix*TILE,0,iz*TILE);
  const dirX=Math.sin(sector*TAU/8),dirZ=-Math.cos(sector*TAU/8),inner=TILE-2*WALL;
  for(let i=-3;i<=3;i++)for(let j=-3;j<=3;j++){
    const dx=i+.5,dz=j+.5;if(dx*dirX+dz*dirZ < -1.55||Math.hypot(dx,dz)>3.8)continue;
    const tx=(ix+i)*TILE,tz=(iz+j)*TILE,cx=tx+TILE/2,cz=tz+TILE/2;
    put(plinth,cx,2.9,cz,inner,6,inner,0,0x48566a);
    for(let k=0;k<4;k++){
      const seed=cityHash((ix+i)*2+(k%2),(iz+j)*2+(k>>1));
      const px=cx+(k%2?1:-1)*inner*.25,pz=cz+(k>1?1:-1)*inner*.25;
      const name=buildings[seed%buildings.length],size=inner*(.42+(seed%5)*.011);
      put(blocks[name],px,6,pz,size,size*(1+(seed%3)*.09),size,(k===0?-Math.PI/2:k===1?Math.PI:k===2?0:Math.PI/2));
      if(seed%4===0){
        const height=170+seed%200;
        put(staticParts,px,height/2,pz,74,height,68,0,0x49526b);
        put(staticParts,px,height+2,pz,79,5,73,0,0x303c57);
        for(let h=55;h<height;h+=27)
          put(lightStrips,px,h,pz,75,1.8,69,0,seed%2?0xf7bb8a:0x99c6cf);
      }
    }
    // Put a lit street-level entrance on each approach to the block.
    for(let wall=0;wall<4;wall++){
      const a=wall*Math.PI/2,dx=Math.sin(a),dz=Math.cos(a);
      const seed=cityHash(ix+i+wall,iz+j-wall),style=seed%signs.length;
      const x=cx+dx*(inner/2-.5)+dz*51,z=cz+dz*(inner/2-.5)-dx*51;
      put(staticParts,x,14,z,81,26,5,a,0x243244);
      for(const side of [-1,1])put(staticParts,x+dz*side*19+dx*3.1,13,z-dx*side*19+dz*3.1,30,13,1,a,0x7795a4);
      put(signs[style],x+dx*3.6,28,z+dz*3.6,81,14,1,a);
    }
    for(const side of [-1,1]){
      const px=cx+side*(inner/2+4),pz=cz+side*(inner/2-10);
      put(lamps,px,0,pz,32,35,32,side>0?0:Math.PI);
      put(staticParts,px,20,pz-12,1.6,40,1.6,0,0x40515f);
      put(staticParts,px,38,pz-12,4.5,10,4,0,0x253247);
      put(lightStrips,px,40,pz-12,4.6,2.4,4.1,0,side>0?0xff714c:0x6af7c7);
    }
  }
  for(const m of batches)updated(m);
}
const shadowShape=new THREE.CircleGeometry(1,14);shadowShape.rotateX(-Math.PI/2);
const shadows=batch(shadowShape,new THREE.MeshBasicMaterial({color:0x28313f,depthWrite:false,polygonOffset:true,polygonOffsetFactor:-1}),200);
// Build each rigid body part once. The whole crowd shares the meshes and materials.
function sculpt(rings,sides=8){
  const positions=[],point=(r,i)=>{
    const [y,rx,rz,center=0]=r,a=(i+.5)*TAU/sides;
    return [Math.sin(a)*rx,y,center+Math.cos(a)*rz];
  };
  for(let j=0;j<sides;j++){
    const n=(j+1)%sides;
    for(let i=1;i<rings.length;i++){
      const a=point(rings[i-1],j),b=point(rings[i-1],n),c=point(rings[i],n),d=point(rings[i],j);
      positions.push(...a,...b,...c,...a,...c,...d);
    }
    const lo=rings[0],hi=rings[rings.length-1];
    positions.push(0,lo[0],lo[3]||0,...point(lo,n),...point(lo,j),0,hi[0],hi[3]||0,...point(hi,j),...point(hi,n));
  }
  const geo=new THREE.BufferGeometry();
  geo.setAttribute("position",new THREE.Float32BufferAttribute(positions,3));geo.computeVertexNormals();return geo;
}
const crowdMaterial=new THREE.MeshLambertMaterial({vertexColors:true,flatShading:true});
const roundJoint=new THREE.IcosahedronGeometry(1,0),rag=new THREE.ConeGeometry(1,1,5);
const anatomy={
  face:sculpt([[-2.7,1.25,1.45,-.5],[-1.5,2.35,2.35,-.4],[.1,2.8,2.4],[1.6,2.94,2.35,.15],[2.8,2.1,1.9,.25]]),
  chest:sculpt([[-3.6,2.55,1.85],[-2.6,2.8,2.2],[.9,3.7,2.45,-.45],[2.4,4,2.15,-.7],[3.3,2.25,1.8,-.65]]),
  calf:sculpt([[-2.7,.99,1.05],[-.8,1.48,1.55],[2.7,1.57,1.45]],6)
};
function bodyBatch(build){
  const positions=[],normals=[],colors=[],v=new THREE.Vector3(),normal=new THREE.Matrix3(),transform=new THREE.Object3D();
  const piece=(geo,color,x,y,z,w=1,h=1,d=1,pitch=0,roll=0)=>{
    transform.position.set(x,y,z);transform.scale.set(w,h,d);transform.rotation.set(pitch,0,roll);transform.updateMatrix();
    normal.getNormalMatrix(transform.matrix);const col=new THREE.Color(color);
    const p=geo.attributes.position,n=geo.attributes.normal,index=geo.index,count=index?index.count:p.count;
    for(let i=0;i<count;i++){
      const j=index?index.getX(i):i;
      v.fromBufferAttribute(p,j).applyMatrix4(transform.matrix);positions.push(v.x,v.y,v.z);
      v.fromBufferAttribute(n,j).applyNormalMatrix(normal);normals.push(v.x,v.y,v.z);colors.push(col.r,col.g,col.b);
    }
  };
  build(piece);const g=new THREE.BufferGeometry();
  for(const [name,data] of [["position",positions],["normal",normals],["color",colors]])g.setAttribute(name,new THREE.Float32BufferAttribute(data,3));
  return batch(g,crowdMaterial,145*2);
}
const infectedRigs=breeds.map((type,index)=>{
  const runner=index===1,brute=index===2;
  const cloth=brute?0x453d57:runner?0xb54534:0x4b786b,skin=brute?0xa7aea0:runner?0xcbb283:0xafc78d;
  const head=bodyBatch(part=>{
    part(anatomy.face,skin,0,0,0,brute?1.17:1,1,1);
    for(const side of [-1,1]){
      part(roundJoint,0x454844,side*1.28,.1,-2.16,1.25,.83,.56,0,side*.2);
      part(roundJoint,runner?0xffc55c:0xff775d,side*1.22,.13,-2.6,.49,.39,.32);
      part(roundJoint,skin,side*2.53,-.28,.06,.61,.95,.58);
    }
    part(roundJoint,0x819578,.08,-.56,-2.48,.58,.82,.58);
    part(box,0x593c3e,.3,-1.62,-2.36,2.06,.83,.38,0,-.18);
    part(box,0xd3ca9c,-.26,-1.48,-2.61,.66,.35,.17);
    part(roundJoint,brute?0x343741:0x37453d,-.34,2.1,.5,2.8,1.27,2.45,0,brute?-.18:.23);
    if(brute)part(box,0xaa896b,1.72,1.34,.2,2.1,.68,4.1,0,-.18);
  });
  const torso=bodyBatch(part=>{
    part(anatomy.chest,cloth,0,0,0,brute?1.23:1,1,1);
    part(roundJoint,skin,0,3.12,-1,1.55,1.85,1.55);
    part(box,0x413d3f,0,-2.85,0,5.25,.83,3.78);
    part(box,brute?0x626074:0x6d5247,-.84,.38,-2.56,1.1,5.85,.42,-.06,-.38);
    part(roundJoint,0x844d42,1.28,1.13,-2.48,.97,1.37,.50);
    for(const side of [-1,1])part(rag,cloth,side*1.86,-3.89,.23,1.1,2.48,1.3,Math.PI,side*.2);
    if(brute){
      part(roundJoint,0x737080,-4.65,2.32,-.65,2.35,2.1,2.62);
      part(box,0xb4a587,-4.7,2.7,-2.5,2.2,.67,.5,0,-.22);
      part(anatomy.chest,0x4e4d5d,0,.12,-1.42,.85,.75,.83);
    }else if(runner){
      for(const x of [-1.9,1.9])part(box,0xf7cb72,x,.25,-2.57,.58,4.7,.3,-.05,x*.09);
    }
  });
  const arm=bodyBatch(part=>{
    part(roundJoint,cloth,0,-.75,0,1.78,2.3,1.65);
    part(anatomy.calf,skin,0,-3.55,-.75,.72,.68,.72,.44);
    part(roundJoint,skin,.09,-5.22,-1.74,1.0,1.51,.85,.46);
  });
  const leg=bodyBatch(part=>{
    part(anatomy.calf,brute?0x3f3948:0x35414a,0,-1.9,0,1.14,.94,1.15,-.12);
    part(anatomy.calf,runner?skin:0x46505a,0,-4.93,.40,.8,.65,.85,.25);
    part(roundJoint,0x252b35,0,-6.65,-.55,1.56,1.12,2.28);
  });
  return {head,torso,arm,leg};
});
function character(z,t){
  const type=breeds[z.type],rig=infectedRigs[z.type],s=type.size,a=-z.a,cs=Math.cos(a),sn=Math.sin(a);
  const runner=z.type===1,brute=z.type===2;
  const phase=t*(runner?12.3:brute?5.9:7.5)+z.phase,stride=Math.sin(phase);
  const bob=Math.abs(stride)*(runner?.96:.52),sway=Math.cos(phase)*.10;
  function limb(mesh,x,y,depth,pitch=0,roll=0){
    put(mesh,z.x+(x*cs+depth*sn)*s,(y+bob)*s,z.y+(depth*cs-x*sn)*s,s,s,s,a,0xffffff,pitch,roll);
  }
  put(shadows,z.x,.16,z.y,(brute?7:5.8)*s,1,4.2*s,a);
  limb(rig.torso,0,11.1,0,runner?-.48:-.18,sway);
  limb(rig.head,.28+stride*.32,runner?15.9:17.1,runner?-3.55:-1.82,-.12+sway*.5,.13+sway);
  for(const side of [-1,1]){
    limb(rig.leg,side*1.8,7.45,0,side*stride*(runner?.95:.58),side*.05);
    limb(rig.arm,side*(brute?4.82:3.68),13.55,-1.12,.67+side*(runner?stride*.88:stride*.38+.27),side*.11+sway);
  }
}

function segment(mesh,x1,y1,z1,x2,y2,z2,width,color){
  const dx=x2-x1,dy=y2-y1,dz=z2-z1,len=Math.hypot(dx,dy,dz);
  put(mesh,(x1+x2)/2,(y1+y2)/2,(z1+z2)/2,width,width,len,Math.atan2(dx,dz),color,-Math.asin(dy/(len||1)));
}
