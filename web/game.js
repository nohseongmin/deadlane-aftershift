"use strict";
const $=id=>document.getElementById(id);
const RULES=Object.freeze({duration:90,step:1/120,topSpeed:330,boostSpeed:640,reverseSpeed:64,brake:310,boostDrain:31,boostFill:8,turn:2.85,ramSpeed:90,maxEnemies:145,range:245,kmhPerUnit:.34,dialMax:240});
// Road speed at the upshift and net wheel acceleration in each ratio.
const GEARBOX=Object.freeze({shiftKmh:[32,58,87,120,158,224],pull:[48,39,32,26,21,16],idle:780,shiftRpm:4950,downshiftFraction:.72,upTime:.38,downTime:.27,reversePull:26});
const TURBO=Object.freeze({stockCap:410,capPerRank:65,stockPull:69,pullPerRank:17});
const ROADBLOCK=Object.freeze({first:9,solidHalf:145,gateHalf:55,carHalf:11,contactDepth:24,exitOffset:185,preview:2.1,minLead:350,solidLife:32,gateLife:16});
const CONTAMINATION=Object.freeze({depth:136,fill:15,clear:24});
const HANDLING=Object.freeze({rollingDrag:3.8,airDrag:.00040,grip:7.6,driftGrip:3.7,yawResponse:12,yawReturn:15,straightBrakeDrag:2.6,turnBrakeDrag:.16,tireScrub:.6});
const DRIFT_CHARGE=Object.freeze({minSpeed:112,minSlip:.19,rate:58});
const easeInput=(current,target,response,dt)=>current+(target-current)*(1-Math.exp(-response*dt));
const CHASE=Object.freeze({distance:76,height:31,baseFov:61,speedFov:4,boostFov:22});
const keys=new Set(), driveKeys=new Set(["KeyW","KeyA","KeyS","KeyD","ShiftLeft","ShiftRight","Space"]);
const view={w:0,h:0,dpr:1},camera={a:0,distance:CHASE.distance,boostLens:0};
let mode="intro",game,car,enemies,drops,marks,fx,shots,clock=0,accumulator=0,lastFrame=0;

let barricades=[];
function setMode(next){
  mode=next;document.body.dataset.mode=next;
  $("hud").hidden=next==="intro";$("dialog").hidden=["intro","play"].includes(next);
  $("pause").disabled=next!=="play";
  soundMode(next);
}
function restart(){
  keys.clear();resetDriveSound();setMode("play");soundStart();accumulator=0;effect("ignition",.48);
  car={x:-39,y:36,a:0,vx:0,vy:0,speed:0,hp:100,boost:60,pedal:0,gear:0,nextGear:0,shiftLeft:0,shiftDuration:0,shiftStartRpm:0,rpm:GEARBOX.idle,handbrake:0,thrust:0,earned:0,chargeHint:0,charging:false,locked:false,boosting:false,drift:false,invul:0,turn:0,yawRate:0,grip:HANDLING.grip,slip:0,roll:0};
  game={time:0,kills:0,level:1,xp:0,needed:4,ranks:{cannon:0,pulse:0,arc:0,armor:0,turbo:0,magnet:0,engine:0},offered:[],pulseTimer:0,arcTimer:0,rings:[],spawn:0,fire:.4,trail:0,shake:0,flash:0,notice:"",noticeTime:0,nextWave:ROADBLOCK.first,wave:0};
  enemies=[];barricades=[];drops=[];marks=[];fx=[];shots=[];
  game.exposure=0;
  Object.assign(game,{gates:[],nextFork:0,gatesTaken:0,relics:[],fuseSpent:false,bountyStart:0,driftStored:0,ramReady:0,tuneTime:0});
  placeFork(true);
  for(const distance of [95,175,250,330])drops.push({x:car.x,y:car.y-distance,value:1,life:25});
  camera.a=car.a;camera.distance=CHASE.distance;camera.boostLens=0;
  for(let i=0;i<34;i++)spawnEnemy(180+Math.random()*460);
  // Put an encounter in the first street visible from the chase camera.
  for(let i=0;i<5;i++){
    const z=enemies[i];z.x=car.x+(i%4-1.5)*19;z.y=car.y-295-Math.floor(i/4)*38;
  }
  document.activeElement.blur();updateHud();
}
function roadPoint(x,y,margin){
  const lx=mod(x,TILE),ly=mod(y,TILE),lo=WALL-margin,hi=TILE-lo;
  if(lx<=lo||lx>=hi||ly<=lo||ly>=hi)return {x,y,axis:""};
  const sides=[lx-lo,hi-lx,ly-lo,hi-ly],side=sides.indexOf(Math.min(...sides));
  if(side===0)return{x:x-sides[0],y,axis:"x"};if(side===1)return{x:x+sides[1],y,axis:"x"};
  if(side===2)return{x,y:y-sides[2],axis:"y"};return{x,y:y+sides[3],axis:"y"};
}
function spawnEnemy(radius){
  const a=Math.random()*TAU;
  const pos=roadPoint(car.x+Math.sin(a)*radius,car.y+Math.cos(a)*radius,23+Math.random()*28);
  const r=Math.random(),type=game.time>32&&r<.16?2:game.time>12&&r<.34?1:0;
  enemies.push({x:pos.x,y:pos.y,type,hp:breeds[type].health,a,phase:Math.random()*TAU,hit:0});
}
function particles(x,y,color,count,power){
  for(let i=0;i<count;i++){
    const a=Math.random()*TAU,s=Math.random()*power,life=.17+Math.random()*.26;
    fx.push({x,y,vx:Math.cos(a)*s,vy:Math.sin(a)*s,color,life,max:life});
  }
}
function hitCar(amount){
  if(car.invul>0)return;
  car.hp=Math.max(0,car.hp-amount/(1+game.ranks.armor*.30));car.invul=.7;game.flash=.2;game.shake=4;effect("crash",.65,{interval:.25});
  if(car.hp===0&&game.relics.includes("fuse")&&!game.fuseSpent){
    game.fuseSpent=true;car.hp=45;car.invul=2;game.notice="구급 퓨즈 작동 · 체력 45";game.noticeTime=2.6;effect("equip",.5);
  }
}
function transmission(wheelSpeed,pedal,dt){
  const kmh=Math.max(0,wheelSpeed)*RULES.kmhPerUnit;
  if(car.shiftLeft===0){
    let next=car.gear;
    if(next<GEARBOX.pull.length-1&&kmh>=GEARBOX.shiftKmh[next])next++;
    else if(next>0&&kmh<GEARBOX.shiftKmh[next-1]*GEARBOX.downshiftFraction)next--;
    if(next!==car.gear){
      car.nextGear=next;car.shiftDuration=next>car.gear?GEARBOX.upTime:GEARBOX.downTime;
      car.shiftLeft=car.shiftDuration;car.shiftStartRpm=car.rpm;
    }
  }
  const ratio=car.nextGear;
  const roadRpm=Math.abs(wheelSpeed)*RULES.kmhPerUnit*GEARBOX.shiftRpm/GEARBOX.shiftKmh[wheelSpeed<0?0:ratio];
  const launchRpm=GEARBOX.idle+Math.abs(pedal)*900;
  const targetRpm=Math.max(launchRpm,roadRpm)+car.thrust*420;
  let clutch=1;
  if(car.shiftLeft>0){
    car.shiftLeft=Math.max(0,car.shiftLeft-dt);
    const phase=1-car.shiftLeft/car.shiftDuration;
    clutch=1-.97*Math.sin(phase*Math.PI)**.7;
    car.rpm=car.shiftStartRpm+(targetRpm-car.shiftStartRpm)*phase;
    if(phase>=.5)car.gear=ratio;
  }else car.rpm=easeInput(car.rpm,targetRpm,12,dt);
  return clutch;
}
function drive(dt){
  const forward=Math.sin(car.a),north=-Math.cos(car.a),right=-north;
  let long=car.vx*forward+car.vy*north,side=car.vx*right+car.vy*forward;
  const steer=Number(keys.has("KeyD"))-Number(keys.has("KeyA")),gas=keys.has("KeyW"),reverse=keys.has("KeyS");
  const shift=keys.has("ShiftLeft")||keys.has("ShiftRight"),brake=keys.has("Space");
  car.pedal=easeInput(car.pedal,Number(gas)-Number(reverse),gas||reverse?19:28,dt);
  car.handbrake=easeInput(car.handbrake,Number(brake),brake?22:15,dt);
  if(!shift||car.boost>=45)car.locked=false;
  car.boosting=shift&&!reverse&&!brake&&!car.locked&&car.boost>0;
  car.thrust=easeInput(car.thrust,Number(car.boosting),car.boosting?24:16,dt);
  if(!car.boosting&&car.thrust<.003)car.thrust=0;
  const {engine,turbo}=game.ranks,cruise=cruiseCap(engine);
  const cap=cruise+(turboCap(engine,turbo)-cruise)*car.thrust;
  const pedal=Math.abs(car.pedal)<.012?0:car.pedal;
  const speed=Math.hypot(long,side),wheelSpeed=Math.sign(long)*speed;
  const clutch=transmission(wheelSpeed,pedal,dt),pull=GEARBOX.pull[car.gear];
  const tunePull=ENGINE.kickPull*game.tuneTime/ENGINE.kickSeconds;
  game.tuneTime=Math.max(0,game.tuneTime-dt);
  const power=pedal>0?pedal*(pull*(1+engine*ENGINE.pullStep)+tunePull):pedal*GEARBOX.reversePull;
  const braking=pedal*long<0;
  const boostPull=TURBO.stockPull*(1+engine*ENGINE.pullStep)+Math.min(4,turbo)*TURBO.pullPerRank;
  const accel=braking?pedal*RULES.brake:(power*(1-car.thrust)+boostPull*car.thrust)*clutch;
  if(accel>0&&long<cap)long=Math.min(cap,long+dt*accel);
  else if(accel<0)long=Math.max(-RULES.reverseSpeed,long+dt*accel);
  else{
    const drag=HANDLING.rollingDrag+HANDLING.airDrag*long*long;
    const floor=accel>0&&long>=cap?cap:0;
    long=Math.sign(long)*Math.max(floor,Math.abs(long)-drag*dt);
  }
  if(!car.drift)car.forwardEntry=long>0;
  car.drift=car.handbrake>.14&&speed>65;
  car.turn+=(steer-car.turn)*(1-Math.exp(-dt*17));
  const brakeDrag=HANDLING.straightBrakeDrag+(HANDLING.turnBrakeDrag-HANDLING.straightBrakeDrag)*Math.abs(car.turn);
  long*=Math.exp(-dt*car.handbrake*brakeDrag);
  const targetYaw=car.turn*RULES.turn*(1+.56*car.handbrake)*clamp(speed/81,(gas||reverse)?(brake?.8:.42):0,1)*clamp(1.2-speed/1300,.69,1.15)*Math.sign(long||1);
  car.yawRate+=(targetYaw-car.yawRate)*(1-Math.exp(-dt*(steer?HANDLING.yawResponse:HANDLING.yawReturn)));
  const yaw=car.yawRate*dt;car.a+=yaw;
  // The chassis can rotate before its velocity changes. Tires regain side grip progressively.
  const gripTarget=HANDLING.grip+(HANDLING.driftGrip-HANDLING.grip)*car.handbrake;
  car.grip+=(gripTarget-car.grip)*(1-Math.exp(-dt*(car.drift?24:6)));
  const wheelLong=long*Math.cos(yaw)+side*Math.sin(yaw),wheelSide=side*Math.cos(yaw)-long*Math.sin(yaw);
  // Grip turns the velocity vector back toward the wheels. Only tire scrub dissipates speed.
  const slipAngle=Math.atan2(wheelSide,Math.abs(wheelLong));
  const settledAngle=slipAngle*Math.exp(-car.grip*dt);
  const rollingSpeed=Math.hypot(wheelLong,wheelSide)*Math.exp(-HANDLING.tireScrub*Math.sin(slipAngle)**2*dt);
  const across=rollingSpeed*Math.sin(settledAngle);
  car.slip=across;
  const load=clamp(-across/130,-1,1);
  car.roll+=(load*.057-car.roll)*(1-Math.exp(-dt*8));
  const along=Math.sign(wheelLong||1)*rollingSpeed*Math.cos(settledAngle);
  const f=Math.sin(car.a),n=-Math.cos(car.a);
  car.vx=f*along-n*across;car.vy=n*along+f*across;
  const p=roadPoint(car.x+car.vx*dt,car.y+car.vy*dt,17);
  car.x=p.x;car.y=p.y;
  if(p.axis){
    const impact=p.axis==="x"?Math.abs(car.vx):Math.abs(car.vy);
    if(impact>170){hitCar(7);particles(car.x,car.y,"#ffba62",8,90);}
    if(p.axis==="x")car.vx*=-.2;else car.vy*=-.2;
  }
  car.speed=Math.hypot(car.vx,car.vy);car.invul=Math.max(0,car.invul-dt);
  const slipRatio=Math.abs(across)/Math.max(1,car.speed);
  const sliding=car.drift&&car.forwardEntry&&!reverse&&!p.axis&&along>0&&car.speed>DRIFT_CHARGE.minSpeed&&slipRatio>DRIFT_CHARGE.minSlip&&!car.boosting;
  if(sliding&&!car.charging&&car.chargeHint<=0)car.earned=0;
  car.charging=sliding;
  const gain=sliding?DRIFT_CHARGE.rate*clamp((slipRatio-DRIFT_CHARGE.minSlip)*1.6,0,1)*clamp(car.speed/RULES.topSpeed,.4,1.3):0;
  if(game.relics.includes("flywheel")){
    if(sliding)game.driftStored+=gain*dt;
    if(!car.drift){
      if(game.driftStored>=3){blastAt(car,BLAST.flywheel);effect("arc",.54,{count:3});}
      game.driftStored=0;
    }
  }
  const fill=car.boosting||car.thrust>.02?-RULES.boostDrain*car.thrust/(1+game.ranks.turbo*.38):RULES.boostFill;
  const reserve=clamp(car.boost+fill*dt,0,100);
  const earned=Math.min(100-reserve,gain*dt);
  car.boost=reserve+earned;
  if(sliding){car.earned+=earned;car.chargeHint=.8;}else car.chargeHint=Math.max(0,car.chargeHint-dt);
  if(car.boost<=0)car.locked=true;
  car.wheelAngle=mod((car.wheelAngle||0)-long*dt/4.5,TAU);
  if((car.drift||car.boosting)&&car.speed>55){
    game.trail-=dt;
    if(game.trail<=0){game.trail=.035;marks.push({x:car.x-f*16,y:car.y-n*16,a:car.a,life:2.8,kind:"rubber"});}
  }
}
function kill(z){
  game.kills++;const value=z.type===2?3:1;
  if(game.relics.includes("coin")&&(game.kills-game.bountyStart)%8===0){
    game.xp+=4;car.boost=Math.min(100,car.boost+12);effect("pick",.42,{count:2,interval:.12});
  }
  drops.push({x:z.x,y:z.y,value,life:16});
  marks.push({x:z.x,y:z.y,a:z.a,life:5,kind:"stain"});
  particles(z.x,z.y,z.type===2?"#c0a2ee":"#aece83",6,95);
}
function ambush(){
  game.nextWave+=Math.max(9,13-game.time*.035);game.wave++;
  const solid=game.wave%2===1;
  const dx=car.speed>35?car.vx:Math.sin(car.a),dy=car.speed>35?car.vy:-Math.cos(car.a);
  const vertical=Math.abs(dy)>=Math.abs(dx),sign=Math.sign(vertical?dy:dx)||1;
  const lane=vertical?car.x:car.y,along=vertical?car.y:car.x;
  const mid=Math.round(lane/TILE)*TILE,offset=clamp(lane-mid,-72,72);
  const center=solid?mid:mid+(offset<0?-48:48);
  const lead=Math.max(ROADBLOCK.minLead,car.speed*ROADBLOCK.preview);
  // Place the closure beyond a junction so both turns are open on approach.
  const junction=sign*Math.ceil((sign*along+lead)/TILE)*TILE;
  const ahead=solid?junction+sign*ROADBLOCK.exitOffset:along+sign*lead;
  const x=vertical?center:ahead,y=vertical?ahead:center;
  if(barricades.some(b=>b.solid&&b.vertical===vertical&&Math.abs(b.x-x)+Math.abs(b.y-y)<ROADBLOCK.exitOffset))return;
  barricades.push({x,y,vertical,sign,solid,life:solid?ROADBLOCK.solidLife:ROADBLOCK.gateLife});
  for(let i=0;i<15+Math.floor(game.time/4)&&enemies.length<RULES.maxEnemies;i++){
    const spread=(Math.random()-.5)*155,depth=sign*(32+Math.random()*100);
    const depthOffset=solid?-depth:depth;
    const pos=roadPoint(x+(vertical?spread:depthOffset),y+(vertical?depthOffset:spread),9);
    const type=game.time>30&&i%7===0?2:i%4===0?1:0;
    enemies.push({x:pos.x,y:pos.y,type,hp:breeds[type].health,a:car.a+Math.PI,phase:Math.random()*TAU,hit:0});
  }
  effect("siren",.37,{interval:3});
}
function checkBarricades(dt){
  if(game.time>=game.nextWave)ambush();
  let inGas=false;
  for(const b of barricades){
    b.life-=dt;
    const across=b.vertical?car.x-b.x:car.y-b.y,along=b.vertical?car.y-b.y:car.x-b.x;
    const halfWidth=b.solid?ROADBLOCK.solidHalf:ROADBLOCK.gateHalf;
    if(b.solid&&Math.abs(across)<halfWidth&&Math.abs(along)<CONTAMINATION.depth)inGas=true;
    if(Math.abs(across)>halfWidth+ROADBLOCK.carHalf||Math.abs(along)>ROADBLOCK.contactDepth)continue;
    if(!b.solid&&car.boosting&&car.speed>RULES.ramSpeed){particles(car.x,car.y,"#ffc97d",24,170);effect("debris",.8,{interval:.15});game.shake=3;b.life=0;continue;}
    const normal=b.vertical?"vy":"vx",coord=b.vertical?"y":"x";
    const speed=Math.abs(car[normal]);
    if(speed>100){hitCar(b.solid?26:14);particles(car.x,car.y,"#ffba65",12,110);}
    const side=Math.sign(along)||-Math.sign(car[normal])||1;
    car[coord]=(b.vertical?b.y:b.x)+side*ROADBLOCK.contactDepth;
    if(car[normal]*side<0)car[normal]*=-.25;
    car.speed=Math.hypot(car.vx,car.vy);
  }
  barricades=barricades.filter(b=>b.life>0);
  game.exposure=clamp(game.exposure+(inGas?CONTAMINATION.fill:-CONTAMINATION.clear)*dt,0,100);
}
function hunt(dt){
  game.spawn-=dt;
  if(game.spawn<=0){
    game.spawn=.29-game.time*.0016;
    const far=Math.max(410,Math.min(750,530+car.speed*.20));
    for(let i=0;i<2+Math.floor(game.time/26)&&enemies.length<RULES.maxEnemies;i++)spawnEnemy(far*(.72+Math.random()*.33));
  }
  let target=null,nearest=RULES.range**2;
  for(const z of enemies){
    if(z.hp<=0)continue;
    let dx=car.x-z.x,dy=car.y-z.y,d=Math.hypot(dx,dy);
    if(d>1300){z.hp=0;continue;}
    // If a building blocks a diagonal, follow its face until the next street opens.
    const pace=breeds[z.type].speed*(1+.10*Math.sin(z.phase+game.time*3)),step=pace*dt/Math.max(1,d);
    let pos=roadPoint(z.x+dx*step,z.y+dy*step,7);
    if(pos.axis==="x"&&Math.abs(dy)<TILE*.55){
      const around=mod(z.y,TILE)<TILE/2?-1:1;pos=roadPoint(pos.x,pos.y+around*pace*dt*.8,7);
    }else if(pos.axis==="y"&&Math.abs(dx)<TILE*.55){
      const around=mod(z.x,TILE)<TILE/2?-1:1;pos=roadPoint(pos.x+around*pace*dt*.8,pos.y,7);
    }
    z.a=Math.atan2(dx,-dy);z.x=pos.x;z.y=pos.y;z.hit=Math.max(0,z.hit-dt);
    const f=Math.sin(car.a),n=-Math.cos(car.a);
    if(Math.abs(dx*f+dy*n)<25+z.type*2&&Math.abs(-dx*n+dy*f)<16+z.type*2&&z.hit===0){
      if(car.speed>=RULES.ramSpeed){
        if(game.ranks.pulse&&game.ranks.armor&&game.time>=game.ramReady){
          game.ramReady=game.time+1.2;blastAt(z,BLAST.ram);effect("pulse",.61);
          if(z.hp<=0)continue;
        }
        z.hp-=car.boosting?4:2;z.hit=.35;
        spatialEffect("ram",z,.64,.09,3);
        if(z.hp<=0){kill(z);continue;}
        z.x-=dx/Math.max(d,1)*18;z.y-=dy/Math.max(d,1)*18;car.vx*=.87;car.vy*=.87;
      }else{hitCar(z.type===2?18:10);z.hit=.3;}
    }
    const d2=dx*dx+dy*dy;if(d2<nearest){target=z;nearest=d2;}
  }
  game.fire-=dt;
  if(game.ranks.cannon>0&&game.fire<=0&&target&&target.hp>0){
    game.fire=fireInterval(game.ranks.cannon);target.hp--;
    shots.push({x:car.x,y:car.y,ex:target.x,ey:target.y,life:.105});cannonSound(target);
    particles(target.x,target.y,"#ffd785",3,60);if(target.hp<=0)kill(target);
    if(game.ranks.turbo&&car.boosting){blastAt(target,BLAST.shell);effect("debris",.28,{interval:.22});}
  }
  fireSpecials(dt);
  enemies=enemies.filter(z=>z.hp>0);
  for(const item of drops){
    item.life-=dt;const dx=car.x-item.x,dy=car.y-item.y,d=Math.hypot(dx,dy);
    if(d<24){game.xp+=item.value;item.life=0;effect("pick",.21,{interval:.14,count:2});}
    else if(d<135+game.ranks.magnet*42){const pull=(220+car.speed)*dt/d;item.x+=dx*pull;item.y+=dy*pull;}
  }
  drops=drops.filter(o=>o.life>0);
}
function damageEnemy(z,amount){
  z.hp-=amount;
  if(z.hp<=0)kill(z);
}
function fireSpecials(dt){
  const ranks=game.ranks;
  game.rings=game.rings.filter(r=>(r.life-=dt)>0);
  if(ranks.pulse>0 && (game.pulseTimer-=dt)<=0){
    const radius=95+20*ranks.pulse;
    if(enemies.some(z=>z.hp>0&&Math.hypot(z.x-car.x,z.y-car.y)<radius)){
      game.pulseTimer=2.6;game.rings.push({x:car.x,y:car.y,radius,life:.36});
      for(const z of enemies)if(z.hp>0&&Math.hypot(z.x-car.x,z.y-car.y)<radius)damageEnemy(z,ranks.pulse);
      effect("pulse",.58);
    }
  }
  if(ranks.arc===0 || (game.arcTimer-=dt)>0)return;
  const struck=new Set();let x=car.x,y=car.y;
  for(let i=0;i<Math.min(8,1+ranks.arc);i++){
    let near=null,range=i===0?215:120;
    for(const z of enemies){
      if(z.hp<=0||struck.has(z))continue;
      const d=Math.hypot(z.x-x,z.y-y);if(d<range){near=z;range=d;}
    }
    if(!near)break;
    struck.add(near);shots.push({x,y,ex:near.x,ey:near.y,life:.20,arc:true});
    damageEnemy(near,1);x=near.x;y=near.y;
  }
  if(struck.size){game.arcTimer=1.8;effect("arc",.50,{count:3});}
}
const meters=units=>(units*RULES.kmhPerUnit/3.6).toFixed(1)+" m";
const fireInterval=rank=>.76/(1+(rank-1)*.4);
const upgrades=[
  {id:"cannon",kind:"weapon",name:"속사포",desc:r=>r?"발사 간격 "+fireInterval(r).toFixed(2)+" → "+fireInterval(r+1).toFixed(2)+"초":"지붕에 포탑 장착 · "+fireInterval(1).toFixed(2)+"초마다 자동 사격"},
  {id:"pulse",kind:"weapon",name:"충격파 발생기",desc:r=>"2.6초마다 주변 "+meters(115+r*20)+" 안의 적에게 피해 "+(r+1)},
  {id:"arc",kind:"weapon",name:"연쇄 전격",desc:r=>"최대 "+Math.min(8,r+2)+"마리에 전격 · 재사용 1.8초"},
  {id:"armor",kind:"passive",name:"보강 차체",desc:r=>"내구도 30 회복 · 피해 감소율 "+Math.round(100-100/(1+r*.3))+" → "+Math.round(100-100/(1+(r+1)*.3))+"%"},
  {id:"turbo",kind:"passive",name:"터보 인젝터",desc:r=>"즉시 완충 · 분사 지속 "+(100*(1+(r+1)*.38)/RULES.boostDrain).toFixed(1)+"초 · 최고 "+Math.round(turboCap(game.ranks.engine,r+1)*RULES.kmhPerUnit)+" km/h"},
  {id:"engine",kind:"passive",name:"엔진 튜닝",desc:r=>"일반 최고속 "+cruiseKmh(r)+" → "+cruiseKmh(r+1)+" km/h · 순정 대비 가속 +"+Math.round((r+1)*ENGINE.pullStep*100)+"%"},
  {id:"magnet",kind:"passive",name:"자기 회수기",desc:r=>"부품 회수 거리 "+meters(135+r*42)+" → "+meters(177+r*42)}
];
function offerCards(){
  if(game.level===2)return ["cannon","armor","engine"].map(id=>upgrades.find(u=>u.id===id));
  const pool=upgrades.filter(u=>u.id!=="engine"||game.ranks.engine<ENGINE.max);
  for(let i=pool.length-1;i>0;i--){const j=Math.floor(Math.random()*(i+1));[pool[i],pool[j]]=[pool[j],pool[i]];}
  const choices=pool.slice(0,3);
  if(choices.every(u=>u.kind===choices[0].kind))choices[2]=pool.find(u=>u.kind!==choices[0].kind);
  if(game.level%2===1){
    const recipe=RECIPES.find(r=>r.parts.filter(id=>game.ranks[id]>0).length===1);
    if(recipe){
      const partner=pool.find(u=>recipe.parts.includes(u.id)&&!game.ranks[u.id]);
      if(!choices.includes(partner))choices[choices.findIndex(u=>u.kind===partner.kind)]=partner;
    }
  }
  return choices;
}
function showDialog(next,code,title,message){
  setMode(next);if(next!=="upgrade")keys.clear();$("eyebrow").textContent=code;$("dialogTitle").textContent=title;$("message").textContent=message;$("actions").replaceChildren();
}
function action(title,fn,css="primary"){
  const b=document.createElement("button");b.className=css;b.textContent=title;b.onclick=fn;$("actions").append(b);return b;
}
function resume(){if(mode!=="upgrade")keys.clear();setMode("play");accumulator=0;document.activeElement.blur();soundStart();}
function choose(index){
  if(mode!=="upgrade")return;
  const u=game.offered[index];if(!u)return;
  const recipe=RECIPES.find(r=>r.parts.includes(u.id)&&!hasRecipe(r));
  game.ranks[u.id]++;
  if(u.id==="engine")game.tuneTime=ENGINE.kickSeconds;
  if(u.id==="engine"&&game.ranks.engine===ENGINE.max){
    for(const gate of game.gates)if(gate.kind==="engine")gate.service=true;
  }
  if(u.id==="armor")car.hp=Math.min(100,car.hp+30);
  if(u.id==="turbo")car.boost=100;
  game.notice=recipe&&hasRecipe(recipe)?recipe.name+" 완성 · "+recipe.effect:u.name+" Lv."+game.ranks[u.id]+" 장착";game.noticeTime=2.7;resume();effect("equip",.5,{ui:true});updateHud();
}
function levelUp(){
  game.xp-=game.needed;game.needed+=4;game.level++;effect("level",.56,{ui:true});
  showDialog("upgrade","FIELD WORKSHOP   /   LV."+String(game.level).padStart(2,"0"),"증강 선택","장착할 무기 또는 패시브 하나를 고르세요.");
  game.offered=offerCards();
  game.offered.forEach((u,i)=>{
    const r=game.ranks[u.id],b=action("",()=>choose(i),"choice "+u.kind);
    const type=document.createElement("span");type.className="kind";type.textContent=u.kind==="weapon"?"무기  /  WEAPON":"패시브  /  PASSIVE";
    const art=document.createElement("canvas");art.width=310;art.height=156;art.setAttribute("aria-hidden","true");cardArt(art,u.id,u.kind);
    const title=document.createElement("b");title.textContent=u.name;
    const desc=document.createElement("small");desc.textContent=u.desc(r);
    const recipe=RECIPES.find(s=>s.parts.includes(u.id));
    if(recipe){
      const other=recipe.parts.find(id=>id!==u.id),hint=document.createElement("em");
      hint.className="recipe";hint.textContent=(game.ranks[other]?(r?"활성":"즉시 완성"):"+"+upgrades.find(p=>p.id===other).name)+" · "+recipe.name+"\n"+recipe.effect;
      desc.append(hint);
    }
    const rank=document.createElement("span");rank.className="rank";rank.textContent=r?"Lv."+r+"  →  Lv."+(r+1):"신규 장착";
    const hotkey=document.createElement("kbd");hotkey.textContent=String(i+1);b.append(type,art,title,desc,rank,hotkey);
  });
  $("actions").firstChild.focus();
}
function pauseGame(){
  if(mode==="pause"){resume();return;}if(mode!=="play")return;
  showDialog("pause","PIT RADIO   /   HOLD","일시 정지",runSummary());
  effect("pause",.30,{ui:true});action("주행 재개",resume).focus();action("처음부터",restart,"secondary");
}
function finish(win){
  showDialog("end",win?"TRANSMISSION   /   CLEAR":"TRANSMISSION   /   LOST",win?"봉쇄구역 돌파":game.exposure>=100?"운전자 감염":"차량 운행 불가",
    Math.floor(game.time)+"초 생존  ·  "+game.kills+"마리 처치  ·  차량 레벨 "+game.level+"\n"+runSummary());
  effect(win?"clear":"lost",.64,{ui:true});
  action("다시 달리기  ↗",restart).focus();
}
function tick(dt){
  game.time+=dt;game.flash=Math.max(0,game.flash-dt);game.shake=Math.max(0,game.shake-18*dt);game.noticeTime-=dt;
  drive(dt);checkBarricades(dt);updateFork();hunt(dt);
  for(const p of fx){p.x+=p.vx*dt;p.y+=p.vy*dt;p.life-=dt;}
  for(const list of [marks,shots])for(const p of list)p.life-=dt;
  fx=fx.filter(p=>p.life>0);marks=marks.filter(p=>p.life>0);shots=shots.filter(p=>p.life>0);
  const yawDelta=Math.atan2(Math.sin(car.a-camera.a),Math.cos(car.a-camera.a));
  camera.a+=yawDelta*(1-Math.exp(-dt*(car.drift?4.1:7.8)));
  const lens=car.boosting?1:.32*game.tuneTime/ENGINE.kickSeconds;
  camera.boostLens+=(lens-camera.boostLens)*(1-Math.exp(-dt*(lens>camera.boostLens?17:4.8)));
  if(car.hp<=0||game.exposure>=100)finish(false);else if(game.time>=RULES.duration)finish(true);else if(game.xp>=game.needed)levelUp();
}
function updateHud(){
  const seconds=Math.ceil(Math.max(0,RULES.duration-game.time));
  $("time").textContent=String(Math.floor(seconds/60)).padStart(2,"0")+":"+String(seconds%60).padStart(2,"0");
  $("kills").textContent=game.kills;$("level").textContent=String(game.level).padStart(2,"0");
  const xp=Math.min(game.needed,game.xp);
  $("xp").style.width=xp/game.needed*100+"%";
  $("xpText").textContent=xp+" / "+game.needed;
  $("xpTrack").setAttribute("aria-valuenow",xp);$("xpTrack").setAttribute("aria-valuemax",game.needed);
  const kmh=Math.round(car.speed*RULES.kmhPerUnit);
  $("speed").textContent=String(kmh).padStart(3,"0");
  $("needle").setAttribute("transform","rotate("+(-132+264*clamp(kmh/RULES.dialMax,0,1))+" 100 99)");
  const forward=car.vx*Math.sin(car.a)-car.vy*Math.cos(car.a);
  $("gear").textContent=forward< -1?"R":car.speed<2&&Math.abs(car.pedal)<.03?"N":"D"+(car.gear+1);
  $("gear").classList.toggle("shifting",car.shiftLeft>0);
  for(const [bar,value] of [["hp",car.hp],["boost",car.boost]]){
    $(bar).setAttribute("stroke-dashoffset",100-value);$(bar+"Text").textContent=Math.ceil(value)+"%";
  }
  $("boostLabel").textContent=car.chargeHint>0?(car.earned>=1?"드리프트 +"+Math.floor(car.earned)+"%":car.boost>=99.9?"부스터 완충":"드리프트 충전"):car.boosting?"분사 중":"";
  $("boost").classList.toggle("charging",car.charging);
  $("hp").classList.toggle("low",car.hp<30);
  $("exposure").hidden=game.exposure<=0;
  if(game.exposure>0){
    $("exposure").textContent="오염 "+Math.ceil(game.exposure)+"% · 구역 이탈";
    $("exposure").style.setProperty("--dose",game.exposure+"%");
  }
  $("systemsText").textContent="니트로 "+Math.ceil(car.boost)+"%, 체력 "+Math.ceil(car.hp)+"%";
  $("alert").textContent=game.noticeTime>0?game.notice:"";
  showForkHint();
  driveMix();
}
function resize(){
  view.w=window.innerWidth;view.h=window.innerHeight;view.dpr=Math.min(window.devicePixelRatio||1,1.4);
  renderer.setPixelRatio(view.dpr);renderer.setSize(view.w,view.h,false);
  eye.aspect=view.w/view.h;eye.updateProjectionMatrix();
}
