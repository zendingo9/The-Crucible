#version 450
layout(location=0) in vec2 local;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Point; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Origin; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Frame; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
const float tau=6.2831853;
const vec3 red=vec3(1.,.064,.04),wine=vec3(.69,.008,.115),pink=vec3(1.,.033,.232),
           peach=vec3(1.,.45,.211),white=vec3(1.,.868,.733),violet=vec3(.51,.112,.496);
float sat(float n){return clamp(n,0.,1.);}
float up(float a,float b,float x){return smoothstep(a,b,x);}
float dn(float a,float b,float x){return 1.-up(a,b,x);}
float g(float x,float w){x/=w;return exp(-x*x);}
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
vec2 turn(vec2 p,float a){return vec2(dot(p,vec2(cos(a),sin(a))),dot(p,vec2(-sin(a),cos(a))));}
vec3 ink=vec3(0.);float alpha=0.;
void glow(vec3 c){ink+=c;alpha=max(alpha,sat(max(c.r,max(c.g,c.b))*.87));}
void dye(vec3 c,float v){ink=mix(ink,c,v);alpha=mix(alpha,1.,v);}
float t,px,seed;
vec2 a,b,head;
void mark(){
    vec2 axis=normalize(b-a);
    vec2 pt=local-a;
    float span=length(b-a);
    float x=dot(pt,axis)/span;
    float y=dot(pt,vec2(-axis.y,axis.x));
    float k=t+.45;
    // A pointed, travelling tongue of light. The trailing edge has
    // already left the caster by the time the knot closes at the target.
    float tip=1.16*up(-.025,.247,k);
    float tail=1.04*up(.128,.371,k);
    float height=min(.86,.162*span)*mix(1.,-1.,step(.5,hash(vec2(seed,3.))));
    float arch=sin(3.14159*x)*height;
    float wave=arch*(.52+.67*sin(x*6.84-6.*k-.73)+.19*sin(x*8.1+seed+3.1*k));
    float d=y-wave;
    float pulse=g(x-tip+.062,.12);
    float taper=up(tail-.03,tail+.19,x)*dn(tip-.075,tip+.014,x)*dn(.988,1.002,x);
    float body=dn(-.18,-.055,t);
    float thin=g(d,.007+.30*px+.012*pulse);
    float side=g(d-arch*.22*sin(9.*x+seed-3.*k),.004+.265*px);
    glow(taper*body*((pink*thin+peach*thin*pulse)*(.69+.84*pulse)+
        wine*g(d,.103)*(.27+.28*pulse)+(violet*.63+pink*.27)*side+pink*.24*g(d,.032)
        +pink*.41*g(d+.085*arch*sin(13.*x-k*11.),.004+.23*px)));
    float r=length(pt);
    glow(up(-.01,.045,k)*dn(.074,.271,k)*(pink*.62*g(r,.155)+white*g(r,.047)+pink*g(y,.016+.25*px)*g(r,.22)));
}
// Each rotating crescent tightens along a varying ellipse. Short broken
// inner threads move at a different rate to keep the contour from reading
// as a circular targeting reticle.
void coil(vec2 p,float i,float pull,float power,float grain){
    float angle=i*2.16+.36*seed+pull*(2.35+.29*i);
    vec2 v=turn(p,angle);
    v.y*=1.18+.27*i;
    float ph=atan(v.y,v.x)/tau+.5;
    float radius=mix(1.04+.14*i,.145,pull)*(.11+1.26*ph);
    float d=length(v)-radius-(grain-.5)*.132*(1.-.7*pull);
    float taper=up(.012,.43,ph)*dn(.568,.99,ph);
    float jewel=g(ph-.481,.104);
    float line=g(d,.003+.285*px+.012*taper*jewel);
    float veil=g(d+.066*taper,.082);
    float split=g(d+.104*(1.-pull)*sin(6.*ph),.007+.21*px);
    glow(power*taper*(pink*line*(.44+.47*jewel)+peach*line*jewel*.67+
        wine*.53*veil*(.42+grain)+pink*split*.49+pink*.118*g(d,.26)));
}
void ray(vec2 v,float h,float w,float strength,float jitter){
    float f=v.x/h;
    float fade=dn(.046,1.,f)*up(-.025,.018,f);
    float d=v.y+jitter*f;
    float centre=g(d,w*(1.-sat(f))+.265*px);
    glow(strength*fade*(white*centre+red*.48*g(d,w*2.47+.28*px)+pink*.27*g(d,w*6.+.44*px)));
}
void ash(vec2 p,float age){
    // Sparks follow ballistic paths at the contact site, independent
    // of later pawn motion. Fast fragments stretch along their velocity.
    for(int j=0;j<29;j++){
        float i=float(j);
        float s=hash(vec2(i,seed)),r=hash(vec2(seed+3.7,i));
        float k=age-.095*r;
        if(k<0. || k>.35+.77*s)continue;
        float az=i*2.399+seed+1.71*r;
        vec2 v=vec2(cos(az),sin(az))*(1.38+3.83*r+1.31*s)+vec2(.32,.96+1.32*s);
        float ease=.35*(1.-exp(-k/.35));
        vec2 pos=v*ease+vec2(.11*k,-1.61*k*k);
        vec2 vel=v*exp(-k/.35)+vec2(.11,-3.22*k);
        vec2 off=p-pos;
        float dist=dot(off,off);
        if(dist>.139)continue;
        vec2 axis=normalize(vel);
        float dx=dot(axis,off),dy=dot(vec2(-axis.y,axis.x),off);
        float w=.006+.014*s+.31*px;
        float hot=exp(-k*2.45)*dn(.25+.47*s,.35+.77*s,k);
        float dotLight=g(dx,w+.035*length(vel)*exp(-k*6.))*g(dy,w);
        glow(hot*((red+.66*s*white)*1.53*dotLight+pink*.36*exp(-dist/.004)));
    }
}
void flare(){
    vec2 p=local-b;
    vec2 q=local-head;
    float d=length(q),r=length(p);
    float age=max(0.,t);
    float drag=up(-.344,.052,t);
    float knot=up(-.323,-.14,t)*dn(.131,.322,t);
    float flash=up(-.05,.008,t)*dn(.043,.208,t);
    float burst=up(-.033,.042,t)*dn(.101,.31,t);
    float hot=up(-.23,-.015,t)*dn(.13,.49,t);
    float vapour=up(-.078,.126,t)*dn(.35,1.39,t);
    vec2 plume=p-vec2(.21*age,.99*age);
    vec2 adv=plume*vec2(2.03,1.4)+seed;
    float sw=cloud(adv+cloud(adv*1.37+age*.88)*1.58);
    float eddy=cloud(adv*1.81+sw*2.2-vec2(t*.54,t*1.03));
    float grain=cloud(q*3.36+vec2(seed+t*1.81,t*.86));
    float fog=up(.29,.74,.59*sw+.46*eddy);
    float blanket=g(length(plume*vec2(1.01,.78)),.63+.43*age);
    float smoke=vapour*blanket*fog;
    dye(mix(vec3(.108,.025,.089),vec3(.377,.112,.344),up(.46,.75,eddy)),
        sat(smoke*.91)*dn(2.28,2.75,r));
    glow(.29*smoke*(pink*dn(.16,.6,t)+violet)*g(eddy-.59,.081));
    float outer=g(d,.73);
    // A thin envelope of hot vapour yields a torn edge to the little sun.
    float iris=g(d,.70)*hot;
    float ang=atan(q.y,q.x);
    float turbulent=cloud(turn(q,1.82*t)*vec2(5.,3.3)+grain*2.+seed-vec2(2.8*t,3.52*t));
    float lava=up(.27,.69,grain*.43+.69*turbulent);
    dye(vec3(.122,.018,.061),iris*(.59-.41*lava));
    glow((wine*.66+pink*.09)*outer*hot*(.23+fog)+pink*.135*knot*g(d,.56));
    glow(iris*(red*.73+pink*.43)*lava*lava);
    float crown=(.47+.064*cos(ang*5.+seed+t*7.)+.46*turbulent+.17*grain)*(.81+.48*up(.0,.29,t));
    float rim=g(d-crown,.018+px*.35);
    float edge=hot*lava*lava*up(.45,.73,turbulent);
    glow(edge*(rim*(red*.42+peach*.18)+g(d-crown+.08,.122)*wine*.51));
    float power=up(-.365,-.189,t)*dn(-.022,.104,t);
    if(power>0.)for(int i=0;i<3;i++)coil(q,float(i),drag*.92,power*(1.-.19*float(i)),grain);
    // Plasma tears away from the moving core. Only smoke and sparks stay behind.
    if(burst>0.){
        for(int i=0;i<10;i++){
            float j=float(i);
            float h=hash(vec2(j,seed+8.3));
            float angle=.7+j*2.39+h*.357;
            vec2 z=turn(q,angle);
            float lengthen=(.68+1.16*h)*(.42+.62*up(-.012,.155,t));
            float f=z.x/lengthen;
            float y=z.y+(.239*sin(f*5.+j)+.39*(turbulent-.5))*f;
            float taper=up(.0,.18,f)*dn(.32,.981,f);
            float cut=g(y,.004+.019*taper+.23*px);
            float lip=g(y+.093*taper,.047+.071*taper);
            float fork=g(y+.12*f*sin(j+5.*f),.005+.23*px);
            glow(burst*taper*(.24+.92*h)*(pink*(cut*.93+lip*.38)+peach*cut*.95*g(f-.29,.19)+wine*lip*lava+red*fork*lava));
        }
    }
    if(t>=0.)ash(p,age);
    float focus=.147*knot*(.78+.25*g(t+.166,.08)+.40*burst);
    float dist=d-focus;
    glow((knot+.96*flash)*(wine*.43*g(dist,.25)+pink*.62*g(dist,.112)));
    if(knot>0.){
        float seam=ang;
        float v=.59+.41*sin(4.*seam+8.*t+.18*sin(7.*seam));
        float teeth=pow(abs(sin(11.*ang+2.*sin(7.*ang+seed)+t*7.+2.*grain)),6.);
        float halo=g(dist,.053+(.03+.165*teeth)*lava);
        glow((flash+burst*.69)*halo*(peach*.73+red*.78+white*teeth*.56));
        glow(knot*(red*g(dist,.058)*.85+white*(.62+.82*v)*g(dist,.014+.44*px)));
        float beams=.24*g(t+.142,.064)+1.14*flash+.57*burst;
        float L=.50+1.08*flash+.42*burst;
        ray(q,L,.014,beams,0.);
        ray(-q,L*.94,.012,beams,0.);
        ray(q.yx,L*1.18,.016,beams,0.);
        ray(-q.yx,L*.66,.010,beams,0.);
        for(int i=0;i<8;i++){
            float j=float(i),h=hash(vec2(j,seed));
            ray(turn(q,.32+.785*j+.17*h),L*(.24+.418*h),.010,beams*(.36+.52*h),.025*h);
        }
        // Preserve the tiny negative centre through the brightest frame.
        float disk=dn(-.48*px,.48*px,dist);
        dye(vec3(.048,.007,.052)+wine*.32*g(dist,.042)+violet*.24*lava*g(q.y-.049,.057),disk*up(.0,.55,knot));
    }
}
void main(){
    b=u._Point.xy;head=u._Point.zw;a=u._Origin.xy;t=u._Origin.z;seed=u._Origin.w;
    px=clamp(fwidth(local.x),.001,.124);
    if(u._Frame.x<.5)mark();else if(u._Frame.x<1.5)flare();
    result=vec4(clamp(ink/max(alpha,.001),0.,1.),sat(alpha));
}
