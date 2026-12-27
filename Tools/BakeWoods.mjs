// Node 22+. Run from the project root with node Tools/BakeWoods.mjs.
// The six grounds and twelve silhouettes share the hunting camp's 32 pixel grid.
import {
  rand,r,i,pick,sat,mix,pal,bark,wood,tin,oak,fir,red,soil,fire,gold,ink,
  surface,save,dot,oval,line,path,poly,shade,cuts,leaf,bush,grass,mushrooms,limb,tree,
  noise,rough,moon,blood,thorn,plank,stud,ring,fletch,rack,skull,rope,origin,reseed,pixels
} from './BakeCamp.mjs';
const {floor,round,abs,min,max,exp,sqrt,sin,cos,PI,pow,hypot}=Math;
const bog=pal('10121f 171c2a 1e303d 26454d 436760 659687 92bda2 ccedba');
const moss=pal('0f1020 161c24 272d31 384337 515941 7e8258 b59a50 e3d494');
const slate=pal('111121 1b1929 292736 3a3446 504958 776574 a49689 d7c6a4');
const regal=pal('100816 230e1e 48172a 632436 863041 b94947 e97461 fba977');
const roses=pal('100917 210e1d 3a1425 59172a 82243d af3442 d44b55 e88167');
const bone=pal('180e1e 2a1a27 472d35 73504a 997360 c6a986 e3cab6 fde2c8');
const stone=pal('10111f 171722 252638 303344 474960 626583 8f87a4 b0a9ab');
const softGold=pal('1f1121 301b24 46222e 613d36 79543e 9b7951 b98957 cba065');
const width=1088, height=704;
const sides=[-1,1];
function arch(x,y,rx,ry,c,w=1,a=1,start=0,end=2*PI){
  let px=x+rx*cos(start),py=y+ry*sin(start);
  for(let t=start;t<end;){
    t=min(t+.035,end);const q=x+rx*cos(t),k=y+ry*sin(t);
    line(px,py,q,k,c,w,a);px=q;py=k;
  }
}
function tuft(x,y,p,k=1){
  for(let n=0;n<8;n++){
    let dx=r(-5,5),h=r(4,12)*k;
    line(x+dx,y,x+2*dx,y-h,p[i(1,3)]);
    line(x+dx,y-h*.5,x+2*dx,y-h,p[i(3,5)]);
  }
}
function rose(x,y,k=1,p=roses) {
  for(let [dx,dy] of [[1,-2],[3,0],[-3,-1],[0,1],[0,-1]]){
    oval(x+dx*k,y+dy*k,2*k,2*k,p[2]);
    oval(x+dx*k,y+dy*k-1,1.8*k,1.4*k,p[i(3,5)]);
    dot(x+dx*k-1,y+dy*k-2,p[6]);
  }
  dot(x,y,ink);dot(x+1,y,p[7]);
}
function stoneBlock(x,y,w,h,p,crack=0,alpha=1) {
  const z=i(1,3);
  poly(p[0],[x,y+2,x+2,y,x+w-1,y,x+w,y+2,x+w,y+h-1,x+w-2,y+h,x+2,y+h,x,y+h-z],alpha);
  poly(p[i(2,3)],[x+1,y+z,x+z,y+1,x+w-1,y+1,x+w-1,y+h-z,x+w-3,y+h-1,x+2,y+h-1],alpha);
  line(x+z,y+1,x+w-1,y+1,p[4],1,alpha*.9);
  line(x+1,y+z,x+1,y+h-z,p[4],1,alpha*.65);
  line(x+3,y+1,x+w*.4,y+1,p[5],1,alpha*.65);
  line(x+4,y+h-1,x+w*.9,y+h-1,p[1],1,alpha*.92);
  if(crack)path(p[1],[x+w*.42,y,x+w*.51,y+h*.37,x+w*.45,y+h*.64,x+w*.68,y+h*.8],1,alpha);
  for(let j=0;j<w*h/48;j++){
    let u=x+r(1,w-3),v=y+r(2,h-2);
    line(u,v,u+r(.1,2),v,p[i(1,5)],1,alpha*.25);
  }
}
function emblem(x,y,k=1,dark=false){
  const p=dark?softGold:gold;
  // The throne bears a snarling, angular wolf surrounded by three spears.
  for(let s of sides) {
    let pts=(...a)=>a.map((l,j)=>j%2?y+l*k:x+l*s*k);
    poly(p[1],pts(0,-18,9,-19,24,-29,20,-8,26,-4,18,0,22,5,11,8,8,15,0,25));
    poly(p[4],pts(0,-16,9,-17,22,-26,18,-8,24,-5,13,-4,16,1,9,2,5,15,0,21));
    poly(p[2],pts(3,-15,8,-14,18,-21,15,-8,17,-7,9,-6,7,1,3,3,1,11));
    path(p[5],pts(2,-12,9,-14,15,-18,13,-11,9,-9,4,-2,0,-5),1);
    path(p[5],pts(0,6,5,15,10,11,16,6,11,4,16,2));
    line(...pts(19,-22,10,-15),p[6]);line(...pts(14,-3,6,0),dark?p[5]:red[6],2);
    line(...pts(10,-1,7,1),dark?p[6]:gold[6]);
    line(...pts(7,4,3,9),p[6]);line(...pts(4,6,5,8),p[1]);
    path(p[1],pts(0,-28,6,-25,10,-36,12,-25,19,-31,12,-19,0,-18),3);
    poly(p[5],pts(0,-26,7,-23,10,-34,11,-23,17,-29,11,-20,0,-20));
  }
  poly(p[5],[x-3*k,y-24*k,x,y-40*k,x+3*k,y-24*k,x,y-21*k]);
  oval(x,y-23*k,1.8*k,2*k,red[5]);dot(x,y-24*k,p[7]);
  oval(x,y+12*k,4*k,2.4*k,p[1]);line(x-2*k,y+11*k,x+2*k,y+11*k,p[5]);
}
function stream(x){return sin((x+125)/78)*32+x*.21+74}
function floorLayer(kind) {
  const meadow=kind===0, road=kind===1, boggy=kind===2, ruin=kind===3, thorny=kind===4, royal=kind===5;
  const greens=[moss,oak,bog,fir,roses,regal][kind];
  const low=[[26,28,42],[34,26,44],[22,26,41],[27,23,38],[32,20,39],[23,13,27]][kind];
  const high=[[50,67,55],[68,52,54],[42,61,64],[60,57,67],[73,39,56],[62,41,52]][kind];
  for(let y=-352;y<352;y++)for(let x=-544;x<544;x++){
    const n=noise(x/19,y/14),b=noise(x/80+kind*2,y/42),q=noise(x/5,y/2.6);
    const f=(n-.5)*.68+(b-.5)*.84+(q-.5)*.32+rand()*.08;
    let c=mix(low,high,.59+f*.97);
    let pass=min(abs(x+59*sin(y/80+kind))/55,abs(y+36*cos(x/70+kind*2))/45);
    if(!royal){
      // Soft branching paths and pools of light filtered by a broken canopy.
      const canopy=noise((x-.46*y)/65,y/49)*.72+noise(x/15,y/8)*.28;
      let patch=sat((canopy-.53)*5);
      let verge=sat((pass-.66+f)*1.5);
      const undergrowth=thorny?[52,29,47]:boggy?[25,55,61]:[29,50,44];
      c=mix(c,undergrowth,verge*.48);
      c=mix(c,[92,67,63],sat(1-pass+f)*.71);
      c=mix(c,[13,12,28],.34*sat((.55-canopy)*6)*verge);
      c=mix(c,[94,130,133],patch*(.07+moon(x,y)*.44));
    }
    let lum=floor(7*f)*2+moon(x,y)*19-sat(rough(x,y)+f)*12;
    if(boggy){
      const gap=abs(y-stream(x))+(n-.5)*28+(q-.5)*6;
      if(gap<65){
        c=mix([28,35,49],[41,62,76],b*.8+q*.33);
        if(gap>59) c=mix(c,gap>63?bog[4]:bog[1],.52);
        if(noise(x/15,y*.8)>.76)c=mix(c,bog[5],q*.18);
      }
    }
    dot(x,y,c.map((z,j)=>max(4,round(z+lum+j*moon(x,y)*14))));
  }
  if(road || ruin || royal){
    for(let v=-276;v<254;v+=18)for(let u=-482;u<474;u+=36){
      let x=u+((v%36)?18:0),y=v;
      if(road && abs(y+35*cos(x/70+kind*2))>r(30,58))continue;
      if(ruin && (noise(x/130,y/100)<.39 || rand()<.14))continue;
      stoneBlock(x,y,35,17,royal?slate:stone,rand()<.34,royal?.78:r(.31,.64));
    }
  }
  if(royal)royalFloor();
  if(road)for(let s of sides)for(let n=0;n<310;n++){
    const x=i(-451,451),y=-34*cos(x/70+kind*2)+18*s+i(-1,1);
    line(x,y,x+7,y+sin(x/70+kind*2)*3,bark[0],2,.26);
  }
  for(let n=0;n<(royal?1400:3600);n++){
    const x=i(-457,457),y=i(-250,250),k=r(.05,.19),p=pick([soil,fir,greens]);
    for(let j=0;j<6;j++)oval(x+r(-7,7),y+r(-4,4),r(1,6),r(1,2),p[i(1,5)],k);
  }
  for(let n=0;n<(royal?500:1450);n++){
    let x=i(-457,457),y=i(-250,250),s=r(1,4),k=r(.15,.43),p=pick([soil,tin,slate]);
    oval(x,y,s,s*.49,p[0],k);oval(x,y-1,s*.8,s*.44,p[i(2,4)],k);
    line(x-s*.72,y-2,x,y-2,p[5],1,k);
  }
  for(let n=0;n<(royal?80:345);n++){
    const x=i(-457,457),y=i(-250,250);
    if(abs(y)<35 || abs(x)<50 || (royal && rough(x,y)<-.45))continue;
    const p=pick([greens,greens,oak,fir]);
    for(let j=0;j<18;j++){
      let u=x+r(-22,22),v=y+r(-10,10);
      oval(u,v,3,1,p[0],.35);
      leaf(u,v,pick([-1,1])*r(1,4),p[2],p[i(2,4)]);
    }
    if(meadow||thorny){
      if(rand()<.56)rose(x,y,.74);
      if(rand()<.29)rose(x-6,y+3,.6,meadow?bone:roses);
    }else if(!royal && rand()<.44)tuft(x,y,p,.77);
  }
  if(!royal){
    for(let j=0;j<440;j++){
      let x=i(-460,460),y=i(-237,237);
      let d=min(abs(x+59*sin(y/80+kind))/55,abs(y+36*cos(x/70+kind*2))/45);
      if(d<.9 || boggy && abs(y-stream(x))<68) continue;
      let c=pick([greens,fir,moss]), light=moon(x,y)>.13;
      for(let z=0;z<13;z++){
        let u=x+i(-27,27),v=y+i(-12,12);
        oval(u,v,6,2,c[0],.25);
        for(let t=0;t<5;t++){
          let a=u+i(-4,4),b=v+i(2,9);
          line(a,v,a+2,v-(b-v),c[i(2,light?5:4)],1,.73);
        }
      }
      if(light && rand()>.67)mushrooms(x,y);
    }
  }
  if(boggy){
    for(let n=0;n<420;n++){
      let x=i(-451,451),y=stream(x)+r(-48,50),w=r(4,16);
      line(x,y,x+w,y,bog[i(3,6)],1,r(.08,.38));
      if(rand()<.22)tuft(x,stream(x)+pick(sides)*58,bog);
    }
    for(let n=0;n<77;n++){
      let x=i(-430,430),y=stream(x)+r(-48,48);
      if(abs(x)<62)continue;
      oval(x,y,6,2,bog[0],.71);oval(x-1,y-1,5,2,bog[3]);line(x-4,y-2,x-1,y-2,bog[5]);
      if(rand()<.16)rose(x,y-3,.6,bone);
    }
    // Sunken duckboards. Both sides of the ford are traversable.
    for(let n=-7;n<8;n++){
      let u=-4+n*2,v=stream(0)+n*11;
      plank(u-i(32,40),v+r(-1,1),u+i(32,40),v-4,11,bark,-1);
      for(let s of sides)stud(u+s*27,v-2-s,tin);
    }
  }
  if(ruin || thorny)for(let side of sides) {
    let x=side*(ruin?290:197);
    arch(x,-89,91,47,ink,5,.37);
    for(let j=0;j<22;j++)if(rand()<.87){
      let a=j*PI/11;
      arch(x,-89,91,47,slate[i(3,5)],3,.7,a,a+.24);
    }
    blood(x+18,-82,.9);
  }
  if(!meadow)for(let n=0;n<3;n++)blood(i(-290,290),pick(sides)*i(50,170),r(.45,1.1));
  // The outer thicket keeps the four approaches visually consistent across seeds.
  for(let s of sides){
    for(let y=-305;y<351;y+=i(53,87))tree(s*r(490,531),y,.86,1);
    for(let x=-545;x<565;x+=i(33,65)){
      tree(x,i(-325,-270),.84,1);
      bush(x,i(267,336),i(34,67),i(25,51),pick([oak,fir]));
    }
  }
  for(let j=0;j<4;j++){
    let s=j%2?-1:1,extent=j<2?573:382;
    const pt=(v,d)=>j<2?[v,s*(247+d)]:[s*(454+d),v];
    for(let k=-extent;k<extent;k+=i(11,25)){
      let [x,y]=pt(k,i(-1,30));
      if(rand()<.21)cuts(x,y,19,11,stone);
      bush(x,y,r(17,32),r(9,20),pick([oak,oak,fir,greens]));
      if(rand()<.18)mushrooms(x-2,y+7);
    }
    for(let k=-extent;k<extent;k+=i(31,59)){
      const [x,y]=pt(k,r(3,18)),[u,v]=pt(k+i(46,90),r(-3,19));
      thorn(x,y,u,v,i(2,5),pick([bark,bark,greens]));
    }
    for(let k=-extent;k<extent;k+=i(27,51)){
      let [x,y]=pt(k,-6);bush(x,y,16,8,pick([oak,fir,greens]));
      if(thorny || meadow)rose(x,y+5);
    }
  }
  if(royal)hall();
  for(let y=-352;y<352;y++)for(let x=-544;x<544;x++){
    let fog=sat(max((abs(x)-458)/73,(abs(y)-242)/93));
    if(fog>0)dot(x,y,[9,8,24],fog*.53);
    let glow=moon(x,y)*sat(.54-y/452)*(boggy?.46:.36);
    if(glow>0)dot(x,y,royal?[172,116,131]:[123,156,203],glow);
  }
}
function royalFloor(){
  // Faded velvet, a gilt wolf seal and a procession of inset brass diamonds.
  for(let s of sides){
    const x=s*282;
    poly(regal[2],[x-43,-263,x+43,-263,x+43,261,x-43,261],.83);
    for(let t of sides){
      plank(x+t*42,-255,x+t*42,263,4,softGold,-1);
      line(x+t*37,-255,x+t*37,261,softGold[4]);
      for(let y=-246;y<259;y+=22) {
        let u=x+t*33;path(softGold[3],[u,y-7,u+4,y,u,y+7,u-4,y,u,y-7]);
      }
    }
    for(let y=-225;y<255;y+=77){
      let u=x,v=y;
      path(regal[3],[u,v-24,u+23,v,u,v+24,u-23,v,u,v-24],2);
      path(softGold[3],[u,v-14,u+12,v,u,v+14,u-12,v,u,v-14]);
    }
  }
  oval(0,0,199,139,ink,.36);
  for(let [radius,w,c] of [[199,5,ink],[195,2,softGold[4]],[191,1,slate[4]],[173,3,softGold[3]],[169,1,softGold[4]],[137,4,ink],[136,1,regal[4]],[129,1,softGold[3]]])
    arch(0,0,radius,radius*.69,c,w,.65);
  for(let k=0;k<48;k++){
    let a=k*PI/24;
    const at=(u,v)=>[cos(u)*v,sin(u)*v*.69];
    path(softGold[4],[...at(a-.055,183),...at(a,190),...at(a+.055,183),...at(a,176),...at(a-.055,183)]);
    if(k%4===0){
      poly(softGold[3],[...at(a,224),...at(a+.043,195),...at(a,161),...at(a-.043,195)]);
      line(...at(a,204),...at(a,174),softGold[5],2);
    }
    line(...at(a,127),...at(a,110),regal[3],1,.55);
  }
  emblem(0,21,2.48,true);
  oval(0,0,130,91,ink,.57);
  for(let n=0;n<280;n++){
    let a=r(0,2*PI),d=r(98,199),x=cos(a)*d,y=sin(a)*d*.69;
    line(x,y,x+r(-5,9),y+i(-2,2),stone[i(0,4)],1,.6);
  }
}
function dais(x,y,w,h){
  poly(ink,[x-w,y,x-w+10,y-h,x+w-10,y-h,x+w,y,x+w,y+6,x-w,y+6]);
  poly(stone[3],[x-w+2,y,x-w+11,y-h+1,x+w-11,y-h+1,x+w-2,y]);
  line(x-w+1,y,x+w-1,y,slate[5],2);line(x-w+1,y+3,x+w-1,y+3,slate[2],2);
  for(let j=-w+13;j<w;j+=25)line(x+j,y+2,x+j,y+5,ink);
}
function hall(){
  for(let s of sides){
    for(let n=0;n<4;n++)stoneBlock(s*368-52,-331+n*19,104,17,stone,true);
    for(let x=115;x<462;x+=49)for(let n=0;n<4;n++)
      stoneBlock(s*x-23,-304+n*17,46,16,stone,true);
    for(let x of [129,298]){
      let u=x*s;
      poly(ink,[u-27,-351,u+27,-351,u+27,-249,u,-229,u-27,-249]);
      poly(regal[3],[u-25,-351,u+25,-351,u+25,-251,u,-232,u-25,-251]);
      path(softGold[5],[u-21,-351,u-21,-254,u,-238,u+21,-254,u+21,-351],2);
      emblem(u,-272,.72);
    }
    for(let x of [176,244,357,427]){
      let u=x*s;
      for(let n=0;n<8;n++)stoneBlock(u-13,-354+n*13,26,12,stone);
      dais(u,-248,23,12);
    }
    for(let y=-186;y<220;y+=64){
      let u=483*s;
      for(let n=0;n<4;n++)stoneBlock(u-19,y-33+n*12,38,11,stone,true);
      dais(u,y+22,25,15);
      if(y%128!==6)skull(u,y-15);
    }
  }
  for(let j=0;j<4;j++)dais(0,-222-9*j,113-10*j,14);
  poly(regal[3],[-39,-268,39,-268,51,-163,33,-175,24,-159,19,-166,1,-154,-12,-163,-21,-156,-42,-164]);
  for(let s of sides){
    path(gold[4],[s*37,-257,s*39,-218,s*41,-174],2);
    for(let y=-253;y<-170;y+=8)stud(s*(y<-217?35:38),y,softGold);
  }
  dais(0,-258,63,14);
  poly(ink,[-44,-268,-44,-320,-31,-335,0,-350,31,-335,44,-320,44,-268]);
  poly(regal[2],[-38,-269,-38,-317,-27,-332,0,-346,27,-332,38,-317,38,-269]);
  for(let s of sides){
    for(let n=0;n<4;n++){
      const x=s*(37+n*8),y=-331+n*5;
      plank(x,-263,x+s*4,y,7,slate);poly(gold[4],[x-3,y,x+s*4,y-14,x+4,y]);
    }
    path(gold[4],[s*34,-276,s*34,-317,0,-339],3);
    path(gold[5],[s*31,-276,s*31,-315,0,-336]);
    plank(s*37,-284,s*44,-269,13,softGold);
    skull(s*45,-280);
  }
  emblem(0,-302,.83);
  dais(0,-263,35,9);
  line(-31,-266,31,-266,regal[4],3);
}
function plate(x,y,w,h,p=slate){
  shade(x,y+2,w+7,h+8,.8);
  oval(x,y,w,h,ink);oval(x,y-4,w,h,p[2]);
  oval(x,y-7,w,h,p[4]);oval(x,y-8,w-1,h-1,p[3]);
  arch(x,y-8,w-1,h-1,p[5],1,1,PI,PI*1.55);
}
function rubble(x,y,w=25){
  for(let n=0;n<7;n++){
    const u=x+i(-w,w),v=y+i(-5,6);cuts(u,v,i(3,6),i(2,4),slate);
  }
}
function post(){
  shade(0,0,31,13);plank(2,5,-5,-69,8);plank(-6,5,1,-32,4);
  for(let [s,y] of [[1,-52],[-1,-34]]){
    const p=[-s*24,y-6,s*22,y-6,s*31,y,s*21,y+7,-s*24,y+7];
    poly(ink,p);plank(-s*23,y,s*21,y,12);
    poly(wood[4],[s*21,y-5,s*29,y,s*21,y+5]);
    path(wood[6],[s*16,y-4,s*22,y,s*16,y+4]);
    stud(-5,y,gold);stud(3,y);
  }
  for(let n=0;n<4;n++)plank(-9,-66+n*2,0,-64+n*2,2,regal,1);
  path(regal[4],[0,-63,10,-57,18,-60,26,-56],3);
  rubble(0,2,14);tuft(-12,5,moss);tuft(13,4,moss);
}
function altar(){
  shade(0,4,65,19,.8);dais(0,6,48,18);
  for(let n=0;n<3;n++)stoneBlock(-38,-34+n*12,77,11,stone,n%2);
  dais(0,-32,46,18);
  poly(regal[3],[-15,-45,13,-45,13,-3,-2,-8,-15,-3]);
  path(softGold[6],[-13,-43,-13,-7,-2,-12,11,-7,11,-43]);
  emblem(-1,-23,.38);
  for(let s of sides) for(let j=0;j<3;j++) {
    let x=s*(17+8*j),y=-42,h=i(6,18);
    plank(x,y,x,y-h,5,bone,1);oval(x,y-h-2,2,4,fire[5]);dot(x,y-h-4,fire[7]);
  }
  skull(0,-49);tuft(-43,4,moss);rubble(31,6,12);rose(-28,4);
}
function banner(){
  shade(0,3,24,11);
  plank(-1,4,-1,-123,6);plank(-30,-106,29,-106,5,softGold);
  poly(gold[4],[-6,-124,0,-139,6,-124,0,-115]);line(0,-133,0,-122,gold[6],2);
  for(let s of sides){
    stud(27*s,-106,gold);plank(s*19,-103,s*19,-109,5,red);
  }
  const p=[-23,-102,23,-102,23,-30,15,-41,9,-36,8,-50,-3,-28,-8,-35,-18,-25,-17,-42,-23,-39];
  poly(ink,p);poly(red[3],p);path(ink,p);
  poly(red[2],[-22,-99,-12,-101,-12,-47,-18,-28,-17,-44,-22,-40]);
  for(let s of sides)path(gold[4],[s*19,-96,s*19,-55,0,-42],1);
  emblem(0,-68,.70);
  path(red[4],[0,-114,13,-118,21,-113,41,-115],3);
  rubble(0,2,11);tuft(-13,3,bog);rose(11,2);
}
function column(){
  shade(0,4,43,17);dais(0,5,33,16);dais(0,-3,26,13);
  for(let n=0;n<5;n++)stoneBlock(-18,-93+n*17,36,17,stone,n===2);
  for(let x=-13;x<15;x+=8){
    line(x,-92,x,-10,stone[1],3,.66);line(x-2,-91,x-2,-11,stone[4],1,.7);
  }
  for(let y of [-86,-19])plank(-20,y,20,y,6,softGold,-1);
  dais(0,-90,26,14);dais(0,-98,30,16);rubble(0,-108,20);
  for(let j=0;j<14;j++)leaf(-18+r(-10,12),r(-96,-69),pick([-3,4]),moss[2],moss[4]);
  rubble(-17,5,10);grass(-25,2,fir);grass(28,2,fir);
}
function bramble(){
  shade(0,3,53,19,.85);
  for(let j=0;j<9;j++)bush(i(-30,30),i(-34,-6),i(11,18),i(6,13),pick([roses,fir]));
  for(let j=0;j<19;j++)thorn(i(-33,33),i(-5,7),i(-48,48),i(-58,-17),i(2,4),pick([bark,roses]));
  for(let n=0;n<20;n++)rose(i(-37,37),i(-31,2),r(.6,1.2));
  skull(-7,-20);tuft(-30,2,moss);
}
function willow(votive=false){
  let p=votive?roses:bog;
  shade(0,2,58,20,.84);
  tree(2,-1,.84,1);
  for(let n=0;n<28;n++){
    let x=i(-58,58),y=i(-128,-87)+abs(x)*.32;
    if(!votive)for(let j=0;j<5;j++){
      let u=x+i(-9,9),h=y+i(15,68);
      line(u,y,u+3,h,p[1],2);
      for(let z=y;z<h;z+=3)leaf(u+(z-y)*3/(h-y),z,pick([-2,2]),p[2],p[4]);
    }
    bush(x,y,i(12,19),i(7,14),p,votive?.7:.5);
  }
  if(votive)for(let x of [-41,-23,22,36,49]){
    let y=i(-67,-34);
    line(x,-89,x,y,gold[3]);
    path(regal[i(4,6)],[x,-78,x+3,-66,x,-56,x+5,-42],2);
    poly(gold[4],[x-3,y,x,y-5,x+3,y,x,y+5]);dot(x,y,gold[7]);
  }
  tuft(-15,6,moss);tuft(12,3,moss);
}
function stump(){
  shade(0,0,49,18,.82);
  for(let j=0;j<9;j++){
    let p=i(-38,38);
    limb([[0,-14,6],[p*.6,-3,5],[p,i(-5,8),2],[p*1.33,i(6,14),.6]],bark);
  }
  limb([[1,1,19],[0,-32,17]],bark);
  limb([[8,-10,6],[24,-23,4],[27,-41,1]],bark);
  oval(0,-31,19,8,ink);oval(0,-32,18,7,wood[4]);
  for(let j of [4,9,14])arch(-1,-32,j,j*.36,wood[2]);
  line(-16,-34,2,-31,wood[1]);tuft(-23,6,moss);mushrooms(18,7);
}
function cairn(){
  shade(0,4,47,16,.75);plank(-2,3,-1,-78,6);
  for(let j=0;j<4;j++)for(let s of sides)cuts(i(6,20)*s,-j*7,i(9,15),i(6,9),slate);
  for(let s of sides)fletch(s*19,-48,s*11,-12);
  skull(0,-59);
  for(let k=0;k<6;k++)plank(-4,-46+k*2,4,-44+k*2,2,regal);
  path(regal[4],[3,-41,8,-33,6,-26,19,-19],4);tuft(-23,6,bog);rose(20,7);
}
function rune(){
  shade(0,4,42,17,.81);dais(0,4,26,15);
  poly(ink,[-18,-6,-15,-77,1,-90,16,-76,18,-6]);
  poly(stone[3],[-16,-7,-14,-76,1,-88,15,-76,16,-7]);
  poly(stone[2],[6,-7,8,-79,15,-76,16,-7]);
  path(stone[5],[-15,-9,-13,-75,1,-87,15,-75]);
  path(bog[5],[0,-69,-7,-53,4,-47,-5,-33,1,-25,3,-32],2);
  path(bog[6],[-6,-54,2,-54,4,-60]);path(ink,[-15,-37,-10,-35,-6,-41]);
  tuft(-18,3,moss);rubble(10,5,8);rose(18,3);
}
function well(){
  shade(0,3,56,20,.74);
  for(let y=0;y>-31;y-=10)plate(0,y,35,16,stone);
  oval(0,-39,25,10,ink);oval(0,-37,22,8,bog[2]);line(-13,-36,12,-37,bog[4]);
  for(let x of [-31,31])plank(x,-27,x,-81,6);
  plank(-40,-77,40,-77,7);
  for(let n=-4;n<5;n++)plank(n*2,-81,n*2,-73,3,softGold);
  line(2,-78,2,-47,softGold[5],2);
  skull(31,-55);rubble(13,12,12);grass(-24,14,moss);
}
function wall(){
  shade(0,3,72,22,.76);
  for(let n=0;n<4;n++)for(let j=0;j<4-n%2;j++){
    if((n===2 && j===3)||(n===3 && j!==1))continue;
    stoneBlock(-53+j*27+n%2*14,-10-n*14,27,14,stone,rand()<.4);
  }
  for(let s of sides)rubble(s*42,5,16);
  tuft(0,4,bog);bush(-28,2,14,6,moss);bush(36,-29,10,5,moss);
}
function landscapes(){
  const grounds=[];
  for(let kind=0;kind<6;kind++){
    reseed(73281+kind*6631);surface(width,height);origin(width/2,height/2);
    floorLayer(kind);grounds.push(pixels());
  }
  surface(3*width,2*height);
  const atlas=pixels();
  for(let j=0;j<6;j++)for(let y=0;y<height;y++)
    grounds[j].copy(atlas,((floor(j/3)*height+y)*3+j%3)*width*4,y*width*4,(y+1)*width*4);
  save('WoodlandGrounds');
}
function objects(){
  reseed(23982791);surface(768,576);
  [post,altar,banner,column,bramble,willow,stump,cairn,()=>willow(true),rune,well,wall].forEach((draw,k)=>{
    origin(k%4*192+96,floor(k/4)*192+160);draw();
  });
  save('WoodlandObjects');
}
objects();
landscapes();
