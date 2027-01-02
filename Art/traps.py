"""Makes the traps of the stone hall, and paints them.

    blender -b --factory-startup --python Art/traps.py
    blender -b --factory-startup --python Art/model.py -- Traps

The first writes Art/Traps.blend and Resources/Textures/Traps.png, the second packs the models for the game. Nothing in here comes from anybody else.
In the picture the alpha says what a spot is: half is plain, full glows.
"""
import bpy, bmesh, math, os, random, sys
from mathutils import Matrix, Vector, noise

here = os.path.dirname(os.path.abspath(__file__))
SIZE, SAMPLES = 1024, 24
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = SAMPLES
scene.cycles.use_denoising = False
STONE, IRON, HOT, DARK = range(4)
HOOK, WALL, WALL_TOP = 8.4, 4.45, 5.95   # how high the ball hangs from, and where the top of a wall is: out from the middle, and up


# ---------- Paint ----------
def paint(name, low, high, scale, edge, cracks=0.0, molten=0.0, glow=0.0):
    """low, high: its colours. edge: how worn its edges are. cracks: how deep they are, and molten: how many of them burn. glow: all of it burns."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    new, join = t.nodes.new, t.links.new

    def math_(op, a, b=None, clamp=True):
        n = new('ShaderNodeMath'); n.operation = op; n.use_clamp = clamp
        for i, v in enumerate((a, b)):
            if v is None: continue
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: join(v, n.inputs[i])
        return n.outputs[0]

    def blend(f, a, b, how='MIX'):
        n = new('ShaderNodeMix'); n.data_type = 'RGBA'; n.blend_type = how
        for s, v in ((n.inputs[0], f), (n.inputs[6], a), (n.inputs[7], b)):
            if hasattr(v, 'links') or isinstance(v, bpy.types.NodeSocket): join(v, s)
            else: s.default_value = v if isinstance(v, (int, float)) else (*v, 1)
        return n.outputs[2]

    def spread(v, a, b):
        n = new('ShaderNodeMapRange'); join(v, n.inputs[0]); n.inputs[1].default_value = a; n.inputs[2].default_value = b
        return n.outputs[0]

    at = new('ShaderNodeTexCoord').outputs['Object']
    def grain(size, detail=8):
        n = new('ShaderNodeTexNoise'); join(at, n.inputs['Vector']); n.inputs['Scale'].default_value = size; n.inputs['Detail'].default_value = detail
        return n.outputs[0]
    big, fine = grain(scale), grain(scale * 9)
    c = blend(spread(big, 0.34, 0.68), low, high)
    c = blend(0.55, c, blend(spread(fine, 0.3, 0.7), (0.55,) * 3, (1.35,) * 3), 'MULTIPLY')
    # worn edges are bright, and dirt lies in the corners
    soft = new('ShaderNodeBevel'); soft.samples = 8; soft.inputs[0].default_value = 0.045
    dot = new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; join(soft.outputs[0], dot.inputs[0]); join(new('ShaderNodeNewGeometry').outputs['Normal'], dot.inputs[1])
    worn = math_('MULTIPLY', spread(dot.outputs['Value'], 0.99, 0.86), spread(fine, 0.35, 0.6))
    c = blend(math_('MULTIPLY', worn, edge), c, tuple(min(1, v * 2.1 + 0.08) for v in high))
    ao = new('ShaderNodeAmbientOcclusion'); ao.samples = 8; ao.inputs['Distance'].default_value = 0.35
    c = blend(math_('SUBTRACT', 1, spread(ao.outputs['AO'], 0.15, 0.95)), c, tuple(v * 0.22 for v in low))
    burn = None
    if cracks:
        bent = new('ShaderNodeVectorMath'); bent.operation = 'ADD'; join(at, bent.inputs[0])
        n = new('ShaderNodeTexNoise'); join(at, n.inputs['Vector']); n.inputs['Scale'].default_value = 2.4
        s = new('ShaderNodeVectorMath'); s.operation = 'SCALE'; join(n.outputs['Color'], s.inputs[0]); s.inputs['Scale'].default_value = 0.55; join(s.outputs[0], bent.inputs[1])
        v = new('ShaderNodeTexVoronoi'); v.feature = 'DISTANCE_TO_EDGE'; join(bent.outputs[0], v.inputs['Vector']); v.inputs['Scale'].default_value = cracks
        gap = v.outputs['Distance']
        c = blend(spread(gap, 0.10, 0.015), c, tuple(v * 0.16 for v in low))
        if molten:
            here_ = spread(grain(0.85, 2), 0.62 - molten * 0.3, 0.70 - molten * 0.3)
            burn = math_('MULTIPLY', spread(gap, 0.055, 0.022), here_)
    if glow:
        burn = new('ShaderNodeValue').outputs[0]; burn.default_value = 1
    if burn is not None:
        c = blend(burn, c, (1, 0.055, 0.022))
    out = new('ShaderNodeEmission'); join(c, out.inputs[0]); out.name = 'colour'
    shine = new('ShaderNodeEmission'); shine.name = 'glow'
    if burn is not None: join(burn, shine.inputs[0])
    else: shine.inputs[0].default_value = (0, 0, 0, 1)
    end = new('ShaderNodeOutputMaterial'); join(out.outputs[0], end.inputs[0]); end.name = 'end'
    new('ShaderNodeTexImage').name = 'sheet'
    return m


paints = [
    paint('Stone', (0.020, 0.023, 0.034), (0.070, 0.078, 0.105), 1.6, 0.6, cracks=1.15, molten=1.0),
    paint('Iron', (0.013, 0.015, 0.023), (0.048, 0.054, 0.074), 3.2, 0.8),
    paint('Hot', (1, 0.05, 0.02), (1, 0.05, 0.02), 1, 0, glow=1),
    paint('Dark', (0.006, 0.007, 0.011), (0.012, 0.013, 0.02), 2, 0),
]
plain = paint('Dressed', (0.022, 0.025, 0.036), (0.062, 0.070, 0.095), 1.9, 0.7, cracks=0.9)
paints.append(plain)
DRESSED = 4
made = []


# ---------- Shapes ----------
class Shape:
    def __init__(self, name, weight):
        """weight: how finely it is painted, next to the others."""
        self.name, self.weight, self.b = name, weight, bmesh.new()

    def add(self, build, paint, at=Matrix()):
        before = set(self.b.faces)
        points = set(self.b.verts)
        build(self.b)
        for f in set(self.b.faces) - before: f.material_index = paint
        fresh = [v for v in self.b.verts if v not in points]
        bmesh.ops.transform(self.b, matrix=at, verts=fresh)
        return fresh

    def box(self, paint, low, high, round_=0.04):
        low, high = Vector(low), Vector(high)
        def build(b):
            r = bmesh.ops.create_cube(b, size=1)
            bmesh.ops.transform(b, matrix=Matrix.Translation((low + high) / 2) @ Matrix.Diagonal((*(high - low), 1)), verts=r['verts'])
            if round_: bmesh.ops.bevel(b, geom=list({e for v in r['verts'] for e in v.link_edges}), offset=round_, segments=1, affect='EDGES')
        return self.add(build, paint)

    def cone(self, paint, at, along, r1, r2, length, sides=8):
        turn = Vector((0, 0, 1)).rotation_difference(Vector(along)).to_matrix().to_4x4()
        return self.add(lambda b: bmesh.ops.create_cone(b, cap_ends=True, segments=sides, radius1=r1, radius2=r2, depth=length), paint, Matrix.Translation(Vector(at)) @ turn @ Matrix.Translation((0, 0, length / 2)))

    def spike(self, at, along, r, length, hot=0.4, sides=6):
        """An iron point that is red hot towards its end."""
        along = Vector(along).normalized(); cut = length * (1 - hot)
        self.cone(IRON, at, along, r, r * hot, cut, sides)
        self.cone(HOT, Vector(at) + along * cut, along, r * hot, 0.004, length * hot, sides)

    def ring(self, paint, at, wide, tall, thick, turn=Matrix(), around=14, sides=6):
        """A link: a tube bent into a loop that is taller than it is wide."""
        def build(b):
            rows = []
            for i in range(around):
                a = 2 * math.pi * i / around; out = Vector((math.cos(a), 0, math.sin(a))); mid = Vector((math.cos(a) * (wide - thick), 0, math.copysign(abs(math.sin(a)) ** 0.75, math.sin(a)) * (tall - thick)))
                rows.append([b.verts.new(mid + (out * math.cos(q) + Vector((0, 1, 0)) * math.sin(q)) * thick) for q in (2 * math.pi * k / sides for k in range(sides))])
            for i in range(around):
                for k in range(sides): b.faces.new((rows[i][k], rows[i][(k + 1) % sides], rows[(i + 1) % around][(k + 1) % sides], rows[(i + 1) % around][k]))
        return self.add(build, paint, Matrix.Translation(Vector(at)) @ turn)

    def done(self, smooth=35):
        bmesh.ops.recalc_face_normals(self.b, faces=self.b.faces)
        mesh = bpy.data.meshes.new(self.name); self.b.to_mesh(mesh); self.b.free()
        o = bpy.data.objects.new(self.name, mesh); scene.collection.objects.link(o)
        for m in paints: mesh.materials.append(m)
        bpy.context.view_layer.objects.active = o; o.select_set(True)
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(smooth)); o.select_set(False)
        o['weight'] = self.weight; made.append(o)


def boulder():
    s = Shape('Boulder', 1.0)
    points = s.add(lambda b: bmesh.ops.create_icosphere(b, subdivisions=4, radius=1), STONE)
    flats = [Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1))).normalized() for _ in range(26)]
    for v in points:   # hewn: round, with its bulges broken off flat
        n = v.co.normalized(); far = 1.0 + 0.10 * noise.noise(n * 1.3) + 0.045 * noise.noise(n * 4.1 + Vector((7, 0, 0)))
        for f in flats:
            k = n.dot(f)
            if k > 0.1: far = min(far, 0.945 / k)
        v.co = n * far * 1.27
    s.done(28)

def ball():
    s = Shape('WreckingBall', 1.1)
    s.add(lambda b: bmesh.ops.create_icosphere(b, subdivisions=3, radius=0.82), IRON)
    for turn in (Matrix(), Matrix.Rotation(math.pi / 2, 4, 'Z')):   # two bands round it
        s.add(lambda b: bmesh.ops.create_cone(b, cap_ends=True, segments=28, radius1=0.875, radius2=0.875, depth=0.2), IRON, turn @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    for up, n, off in ((0, 8, 0), (-0.62, 5, 0.3), (0.55, 5, 0.6)):
        for i in range(n):
            a = 2 * math.pi * i / n + off; r = math.sqrt(1 - up * up); d = Vector((math.cos(a) * r, math.sin(a) * r, up)); s.spike(d * 0.78, d, 0.15, 0.40, 0.45)
    s.spike((0, 0, -0.78), (0, 0, -1), 0.16, 0.36, 0.45)
    s.cone(IRON, (0, 0, 0.76), (0, 0, 1), 0.3, 0.2, 0.2, 10)
    s.ring(IRON, (0, 0, 1.02), 0.15, 0.17, 0.05)
    s.done()

def chain():
    s = Shape('ChainLinks', 0.9)
    for i in range(4): s.ring(IRON, (0, 0, -0.125 - i * 0.25), 0.105, 0.172, 0.036, Matrix.Rotation(math.pi / 2 * (i % 2), 4, 'Z'), 12, 6)
    s.done(50)

def gantry():
    s = Shape('Gantry', 0.45); side, foot = WALL, WALL_TOP - HOOK   # it stands on the walls
    s.box(IRON, (-side - 0.5, -0.24, 0.12), (side + 0.5, 0.24, 0.62), 0.05)
    for k in (-1, 1):
        s.box(IRON, (k * side - 0.24, -0.24, foot), (k * side + 0.24, 0.24, 0.14), 0.05)
        s.box(IRON, (k * side - 0.38, -0.55, foot - 0.05), (k * side + 0.38, 0.55, foot + 0.22), 0.05)
        s.cone(IRON, (k * (side - 0.1), 0, foot + 1.0), (-k, 0, 1), 0.15, 0.15, 2.2, 4)
    for x in (-side, -2.2, 2.2, side): s.box(IRON, (x - 0.14, -0.3, 0.06), (x + 0.14, 0.3, 0.68), 0.03)
    s.box(IRON, (-0.42, -0.33, 0.0), (0.42, 0.33, 0.72), 0.05)
    for y in (-0.335, 0.335): s.box(HOT, (-0.3, y - 0.012, 0.32), (0.3, y + 0.012, 0.40), 0)
    s.ring(IRON, (0, 0, -0.03), 0.16, 0.16, 0.05)
    s.done()

def ram():
    s = Shape('Ram', 0.8); tall, half, deep = 2.0, 0.75, 0.28   # deep: how far its teeth stick out
    s.box(DRESSED, (deep + 0.3, -half + 0.06, 0.05), (5.2, half - 0.06, tall - 0.06), 0.07)
    s.box(IRON, (deep, -half, 0.02), (deep + 0.42, half, tall), 0.06)
    for x in (1.9, 3.3): s.box(IRON, (x - 0.13, -half, 0.03), (x + 0.13, half, tall - 0.01), 0.04)
    for y in (-0.42, 0.42):
        s.box(HOT, (deep + 0.42, y - 0.035, tall - 0.08), (5.0, y + 0.035, tall - 0.045), 0)
    for y in (-0.47, 0, 0.47):
        for z in (0.38, 1.0, 1.62): s.spike((deep + 0.02, y, z), (-1, 0, 0), 0.17, 0.30, 0.5, 4)
    s.done()

def frame():
    s = Shape('RamFrame', 0.6); half, tall, out = 0.84, 2.1, 0.32
    s.box(DARK, (-0.07, -half, 0), (0.02, half, tall), 0)
    for y in (-1, 1):
        s.box(IRON, (-out, min(y * half, y * (half + 0.24)), 0), (0.04, max(y * half, y * (half + 0.24)), tall + 0.2), 0.05)
        s.box(HOT, (-out - 0.012, y * (half + 0.12) - 0.03, 0.35), (-out + 0.01, y * (half + 0.12) + 0.03, tall - 0.15), 0)
    s.box(IRON, (-out - 0.04, -half - 0.32, tall), (0.04, half + 0.32, tall + 0.32), 0.06)
    for i in range(-2, 3): s.spike((-0.16, i * 0.42, tall + 0.3), (0, 0, 1), 0.075, 0.30, 0.0001)
    s.done()

spots = [(x, y) for x in (-0.33, 0, 0.33) for y in (-0.33, 0, 0.33)]

def plate():
    s = Shape('SpikePlate', 0.8)
    s.box(IRON, (-0.495, -0.495, -0.05), (0.495, 0.495, 0.035), 0.03)
    for x, y in spots:
        s.cone(HOT, (x, y, 0.030), (0, 0, 1), 0.135, 0.135, 0.008, 8)
        s.cone(DARK, (x, y, 0.032), (0, 0, 1), 0.105, 0.105, 0.010, 8)
    s.done()

def bed():
    s = Shape('SpikeBed', 1.0)
    for n, (x, y) in enumerate(spots): s.spike((x, y, 0), (0, 0, 1), 0.085, 0.90 - 0.07 * (n % 2), 0.36)
    s.done()

def dart_wall():
    s = Shape('DartWall', 0.55); half, tall, out = 0.95, 2.2, 0.30   # a slab in front of the wall
    s.box(DRESSED, (-out, -half, 0), (0.04, half, tall), 0.05)
    for y in (-1, 1): s.box(IRON, (-out - 0.08, min(y * half, y * (half + 0.2)), 0), (0.04, max(y * half, y * (half + 0.2)), tall + 0.05), 0.05)
    s.box(IRON, (-out - 0.1, -half - 0.26, tall), (0.04, half + 0.26, tall + 0.22), 0.05)
    for y in (-1, 0, 1): s.spike((-0.14, y * 0.7, tall + 0.2), (0, 0, 1), 0.08, 0.26, 0.0001)
    s.done()

def dart_holes():
    s = Shape('DartHoles', 0.9)   # its middle is where they come out, and the face of the slab is at 0
    s.box(IRON, (-0.14, -0.92, -0.34), (0.02, 0.92, 0.34), 0.05)
    for z in (-0.15, 0.15):
        for i in range(4):
            y = (i - 1.5) * 0.42 + (0.1 if z > 0 else -0.1)
            s.cone(HOT, (-0.135, y, z), (-1, 0, 0), 0.125, 0.105, 0.03, 8); s.cone(DARK, (-0.15, y, z), (-1, 0, 0), 0.08, 0.08, 0.02, 8)
    s.done()

def dart():
    s = Shape('Dart', 1.2)   # it flies along -X, and its point is at 0
    s.spike((0.42, 0, 0), (-1, 0, 0), 0.085, 0.42, 0.6, 4)
    s.cone(IRON, (0.38, 0, 0), (1, 0, 0), 0.040, 0.034, 0.77, 5)
    for a in range(3):
        turn = Matrix.Rotation(2 * math.pi * a / 3, 4, 'X'); fin = s.box(IRON, (0.88, -0.010, 0.02), (1.13, 0.010, 0.095), 0); bmesh.ops.transform(s.b, matrix=turn, verts=fin)
    s.done()

def grate():
    s = Shape('FireGrate', 0.9)
    s.box(HOT, (-0.47, -0.47, -0.05), (0.47, 0.47, 0.012), 0)   # what burns under it
    for k in (-1, 1):
        s.box(IRON, (min(k * 0.5, k * 0.40), -0.5, -0.05), (max(k * 0.5, k * 0.40), 0.5, 0.075), 0.02)
        s.box(IRON, (-0.41, min(k * 0.5, k * 0.40), -0.05), (0.41, max(k * 0.5, k * 0.40), 0.075), 0.02)
    for x in (-0.24, 0, 0.24): s.box(IRON, (x - 0.045, -0.41, -0.02), (x + 0.045, 0.41, 0.06), 0.015)
    s.box(IRON, (-0.41, -0.05, -0.02), (0.41, 0.05, 0.052), 0.015)
    s.done()

def portcullis():
    s = Shape('Portcullis', 0.5); side, tall, n = 4.0, 2.75, 13   # its points are at 0
    for i in range(n):
        x = -side + 0.1 + (2 * side - 0.2) * i / (n - 1)
        s.box(IRON, (x - 0.085, -0.085, 0.36), (x + 0.085, 0.085, tall - 0.1), 0.025); s.spike((x, 0, 0.40), (0, 0, -1), 0.13, 0.40, 0.55, 4)
    for z in (0.52, 1.12, 1.72): s.box(IRON, (-side, -0.11, z - 0.075), (side, 0.11, z + 0.075), 0.025)
    s.box(IRON, (-side, -0.19, tall - 0.5), (side, 0.19, tall), 0.05)
    for y in (-0.195, 0.195): s.box(HOT, (-side + 0.5, y - 0.01, tall - 0.29), (side - 0.5, y + 0.01, tall - 0.21), 0)
    for x in (-2.6, 2.6): s.ring(IRON, (x, 0, tall + 0.08), 0.16, 0.18, 0.05)
    s.done()

def rail():
    s = Shape('GateRail', 0.45); tall = WALL_TOP   # what the gate runs in, against the wall
    s.box(DRESSED, (-0.34, -0.5, 0), (0.06, 0.5, 0.5), 0.05)
    for y in (-1, 1): s.box(IRON, (-0.30, min(y * 0.16, y * 0.42), 0.3), (0.06, max(y * 0.16, y * 0.42), tall), 0.04)
    s.box(DARK, (-0.12, -0.2, 0.3), (0.06, 0.2, tall), 0)
    for z in (1.5, 3.1, 4.7): s.box(IRON, (-0.35, -0.47, z - 0.09), (0.06, 0.47, z + 0.09), 0.03)
    s.box(IRON, (-0.4, -0.52, tall - 0.3), (0.06, 0.52, tall + 0.02), 0.05)
    s.done()

def weak_slab():
    s = Shape('WeakSlab', 1.0); middle = Vector((0.07, -0.05)); deep = 0.42   # a metre of floor in pieces. The cracks go right through
    rim = [Vector(p) for p in ((-0.5, -0.5), (-0.12, -0.5), (0.5, -0.5), (0.5, 0.06), (0.5, 0.5), (0.1, 0.5), (-0.5, 0.5), (-0.5, -0.1))]
    for i, a in enumerate(rim):
        b_, mid = rim[(i + 1) % len(rim)], middle + Vector((random.uniform(-0.05, 0.05), random.uniform(-0.05, 0.05)))
        parts = [[mid, a.lerp(mid, 0.45), b_.lerp(mid, 0.45)], [a.lerp(mid, 0.45), a, b_, b_.lerp(mid, 0.45)]] if i % 3 else [[mid, a, b_]]
        for shape in parts:
            heart = sum(shape, Vector((0, 0))) / len(shape); top = random.uniform(0.022, 0.06); lean = Vector((random.uniform(-0.03, 0.03), random.uniform(-0.03, 0.03)))
            def build(b, shape=shape, heart=heart, top=top, lean=lean):
                inner = [p + (heart - p).normalized() * 0.03 for p in shape]
                up = [b.verts.new((p.x, p.y, top + (p - heart).dot(lean))) for p in inner]; down = [b.verts.new((p.x, p.y, -deep)) for p in inner]
                b.faces.new(up); b.faces.new(down[::-1]); k = len(up)
                for j in range(k): b.faces.new((down[j], down[(j + 1) % k], up[(j + 1) % k], up[j]))
            s.add(build, DRESSED)
    s.done(20)

random.seed(4)
for make in (boulder, ball, chain, gantry, ram, frame, plate, bed, dart_wall, dart_holes, dart, grate, portcullis, rail, weak_slab): make()

# ---------- Onto one sheet ----------
def select(objects):
    for o in scene.objects: o.select_set(o in objects)
    bpy.context.view_layer.objects.active = objects[0]

for o in made:
    select([o]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.0, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT'); o.data.uv_layers.active.name = 'UVMap'
select(made); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
for o in made:
    for p in o.data.uv_layers.active.data: p.uv *= o['weight']
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(margin=0.003, rotate=True, scale=True); bpy.ops.object.mode_set(mode='OBJECT')

for i, o in enumerate(made): o.location = (i * 30, 0, 0)   # apart, or they shade each other
sheets = {}
for what in ('colour', 'glow'):
    img = sheets[what] = bpy.data.images.new(what, SIZE, SIZE, alpha=False, float_buffer=False)
    img.colorspace_settings.name = 'sRGB' if what == 'colour' else 'Non-Color'
    for m in paints:
        t = m.node_tree; t.nodes['sheet'].image = img; t.nodes.active = t.nodes['sheet']; t.links.new(t.nodes[what].outputs[0], t.nodes['end'].inputs[0])
    select(made); bpy.ops.object.bake(type='EMIT', margin=6, use_clear=True)
for o in made: o.location = (0, 0, 0)

import numpy as np
c, g = (np.array(sheets[k].pixels[:], dtype=np.float32).reshape(-1, 4) for k in ('colour', 'glow'))
c[:, 3] = 0.5 + 0.5 * np.clip(g[:, 0], 0, 1)
out = bpy.data.images.new('Traps', SIZE, SIZE, alpha=True); out.alpha_mode = 'CHANNEL_PACKED'; out.pixels.foreach_set(c.ravel()); out.file_format = 'PNG'
target = os.path.join(here, '..', 'Assets', 'RealmRun', 'Resources', 'Textures', 'Traps.png'); out.filepath_raw = target; out.save()

# ---------- As the game wants it ----------
face = bpy.data.materials.new('Traps'); face.use_nodes = True; n = face.node_tree.nodes.new('ShaderNodeTexImage'); n.image = out
face.node_tree.links.new(n.outputs[0], face.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
for o in made:
    o.data.materials.clear(); o.data.materials.append(face)
    for p in o.data.polygons: p.material_index = 0
    print('TRAP', o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), 'triangles', [round(v, 2) for v in o.dimensions])
for m in paints: bpy.data.materials.remove(m)
for i in sheets.values(): bpy.data.images.remove(i)
out.filepath = '//../Assets/RealmRun/Resources/Textures/Traps.png'
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(here, 'Traps.blend'), compress=True)
