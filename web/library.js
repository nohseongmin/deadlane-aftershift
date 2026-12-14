"use strict";
const library=$("library"),preview=$("preview"),soundList=$("soundList");
const PAGE_SIZE=80,libraryPaths=SOUND_PATHS.map(path=>path.toLowerCase());
let results=[],page=0,returnToDrive=false;
function selectPreview(){
  const index=Number(soundList.value),path=SOUND_PATHS[index];
  preview.pause();
  if(!path||soundList.selectedIndex<0){
    preview.removeAttribute("src");preview.load();$("soundName").textContent="";return;
  }
  $("soundName").textContent=path;
  preview.src=document.body.dataset.sounds+path.split("/").map(encodeURIComponent).join("/");
}
function renderSoundPage(){
  const from=page*PAGE_SIZE,to=Math.min(from+PAGE_SIZE,results.length),fragment=document.createDocumentFragment();
  for(const index of results.slice(from,to)){
    const filepath=SOUND_PATHS[index];fragment.append(new Option(filepath.substring(filepath.lastIndexOf("/")+1),String(index)));
  }
  soundList.replaceChildren(fragment);if(results.length)soundList.selectedIndex=0;
  $("soundCount").textContent=results.length?(from+1).toLocaleString()+"–"+to.toLocaleString()+" / "+results.length.toLocaleString():"검색 결과 없음";
  $("prevSounds").disabled=page===0;$("nextSounds").disabled=to>=results.length;selectPreview();
}
function filterSounds(){
  const words=$("soundSearch").value.toLowerCase().trim().split(/\s+/),pack=$("pack").value.toLowerCase();
  results=[];libraryPaths.forEach((path,i)=>{if(path.startsWith(pack)&&words.every(word=>path.includes(word)))results.push(i);});
  page=0;renderSoundPage();
}
$("showLibrary").onclick=()=>{
  returnToDrive=mode==="play";if(returnToDrive)pauseGame();
  filterSounds();library.showModal();$("soundSearch").focus();
};
$("closeLibrary").onclick=()=>library.close();
library.addEventListener("keydown",e=>{if(e.code==="Escape"){e.preventDefault();e.stopPropagation();library.close();}});
library.addEventListener("close",()=>{
  preview.pause();preview.removeAttribute("src");preview.load();
  if(returnToDrive&&mode==="pause")resume();returnToDrive=false;
});
$("prevSounds").onclick=()=>{if(page>0){page--;renderSoundPage();}};
$("nextSounds").onclick=()=>{if((page+1)*PAGE_SIZE<results.length){page++;renderSoundPage();}};
$("soundSearch").oninput=filterSounds;$("pack").onchange=filterSounds;
soundList.onchange=selectPreview;
soundList.ondblclick=()=>{if(soundList.selectedIndex>=0)preview.play().catch(e=>console.warn("Preview playback",e.name));};
preview.addEventListener("error",()=>{if(preview.hasAttribute("src"))$("soundName").textContent="음원을 열 수 없습니다. 전체판 폴더를 확인하세요. "+SOUND_PATHS[Number(soundList.value)];});
