"use strict";
function skyDome(){
  const map=document.createElement("canvas");map.width=2048;map.height=512;
  const g=map.getContext("2d"),grad=g.createLinearGradient(0,60,0,285);
  for(const [p,c] of [[0,"#202951"],[.39,"#455184"],[.69,"#af839e"],[.91,"#efac94"],[1,"#a3899c"]])grad.addColorStop(p,c);
  g.fillStyle=grad;g.fillRect(0,0,2048,512);
  const rand=i=>cityHash(i,79)/4294967296;
  for(let i=0;i<170;i++){g.fillStyle="rgba(255,236,209,"+(.22+rand(i)*.6)+")";g.fillRect(rand(i+2)*2048,rand(i+9)*196,rand(i+6)*2+1,1.5);}
  for(let i=0;i<36;i++){
    const x=rand(i+180)*2048,y=155+rand(i+49)*76,w=18+rand(i+22)*88;
    g.fillStyle="rgba(222,175,187,.23)";g.beginPath();g.moveTo(x,y);g.lineTo(x+w*.22,y-3);g.lineTo(x+w*.7,y-4);g.lineTo(x+w,y);g.fill();
  }
  g.fillStyle="#ffd7a9";g.beginPath();g.ellipse(538,206,22,22,0,0,TAU);g.fill();
  for(let layer=0;layer<2;layer++){
    g.fillStyle=layer?"#82798f":"#a3879a";g.beginPath();g.moveTo(0,290);
    for(let i=0;i<=128;i++)g.lineTo(i*16,251+layer*7-9*Math.sin(i*Math.PI/8)-rand(i%128+layer*20)*7);
    g.lineTo(2048,294);g.closePath();g.fill();
  }
  const texture=new THREE.CanvasTexture(map);texture.colorSpace=THREE.SRGBColorSpace;
  const m=new THREE.Mesh(new THREE.SphereGeometry(2900,48,20),new THREE.MeshBasicMaterial({map:texture,side:THREE.BackSide,fog:false,depthWrite:false}));m.renderOrder=-2;world.add(m);return m;
}
const sky=skyDome();
const coverCar={x:-12,y:8,a:-.30,speed:0,boosting:false,turn:0};
const coverCrowd=Array.from({length:28},(_,i)=>{
  const a=(i+.3)*2.4,r=68+(cityHash(i,3)%220);
  return {x:Math.sin(a)*r,y:Math.cos(a)*r,a:-a,type:i%9===0?2:i%4===0?1:0,phase:i};
});
const gasHaze=batch(new THREE.IcosahedronGeometry(1,0),new THREE.MeshBasicMaterial({transparent:true,opacity:.22,depthWrite:false}),120);
const fleet=[dynamic,glow,gems,shadows,gasHaze,relicPrisms,...Object.values(forkLabels),...infectedRigs.flatMap(r=>Object.values(r))];
const aimPoint=new THREE.Vector3(),muzzlePoint=new THREE.Vector3();
function setEye(subject,intro,dt){
  if(intro){
    const orbit=.68+Math.sin(clock*.17)*.08;
    eye.position.set(subject.x+Math.sin(orbit)*81,28,subject.y-Math.cos(orbit)*81);
    aimPoint.set(subject.x,10,subject.y);eye.fov=48;
    eye.setViewOffset(view.w,view.h,-view.w*(view.w<680?.15:.22),0,view.w,view.h);
  }else{
    if(eye.view?.enabled)eye.clearViewOffset();
    const sx=Math.sin(camera.a),sz=-Math.cos(camera.a),fast=subject.speed/RULES.boostSpeed;
    const desired=CHASE.distance+fast*3;
    let reach=desired;
    for(let r=16;r<=desired;r+=6){
      if(roadPoint(subject.x-sx*r,subject.y-sz*r,5).axis){reach=Math.max(18,r-9);break;}
    }
    camera.distance=reach<camera.distance?reach:camera.distance+(reach-camera.distance)*(1-Math.exp(-dt*8));
    const d=camera.distance,shake=game.shake*.35;
    eye.position.set(subject.x-sx*d+shake*Math.sin(clock*51),CHASE.height+Math.max(0,55-d)*.56,subject.y-sz*d);
    aimPoint.set(subject.x+sx*44,10+Math.max(0,55-d)*.10,subject.y+sz*44);
    eye.fov=CHASE.baseFov+fast*CHASE.speedFov+camera.boostLens*CHASE.boostFov;
  }
  eye.lookAt(aimPoint);eye.updateProjectionMatrix();sky.position.copy(eye.position);
}
function drawForkGate(gate){
  const {x,y,vertical,kind}=gate,relic=kind==="relic";
  const dx=vertical?1:0,dz=vertical?0:1,yaw=vertical?0:Math.PI/2;
  const light=relic?0xffca65:0x63ffe6,metal=relic?0x9e7342:0x537582;
  for(const side of [-1,1]){
    const px=x+side*37*dx,pz=y+side*37*dz;
    put(dynamic,px,2,pz,7,4,10,yaw,0x26323e);
    put(dynamic,px,9,pz,4,15,5,yaw,metal);
    put(glow,px,16,pz,5,4,6,yaw,light);
    for(const distance of [-21,0,21]){
      put(glow,px+distance*dz,.32,pz+distance*dx,1.8,.3,10,yaw,light);
    }
  }
  put(forkLabels[gate.service?kind+"Service":kind],x,61,y,70,24.5,1,-camera.a);
  const h=29+Math.sin(clock*2.7)*1.7;
  if(relic){
    const spin=clock*1.15,tips=[];
    put(relicPrisms,x,h,y,10,12,10,spin,0xfac260,.55);
    for(let i=0;i<3;i++){
      const angle=spin+i*TAU/3;
      tips.push([x+Math.sin(angle)*13,h-8,y+Math.cos(angle)*13]);
    }
    for(let i=0;i<3;i++){
      segment(glow,x,h+15,y,...tips[i],1.8,0xffdc84);
      segment(glow,...tips[i],...tips[(i+1)%3],1.5,light);
    }
  }else{
    for(let i=0;i<3;i++){
      const peak=h+7*i-2;
      for(const side of [-1,1]){
        segment(glow,x+side*13*dx,peak-6,y+side*13*dz,x,peak,y,2.8,i===2?0xc9fff4:light);
      }
    }
  }
}
function drawStreet(intro,dt){
  const vehicle=intro?coverCar:car;
  setEye(vehicle,intro,dt);cityAt(vehicle.x,vehicle.y,intro?2.5:camera.a);
  fitEquipment(intro?null:game.ranks);
  for(const mesh of fleet)mesh.count=0;
  carMesh.position.set(vehicle.x,0,vehicle.y);carMesh.rotation.set(0,-vehicle.a,0);
  carMesh.rotation.z=intro?0:vehicle.roll;
  for(const wheel of wheels){
    wheel.rotation.y=wheel.userData.baseYaw+(wheel.position.z<0?-vehicle.turn*.3:0);
    wheel.rotation.x=intro?0:(vehicle.wheelAngle||0)*(wheel.position.x<0?-1:1);
  }
  tailLens.color.setHex(!intro&&(vehicle.pedal<-.15||vehicle.handbrake>.12)?0xffb1a0:0xfc3c36);
  flash.visible=false;nozzle.position.z=-5.1;
  carMesh.updateMatrixWorld();
  pavement.uniforms.carPos.value.set(vehicle.x,vehicle.y);
  pavement.uniforms.head.value.set(Math.sin(vehicle.a),-Math.cos(vehicle.a));
  put(shadows,vehicle.x,.19,vehicle.y,16,1,27,-vehicle.a);
  const crowd=intro?coverCrowd:enemies;
  for(const z of crowd){
    const dx=z.x-eye.position.x,dz=z.y-eye.position.z;
    if(!intro&&(dx*Math.sin(camera.a)-dz*Math.cos(camera.a)<-35||dx*dx+dz*dz>880*880))continue;
    character(z,clock);
  }
  if(!intro){
    for(const gate of game.gates??[])drawForkGate(gate);
    for(const b of barricades){
      const a=b.vertical?0:Math.PI/2,cs=Math.cos(a),sn=Math.sin(a);
      const half=b.solid?ROADBLOCK.solidHalf:ROADBLOCK.gateHalf,h=b.solid?22:8;
      if(b.solid){
        for(const side of [-1,1]){
          const offset=side*half*.61;
          put(dynamic,b.x+cs*offset,14,b.y-sn*offset,14,28,14,a,0x788444);
          put(glow,b.x+cs*offset,25,b.y-sn*offset,15,4,15,a,0xc3f688);
        }
        for(let i=0;i<34;i++){
          const phase=(clock*.20+i*.381966)%1,lateral=Math.sin(i*32.6+phase)*half*.91;
          const spread=-b.sign*phase*CONTAMINATION.depth;
          put(gasHaze,b.x+cs*lateral+(b.vertical?0:spread),4+9*(1-phase),b.y-sn*lateral+(b.vertical?spread:0),16+phase*16,4+phase*5,19+phase*8,a,0xa6df60);
        }
      }
      put(dynamic,b.x,h/2,b.y,half*2,h,9,a,b.solid?0x3b464c:0x383744);
      for(let i=8-half;i<half;i+=16)put(glow,b.x+i*cs,h*.58,b.y-i*sn,7,h*.72,10,a,b.solid?0xff8455:0xffc56d,0,.22);
      for(const side of [-1,1]){
        const i=side*(half-5);
        put(dynamic,b.x+i*cs,h*.55,b.y-i*sn,6,h*1.1,14,a,0x394451);
        put(glow,b.x+i*cs,h+3,b.y-i*sn,5,5,5,a,Math.sin(clock*8)>0?0xffedbe:0xe6572c);
      }
      const high=b.solid?39:22;
      put(dynamic,b.x,high/2,b.y,4,high,4,a,0x364147);
      put(dynamic,b.x,high,b.y,b.solid?88:47,19,4,a,0x172b38);
      const faceX=b.x-(b.vertical?0:b.sign*3),faceZ=b.y-(b.vertical?b.sign*3:0);
      const lane=b.vertical?b.x:b.y;
      const openSide=-Math.sign(lane-Math.round(lane/TILE)*TILE)*(b.vertical?1:-1);
      for(const side of b.solid?[-1,1]:[openSide]){
        const inner=b.solid?14:0,outer=inner+12,arrow=0x9fffe1;
        for(const rise of [-6,6])segment(glow,faceX+cs*side*inner,high+rise,faceZ-sn*side*inner,faceX+cs*side*outer,high,faceZ-sn*side*outer,3.5,arrow);
      }
    }
    for(const item of drops)put(gems,item.x,4+Math.sin(clock*3+item.x),item.y,2.7,4.6,2.7,clock*2,0x85ffcc);
    for(const p of marks){
      if(p.kind==="rubber"){
        for(const side of [-10,10])put(dynamic,p.x+side*Math.cos(p.a),.11,p.y+side*Math.sin(p.a),2,.15,8,-p.a,0x283041);
      }else put(dynamic,p.x,.11,p.y,8,.15,5,-p.a,0x65444b);
    }
    for(const r of game.rings){
      const radius=r.radius*(1-r.life/(r.duration??.36));
      for(let i=0;i<28;i++){
        const a=i*TAU/28,n=(i+1)*TAU/28;
        segment(glow,r.x+Math.sin(a)*radius,4,r.y+Math.cos(a)*radius,r.x+Math.sin(n)*radius,4,r.y+Math.cos(n)*radius,1.6,r.color??0x8afae8);
      }
    }
    for(const s of shots){
      if(s.strike){
        segment(glow,s.x-7,64,s.y+3,s.x+5,37,s.y,1.8,0xb29bff);
        segment(glow,s.x+5,37,s.y,s.x-4,38,s.y,2.2,0xe0d2ff);
        segment(glow,s.x-4,38,s.y,s.x,5,s.y,2.2,0xf8e7ff);
      }else if(s.arc){
        const x=(s.x+s.ex)/2+5,y=(s.y+s.ey)/2-4;
        segment(glow,s.x,15,s.y,x,23,y,1.7,0xc5a2ff);segment(glow,x,23,y,s.ex,12,s.ey,1.7,0xb2ccff);
      }else if(turret.visible){
        turret.getWorldPosition(muzzlePoint);
        turret.rotation.y=vehicle.a+Math.atan2(muzzlePoint.x-s.ex,muzzlePoint.z-s.ey);
        flash.visible=s.life>.045;nozzle.position.z=-5.1+s.life*4;
        flash.getWorldPosition(muzzlePoint);
        segment(glow,muzzlePoint.x,muzzlePoint.y,muzzlePoint.z,s.ex,13,s.ey,.65,0xffe296);
      }
    }
    for(const p of fx)put(glow,p.x,3+10*(p.life/p.max),p.y,1.5,1.5,2,0,0xffcc80);
    if(vehicle.charging){
      const sn=Math.sin(vehicle.a),cs=Math.cos(vehicle.a);
      for(const side of [-1,1])for(let i=0;i<4;i++){
        const phase=(game.time*5+i*.25)%1,back=15+phase*16,lateral=side*(11+phase*4);
        const x=vehicle.x+lateral*cs-back*sn,z=vehicle.y+lateral*sn+back*cs;
        segment(glow,x,1.4+phase*2,z,x-sn*2,2.0+phase*2,z+cs*2,.56,i%2?0xffcb6a:0x9bffdd);
      }
    }
    if(vehicle.boosting&&turbo.visible){
      const len=10+Math.sin(clock*49)*3,s=Math.sin(vehicle.a),c=Math.cos(vehicle.a);
      for(const pipe of turbo.children){
        if(!pipe.userData.exhaust)continue;
        pipe.getWorldPosition(muzzlePoint);
        const {x,y,z}=muzzlePoint;
        segment(glow,x,y,z,x-s*len,y-1,z+c*len,2.6,0xffb34f);
        segment(glow,x,y,z,x-s*4,y,z+c*4,2.5,0xffece0);
      }
    }
  }
  for(const m of fleet)updated(m);
  renderer.render(world,eye);
}
function frame(ts){
  const dt=Math.min((ts-(lastFrame||ts))/1000,.08);lastFrame=ts;clock+=dt;
  if(mode==="play"){
    accumulator+=dt;
    while(accumulator>=RULES.step&&mode==="play"){accumulator-=RULES.step;tick(RULES.step);}
    updateHud();
  }
  if(mode==="play"||mode==="intro"||frame.lastMode!==mode)drawStreet(mode==="intro",dt);
  frame.lastMode=mode;requestAnimationFrame(frame);
}

$("start").onclick=restart;$("pause").onclick=pauseGame;$("sound").onclick=toggleSound;
window.addEventListener("keydown",e=>{
  if($("library").open||e.ctrlKey||e.altKey||e.metaKey)return;
  if(e.code==="KeyM"&&!e.repeat){toggleSound();return;}
  if(e.code==="Escape"&&!e.repeat){pauseGame();return;}
  if(mode==="intro"&&e.code==="Enter"&&!document.activeElement.closest("button:not(#start)")){e.preventDefault();restart();return;}
  if(mode==="end"&&e.code==="Enter"&&!e.repeat){e.preventDefault();restart();return;}
  if(mode==="upgrade"&&/^Digit[1-3]$/.test(e.code)&&!e.repeat){choose(Number(e.code.slice(-1))-1);return;}
  if((mode==="play"||mode==="upgrade")&&driveKeys.has(e.code)&&!(mode==="upgrade"&&e.code==="Space")){e.preventDefault();keys.add(e.code);}
});
window.addEventListener("keyup",e=>keys.delete(e.code));
window.addEventListener("blur",()=>{keys.clear();if(mode==="play")pauseGame();});
document.addEventListener("visibilitychange",()=>{if(document.hidden&&mode==="play")pauseGame();});
window.addEventListener("resize",resize);resize();requestAnimationFrame(frame);

