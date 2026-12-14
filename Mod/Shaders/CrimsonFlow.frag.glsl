#version 450
layout(location=0) in vec2 ground;
layout(location=0) out vec4 pixelOut;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Ends;  // @default = vec4(0.0,0.0,15.0,0.0)
    vec4 _State; // @default = vec4(2.0,-1.0,0.5,0.5)
    vec4 _Seed;  // @default = vec4(0.0,0.0,0.0,0.0)
} u;
layout(set=2,binding=1) uniform sampler2D _Flow; // @default = black
const float tau=6.2831853;
const vec3 scarlet=vec3(1.,.048,.026), rose=vec3(1.,.088,.315);
const vec3 amber=vec3(1.,.37,.052), pearl=vec3(1.,.88,.78);
const vec3 indigo=vec3(0.27,0.18,1.0), ice=vec3(0.50,0.88,1.0);
float bell(float x){return exp(-x*x);}
float hash(float n){return fract(sin(n*43.23+3.71)*4374.321);}
float noise1(float x){float k=floor(x), f=fract(x);return mix(hash(k),hash(k+1.0),f*f*(3.0-2.0*f));}
float band(float x,float w){return bell(x/max(w,0.001));}

// The shaft is a narrow cross-section of Caldera's moving wall. Transport
// its grain with the existing run coordinate so the fire never swims over
// the helical strands when the end of the beam changes direction.
float grainHash(vec2 x){
    vec3 q=fract(x.xyx*vec3(.1031,.103,.0973));
    q+=dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}
float grain(vec2 p){
    vec2 i=floor(p),v=fract(p);
    v=v*v*(3.-2.*v);
    return mix(mix(grainHash(i),grainHash(i+vec2(1,0)),v.x),
               mix(grainHash(i+vec2(0,1)),grainHash(i+1.),v.x),v.y);
}
float fold(vec2 p){
    mat2 r=mat2(1.63,1.22,-1.22,1.63);
    return .53*grain(p)+.264*grain(r*p)+.138*grain(r*r*p)+.068*grain(r*r*r*p);
}
// Keep the rose pilot light near the caster.
float blush(float x,float t){
    float start=1.-smoothstep(.53,1.29,t);
    return max(start,.91*exp(-max(0.,x)*.47));
}
vec3 cinder(vec2 p,float t,float gain){
    float d=length(p);
    vec2 ray=p/max(d,.001);
    float teeth=fold(6.*ray+u._Seed.x+d*1.38-vec2(1.,2.7)*t);
    float grainy=fold(8.*p+teeth*1.4-t*3.);
    float hot=clamp(teeth+.62*grainy-.23,0.,1.);
    float r=d-1.+.26*(teeth-.5)+.165*(grainy-.5);
    float lip=band(r,.081+.121*grainy);
    float slag=smoothstep(.27,.87,hot);
    float veins=band(r,.31)*pow(smoothstep(.37,.74,teeth),3.);
    return (scarlet*(.64*band(r,.29)+1.3*veins)+
          mix(amber,pearl,slag*.68)*lip*(.064+3.84*slag*slag)+
          amber*veins*1.57*slag)*gain;
}
float umbra=0.;
float seedMask=0.;
float fleck=0.;

// Work in cells so changes in range never stretch the filaments.
vec3 current(float x,float y,float span,float time,float ignition){
    float reach=span*ignition;
    float share=span/max(distance(u._Ends.xy,u._Ends.zw),0.01);
    float compressed=1.0-smoothstep(0.11,0.49,share);
    float gate=smoothstep(-0.10,0.14,x)*(1.0-smoothstep(reach-0.06,reach+0.14,x));
    float run=x-time*(7.8);
    float rough=noise1(run*1.4);
    float skin=0.65*noise1(run*0.81)+0.35*rough;
    float neck=smoothstep(0.0,1.05,x);
    float contact=smoothstep(span-2.4,span,x);
    float w=(1.0+0.35*compressed*contact)*(0.08+0.115*neck+0.042*skin)*(1.0+0.9*contact*contact);
    float bow=0.065*sin(x*0.9-time*5.0 )+0.085*(noise1(x*0.8-time*3.1)-0.5);
    float h=y-bow*neck-compressed*0.11*sin(3.1*x-time*9.5)*neck;
    {
        if(gate<=0. || abs(h)>=3.5) return vec3(0.);
        // The leading point follows the exact extension clock. Taper only
        // the unconnected skirt so the moving front has a spear profile.
        float tip=smoothstep(-.02,.92,reach-x);
        gate*=mix(band(h,.064+.66*tip),1.,smoothstep(.96,1.,ignition));
    }
    float body=band(h,w);
    float sheath=band(h,w*2.25);
    float spine=band(h-0.034*sin(run*2.2),w*0.60);
    float winding=0.;
    // Narrow counterwinding tongues slip around the white-hot axis.
    for(int i=0;i<3;i++){
        float k=float(i),q=x*(2.3+k*0.38)-time*(8.5+k)+k*2.1;
        float line=h-(w*(1.12+0.9*skin))*sin(q+1.7*noise1(run*0.76+k));
        float strand=band(line,0.033+0.019*rough)*(0.20+0.8*noise1(run*1.73+k))*(0.45+0.65*pow(cos(q)*0.5+0.5,2.0));
        winding+=strand;
    }
    {
        float pink=blush(x,time);
        vec3 fire=mix(scarlet,rose,pink);
        vec2 q=vec2(run*.87+u._Seed.x,h*4.55);
        float eddy=fold(q*.59+vec2(.0,time*1.65));
        float ash=fold(q+vec2(eddy,eddy*.79)*2.26);
        float broken=grain(q*3.7+ash*3.3);
        float flame=clamp(1.56*ash+.66*eddy+.27*broken-.68,0.,1.);
        float lace=pow(smoothstep(.24,.94,flame),2.);
        float flank=abs(h)/w;
        float hollow=band(flank-1.09,.71);
        // The darker interior makes a narrow line of white read hotter than
        // its surroundings. Do not widen the spine when the current bunches.
        float mantle=band(flank-1.65-.73*(eddy-.5),.79+.56*ash);
        float halo=band(h,1.12+.29*skin);
        umbra=max(umbra,gate*(.83*halo+.16*hollow));
        float crackle=smoothstep(.33,.64,ash+.13*(broken-.5));
        vec3 shell=fire*(.19*halo+.28*sheath+.69*body);
        shell+=fire*mantle*(.24+3.25*flame*flame)*(.52+.65*crackle);
        shell+=mix(amber,vec3(1.,.4,.53),pink)*mantle*lace*1.18;
        shell+=fire*band(flank-2.,1.96)*lace*(.55+1.2*contact);
        // Follow the same bow and local compression as the original film.
        float wire=band(h-.034*sin(run*2.2),max(.054,w*.33));
        shell+=pearl*wire*(4.3+skin)+mix(amber,rose,pink)*spine*1.98;
        shell+=mix(fire,pearl,.16+.51*ash)*winding*2.17;
        // Hot pinpricks separate from one side at a time and cool in the
        // slipstream. Keep their travel inside the controlled sheath.
        float cell=floor(run*.6);
        float phase=hash(cell+u._Seed.x);
        float offset=fract(run*.6)-.16-.66*phase;
        float height=(.38+.68*phase)*sign(phase-.46);
        float mote=band(offset,.041+.062*phase)*band(h-height-.12*sin(time*7.+cell),.04);
        shell+=mix(amber,pearl,phase)*mote*1.74;
        // A few solid flakes silhouetted against the moving fire, broken
        // across the flow as well as along it, like the debris at rupture.
        float chip=grain(vec2(run*9.,h*11.)+vec2(ash,.4*broken));
        fleck=max(fleck,gate*mantle*smoothstep(.69,.84,chip)*smoothstep(.46,.71,eddy));
        return shell*gate;
    }
}

vec3 throat(vec2 p,float t,float charge){
    if(dot(p,p)>9.)return vec3(0.);
    // Contain the characteristic black point and radiant torn annulus at
    // the origin. Its opening and three travelling highlights use the
    // original emitter clock.
    vec2 q=p*vec2(1.43,1.);
    float r=length(q), radius=.38+.19*charge;
    float arc=.58+.42*cos(3.*atan(q.y,q.x+.0001)-t*5.);
    vec3 tint=mix(scarlet,rose,.74+.2*arc);
    seedMask=max(seedMask,charge*(1.-smoothstep(.124,.177,length(p))));
    umbra=max(umbra,charge*band(r,1.18)*.83);
    return charge*(tint*(.65*band(r,.91)+1.21*band(r-radius,.11))+
        cinder(q/radius,t,.41+.46*arc)+pearl*band(length(p),.256)*4.38+
        rose*band(p.y,.052)*band(p.x,.92)*1.29);
}

vec3 tile(float frame,vec2 uv){
    vec2 ij=vec2(mod(frame,8.0),floor(frame/8.0));
    // Inset by half a source texel to avoid sampling the adjacent cell.
    return texture(_Flow,(ij+clamp(uv,0.004,0.996))/8.0).rgb;
}
vec3 jetMaterial(vec2 p,float time,float load){
    vec2 uv=p/vec2(5.6,8.2+1.5*load)+0.5;
    if(any(greaterThan(abs(uv-0.5),vec2(0.499))))return vec3(0);
    float f=mod(time*(22.0+2.0*load)+u._Seed.x,64.0);
    vec3 dye=mix(tile(floor(f),uv),tile(mod(floor(f)+1.0,64.0),uv),fract(f));
    // sRGB sampling compresses low concentrations; lift the dilute edges so
    // rolling eddies persist beyond the white throat at normal colony zoom.
    vec2 rho=pow(max(dye.rg-vec2(0.033),vec2(0.0)),vec2(0.63));
    float strain=pow(dye.b,0.67);
    vec3 vapor=scarlet*rho.r+indigo*rho.g;
    vec3 folds=amber*rho.r+ice*rho.g;
    float rim=1.0-smoothstep(0.52,0.98,length(2.0*uv-1.0));
    float density=smoothstep(0.012,0.12,max(rho.r,rho.g));
    return rim*density*(vapor*(2.0+load*0.82)+folds*strain*2.95+vec3(1.0,0.85,0.72)*min(rho.r,rho.g)*0.7);
}
// Solo contact uses the live target's draw position as its origin. The
// pulse clock comes from the damage tick, so the echo travels with a real hit.
vec3 lanceContact(vec2 p,float t,float since,float level){
    float r=length(p);
    float pink=blush(12.,t);
    vec3 tint=mix(scarlet,rose,pink);
    vec3 e=tint*band(r,1.04+.25*level)*.53;
    float splash=exp(-3.6*since);
    float fade=1.-smoothstep(.01,.56,max(.0,u._State.y));
    vec2 throatPos=p*vec2(1.24,1.);
    float radius=.66+.25*splash+.11*level;
    float cavity=length(throatPos)/radius;
    umbra=max(umbra,band(r,1.48)*fade*.91);
    seedMask=max(seedMask,(1.-smoothstep(.139,.195,r))*fade);
    float vapor=fold(p*4.8+vec2(-5.,.43)*t);
    e+=cinder(throatPos/radius,t,.72+.85*splash);
    e+=tint*band(cavity,.88)*(.4+1.37*vapor);
    e+=pearl*band(p.y,.04)*band(p.x,.89)*1.7;
    e+=jetMaterial(vec2(p.y, -p.x*1.24),t,level)*vec3(1.07,0.49,0.18+.72*pink)
       *smoothstep(-0.62,0.17,p.x);
    // Hot shavings fly downrange and cool from pearl to scarlet.
    for(int i=0;i<18;i++){
        float k=float(i),h=hash(k+u._Seed.x);
        float life=fract(t*(1.9+h)+h*7.2);
        float pick=hash(floor(t*(1.9+h)+h*7.2)+k*11.3);
        vec2 v=vec2(0.58+pick*1.75,(h-0.5)*3.8);
        vec2 delta=p-v*life*(1.2+0.45*level);
        vec2 tangent=normalize(v);
        float spark=band(dot(delta,tangent),0.07+0.19*life)*band(dot(delta,vec2(-tangent.y,tangent.x)),0.034);
        e+=mix(pearl,amber,life)*spark*(1.0-life)*(1.46+1.25*splash);
        float shard=band(dot(delta,tangent)+.16,.089)*band(dot(delta,vec2(-tangent.y,tangent.x))+.078,.061);
        fleck=max(fleck,shard*fade*(1.-life)*smoothstep(.38,1.,r)*1.8);
    }
    e+=pearl*band(r,.266)*4.6+tint*band(r-(.35+since*3.5),.10)*splash;
    return e;
}
vec3 terminalHit(vec2 p,float t){
    float life=clamp(t/0.59,0.0,1.0);
    float fade=1.0-smoothstep(0.29,1.0,life);
    vec3 e=vec3(0);
    float reach=0.25+3.55*sqrt(life);
    for(int i=0;i<7;i++){
        float k=float(i)-3.0;
        float theta=k*0.267+0.065*sin(k*7.0+u._Seed.x);
        vec2 axis=vec2(cos(theta),sin(theta));
        float along=dot(p,axis),crosswise=dot(p,vec2(-axis.y,axis.x));
        float tip=reach*(0.70+0.30*hash(k+u._Seed.x));
        float mantle=band(along-tip,0.21+0.40*life)*band(crosswise,0.07+0.08*life);
        e+=amber*mantle*2.7+scarlet*band(along-tip*0.72,0.39+0.70*life)*band(crosswise,0.16)*1.25;
    }
    // Keep the original seven trajectories. As the split fan clears,
    // leave an ember rim which goes dark in the existing release window.
    float radius=.46+1.7*life;
    vec2 q=p*vec2(1.23,.95);
    float r=length(q);
    umbra=max(umbra,.98*fade*band(r,radius*1.33));
    vec3 rim=cinder(q/radius,t,1.05);
    // The hit briefly cools from its centre out, leaving narrow hot
    // seams across a violet-black pool before the existing fade ends.
    vec2 radial=q/max(r,.001);
    float crust=fold(radial*6.1+r*1.4+u._Seed.x);
    float fissure=band(crust-.46,.057)*smoothstep(.15,.95,r/radius);
    rim+=scarlet*1.58*fissure*(1.-smoothstep(.85,1.,r/radius));
    return fade*(e+rim+scarlet*band(r-radius,.13)+
        vec3(.47,.06,1.18)*band(r,.36)*smoothstep(.27,.65,life));
}
vec3 singleBeam(float x,float y,float lengthAB,float time,float rel){
    float grow=smoothstep(0.28,0.6,time),fade=1.0-smoothstep(0.0,0.20,max(0.0,rel));
    vec3 e=throat(vec2(x,y),time,smoothstep(0.0,0.29,time));
    e+=current(x,y,lengthAB,time,grow);
    e*=fade;
    umbra*=fade;seedMask*=fade;fleck*=fade;
    vec2 p=vec2(x-lengthAB,y);
    if(abs(p.x)<4.1 && abs(p.y)<3.75 && u._Seed.z<1.8){
        float level=u._Seed.y;
        vec3 contact=lanceContact(p,time,u._Seed.z,level);
        e+=contact*(1.0-smoothstep(0.01,0.56,max(0.0,rel)));
        if(u._Seed.w>0.5 && rel>=0.0) e+=terminalHit(p,rel);
    }
    return e;
}

vec4 drawHeat(vec3 light,float alpha){
    // Compose dark material as coverage, not negative light. Otherwise
    // daylight leaks through the obsidian focus and it vanishes on snow.
    float dark=clamp(max(seedMask,.87*fleck),0.,1.);
    float a=max(alpha,umbra);
    vec3 color=light+vec3(.038,.009,.035)*umbra*(1.-light);
    return vec4(mix(color/max(a,.001),vec3(.019,.004,.023),dark),max(a,dark));
}
void main(){
    vec2 a=u._Ends.xy,b=u._Ends.zw;
    vec2 axis=b-a;float lengthAB=max(length(axis),0.01);axis/=lengthAB;
    vec2 d=ground-a;
    float x=dot(d,axis),y=dot(d,vec2(-axis.y,axis.x));
    float time=u._State.x,rel=u._State.y;
    vec3 light=1.0-exp(-singleBeam(x,y,lengthAB,time,rel));
    float alpha=max(light.r,max(light.g,light.b));
    pixelOut=drawHeat(light,alpha);
}
