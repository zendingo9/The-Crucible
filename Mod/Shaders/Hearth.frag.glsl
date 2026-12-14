#version 450
layout(location=0) in vec2 local;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Phase; // @default = vec4(1.0,0.0,0.0,0.0)
    vec4 _State; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
const float pi=3.14159265;
const vec3 brass=vec3(1.,.32,.054),sun=vec3(1.,.744,.381), linen=vec3(1.,.886,.69);
const vec3 pearl=vec3(1.,.43,.521);
const vec3 rose=vec3(1.,.021,.153), orchid=vec3(.516,.069,.727);
float sat(float v){return clamp(v,0.,1.);}
float up(float a,float b,float v){return smoothstep(a,b,v);}
float fall(float a,float b,float v){return 1.-up(a,b,v);}
float g(float v,float w){float x=v/max(w,.0001);return exp(-x*x);}
float hash(vec2 p){
    vec3 h=fract(p.xyx*vec3(.1031,.103,.0973));
    h+=dot(h,h.yzx+33.33);
    return fract((h.x+h.y)*h.z);
}
float noise(vec2 p){
    vec2 b=floor(p),h=fract(p);
    h=h*h*(3.-2.*h);
    return mix(mix(hash(b),hash(b+vec2(1,0)),h.x),
               mix(hash(b+vec2(0,1)),hash(b+1.),h.x),h.y);
}
float fb(vec2 p){
    mat2 m=mat2(1.91,1.17,-1.17,1.91);
    return .552*noise(p)+.263*noise(m*p)+.125*noise(m*m*p)+.060*noise(m*m*m*p);
}
float t,seed,heat,chill,effort,fade,melt,appear,lit,beat,px,state;
vec2 p,b;
vec3 light,dye,bloom;
float alpha;
void solid(vec3 rgb,float cover){
    float a=sat(cover);
    dye=mix(dye,rgb,a);
    alpha=mix(alpha,1.,a);
    light*=1.-a;
}
// Build a weighted footprint before the rising point, leaving most of
// the floor visible. This is reflected colour, never room illumination.
void foot(){
    vec2 q=p*vec2(1.,3.49);
    float r=length(q);
    float open=up(0.,.57,t)*fall(.5,1.43,fade);
    float size=.552+.020*beat+.092*(1.-up(0.,.75,t))-.31*melt;
    float rim=r-size;
    float gleam=.43+.30*cos(3.*atan(q.y,q.x+.0001)+.52*t+seed);
    vec3 ground=mix(vec3(1.,.205,.049),rose,.22+.72*chill);
    ground=mix(ground,orchid,.64*chill);
    float br=(.47+.43*heat+.11*chill)*open;
    light+=ground*open*(.32*g(r,.45)+.103*g(r,.72))*fall(.68,.91,r);
    light+=br*gleam*(ground*(g(rim,.086)*.58+g(rim,.026)*1.69)+sun*g(rim,.012+.42*px));
    light+=open*br*(ground*.41*g(p.x,.29)*g(p.y,.16)+sun*.83*g(p.x,.087)*g(p.y,.093));
    light+=ground*open*g(p.x,.056)*g(p.y,.205)*.39;
    light+=open*sun*g(p.y,.013+px*.42)*g(p.x,.447)*.21;
}
// A short, tapered flame with an S-shaped spine over the glass. Its
// two advection speeds are steady even during changes of thermostat.
void plume(){
    float y=p.y-b.y-.211;
    float h=.733+.073*heat+.038*chill;
    float z=sat(y/h);
    float opacity=up(-.11,.163,y)*fall(.51,1.05,z);
    if(opacity<.001)return;
    float arc=sin(6.1*z-.49*t+seed);
    float side=.72-1.58*chill;
    float bend=.103*arc+.058*sin(7.44*z+.398*t+seed*1.85);
    // The tip folds over before it reaches the top of the setting.
    float x=p.x-b.x-(.22+.68*z)*bend-side*z*(.31-.12*cos(6.28*z));
    vec2 uv=vec2(3.81*x,3.77*y);
    float updraft=fb(uv-vec2(.0,.497*t)+seed)-.5;
    float down=fb(uv+vec2(.0,.397*t)-seed)-.5;
    float r=x+.189*mix(updraft,down,chill);
    float width=.143+.045*chill-.053*z;
    float a=opacity*lit*(1.03+.31*effort);
    vec3 tip=mix(rose,vec3(1.,.27,.027),heat);
    tip=mix(tip,vec3(.624,.113,.872),chill);
    light+=tip*g(r,width*1.37)*a*.68;
    for(int i=0;i<3;i++){
        float j=float(i);
        float curve=sin(6.4*z+.42*arc-.78*t+2.24*j);
        float d=r-(.095-.045*z)*curve;
        float f=(.87-.245*j)*a*(.79+.20*curve);
        light+=f*tip*(.78*g(d,.064)+1.38*g(d,.016+.33*px));
        light+=f*mix(pearl,linen,heat)*g(d,.012+.21*px)*fall(.24,.85,z);
    }
}
// Two fine currents belong to the shoulders of the cradle. Each is
// strongest at the equator and disappears behind the glass as it closes.
void fold(){
    if(effort<.001)return;
    vec2 q=p-b;
    float handed=sign(q.x);
    q.x=abs(q.x);
    vec2 u=q*vec2(1.,1.34);
    float a=atan(u.y,max(.0001,u.x));
    float v=sat((a+.96)/2.04);
    float envelope=up(-1.06,-.54,a)*fall(.55,1.13,a);
    float w=.301+.351*pow(sat(1.-1.3*a*a),2.9);
    w+=.036*sin(3.5*a+.78*t+handed*1.51)*envelope;
    float r=length(u)-w;
    float f=effort*lit*envelope;
    vec3 hue=mix(vec3(1.,.268,.043),vec3(.567,.092,.954),chill);
    light+=f*.233*hue*g(r,.106);
    for(int i=0;i<2;i++){
        float j=float(i);
        float filament=r-.046*sin(a*5.3+.58*t+3.02*j+seed);
        float phase=v*6.283+handed*.93+seed+j*1.21;
        float wave=.5+.5*mix(cos(phase-1.46*t),cos(phase+1.19*t),chill);
        float a1=f*(.21+.71*wave)*(.9-.28*j);
        light+=a1*hue*(.59*g(filament,.066)+1.26*g(filament,.013+.32*px));
        light+=a1*mix(linen,pearl,chill)*.54*g(wave-1.,.17)*g(filament,.009+.18*px);
    }
}
// Hammered bands meet in a hanging point. The far leaf turns behind
// the sphere while its polished inner edge catches a moving sliver of light.
void arm(float side,float front){
    float y=p.y-.043;
    float v=sat(y/1.34);
    if(y<-.07 || y>1.42) return;
    float width=pow(max(0.,sin(pi*pow(v,1.42))),1.49);
    float curve=.783*width+.033*side*sin(10.1*v)*width;
    float x=p.x*side-curve;
    float wave=sin(v*5.8+t*.65+side*1.87+seed);
    float a=lit*up(-.028,.07,y)*fall(1.19,1.38,y);
    float turn=up(.64,.70,v);
    a*=front>.5?1.-turn:turn;
    float slope=1.+1.02*g(v-.37,.22)+.29*g(v-.8,.14);
    float d=x/slope;
    float w=.009+.049*g(v-.29,.21)+.022*g(v-.795,.077);
    float sigma=d/w;
    vec3 gilt=mix(brass,vec3(.738,.039,.27),.25+.6*chill);
    vec3 metal=mix(vec3(.114,.016,.047),vec3(.842,.294,.121),sat(.49-.49*sigma));
    float cover=fall(w-px*.33,w+px*.55,abs(d));
    solid(metal,a*cover);
    float facet=g(d+w*.62,.007+.34*px);
    float gleam=.49+.45*wave;
    float edge=g(d-w*.48,.006+px*.31);
    light+=a*(.47+.53*gleam)*(gilt*.68*g(d,.049)+mix(sun,vec3(.99,.394,.66),.84*chill)*(1.27*facet+.42*edge));
    // A narrow return fold catches the light as it turns past the core.
    float leaf=d+.079*sin(v*7.5+.16*side);
    light+=a*gilt*up(.15,.31,v)*fall(.42,.68,v)*(.79*g(leaf,.008+px*.33)+.25*g(leaf,.043));
    light+=a*rose*(.177+.13*heat)*g(d,.112);
    light+=a*linen*facet*g(wave-.84,.19)*1.66;
}
// A spherical cell pattern gives the floating core a crust of black
// glass with hot hairline fractures. The facets remain fixed to the orb.
void glass(){
    vec2 q=p-b;
    float r=length(q),size=.361-.028*melt;
    if(r>.678)return;
    float dz=sqrt(sat(1.-dot(q,q)/(size*size)));
    vec2 uv=mat2(4.6,2.77,-2.77,4.6)*q+vec2(.11,.24)*dz+seed;
    uv+=.143*vec2(fb(uv*3.11),fb(uv*3.15+7.))- .074;
    uv+=(1.-dz)*q*1.36;
    vec2 cell=floor(uv);
    float first=8.,second=8.,key=0.;
    for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
        vec2 e=cell+vec2(float(i),float(j));
        vec2 shift=vec2(hash(e),hash(e+vec2(56.,8.)));
        float d=length(e+.063+.874*shift-uv);
        if(d<first){second=first;first=d;key=shift.x;}
        else second=min(d,second);
    }
    float a=lit*fall(size-px*.43,size+px*.46,r);
    float rim=r-size;
    float hot=sat(.305-.71*q.y+.34*heat-.195*chill+.064*beat+.14*(key-.5));
    float facet=key*(.45+.53*dz);
    vec3 crust=vec3(.043,.008,.052)+vec3(.083,.034,.082)*facet;
    crust+=vec3(.14,.04,.113)*g(length(q-vec2(-.113,.18)),.097);
    solid(crust,a);
    float gap=second-first;
    float line=g(gap,.069+.035*heat+.43*px);
    float narrow=g(gap,.024+.025*heat+.21*px);
    light+=a*hot*(mix(rose,brass,heat*.37)*(.83*line+.29*g(gap,.22))+sun*narrow*.82);
    float crown=up(.08,.34,abs(q.y))*(.62+.28*beat);
    light+=lit*(bloom*(.61+crown)*g(rim,.072)+pearl*(.36+1.59*crown)*g(rim,.013+px*.36));
    light+=a*(hot+1.76*crown)*mix(rose,brass,.28*heat)*g(rim,.108)*.32;
}
void tie(){
    vec2 q=p-vec2(0.,.347);
    float k=abs(q.x)+.63*abs(q.y);
    float a=up(.14,.52,t)*fall(.06,.56,fade);
    solid(vec3(.283,.059,.059),a*fall(.083,.105,k));
    light+=a*(sun*g(k-.083,.012+.33*px)+rose*.38*g(k-.094,.061));
    light+=a*(g(q.x,.022)*g(q.y,.203)*sun+.53*g(q.x,.054)*g(q.y,.231)*brass);
    light+=a*(g(q.y,.015+.24*px)*g(q.x,.18)*linen+g(length(q),.075)*sun*1.28);
}
// Lift only a few fine sparks along the inside of the bowed rim.
void cinders(){
    for(int i=0;i<9;i++){
        float j=float(i);
        float s=mod(j,2.)*2.-1.;
        float k=hash(vec2(j+1.,seed));
        float v=fract(k+t*(.076+.062*k));
        float envelope=sin(pi*v);
        vec2 q=p-vec2(s*(.28+.384*envelope),.30+v*1.05);
        float dotSize=.011+.007*k+.22*px;
        light+=lit*envelope*mix(sun,vec3(.715,.116,1.),chill)*g(length(q),dotSize)*(.38+.34*effort);
    }
}
// Residue contracts in the middle of the old silhouette. It never grows
// into the tile beyond the top of the cap, even as the setting dissolves.
void part(){
    if(fade<=0.)return;
    float v=sat(fade/1.88);
    float f=up(.015,.28,v)*fall(.42,.992,v);
    vec2 q=p-vec2(.039*sin(5.*v),.50+.46*v);
    float a=fb(q*vec2(3.42,2.71)-vec2(.0,1.21*fade)+seed)-.5;
    float d=q.x-.131*sin(q.y*6.4-4.2*v)-.311*a;
    light+=f*g(q.y,.43)*orchid*(.53*g(d,.27)+.93*g(d,.053)+.45*g(d,.018+.21*px));
    for(int i=0;i<12;i++){
        float k=hash(vec2(float(i)+1.,seed+41.));
        float z=fract(k*51.);
        vec2 at=vec2((k-.5)*(1.23-.89*v),.23+.86*z+.34*v);
        light+=f*mix(rose,orchid,v)*g(length(p-at),.016+.013*k+.23*px)*(.38+.63*k);
    }
}
void main(){
    // Fixed proportions and a low point keep the glass on the tile
    // centre. Taper every layer before it reaches the edge of the quad.
    p=(local+vec2(0.,.356))/.516;
    t=u._Phase.x;seed=u._Phase.z*6.28;state=u._Phase.y;fade=u._Phase.w;
    heat=max(0.,state);chill=max(0.,-state);effort=abs(state);
    beat=sin(.89*t+seed);
    px=clamp(fwidth(p.x),.003,.068);
    melt=up(0.,.81,fade);
    appear=up(.09,.85,t);
    lit=appear*(1.-melt);
    b=vec2(.013*sin(.69*t+seed),.659+.029*beat-.26*(1.-appear)+.124*melt);
    light=vec3(0.);dye=vec3(0.);alpha=0.;
    bloom=mix(mix(rose,brass,.73*heat),vec3(.791,.032,.33),.67*chill);
    foot();
    if(abs(p.x)<1.64){
        light+=lit*bloom*(.196+.08*heat)*g(length(p-b),.567)*fall(.51,.934,length(p-b));
        arm(-1.,0.);arm(1.,0.);
        plume();fold();cinders();glass();
        arm(-1.,1.);arm(1.,1.);
        tie();
    }
    part();
    vec3 color=1.-exp(-max(vec3(0.),light));
    vec3 rgb=dye*alpha*(1.-color)+color;
    alpha=max(alpha,max(color.r,max(color.g,color.b)));
    float dim=mix(1.,.59,u._State.x);
    // Only the faintest penumbra reaches the last few pixels. The
    // round falloff keeps the corner of the tile from reading as a box.
    vec2 r=local*local;
    float border=fall(.392,.496,sqrt(sqrt(dot(r,r))));
    result=vec4(clamp(rgb/max(.001,alpha),0.,1.),alpha*dim*border);
}
