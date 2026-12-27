// Rebuild the transparent 8 x 8 motion atlas with node and @napi-rs/canvas 0.1.100.
// Each cel is drawn from joints in camera space. (148,234) is the ground pivot.
const {createCanvas}=require('@napi-rs/canvas');
const fs=require('node:fs'),path=require('node:path');
const atlas=createCanvas(2048,2048), out=atlas.getContext('2d');
const {sin,cos,PI,hypot,atan2,sqrt}=Math, tau=PI*2;
const base='#1a1220',warm='#ffd48c',red='#f04126';
let g;
function poly(fill,pts,edge=null,w=1){
  g.beginPath();g.moveTo(...pts[0]);for(let i=1;i<pts.length;i++)g.lineTo(...pts[i]);
  if(fill){g.closePath();g.fillStyle=fill;g.fill()}
  if(edge){g.strokeStyle=edge;g.lineWidth=w;g.stroke()}
}
function stroke(c,w,...pts){poly(null,pts,c,w)}
function oval(x,y,rx,ry,c,rot=0){
  g.beginPath();g.ellipse(x,y,rx,ry,rot,0,tau);g.fillStyle=c;g.fill();
}
function grad(l,r,colors){
  const p=g.createLinearGradient(l,0,r,0);
  colors.forEach((c,i)=>p.addColorStop(i/(colors.length-1),c));return p
}
function local(x,y,a,draw){g.save();g.translate(x,y);g.rotate(a);draw();g.restore()}
function link(a,b,top,bottom,colors,sleeve=false){
  const dx=b[0]-a[0],dy=b[1]-a[1],l=hypot(dx,dy);
  local(...a,-atan2(dx,dy),()=>{
    const m=(top+bottom)*.5;
    poly(grad(-m,m,colors),[[-top*.84,-4],[top*.8,-4],[top,5],[m*.97,l*.45],[m*.86,l*.54],[m,l*.68],[bottom*.9,l-3],[bottom,l+1],[bottom*.5,l+5],[-bottom*.62,l+5],[-bottom,l+2],[-m*.96,l*.72],[-m*.72,l*.63],[-m,l*.41],[-top,3]],base,1.4);
    poly('#150f2288',[[-m*.94,l*.42],[m*.4,l*.67],[-m*.75,l*.58]]);
    poly('#1c142656',[[m*.92,l*.68],[-m*.35,l*.88],[m*.9,l*.75]]);
    stroke(sleeve?'#f59a37':'#8d6854',1.1,[m*.87,3],[m*.81,l*.43]);
    stroke('#211727ad',1.2,[-bottom,l-3],[0,l-1],[bottom*.94,l-4]);
  })
}
function boot(x,y,kick,side){
  local(x,y,-kick*.44,()=>{
    poly('#402220',[[-6,-14],[6,-14],[7,-4],[12+side*2,-1],[14+side*2,4],[13,6],[-6,6],[-8,3]],base,1.5);
    poly('#955126',[[-4,-13],[5,-13],[5,-4],[9,-1],[2,-2],[-3,-6]]);
    stroke('#d48a49',1.4,[5,-12],[6,-5],[11,-1]);
    stroke('#18101e',2,[-7,4],[13,4]);
    if(kick>.2){
      oval(0,0,7,4+8*kick,'#1c151f');
      for(let j=-1;j<=1;j++) stroke('#634038',1,[-5,j*4],[-1,1+j*4],[4,j*4]);
    }
  })
}
const pants=['#231d2c','#3c3040','#352d3b','#241c29','#765345'];
const shell=['#572419','#ab400d','#d7600b','#a13f0b','#ee8b28'];
function leg(side,hip,run,phase,crouch,reach){
  // Forward from the camera into the scene. Contact lasts 40% of the gait.
  const cycle=(phase+(side>0?.5:0))%1, swing=Math.max(0,(cycle-.4)/.6);
  const z=cycle<.4 ? 32-64*cycle/.4 : -32*cos(swing*PI);
  const lift=sin(swing*PI);
  const x=side*(13-7*run) + run*(z*.80-2)-crouch*2;
  const y=-6-run*(lift*(34+13*cos(PI*swing))+.22*z+7);
  const ankle=[x,y-9];
  const dx=x-hip[0],dy=y-9-hip[1],d=hypot(dx,dy);
  const kneeBend=sqrt(Math.max(0,46*46-d*d*.25))*(.14+run*.69+crouch*.42);
  const knee=[(hip[0]+x)/2+kneeBend*dy/d+side*(1+4*crouch),
    (hip[1]+y-9)/2-kneeBend*dx/d-reach];
  boot(x,y,run*lift,side);
  link(knee,ankle,10,7,pants);link(hip,knee,12,9.6,pants);
  stroke('#c48351',.8,[hip[0]+9,hip[1]+6],[knee[0]+8,knee[1]-4]);
}
function arm(side,shoulder,reach,crouch,run,phase){
  const swing=sin(phase*tau+1.3)*side;
  const a=.16+(side===1?reach*2.04:reach*.17) + (side===1?.58:.87)*crouch;
  const b= -.22+(side===1?reach*2.46:.15*reach)+crouch*(side===1?.48:.33);
  const elbow=[shoulder[0]+side*32*sin(a)*(1-run)+run*(swing*20+side*11-5),shoulder[1]+32*(cos(a)*(1-run)+run*(.78-.23*swing*swing))];
  const hand=[elbow[0]+side*30*sin(b)*(1-run)+run*(10+11*swing+side*4),elbow[1]+30*(cos(b)*(1-run)+run*(-.31-.67*swing))];
  link(shoulder,elbow,10.6,8.8,shell,true);
  oval(...hand,6.6,8.4,'#301822',-.4*side);
  if(reach>.45&&side===1){
    oval(...hand,5,7,'#f9ac62',.84);
    stroke(warm,2,[hand[0]-2,hand[1]],[hand[0]-1,hand[1]-6]);
    for(let i=0;i<4;i++)stroke(warm,1.7,[hand[0]+1+i,hand[1]-i],[hand[0]+7+2*i,hand[1]-3-i]);
  }
  link(elbow,hand,9,6.5,shell,true);
}
function head(t,r){
  g.save();g.translate(1+3*r,-93);g.rotate(.1+.21*r);
  oval(0,1,14,17,'#643524');oval(14,2,3,5,'#cc7843');
  poly('#d6894c',[[10,1],[15,0],[15,5],[12,10],[7,10]]);
  const pts=[];
  for(let i=0;i<68;i++){
    const a=i/68*tau, p=i%2?-.8:1.1+1.7*sin(i*371)+1.2*sin(t+i*13);
    pts.push([cos(a)*(16+p)-(i%2?0:2.6),sin(a)*(16.3+p)-3]);
  }
  poly(grad(-17,17,['#160f1b','#251921','#130e19','#3c2626']),pts,'#211320',1);
  for(let i=0;i<7;i++){
    const x=i*4-12;
    stroke('#472528',1,[x+4,-14],[x,-9],[x-2,-3]);
  }
  stroke('#fcac54',1.3,[-3,-19],[4,-20],[12,-16],[15,-11],[18,-8]);
  stroke('#c77542',1,[3,-14],[8,-15],[13,-11]);g.restore()
}
function scarf(t,speed){
  // A travelling wave with a fixed knot, two tails and a loose frayed end.
  for(let k=1;k>=0;k--){
    const top=[],bottom=[];
    for(let i=0;i<=34;i++){
      const q=i/34,x=-9-(103+k*16)*q;
      const y=-72+speed*12*q+q*((k?9:22)-speed*6)+q*(11*sin(t-7*q+1.5*k)+5*sin(t*2-13*q)) +2*k;
      const w=(k?4:6.8)*(1-.42*q)+q*sin(t-9*q);
      top.push([x,y-w]);bottom.push([x-(i===34?5:0),y+w]);
    }
    poly(grad(-134,-4,['#c82a13','#89101b','#e52e18','#700f16']),top.concat([...bottom].reverse()),'#68151c',1);
    stroke('#ff6330',1.3,...top.slice(3,30));
    stroke('#7d1119',1.5,...bottom.slice(12,34));
    stroke(red,1.7,top[33],[top[34][0]-9,top[34][1]-2]);
  }
}
function body(t,reach,crouch,run,phase){
  const step=cos(tau*phase),bob=run*4*cos(2*tau*phase);
  const hipX=2*reach-9*crouch-4*run,hipY=-102+20*crouch-run*1.5+bob;
  const tilt=.06*reach+.36*crouch+run*(.31+.04*step);
  const waist=[hipX,hipY];
  for(const side of [-1,1])leg(side,[hipX+side*11,hipY+3],run,phase,crouch,reach);
  local(...waist,tilt,()=>{
    g.translate(0,1.25*sin(t)-2*reach);
    arm(1,[23,-59],reach,crouch,run,phase);
    // Hooded shell and hem.
    poly(grad(-29,28,['#702414','#e26a0b','#9f2a0c','#f29829']),
       [[-17,-72],[15,-72],[28,-63],[24,-35],[27,-8],[24,3],[11,7],[-19,6],[-26,2],[-24,-26],[-27,-59]],base,1.6);
    stroke('#6f2317',2,[-25,-3],[-6,1],[16,-2],[25,-6]);
    arm(-1,[-22,-59],reach,crouch,run,phase);
    head(t,reach+run);
    poly('#c9580f',[[-23,-68],[0,-80],[21,-69],[9,-55],[-5,-47]],'#56201b',1.2);
    local(-4*reach-5*run,1.2*bob,run*.055*step,()=>{
      // Pack, top flap, leather seams, buckles and pocket.
      for(const d of [-1,1])stroke('#2a161f',4,[19*d,-64],[14*d,-46],[22*d,-16]);
      poly(grad(-22,22,['#2a161b','#50322a','#362121','#25191d','#6a3b23']),
        [[-17,-56],[-10,-59],[13,-59],[18,-54],[20,-18],[17,-10],[5,-8],[-16,-9],[-21,-14]],'#130f18',2);
      poly('#54332a',[[-19,-52],[-16,-57],[15,-57],[19,-53],[16,-38],[5,-35],[-16,-37]],'#21141b',1.3);
      stroke('#975633',1.1,[-17,-55],[-6,-57],[15,-56],[18,-48]);
      poly('#362023',[[-13,-30],[12,-30],[14,-15],[-14,-14]],'#160f17',1.5);
      stroke('#78432c',1,[-12,-28],[12,-28]);
      for(const d of [-1,1]){
        stroke('#1a131b',4,[10*d,-52],[11*d,-29]);
        stroke('#c18145',2,[10*d-1.5,-35],[10*d+1.5,-35]);
      }
      oval(-1,-45,2.1,2.4,'#bb7749');
    });
    scarf(t,run);
    poly('#b72017',[[-18,-78],[-5,-81],[13,-79],[19,-73],[11,-69],[-4,-68],[-21,-71]],'#600f1a',1);
    stroke('#ff5b2b',1.6,[-15,-76],[1,-79],[14,-76]);
  });
}
function effects(id){
  const white='#fff';
  if(id===56){
    g.beginPath();g.moveTo(55,187);g.bezierCurveTo(42,114,95,42,220,27);
    g.quadraticCurveTo(211,80,173,113);g.lineTo(192,109);
    g.quadraticCurveTo(147,189,55,187);g.strokeStyle=white;g.lineWidth=10;g.stroke();
    stroke(white,10,[28,225],[178,70]);
  }
  if(id===57){
    for(const side of [-1,1]){
      g.beginPath();g.ellipse(128+side*38,130,49,81,side*.45,0,tau);g.strokeStyle=white;g.lineWidth=11;g.stroke();
      oval(128+side*69,130-side*59,16,16,white);
    }
  }
  if(id===58){
    g.beginPath();g.moveTo(124,25);g.bezierCurveTo(55,25,8,115,54,184);g.bezierCurveTo(106,255,213,220,228,144);g.bezierCurveTo(174,174,102,118,124,25);
    g.strokeStyle=white;g.lineWidth=11;g.stroke();
    stroke(white,10,[178,49],[178,93]);stroke(white,10,[156,71],[200,71]);
  }
  if(id===59){
    g.drawImage(atlas,0,0,256,256,0,0,256,256);
    g.globalCompositeOperation='source-in';g.fillStyle=white;g.fillRect(0,0,256,256);
  }
  if(id===60){g.fillStyle=white;g.fillRect(0,0,256,256)}
  if(id===61){
    const p=g.createRadialGradient(128,128,0,128,128,125);
    for(const [k,a] of [[0,1],[.1,.83],[.24,.5],[.43,.25],[.7,.06],[1,0]]) p.addColorStop(k,'rgba(255,255,255,'+a+')');
    g.fillStyle=p;g.fillRect(0,0,256,256)
  }
  if(id===62){
    g.translate(128,128);
    for(let i=0;i<4;i++){g.beginPath();g.moveTo(0,0);g.lineTo(0,-124);g.quadraticCurveTo(8,-10,106,0);g.fillStyle=white;g.fill();g.rotate(PI/2)}
  }
  if(id===63)oval(128,128,122,122,white);
}
for(let f=0;f<64;f++){
  const tile=createCanvas(256,256);g=tile.getContext('2d');g.lineJoin='round';g.lineCap='round';
  if(f>=56)effects(f);
  else{
    g.translate(148,234);
    if(f<16)body(tau*f/16,0,0,0,0);
    else if(f<28)body((f-16)*.21,(f-16)/11,0,0,0);
    else if(f<36)body((f-28)*.24,0,(f-28)/7,0,0);
    else body(tau*(f-36)/20,0,0,1,(f-36)/20);
  }
  out.drawImage(tile,f%8*256,Math.floor(f/8)*256);
}
fs.writeFileSync(path.resolve(__dirname,'../Assets/Resources/JourneyAtlas.png'),atlas.toBuffer('image/png'));
