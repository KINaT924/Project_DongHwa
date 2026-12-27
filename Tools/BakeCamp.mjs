// node Tools/BakeCamp.mjs (Node 22+). Original 32 px/unit artwork for the hunter camp.
// Draw in screen pixels. Each prop's contact point is (96,160) in a 192px tile.
import { writeFileSync } from 'node:fs';
import { deflateSync, crc32 } from 'node:zlib';
import { fileURLToPath, pathToFileURL } from 'node:url';
const bakingCamp=!!process.argv[1] && pathToFileURL(process.argv[1]).href===import.meta.url;
const output=category=>fileURLToPath(new URL('../Assets/_Project/Art/'+category+'/Resources/', import.meta.url));
const {floor,ceil,round,abs,min,max,exp,sqrt,sin,cos,PI,pow,hypot} = Math;
let seed=451825;
const rand=()=>((seed=Math.imul(1664525,seed)+1013904223|0)>>>0)/4294967296;
const r=(a,b)=>a+rand()*(b-a), i=(a,b)=>floor(r(a,b+1)), pick=a=>a[i(0,a.length-1)], sat=x=>max(0,min(x,1));
const mix=(a,b,t)=>{t=sat(t);return [round(a[0]+(b[0]-a[0])*t),round(a[1]+(b[1]-a[1])*t),round(a[2]+(b[2]-a[2])*t)]};
const pal=s=>s.split(' ').map(v=>v.match(/../g).map(h=>parseInt(h,16)));
const bark=pal('0e0b1b 171126 261a32 38253d 4e354b 72475b 9a6572 ca9182');
const wood=pal('130d1b 261626 422434 63363c 844a42 a96650 d68e61 f6be7d');
const tin=pal('0d0c17 201729 342841 51445b 766a80 a698a3 d2c2bb f8e5c4');
const oak=pal('0f0c1c 181326 251935 372343 503156 754367 9e607b d98684');
const fir=pal('0c101e 151629 1c2137 25324a 34445a 475f71 618589 94b599');
const red=pal('170d1d 2a1121 471327 64182d 8c2637 b43c46 d55b4e f5ac65');
const soil=pal('171425 241e35 33283a 413246 503e4d 614b56 755962 89675f');
const fire=pal('291224 5b1826 9e202a e33722 ff6b18 ffab21 ffde72 fffdce');
const gold=pal('180f20 2f1722 5e2b2c 864330 bb733d dfa657 ffdf8e fff5cc');
const ink=bark[0];
let W,H,P,X,Y;
function surface(w,h){W=w;H=h;P=Buffer.alloc(w*h*4);X=Y=0}
function save(name,category='Environment'){
  function uint(n){let b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
  function chunk(tag,d){let body=Buffer.concat([Buffer.from(tag),d]);return Buffer.concat([uint(d.length),body,uint(crc32(body))])}
  const raw=Buffer.alloc(H*(W*4+1));
  for(let y=0;y<H;y++)P.copy(raw,y*(W*4+1)+1,y*W*4,(y+1)*W*4);
  writeFileSync(output(category)+name+'.png',Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
    chunk('IHDR',Buffer.concat([uint(W),uint(H),Buffer.from([8,6,0,0,0])])),
    chunk('IDAT',deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]));
}
function dot(x,y,c,a=1){
  x=round(x)+X;y=round(y)+Y;
  if(x<0||y<0||x>=W||y>=H||a<=0)return;
  let b=4*(x+y*W),k=P[b+3]/255*(1-a),aa=a+k;
  if(k){for(let j=0;j<3;j++)P[b+j]=round((P[b+j]*k+c[j]*a)/aa)}
  else {P[b]=c[0];P[b+1]=c[1];P[b+2]=c[2]}
  P[b+3]=round(255*aa);
}
function oval(x,y,w,h,c,a){
  for(let v=ceil(y-h);v<=y+h;v++){
    let f=sqrt(max(0,1-((v-y)/h)**2))*w;
    for(let u=ceil(x-f);u<=x+f;u++)dot(u,v,c,a);
  }
}
function line(x,y,u,v,c,width=1,a){
  const n=ceil(max(abs(x-u),abs(y-v),1));
  for(let j=0;j<=n;j++){
    let dx=round(x+(u-x)*j/n),dy=round(y+(v-y)*j/n);
    if(width===1)dot(dx,dy,c,a);else oval(dx,dy,width/2,width/2,c,a);
  }
}
function path(c,p,w=1,a){
  for(let j=2;j<p.length;j+=2)line(...p.slice(j-2,j+2),c,w,a);
}
function poly(c,p,a){
  let lo=1e6,hi=-1e6;
  for(let j=1;j<p.length;j+=2){lo=min(lo,p[j]);hi=max(hi,p[j])}
  for(let y=ceil(lo);y<=hi;y++){
    let xs=[];
    for(let j=0,k=p.length-2;j<p.length;k=j,j+=2){
      if((p[j+1]<=y)!=(p[k+1]<=y))xs.push(p[j]+(y-p[j+1])*(p[k]-p[j])/(p[k+1]-p[j+1]));
    }
    xs.sort((a,b)=>a-b);
    for(let l=0;l<xs.length;l+=2)for(let x=ceil(xs[l]);x<xs[l+1];x++)dot(x,y,c,a);
  }
  if(a===undefined)path(c,[...p,p[0],p[1]]);
}
function shade(x,y,w,h,k=.65){
  for(let v=-h;v<=h;v++)for(let u=-w;u<=w;u++)dot(x+u,y+v,ink,k*sat(1-(u/w)**2-(v/h)**2));
}
function cuts(x,y,w,h,p){
  const a=()=>r(.65,1);
  let u=x-w*a(),v=x+w*a(),f=y-h,g=y+h,l=x-w*.54,m=x+w*.48,d=y-r(.05,.45)*h;
  poly(ink,[u-1,d,l,f-1,m,f+1,v+1,d+2,v-2,g,l,g+1,u,g-h*.3]);
  poly(p[2],[u,d,l,f,m,f+2,v,d+2,v-2,g-1,l,g,u,g-h*.35]);
  poly(p[3],[u,d,l,f,m,f+1,x,d,x-w*.1,g-2,l,g-1,u,g-h*.4]);
  poly(p[4],[u,d,l,f,m,f+1,x+w*.14,d+1,x-w*.48,d+1]);
  path(p[5],[u,d,l,f,x-1,f+1]);
  path(p[1],[x-2,d+2,x+1,d+3,x,d+h*.61]);
  line(m,d+3,v-1,d+2,p[3]);
  for(let j=0;j<w*.5;j++)dot(i(l,m),r(f,d+2),pick([p[3],p[5]]));
}
function leaf(x,y,s,c,lit){
  let u=x+s,v=y-abs(s)*r(.1,1.1);
  line(x,y,u,v,c,abs(s)>3?2:1);
  line((x+u)/2,(y+v)/2,u,v,lit);
}
function bush(x,y,w,h,p,t=0){
  oval(x,y,w,h,p[0]);
  for(let j=0;j<w*.65;j++){
    let dx=r(-.94,.94),dy=r(-.8,.65),u=x+dx*w,v=y+h*dy*sqrt(1-dx*dx);
    oval(u,v,r(2,6),r(2,5),p[1]);
  }
  for(let j=0;j<w*h*.37;j++){
    let dx=r(-1,1),dy=r(-1,.94),u=x+dx*w,v=y+h*dy*sqrt(1-dx*dx);
    let level=max(0,min(5,round(1.6-dy*1.3-dx*.72+r(-1,1)+t)));
    leaf(u,v,pick([-1,1])*r(1,4),p[level],p[level+i(0,1)]);
  }
}
function grass(x,y,p){
  for(let j=0;j<6;j++){
    let u=x+r(-4,4),v=y+r(-1,1);
    line(u,v,u+r(-3,3),v-r(1,6),p[i(1,4)]);
  }
}
function mushrooms(x,y){
  for(let j=0;j<4;j++){
    let u=x+i(-7,7),v=y+i(-2,2),k=i(2,4);
    line(u,v,u-1,v-2*k,ink,3);line(u,v,u-1,v-2*k,tin[5]);
    oval(u-1,v-2*k,k+1,k*.78,ink);oval(u-1,v-2*k-1,k,k*.68,red[4]);
    dot(u-2,v-2*k-2,gold[6]);dot(u,v-2*k-1,red[6]);
  }
}
// Twisted tapered boughs. Bark grain follows the bent axis of each limb.
function limb(nodes,p){
  let tracks=[];
  for(let j=1;j<nodes.length;j++){
    let [x,y,w]=nodes[j-1],[u,v,h]=nodes[j],n=ceil(hypot(x-u,y-v));
    for(let k=0;k<n;k++){
      let f=k/n;tracks.push([x+(u-x)*f,y+(v-y)*f,w+(h-w)*f]);
    }
  }
  const m=r(0,4);
  for(let [x,y,w] of tracks)oval(x,y,w+1,w+1,p[0]);
  for(let [x,y,w] of tracks)oval(x,y,w,w,p[2]);
  for(let z=0;z<tracks.length;z++){
    let [x,y,w]=tracks[z],prev=tracks[max(0,z-3)],next=tracks[min(tracks.length-1,z+3)];
    let dx=prev[1]-next[1],dy=next[0]-prev[0],n=hypot(dx,dy)||1;dx/=n;dy/=n;
    for(let s=-w;s<=w;s++){
      let f=s/w,b=sin(9*f+sin(z/7+m)*.75)+.7*sin(21*f+z/10+m)+.6*sin(36*f-z/9);
      let level=round(2.7-f*(dx+dy*.44)*1.72+b*.76+r(-.18,.18));
      dot(x+s*dx,y+s*dy,p[min(6,max(1,level))]);
    }
  }
}
function tree(x,y,size=1,kind=0){
  function bough(nodes){limb(nodes.map(([u,v,w])=>[x+u*size,y+v*size,max(.5,w*size)]),bark)}
  const k=i(-8,8);
  for(let j=0;j<11;j++){
    let side=pick([-1,1]),u=r(24,49)*side,v=r(-12,15);
    bough([[0,-15,7],[u*.38,v-8,5],[u*.6,v+2,3],[u,v,1],[u+side*6,v-2,.5]]);
  }
  bough([[0,-5,16],[k,-35,12],[2,-61,11],[-11,-87,8],[-6,-125,5],[-12,-152,2]]);
  for(let j=0;j<6;j++){
    let s=j%2===0?-1:1,dy=-43-floor(j/2)*24,dx=(j<2?k:-6),u=s*r(37,58);
    let v=dy-r(16,31);
    bough([[dx,dy,7],[dx+15*s,dy-16,5],[u,v,3],[u+s*11,v-18,2],[u+s*23,v-23,.5]]);
    bough([[u,v,3],[u+2*s,v-15,2],[u-5*s,v-25,1],[u-s,v-34,.5]]);
    for(let m=0;m<5;m++){
      let a=x+(u+s*r(-7,1))*size,b=y+v*size,l=i(6,28)*size;
      line(a,b,a+1,b+l,fir[1]);line(a-1,b,a,b+l*.65,fir[i(2,4)]);
      for(let n=0;n<6;n++)leaf(a,b+r(0,l),pick([-2,2]),fir[1],fir[2]);
    }
    if(j>=2 || !kind)bush(x+(u+4*s)*size,y+(v-19)*size,r(17,28)*size,r(9,18)*size,j===4?fir:oak);
  }
  for(let j=0;j<7;j++)bush(x+r(-33,33)*size,y+r(-134,-110)*size,r(17,34)*size,r(10,18)*size,oak);
  oval(x+k*size,y-38*size,5*size,10*size,bark[4]);oval(x+k*size+1,y-39*size,5*size,9*size,ink);
  for(let j=0;j<12;j++)grass(x+r(-30,30)*size,y+r(-3,8)*size,fir);
  bush(x-22*size,y-7*size,16*size,7*size,fir);
  if(size>.8)mushrooms(x+10,y+8);
}

// Moonlit wheel ruts and violet bracken. The central layer is deliberately sparse.
function noise(x,y){
  function hash(a,b){let z=Math.imul(a,1013904223)^Math.imul(b,1664525);z=Math.imul(z^z>>>13,674286181);return ((z^z>>>15)>>>0)/4294967296}
  const a=floor(x),b=floor(y),u=x-a,v=y-b;
  return ((1-u)*hash(a,b)+u*hash(a+1,b))*(1-v)+((1-u)*hash(a,b+1)+u*hash(a+1,b+1))*v;
}
function moon(x,y){
  let g=x-y*.46+15*sin(y/28);
  return sat(.34*exp(-(((g+172)/40)**2))+.23*exp(-(((g-246)/56)**2))+.10*exp(-(((g-13)/103)**2)));
}
function rough(x,y){return max((abs(x)-401)/65,(abs(y)-200)/53)}
function track(x){return -15+x*.31+31*sin(x/84)}
function wear(x,y){
  return min(abs(y-track(x))/44,abs(x+136+y*.4-48*cos(y/52))/63,abs(y+91+x*.025+35*sin(x/132))/37);
}
function blood(x,y,k=1){
  for(let j=0;j<90;j++){
    let t=r(0,1),u=x+r(-1,1)*34*t*k,v=y+r(-1,1)*16*t*k,w=r(2,6)*(1-t)*k;
    oval(u,v,w*1.5,w*.81,pick([red[1],red[2],red[3]]),r(.18,.6));
    if(rand()<.12)line(u,v,u-k*r(4,14),v+k*r(-6,3),red[3],1,.5);
  }
}
function thorn(x,y,u,v,w,p){
  let step=ceil(hypot(x-u,y-v)/4),bend=r(0,4),ax=x,ay=y;
  for(let j=1;j<=step;j++){
    let t=j/step,a=x+(u-x)*t+sin(t*5+bend)*4,b=y+(v-y)*t+cos(t*6+bend)*6;
    line(ax,ay,a,b,p[0],w+2);line(ax,ay,a,b,p[2],w);
    line(ax-1,ay-1,a-1,b-1,p[i(3,5)]);
    if(j%2===0){
      let c=a+(b-ay)*r(1.5,3),d=b-(a-ax)*r(1.5,3);
      poly(p[0],[ax,ay,a,b,c,d]);line(ax,ay,c,d,p[3]);
    }
    ax=a;ay=b;
  }
}
function pools(){
  // Broken reflections in water collected in the wheel tracks.
  for(let [x,y,w,h] of [[-304,-91,35,9],[-92,39,22,6],[236,90,42,13],[9,-157,28,7],[-223,185,40,7],[364,-118,20,5]]){
    for(let u=-w;u<=w;u++)for(let v=-h;v<=h;v++){
      let edge=1-(u/w)**2-(v/h)**2+.51*(noise((u+x)*.11,(v+y)*.39)-.53);
      if(edge<0)continue;
      let c=edge<.12 ? (v>0?soil[5]:fir[0]) : fir[i(1,2)];
      dot(x+u,y+v,c,.62);
      if(edge>.2){
        let gleam=noise((.73*u+x)/5,(v+y)*.84)+.2*cos(u*.26);
        if(gleam>.6)dot(x+u,y+v,fir[gleam>.95?6:5],r(.22,.5));
      }
    }
  }
}
function verge(){
  for(let side of [-1,1]){
    for(let x=-527;x<550;x+=i(25,94)){
      let y=side*(249+r(-12,12));
      let p=pick([oak,fir,bark]);
      for(let n=0;n<3;n++)bush(x+r(-22,22),y+r(-6,6),r(11,24),r(5,11),p,r(.3,.8));
      let direction=pick([-1,1]);
      limb([[x,y+side*16,5],[x+23*direction,y,3],[x+42*direction,side*232,2],[x+64*direction,side*223,.6]],bark);
      if(rand()<.34)mushrooms(x-10,y+13);
      for(let k=0;k<12;k++)grass(x+r(-25,33),y+r(-13,12),p);
    }
    for(let y=-305;y<345;y+=i(45,107)){
      let x=side*(451+r(-5,10));
      bush(x,y,16,19,oak,.42);
      limb([[x+side*10,y-30,5],[x,y-3,4],[x-side*22,y+5,3],[x-side*25,y+16,1],[x-side*34,y+22,.5]],bark);
      bush(x-9,y+15,16,8,oak,.42);
      if(rand()<.35)mushrooms(x-10,y+24);
    }
  }
  // Half-buried trap stakes and torn trail markers past the wall of briars.
  for(let [x,y] of [[-68,-259],[322,-273],[-308,284],[195,285],[-490,-58],[477,169]]){
    plank(x,y,x+3,y-58,6,bark);
    plank(x-15,y-41,x+18,y-37,5,wood,-1);
    let p=[x-11,y-39,x-9,y-23,x-11,y-17,x-8,y-15,x-5,y-25,x-5,y-20,x-2,y-21,x-3,y-39];
    poly(red[2],p);path(red[3],p);
    for(let j=0;j<3;j++)plank(x-3,y-34+j*2,x+5,y-36+j*2,2,gold,-1);
    bush(x,y,20,9,fir);
  }
  // Ambush debris. Leave the arena itself readable.
  for(let [x,y] of [[-218,-30],[-122,-9],[140,67],[-6,143]]){
    for(let j=0;j<8;j++){
      let u=x+r(-19,19),v=y+r(-10,10);
      line(u,v,u+9,v-2,ink,3,.65);line(u,v,u+8,v-2,bark[4],1,.86);
      dot(u,v-1,wood[4],.7);
    }
  }
}
function ground(){
  surface(1088,704);X=544;Y=352;
  for(let y=-352;y<352;y++)for(let x=-544;x<544;x++){
    let n=noise(x/21,y/14),b=noise(x/65,y/47),q=noise(x/5,y/3);
    let f=(n-.5)*.8+(b-.5)*.8+(q-.5)*.5+rand()*.08;
    let g=sat((wear(x,y)+f*1.6-.08)*.94);
    let grass=mix([34,28,50],[55,63,73],b*1.1);
    let c=mix([78,54,57],grass,g);
    let trail=abs(abs(y-track(x))-17);
    let brightness=floor((f+.02*rand())*6)*3+moon(x,y)*21-sat(rough(x,y)+f)*14;
    if(trail<2.2 && q>.18 && x<-15)brightness-=10;
    if(trail>3 && trail<5 && q>.41 && x<-15)brightness+=5;
    c=c.map((z,j)=>max(4,round(z+brightness+j*moon(x,y)*13)));
    dot(x,y,c);
  }
  for(let n=0;n<4300;n++){
    let x=i(-460,460),y=i(-246,246),s=r(2,13),k=r(.05,.2),p=pick([soil,fir,oak]);
    let c=p[i(0,5)];
    for(let j=0;j<6;j++)oval(x+r(-s,s),y+r(-s*.5,s*.5),r(1,s*.5),r(1,2),c,k);
  }
  for(let n=0;n<2050;n++){
    let x=i(-457,457),y=i(-250,250),s=r(1,4.5);
    let k=r(.15,.5),p=pick([soil,tin,bark]);
    oval(x,y,s,s*.56,p[0],k);oval(x,y-1,s*.8,s*.45,p[i(2,4)],k);
    line(x-s*.72,y-2,x,y-2,p[5],1,k);
  }
  for(let n=0;n<370;n++){
    let x=i(-457,457),y=i(-250,250);
    if(wear(x,y)<1 && rand()<.9)continue;
    let p=pick([oak,oak,fir,fir,fir,bark]);
    for(let j=0;j<25;j++){
      let u=x+r(-24,24),v=y+r(-12,12),d=pick([-1,1])*r(1,4);
      oval(u,v,3,1,p[0],.35);
      leaf(u,v,d,p[2],p[i(2,4)]);
    }
  }
  for(let n=0;n<118;n++){
    let x=i(-454,454),y=i(-253,253);
    for(let j=0;j<12;j++){
      let u=x+r(-22,22),v=y+r(-11,11);
      let p=pick([red,oak,wood,bark]);
      oval(u,v,3,1,p[1],.55);
      leaf(u,v,pick([-3,3]),p[2],p[p===red?3:i(3,5)]);
    }
  }
  for(let n=0;n<200;n++){
    let x=i(-435,435),y=i(-235,235);
    if(wear(x,y)<.8)continue;
    for(let j=0;j<4;j++)grass(x+r(-14,14),y+i(-4,4),pick([fir,oak]));
  }
  let previous=seed;pools();seed=previous;
  blood(-224,-9,1.05);blood(249,22,.87);blood(77,-134,1.3);blood(-18,135,.85);
  for(let n=0;n<45;n++){
    let t=rand();oval(77+t*185,-134+156*t+r(-6,6),r(.5,3),r(.5,2),red[i(1,3)],r(.3,.65));
  }
  // Interlocking trunks at three depths. Lower border uses only shrubs and briars.
  for(let k=0;k<3;k++){
    for(let x=-544;x<605;x+=i(30,65))
      tree(x,-336+36*k+r(-12,10),r(.68,1),i(0,1));
    for(let s of [-1,1])for(let y=-268;y<355;y+=i(65,85))
      tree(s*(555-k*29+r(-11,11)),y,r(.72,.89),i(0,1));
    for(let x=-544;x<544;x+=i(10,29))bush(x,304+k*30+r(-12,12),r(22,48),r(12,30),oak);
    if(k===2)break;
    for(let y=-352;y<352;y++)for(let x=-544;x<544;x++){
      let a=sat(max((abs(x)-436)/39,(abs(y)-217)/45));
      if(a>0)dot(x,y,k===0?[9,11,28]:[27,24,49],a*(k===0?.72:.53));
    }
  }
  for(let k=0;k<4;k++){
    let s=k%2===0?-1:1,L=k<2?570:373;
    for(let u=-L;u<L;u+=i(10,28)){
      let x=k<2?u:s*r(471,492),y=k<2?s*r(258,279):u;
      let p=pick([oak,oak,fir]);
      if(rand()<.3)cuts(x,y,20,13,tin);
      bush(x,y,r(18,39),r(10,20),p);
      if(rand()<.4)bush(x+6,y+5,11,7,oak,.65);
      if(rand()<.14)mushrooms(x,y+12);
    }
    for(let u=-L;u<L;u+=i(29,61)){
      let x=k<2?u:s*r(457,484),y=k<2?s*r(249,271):u;
      let dx=k<2?r(48,108):r(-17,17),dy=k<2?r(-12,12):r(48,108);
      thorn(x,y,x+dx,y+dy,i(2,5),pick([bark,bark,oak]));
    }
  }
  for(let x=-542;x<553;x+=i(10,28))bush(x,r(288,324),r(20,36),r(15,37),pick([oak,fir]));
  verge();
  for(let y=-352;y<352;y++)for(let x=-544;x<544;x++){
    let fog=sat(max((abs(x)-460)/73,(abs(y)-244)/78));
    if(fog>0)dot(x,y,[9,8,24],fog*.49);
    let moonshine=sat(.47-y/495)*moon(x,y)*.39;
    if(moonshine>0)dot(x,y,[133,173,220],moonshine);
    let beam=x-y*.12,twilight=sat(-(y+135)/160);
    let haze=.2*exp(-(((beam-42)/160)**2))+.25*exp(-(((beam+240)/180)**2));
    if(twilight>0)dot(x,y,[108,119,187],haze*twilight);
  }
  save('CampGround');
}
if(bakingCamp)ground();

function plank(x,y,u,v,w,p=wood,b=0){
  let d=hypot(u-x,v-y),nx=(v-y)/d,ny=(x-u)/d;
  if(ny>0 || (ny===0&&nx>0)){nx=-nx;ny=-ny}
  for(let a=-w*.5;a<=w*.5;a+=.5){
    let n=a>=w*.5-1?5:a<=-w*.5+1?1:3;
    if(a===-w*.5||a===w*.5)n=0;
    else n=min(6,max(1,n+b));
    line(x+nx*a,y+ny*a,u+nx*a,v+ny*a,p[n]);
  }
  for(let k=0;k<d*w*.05;k++){
    let offset=r(-.3,.3)*w,step=r(.04,.83),len=r(.03,.17);
    let a=x+step*(u-x)+offset*nx,f=y+step*(v-y)+offset*ny;
    line(a,f,a+(u-x)*len,f+(v-y)*len,p[i(1,5)],1,.7);
  }
}
function stud(x,y,p=tin){
  oval(x,y,1.75,1.75,ink);dot(x,y,p[4]);dot(x-1,y-1,p[6]);
}
function ring(x,y,w,p){
  oval(x,y,w+1,w+1,ink);oval(x,y,w,w,p[3]);
  oval(x,y-1,w-.5,w-1,p[5]);oval(x,y,w-1.5,w-1.5,p[2]);
}
function fletch(x,y,u,v){
  let d=hypot(u-x,v-y),nx=(u-x)/d,ny=(v-y)/d;
  line(x,y,u,v,ink,2);line(x,y-1,u,v-1,gold[5]);
  for(let j=0;j<4;j++)for(let s of [-1,1])
    line(x+j*nx,y+j*ny,x+(j-2)*nx+s*ny*2,y+(j-2)*ny-s*nx*2,red[5-j%2]);
}
function rack(x,y){
  // Longbow, a bone-handled skinner and a split leather quiver.
  plank(x-12,y,x-4,y-41,4);plank(x+15,y-1,x+6,y-42,4);plank(x-15,y-35,x+14,y-36,5);
  for(let u of [-6,8])stud(x+u,y-35);
  for(let j=0;j<5;j++)fletch(x+i(-19,-9),y-i(35,47),x-6,y-6);
  plank(x-7,y,x-13,y-26,10,red);plank(x-18,y-23,x-8,y-25,3,gold);
  stud(x-11,y-17,gold);
  let bow=[x+4,y-44,x+7,y-42,x+13,y-30,x+13,y-14,x+9,y-3,x+6,y-1];
  line(x+4,y-43,x+6,y-1,tin[4]);path(ink,bow,4);path(wood[4],bow,2);path(gold[5],bow);
  plank(x+13,y-17,x+13,y-25,4,red);
  plank(x,y-13,x-2,y-28,5,tin);
  path(tin[6],[x-3,y-26,x-1,y-12,x-2,y-10]);
  plank(x-6,y-28,x+3,y-29,3,gold);
}
function skull(x,y){
  for(let s of [-1,1]){
    for(let branch of [[3,-3,10,-9,12,-17,17,-21],[8,-7,15,-9,21,-14],[11,-12,9,-14,9,-21],[14,-9,16,-14,16,-17],[5,-4,11,-3,17,-5]]){
      let nodes=branch.map((q,k)=>k%2?y+q:x+s*q);
      path(ink,nodes,3);path(wood[5],nodes,2);path(tin[6],nodes);
    }
  }
  poly(ink,[x-8,y-4,x-5,y-8,x+6,y-8,x+8,y-3,x+3,y+10,x-3,y+10]);
  poly(tin[4],[x-7,y-3,x-5,y-7,x+5,y-7,x+7,y-3,x+2,y+9,x-2,y+9]);
  poly(tin[6],[x-6,y-4,x-4,y-7,x+2,y-7,x+4,y-2,x,y+7]);
  for(let s of [-1,1]){
    oval(x+4*s,y,2,2,ink);dot(x+4*s,y+2,wood[2]);
    line(x+1*s,y+6,x+1*s,y+8,ink);
  }
  path(tin[3],[x,y-7,x-1,y-4,x+1,y-4,x,y]);
}
function rope(x,y,u,v){
  let p=[x,y,(x+u)/2,(y+v)/2+3,u,v];
  path(ink,p,2);path(wood[6],p);plank(u,v+3,u+(x<u?1:-1),v-6,4);
}
function tent(alt){
  const canvas=alt?pal('151123 241c2c 3c3345 554354 735966 917071 bf9581 e7bb91'):
    pal('1f1022 39172c 552237 742f41 963b46 b8534d d87457 f5ae6e');
  shade(4,2,87,26,.7);shade(5,10,72,20,.88);
  blood(27,19,.65);
  plank(-21,-96,-28,17,5);plank(29,-108,28,-27,5);
  rope(-26,-85,-82,14);rope(32,-98,82,-11);
  // Oblique ridge recedes to the right. Seams kink under the weight of soaked wool.
  poly(ink,[-68,22,-43,-24,-22,-89,31,-104,44,-51,74,-1,33,17,-19,25]);
  poly(canvas[1],[-66,21,-42,-23,-21,-86,31,-101,42,-51,72,-1,20,17,-19,22]);
  poly(canvas[0],[-57,20,-26,-73,9,13,-12,20]);
  poly(wood[1],[-52,19,-36,7,-12,6,-1,13,-29,19]);
  for(let j=0;j<35;j++)line(i(-51,-24),i(13,18),i(-27,-11),i(10,17),wood[i(1,2)],1,.65);
  for(let j=0;j<52;j++){
    let t=j/51,x=-22+t*53,y=-87-14*t+4*sin(t*PI);
    let hem=20-23*t+3*sin(t*PI*4)-r(0,3);
    if(j%11===4||j===41||j===42)hem-=i(5,14);
    let mid=x+13-3*sin(t*25),d=y+47+r(-1,1);
    let p=[x,y,x+4,y+25,mid,d,x+27,hem-24,22+48*t,hem];
    let q=round(3.4+sin(t*22)*.9+.55*sin(t*49)+.25*sin(t*112));
    path(canvas[q],p,3);
    line(x+4,y+25,x,y,canvas[min(6,q+1)],2);
    path(canvas[max(q-1,1)],p.slice(4),1,.8);
    if(j%17===0)path(canvas[1],p,2);
    if(j%17===1||j===2)path(canvas[5],p);
  }
  for(let j=0;j<170;j++)dot(r(23,57),r(-34,-3),canvas[i(1,4)],r(.2,.86));
  for(let [x,y] of [[25,-53],[40,-24]]){
    poly(canvas[1],[x,y,x+7,y-1,x+11,y+7,x+2,y+9]);
    poly(canvas[3],[x+1,y+1,x+7,y,x+10,y+6,x+3,y+8]);
    for(let j=0;j<4;j++)line(x+1+j,y+2*j,x+3+j,y+2*j-1,canvas[6]);
  }
  path(ink,[-27,-88,-2,-92,30,-103,40,-101],4);
  path(canvas[5],[-27,-88,-2,-92,30,-103,40,-101],2);
  path(canvas[7],[-25,-89,-2,-93,30,-104]);
  poly(canvas[3],[-68,20,-46,-29,-23,-88,-27,-51,-45,-11,-53,20]);
  poly(canvas[5],[-65,18,-44,-30,-24,-83,-30,-43,-51,-11,-61,14]);
  poly(canvas[2],[-50,17,-43,-17,-27,-47,-35,-14,-48,6]);
  path(canvas[6],[-69,19,-46,-30,-24,-87]);
  poly(canvas[4],[-23,-86,-12,-47,20,19,8,19,-11,-15,-24,-60]);
  poly(canvas[6],[-23,-86,-5,-38,22,17,18,14,-12,-44]);
  poly(canvas[3],[-22,-56,-8,-22,8,21,1,16,-8,4,-14,-34]);
  for(let s of [-1,1]){
    path(ink,[-23,-78,-23+s*13,-35,-23+s*26,17],3);
    path(gold[4],[-23,-78,-23+s*13,-35,-23+s*26,17]);
    for(let j=0;j<10;j++)dot(-23+s*(10+j),-44+j*3,gold[6]);
    let u=-23+s*25;
    plank(u-5,-9,u+7,-11,4,gold);
  }
  plank(-33,-98,-17,-81,4);plank(-11,-99,-30,-79,4);
  skull(-22,-74);
  rope(17,7,36,25);
  for(let j=0;j<8;j++)grass(i(32,64),i(9,19),fir);
  // Fur pinned up as a makeshift windbreak, crudely mended seams.
  if(alt){
    for(let j=0;j<26;j++){
      let x=7+j*.87,y=-72-j*.20+sin(j*.24)*3+r(-2,2);
      let len=14+sin(1.5+j*.62)*4+r(0,5);
      let k=round(2.2+sin(j*.6)*.64+r(-.5,.5));
      path(bark[k],[x,y,x+2,y+9,x+5,y+len,x+3,y+len+6],2);
      line(x,y,x+1,y+4,wood[k+1]);
    }
    stud(8,-72);stud(29,-77);
    rack(-62,21);
  }
  else{
    for(let n=0;n<4;n++){
      let p=14+n*3;
      path(canvas[1],[p,-90,p+4,-76,p+7,-67,p+6,-61]);
      if(n%2===0)dot(p+6,-59,canvas[1]);
    }
    rack(54,14);
  }
  for(let [u,v] of [[-39,-22],[-2,-26],[-11,-38]]){
    line(u-2,v-1,u+2,v+6,canvas[1]);
    line(u-3,v-1,u+1,v+6,canvas[5]);
  }
  for(let j=0;j<4;j++)grass(i(-77,-51),i(14,21),oak);
}
function wheel(x,y,q,broken=false){
  for(let j=0;j<10;j++){
    let t=j*PI/5,u=x+q*sin(t),v=y+q*cos(t);
    if(j===3&&broken)continue;
    plank(x,y,u,v,4,wood,j<5?-1:0);
  }
  for(let j=0;j<10;j++){
    let a=j*PI/5,b=a+PI/5;
    if((j===3||j===2)&&broken)continue;
    let u=x+q*sin(a),v=y+q*cos(a),z=x+q*sin(b),h=y+q*cos(b);
    plank(u,v,z,h,6,wood);
    line(u,v,z,h,j<5?wood[3]:wood[5]);dot(u,v,tin[6]);
    line(x+(q+3)*sin(a),y+(q+3)*cos(a),x+(q+3)*sin(b),y+(q+3)*cos(b),ink,2);
    line(x+(q+4)*sin(a),y+(q+4)*cos(a),x+(q+4)*sin(b),y+(q+4)*cos(b),tin[j>=5?4:2]);
  }
  ring(x,y,6,wood);ring(x-1,y+1,4,tin);stud(x-1,y+1);
}
function cart(){
  shade(-2,2,72,22,.72);shade(-5,-7,53,19,.8);
  wheel(21,-25,17);wheel(-31,-30,15);
  plank(4,-25,64,0,5);plank(2,-12,63,15,5);
  for(let j=0;j<3;j++)plank(-47,-50+j*9,27,-42+j*9,10);
  for(let x of [-43,-31,22])plank(x,-56,x-3,-22,6);
  for(let j=0;j<8;j++)fletch(i(-43,-23),i(-76,-59),-26,-28);
  // rolled pelts and a torn, bloodied hunting banner
  for(let j=0;j<3;j++){
    plank(-25+j*5,-42-j*6,2+j*5,-31-j*6,11,bark,j%2);
    ring(-25+j*5,-42-j*6,6,bark);
  }
  for(let j=0;j<3;j++){
    plank(-46,-48+j*9,-51,-32+j*9,10,wood,1);
    plank(26,-42+j*9,33,-26+j*9,9,wood,-1);
    plank(-50,-32+j*9,34,-24+j*9,10);
  }
  for(let x of [-46,-23,8,28]){
    let y=-30+x*.1;
    plank(x,y-9,x-3,y+25,7,wood);
    stud(x,y-3);stud(x-2,y+16);
  }
  for(let j=0;j<19;j++){
    let x=j-14,v=i(-8,-3)+(j%4===0?7:0),c=red[round(3.4+sin(j*.85)*1.35)];
    path(c,[x+5,-41,x,-31,x+1,-17,x+4,v],2);
    dot(x+2,v-5,gold[4]);
  }
  skull(-6,-26);
  wheel(-31,0,19);wheel(23,3,15,true);
  fletch(37,-48,11,-20);fletch(48,-34,24,-26);
  for(let j=0;j<5;j++)grass(i(-50,-9),i(16,21),fir);
}
function barrel(){
  shade(0,2,22,11);
  oval(0,-10,14,21,ink);oval(0,5,12,6,ink);
  for(let j=-6;j<=6;j++){
    let q=round(3.5-j*.21+sin(j*1.2)*.7);
    path(wood[q], [j*1.8,-27,j*2.2,-10,j*1.9,7-abs(j)*.5],3);
    if(j%2===0)path(wood[1],[j*1.8,-27,j*2.2,-10,j*1.9,7-abs(j)*.5]);
  }
  for(let y of [-21,-6]){
    let rail=[-13,y,-8,y+4,5,y+5,13,y+1];
    path(ink,rail,5);path(tin[3],rail,3);path(tin[5],rail);
    for(let u of [-9,2,11])stud(u,y+5-abs(u)*.22);
  }
  oval(0,-27,13,6,ink);oval(0,-27,12,5,tin[5]);oval(0,-27,11,4,wood[1]);
  for(let j=-2;j<2;j++)line(-9+abs(j)*3,-27+j*2,8-abs(j)*3,-27+j*2,wood[4]);
  stud(-5,-26,gold);
}
function fence(){
  shade(0,0,56,10);
  for(let j=0;j<7;j++){
    let x=-42+j*14,y=-i(21,34),u=x+i(-3,3);
    plank(x,3,u,y,10);
    poly(ink,[u-5,y,u,y-10,u+5,y]);
    poly(wood[6],[u-4,y,u,y-8,u+4,y]);poly(wood[4],[u,y,u,y-8,u+4,y]);
  }
  plank(-47,-8,47,-6,7);plank(-46,-18,21,-20,8);plank(26,-17,46,-20,7);
  for(let x of [-38,32]){
    plank(x,-32,x-2,6,9,wood,1);
    for(let y of [-23,-8])stud(x-1,y);
    for(let y=-15;y<-10;y+=2)plank(x-7,y,x+4,y+2,2,gold);
  }
  for(let j=0;j<5;j++)path(red[i(2,5)],[-18+j,-30,-19+j,-20,-16+j,-13+i(-2,2)],2);
  fletch(17,-40,4,-17);
  for(let j=0;j<9;j++)grass(i(-50,50),i(4,8),fir);
}

function stone(){
  shade(0,2,44,21);
  cuts(15,-12,19,20,tin);
  cuts(-12,-6,23,22,tin);
  cuts(4,3,18,12,tin);
  for(let j=0;j<7;j++)cuts(i(-30,30),i(10,17),i(3,7),i(2,4),tin);
  for(let j=0;j<5;j++)grass(i(-28,28),i(12,18),fir);
  for(let [x,y] of [[-23,-24],[9,-29],[-8,-7],[23,5]]) {
    for(let j=0;j<18;j++)leaf(x+r(-6,6),y+r(-1,4),pick([-3,3]),fir[i(2,4)],fir[i(3,5)]);
    for(let j=0;j<4;j++)line(x+i(-4,4),y,x+i(-4,4),y+i(4,10),fir[2]);
  }
  mushrooms(-21,12);
}
function firepit(){
  shade(0,0,34,18,.76);
  oval(0,0,22,11,ink);oval(0,0,18,8,red[2]);
  for(let k=0;k<12;k++){
    let t=k*PI/6;
    cuts(cos(t)*19,sin(t)*10,6,4,bark);
  }
  for(let k=0;k<8;k++){
    let t=k*PI/4;
    plank(15*cos(t),7*sin(t),-2*cos(t),-8,5,wood);
    line(10*cos(t),5*sin(t)-1,0,-9,fire[i(2,5)]);
  }
  for(let k=0;k<55;k++)dot(i(-12,12),i(-9,4),fire[i(1,5)]);
  for(let x of [-22,22])plank(x,3,3*x/22,-52,4);
  plank(-3,-50,2,-5,3,wood,-1);
  for(let y=-48;y<-42;y+=2)plank(-4,y,4,y,2,gold);
  for(let y=-43;y<-24;y+=3)ring(0,y,2,tin);
  // Blackened kettle.
  oval(0,-19,11,8,ink);oval(0,-18,9,6,tin[1]);
  path(red[4],[-8,-16,-5,-13,3,-12,9,-15]);path(gold[5],[-3,-12,4,-13]);
  oval(0,-24,12,4,ink);oval(0,-24,11,3,tin[3]);oval(0,-24,10,2,tin[0]);
  path(tin[5],[-10,-23,-2,-27,8,-26]);line(-8,-19,-7,-17,tin[4]);
}
function torch(){
  shade(0,0,12,6);
  plank(0,0,0,-45,6,wood);
  plank(-8,-34,8,-37,5,wood);plank(-6,-42,5,-30,4,wood);
  for(let j=0;j<4;j++)plank(-5,-33+j*2,6,-35+j*2,2,gold);
  poly(tin[0],[-5,-37,-10,-49,10,-49,5,-37]);
  for(let j=-2;j<=2;j++)plank(j*2,-38,j*4,-49,3,tin);
  plank(-9,-45,9,-45,3,tin);plank(-10,-49,10,-49,3,tin);
  oval(0,-49,8,2,fire[3]);
  bush(-6,0,10,5,fir);
}
function flame(x,y,t){
  for(let v=0;v<33;v++){
    let h=v/32,w=8.6*(1-h)*min(1,.58+h*4),center=(4*h+1)*sin(t*2+8*h)+1.1*sin(t*3-h*21);
    for(let u=-14;u<15;u++){
      let f=1-abs(center-u)/w;
      f+=sin(t+h*21+u*.55)*h*.66+sin(t*2+u*1.67-11*h)*.12;
      let hot=f-h*.5+.12;
      if(hot>0)dot(x+u,y-v,fire[max(2,min(7,round(2+hot*5.6)))],sat(.34+hot*2.5));
    }
  }
  for(let j=0;j<6;j++){
    let k=(t/(PI*2)+j/6)%1;
    let u=x+sin(j*7+k*9)*8+k*3,v=y-14-k*25;
    line(u,v,u,v-1,fire[j%3+4],1,1-k);
  }
}
function broken(barrel){
  let w=barrel?13:42;
  shade(0,0,w+9,10,.58);
  if(barrel){
    oval(0,3,13,6,ink);oval(0,3,11,4,wood[1]);
    path(tin[3],[-12,-2,-9,4,2,7,11,5,15,1],3);
    path(tin[4],[-12,-3,-9,3,2,6,11,4,15,0]);
  }
  else for(let x of [-38,32]){
    plank(x,-7,x-2,6,9,wood,-1);
    line(x-4,-6,x+3,-7,wood[5]);
  }
  for(let j=0;j<12;j++){
    let x=i(-w,w),y=i(-6,6);
    plank(x,y,x+i(-13,14),y+i(-6,6),i(2,4),wood,-1);
    dot(x,y,wood[5]);
  }
}
function oakTree(lean){
  const dir=lean?-1:1;
  const treeLimb=(p)=>limb(p.map(([x,y,w])=>[x*dir,y,w]),bark);
  shade(0,1,68,18,.77);
  for(let j=0;j<9;j++){
    let x=r(18,42)*(j%2===0?1:-1),y=j*2-9;
    treeLimb([[0,-26,8],[x*.32,-7,7],[x*.66,y-5,5],[x,y,3],[x*1.4,y+r(-3,6),1]]);
  }
  if (lean)
    treeLimb([[0,-5,17],[-7,-24,15],[-9,-53,12],[-2,-75,10],[19,-98,7],[20,-122,5],[8,-139,2],[4,-153,.7]]);
  else
    treeLimb([[0,-4,17],[8,-25,14],[7,-39,13],[-6,-55,12],[-8,-76,10],[9,-107,6],[19,-111,4],[26,-134,2],[22,-153,.7]]);
  const arms=lean?[
    [[-7,-42,8],[-21,-61,6],[-42,-67,4],[-53,-86,4],[-54,-101,2],[-72,-108,.6]],
    [[-3,-67,7],[-27,-87,6],[-30,-117,4],[-46,-129,2],[-49,-142,.6]],
    [[12,-87,6],[46,-91,5],[56,-111,3],[64,-119,2],[78,-117,.6]],
    [[18,-92,6],[21,-110,4],[38,-119,3],[37,-140,.5]],
    [[-7,-29,7],[6,-49,6],[32,-58,4],[42,-75,3],[56,-79,1],[61,-95,.6]]]:
   [
    [[-2,-51,7],[8,-67,6],[34,-72,5],[42,-85,4],[64,-97,2],[65,-115,.7]],
    [[-6,-59,7],[-31,-69,6],[-41,-85,4],[-66,-90,2],[-71,-108,.6]],
    [[-5,-71,7],[-12,-98,6],[-32,-114,4],[-35,-136,3],[-52,-149,1]],
    [[-5,-82,5],[15,-95,4],[43,-104,3],[44,-113,2],[58,-120,.7]],
    [[-32,-109,4],[-52,-115,3],[-61,-126,2],[-79,-132,.6]]
   ];
  for(let nodes of arms){
    treeLimb(nodes);
    for(let k=1;k<nodes.length-1;k++){
      let [x,y]=nodes[k],s=x<0?-1:1;
      if(k===1||rand()<.4)treeLimb([[x,y,2],[x-6*s,y-12,1],[x-5*s,y-20,.6]]);
      for(let j=0;j<4;j++){
        let u=x*dir+i(-5,5),h=i(8,34);
        let p=[u,y,u+2,y+4,u-1,y+h*.5,u+1,y+h];
        path(fir[0],p,2);path(fir[i(2,3)],p);
        for(let l=0;l<6;l++)leaf(u,y+r(0,h),pick([-2,2]),fir[1],fir[3]);
      }
    }
  }
  for(let j=0;j<11;j++){
    let x=r(-33,33);
    grass(x,r(2,7),pick([fir,oak]));
  }
  // A scar in the trunk and hoof prints at the roots.
  let u=lean?-10:5;
  treeLimb([[u,-24,5],[u-2,-36,7],[u+(lean?3:-7),-51,1]]);
  poly(ink,[dir*u,-22,dir*(u-5),-33,dir*(u-4),-42,dir*(lean?u+3:u-4),-50,dir*(u+3),-38,dir*(u+3),-31]);
  for(let j=0;j<3;j++)
    line(dir*(u-4+j*4),-21,dir*(u+j*4),-31,wood[5-j%2]);
  bush(-25,0,16,8,fir);mushrooms(14,7);
  let groups=lean?[[11,-135,27],[-47,-120,28],[-22,-114,18],[46,-104,25],[-54,-96,18],[22,-95,16],[48,-72,15]]:
   [[-45,-128,28],[-6,-138,25],[31,-133,29],[-14,-115,29],[52,-111,25],[-54,-89,20],[49,-84,18]];
  for(let [x,y,w] of groups){
    let h=w*.49;
    bush(x*dir,y,w,h,oak,.24);
    for(let j=0;j<12;j++){
      let dx=r(-1,1),u=x*dir+dx*w,v=y+r(-h,h);
      bush(u,v,min(11,w*.43),r(4,6),oak,v<y?.66:-.28);
    }
  }
}
function moonRays(){
  // Graded alpha, in three broken ribbons. The same texture drifts over two
  // cold pools in the camp. Its edges fade out before the atlas boundary.
  for(let v=0;v<180;v++)for(let u=0;u<208;u++){
    let x=u-114+v*.37;
    let g=(t,w)=>exp(-(((x-t)/w)**2));
    let width=1+v/74;
    let shafts=.32*g(8,19*width)+.48*g(-12,3*width)+.48*g(0,5*width)+.22*g(30,4*width);
    let backlight=.26*g(46,8*width)+.23*g(-29,3*width);
    let fade=sat(v/48)*sat((179-v)/102)*sat((208-u)/32)*sat(u/42);
    dot(552+u,582+v,[255,255,255],sat((shafts+backlight)*fade));
  }
}
function sheet(){
  seed=892348291;
  surface(768,768);
  function tile(n,draw){
    X=n%4*192+96;Y=floor(n/4)*192+160;draw();
  }
  tile(0,()=>oakTree(false));seed=16122;tile(1,stone);tile(2,cart);tile(3,fence);
  tile(4,()=>tent(false));tile(5,firepit);tile(6,barrel);tile(7,()=>tent(true));
  tile(8,()=>oakTree(true));tile(9,()=>broken(false));tile(10,()=>broken(true));tile(11,torch);
  X=Y=0;
  for(let f=0;f<12;f++)flame(16+f*32,616,f*2*PI/12);
  for(let y=-63;y<64;y++)for(let x=-63;x<64;x++){
    let f=sat(1-hypot(x,y)/63);
    dot(448+x,640+y,[255,255,255],pow(f,2.45));
  }
  leaf(530,586,5,wood[3],wood[6]);
  line(530,595,534,594,red[4],2);dot(530,595,red[6]);
  dot(545,591,[255,255,255]);
  moonRays();
  save('CampObjects');
}
if(bakingCamp)sheet();

// Shared by the woods bake. Importing this module never writes a camp texture.
export function origin(x,y){X=x;Y=y}
export function reseed(value){seed=value}
export function pixels(){return P}
export { rand,r,i,pick,sat,mix,pal,bark,wood,tin,oak,fir,red,soil,fire,gold,ink,
  surface,save,dot,oval,line,path,poly,shade,cuts,leaf,bush,grass,mushrooms,limb,tree,
  noise,rough,moon,blood,thorn,plank,stud,ring,fletch,rack,skull,rope };

