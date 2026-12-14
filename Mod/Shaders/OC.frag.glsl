#version 450
layout(location=0) in vec2 local;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Body; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Link; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Motion; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Arc; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Origin; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Shock; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
const vec3 ruby=vec3(.82,.008,.114), pink=vec3(1.,.021,.247), coral=vec3(1.,.23,.116),
    amber=vec3(1.,.426,.099), frost=vec3(.88,.69,1.), pearl=vec3(1.,.9,.792),violet=vec3(.53,.082,.47);
const float tau=6.2831853;
float sat(float x){return clamp(x,0.,1.);}
float rise(float a,float b,float t){return smoothstep(a,b,t);}
float fall(float a,float b,float t){return 1.-rise(a,b,t);}
float g(float x,float w){x/=w;return exp(-x*x);}
vec2 turn(vec2 p,float a){return vec2(dot(p,vec2(cos(a),sin(a))),dot(p,vec2(-sin(a),cos(a))));}
float hash(vec2 p){
    vec3 q=fract(vec3(p.xyx)*vec3(.1031,.1013,.0973));
    q+=dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}
float noise(vec2 p){
    vec2 b=floor(p),f=fract(p);f=f*f*(3.-2.*f);
    return mix(mix(hash(b),hash(b+vec2(1,0)),f.x),mix(hash(b+vec2(0,1)),hash(b+1.),f.x),f.y);
}
float cloud(vec2 p){
    mat2 r=mat2(1.57,1.45,-1.45,1.57);
    return .52*noise(p)+.27*noise(r*p)+.14*noise(r*r*p)+.07*noise(r*r*r*p);
}
float px,t,seed,lock,stoke,mend,born,apart,health,hit,strike,load,flash,repair,opening,mode;
vec3 light=vec3(0.);float opacity=0.;
void glow(vec3 c){light+=c;opacity=max(opacity,sat(max(c.x,max(c.y,c.z))*.92));}
void paint(vec3 c,float k){light=mix(light,c,k);opacity=mix(opacity,1.,k);}
vec3 heat;
vec2 p,axis;
void tether(){
    vec2 a=u._Origin.xy,b=u._Body.xy+vec2(0.,.12);
    vec2 va=b-a;
    float span=max(.01,length(va));va/=span;
    vec2 q=local-a;
    float x=dot(q,va)/span,y=dot(q,vec2(-va.y,va.x));
    float amp=sin(x*3.14159)*min(.51,.089*span);
    float wave=amp*(.45*sin(5.8*x-2.6*t)+.49*cos(3.9*x+1.6*t));
    float front=rise(-.03,.20,u._Link.z);
    float taper=rise(-.002,.052,x)*fall(front-.05,front+.01,x);
    float ink=taper*(.62+stoke*.14+.29*flash);
    float flow=x*min(3.,span*.42)-1.27*t;
    for(int i=0;i<3;i++){
        float j=float(i);
        float d=y-wave-amp*(.23+.12*j)*sin(flow*3.86+2.08*j+x*3.);
        float knot=g(fract(flow-j*.32)-.52,.10);
        float w=.006+.009*knot+.28*px;
        glow(ink*(1.-.19*j)*((heat+pearl*1.09*knot)*g(d,w)+heat*.25*g(d,.057)+heat*.09*g(d,.14)));
    }
    float l=length(q);
    glow(front*(pink*.53*g(l,.195)+pearl*.95*g(l,.045)+heat*.41*g(y,.013+px*.25)*g(l,.32)));
}
// Each articulated plate has a swept outline, a ridge and separate
// reflecting facets. Compute the polish and faults in the plate's frame.
void plate(vec2 origin,vec2 extent,float angle,float sweep,float side,float id,float ridge,float shoulders,float inner){
    float jitter=hash(vec2(id,seed));
    float travel=apart*(.46+jitter*.58);
    vec2 dir=normalize(origin+vec2(side*.09,.035));
    vec2 eject=dir*travel*1.52+vec2(.13,1.13)*apart;
    if(mode<0.)eject.y-=2.33*t*t;
    else eject.y+=apart*.36*(jitter-.51);
    vec2 w=p-origin-eject;
    w.x*=side;
    w=turn(w,angle+travel*(jitter*4.+1.55));
    float h=.5-w.y/extent.y;
    if(h<-.08||h>1.08)return;
    float y=sat(h);
    float spine=sweep*((y-.46)*(y-.46)-.031)+ridge*(.38-y);
    float width=extent.x*(y<shoulders?y/shoulders:(1.-y)/(1.-shoulders));
    width*=1.+.18*y*(1.-y);
    width=mix(width,sqrt(max(0.,width*extent.x)),id<13.?.32:.05);
    float dx=w.x-spine;
    float edge=min(width-abs(dx),min(h,1.-h)*extent.y);
    if(edge<-.045)return;
    float bias=dx/max(width,.007);
    float crease=dx+width*(.19+.47*(y-.49));
    float face=rise(-.52*px,.52*px,crease);
    float f=.5+.5*sin(t*1.55+id*1.93);
    vec2 uv=vec2(w.x,w.y)+vec2(.361,1.23)*id;
    float grain=cloud(uv*14.7);
    float cut=fall(-.47*px,.47*px,(y-shoulders+.24*bias)*extent.y);
    float polish=g(y-.23-bias*.09+.12*f,.15)+.49*g(y-.62+.14*bias+.11*f,.037);
    float lightness=(.06+.22*(1.-y)+.14*grain)*(.41+.39*face+.20*cut);
    lightness+=polish*(.19+.19*cut)*(.13+.87*face);
    float reflection=(.67+.33*f)*(.52+.48*grain);
    vec3 c=vec3(.022,.011,.043)+vec3(.62,.405,.655)*lightness*reflection;
    c+=vec3(.24,.108,.23)*cut*face*(.24+polish*.74);
    c+=mix(ruby,amber,mend)*(.236+.46*stoke)*g(bias+.85,.55)*g(y-.54,.41);
    float crest=g(crease,.003+.25*px)*(.16+.56*cut+.27*f);
    c+=frost*crest*.48;
    float heatSide=rise(.05,.86,y+.49*(1.-face));
    vec3 rim=mix(frost*.92,heat*1.15,heatSide);
    rim+=pearl*(.85*g(y-shoulders,.061)+.75*g(y-.053,.081)+.8*g(y-.935,.062));
    float border=fall(.001,.012+.32*px,edge);
    c+=rim*(border*(.51+.27*f)+.21*g(edge,.03));
    c+=heat*(.17+stoke*.41)*g(edge,.043)*heatSide;
    float seam=abs(noise(uv*19.)-.58);
    float cracks=fall(.006,.038+px*1.2,seam)*rise(.42,.74,grain+.15);
    float scar=rise(.1,.87,1.-health);
    c+=cracks*(heat*1.05+pearl*.51)*(scar+.47*hit);
    float seal=g(y-(1.-fract(u._Link.w*1.32)),.059)*repair;
    c+=(pearl*.67+amber)*seal*(.19+border+.53*cracks);
    c+=heat*.29*hit;
    float cover=rise(-.51*px,.51*px,edge);
    paint(vec3(.018,.003,.021),rise(-.024,-.011,edge)*.87);
    paint(c,cover);
    glow(rim*g(edge,.022)*.16+heat*inner*.24*g(edge,.041)*heatSide);
}
void shell(){
    float air=.5+.5*sin(t*2.52+seed);
    float wide=.024*air+opening*.109-lock*.043+load*.068;
    for(int k=0;k<2;k++){
        float side=k==0?-1.:1.;
        float shift=wide+.019*sin(t*3.33+side);
        float hinge=.036*sin(t*2.52+side*1.97)+.18*strike*side*axis.x;
        float o=side*axis.x*strike;
        // Rear vanes, lower hooks, sloping pauldrons.
        plate(vec2(side*(.433+shift),.064+.035*opening),vec2(.102,.73),.18+.26*opening+hinge,-.55,side,2.+side,.083,.395,.62);
        plate(vec2(side*(.279+shift+.074*o),-.183-.05*opening),vec2(.136+.033*lock,.554),-.44-.23*opening-hinge,-.322,side,5.+side,.015,.38,.82);
        plate(vec2(side*(.384+shift+.067*o),.029+.061*opening),vec2(.148+.013*lock,.691),.338+.29*opening+hinge,-.495,side,8.+side,.108,.42,.94);
        plate(vec2(side*(.222+shift),.179+.086*opening),vec2(.102+.026*lock,.479),.976+.27*opening-hinge,-.443,side,11.+side,.04,.397,.77);
    }
    // Pointed chin and brow overlap the inner vanes.
    for(int k=0;k<2;k++){
        float s=k==0?-1.:1.;
        plate(vec2(s*(.102+.071*opening),-.276-.054*opening+.058*lock),vec2(.073+.048*lock,.455),-.447,-.158,s,13.+s*.22,.045,.382,.95);
    }
    plate(vec2(.0,-.343-.04*opening+.075*lock),vec2(.146+.041*lock,.394),0.,.0,1.,14.,.008,.304,.98);
    plate(vec2(.0,.33+.048*opening-.071*lock),vec2(.146+.052*lock,.408),0.,-.015,1.,15.,.008,.487,.95);
}
void sparks(vec2 site,float age,float gain,float phase){
    for(int i=0;i<19;i++){
        float n=float(i);
        float r=hash(vec2(phase,n)),a=n*2.4+phase;
        float k=age-.089*r;
        if(k<0.||k>1.08)continue;
        vec2 v=vec2(cos(a),sin(a))*(1.4+2.48*r)+vec2(0.,1.);
        vec2 pt=site-v*.33*(1.-exp(-k*3.3))+vec2(0.,.89*k*k);
        if(dot(pt,pt)>.03)continue;
        float w=.012+.28*px;
        vec2 d=turn(pt,a);
        glow(gain*fall(.16,.58+.36*r,k)*(heat*.46*g(length(d),.05)+(pearl+coral)*g(d.x,w+.071*exp(-k*6.))*g(d.y,w*.72)));
    }
}
void plasma(vec2 q,float power,float twist,float radius){
    vec2 v=turn(q,twist);v.y*=1.14;
    float phi=atan(v.y,v.x);
    float path=radius+.046*sin(phi*2.+t*3.)+.021*sin(phi*3.-t*4.);
    float d=length(v)-path;
    float tip=pow(.5+.5*cos(phi),3.);
    float line=g(d,.005+.22*px+.014*tip);
    glow(power*tip*((heat+.86*pearl*tip)*line+heat*.56*g(d,.068)+pink*.22*g(d,.16)));
}
void construct(){
    vec2 rel=local-u._Body.xy;
    bool dead=mode<0.;
    vec2 glide=u._Motion.xy;
    float speed=length(glide);
    float pulse=.5+.5*sin(3.14*t+seed);
    float riseIn=rise(.0,.67,t);
    float pop=g(t-.57,.103);
    float outburst=dead?g(t-.12,.114):pop;
    float body=dead?fall(.24,.69,t):rise(.1,.35,t);
    float soul=dead?fall(.10,.52,t):rise(.0,.18,t);
    float ring=dead?fall(.24,.97,t):rise(.0,.28,t);
    float lift=.166+.033*pulse+.025*stoke;
    if(!dead)lift*=riseIn;
    vec2 center=vec2(0.,lift)+glide*.055-u._Shock.xy*hit*.097;
    center+=axis*(.25*strike-.13*load);
    p=rel-center;
    vec2 floorPt=(rel+vec2(0.,.414))*vec2(1.,3.9);
    float floorR=length(floorPt);
    paint(vec3(.039,.009,.049),.63*ring*g(floorR,.49));
    float skirt=dead?.52+1.12*t:.46+.27*(1.-riseIn)+.03*pulse;
    glow(heat*ring*(.21*g(floorR,.6)+.26*g(floorR,.213)+(.23+.27*mend+.33*outburst)*g(floorR-skirt,.016+px*.5)));
    if(!dead&&t<.86){
        glow((pearl*.72+heat)*pop*(g(rel.x,.021+.34*px)*g(rel.y,.91)+g(length(rel),.39)));
    }
    float d=length(p);
    vec2 haze=p-vec2(.22,.79)*(dead?t:0.);
    vec2 uv=haze*3.82+vec2(seed,-t*2.11);
    float wind=cloud(uv+cloud(uv*.73+vec2(.78*t,0))*1.33);
    float smoke=rise(.34,.79,wind)*g(length(haze*vec2(1.,.89)),dead?.52+.61*t:.7);
    float veil=dead?fall(.32,1.6,t):soul*(.54+.39*stoke+flash*.38);
    paint(vec3(.146,.035,.147),smoke*veil*.87);
    glow(veil*smoke*(dead?mix(pink,violet,rise(.11,.64,t)):heat)*(.3+.4*g(wind-.6,.061)));
    glow(heat*soul*(.41+.17*pulse+outburst)*g(d,.639));
    // Molten inner face behind the hooked vanes.
    paint(vec3(.126,.015,.089),body*fall(.283,.34,d));
    glow(soul*(heat*g(d,.32)*(.84+.61*stoke+wind)+pearl*.39*g(d,.126)));
    float whirl=t*(1.8+1.82*stoke)+seed;
    plasma(p,soul*(.76+.38*stoke),whirl,.337);
    plasma(p,soul*.86,whirl+2.54,.361);
    if(!dead&&stoke>0.){
        plasma(p,stoke*.93,t*5.9,.618);
        plasma(p,stoke*.71,t*6.43+3.14,.709);
    }
    if(body>.01){
        vec3 under=light;float a=opacity;
        p=turn(p,-glide.x*.165-.085*axis.x*strike-.085*hit*u._Shock.x+.031*sin(seed+t*1.84));
        p.x+=glide.x*.12*p.y;
        shell();
        light=mix(under,light,body);opacity=mix(a,opacity,body);
    }
    // Negative space above the keel stays legible when the shell closes.
    float heart=(.083+.01*pulse+.023*stoke-.022*lock+.034*load+.022*flash);
    float star=.56+wind*.66+flash+strike+outburst;
    float rays=g(p.x,.008+.29*px)*g(p.y,.21)+g(p.y,.008+.29*px)*g(p.x,.23+.13*stoke);
    float ph=atan(p.y,p.x);
    float tooth=pow(.5+.5*sin(8.*ph+13.*wind+2.6*t),4.);
    float brite=g(d,heart+.064*tooth);
    for(int j=0;j<3;j++){
        vec2 halo=turn(p,float(j)*1.91+t*.58);
        float spine=halo.y+.115*(wind-.5)*rise(.0,.29,d)+.10*halo.x;
        glow(soul*(.38+.31*pulse)*g(halo.x,.21)*((pearl+heat)*g(spine,.008+px*.25)+pink*.46*g(spine,.061)));
    }
    glow(soul*star*(pearl*(brite*1.58+.71*rays)+pink*.41*g(d,.232)+heat*.67*g(d,.148)));
    glow(soul*heat*.63*flash*g(d,.57));
    if(!dead&&mend>0.){
        plasma(p,mend*(.62+.35*lock),-t*3.51,.60);
        plasma(p,mend*.88,3.14-t*3.51,.59);
        plasma(p,repair,-t*4.27,.462+.09*pulse);
    }
    if(dead){
        glow((heat+pearl)*outburst*(g(d,.24)+g(p.y,.009+.25*px)*g(p.x,.99)));
        sparks(p,t,1.12,6.);
        sparks(p,t-.06,.71,17.);
    }else{
        if(t<1.5)sparks(rel,t-.49,.81,8.);
        if(hit>.01)sparks(p-u._Shock.xy*.45,u._Motion.w,.86,3.);
        if(u._Arc.z<.78){
            float k=u._Arc.z;
            vec2 q=vec2(dot(p,axis),dot(p,vec2(-axis.y,axis.x)));
            float reach=rise(-.02,.114,k);
            float fade=fall(.111,.334,k)*rise(-.012,.052,k);
            for(int j=-1;j<=1;j++){
                float x=q.x/(.46+.87*reach);
                float tip=rise(.11,.45,x)*fall(.69,1.,x);
                float y=q.y-.46*sin(x*3.12+1.04-13.*k)*x-.26*float(j)*(.26+x*.74);
                glow(fade*tip*((pearl+.48*heat)*g(y,.011+.022*tip+.24*px)+pink*.77*g(y,.086)+ruby*.46*g(y,.161)));
            }
            sparks(p-axis*.73,k-.057,1.,5.);
        }
    }
}
void main(){
    px=clamp(fwidth(local.x),.001,.125);t=u._Body.z;seed=u._Arc.w;
    mode=u._Link.x;health=u._Body.w;
    lock=u._Link.y;
    flash=g(u._Link.z-.13,.164);
    mend=mode==1.?rise(0.,.24,u._Link.z):0.;
    stoke=mode==2.?rise(0.,.25,u._Link.z):0.;
    repair=mend*g(u._Link.w-.22,.211);
    hit=g(u._Motion.w-.039,.124);axis=u._Arc.xy;
    strike=g(u._Arc.z-.071,.109);load=u._Motion.z;
    apart=mode<0.?rise(-.04,.61,t):1.-rise(.078,.627,t);
    opening=stoke+.218*flash+.26*hit;
    heat=mix(pink,amber,.95*mend);
    if(u._Origin.z==0.)construct();else if(u._Origin.z==1.)tether();
    result=vec4(clamp(light/max(.001,opacity),0.,1.),sat(opacity));
}
