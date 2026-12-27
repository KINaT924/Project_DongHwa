// node Tools/BakeGrowthBox.mjs — cache and spent chest, 32 px per unit.
import {pal,wood,gold,red,ink,surface,save,origin,shade,line,path,poly,dot,oval,plank,stud,reseed} from './BakeCamp.mjs';
const jade=pal('0e141c 13292e 1d4342 286252 4e9469 80c884 b8f6ad efffcc');
surface(192,96);reseed(12854);
origin(48,70);shade(0,4,34,13,.83);
for(const s of [-1,1]) plank(s*16,3,s*16,8,5,wood);
poly(ink,[-22,6,-24,-19,-20,-31,-14,-36,14,-36,20,-31,24,-19,22,6]);
poly(wood[2],[-20,4,-21,-19,-17,-30,-14,-33,14,-33,18,-30,21,-19,20,4]);
for(let y=-15;y<4;y+=5){
  line(-19,y,19,y,wood[5]);line(-19,y+1,19,y+1,wood[4]);line(-19,y+3,19,y+3,wood[1]);
  for(const s of [-1,1])line(s*7,y+2,s*11,y+2,wood[3]);
}
for(let y=-33;y<-18;y++){
  const w=15+Math.min(5,Math.floor((y+33)*.58));
  line(-w,y,w,y,red[y<-28 ? 6:y<-24 ? 5:4]);
}
line(-14,-33,14,-33,gold[6]);line(-16,-31,16,-31,gold[5]);
line(-18,-27,18,-27,red[3]);line(-19,-26,19,-26,red[6]);
line(-21,-20,21,-20,ink,3);line(-21,-20,21,-20,gold[6]);
line(-21,-18,21,-18,gold[4]);line(-19,2,19,2,gold[3]);
for(const s of [-1,1]){
  for(let d=-2;d<=2;d++){
    const c=[ink,gold[6],gold[4],gold[3],ink][d+2];
    path(c,[s*11+d,-34,s*16+d,-23,s*16+d,4]);
  }
  stud(s*16,-11,gold);stud(s*16,-22,gold);
  line(s*20,-12,s*20,3,gold[4],2);line(s*19,3,s*12,3,gold[5],2);
  // Leaf engraving around the green stone.
  poly(ink,[s*3,-13,s*7,-21,s*13,-23,s*10,-16,s*4,-11]);
  path(gold[5],[s*4,-15,s*8,-20,s*11,-21]);
  path(gold[4],[s*4,-13,s*9,-16,s*11,-19]);
}
for(const [r,c] of [[9,ink],[8,gold[4]],[7,gold[6]],[6,jade[1]],[5,jade[4]],[3,jade[6]]])
  poly(c,[0,-17-r,-r+2,-17,0,-16+r,r-2,-17]);
line(-1,-19,-1,-16,jade[7]);dot(0,-18,jade[7]);
for(const [x,y] of [[-17,-27],[8,-22],[0,-34]]){
  line(x-2,y,x+2,y,gold[6]);line(x,y-3,x,y+3,gold[6]);dot(x,y,gold[7]);
}
origin(144,70);shade(0,4,34,13,.62);
plank(-17,-6,16,-8,4,wood);plank(2,-3,21,6,5,wood);plank(-21,2,1,6,5,wood);
plank(-21,-4,-17,6,3,gold);plank(14,-11,18,-3,3,gold);
poly(ink,[-8,-3,-2,-12,6,-7,0,0]);path(red[3],[-6,-4,-1,-10,4,-7],3);
for(const [x,y] of [[-24,8],[10,10],[-12,-13],[24,-6],[3,5]]){
  oval(x,y,2,1,wood[2]);dot(x,y-1,gold[4]);
}
save('GrowthBox');
