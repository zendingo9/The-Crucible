#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=2) in vec4 tint; // @vertex Color required
layout(location=1) out float visible;
layout(push_constant) uniform Push { mat4 modelMatrix; } obj;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 ground;
void main(){
    vec4 w = obj.modelMatrix*vec4(inPosition,1.0);
    ground = w.xz;
    visible = tint.r;
    gl_Position = camera.ViewProj*w;
}


