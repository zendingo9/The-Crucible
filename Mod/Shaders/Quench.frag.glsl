#version 450
layout(location=0) in vec2 ground;
layout(location=1) in float visible;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Sink; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Hand; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Feed0; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Feed1; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Feed2; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Feed3; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Feed4; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Feed5; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Feed6; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Feed7; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Feed8; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Feed9; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
const vec3 rose=vec3(1.,.017,.139), carmine=vec3(.88,.012,.056), hot=vec3(1.,.50,.48);
const vec3 gold=vec3(1.,.255,.042), white=vec3(1.,.82,.72), iris=vec3(.55,.037,.67);
const float PI=3.14159265;
float sat(float x){return clamp(x,0.,1.);}
float g(float x,float w){float a=x/max(.0001,w);return exp(-a*a);}
float rise(float lo,float hi,float v){return smoothstep(lo,hi,v);}
float fall(float lo,float hi,float v){return 1.-rise(lo,hi,v);}
float hash(vec2 x){
    vec3 h=fract(x.xyx*vec3(.1031,.103,.0973));
    h+=dot(h,h.yzx+33.33);
    return fract((h.x+h.y)*h.z);
}
float noise(vec2 x){
    vec2 p=floor(x),f=fract(x);f=f*f*(3.-2.*f);
    return mix(mix(hash(p),hash(p+vec2(1,0)),f.x),
               mix(hash(p+vec2(0,1)),hash(p+1.),f.x),f.y);
}
float fb(vec2 p){
    mat2 r=mat2(1.72,1.26,-1.26,1.72);
    return .537*noise(p)+.267*noise(r*p)+.133*noise(r*r*p)+.063*noise(r*r*r*p);
}
float tick,t,seed,opening,draw,load,collapse,radius,r,ang,billow,lace,grain,dust;
vec2 p,lift;
vec3 light,base;
float alpha;
void soot(vec3 dye,float w){
    w=sat(w);
    base=mix(base,dye,w);
    alpha=mix(alpha,1.,w);
}

// The tether has two bows with different travel times. Its leading end
// meets the ground focus first, then the much fainter counterthread winds in.
void caster(){
    vec2 h=u._Hand.xy-u._Sink.xy-lift;
    float L=length(h);
    if(tick>111.||u._Hand.w<.5)return;
    vec2 q=p-h;
    float rr=length(q*vec2(1.,1.19)), phi=atan(q.y,q.x+.0001);
    float curve=rr-1.012;
    float arc=(.54+.46*cos(3.*phi-1.3*t+1.7))*.73+.12;
    float power=rise(0.,9.,tick)*fall(88.,109.,tick);
    light+=power*arc*(rose*(.45*g(curve,.17)+1.65*g(curve,.039))+white*.66*g(curve,.015));
    if(L<1.6)return;
    vec2 dir=-h/L;
    float s=dot(q,dir),v=dot(q,vec2(-dir.y,dir.x));
    float x=s/L;
    if(x<-.10||x>1.1||abs(v)>3.)return;
    float span=sat((L-.8)/8.);
    float mid=sin(PI*sat(x));
    float launch=rise(.18,.56,s)*fall(L-.15,L+.11,s);
    float life=launch*rise(x*19.,x*19.+7.,tick)*fall(80.+x*17.,98.+x*12.,tick);
    float bend=span*(1.19*sin(4.73*x-.51+.12*sin(t*4.))+.29*sin(7.*x-1.72*t))*mid;
    float dy=v-bend;
    light+=life*rose*.31*g(dy,.38);
    for(int i=0;i<3;i++){
        float z=float(i),w=.5+.5*cos(13.*x-t*7.+z*2.4);
        float ribbon=dy-span*mid*(.167+z*.142)*sin(z*2.+5.9*x-t*3.)+.14*mid*(noise(vec2(5.*x-3.*t,z))-.5);
        float flick=(.45+.69*w)*(1.-.23*z);
        light+=life*flick*(rose*(.48*g(ribbon,.127)+1.54*g(ribbon,.043))
          +hot*g(ribbon,.022)*(.9+w)+white*g(ribbon,.012)*w);
    }
    float star=length(vec2(s-.56,v));
    light+=power*(rose*1.2*g(star,.38)+white*2.7*g(star,.102)
       +hot*.76*g(v,.018)*g(s-.56,.61));
}

// Coordinates follow the individual fire. The rising part folds down
// into the channel, and substructure travels toward decreasing distance.
void strand(vec4 feed,float index){
    if(feed.w<.5)return;
    vec2 f=feed.xy-lift;
    float dist=length(f);
    float k=hash(vec2(index,seed));
    vec2 axis=dist>.2?f/dist:vec2(cos(6.28*k),sin(6.28*k));
    vec2 side=vec2(-axis.y,axis.x);
    float start=4.+k*12.;
    float end=68.-7.*length(feed.xy);
    float reach=fall(end-7.,99.-6.*dist+6.*k,tick);
    float l=max(dist,1.26);
    float x=dot(p,axis)/l;
    float h=sat(x);
    float w=sin(h*PI);
    float breadth=sat(feed.z*.74+.17);
    float air=rise(start+7.*(1.-h),start+24.-6.*h,tick);
    if(tick<103.&&x>-.17&&x<1.38){
        float phase=h*5.7+4.3*t+6.*k;
        float turn=(.43+.47*k)*min(1.,l*.49);
        float fold=w*(turn+.19*sin(phase)+.22*sin(3.1*h+2.7*t+11.*k));
        float curl=.17*axis.x*h*h*reach;
        float d=dot(p,side)-fold-curl;
        
        float flow=air*rise(-.05,.20,x)*fall(reach-.17,reach+.18,x)*draw;
        float rough=d-(.37*billow+.112*lace)*(.28+.82*w);
        float wave=.5+.5*cos(9.*x+9.*t+5.*k+billow*3.);
        float mass=(.59+.57*breadth)*(.76+.36*wave);
        float width=.11+.25*w+.11*h*breadth;
        float brush=flow*g(rough,width*1.96)*mass;
        soot(vec3(.056,.001,.043),brush*.78);
        vec3 ember=mix(rose,gold,rise(.47,1.,h)*reach*fall(42.,84.,tick));
        light+=brush*ember*(.063+.23*rise(-.09,.19,lace));
        light+=flow*mass*ember*.44*g(rough,width*.64);
        // Hot edge across a turbulent sheet and a softer returning edge.
        float line=rough-.113*sin(phase+.54)*w-.059*lace;
        float other=d+.44*w*sin(4.*h+3.1*t+k*8.)+.16*billow;
        light+=flow*mass*(.57+.52*wave)*(
             ember*1.55*g(line,.054+.032*w)+hot*(.52+.63*wave)*g(line,.025+.012*w)
            +rose*.83*g(other,.064)+hot*.41*g(other,.019));
        float thread=abs(rough+.27*w-.12*grain-.10*lace);
        light+=flow*wave*ember*.98*g(thread,.023);
        // Motions along the folds convey transport even at colony zoom.
        for(int j=0;j<3;j++){
            float z=float(j);
            float pos=1.-fract(.78*t+z*.333+k);
            float track=other+(z-1.)*.26*w;
            float bead=g(x-pos,.024+.012*w)*g(track,.034)*rise(.03,.24,pos);
            light+=flow*bead*(hot+ember)*2.;
        }
    }
    // Fragments of the old flame turn toward the sink just as its
    // corresponding native fire shrinks. Do not make a duplicate blaze.
    vec2 q=p-f;
    float lick=air*fall(end-13.,end+11.,tick)*breadth;
    float height=q.y+.06;
    if(lick>0.&&height>-.38&&height<2.16){
        float d=q.x+.25*axis.x*height+.58*billow+.26*lace-.11*height;
        float core=g(d,.45-.16*height)*rise(-.34,.03,height)*fall(.03,1.61+billow,height);
        light+=lick*(gold*.94+rose*.44)*core*(.75+1.5*g(d-.16,.06));
        float lip=g(d+.24*sin(4.*height+2.*t),.046);
        light+=lick*lip*gold*rise(.05,.45,height)*fall(.21,1.6+billow,height);
    }
}

// Break the afterimage into soft billows at the actual burn sites.
// Pool the densities first to avoid glowing white over a dense wildfire.
float stain,cloud;
void vapour(vec4 src){
    if(src.w<.5)return;
    vec2 q=p-src.xy;
    float age=sat((tick-40.)/205.);
    stain=max(stain,g(length(q),.99+.29*src.z));
    q-=vec2(.50,1.21)*age;
    q.x-=q.y*.32+.51*billow;
    cloud=max(cloud,g(length(q*vec2(.94,.62)),.75+.35*age));
}
void residue(){
    float fade=fall(131.,244.,tick);
    float cool=rise(56.,104.,tick);
    float ash=rise(44.,92.,tick)*fade*rise(.15,.79,stain+.47*grain+.35*dust);
    soot(vec3(.079,.037,.082),.70*ash);
    // Eroded veins remain in map space. Their brightness alone decays.
    vec2 h=p*vec2(1.13,1.64)+vec2(.55*grain,.87*dust);
    float splits=abs(noise(h*.78+seed)+.18*dust-.51);
    float veins=g(splits,.021)+.14*g(splits,.135);
    float broken=rise(.024,.26,grain+.43*dust);
    float heat=ash*broken*fall(99.,167.,tick);
    light+=heat*(rose*veins*.99+gold*g(splits,.010)*.69);
    light+=heat*rose*.18;
    // A filament of purple moves with the air, leaving dark ground visible.
    float whorl=fb(p*vec2(1.21,.71)-vec2(.46,1.17)*t+billow*1.85+seed);
    float mist=rise(42.,105.,tick)*fade*cloud;
    float plume=rise(4.,32.,tick)*fall(56.,104.,tick)*cloud;
    float steam=rise(.24,.82,whorl+.29*billow+.37*lace);
    soot(vec3(.104,.021,.074),plume*steam*.93);
    light+=plume*steam*carmine*.13;
    float contour=whorl+.45*lace+.39*billow;
    float haze=mist*rise(.091,.77,contour);
    soot(vec3(.123,.066,.163),haze*.75);
    light+=haze*mix(rose,vec3(.52,.185,.66),cool)*(.22+.48*rise(.48,.88,contour)+.22*g(contour-.54,.045));
    vec2 cell=p*3.32+seed;
    vec2 site=floor(cell);
    vec2 local=fract(cell)-.5;
    float coin=hash(site);
    float life=rise(38.,87.,tick)*fall(129.+39.*coin,210.+24.*coin,tick);
    float prick=g(length(local),.091)+.142*g(length(local),.32);
    light+=stain*life*prick*rise(.79,.96,coin)*(rose+.52*gold)*(.74+.55*cos(t*8.+coin*60.));
}
void throat(){
    float strength=opening*draw;
    // Taper the smoke toward a moving tip and pull embers down its
    // winding spine, keeping the basin distinctly cooler than flame.
    vec2 head=p;
    head.x-=.42*head.y+.37*sin(2.09*head.y-1.73*t+seed)+.39*billow+.18*lace;
    float veil=rise(.08,.89,p.y)*fall(1.57,3.17+1.5*load,p.y);
    float dark=g(head.x,.76+.42*load)*veil*strength;
    soot(vec3(.057,.019,.076),dark*rise(-.24,.16,billow+.56*lace));
    light+=dark*carmine*rise(-.02,.26,billow+lace)*.44;
    light+=rose*veil*strength*(.46*g(head.x,.096)+.62*g(head.x+.14*lace,.038))*rise(-.24,.094,billow);
    float plumeSize=1.5+load*2.2;
    for(int j=0;j<16;j++){
        float k=hash(vec2(float(j),seed));
        float a=k*6.28;
        float dx=fract(k*21.+1.-t*(.57+.26*k));
        float s=dx*plumeSize;
        vec2 xy=p-vec2(cos(a+.41*s),sin(a+.41*s))*s;
        float ember=g(length(xy*vec2(1.,.76)),.022+.022*k);
        light+=strength*ember*rise(0.,.27,dx)*fall(.78,1.,dx)*gold*1.78;
    }
    float band=1.1*load+.81;
    float spine=ang*5.+1.71*r+2.81*t+.88*sin(3.*ang-1.47*t+2.*r)+2.43*billow+.48*lace;
    float blade=pow(.5+.5*cos(spine),4.);
    float wd=g(r,band+.63);
    float pressure=wd*strength;
    soot(vec3(.078,.009,.052),pressure*.92*(.85+.55*billow));
    light+=pressure*rose*(.064+.18*blade+.09*lace);
    float corona=g(r-radius,.54+.42*load);
    light+=strength*(rose*(.42*corona+.70*blade*corona)+hot*.27*pow(blade,3.)*corona);
    float rim=r-radius-.062*billow-.036*lace;
    light+=strength*(rose*2.51*g(rim,.087)+hot*2.1*g(rim,.032))*(.36+.64*blade+.22*sin(ang*7.-t*6.));
    // Each streamline advects pulses inward. Compression shortens and
    // sharpens them just before the core cuts off.
    float wisp=cos(ang*7.+sin(ang*4.+r*2.-t)+r*1.86+2.*t+1.48*billow);
    float flash=rise(62.,92.,tick)*fall(92.,102.,tick);
    light+=strength*g(wisp,.14)*g(r-radius,.62)*(.73*rose+hot*.24)*(1.+flash);
    light+=flash*(g(p.y,.022)*g(p.x,1.82)+g(p.x,.021)*g(p.y,1.26))*hot;
    light+=g(tick-96.,3.4)*(white*2.7*g(r,.21)+rose*1.32*g(r,.66));
    float disc=rise(0.,11.,tick)*fall(93.,98.,tick)*fall(-.047,.011,rim);
    vec3 inner=vec3(.031,.006,.052)+rose*(.26+.09*sin(3.*ang+4.*t))*g(rim,.108)
         +vec3(.093,.006,.039)*rise(.51,.88,grain+.47);
    soot(inner,disc);
    light*=1.-disc;
}
void main(){
    tick=u._Sink.z;t=tick/60.;seed=u._Sink.w;
    p=ground-u._Sink.xy;r=length(p);ang=atan(p.y,p.x+.00001);
    light=vec3(0.);alpha=0.;base=vec3(0.);
    opening=rise(2.,21.,tick);draw=fall(86.,99.,tick);
    load=rise(0.,9.,u._Hand.z);collapse=fall(77.,97.,tick);
    radius=(.292+.128*load+.13*rise(10.,69.,tick))*(.22+.78*opening)*collapse;
    stain=0.;cloud=0.;
    // A single stack can otherwise obscure the entire sink. Suspend it
    // over that stack, leaving the burn trace anchored to the actual cell.
    lift=u._Hand.z<1.5 && length(u._Feed0.xy)<.2 ?
        vec2(.22,1.19)*rise(0.,19.,tick) : vec2(0.);
    if(r<7.25){
        // During extraction noise moves up the gradient of distance. Once
        // the last heat folds in, replace that flow with rising eddies.
        vec2 drift=mix(p/(r+.41)*2.3*t,vec2(-.49,-1.33)*t,rise(67.,114.,tick));
        vec2 q=p+drift+seed;
        billow=fb(1.27*q+.73*noise(q*.71))-.5;
        lace=fb(q*4.13+1.86*billow)-.5;
        grain=fb(1.76*p+seed)-.5;
        dust=fb(5.1*p+2.2*grain)-.5;
        vapour(u._Feed0);
        vapour(u._Feed1);
        vapour(u._Feed2);
        vapour(u._Feed3);
        vapour(u._Feed4);
        vapour(u._Feed5);
        vapour(u._Feed6);
        vapour(u._Feed7);
        vapour(u._Feed8);
        vapour(u._Feed9);
        residue();
        p-=lift;
        if(tick<103.){
            strand(u._Feed0,0.);
            strand(u._Feed1,1.);
            strand(u._Feed2,2.);
            strand(u._Feed3,3.);
            strand(u._Feed4,4.);
            strand(u._Feed5,5.);
            strand(u._Feed6,6.);
            strand(u._Feed7,7.);
            strand(u._Feed8,8.);
            strand(u._Feed9,9.);
        }
        p+=lift;
        float edge=fall(5.48,6.93,r);
        light*=edge;alpha*=edge;base*=edge;
    }
    p-=lift;r=length(p);ang=atan(p.y,p.x+.00001);
    caster();
    if(tick<110.&&r<5.5)throat();
    vec3 color=1.-exp(-max(light,vec3(0.)));
    vec3 rgb=base*(1.-color)+color;
    alpha=max(alpha,max(color.r,max(color.g,color.b)));
    result=vec4(clamp(rgb/max(.001,alpha),0.,1.),alpha*visible);
}
