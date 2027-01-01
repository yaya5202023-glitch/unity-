"""Blender 4.3 reference render using exactly the packed geometry imported by Unity."""
import bpy
import math
import struct
import sys
from mathutils import Vector
from pathlib import Path

root = Path(__file__).resolve().parents[2]
source = root / "Assets/Chapter/Resources/AfterClass"
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 56
scene.cycles.use_denoising = False
scene.cycles.max_bounces = 5
scene.cycles.seed = 4
scene.render.resolution_percentage = 100
scene.render.resolution_x, scene.render.resolution_y = 1680, 1050
scene.render.image_settings.file_format = 'JPEG'
scene.render.image_settings.quality = 95
scene.render.filepath = str(root / "Screenshots/v0.9.2/first-period.jpg")
scene.view_settings.view_transform = 'AgX'
scene.view_settings.exposure = -.80
scene.view_settings.look = 'AgX - Medium High Contrast'
scene.world = bpy.data.worlds.new("Overcast sky")
scene.world.use_nodes = True
sky = scene.world.node_tree.nodes.get('Background')
sky.inputs[0].default_value = (.54, .69, 1., 1.)
sky.inputs[1].default_value = .46
atlas = bpy.data.images.load(str(source / "September.png"))


def linear(c):
    return tuple(((k/255+.055)/1.055)**2.4 if k>10 else k/3294.6 for k in c)+(1,)


palette = {}


def surface(c, k):
    if (c, k) in palette:
        return palette[c,k]
    m = bpy.data.materials.new(str((c, k)))
    palette[c,k] = m
    m.use_nodes = True
    nodes, link = m.node_tree.nodes, m.node_tree.links.new
    bs = nodes.get("Principled BSDF")
    bs.inputs['Base Color'].default_value = linear(c)
    bs.inputs['Metallic'].default_value = .82 if k==2 else .01
    bs.inputs['Roughness'].default_value = [.72,.84,.25,.22,.79,.6,.46][k]
    if k==5:
        tex = nodes.new('ShaderNodeTexImage')
        tex.image = atlas
        link(tex.outputs[0],bs.inputs[0])
    coords = nodes.new('ShaderNodeTexCoord')
    size = nodes.new('ShaderNodeVectorMath')
    size.operation = 'MULTIPLY'
    size.inputs[1].default_value = (9,166,87) if k==6 else (1,1,1)
    link(coords.outputs['Object'],size.inputs[0])
    noise = nodes.new('ShaderNodeTexNoise')
    noise.inputs['Scale'].default_value = 2.8 if k==6 else 1460 if k==1 else 3700
    noise.inputs['Detail'].default_value = 6 if k==6 else 2
    noise.inputs['Roughness'].default_value = .68
    link(size.outputs[0],noise.inputs[0])
    if k==6:
        ramp = nodes.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].position=.235
        ramp.color_ramp.elements[0].color=linear((113,74,46))
        ramp.color_ramp.elements[1].position=.78
        ramp.color_ramp.elements[1].color=linear((224,187,139))
        link(noise.outputs[0],ramp.inputs[0])
        link(ramp.outputs[0],bs.inputs[0])
    if k==1:
        bs.inputs['Sheen Weight'].default_value=.28
    bump = nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value = .56 if k==1 else .22
    bump.inputs['Distance'].default_value = .00047 if k==1 else .00012 if k==6 else .000035
    link(noise.outputs[0],bump.inputs['Height'])
    link(bump.outputs[0],bs.inputs['Normal'])
    return m


def packed(label, file, loc, yaw):
    count, length = struct.unpack('<II',file.read(8))
    pos, norm, uvs, colors = [], [], [], []
    for j in range(count):
        x,z,y,nx,nz,ny,kind,u,v,r,g,b = struct.unpack('<3f3bB2H3Bx',file.read(24))
        pos.append((x,y,z))
        norm.append(tuple(Vector((nx,ny,nz)).normalized()))
        uvs.append((u/65535,v/65535))
        colors.append(((r,g,b),kind))
    tris=[(a,b,c) for a,c,b in struct.iter_unpack('<3H',file.read(2*length))]
    data = bpy.data.meshes.new(label)
    data.from_pydata(pos,[],tris)
    data.update()
    mesh = bpy.data.objects.new(label,data)
    scene.collection.objects.link(mesh)
    mesh.location = loc
    mesh.rotation_euler.z = math.radians(yaw)
    layer = data.uv_layers.new()
    slots = {}
    for p in data.polygons:
        ident = colors[p.vertices[0]]
        if ident not in slots:
            slots[ident] = len(slots)
            data.materials.append(surface(*ident))
        p.material_index = slots[ident]
        p.use_smooth=True
        for i in p.loop_indices:
            layer.data[i].uv = uvs[data.loops[i].vertex_index]
    data.normals_split_custom_set_from_vertices(norm)
    return mesh


with (source / "DeskKit.bytes").open("rb") as stream:
    assert stream.read(8)==b"DSK1\x04\0\0\0"
    hero = packed("September",stream,(-.085,-.021,.00006),-11)
    packed("Pouch",stream,(.089,.111,.0001),-7)
    packed("Revision",stream,(.112,-.043,.00009),9)
    packed("Pen",stream,(.011,-.043,.00752),75)

bpy.ops.mesh.primitive_cube_add(size=1,location=(0,0,-.013))
desk = bpy.context.object
desk.dimensions=(.675,.54,.026)
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
desk.data.materials.append(surface((0,0,0),6))
bevel=desk.modifiers.new("Veneer","BEVEL")
bevel.width=.004
bevel.segments=5


def look(obj, target):
    obj.rotation_euler = (Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()


def window(name, position, color, power, sx, sy):
    light = bpy.data.lights.new(name,'AREA')
    light.energy = power
    light.shape='RECTANGLE'
    light.size=sx
    light.size_y=sy
    light.color=color
    obj=bpy.data.objects.new(name,light)
    obj.location = position
    scene.collection.objects.link(obj)
    look(obj,(0,0,0))


window("North window",(-.42,.35,.54),(.59,.79,1.),4.6,.33,.43)
window("Bounce",(.39,-.18,.32),(.64,.83,1.),1.4,.58,.46)
window("Afternoon",(-.46,.088,.39),(1,.83,.62),9.1,.043,.077)
# Shadows of the nearby window reveal the actual height of the rings.
for y in (-.066,.119):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(-.257,y,.21))
    rail=bpy.context.object
    rail.dimensions=(.56,.026,.012)
    rail.rotation_euler.z=math.radians(-27)
    rail.visible_camera=False
    rail.visible_glossy=False
bpy.ops.object.camera_add(location=(.048,-.332,.538))
cam=bpy.context.object
look(cam,(.004,-.001,.009))
cam.data.lens=47
cam.data.clip_start=.003
cam.data.dof.use_dof=True
cam.data.dof.focus_distance=(cam.location-Vector((0,-.022,.01))).length
cam.data.dof.aperture_fstop=7.1
scene.camera=cam
if '--' in sys.argv:
    scene.render.filepath=str(Path(sys.argv[sys.argv.index('--')+1]).resolve())
    scene.render.resolution_percentage=63
    scene.cycles.samples=10
bpy.ops.render.render(write_still=True)
