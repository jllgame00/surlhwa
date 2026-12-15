"use strict";
const $ = selector => document.querySelector(selector);
const films = {
  new: {
    title:"우편 배달부의 첫 잔, 설야",
    tier:"일반 실행 · Windows 마우스 · 1280 × 720",
    text:"위스키, 버무스, 물을 지거로 계량한 뒤 얼음과 함께 젓고 거릅니다.",
    times:[["주문",9],["계량",13],["선반 전환",19],["젓기",30],["거르기",41],["서빙",47],["반응",49],["수선공",58]]
  },
  continue: {
    title:"열여덟 번째 밤, 드라이 마티니",
    tier:"일반 실행 · 이어 하기 · 큰 글씨 · 1920 × 1080",
    text:"43번째 방문입니다. 지거에서 넘친 진은 빼고, 진 60ml와 드라이 버무스 10ml를 섞어 냅니다.",
    times:[["주문",6],["도감",9],["넘침",15],["미세 계량",20],["젓기",25],["서빙",38],["반응",40],["다음 밤",49]]
  },
  before: {
    title:"수정 전의 조주대",
    tier:"이전 제작판 B02 · Windows 마우스 · 1280 × 720",
    text:"이전 제작판에서 왼쪽 목록으로 재료를 고르던 때의 기록입니다. 계량과 이송 장면이 담겨 있습니다.",
    times:[["이전 조작",0]]
  }
};
function pressed(selector,active) {
  document.querySelectorAll(selector).forEach(button=>button.setAttribute("aria-pressed", String(active===button)));
}
const player=$("#main-film");
function showFilm(button) {
  const key=button.dataset.film;
  const film=films[key];
  pressed("[data-film]",button);
  if(player.dataset.key && player.dataset.key!==key) {
    player.pause();
    player.poster="Service/"+key+".webp";
    player.src=key==="before" ? "../VisualRenewal/Motion/measure-720.mp4" : "Service/"+key+".mp4";
    player.load();
  }
  player.dataset.key=key;
  player.setAttribute("aria-label",film.title);
  $("#tier").textContent=film.tier;
  $("#service").textContent=film.title;
  $("#desc").textContent=film.text;
  $(".chapters").replaceChildren(...film.times.map(([label,seconds])=>{
    const jump=document.createElement("button");
    const time=document.createElement("b");
    time.textContent=Math.floor(seconds/60)+":"+String(Math.floor(seconds%60)).padStart(2,"0");
    jump.append(time,label);
    jump.onclick=()=>{player.currentTime=seconds; player.play().catch(()=>{});};
    return jump;
  }));
}
document.querySelectorAll("[data-film]").forEach(button=>button.onclick=()=>showFilm(button));
showFilm($("[data-film=new]"));
document.querySelectorAll("video").forEach(video=>video.onplay=()=>{
  document.querySelectorAll("video").forEach(other=>{ if(other!==video)other.pause(); });
});
function setupCompare(box) {
  const range=box.querySelector("input");
  range.oninput=()=>{
    box.style.setProperty("--amount",range.value+"%");
    range.setAttribute("aria-valuetext","이전 "+range.value+"%, 적용 "+(100-range.value)+"%");
  };
  range.oninput();
}
setupCompare($("#room"));
document.querySelectorAll("[data-room]").forEach(button=>button.onclick=()=>{
  const room=button.dataset.room;
  pressed("[data-room]",button);
  $("#then").src="Room/"+room+"-before.webp";
  $("#now").src="Room/"+room+"-after.webp";
  $("#room input").value="45";
  $("#room input").oninput();
});
document.querySelectorAll("[data-stock],[data-shelf]").forEach(button=>button.onclick=()=>{
  pressed(button.dataset.stock?"[data-stock]":"[data-shelf]",button);
  const stock=$('[data-stock][aria-pressed="true"]');
  const shelf=$('[data-shelf][aria-pressed="true"]');
  const link=$("#stock-view");
  link.href="Service/shelf-"+stock.dataset.stock+"-"+shelf.dataset.shelf+".png";
  link.firstElementChild.src=link.href;
  link.firstElementChild.alt=stock.textContent+", "+shelf.textContent+" 선반 전체 화면 열기";
});
const modal=$("dialog");
const content=modal.querySelector("#detail");
document.querySelectorAll("[data-large]").forEach(button=>button.onclick=()=>{
  const id=button.dataset.large;
  const detail=$("#"+id).cloneNode(true);
  detail.removeAttribute("id");
  detail.querySelectorAll("[id]").forEach(child=>child.removeAttribute("id"));
  if(id==="room") {
    setupCompare(detail);
    $("dialog h2").textContent=$('[data-room][aria-pressed="true"]').textContent+" · 선을 움직여 전후 비교";
  } else {
    $("dialog h2").textContent="동일 구도 · 오른쪽은 바텐더 80%, 손님 90%";
  }
  content.replaceChildren(detail);
  modal.showModal();
});
$("#close").onclick=()=>modal.close();
modal.onclick=e=>{if(e.target===modal)modal.close();};
modal.onclose=()=>content.replaceChildren();

const frame=$("#frame"),slow=$("#slow");
let timer;
function step() {
  const i=frame.valueAsNumber-1;
  $("#steps").style.transform="translate("+(-12.5*(i%8))+"%,"+(-12.5*Math.floor(i/8))+"%)";
  $(".motion output").textContent=frame.value+" / "+frame.max;
}
function pauseWalk() {
  clearInterval(timer);
  timer=undefined;
  slow.textContent="¼ 속도로 보기";
}
frame.oninput=()=>{pauseWalk();step();};
slow.onclick=()=>{
  if(timer){pauseWalk();return;}
  slow.textContent="멈추기";
  frame.value=1;step();
  timer=setInterval(()=>{
    frame.stepUp();step();
    if(frame.value===frame.max)pauseWalk();
  },1000/15);
};
document.querySelectorAll("[data-walk]").forEach(button=>button.onclick=()=>{
  pressed("[data-walk]",button);
  $("#steps").src="Room/walk-"+button.dataset.walk+".webp";
});
step();
