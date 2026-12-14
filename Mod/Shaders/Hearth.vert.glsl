#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=0) out vec2 local;
layout(push_constant) uniform Push { mat4 modelMatrix; } obj;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
void main(){
    // The original DLL provides a 5.70-cell quad. Keep it unchanged
    // and project a single floor tile instead, even for the fade.
    vec3 tile=inPosition;
    tile.xz=clamp(inPosition.xz/5.70,vec2(-.5),vec2(.5));
    local=tile.xz;
    gl_Position=camera.ViewProj*obj.modelMatrix*vec4(tile,1.);
}
