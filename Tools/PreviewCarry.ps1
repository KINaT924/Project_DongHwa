# Rebuild the local viewer from the same offsets the game uses.
$ErrorActionPreference='Stop'
$folder=Join-Path $PSScriptRoot '../Docs/Demo/Carry'
[void][IO.Directory]::CreateDirectory($folder)
$tables=[ordered]@{}
Get-ChildItem "$PSScriptRoot/../Assets/_Project/Art/Characters/Resources/Carry" -Filter 'Gait*.bytes' | Sort-Object Name | ForEach-Object {
    $tables[$_.BaseName.Substring(4)]=[Convert]::ToBase64String([IO.File]::ReadAllBytes($_.FullName))
}
if($tables.Count -ne 19){throw 'Bake the 19 carry pages first.'}
$page=@'
<!doctype html>
<html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>동화 · 제단의 세 검</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#15151e;color:#f5ebd8;font:15px/1.5 "Malgun Gothic",sans-serif}main{max-width:1660px;padding:28px 4%;margin:auto}
header{display:flex;gap:20px;flex-wrap:wrap;align-items:baseline;border-bottom:1px solid #876b45}h1{font:600 27px Georgia,serif;margin:0 0 15px}small{color:#dfbc81;letter-spacing:.1em}
section{display:flex;align-items:center;gap:14px;flex-wrap:wrap;margin:18px 0}
select,button{font:inherit;border:1px solid #736047;border-radius:4px;background:#262430;color:inherit;padding:6px 12px}
button{cursor:pointer}button:hover,button:focus,select:focus{background:#762f3d}input{accent-color:#d6a865}label{color:#c7c2c3}
#grid{overflow:auto;background:#34333e;border:1px solid #584c49;border-radius:5px}canvas{display:block;width:100%;min-width:960px;image-rendering:pixelated}
#frame{font:15px monospace;color:#fff1c1}p{font-size:14px;color:#b7b2bb}strong{color:#fcdfaa}#alert{color:#ff9888}
</style>
<main>
<header><h1>동화　·　제단의 세 검</h1><small>12월 27일 데모　/　8방향 원화 비교</small></header>
<section>
<label>복장　<select id="hood"><option>후드 착용</option><option>후드 내림</option></select></label>
<label>검　<select id="grade"><option>기본</option><option>첫 각성</option><option>공명</option></select></label>
<label>동작　<select id="motion"><option>대기</option><option>전진</option><option>후진</option><option>옆걸음</option><option>반대 옆걸음</option></select></label>
<label>관찰　<select id="focus"><option>전신</option><option>얼굴 확대</option><option>손과 무기</option><option>발과 옷자락</option></select></label>
<label><input type="checkbox" id="guides"> 기준선</label>
</section>
<div id="grid"><canvas width="1664" height="688" aria-label="기본형과 세 검을 동쪽부터 반시계 방향으로 나열한 그림"></canvas></div>
<section><button id="toggle">보행 재생</button><button id="prev">한 칸 전</button><button id="next">한 칸 뒤</button><input type="range" min="0" max="11" value="0" id="slider"><span id="frame"></span>
<label>재생 속도　<select id="speed"><option>8</option><option>12</option><option>24</option><option>36</option></select> 칸/초</label></section>
<p id="alert"></p>
<p><strong>검수 방법</strong>　세로로 같은 방향의 얼굴과 손을, 가로로 몸통과 검의 방향을 비교합니다. 기준선은 턱과 발밑의 높이를 나타냅니다. 보행은 열두 칸으로 반복되며 게임에서는 이동 거리에 맞춰 재생됩니다.</p>
<p>저장소의 그림을 직접 읽습니다. 제단과 숲에서는 배경 조명과 카메라 배율에 따라 인상이 달라질 수 있습니다.</p>
</main>
<script>
const tables=__CELLS__;
const el=id=>document.getElementById(id),ctx=document.querySelector('canvas').getContext('2d');
ctx.imageSmoothingEnabled=false;
const atlas={},cols=['동','북동','북','북서','서','남서','남','남동'],rows=['기본형','대검','한손검','쌍검'];
let step=0,timer=null;
function page(n){
 const id=String(n).padStart(2,'0');
 if(!atlas[id]){
  let img=new Image();
  atlas[id]={img,data:Uint8Array.from(atob(tables[id]),c=>c.charCodeAt(0))};
  img.onload=draw;img.onerror=()=>el('alert').textContent='그림을 불러올 수 없습니다. 프로젝트의 원래 경로에서 열어 주세요.';
  img.src='../../../Assets/_Project/Art/Characters/Resources/Carry/Gait'+id+'.png';
 }
 return atlas[id];
}
function draw(){
 const m=el('motion').selectedIndex,z=el('focus').selectedIndex;
 el('frame').textContent=m?String(step+1).padStart(2,'0')+' / 12':'대기';
 el('slider').value=step;
 ctx.fillStyle='#22222e';ctx.fillRect(0,0,1664,688);
 ctx.textAlign='center';ctx.font='bold 18px sans-serif';
 for(let i=0;i<4;i++){
  const {img,data:d}=page(i?(i+3*el('hood').selectedIndex)*10+el('grade').selectedIndex:0);
  ctx.fillStyle='#efd5a6';ctx.fillText(rows[i],60,135+i*160);
  for(let j=0;j<8;j++){
   const x=128+j*192,y=48+i*160;
   if(!i){ctx.fillStyle='#e1c490';ctx.fillText(cols[j],x+96,31)}
   ctx.save();ctx.beginPath();ctx.rect(x,y,191,159);ctx.clip();
   ctx.fillStyle=(i+j)%2?'#514f57':'#495461';ctx.fillRect(x,y,192,160);
   const side=m>=3,rev=m===2 || (side && ((m===4)!==(j>=3 && j<=5)));
   const frame=m?8+24*j+(side?12:0)+(rev?11-step:step):j,k=frame*8;
   const w=d[k+4],h=d[k+5],scale=[1,3,2,2][z],base=y+[141,288+80,80+92,80+46][z];
   if(img.naturalWidth)ctx.drawImage(img,d[k]+256*d[k+1],d[k+2]+256*d[k+3],w,h,
    x+96-d[k+6]*scale,base-(h-d[k+7])*scale,w*scale,h*scale);
   if(el('guides').checked){
    ctx.fillStyle='#ffdf9e9a';for(let h of [0,82])ctx.fillRect(x,base-h*scale,192,1);
    ctx.fillStyle='#f9e4ba45';ctx.fillRect(x+96,y,1,160);
   }
   ctx.restore();
  }
 }
}
function pause(){clearInterval(timer);timer=null;el('toggle').textContent='보행 재생'}
function walk(){if(!el('motion').selectedIndex)el('motion').selectedIndex=1}
function move(n){walk();step=(step+n+12)%12;draw()}
function play(){walk();el('toggle').textContent='일시 정지';draw();timer=setInterval(()=>move(1),1000/Number(el('speed').value))}
el('toggle').onclick=()=>timer?pause():play();
el('prev').onclick=()=>{pause();move(-1)};el('next').onclick=()=>{pause();move(1)};
el('slider').oninput=e=>{pause();walk();step=Number(e.target.value);draw()};
el('speed').onchange=()=>{if(timer){pause();play()}};
el('motion').onchange=()=>{if(!el('motion').selectedIndex)pause();step=0;draw()};
for(const id of ['hood','grade','focus','guides'])el(id).onchange=draw;
draw();
</script></html>
'@
$page.Replace('__CELLS__',($tables|ConvertTo-Json -Compress)) | Set-Content -LiteralPath (Join-Path $folder 'Index.html') -Encoding UTF8
