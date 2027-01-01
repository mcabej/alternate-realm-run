import bpy,math,os
def toon(name,img,cut=True):
    """The game's own light (Figure.shader, without the night), so what I see here is what he looks like there"""
    m=bpy.data.materials.new(name); m.use_nodes=True; m.use_backface_culling=False; t=m.node_tree; t.nodes.clear(); N=t.nodes.new; L=t.links.new
    im=N('ShaderNodeTexImage'); im.image=img; vc=N('ShaderNodeVertexColor'); vc.layer_name='Color'
    mix=N('ShaderNodeMixRGB'); mix.blend_type='MULTIPLY'; mix.inputs[0].default_value=1; L(im.outputs[0],mix.inputs[1]); L(vc.outputs[0],mix.inputs[2])
    g=N('ShaderNodeNewGeometry'); d=N('ShaderNodeVectorMath'); d.operation='DOT_PRODUCT'; L(g.outputs['Normal'],d.inputs[0]); d.inputs[1].default_value=(-0.28,-0.466,0.839)
    r=N('ShaderNodeMapRange'); r.interpolation_type='SMOOTHSTEP'; r.inputs[1].default_value=-0.05; r.inputs[2].default_value=0.6; L(d.outputs['Value'],r.inputs[0])
    sh=N('ShaderNodeMixRGB'); sh.inputs[1].default_value=(0.24,0.27,0.5,1); sh.inputs[2].default_value=(1.2,1.15,1.05,1); L(r.outputs[0],sh.inputs[0])
    lit=N('ShaderNodeMixRGB'); lit.blend_type='MULTIPLY'; lit.inputs[0].default_value=1; L(mix.outputs[0],lit.inputs[1]); L(sh.outputs[0],lit.inputs[2])
    glow=N('ShaderNodeMapRange'); glow.inputs[1].default_value=0.52; glow.inputs[2].default_value=1; L(im.outputs[1],glow.inputs[0])
    gl=N('ShaderNodeMixRGB'); L(glow.outputs[0],gl.inputs[0]); L(lit.outputs[0],gl.inputs[1]); L(mix.outputs[0],gl.inputs[2])
    em=N('ShaderNodeEmission'); L(gl.outputs[0],em.inputs[0]); tr=N('ShaderNodeBsdfTransparent'); gt=N('ShaderNodeMath'); gt.operation='GREATER_THAN'; gt.inputs[1].default_value=0.25; L(im.outputs[1],gt.inputs[0]); ms=N('ShaderNodeMixShader'); L(gt.outputs[0],ms.inputs[0]); L(tr.outputs[0],ms.inputs[1]); L(em.outputs[0],ms.inputs[2]); o=N('ShaderNodeOutputMaterial'); L(ms.outputs[0],o.inputs[0]); m.surface_render_method='DITHERED'; return m
def stage(bg=(0.06,0.06,0.09)):
    sc=bpy.context.scene; sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=8; sc.view_settings.view_transform='Standard'; w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(*bg,1)
    c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera=c; c.data.type='ORTHO'; return c
def shot(c,path,x,z,w,rx,ry,turn=0,at_y=0):
    """turn 0: from the front, he looks along -Y"""
    a=math.radians(turn); sc=bpy.context.scene; c.data.ortho_scale=w if rx>=ry else w*ry/rx; c.location=(x+math.sin(a)*10,at_y-math.cos(a)*10,z); c.rotation_euler=(math.pi/2,0,a); sc.render.resolution_x=rx; sc.render.resolution_y=ry; sc.render.filepath=path; bpy.ops.render.render(write_still=True)
