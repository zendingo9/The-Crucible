#version 450
layout(location=0) in vec2 local;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Phase; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Flow; // @default = vec4(-1.0,0.3,1.0,1.0)
    vec4 _Cut; // @default = vec4(0.0,0.0,1.0,1.0)
} u;
layout(set=2,binding=1) uniform sampler2D _MainTex;
const float pi=3.14159265;
const vec3 rose=vec3(1.,.015,.129), fire=vec3(1.,.09,.034), warm=vec3(1.,.49,.34);
const vec3 cream=vec3(1.,.78,.65), pearl=vec3(1.,.25,.41), violet=vec3(.63,.058,.78);
float sat(float v){return clamp(v,0.,1.);}
float g(float x,float s){x/=max(s,.0001);return exp(-x*x);}
float up(float a,float b,float x){return smoothstep(a,b,x);}
float down(float a,float b,float x){return 1.-smoothstep(a,b,x);}
float hash(vec2 x){
    vec3 b=fract(x.xyx*vec3(.1031,.103,.0973));
    b+=dot(b,b.yzx+33.33);
    return fract((b.x+b.y)*b.z);
}
float n(vec2 x){
    vec2 p=floor(x),f=fract(x);
    f=f*f*(3.-2.*f);
    return mix(mix(hash(p),hash(p+vec2(1,0)),f.x),mix(hash(p+vec2(0,1)),hash(p+1.),f.x),f.y);
}
float fb(vec2 p){
    mat2 m=mat2(1.8,1.21,-1.21,1.8);
    return .548*n(p)+.265*n(m*p)+.127*n(m*m*p)+.06*n(m*m*m*p);
}
float endAge,age,t,seed,load,hit,seal,lit,release,cool,life,shade,bill,detail;
vec2 p,wind;
vec3 glow,ink;
// Sample only this pawn's atlas rectangle. The two texel border keeps a
// neighbouring pawn out of the mantle even at the widest glow radius.
float body(vec2 x){
    vec2 f=x*.5+.5;
    if(min(f.x,f.y)<.017||max(f.x,f.y)>.983)return 0.;
    // The cache camera writes a Vulkan render target. Flip the source
    // coordinate across the complete atlas, not inside the pawn's tile.
    vec2 uv=u._Cut.xy+f*u._Cut.zw;
    return textureLod(_MainTex,vec2(uv.x,1.-uv.y),0.).a;
}
float fringe(vec2 x,float radius,float phase){
    float k=0.;
    for(int i=0;i<12;i++){
        float a=float(i)*pi/6.+phase;
        k+=body(x+radius*vec2(cos(a),sin(a)));
    }
    return k/12.;
}
void coal(float a,vec3 dye){
    ink=mix(ink,dye,sat(a));shade=mix(shade,1.,sat(a));
}
void ignition(){
    if(age>=94.)return;
    float pulse=up(0.,9.,age)*down(21.,68.,age);
    vec2 q=(p+vec2(0.,.51))*vec2(1.,2.66);
    float rad=length(q);
    float a=atan(q.y,q.x+.0001);
    float ring=rad-(.18+.73*up(0.,25.,age)-.38*up(31.,85.,age));
    float arc=.49+.49*sin(3.*a+5.2*t+1.2*sin(5.*a-3.*t));
    float heat=pulse*(.18+.85*arc);
    float seam=ring+.053*bill+.035*detail;
    glow+=heat*(rose*(.94*g(seam,.163)+2.11*g(seam,.062))+cream*2.26*g(seam,.031));
    glow+=rose*.47*pulse*g(rad,.96);
    // Spikes overshoot and collapse in sequence, leaving the central
    // silhouette dark enough to read the face and clothes throughout.
    for(int i=0;i<11;i++){
        float k=hash(vec2(float(i),seed));
        float x=2.*k-1.;
        float h=sat((age-13.*fract(8.7*k))/41.);
        float y=p.y+.55;
        float dx=p.x-x*(.94-.21*h)-.054*bill-.089*sin(3.*y+4.*t+k*6.)*sat(y);
        float crest=(2.13+1.6*fract(5.6*k))*h;
        float plume=up(-.13,.03,y)*down(crest-.24,crest+.1,y)*down(.38,1.,h);
        glow+=plume*(rose*(.52*g(dx,.116)+1.26*g(dx,.023))+pearl*.8*g(dx,.011));
        glow+=up(.07,.4,h)*down(.54,1.,h)*g(y-crest,.074)*g(dx,.033)*cream*2.;
    }
}
void trim(float mask){
    if(length(p)>1.48)return;
    // The two scales of light follow local changes in the cached hair,
    // apparel and body. Keep the hot seam outside the actual alpha edge.
    float wave=sin(8.8*p.y+6.2*p.x+3.84*t+seed+3.16*bill+.83*detail);
    float forge=up(-.46,.68,wave);
    float crest=up(-.75,1.03,p.y);
    float rise=up(5.+24.*crest,20.+31.*crest,age);
    float w=.019+.010*forge+.005*load+.013*hit;
    vec2 h=p+vec2(.046*bill+.022*detail,.039*detail)*(1.+load);
    float edge=fringe(h,w,.082);
    float second=fringe(h,.072+.014*load,.23);
    float broad=fringe(h,.157+.086*load,.09);
    float halo=fringe(h,.39+.15*load,.249);
    float live=rise*lit;
    float flicker=.91+.085*sin(4.*t+seed)+.14*detail;
    float white=up(.082,.428,edge);
    float width=up(.006,.39,second);
    float pulse=g(p.y+.80-age*.049,.27)*down(43.,54.,age);
    float quiver=.26+.74*forge+.31*load;
    float streak=up(.32,.93,sin(14.*p.y-4.9*p.x+5.4*t+bill*3.4));
    float glint=streak*white;
    float fold=g(second-.222,.092)*up(.07,.34,broad);
    float molten=up(-.46,.61,cos(6.2*p.y+2.8*t+seed*.4+3.*bill));
    vec3 dye=mix(rose,fire,.35*load+.31*hit);
    coal(live*sat(.89*broad+.5*width),vec3(.103,.005,.052));
    glow+=live*flicker*(dye*(white*1.03+width*.91+.96*broad+.41*halo)*quiver
         +mix(pearl,cream,.33+.32*load)*white*(.18+2.53*forge+hit*1.76)
         +dye*(1.09*pulse+.68*hit)*sat(2.*broad+halo));
    glow+=live*(white+width)*cream*pulse;
    glow+=live*((cream*1.43+pearl*.49)*glint+fold*molten*(rose*1.8+warm*.83));
    glow+=live*up(.03,.28,broad)*rose*up(.25,.44,bill+detail)*.8;
    float tail=fringe(p-wind*.32*release-vec2(0.,.49*release),.157,.22);
    glow+=cool*tail*violet*(.12+.56*up(.0,.21,bill+detail));
}
void weave(){
    float form=up(14.,37.,age)*down(49.,121.,age);
    float wrapping=up(14.,38.,age)*lit;
    float flare=sat(load+hit);
    // The broad stroke lives on the back shoulder and streams against
    // travel or away from the nearest heat. It is never a fixed circle.
    vec2 dir=wind+vec2(-.015,.16);
    dir/=max(.001,length(dir));
    vec2 perp=vec2(-dir.y,dir.x);
    vec2 q=p-vec2(0.,.13)-vec2(0.,.55*release);
    float l=dot(q,dir),v=dot(q,perp);
    float len=1.09+1.31*flare+.64*form+.38*length(wind)+.51*release;
    float x=l/len;
    float sole=length((p+vec2(0.,.45))*vec2(1.19,2.68));
    coal(lit*up(3.,21.,age)*.51*g(sole,.92),vec3(.109,.014,.033));
    glow+=g(sole,.624)*rose*(.115+.135*load)*lit*up(5.,22.,age);
    vec3 tint=mix(rose,violet,up(697.,746.,endAge));
    if(x>-.06&&x<1.2){
        float sweep=sat(x);
        float shape=up(-.05,.33,x)*down(.58,1.07,x);
        float draw=up(19.+15.*sweep,44.+22.*sweep,age);
        float power=draw*life*(.28+.71*flare+.58*form+.43*cool);
        float curl=.214*sin(5.*x-3.2*t+seed)+.212*sin(3.4*x-1.9*t)+.174*bill;
        float plume=g(v-curl,.42+.24*(1.-sweep))*shape*power;
        coal(.77*plume,vec3(.098,.009,.065));
        glow+=tint*plume*up(-.21,.24,bill+detail)*.43;
        for(int i=0;i<5;i++){
            float b=float(i);
            float h=b/4.;
            float flow=sin(7.*x-3.3*t+b*.94+.61*sin(6.*x-2.64*t));
            float y=v-(h-.49)*(1.14-.41*sweep)-curl*(.54+.55*h)-(.157+.063*h)*flow-.046*detail;
            float cut=down(.44+.18*h,.74+.22*h,x);
            float bright=up(-.58,.42,sin(b*2.3+7.2*x-4.*t+1.6*bill));
            float f=power*cut*up(.016,.25,x)*(.19+.69*bright);
            float fold=up(.22,.84,sin(x*8.3-t*4.42+1.8*b));
            float silk=y+.102*flow+.061*detail;
            glow+=f*(tint*(.48*g(y,.113)+1.38*g(y,.024))+pearl*g(y,.012)*1.34*bright*(1.-release)
                      +tint*fold*(.42*g(silk,.067)+.77*g(silk,.018)));
            glow+=f*cream*.79*g(y,.012)*fold*load*down(.14,.55,x);
        }
    }
    // Wrapping crescents flare at the sides while the front stays open.
    for(int j=0;j<3;j++){
        float b=float(j);
        float spin=p.y+.37-.28*b-.14*sin(2.4*t+b*2.);
        float a=atan(spin,p.x+.0001);
        float wrap=sin(3.*a+b*2.3+t*3.);
        float curve=length(vec2(p.x,spin*1.43))-.54-.159*wrap-.27*form-.14*bill-.062*detail;
        float gate=up(-.18,.83,cos(a-b*2.76+3.*t+2.45*wrap));
        float w=wrapping*gate*(.68*form+.31*flare+.16);
        glow+=w*(tint*(.47*g(curve,.124)+1.68*g(curve,.031))+pearl*g(curve,.015)*.61);
    }
}
void sparks(){
    for(int j=0;j<23;j++){
        float i=float(j),k=hash(vec2(seed,i)),m=fract(7.21*k);
        float lap=fract(k+t*(.38+.29*m));
        float fire=up(.02,.17,lap)*down(.46,1.,lap);
        float side=(k<.5?-1.:1.)*(.28+.75*m);
        vec2 d=p-vec2(side,-.53+2.29*lap)-wind*lap*(.24+load+cool)*m;
        float flick=(.22+.73*load+.81*hit+.48*cool+.7*down(35.,63.,age));
        float spec=g(length(d*vec2(1.,.59)),.011+.014*m);
        glow+=mix(vec3(1.,.31,.107),violet,up(702.,752.,endAge))*spec*fire*flick*life*up(2.,12.,age)*1.95;
    }
}
void main(){
    p=local;
    age=u._Phase.x;t=age/60.;seed=mod(u._Phase.w,128.);
    // Only release cues use the time left. Keep the fabric moving in real time.
    endAge=age-floor(u._Phase.w/128.)+720.;
    wind=u._Flow.xy;
    load=u._Phase.y;
    hit=down(0.,35.,u._Phase.z);
    seal=up(5.,46.,age);
    lit=down(693.,728.,endAge);
    release=up(706.,789.,endAge);
    cool=up(684.,733.,endAge)*down(735.,801.,endAge);
    life=down(732.,801.,endAge);
    float mask=body(p);
    ink=vec3(0.);glow=vec3(0.);shade=0.;
    vec2 drift=p*vec2(2.7,3.)-wind*t*1.37-vec2(.06,1.62)*t+seed;
    bill=fb(drift+fb(.64*drift))-.5;
    detail=fb(3.1*drift+2.1*bill)-.5;
    ignition();weave();sparks();trim(mask);
    // Thin shoulder seams cross the hot wind, then break away from the
    // former silhouette into separate rising filaments as the mantle cools.
    for(int j=0;j<4;j++){
        float i=float(j),k=hash(vec2(seed,i+12.));
        float s=(mod(i,2.)-.5)*2.;
        float y=p.y+.51-release*(.43+.86*k);
        float a=sin(y*5.7-3.1*t+4.1*k);
        float xx=p.x*s-.28-.082*a-.11*bill-.031*detail
                 -.14*sin(y*3.14+k*4.+t*2.)-.057*i;
        xx-=release*(.33+.22*sin(6.*y-4.*t+k*6.));
        float fade=up(.0,.21,y)*down(.78,1.29+.51*k,y);
        float path=up(.04,.86,cos(7.7*y-3.9*t+k*12.+bill));
        float l=fade*path*(lit*(.26+.39*load)+cool*.91)*up(16.,42.,age);
        glow+=l*(mix(rose,violet,cool)*(.59*g(xx,.08)+1.77*g(xx,.024))+
            mix(cream,vec3(.97,.39,.88),cool)*g(xx,.013)*.87);
    }
    vec3 col=1.-exp(-max(glow,vec3(0.)));
    float a=max(shade,max(col.r,max(col.g,col.b)));
    vec3 rgb=ink*(1.-col)+col;
    // Keep the centre clear. A narrow reflection of the hottest
    // seams falls just inside the dark contour of the body.
    float reflection=0.;
    if(mask>.2){
        float inside=1.-fringe(p,.077,.12);
        reflection=lit*seal*inside*up(-.05,.19,bill+.62*detail)*(.43+.51*load);
    }
    float fade=down(3.26,3.78,max(abs(p.x),abs(p.y)));
    result=vec4(clamp(rgb/max(a,.001),0.,1.),a*fade*(1.-.98*mask+reflection));
}

