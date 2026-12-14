#version 450
layout(location=0) in vec2 local;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Clock; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Bed; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell0; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell1; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell2; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell3; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell4; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell5; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell6; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell7; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell8; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell9; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell10; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell11; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell12; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell13; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell14; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell15; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell16; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell17; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell18; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Cell19; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
float sat(float v){return clamp(v,0.,1.);}
float rise(float a,float b,float v){return smoothstep(a,b,v);}
float fall(float a,float b,float v){return 1.-rise(a,b,v);}
float g(float x,float s){x/=s;return exp(-x*x);}
float hash(vec2 p){
    vec3 q=fract(vec3(p.xyx)*vec3(.1031,.1013,.0973));
    q+=dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}
float noise(vec2 p){
    vec2 b=floor(p),f=fract(p);
    f=f*f*(3.-2.*f);
    return mix(mix(hash(b),hash(b+vec2(1,0)),f.x),mix(hash(b+vec2(0,1)),hash(b+1.),f.x),f.y);
}
float cloud(vec2 p){
    mat2 r=mat2(1.72,1.21,-1.21,1.72);
    return .52*noise(p)+.271*noise(r*p)+.14*noise(r*r*p)+.069*noise(r*r*r*p);
}
vec3 ink=vec3(0.);
float alpha=0.;
void paint(vec3 rgb,float a){
    ink=mix(ink,rgb,a);alpha=mix(alpha,1.,a);
}
void add(vec3 rgb){
    ink+=rgb;
    alpha=max(alpha,sat(max(rgb.r,max(rgb.g,rgb.b))));
}
const vec3 rose=vec3(1.,.248,.19),lava=vec3(1.,.48,.335),pearl=vec3(1.,.885,.786);
const vec3 lilac=vec3(.695,.496,.872),ice=vec3(.802,.788,.955);
vec2 p;
float t,key,px,fade;
// Filter the union, never the tiles individually. Shared edges sum to
// one. Only the outside and the player's negative spaces lose opacity.
// Weight hard ground with the same kernel. Its grain changes at
// the soil/paving boundary, but the glass and fracture seeds do not.
vec2 pairCover(vec2 q,vec4 pair){
    vec2 tag=fract(pair.xz);
    pair.xz-=tag;
    vec4 a=clamp((.98-abs(q.xyxy-pair))/.96,0.,1.);
    vec2 w=a.xz*a.yw;
    return vec2(w.x+w.y,4.*dot(w,tag));
}
vec2 coverage(vec2 q){
    return pairCover(q,u._Cell0)+
           pairCover(q,u._Cell1)+
           pairCover(q,u._Cell2)+
           pairCover(q,u._Cell3)+
           pairCover(q,u._Cell4)+
           pairCover(q,u._Cell5)+
           pairCover(q,u._Cell6)+
           pairCover(q,u._Cell7)+
           pairCover(q,u._Cell8)+
           pairCover(q,u._Cell9)+
           pairCover(q,u._Cell10)+
           pairCover(q,u._Cell11)+
           pairCover(q,u._Cell12)+
           pairCover(q,u._Cell13)+
           pairCover(q,u._Cell14)+
           pairCover(q,u._Cell15)+
           pairCover(q,u._Cell16)+
           pairCover(q,u._Cell17)+
           pairCover(q,u._Cell18)+
           pairCover(q,u._Cell19);
}
// Broken facets share one set of stress lines. The gap between nearest
// seeds is the crack. Its width is filtered to survive at colony zoom.
vec4 fracture(vec2 q){
    vec2 u0=floor(q),d=fract(q);
    float best=8.,next=8.,id=0.,normal=0.;
    for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
        vec2 o=vec2(float(i),float(j));
        vec2 r=o+.15+.70*vec2(hash(u0+o),hash(u0+o+vec2(9.2,2.1)))-d;
        float w=dot(r,r);
        if(w<best){next=best;best=w;id=hash(u0+o+17.);normal=r.y;}
        else next=min(w,next);
    }
    return vec4(.5*(next-best),id,normal,best);
}

// Exposed hot glass cools at different rates inside a single reflection.
// No skirt, side plane, perimeter lamp, drop shadow or raised highlights.
void main(){
    p=local-u._Bed.xy;
    key=u._Clock.y;
    t=u._Clock.x; fade=t-25.;
    px=clamp(fwidth(p.x),.002,.085);
    vec2 bed=coverage(p);
    float raw=bed.x;
    if(raw<.004){result=vec4(0.);return;}
    vec2 grain=vec2(cloud(p*3.32+key),cloud(p*3.63+19.+key))-.5;
    float ash=noise(local*21.+key);
    vec2 drift=vec2(noise(local*1.73),noise(local*1.94-7.2))-.5;
    float hard=sat(bed.y/max(.016,raw));
    float soft=1.-hard;
    vec2 uv=mat2(.838,-.38,.395,1.127)*p+key*4.1;
    vec4 f=fracture(uv+grain*.097+drift*.135);
    float r=f.x;
    float spot=cloud(.89*p+key);
    // Grit, sintered grains and bent secondary faults break up the
    // transition. The interior and a clear lane's centre stay unambiguous.
    float apron=1.-rise(.68,.99,raw);
    float gritMask=noise(local*10.3+grain*.52+key);
    vec4 small=fracture(uv*3.34+.37*grain);
    float path=g(small.x,.027+.34*px);
    float eaten=(small.y-.5)*.246+.185*(gritMask-.5)+.114*(ash-.5);
    float temper=raw+apron*((.18+.185*soft)*grain.x+.20*drift.x+eaten*(.72+.43*soft)+.115*(f.y-.5));
    float gate=rise(.06,.39,raw);
    float fused=rise(.265,.797,temper);
    float film=mix(fused,rise(.407,.622,temper),.49)*gate;
    float pool=rise(.095,.559,temper)*rise(.057,.41,raw);
    float fringe=rise(.025,.38,raw)*fall(.46,.88,raw);
    float porous=fringe*rise(.19,.74,.38+1.07*grain.y+.77*eaten+.47*path);
    film=max(film,rise(.71,.95,raw)*.98);
    
    float side=sat((length(p-u._Bed.zw)-u._Clock.z)/u._Clock.w);
    float delay=.305*side+.097*f.y+.09*grain.x;
    float age=t-delay;
    float heat=g(age-.144,.178)+.49*g(age-.29,.405);
    float cooling=exp(-1.78*max(0.,age-.24));
    float open=rise(-.086,.201,age);
    float back=fade+.27*side+.22*grain.x+.245*(spot-.4)+.18*(1.-film);
    float release=rise(.04,.66,back);
    float hold=open*(1.-release);
    // At the transition to bare ground, retain soil grain or the actual
    // paving seam with alpha. It is the game map behind these pixels.
    float density=sat(.82-.054*hard+.074*grain.y+.081*(ash-.5)+.052*f.y-.12*fringe);
    float grit=.041*grain.y+.024*(ash-.5);
    vec3 substrate=vec3(.032,.021,.046)+vec3(.056,.053,.081)*f.y+grit;
    substrate+=vec3(.062,.027,.049)*rise(.43,.75,spot);
    // A cool, raking reflection breaks and rotates a little across each
    // crack. Its slow internal drift is independent of the heat front.
    float slope=.431+.093*(f.y-.5);
    float flow=p.y-slope*p.x+.064*grain.y+.06*sin(p.x*2.4+key)+.34*f.y;
    float sheen=cloud(vec2(p.x*.811+key,flow*3.26)+vec2(-.049*t,.062*t));
    float sweep=.5+.5*sin(flow*3.74+key+.315*t);
    float glass=rise(.31,.79,sheen+.155*(sweep-.56)+.089*f.z);
    float flash=g(sheen+.16*sweep-.877,.085)*(.41+.55*sweep);
    vec3 spec=vec3(.177,.181,.267)*glass*glass+ice*.282*flash;
    spec+=vec3(.12,.136,.18)*g(sheen-.716,.028)*glass*sweep;
    // Reflections settle into the field before reaching its perimeter.
    // At the front, dull plum gives way to the colour of the actual map.
    vec3 surface=substrate+spec*(.09+.91*rise(.29,.81,temper));
    surface+=vec3(.071,.031,.018)*fringe*(.41+.59*soft);
    float web=g(r,.005+.269*px);
    float edge=g(r,.021+.45*px);
    float radiant=g(r,.061);
    float fleck=rise(.48,.74,noise(2.35*p+key)+.193*grain.x+.074*sin(t+f.y*8.));
    float fine=rise(.36,.65,f.w)*g(r,.018);
    float reserve=1.-.55*rise(1.,24.89,age);
    float hot=hold*(.026+.754*reserve*fleck*fleck+.76*cooling+heat);
    float shock=g(age-.081,.107)+.38*g(back-.289,.162);
    // Black fractures collect light on one face. A second, smaller
    // network only appears near the branch points and cooling front.
    float glint=rise(-.2,.33,f.z)*(.43+.55*glass);
    surface*=1.-.52*edge;
    surface+=ice*.205*glint*g(r-.014,.006+.29*px);
    surface+=rose*heat*(.162+.141*fleck)+lava*.07*shock;
    // A partial burn into the existing material, not a constant
    // outline. Leave windows onto the paving joints and soil grains.
    float charred=rise(.18,.69,temper+.48*grain.x+.085*(ash-.5));
    float bond=fringe*(.07+.22*soft+.16*gritMask)*(.29+.71*charred)+porous*.23;
    vec3 kiln=vec3(.102,.046,.055)+vec3(.064,.033,.012)*(ash-.22);
    paint(kiln,hold*bond);
    paint(surface,hold*film*density);
    float hair=path*fringe*gate*(.31+.69*spot)*(.27+.73*rise(.27,.73,temper+.53*grain.y));
    paint(vec3(.031,.012,.025),hold*sat(.49*hair+.29*edge*fringe));
    float rimHeat=(.42+.45*spot)*hair*(.13*fleck+.3*heat+.12*cooling);
    add(hold*(rose*rimHeat+ice*.09*porous*path));
    float branches=g(small.x,.012+.39*px)*(.33+.67*f.y)*rise(.26,.76,spot+.51*grain.x);
    float border=rise(.081,.46,temper)*fall(.35,.76,temper)*gate;
    vec3 vein=rose*(web*.787+.211*edge+.073*radiant)+pearl*(web*web*.266+.232*fine);
    float ember=rise(-.11,.36,back)*fall(.38,1.49,back);
    add(pool*vein*(hot+ember*(.078+.39*fleck)));
    add((rose*.818+lava*.252)*(shock*pool*(.13+.61*web)+branches*(.51*hot+.22*ember)*(film*radiant+border*(.07+.64*g(r,.147)+.32*charred*fleck))));
    add(pool*hold*reserve*rose*.124*g(r,.12)*fleck);
    // Only the last, exposed tips thread into the adjoining ground.
    float wick=rise(.018,.31,raw)*fall(.32,.69,raw)*rise(.25,.69,spot+.25*grain.y);
    add(hold*wick*web*(.14+.43*fleck+.28*heat)*rose);
    // Localised vapour from dissipation, constrained by the same mask
    // as the cast. No connecting streaks between distinct patches.
    float steam=rise(-.055,.23,back)*fall(.53,1.47,back)+.58*g(age-.222,.286);
    if(steam>.001){
        vec2 q=vec2(p.x*.95,(p.y-.41*p.x)*1.65)-vec2(.32,.61)*t;
        float a=cloud(q+cloud(q*1.59+.29*t)*1.1);
        float b=cloud(q*1.27+vec2(.35*t,-.28*t));
        float strand=g(a+.29*b-.765,.052)*rise(.29,.72,b);
        float mist=rise(.47,.859,a)*(.392+.447*b);
        add(pool*steam*lilac*(.56*mist+.245*strand));
    }
    result=vec4(clamp(ink/max(alpha,.001),0.,1.),sat(alpha));
}

