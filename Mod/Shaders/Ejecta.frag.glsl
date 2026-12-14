#version 450
layout(location=0) in vec4 info;
layout(location=1) in vec3 life;
layout(location=0) out vec4 result;
void main(){
    vec2 q=info.xy;float k=info.z,s=info.w,f=life.x,t=life.y;
    vec3 tint=t<2.04?vec3(1.,.14,.47):vec3(1.,.11,.049);
    float fade=1.-smoothstep(.68,1.,f);
    if(k>1.5){
        float x=abs(q.x);
        float power=life.z*(exp(-f*5.7)+.65*exp(-abs(f-.44)*16.));
        // Arcs retain the seeded forks but have a separate violet ion halo.
        vec3 hue=mix(vec3(.69,.062,1.),vec3(1.,.15,.59),exp(-x*x*9.));
        result=vec4(mix(hue,vec3(1.,.97,.99),exp(-x*x*43.)),min(1.,power*(4.1*exp(-x*x*24.)+.81*exp(-x*x*2.8))));
    }else if(k>.5){
        // Fold two bevels over a charcoal face. Only a few large pieces
        // catch a full backlight as they rise above the molten edge.
        float u=q.x+(.19+.34*s)*q.y,v=q.y-(.37-.24*s)*q.x;
        float d=max(max(abs(u),abs(v)),max(abs(.68*u-.75*v),abs(.72*u+.54*v-.12)));
        float cut=step(.08,u-v*.48)*.142+.22*step(.34,v+.45*u);
        cut+=.29*smoothstep(.42,.48,v-.12*u)*max(.0,1.-abs(u));
        cut+=.41*step(.31,u+.67*v)*step(.29,u-.12*v);
        float rim=smoothstep(.59,.87,d)*(.42+.47*q.x+.23*q.y);
        float light=clamp(.29+.46*s+.25*sin(9.*f+22.*s),.05,1.);
        vec3 rock=vec3(.071,.016,.058)+vec3(.81,.24,.43)*cut*light;
        rock+=mix(tint,vec3(1.,.68,.41),step(.84,d)*.45)*max(.0,rim)*(.56+1.46*light)*(1.-.66*f);
        result=vec4(rock,fade*(1.-smoothstep(.80,.985,d)));
    }else{
        float x=dot(q,q);
        result=vec4(mix(tint,vec3(1.,.97,.77),exp(-x*4.)*1.2),fade*(1.-f*.44)*exp(-x*2.6));
    }
}

