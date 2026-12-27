// Original pixel rigs. One 96x72 cell per action, each paw follows its own gait.
import {surface,save,origin,reseed,r,i,pal,poly,dot,oval,line,path,bush,tree,thorn,bark,grass,oak,fir,red,skull,mushrooms,limb,leaf} from './BakeCamp.mjs';
const palettes=['100e1a 1b1829 332e42 4c475c 645c6a 89787c bca69e d9b69b','100d1c 1a1627 283045 3c4c62 596e89 8b9db7 a1b2c3 c6d8cd','120c18 231625 432936 683844 8f514e b06e58 c98868 f3bf84','130c16 1e101c 442439 603547 904e5e c16d6a e59178 ffd496'].map(pal);
const blood=pal('3e1024 77132b ba2638 f15849 fca267 ffe0a2 fff7da');
function beast(role,f){
 const p=palettes[role], leap=f===9||f===10, low=f===2||f===3||f===8||f===11;
 const run=f>=4&&f<8, dead=f>=13, strain=role===2?3:role===1?-2:0;
 const y=[36,35,41,45,36,33,37,35,46,37,34,44,33,44,52,55][f]-strain;
 const rump=y+(low?-7:1), snout=y+(f===12?-9:low?4:4), x=leap?25:low?27:29;
 const leg=(rear,near)=>{
    let b=rear?60:37, h=rear?rump:y,phase=(f+(near?0:2)+(rear?1:0))%4;
    let t=run?[-10,-5,6,10][phase]:leap?(rear?16:-17):dead?(rear?10:-12):(near?-4:6);
    let foot=b+t,v=run?[66,60,64,66][phase]:leap?y+15+(near?2:0):dead?65:66;
    let knee=b+(rear?-6:4)+t*.28,k=h+(v-h)*.44, ankle=b+(rear?5:0)+t*.65;
    for(let q=0;q<3;q++){
      const c=p[q===0?0:near?q+1:q],d=2-q;
      line(b,h,knee,k,c,6+d*2);line(knee,k,ankle,v-8,c,4+d*2);
      line(ankle,v-8,foot,v-3,c,2+d*2);oval(foot-1,v-2,3+d,1+d,c);
    }
    if(near){
      path(p[5],[b-2,h,knee-2,k,ankle-1,v-9]);line(foot-2,v-3,foot+1,v-4,p[4]);
      for(let m=0;m<3;m++)dot(foot-5+m*2,v,p[6]);
    }
 };
 leg(0,0);leg(1,0);
 const end=run?Math.sin(f*1.57)*6:low?9:-4;
 for(let j=0;j<4;j++)path(p[j],[59,rump,73,rump-2-j,81,rump+3-j,88,rump+end-j],10-2*j);
 poly(p[3],[74,rump-4,93,rump+end-5,85,rump+end+3,81,rump+6]);
 for(let j=0;j<3;j++){
   oval(58,rump,12-j,10-j,p[j]);line(38,y-2,59,rump-2,p[j],20-2*j);oval(39,y,14-j,15+strain-j,p[j]);
 }
 leg(1,1);
 poly(p[3],[31,y-13,46,y-14,64,rump-10,70,rump-3,57,rump-6,47,y+2,35,y+6]);
 leg(0,1);
 reseed(91+role);
 for(let j=0;j<34;j++){
   let a=i(28,58),v=y+(rump-y)*(a-28)/30-i(6,13);
   let w=i(5,12),h=i(2,9)+(role===3?4:0);
   poly(p[1],[a,v,a+w,v-h,a+6,v+4]);
   line(a,v,a+w-2,v-h+2,p[j%3===0?6:4]);line(a,v+1,a+4,v-1,p[3]);
 }
 for(let j=0;j<5;j++)path(p[j%2?4:2],[43+j*4,y-7,47+j*4,y-3,45+j*4,y+3]);
 for(let j=0;j<13;j++){
    const a=25+j%4*3,b=y-7+Math.floor(j/4)*4;
    poly(p[j%3+1],[a,b-3,a+11,b+6,a+4,b+4,a+6,b+9,a,b+4]);
    line(a,b-3,a+6,b+2,p[4]);
 }
 const g=(...v)=>v.map((n,j)=>n+(j%2?snout:x));
 poly(p[0],g(-17,0,-10,-3,-6,-10,-8,-19,0,-15,7,-21,6,-9,12,1,5,9,-6,6,-13,9,-18,5));
 poly(p[4],g(-16,1,-10,-2,-5,-10,-6,-16,0,-11,6,-18,3,-8,8,-3,0,4,-12,5));
 poly(p[1],g(0,-10,4,-16,2,-8,10,-3,2,0,8,4,0,7,-6,5));
 let jaw=leap||f===8||f===12?6:1;
 poly(p[1],g(-16,5,-5,1,1,3,-8,8+jaw,-15,8+jaw));
 line(...g(-14,7+jaw,-4,4),blood[2],2);line(...g(-13,8+jaw,-5,6),p[5]);
 for(let j=0;j<4;j++)line(...g(-13+j*2,4,-13+j*2,5+(j===0?3:j%2)),blood[5]);
 path(p[6],g(-15,1,-10,0,-6,-4,-4,-6));
 line(...g(-16,2,-14,2),p[0],3);line(...g(-8,-2,0,-5),p[0],4);
 if(!dead){line(...g(-7,-2,-3,-3),blood[3],2);line(...g(-6,-2,-4,-3),blood[5]);dot(...g(-5,-2),blood[6]);}
 for(let q=0;q<=role%3;q++){
   let a=38+q*4,b=y-6+q;
   path(p[0],[a,b,a-3,b+6,a-1,b+5,a-4,b+11],3);
   path(blood[2],[a,b,a-3,b+6,a-1,b+5,a-4,b+11]);line(a,b,a-2,b+4,blood[3]);
 }
 // A thin upper edge catches the same cold light as the clearing.
 if(!dead){
   path(p[6],g(-6,-10,-7,-17,-3,-14));
   line(...g(2,-13,6,-19),p[5]);
   path(p[5],[54,rump-8,60,rump-10,66,rump-7,68,rump-4]);
   path(p[5],[72,rump-4,81,rump-3,88,rump+end-3]);
   for(let q=0;q<4;q++)line(33+q*3,y-13+q,38+q*3,y-16+q,p[5]);
   if(role===1){
     // Pale, swept-back hackles and a white-tipped tail on flankers.
     for(let j=0;j<4;j++)path(p[6],[32+j*4,y-12,37+j*4,y-13,43+j*4,y-17+j]);
     poly(p[6],[85,rump+end,93,rump+end-5,88,rump+end+1]);
   }
   if(role===2){
     // Broken hunting shafts in the brute's heavier shoulders.
     for(let j=0;j<2;j++){
       let a=44+j*9,b=y-9+j;
       line(a,b,a+9,b-14,p[0],3);line(a,b,a+9,b-14,wood[6]);
       path(wood[4],[a+8,b-14,a+12,b-15,a+9,b-10,a+6,b-10],2);
       line(a,b,a-2,b+5,blood[3],2);
     }
   }
 }
 if(leap){
   // Throw both forepaws forward below the muzzle on the two contact cells.
   for(let n=0;n<2;n++){
     const toe=f===9?5+n*10:11+n*8, v=y+17+n*5;
     const fore=[36+n*2,y+2,32+n*2,v-6,toe+8,v-2,toe,v];
     path(p[0],fore,8);path(p[n?3:2],fore,5);
     path(p[n?5:4],[36+n*2,y+2,31+n*2,v-8,toe+9,v-4,toe,v-2],1);
     oval(toe+1,v,5,3,p[1]);
     for(let m=0;m<3;m++)line(toe-1+m*2,v,toe-3+m*2,v+3,p[6]);
   }
 }
 if(role===3)for(let a=0;a<3;a++)path(blood[4],[38+a*6,y-14,42+a*6,y-22,45+a*6,y-24],2);
}
surface(96*16,72*4);
for(let n=0;n<4;n++)for(let f=0;f<16;f++){origin(f*96,n*72);beast(n,f)}
save('BriarBeasts','Enemies');
surface(1024,512);
for(let n=0;n<8;n++){
 origin(n%4*256,Math.floor(n/4)*256);reseed(871+n*417);
 const p=n%3===1?fir:oak;
 if(n<4){
   tree(128,222,1.03,n%2);
   for(let j=0;j<13;j++) bush(i(52,196),i(41,94),i(14,39),i(9,21),p);
   for(let j=0;j<6;j++)bush(i(85,171),211,i(8,23),i(5,12),p);
   mushrooms(103,219);
 }else{
   for(let j=0;j<22;j++)grass(i(37,207),i(192,220),p);
   for(let j=0;j<8;j++)bush(i(47,205),i(170,205),i(13,33),i(8,22),p);
   for(let j=0;j<6;j++)thorn(i(70,160),208,i(66,195),i(135,186),2,bark);
   if(n%2)mushrooms(126,219);
 }
}
save('Thicket');
// Five bargains, their silhouettes readable before the prompt appears.
import {plank,stud,tin,wood,gold,shade} from './BakeCamp.mjs';
surface(96*5,96);
for(let n=0;n<5;n++){
 origin(n*96,0);reseed(78+n);shade(48,75,39,12);
 for(let j=0;j<12;j++)grass(i(16,73),i(68,81),fir);
 const taper=(x,y)=>{
   line(x,y,x,y-10,tin[0],7); line(x,y-1,x,y-10,tin[5],4);
   line(x-1,y-1,x-1,y-10,tin[7]); oval(x,y-14,3,5,blood[3]);oval(x,y-14,1,3,blood[6])
 };
 if(n===0){
   plank(44,73,51,14,9);plank(27,29,72,35,8);stud(49,31);
   for(let j=0;j<8;j++)oval(i(25,62),i(69,74),i(5,12),i(3,6),tin[i(1,3)]);
   skull(47,53);path(blood[2],[58,36,55,53,57,64],6);line(55,39,54,49,blood[4]);
 }else if(n===1){
   for(let x of [24,72])plank(x,64,x,18,6);plank(18,20,78,20,6);line(48,20,48,52,wood[5],2);
   for(let j=0;j<3;j++){
     oval(48,67-j*9,32,11,tin[1]);oval(48,64-j*9,32,11,tin[3+j%2]);
     for(let t=21+j%2*8;t<=76;t+=14)line(t,72-j*9,t,63-j*9,tin[1],2);
   }
   oval(48,44,31,10,tin[5]);oval(48,44,26,8,tin[0]);oval(48,46,25,6,blood[1]);oval(46,46,13,2,blood[3]);
 }else if(n===2){
   for(let k=0;k<2;k++){oval(48,48,25-k*4,27-k*4,k?wood[4]:wood[0]);oval(48,49,23-k*4,25-k*4,wood[1]);}
   for(let j=0;j<8;j++){oval(48,72-j*3,21+j,6,wood[1]);oval(48,70-j*3,21+j,5,wood[5]);}
   for(let x=28;x<=68;x+=7)line(x,54,x,74,wood[2],2);
   oval(48,47,28,8,blood[3]);poly(blood[2],[23,46,58,46,45,71,30,65]);path(tin[7],[27,55,43,66,53,53],2);
 }else if(n===3){
   for(let y of [74,68,62,56,50,44])plank(22,y,74,y,7,tin);
   skull(48,39);for(let x of [25,33,65,71])taper(x,44);
   path(blood[4],[48,54,53,60,48,66,43,60,48,54]);
 }else{
   plank(27,74,69,74,7);plank(48,71,48,13,6,gold);plank(19,26,77,20,4,gold);stud(48,23);
   for(let x of [22,74]){
      let y=x===22?56:50;
      path(gold[4],[x-13,y,x,y-30,x+13,y]);oval(x,y,14,5,gold[4]);line(x-12,y-2,x+12,y-2,gold[6],2);
   }
 }
 mushrooms(25,79);taper(69,79);
}
save('Bargains');
