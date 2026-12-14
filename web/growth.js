"use strict";
const ENGINE=Object.freeze({max:5,speedStep:38,pullStep:.15,kickSeconds:1.1,kickPull:45});
const FORK=Object.freeze({firstDistance:530,minLead:445,leadSeconds:2.3,offset:67,halfWidth:39,depth:23,interval:13,lifetime:10});
const RELICS=Object.freeze([
  {id:"flywheel",name:"천둥 플라이휠",effect:"드리프트로 니트로 3%를 모으고 놓으면 주변에 낙뢰"},
  {id:"coin",name:"현상금 주화",effect:"8마리 처치마다 경험치 +4, 니트로 +12%"},
  {id:"fuse",name:"구급 퓨즈",effect:"차체 파괴 시 한 번 체력 45로 복구"}
]);
const RECIPES=Object.freeze([
  {id:"shell",parts:["cannon","turbo"],name:"폭열포",effect:"부스터 분사 중 속사포 탄환이 범위 폭발"},
  {id:"ram",parts:["pulse","armor"],name:"지진 범퍼",effect:"고속으로 적을 들이받으면 추가 충격파"}
]);
const BLAST=Object.freeze({
  shell:{radius:96,damage:2,color:0xff9d48,duration:.30},
  ram:{radius:142,damage:2,color:0xffe78b,duration:.42},
  flywheel:{radius:175,damage:3,color:0xc7a0ff,duration:.34}
});
const cruiseCap=rank=>RULES.topSpeed+rank*ENGINE.speedStep;
const turboCap=(engine,turbo)=>Math.min(RULES.boostSpeed,TURBO.stockCap+engine*ENGINE.speedStep+turbo*TURBO.capPerRank);
const cruiseKmh=rank=>Math.round(cruiseCap(rank)*RULES.kmhPerUnit);
const hasRecipe=recipe=>recipe.parts.every(id=>game.ranks[id]>0);

function placeFork(first=false){
  const vertical=Math.abs(Math.cos(car.a))>=Math.abs(Math.sin(car.a));
  const sign=vertical?Math.sign(-Math.cos(car.a)):Math.sign(Math.sin(car.a));
  const center=Math.round((vertical?car.x:car.y)/TILE)*TILE;
  const ahead=(vertical?car.y:car.x)+sign*(first?FORK.firstDistance:Math.max(FORK.minLead,car.speed*FORK.leadSeconds));
  const position=kind=>{
    const side=kind==="engine"?1:-1;
    const lane=center+side*FORK.offset*(vertical?-sign:sign);
    const service=kind==="engine"?game.ranks.engine>=ENGINE.max:game.relics.length>=RELICS.length;
    return {kind,service,vertical,x:vertical?lane:ahead,y:vertical?ahead:lane};
  };
  const pair=[position("relic"),position("engine")];
  // Keep both passages accessible when a closure already occupies the approach.
  if(barricades.some(b=>b.vertical===vertical&&Math.abs((vertical?b.x:b.y)-center)<WALL&&
     ((vertical?b.y-car.y:b.x-car.x)*sign)>0&&((vertical?b.y:b.x)-ahead)*sign<100)){
    game.nextFork=game.time+2;return;
  }
  game.gates=pair;game.forkExpires=game.time+FORK.lifetime;
}

function collectGate(kind){
  let reward;
  if(kind==="engine"&&game.ranks.engine<ENGINE.max){
    game.ranks.engine++;
    game.tuneTime=ENGINE.kickSeconds;
    reward="엔진 Lv."+game.ranks.engine+" · 최고 "+cruiseKmh(game.ranks.engine)+" km/h";
  }else if(kind==="relic"&&game.relics.length<RELICS.length){
    const relic=RELICS.find(r=>!game.relics.includes(r.id));
    game.relics.push(relic.id);
    if(relic.id==="coin")game.bountyStart=game.kills;
    reward=relic.name+" · "+relic.effect;
  }else{
    car.hp=Math.min(100,car.hp+25);car.boost=100;
    reward="피트 서비스 · 체력 +25 / 니트로 완충";
  }
  game.gates=[];game.nextFork=game.time+FORK.interval;
  game.gatesTaken++;game.notice=reward;game.noticeTime=3.4;
  particles(car.x,car.y,kind==="engine"?"#82e3d5":"#ffd785",15,100);
  effect(kind==="engine"?"kick":"level",.48);
}
function updateFork(){
  if(!game.gates.length){if(game.time>=game.nextFork)placeFork();return;}
  for(const gate of game.gates){
    const dx=car.x-gate.x,dy=car.y-gate.y;
    if(Math.abs(gate.vertical?dx:dy)<=FORK.halfWidth&&Math.abs(gate.vertical?dy:dx)<=FORK.depth){
      collectGate(gate.kind);return;
    }
  }
  if(game.time>=game.forkExpires){game.gates=[];game.nextFork=game.time+2;}
}
function showForkHint(){
  const hint=$("forkHint"),[gold,engine]=game.gates;
  if(!gold){hint.hidden=true;return;}
  const dx=(gold.x+engine.x)/2-car.x,dy=(gold.y+engine.y)/2-car.y;
  const facing=dx*Math.sin(camera.a)-dy*Math.cos(camera.a);
  hint.hidden=facing<0||Math.abs(dx*Math.cos(camera.a)+dy*Math.sin(camera.a))>facing+90;
  if(hint.hidden)return;
  const relic=RELICS.find(r=>!game.relics.includes(r.id));
  const goldLeft=(gold.x-engine.x)*Math.cos(camera.a)+(gold.y-engine.y)*Math.sin(camera.a)<0;
  const left=$(goldLeft?"forkLeft":"forkRight"),right=$(goldLeft?"forkRight":"forkLeft");
  left.className="relicLane";right.className="engineLane";
  left.textContent=relic?"유물 · "+relic.name:"정비 · 수리 / 완충";
  right.textContent=game.ranks.engine<ENGINE.max?"엔진 · 최고 "+cruiseKmh(game.ranks.engine+1)+" km/h":"정비 · 수리 / 완충";
}
function blastAt(point,blast){
  game.rings.push({x:point.x,y:point.y,radius:blast.radius,life:blast.duration,duration:blast.duration,color:blast.color});
  let bolts=0;
  for(const z of enemies){
    if(z.hp<=0||Math.hypot(z.x-point.x,z.y-point.y)>=blast.radius)continue;
    if(blast===BLAST.flywheel&&bolts<5){
      shots.push({x:z.x,y:z.y,ex:z.x,ey:z.y,life:.20,strike:true});bolts++;
    }
    damageEnemy(z,blast.damage);
  }
}
function runSummary(){
  const items=game.relics.map(id=>RELICS.find(r=>r.id===id).name+(id==="fuse"&&game.fuseSpent?"(사용)":""));
  const weapons=RECIPES.filter(hasRecipe).map(r=>r.name);
  return "주행 최고 "+cruiseKmh(game.ranks.engine)+" km/h · 게이트 "+game.gatesTaken+"개"+
    (items.length?"\n유물  "+items.join(" · "):"")+(weapons.length?"\n시너지  "+weapons.join(" · "):"");
}
