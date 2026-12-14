#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=0) out vec2 local;
layout(push_constant) uniform Push { mat4 modelMatrix; } obj;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
void main(){
    vec4 world=obj.modelMatrix*vec4(inPosition,1.);
    local=world.xz;
    gl_Position=camera.ViewProj*world;
}
