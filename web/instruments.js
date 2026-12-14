"use strict";
function makeDial(){
  const svg=$("dial"),systems=$("systemRings");
  const el=(parent,tag,props,text)=>{
    const node=document.createElementNS("http://www.w3.org/2000/svg",tag);
    for(const [key,val] of Object.entries(props))node.setAttribute(key,val);
    if(text!==undefined)node.textContent=text;parent.append(node);return node;
  };
  const point=(value,r)=>{
    const a=(-132+264*value/RULES.dialMax)*Math.PI/180;
    return [100+Math.sin(a)*r,99-Math.cos(a)*r];
  };
  const arc=(lo,hi,r,color,width,parent=svg)=>{
    const start=point(lo,r),end=point(hi,r);
    return el(parent,"path",{d:"M"+start+" A"+r+","+r+" 0 "+((hi-lo)/RULES.dialMax*264>180?1:0)+" 1 "+end,fill:"none",stroke:color,"stroke-width":width});
  };
  for(const [id,r,width,color] of [["boost",85,7,"#ffb46d"],["hp",69,5,"#89e2ca"]]){
    arc(0,RULES.dialMax,r,"#344753",width,systems);
    const fill=arc(0,RULES.dialMax,r,color,width,systems);
    fill.id=id;fill.setAttribute("pathLength",100);fill.setAttribute("stroke-dasharray","100 100");
  }
  for(let i=0;i<=24;i++){
    const [x1,y1]=point(i*10,i%3===0?73:76),[x2,y2]=point(i*10,80);
    el(systems,"line",{x1,y1,x2,y2,stroke:i%3===0?"#e5e5d8":"#879b9e","stroke-width":i%3===0?1.6:.9});
  }
  arc(0,240,87,"#142533",13);arc(0,180,87,"#79d2d1",4);arc(180,240,87,"#ff8057",5);
  for(let v=0;v<=RULES.dialMax;v+=5){
    const big=v%40===0,mid=v%10===0;
    const [x1,y1]=point(v,big?66:mid?72:76),[x2,y2]=point(v,82);
    el(svg,"line",{x1,y1,x2,y2,stroke:v>=180?"#ffad82":"#dde5df","stroke-width":big?2.4:1.25});
    if(big){
      const [x,y]=point(v,54);
      el(svg,"text",{x,y:y+3,fill:"#eee9d7","text-anchor":"middle","font-family":"Consolas,monospace","font-size":10,"font-weight":"bold"},v);
    }
  }
  el(svg,"path",{id:"needle",d:"M97 109 L99.1 33 L101 26 L103 109Z",fill:"#ff6637",transform:"rotate(-132 100 99)"});
  el(svg,"circle",{cx:100,cy:99,r:6,fill:"#e9ddc8",stroke:"#393c41","stroke-width":2});
}
function cardArt(canvas,id,kind){
  const g=canvas.getContext("2d"),warm=kind==="weapon";
  const edge=warm?"#ff9d68":"#82e3d5",top=warm?"#ffcf97":"#c1f4de",side=warm?"#ae624a":"#489993",dark=warm?"#5b3a42":"#254e5c";
  const line=(points,color,width=2)=>{g.strokeStyle=color;g.lineWidth=width;g.beginPath();points.forEach(([x,y],i)=>i?g.lineTo(x,y):g.moveTo(x,y));g.stroke();};
  const poly=(points,color)=>{g.fillStyle=color;g.beginPath();points.forEach(([x,y],i)=>i?g.lineTo(x,y):g.moveTo(x,y));g.closePath();g.fill();};
  // Isometric component drawings share the same scale and light direction.
  const at=(x,y,z)=>[151+(x-z)*1.1,88+(x+z)*.48-y*1.12];
  function plate(x,y,z,w,h,d,p=[top,side,dark]){
    const face=(vertices,col)=>poly(vertices.map(v=>at(...v)),col);
    face([[x,y+h,z],[x+w,y+h,z],[x+w,y+h,z+d],[x,y+h,z+d]],p[0]);
    face([[x+w,y+h,z],[x+w,y,z],[x+w,y,z+d],[x+w,y+h,z+d]],p[1]);
    face([[x,y+h,z+d],[x+w,y+h,z+d],[x+w,y,z+d],[x,y,z+d]],p[2]);
  }
  g.strokeStyle=warm?"#e7ae7620":"#86e7d020";g.lineWidth=1;
  for(let i=-120;i<420;i+=19){line([[i,16],[i+115,142]],g.strokeStyle,1);line([[i,142],[i+115,16]],g.strokeStyle,1);}
  g.setLineDash([4,7]);g.beginPath();g.ellipse(153,87,100,39,0,0,TAU);g.stroke();g.setLineDash([]);
  const metal=["#60808b","#3e575e","#2b3e48"];
  if(id==="cannon"){
    plate(-26,0,-15,40,18,25,metal);plate(-21,17,-14,29,9,24);plate(3,12,-11,48,5,6);plate(3,12,0,48,5,6);plate(-16,-8,1,12,9,9,metal);
  }else if(id==="pulse"){
    plate(-24,0,-22,47,7,44,metal);
    for(let i=0;i<4;i++){const s=36-i*5;plate(-s/2,7+i*5,-s/2,s,3,s,i%2?[edge,side,dark]:metal);}
    plate(-4,26,-4,8,11,8);
  }else if(id==="arc"){
    plate(-23,0,-18,44,8,37,metal);
    for(const x of [-15,10]){plate(x,7,-4,7,21,8);for(let i=0;i<3;i++)plate(x-2,12+i*6,-6,11,3,12);}
    line([[133,66],[148,49],[155,61],[175,38]],top,3);
  }else if(id==="armor"){
    for(let i=0;i<3;i++)plate(-24+i*2,i*6,-18-i*2,45,5,35);
    for(const x of [-16,14])plate(x,18,-12,4,2,4,metal);
  }else if(id==="turbo"){
    plate(-27,4,-15,43,18,28,metal);plate(-11,19,-12,19,7,22);
    for(let i=0;i<4;i++)plate(-23+i*9,4,-17,3,18,32);
    plate(16,6,-9,15,11,15);
  }else if(id==="engine"){
    plate(-23,1,-17,44,15,32,metal);
    for(const x of [-23,7])for(const z of [-14,-3,8])plate(x,14,z,15,7,8);
    plate(-10,18,-13,19,5,26,metal);
    for(const z of [-8,5]){
      plate(-6,23,z,12,7,8);
      plate(-4,30,z+2,8,1,4,metal);
    }
  }else{
    plate(-23,0,-18,45,9,11,metal);
    for(const x of [-23,10]){plate(x,0,-10,12,9,31);plate(x,0,16,12,9,10,metal); }
    for(let i=0;i<3;i++)line([[121+i*12,102+i*2],[113+i*12,112+i*2]],edge,2);
  }
}
makeDial();
