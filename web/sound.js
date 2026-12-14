"use strict";
const RPM_STEPS=[600,1000,1500,2000,2500,3000,3500,4000,4500,5000,5500,6000];
const buffers=new Map(),loops=new Map(),lastSound=new Map(),variants=new Map(),voices=new Set();
const driveMusic=new Audio();driveMusic.loop=true;driveMusic.volume=.15;driveMusic.preload="none";
let audio,mix,drivingBus,effectsBus,muted=false,lastBoost=false,nextGroan=0;
function sample(id){
  if(buffers.has(id))return buffers.get(id);
  const raw=atob(SOUND_BANK[id]),length=raw.length/2;
  const buffer=audio.createBuffer(1,length,BANK_RATE),channel=buffer.getChannelData(0);
  for(let i=0;i<length;i++){
    const bits=raw.charCodeAt(i*2)|(raw.charCodeAt(i*2+1)<<8);
    channel[i]=(bits>=32768?bits-65536:bits)/32768;
  }
  buffers.set(id,buffer);return buffer;
}
function soundStart(){
  if(!SOUND_BANK||muted||!window.AudioContext)return;
  if(!audio){
    audio=new AudioContext();mix=audio.createGain();
    const limiter=audio.createDynamicsCompressor();limiter.threshold.value=-12;limiter.ratio.value=5;
    drivingBus=audio.createGain();effectsBus=audio.createGain();drivingBus.connect(limiter);effectsBus.connect(limiter);
    limiter.connect(mix).connect(audio.destination);mix.gain.value=.88;
    for(const id of [...RPM_STEPS.map(r=>"rpm"+r),"jet","wind","skid","street"]){
      const source=audio.createBufferSource(),gain=audio.createGain();gain.gain.value=0;
      source.buffer=sample(id);source.loop=true;source.connect(gain).connect(drivingBus);source.start();
      loops.set(id,{source,gain});
    }
  }
  if(audio.state==="suspended")audio.resume().catch(e=>console.warn("Audio resume",e.name));
  if(!driveMusic.getAttribute("src")){
    const track=SOUND_PATHS.find(path=>path.startsWith("SUNO SLOP/083 "));
    if(track)driveMusic.src=document.body.dataset.sounds+track.split("/").map(encodeURIComponent).join("/");
  }
  soundMode(mode);
}
function soundMode(next){
  if(!audio)return;
  if(next==="play"&&!muted&&driveMusic.paused&&driveMusic.getAttribute("src")){
    driveMusic.play().catch(e=>{if(e.name!=="AbortError")console.warn("Music playback",e.name);});
  }else if(next!=="play")driveMusic.pause();
  drivingBus.gain.setTargetAtTime(next==="play"?1:0,audio.currentTime,.025);
  if(next!=="play"){
    for(const voice of voices)if(!voice.ui)voice.source.stop();
  }
}
function toggleSound(){
  muted=!muted;$("sound").textContent=muted?"×":"♪";$("sound").setAttribute("aria-label",muted?"소리 켜기":"음소거");
  $("preview").muted=muted;driveMusic.muted=muted;
  if(mix)mix.gain.setTargetAtTime(muted?0:.88,audio.currentTime,.015);
  if(!muted&&mode==="play")soundStart();
}
function resetDriveSound(){
  driveMusic.pause();if(driveMusic.readyState)driveMusic.currentTime=0;
  lastBoost=false;nextGroan=.9;lastSound.clear();
  for(const v of voices)v.source.stop();
  if(audio)for(const layer of loops.values())layer.gain.gain.setTargetAtTime(0,audio.currentTime,.012);
}
function effect(id,volume,{pan=0,interval=0,count=1,ui=false,duration=Infinity}={}){
  if(!audio||muted||(!ui&&mode!=="play"))return;
  const now=audio.currentTime;
  if(now-(lastSound.get(id)??-Infinity)<interval||(!ui&&voices.size>=18))return;
  lastSound.set(id,now);
  const variant=variants.get(id)||0;variants.set(id,(variant+1)%count);
  const source=audio.createBufferSource(),gain=audio.createGain(),stereo=audio.createStereoPanner();
  source.buffer=sample(count>1?id+(variant+1):id);gain.gain.value=volume;stereo.pan.value=clamp(pan,-1,1);
  source.connect(gain).connect(stereo).connect(effectsBus);
  const voice={source,ui};voices.add(voice);
  source.onended=()=>{voices.delete(voice);source.disconnect();gain.disconnect();stereo.disconnect();};
  source.start(now);
  if(duration<source.buffer.duration){
    gain.gain.setValueAtTime(volume,now+duration*.63);
    gain.gain.exponentialRampToValueAtTime(.001,now+duration);
    source.stop(now+duration);
  }
}
function cannonSound(target){
  const dx=target.x-car.x,dy=target.y-car.y;
  const pan=.38*(dx*Math.cos(camera.a)+dy*Math.sin(camera.a))/Math.max(32,Math.hypot(dx,dy));
  effect("gun",.64,{count:3,pan,duration:Math.max(.09,fireInterval(game.ranks.cannon)*.94)});
}
function spatialEffect(id,z,level,interval,count){
  const dx=z.x-car.x,dy=z.y-car.y,dist=Math.hypot(dx,dy);
  const pan=(dx*Math.cos(camera.a)+dy*Math.sin(camera.a))/Math.max(32,dist);
  effect(id,level/(1+dist/128),{pan,interval,count});
}
function driveMix(){
  if(!audio||muted||mode!=="play")return;
  const now=audio.currentTime,fast=clamp(car.speed/RULES.boostSpeed,0,1);
  const throttle=Math.abs(car.pedal),boost=car.boosting;
  const rpm=car.rpm;
  const upper=Math.max(1,RPM_STEPS.findIndex(r=>r>=rpm));
  const high=rpm>6000?RPM_STEPS.length-1:upper,low=high-1;
  const blend=clamp((rpm-RPM_STEPS[low])/(RPM_STEPS[high]-RPM_STEPS[low]),0,1);
  const shiftDip=car.shiftLeft>0?.22*Math.sin(Math.PI*car.shiftLeft/car.shiftDuration):0;
  const level=(boost?.90:.45+.23*throttle)-shiftDip;
  for(let i=0;i<RPM_STEPS.length;i++){
    const layer=loops.get("rpm"+RPM_STEPS[i]);
    const weight=i===low?Math.cos(blend*Math.PI/2):i===high?Math.sin(blend*Math.PI/2):0;
    layer.gain.gain.setTargetAtTime(level*weight,now,.047);
    if(weight>0)layer.source.playbackRate.setTargetAtTime(clamp(rpm/RPM_STEPS[i],.72,1.35),now,.045);
  }
  const slip=clamp(Math.abs(car.slip)/140,0,1);
  loops.get("wind").gain.gain.setTargetAtTime(.23*fast*fast,now,.12);
  loops.get("street").gain.gain.setTargetAtTime(.13-.07*fast,now,.18);
  loops.get("skid").gain.gain.setTargetAtTime(.49*slip+((car.drift||keys.has("KeyS"))?.14*fast:0),now,.07);
  loops.get("jet").gain.gain.setTargetAtTime(boost?.42:0,now,boost?.055:.16);
  if(boost!==lastBoost){effect(boost?"kick":"vent",boost?.5:.34,{interval:.22});lastBoost=boost;}
  if(game.time>=nextGroan){
    nextGroan=game.time+1.6;
    let nearest=null,range=205;
    for(const z of enemies){const d=Math.hypot(z.x-car.x,z.y-car.y);if(d<range){nearest=z;range=d;}}
    if(nearest)spatialEffect(nearest.type===2?"heavy":"groan",nearest,.55,1,3);
  }
}
