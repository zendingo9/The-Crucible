#version 450
layout(location=0) in vec3 position; // @vertex Position required
layout(location=2) in vec4 color; // @vertex Color required
layout(location=3) in vec4 uv; // @vertex TexCoord0 required
layout(push_constant) uniform Push {mat4 modelMatrix;} model;
layout(set=0,binding=0) uniform VertexUniforms {mat4 ViewProj;} camera;

layout(location=0) out vec4 info;
layout(location=1) out vec3 life;
void main(){
    float t=model.modelMatrix[1][1]-1., a=t-position.y;
    vec2 p=position.xz;
    bool bolt=color.x>.88, rock=color.x>.63||(color.x>.14&&color.x<.37), end=color.x>.4;
    float duration=bolt?.265:(rock?.58: .27)+color.g*(rock?1.17:.87);
    float f=a/duration;
    info=vec4(uv.xy,bolt?2.:(rock?1.:0.),color.b);
    life=vec3(f,t,color.g);
    if(f<0.||f>=1.){gl_Position=vec4(2.,2.,2.,1.);return;}
    if(bolt){
        p+=uv.x*(color.ba*2.-1.)*(.115+.182*color.g);
    }else{
        float s=color.a;
        vec2 dir=normalize(p);
        float run=(.38+color.b*color.b*4.7)*(end?.82:1.);
        float height=(rock?3.5:6.)*duration*duration*(end?.53:1.);
        float h=height*4.*f*(1.-f);
        if(!rock&&!end)h=height*f*1.48;
        p+=dir*run*f+vec2(-.085*h,h);
        float spin=32.*color.b+a*(s-.5)*14.;
        vec2 q=rock ? vec2(sin(spin),cos(spin)) : normalize(dir*run+vec2(-.08,1.)*height*(end?4.*(1.-2.*f):1.48));
        vec2 size=rock?vec2(.72,1.)*(.043+.165*s*s*s+.335*pow(s,20.)):vec2(.035+.035*s,.072+.29*s*s);
        p+=mat2(q.y,-q.x,q.x,q.y)*(size*uv.xy);
    }
    gl_Position=camera.ViewProj*model.modelMatrix*vec4(p.x,0.,p.y,1.);
}
