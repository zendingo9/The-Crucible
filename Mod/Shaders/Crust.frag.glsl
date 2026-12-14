#version 450
layout(location=0) in vec2 ground;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Stage; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
layout(set=2,binding=1) uniform sampler2D _Rock; // @default = black
void main(){
    vec2 p=ground-u._Stage.xy;
    float t=u._Stage.z, a=u._Stage.w*1.17;
    vec2 uv=mat2(cos(a),sin(a),-sin(a),cos(a))*p/20.8+.5;
    if(any(greaterThan(abs(uv-.5),vec2(.498))))discard;
    // R holds bevel lighting, G is the width and temperature of the
    // seams and B the footprint. Separate LODs let cracks illuminate
    // adjacent rock without blurring away their incandescent centres.
    vec3 rock=sqrt(max(textureLod(_Rock,uv,.4).rgb,vec3(0.)));
    float bleed=sqrt(max(0.,textureLod(_Rock,uv,3.45).g));
    float d=length(p);
    float tide=.5+.25*sin(1.76*p.x+.73*sin(p.y*2.))+.25*cos(p.y*1.49-.7*p.x);
    float pocket=.53*tide+.47*smoothstep(.14,.41,bleed);
    float cool=smoothstep(5.18,8.53,t+.99*(.68-pocket)+.17*cos(d*.88));
    float lava=max(0.,rock.g-.113-.29*cool)*(1.-cool)*(.91+.43*pocket);
    float hot=pow(lava,2.)*(.88+.13*sin(t*6.3-p.y*2.+d));
    float lift=smoothstep(2.,7.6,d);
    float basin=.67+.33*smoothstep(.2,6.3,d);
    float ash=smoothstep(5.9,7.95,t)*smoothstep(6.6,8.1,d);
    vec3 basalt=mix(vec3(.035,.009,.037),vec3(.045,.019,.051),lift);
    basalt+=vec3(.41,.29,.389)*rock.r*(.48+.62*lift);
    basalt=basalt*basin+ash*rock.r*vec3(.07,.062,.14);
    vec3 ember=vec3(1.,.014,.038)*lava*1.14+vec3(1.,.201,.038)*hot*2.46;
    ember+=vec3(.97,.54,.17)*smoothstep(.47,1.15,hot);
    ember+=vec3(1.,.011,.052)*bleed*bleed*(.47+.29*tide)*(1.-cool);
    // Dust on top is a separate pass. This relief must be legible below
    // the pawns for the whole interval after the column has withdrawn.
    float alpha=rock.b*smoothstep(2.03,2.31,t)*(1.-smoothstep(7.19,8.77,t+.16*rock.r));
    result=vec4(basalt+(1.-exp(-ember)),alpha*.989);
}

