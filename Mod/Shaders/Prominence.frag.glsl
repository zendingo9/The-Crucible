#version 450
layout(location=0) in vec2 ground;
layout(location=1) in float visible;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Stage;   // @default = vec4(0.0,0.0,60.0,0.0)
    vec4 _Segment; // @default = vec4(1.0,0.0,20.0,0.0)
    vec4 _HitA;    // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _HitB;    // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _HitC;    // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _HitD;    // @default = vec4(0.0,0.0,0.0,0.0)
} u;
const vec3 rose=vec3(1.,.023,.231), pink=vec3(1.,.21,.48);
const vec3 red=vec3(1.,.024,.011), gold=vec3(1.,.293,.029);
const vec3 sun=vec3(1.,.79,.59), violet=vec3(.61,.044,.59);
const float pi=3.14159265;
float sat(float k){return clamp(k,0.,1.);}
float sq(float k){return k*k;}
float g(float d,float w){return exp(-sq(d/max(w,.0001)));}
float hash(vec2 x){
    vec3 a=fract(x.xyx*vec3(.1031,.103,.0973));
    a+=dot(a,a.yzx+33.33);
    return fract((a.x+a.y)*a.z);
}
float n(vec2 x){
    vec2 p=floor(x),f=fract(x);
    f=f*f*(3.-2.*f);
    return mix(mix(hash(p),hash(p+vec2(1,0)),f.x),
               mix(hash(p+vec2(0,1)),hash(p+1.),f.x),f.y);
}
float fb(vec2 p){
    mat2 r=mat2(1.63,1.22,-1.22,1.63);
    return .534*n(p)+.266*n(r*p)+.134*n(r*r*p)+.066*n(r*r*r*p);
}
float age,t,seed,L,open,life,alpha,wrinkle,burr;
vec3 light,shade;
vec2 p;
// Coarse projection then a closest-point refinement. Distances stay in
// cells so the same highlight reads at both long and short cast lengths.
vec3 filament(vec2 a,vec2 b,vec2 c,vec2 d){
    vec2 v=3.*(b-a),w=3.*(a-2.*b+c),z=d-a+3.*(b-c);
    vec2 start=a-p;
    float r=1e6,at=0.;
    for(int i=1;i<=10;i++){
        float s=float(i)*.1;
        vec2 end=a-p+s*(v+s*(w+s*z));
        vec2 edge=end-start;
        float f=sat(-dot(start,edge)/max(.000001,dot(edge,edge)));
        vec2 near=start+edge*f;
        float e=dot(near,near);
        if(e<r){r=e;at=s+.1*(f-1.);}
        start=end;
    }
    vec2 delta=a-p+at*(v+at*(w+at*z));
    vec2 tangent=v+at*(2.*w+3.*at*z);
    at=sat(at-dot(delta,tangent)/max(.0001,dot(tangent,tangent)));
    delta=a-p+at*(v+at*(w+at*z));
    return vec3(length(delta),at,sign(delta.x*tangent.y-delta.y*tangent.x));
}
// Keep a white edge, a warm thin shell and a darker turbulent lee on
// each fold. The highlights run up the ribbon and accelerate as it tips.
void silk(vec3 line,float width,float gain,float warmth,float variation,float rough){
    float f=line.y;
    float taper=pow(max(.0,sin(f*pi)),1.03);
    float flicker=.57+.43*sin(f*13.-t*6.7+variation);
    float pulse=g(f-.16-.69*fract(t*.79+.19*variation),.137);
    float w=.01+width*taper*(.73+.28*flicker+.17*pulse);
    // Small distortions ride the flow. Keep the centre of each bright
    // strand coherent, with a torn skirt on the lee side of the flame.
    float d=abs(line.x*line.z+.098*wrinkle+.046*burr);
    float strand=smoothstep(.0,.73,abs(wrinkle)*1.5+abs(burr)*.9+.29*flicker);
    float a=taper*gain*(.39+.68*flicker+.64*pulse)*(.5+.89*strand);
    float rim=g(d,w*.36+.008);
    float fold=g(d-line.z*(1.82+rough)*w,2.3*w+.015);
    float thread=g(d-(2.23+.37*rough)*w,.012+.12*w);
    vec3 pigment=mix(rose,red,warmth);
    vec3 inner=mix(pink,gold,warmth);
    light+=a*(pigment*(1.19*g(d,w*3.7)+.25*g(d,w*9.2))+
              inner*(2.35*g(d,w)+.54*fold)+sun*(3.4*rim+.33*thread));
}
void gather(){
    float b=smoothstep(0.,.23,t)*(1.-smoothstep(.67,1.06,t));
    vec2 o=p-vec2(1.87-.41*open,-.06);
    float r=length(o);
    if(b<.0001 || r>8.)return;
    float core=.52*(.56+.54*smoothstep(0.,.51,t))*(1.-smoothstep(.68,1.1,t));
    float a=atan(o.y,o.x+.00001);
    float flare=g(t-.611,.15);
    float h=fb(3.*o-3.4*t);
    float edge=r-core+.022*(h-.5);
    alpha=max(alpha,b*g(r,2.51)*.82);
    light+=b*(rose*(g(edge,.62)+.29*g(edge,2.12))+
        sun*g(edge,.058)*4.45+pink*g(edge,.16)*(1.6+2.3*flare));
    light+=b*vec3(1.,.48,.62)*(g(o.y,.035)*g(o.x,2.14)+g(o.x,.032)*g(o.y,1.61))*(.5+1.82*flare);
    light+=pink*b*pow(abs(cos(4.*a+.24)),11.)*g(edge,.53)*1.26;
    // Tails collapse into the bead, biased toward the chosen direction.
    float k=max(0.,o.x);
    for(int i=0;i<7;i++){
        float j=float(i)-3.;
        float f=.193*j+.21*sin(t*4.+j)+.16;
        float y=o.y-k*f-.43*sin(.61*k-j+t*3.)*smoothstep(0.,2.,k);
        float a0=b*smoothstep(-.25,.52,o.x)*g(k,2.5+1.63*hash(vec2(seed,j)));
        float v=a0*(.2+.96*sq(sin(k*1.42+t*5.4+j)));
        light+=v*(pink*g(y,.022)*1.92+rose*g(y,.125)*.76);
    }
}
void cracks(float contact,float halfWidth,float warp,float grain){
    float x=p.x;
    if(x<0.||x>L+.48||abs(p.y)>halfWidth+1.18)return;
    float fade=smoothstep(-5.,10.,contact)*(1.-smoothstep(218.,338.,age+26.*grain-12.*p.x/L));
    if(fade<=0.)return;
    float side=p.y/halfWidth;
    float gate=fade*smoothstep(0.,3.5,x)*(1.-smoothstep(L-.48,L+.47,x));
    float cover=gate*(1.-smoothstep(.74,1.14,abs(side)+warp*.15));
    float dust=fb(p*2.+seed+warp*1.4);
    alpha=max(alpha,cover*(.19+.54*dust));
    shade+=cover*vec3(.032,.009,.033)*dust;
    float cooling=1.-smoothstep(212.,310.,age+36.*warp);
    // Long seams split into branches before they go dark. Their coordinates
    // are fixed on the map while the smoke moves above them.
    for(int i=0;i<4;i++){
        float k=float(i);
        float lane=-.90+.52*k+.091*sin(.53*x+seed+4.*k);
        float jag=.57*warp+.059*sin(2.17*x+5.*k)+.17*(dust-.5);
        float y=p.y-lane*halfWidth+jag;
        float h=fb(vec2(x*1.38,seed+4.*k))+(i==0?.11:.03);
        float flicker=smoothstep(.26,.77,h+.21*grain);
        float fork=y-sign(jag+.1*sin(k))*sq(max(.0,sin(x*.96+5.1*k)))*(.66+.24*k);
        float line=g(y,.014+.022*flicker)+.62*g(fork,.023)*grain;
        float branch=.28+.72*smoothstep(.29,.79,dust+warp);
        float power=gate*cooling*(.11+1.58*flicker*flicker)*(1.-.21*k)*branch;
        if(i!=0)power*=.22+.73*smoothstep(167.,212.,age);
        light+=power*(red*g(y,.23)*.68+mix(red,gold,flicker)*line*1.78+sun*line*line*.29);
    }
}

// Each loop reaches up at a different phase. The outside crest grows
// over the inner folds, then hooks down to the last cells of the fan.
void emerge(float run,float reach,float broad,float grain,float rough){
    vec2 scale=vec2(reach,broad);
    float turn=smoothstep(.38,1.08,run);
    float u=sin(t*3.8);
    float k=cos(t*3.4+.7);
    float surge=g(age-153.,32.);
    float progress=smoothstep(0.,.23,run);
    float peel=smoothstep(170.,221.,age);
    float fade=life*progress*smoothstep(-.5,.44,p.x);
    float tail=fade*(1.-smoothstep(166.,199.,age+7.*rough-9.*p.x/L));
    vec2 start=vec2(.48,0.);
    vec2 elbow=scale*vec2(.725+.04*u,.72+.115*k+.33*(1.-turn)+.19*peel);
    vec2 top=scale*vec2(.88+.073*turn,.86+.061*u+.17*peel);
    vec2 tip=scale*vec2(.988-.126*(1.-turn)+.008*k,.64+.45*(1.-turn)-1.68*turn);
    // The curling lip opens towards the caster at first and rotates
    // outwards as it falls. Use an actual curve, including its back side.
    vec3 main=filament(start,scale*vec2(.34,-.35+.24*k),scale*vec2(.55,.73+.12*u),elbow);
    silk(main,.121,tail*(1.06+.18*surge),.08+.36*turn,2.,rough);
    vec3 lower=filament(start,scale*vec2(.19,.25+.14*u),scale*vec2(.59,-.65+.09*k),scale*vec2(.67,.83+.32*u));
    silk(lower,.071,tail*.47,.05+.34*turn,5.,rough);
    vec3 crest=filament(scale*vec2(.40,.19+.12*k),scale*vec2(.73,1.26+.28*k),top+scale*vec2(.14,-.31+.19*u),tip);
    silk(crest,.183,fade*(.63+1.57*turn),.29+.71*turn,9.,rough);
    // A white, tapering blade with small breaks and secondary coiling
    // filaments. The hot lip runs right down to the contact at the toe.
    float attack=smoothstep(.26,.82,crest.y);
    float wake=crest.x*crest.z;
    float bladed=fade*turn*attack*pow(max(0.,sin(crest.y*pi)),.44);
    float fray=fb(p*vec2(1.92,1.16)+seed+t*vec2(-4.1,2.63)+2.5*wrinkle);
    float notch=wake+.41*(fray-.5)+.24*wrinkle;
    light+=bladed*(gold*g(notch,.21)*(1.38+2.42*sq(fray))+
        sun*g(notch,.074)*1.67+red*g(notch,.61)*.59);
    light+=bladed*sun*g(wake+.096*wrinkle,.047)*2.8;
    for(int i=0;i<4;i++){
        float j=float(i);
        float v=j*.163+.23;
        vec2 joint=scale*vec2(.812+.194*sin(v*2.),.72-1.49*sq(v));
        vec2 lift=scale*vec2(-.047-.073*sq(j*.33),.31+.13*sin(t*5.7+j));
        vec3 spur=filament(joint,joint+lift*.83,joint+lift+scale*vec2(.058,.26),
                joint+lift*1.64+scale*vec2(-.11,.091+.32*cos(t*4.2+j*3.)));
        silk(spur,.059,turn*fade*(.67+.54*fray),1.,j+9.,rough);
    }
    for(int i=0;i<3;i++){
        float j=float(i);
        float z=t*(3.47+.32*j)+j*2.32;
        float turn0=.5+.5*cos(z);
        vec2 a=scale*vec2(.013+.12*j,-.073-.041*j);
        vec2 b=scale*vec2(.39+.12*j+.1*cos(z),-.59+.41*sin(z));
        vec2 c=scale*vec2(.64+.14*j+.094*sin(z),.41+1.26*turn0);
        vec2 d=scale*vec2(.31+.186*j+.091*turn,.49+.83*turn0);
        vec3 fold=filament(a,b,c,d);
        float highlight=.18+.81*sq(sin(z*.62));
        silk(fold,.058+.038*turn0,tail*highlight*(j==2.?.54:1.26),.04+.21*j*turn,j*2.61,rough);
        // Flame tongues trail the fast moving crown, then separate and
        // drift up as fine magenta strands in the release.
        float steam=smoothstep(158.,234.,age);
        vec2 end=scale*vec2(.95+.03*cos(z),-.9+.32*j+.43*steam);
        vec2 curl=scale*vec2(.43+.135*j+.087*k,1.16+.30*turn0+.31*steam);
        vec3 tongue=filament(top+scale*vec2(.081+.04*j,-.89-.28*j),
                        scale*vec2(1.0+.036*j,1.1+.22*turn0),curl,
                        scale*vec2(.37+.148*j,.34+.51*turn0));
        silk(tongue,.069,fade*(.12+turn*.28)*(.69+.59*turn0),.3+.7*turn,z,rough);
        vec3 lip=filament(end,scale*vec2(1.05+.05*u,.54+.26*j),scale*vec2(.75+.04*j,1.11+.14*k),curl);
        silk(lip,.052,fade*turn*(.18+.49*turn0),.96,3.1+j,rough);
    }
    // A small hand flare retains a connection as the crest surges ahead.
    vec2 origin=p-vec2(.52,.0);
    light+=tail*(rose*g(length(origin),1.18)*.92+sun*g(length(origin),.29)*3.14+
            pink*g(origin.y,.042)*g(origin.x,1.62));
}
void surface(float run,float reach,float broad,float side,float lag,float grain,float warp){
    vec2 scale=vec2(reach,broad);
    vec2 v=p/scale;
    float x=v.x;
    float y=v.y;
    float turn=smoothstep(.26,1.,run);
    float drift=sin(t*3.44-x*6.4);
    float pulse=g(age-151.,34.);
    float fade=life*smoothstep(.0,.15,run)*smoothstep(-.46,1.34,p.x);
    // Stretch the smoke with the leading front, but advect the smaller
    // eddies inside it. This gives the three folds different velocities.
    vec2 flow=vec2(p.x-t*6.45,p.y-.82*sin(x*6.9-t*4.2)*sat(x));
    float cloud=fb(flow*vec2(.47,.73)+seed+.9*warp);
    float upper=.99*sqrt(sat(1.-sq((x-.646)/.413)))+.062*drift;
    float path=mix(.0,.52,smoothstep(.01,.45,x));
    float cap=max(path,upper+.18*(1.-turn));
    
    float tip=.89+.12*turn-.16*sq(y-.012);
    float fringe=.18*warp+.36*(cloud-.48);
    float lower=-.04-.91*sat(x);
    float edge=min(min(x-.017,tip-x),min(cap-y,y-lower));
    float bank=smoothstep(-.17,.11,edge+.94*fringe)*smoothstep(.0,.32,x);
    float inside=smoothstep(-.08,.074,edge+.38*fringe)*smoothstep(.0,.22,x);
    float dark=fade*bank*sat(.94+.68*(cloud-.53));
    alpha=max(alpha,dark*.96);
    shade+=dark*vec3(.057,.012,.072)*(.46+grain);
    float fire=0.;
    float cracks=0.;
    for(int i=0;i<3;i++){
        float j=float(i);
        float shift=.61*t+1.96*j;
        vec2 pivot=vec2(.29+.212*j+.04*sin(shift),-.026-.139*j);
        vec2 q=(v-pivot)*vec2(2.58,1.);
        float radius=length(q);
        float curl=.53*sin(t*3.19+1.37*j)+1.49*radius;
        vec2 uv=mat2(cos(curl),sin(curl),-sin(curl),cos(curl))*q;
        float turbulence=fb(uv*vec2(2.4,4.7)+seed+vec2(-t*1.54,.31*j)+warp*.65);
        float fil=fb(uv*vec2(3.,12.)+1.71*turbulence+vec2(1.2*j-t*2.2,seed));
        float tongue=radius-.68-.193*sin(4.7*uv.x-1.6*t+j)-.43*(turbulence-.5)-.14*(fil-.5);
        float peak=g(tongue,.086+.036*grain);
        float fizz=smoothstep(.43,.82,fil+.25*warp);
        float roll=g(tongue,.21)*(.18+1.48*sq(fil));
        float mask=smoothstep(-.75,.06,q.y+.28*q.x)*(.31+.95*smoothstep(.4,.72,turbulence+warp*.46));
        fire+=mask*(roll+peak*fizz*1.95);
        cracks+=mask*g(tongue,.019)*fizz;
    }
    float warm=sat(.16+.96*turn+.21*x);
    float gauze=smoothstep(.0,.36,x)*fade;
    vec3 dye=mix(rose,red,warm);
    light+=gauze*bank*dye*(.037+.136*grain+.23*sq(cloud));
    light+=fade*inside*mix(rose,red,warm)*(fire*.76+cracks*1.18)*(.22+.76*turn);
    light+=gauze*inside*mix(rose,gold,.6*turn)*(sq(fire)*.19+.55*cracks);
    // Strike the same bent front that the gameplay code samples. At the
    // last quarter it rolls over in amber and sheds bright trailing flecks.
    float lip=g(lag+warp*5.,4.4);
    float face=g(lag,14.);
    float contact=fade*(1.-smoothstep(.73,1.06,abs(side)+warp*.21))*
        (1.-smoothstep(L-.97,L+.43,p.x+warp*.47))*smoothstep(.34,1.81,p.x);
    light+=contact*(dye*face*.71+mix(pink,gold,turn)*lip*(.34+3.3*sq(grain))+
        sun*g(lag+warp*4.8,1.04)*(.41+2.93*sq(cloud)));
    // Run torn tongues off the hot underside of the crown. Their
    // axes follow the pressure ridge rather than the screen vertical.
    float aero=fb(flow*vec2(.76,1.33)+vec2(-1.,2.1)*warp);
    float stem=smoothstep(.0,.31,x)*g(y-.56,.59)*g(x-.78,.39);
    float melt=smoothstep(.5,.82,aero+.64*wrinkle+.28*burr);
    float blade=length((v-vec2(.72,-.12))*vec2(2.88,1.))-.96;
    light+=fade*turn*stem*mix(red,gold,aero)*melt*(
        2.51*g(blade+.17*wrinkle,.114)+.52*g(blade,.35));
    float smoke=fade*bank*(1.-inside)*cloud;
    light+=smoke*violet*(.21+.24*grain);
}

void wisps(float across,float rough,float grain){
    float cool=smoothstep(167.,218.,age)*(1.-smoothstep(226.,323.,age));
    if(cool<=0.)return;
    float f=sat((age-174.)/137.);
    float x=p.x/L;
    float h=.48+.235*p.x;
    float vapor=fb(vec2(p.x*.56,p.y*.94)-vec2(.35,t)*2.1+seed+rough);
    float smoke=cool*smoothstep(.05,.34,x)*(1.-smoothstep(.78,1.09,x))*
        g(across-.5*f,.81)*smoothstep(.31,.73,vapor+.13*grain);
    alpha=max(alpha,smoke*.73);
    shade+=vec3(.072,.028,.093)*smoke;
    for(int i=0;i<5;i++){
        float k=float(i);
        float pos=.12+.153*k+.056*sin(k*7.+seed);
        vec2 a=vec2(pos*L,(-.4+.19*sin(k))*h+.6*f);
        vec2 b=a+vec2(1.14+.67*cos(k*3.5),.08+1.29*f);
        vec2 c=a+vec2(1.61+1.7*sin(k*6.8),1.41+1.95*f);
        vec2 d=a+vec2(3.51+1.26*f,2.94+1.94*cos(k*3.15)+2.6*f);
        vec3 line=filament(a,b,c,d);
        float strength=cool*sqrt(max(0.,sin(pi*line.y)))*(.18+sq(sin(line.y*6.+k-7.*f)))*(.16+1.52*grain*grain);
        light+=strength*(violet*g(line.x,.138)*.75+pink*g(line.x+.048*rough,.023)*1.14);
    }
}
void spray(float front,float width){
    if(age<38.||age>281.)return;
    // Seeded clumps peel away from the breaking edge. A per-cell phase
    // keeps sparks translating continuously through the rolling material.
    vec2 q=p*vec2(1.37,1.72)-vec2(7.,1.26)*t;
    vec2 id=floor(q);
    float key=hash(id+seed);
    float phi=hash(id.yx+seed+.32);
    vec2 dp=fract(q)-(.18+.64*vec2(key,phi));
    float spark=g(dp.x,.032+.113*key)*g(dp.y-(.75-phi)*dp.x,.042);
    float halo=g(length(dp),.23);
    float vent=g(p.x-front*.91,front*.28+.2)*g(p.y-width*.54,width*1.12+.37);
    float mask=smoothstep(.65,.99,key)*vent*life*smoothstep(.7,2.41,front)*smoothstep(-.4,1.6,p.x);
    light+=mask*(mix(gold,sun,phi)*spark*3.7+red*halo*.35);
}
void impact(vec4 hit){
    float elapsed=age-hit.z;
    if(hit.w<=0.||elapsed<0.||elapsed>26.)return;
    float f=elapsed/26.;
    vec2 q=ground-hit.xy;
    float d=length(q);
    float a=atan(q.y,q.x+.0001);
    float tip=.34+1.65*sqrt(f);
    float blink=pow(1.-f,2.)*hit.w;
    float ray=pow(abs(sin(5.*a+.47*sin(3.*a))),13.);
    light+=blink*(sun*g(d,.81)*3.1+gold*g(d-tip,.066)*(.51+ray)+
        vec3(1.,.271,.062)*ray*g(d-tip*.69,.64)*3.8+red*g(d,1.45));
}
void main(){
    age=u._Stage.z;
    t=age/60.;
    seed=u._Stage.w;
    vec2 axis=u._Segment.xy;
    L=u._Segment.z;
    vec2 delta=ground-u._Stage.xy;
    p=vec2(dot(delta,axis),dot(delta,vec2(-axis.y,axis.x)));
    float run=max(0.,(age-44.)/124.);
    float reach=max(.2,L*min(1.,run));
    float broad=.48+.235*reach;
    if(p.x< -4. || p.x>reach+7.5 || abs(p.y)>6.+broad*2.34)discard;
    open=smoothstep(37.,62.,age);
    life=1.-smoothstep(173.,219.,age);
    alpha=0.;light=vec3(0.);shade=vec3(.018,.008,.029);
    float h=.48+.235*max(.0,p.x);
    float side=p.y/h;
    float lag=age-44.-124.*p.x/L*(1.+.14*sq(side-.2));
    float rough=fb(p*1.19+seed)-.5;
    float grain=fb(4.35*p+seed+1.69*rough);
    vec2 flow=p*vec2(1.48,2.14)-vec2(6.9,1.37)*t;
    wrinkle=fb(flow+1.49*fb(flow*.56))-.5;
    burr=fb(3.27*flow+wrinkle*2.09)-.5;
    gather();
    cracks(lag,h,rough,grain);
    if(run>0. && life>.0 && p.x>=-.5){
        surface(run,reach,broad,side,lag,grain,rough);
        emerge(run,reach,broad,grain,rough);
    }
    // A broad corona can reach outside the sector. Pull its lower
    // edge up to the leading hot seam so the wave sits on the ground.
    float lower=smoothstep(-1.42,-.94,side+.16*rough);
    float cutoff=mix(1.,lower,smoothstep(1.6,5.5,p.x)*life);
    alpha*=cutoff;
    light*=cutoff;
    wisps(side,rough,grain);
    spray(reach,broad);
    impact(u._HitA);impact(u._HitB);impact(u._HitC);impact(u._HitD);
    vec3 color=1.-exp(-max(vec3(0.),light));
    vec3 rgb=shade*alpha*(1.-color)+color;
    alpha=max(alpha,max(color.r,max(color.g,color.b)));
    // A true occluding focus remains black even on snow. Release it
    // before the first long ribbon leaves the hand.
    if(t<1.1){
        float radius=.52*(.56+.54*smoothstep(0.,.51,t))*(1.-smoothstep(.68,1.1,t));
        float d=length(p-vec2(1.87-.41*open,-.06));
        float disc=(1.-smoothstep(-.064,.003,d-radius))*smoothstep(0.,.11,t)*(1.-smoothstep(.68,1.1,t));
        rgb=mix(rgb,vec3(.024,.004,.073)+vec3(.39,.016,.14)*g(d-radius,.22),disc);
        alpha=max(alpha,disc);
    }
    float bounds=1.-smoothstep(.85,1.,max(abs(p.x-.5*L),abs(p.y))/(6.+.5*L));
    result=vec4(clamp(rgb/max(.001,alpha),0.,1.),alpha*bounds*smoothstep(.15,.975,visible));
}
