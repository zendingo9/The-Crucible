#version 450
layout(location=0) in vec2 ground;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Stage; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
layout(set=2,binding=1) uniform sampler2D _Fire; // @default = black
const vec3 scarlet=vec3(1.,.018,.052), rose=vec3(1.,.028,.298);
const vec3 amber=vec3(1.,.254,.095), white=vec3(1.,.88,.78);
float sat(float x){return clamp(x,0.,1.);}
float sq(float x){return x*x;}
float bell(float x,float w){return exp(-sq(x/w));}
float hash(vec2 x){
    vec3 q=fract(x.xyx*vec3(.1031,.103,.0973));
    q+=dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}
float n(vec2 p){
    vec2 i=floor(p),v=fract(p);v=v*v*(3.-2.*v);
    return mix(mix(hash(i),hash(i+vec2(1,0)),v.x),mix(hash(i+vec2(0,1)),hash(i+1.),v.x),v.y);
}
float fb(vec2 p){
    mat2 r=mat2(1.63,1.22,-1.22,1.63);
    return .53*n(p)+.264*n(r*p)+.138*n(r*r*p)+.068*n(r*r*r*p);
}
vec3 tile(float f,vec2 uv){
    vec2 offset=vec2(mod(f,8.),floor(f/8.));
    // Explicit LOD keeps adjacent simulation frames out of the cylinder seam.
    return textureLod(_Fire,(offset+clamp(uv,.003,.997))*.125,0.).rgb;
}
vec3 fire(vec2 q,float f){
    float i=floor(f);
    return sqrt(max(vec3(0.),mix(tile(i,q),tile(i+1.,q),fract(f))));
}
float t,seed,big,power,r,blast;
vec3 hue;
vec3 wall(vec2 p,float side){
    // Project two halves of a cylinder separately. The lower half is only
    // visible in short shreds so the black focus can be read through it.
    float spread=smoothstep(.2,12.,p.y);
    float drift=fb(p*vec2(.66,.21)-vec2(seed,t*1.53))-.5;
    float x=(p.x+.081*p.y+spread*(drift*3.17+.83*sin(p.y*.63-t*3.42)))/(r*(1.+spread*.135));
    float z=sqrt(max(.0,1.-x*x))*r*side;
    float y=p.y-z;
    if(y< -1.25||y>30.||abs(x)>1.24)return vec3(0.);
    float u0=asin(clamp(x,-.999,.999))*.31831+.5;
    float h=max(0.,y);
    vec2 q=vec2(p.x*1.8+.15*y+seed,y*.55-t*5.5);
    float rag=fb(q+2.3*fb(q*.43))-.5;
    float rough=fb(q*3.7+rag)-.5;
    float thickness=1.-smoothstep(.81,1.11,abs(x)+.39*rag+.175*rough);
    float reach=side>0.?mix(20.,25.,big):mix(4.,6.,big);
    float height=h/reach;
    float root=smoothstep(-.84,.65,y+.78*rag);
    // Two independent starts let the shock obscure the change of simulation.
    float clock=big<.5?t*21.6+7.:(t-2.05)*16.8+4.;
    vec2 uv=vec2(fract(1.49*u0+seed*.122+side*.165+rag*.041),.068+.73*height+rag*.064);
    vec3 m=fire(uv,clamp(clock,0.,62.9));
    float plume=1.-smoothstep(.27,1.,height+.4*rag+.28*drift);
    float strength=max(0.,1.87*m.r+.65*m.g+.37*(m.b-.5)+.77*rag+.39*rough-.31);
    float late=smoothstep(2.54,5.09,t);
    float veil=side>0.?1.:(.129+.64*blast)*(.36+.53*abs(x));
    strength=max(.0,strength*(.665+.42*blast)-.19+.62*drift+.44*rag-.19*late);
    float top=smoothstep(.24,.53,t)*(1.-smoothstep(5.04,5.39,t-height*.28+rag*.25));
    float light=root*plume*thickness*veil*top;
    // Change the opacity and heat along broad vertical folds as well as
    // at the scale of the turbulent tongues, keeping gaps in the far wall.
    float folds=fb(vec2(1.16*p.x+.053*y+seed,y*.137-1.12*t)+rag*.52);
    light*=.34+.82*smoothstep(.22,.66,folds);
    vec3 glow=hue*strength*(1.24+blast*1.2);
    glow+=mix(vec3(1.,.21,.46),vec3(1.,.041,.123),big)*1.7*sq(strength);
    glow+=white*.74*pow(max(strength-.59,0.),3.);
    // Light the torn leading folds and allow the dark folds to recede
    // behind the vent. Curl is baked from the original fluid simulation.
    float contour=folds+.39*rag+.15*rough+.19*(m.b-.5);
    float edge=bell(contour-.66,.044);
    vec3 hot=mix(vec3(1.,.29,.57),vec3(1.,.084,.127),big);
    glow*=.18+.92*smoothstep(.26,.76,contour);
    glow+=hot*(edge+.27*bell(contour-.59,.15))*strength*1.24;
    // Leave the hottest backlight behind the vent. Intermittent spirals
    // tip out from the flanks and expose the dim inner surface.
    float shear=.58*sin(y*.82-3.67*t+2.72*x)+.27*sin(y*1.36-t*4.1+2.7);
    float part=abs(x+.085*shear)+.27*drift+.22*rag;
    float curl=bell(part-(.49+.22*shear),.078+.06*folds);
    glow+=hot*strength*(.45+1.85*curl)*smoothstep(.22,.74,folds);
    return glow*light*(.25+.66*smoothstep(.15,.64,part))*(.60+.39*blast+.27*curl);
}

// A small fraction of the mantle is drawn into the upward vent. The
// projected ribbons whirl about a common axis. Their depth controls how
// much of the molten face and the hot edge each turn exposes.
vec3 jet(vec2 p){
    if(p.y<-.15 || abs(p.x)>9. || p.y>32.)return vec3(0.);
    float h=max(.0,p.y);
    float loft=smoothstep(-.13,.48,p.y)*(1.-smoothstep(18.,32.,h));
    float lift=smoothstep(.32,.86,t-h*.015)*(1.-smoothstep(5.09,5.39,t-h*.009));
    if(lift*loft<.001)return vec3(0.);
    float expand=1.-exp(-.22*h);
    float breadth=(.29+1.11*expand+.052*h)*(.65+.53*big+.14*blast);
    float clock=t*3.74;
    float skew=.65*sin(h*.38-clock*.65)+.53*sin(h*.71-clock*.94+1.6);
    float beam=p.x+.083*h;
    float axis=beam-breadth*.62*skew*expand;
    vec2 q=vec2(axis*1.7+seed,h*.53-t*5.75);
    float swell=fb(q*.53);
    float grain=fb(q+2.37*swell);
    float rough=fb(q*3.+grain);
    float twist=smoothstep(.025,1.9,h);
    float stream=axis/breadth+twist*(.33*(grain-.5)+.079*(rough-.5));
    vec3 high=mix(vec3(1.,.34,.59),vec3(1.,.124,.283),big);
    float flare=bell(stream,1.21);
    vec3 hot=hue*bell(stream,2.26)*(.19+.59*swell);
    hot+=high*flare*(.23+2.75*pow(sat(grain+.38*swell-.07),3.));
    for(int i=0;i<4;i++){
        float k=float(i);
        float angle=h*(.54+k*.061)-clock*(.68+k*.113)+1.68*k+.53*skew;
        float z=cos(angle);
        float radius=.43+.315*k+.28*sin(.31*h-1.82*t+k*3.);
        float offset=stream-sin(angle)*radius;
        float edge=offset+.027*(rough-.5);
        float width=.082+.17*sq(z)+.064*grain;
        float ridge=bell(edge,width);
        float rim=bell(edge-.97*width,.028+.043*rough);
        float roll=bell(edge+width,width*2.6);
        float density=.27+.83*smoothstep(.23,.83,grain+.22*sin(angle+.31*h));
        hot*=1.-.82*roll*smoothstep(-.25,.75,z);
        hot+=density*(roll*hue*1.15+ridge*high*3.58+rim*vec3(1.,.56,.67)*2.37)
             *(.61+.43*z);
    }
    // A filament running through a broader twisting veil links the
    // luminous centre to the tip without filling the gaps with white.
    float core=beam-.23*breadth*twist*(skew+.59*(grain-.5));
    hot+=high*bell(core,breadth*.49)*1.53;
    hot+=vec3(1.,.81,.78)*bell(core,.063+.15*swell)*(.79+1.37*grain+1.74*big);
    return hot*loft*lift*(.56+.36*big+.22*blast);
}

// Bright filaments spiral into the focus while the charge gathers. Use
// integer harmonics so the polar seam never shows when the circle rotates.
vec3 intake(float angle,float d,float grain,float coarse){
    float gather=1.-smoothstep(.34,.85,t);
    float turn=smoothstep(1.52,1.97,t)*(1.-smoothstep(2.07,2.23,t));
    float strength=(gather+turn)*smoothstep(.0,.135,t);
    if(strength<=0.)return vec3(0.);
    float a=angle+.43*log(1.+d)+t*1.71+.127*(grain-.5);
    float f=sin(5.*a+1.2*sin(3.*a-3.*t)+.12*d);
    float vein=bell(f,.083)*(.14+1.54*sq(coarse));
    float wash=bell(f,.46)*(.25+.71*grain);
    return strength*bell(d,4.4)*(.22+smoothstep(.51,1.7,d))*
       (vec3(1.,.16,.54)*vein*1.82+vec3(1.,.012,.16)*wash+.1*rose);
}

void main(){
    vec2 p=ground-u._Stage.xy;
    t=u._Stage.z;seed=u._Stage.w;
    float d=length(p);
    float a=atan(p.y,p.x+.00001);
    big=smoothstep(2.024,2.16,t);
    float start=smoothstep(.276,.39,t);
    float stop=1.-smoothstep(5.08,5.36,t);
    power=start*stop;
    float pre=smoothstep(.0,.32,t);
    float shock=bell(t-2.19,.214);
    blast=bell(t-.42,.198)+shock;
    r=.1+4.9*(1.-pow(1.-smoothstep(.232,.47,t),2.))+3.*smoothstep(2.026,2.21,t);
    hue=mix(rose,scarlet,big);
    vec2 dir=p/max(.003,d);
    vec2 v=p+seed*3.2;
    float grain=fb(v*3.26-vec2(0.,t*2.57));
    float coarse=fb(v*.92-dir*t*1.73);
    float torn=grain+.64*coarse-.82;
    float l=d-r+.52*torn;
    float inside=1.-smoothstep(-.81,.35,l);
    float cold=smoothstep(5.16,5.49,t)*(1.-smoothstep(5.55,7.65,t));
    float sky=1.-smoothstep(10.,21.8,d);
    float pulse=bell(t-2.042,.081);
    float darkness=(.63*sky+.31*inside)*pre*(1.-smoothstep(5.11,5.64,t));
    vec3 base=vec3(.032,.019,.066);
    // The mantle moves away from the core on ignition, then pulls in along
    // narrow spokes. Offset the noise in cartesian space to avoid an angle cut.
    vec2 churn=vec2(coarse-.5,grain-.5);
    vec2 current=dir+(1.75*churn+vec2(.27*sin(t*2.+p.y),0.))/max(d,1.);
    float flow=fb(3.8*current+d*.51+seed+t*1.4+grain*.54);
    float streaks=fb(current*10.+d*.69+t*1.64+1.97*flow);
    float streak=pow(sat(streaks*1.7-.44),3.);
    float swell=sat(.28+.97*flow+.45*grain+.29*streaks-.68);
    float floorHeat=(.32+.76*blast+.14*sin(2.4*t))*power*inside;
    vec3 e=hue*floorHeat*(.08+swell*1.02+streak*.85);
    e+=intake(a,d,grain,coarse);
    // The paths in the plasma bed converge on one black point. They pass
    // beneath the hot rim, with small sharp eddies along the illuminated side.
    float twist=a+.57*log(1.+d)-.118*t+.19*(flow-.5)+.071*torn;
    float channels=sin(9.*twist+1.31*sin(twist*4.+.59*t)+.52*sin(d*1.35-t*2.3));
    float tracer=bell(channels,.149)*(.92*grain+.68*coarse);
    float filament=bell(channels-.19,.071)*smoothstep(.35,.74,streaks);
    e+=power*inside*(hue*tracer*(.32+streak)+vec3(1.,.35,.47)*filament*.96);
    e+=power*inside*vec3(1.,.013,.14)*.28*bell(channels,.54)*streaks;
    e+=mix(vec3(.53,.27,.66),vec3(.72,.19,.085),big)*inside*power*streak*(.4+2.*bell(d,2.7));
    e+=hue*power*(.14+.30*blast)*bell(l,3.4);
    float flash=bell(t-.35,.09)+shock;
    if(t>.235&&t<5.72&&p.y> -10.){
        e+=wall(p,1.);
        e+=wall(p,-1.);
        e+=jet(p);
    }
    float arc=fb(dir*22.+seed+vec2(-t*3.,t*2.84));
    float fracture=fb(v*7.7-t*3.2);
    float ridge=l+.49*(arc-.5)+.279*(fracture-.5);
    float ribbon=bell(ridge,.049+.09*grain);
    float lace=smoothstep(.45,.76,arc+.52*torn+.24*fracture)*bell(ridge,.46+arc*.39);
    float fissure=fb(dir*9.3+seed*.61+t*1.8+torn);
    float hot=power*(ribbon*(.39+1.5*arc)+lace*(.34+2.9*fracture))*(.17+1.17*smoothstep(.29,.7,fissure));
    e+=hue*power*bell(ridge,1.23)*(.13+.61*arc+.47*blast);
    e+=mix(vec3(1.,.191,.295),amber,big)*hot*1.54+mix(white,vec3(1.,.61,.46),big)*hot*hot*.55;
    // A bright, continuous inner edge keeps the hit radius readable
    // through the outlying hot tongues.
    e+=power*bell(l+.09,.053+.06*coarse)*vec3(1.,.27,.33)*(.4+1.2*grain);
    float ringAge=big>.5?t-2.07:t-.31;
    if(ringAge>0.)e+=vec3(1.,.082,.31)*bell(d-r-ringAge*7.5,.048+.12*ringAge)*exp(-ringAge*6.)*2.;
    float wave=big>.5?t-2.07:t-.31;
    if(wave>0.)e+=mix(white,amber,big)*bell(d-r-wave*13.+.32*torn,.13+.95*wave)*exp(-wave*4.4)*(.31+grain);
    // A pinpoint black bead interrupts the hot centre. The thin shaft survives
    // until the curtain shuts, when only a violet glint remains on the rock.
    float bright=pre*(1.-smoothstep(5.13,5.37,t));
    float beadRadius=.41+.25*bell(t-.23,.21)+.19*bell(t-1.94,.23)+.091*big;
    float core=d-beadRadius;
    vec3 blush=mix(vec3(1.,.072,.28),vec3(1.,.051,.132),big);
    float star=bell(p.y,.043)*bell(p.x,3.61)+bell(p.x,.056)*bell(p.y,2.31);
    float cross=bell(p.y-p.x,.066)+bell(p.y+p.x,.066);
    e+=bright*(blush*bell(d,2.24)*1.36+vec3(1.,.5,.56)*bell(d,.79)*1.97);
    e+=bright*(white*bell(core,.085)*5.82+blush*bell(core,.29)*1.44);
    e+=bright*(vec3(1.,.56,.69)*star*2.28+vec3(1.,.05,.26)*cross*bell(d,1.67)*1.46);
    e+=bright*vec3(1.,.69,.79)*streak*bell(d,1.77)*2.43;
    e+=flash*hue*bell(d,r+2.)*1.12;
    e+=vec3(.54,.09,1.)*cold*(bell(d,.49)*1.23+bell(d,1.34)*.31);
    // Billows leave the ring in a wider, slower layer. Illuminate the
    // underside of each rolling bank with light from inside the vent.
    float rollOff=smoothstep(.25,1.38,t)*(1.-smoothstep(5.35,7.55,t));
    float smokeAge=max(.0,t-5.1);
    vec2 wind=p-vec2(-.48,1.55)*smokeAge;
    float depth=length(wind);
    float brim=depth-r;
    if(rollOff>.001 && abs(brim)<8.3){
        vec2 steam=wind*.62+seed*.64-vec2(-.12,.97)*t-dir*(.47*t);
        float billow=fb(steam*.69+coarse*.59);
        float curl=fb(steam*1.4+vec2(2.64,-2.17)*billow+t*.38);
        float clouds=fb(steam*3.09+vec2(curl,1.-billow)*2.07);
        float rho=.64*billow+.43*curl+.24*clouds;
        float set=smoothstep(.412,.891,rho);
        float spread=bell(brim-1.1+2.3*(billow-.5),2.9+1.4*(curl-.5));
        float mask=spread*rollOff*smoothstep(-1.1,1.08,brim+.73*(curl-.5));
        float ashBank=mask*set;
        vec3 smoke=mix(vec3(.051,.009,.064),vec3(.27,.137,.365),sat(1.63*rho-.49));
        smoke+=vec3(.155,.032,.069)*power*bell(brim-1.,2.4);
        base=mix(base,smoke,ashBank);
        darkness=max(darkness,ashBank*.91);
        float tongues=bell(rho-.718,.066)*(.13+1.31*sq(curl));
        float embers=bell(brim-.64+2.8*(billow-.5),1.25);
        e+=power*mask*hue*(tongues+.13*set)*embers*1.3;
        e+=vec3(.44,.069,.86)*cold*ashBank*(.205+.43*tongues);
    }
    // Violet gas lifts off the dark plates, breaking up as the exposed
    // seams cool. The plume mesh disappears at 7.65 seconds.
    if(cold>.0 && d<12.){
        vec2 smoke=p*vec2(.77,.52)-vec2(-.37,1.69)*smokeAge+seed;
        float eddy=fb(smoke+vec2(coarse,-grain)*1.29);
        float dust=fb(2.6*smoke+eddy*2.7);
        float bank=smoothstep(.59,.97,.73*eddy+.45*dust)*bell(d-3.9,4.01)*cold;
        e+=vec3(.41,.062,.72)*bank*(.41+.88*dust);
        e+=vec3(.84,.41,1.)*smoothstep(.78,.91,n(smoke*16.))*bank*1.4;
    }
    // Small embers pass in front of vegetation as the rock underneath cools.
    e+=vec3(1.,.214,.024)*cold*bell(d-7.68,.48)*smoothstep(.56,.86,fracture)*smoothstep(.37,.68,arc)*1.4;
    vec3 color=1.-exp(-e);
    float alpha=max(darkness,max(color.r,max(color.g,color.b)));
    vec3 rgb=base*darkness*(1.-color)+color;
    float bead=(1.-smoothstep(-.047,.019,core+.014*grain))*smoothstep(.0,.152,t)*(1.-smoothstep(5.13,5.37,t));
    rgb=mix(rgb,vec3(.024,.003,.035)+vec3(.27,.007,.12)*bell(core,.19)*(.69-.51*dir.y),bead);
    alpha=max(alpha,bead);
    // Confine the negative exposure to the blast. A screen-wide whiteout
    // hides distant pawns and makes concurrent casts unnecessarily harsh.
    float negative=pulse*(1.-smoothstep(6.,13.,d));
    rgb=mix(rgb,vec3(1.-smoothstep(.29,.64,color.g+.21*torn)),negative);
    alpha=mix(alpha,1.,negative);
    float bounds=1.-smoothstep(.91,1.,max(abs(p.x)/22.,abs(p.y-6.)/28.));
    result=vec4(clamp(rgb/max(alpha,.001),0.,1.),alpha*bounds);
}


