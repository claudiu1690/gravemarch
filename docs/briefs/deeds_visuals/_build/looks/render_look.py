# Look preview render (mock only): Blender -b -P render_look.py -- frost|bone [yaw]
# Imports the owned Sidekick parts from the setup looks survey, binds them to one rig, poses arms down,
# recolours the shipped colour maps per Domain (GearLooks.Classify port), renders 3/4 view on transparent film.
import bpy, sys, math, colorsys, os
from mathutils import Matrix, Vector
argv = sys.argv[sys.argv.index("--") + 1:]
LOOK = argv[0]; YAW = float(argv[1]) if len(argv) > 1 else 32
R = "E:/Projects/Gravemarch/Assets/Synty/SidekickCharacters/"
MO = R + "Resources/Meshes/"
OUT = os.path.dirname(os.path.abspath(__file__)).replace("\\", "/")
def K(n, s): return MO + f"Outfits/FantasyKnights/SK_FANT_KNGT_{n:02d}_{s}_HU01.fbx"
def B(n, s): return MO + f"Outfits/FantasySkeletons/SK_FANT_SKTN_{n:02d}_{s}_SN01.fbx"
def H(s): return MO + f"Species/Humans/SK_HUMN_BASE_01_{s}_HU01.fbx"
KMAP = R + "Characters/FantasyKnights/FantasyKnights_01/Textures/T_FantasyKnights_01ColorMap.png"
SMAP = R + "Characters/FantasySkeletons/FantasySkeletons_01/Textures/T_FantasySkeletons_01ColorMap.png"
K01 = [K(1, s) for s in ("11AUPL", "12AUPR", "13ALWL", "14ALWR", "15HNDL", "16HNDR", "17HIPS", "20FOTL", "21FOTR")]
HEAD = [H(s) for s in ("01HEAD", "03EBRL", "04EBRR", "05EYEL", "06EYER", "07EARL", "08EARR")]
LOOKS = {
  "frost": dict(parts=[K(5, "22AHED"), K(6, "10TORS"), K(6, "29ASHL"), K(6, "30ASHR"), K(1, "31AEBL"), K(1, "32AEBR"),
                       K(1, "33AKNL"), K(1, "34AKNR"), K(4, "18LEGL"), K(4, "19LEGR"), K(2, "24ABAC")] + K01,
                rim=(0.55, 0.85, 1.0)),
  "bone": dict(parts=[B(7, "22AHED"), B(5, "29ASHL"), B(5, "30ASHR"), B(5, "33AKNL"), B(5, "34AKNR"), K(6, "10TORS"),
                      K(2, "18LEGL"), K(2, "19LEGR"), B(4, "24ABAC")] + K01,
               rim=(1.0, 0.86, 0.62)),
}
def classify(r, g, b):
    h, s, v = colorsys.rgb_to_hsv(r, g, b)
    k = min(max(v / 0.55, 0.45), 1.45)
    if s < 0.22 or (0.5 < h < 0.72 and s < 0.35): return "metal", k
    if 0.10 <= h <= 0.17 and s > 0.45 and v > 0.6: return "gilt", k
    if h <= 0.12 and s > 0.2 and v <= 0.55: return "leather", k
    if h >= 0.92 and s > 0.2 and v <= 0.35: return "leather", k
    return "cloth", k
PAL = {
  "frost": dict(metal=(0.70, 0.78, 0.86), leather=(0.20, 0.27, 0.36), gilt=(0.86, 0.92, 0.98), cloth=(0.40, 0.62, 0.80)),
  "bone":  dict(metal=(0.80, 0.73, 0.57), leather=(0.17, 0.11, 0.07), gilt=(0.30, 0.22, 0.15), cloth=(0.30, 0.20, 0.13)),
}
def srgb2lin(c): return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
def recolour(src, look, name):
    return bpy.data.images.load(f"{OUT}/{name}.png")
def mat(name, image):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; bsdf = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = image; t.interpolation = "Closest"
    nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.62
    return m
bpy.ops.wm.read_factory_settings(use_empty=True)
L = LOOKS[LOOK]
mk = mat("kmap", recolour(KMAP, LOOK, "kmap_" + LOOK))
ms = mat("smap", recolour(SMAP, LOOK, "smap_" + LOOK))
mh = mat("skin", bpy.data.images.load(KMAP))
rig = None
for f in L["parts"] + HEAD:
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=f)
    new = [o for o in bpy.data.objects if o not in before]
    arm = [o for o in new if o.type == "ARMATURE"][0]
    if rig is None: rig = arm
    for o in new:
        if o.type == "MESH":
            o.data.materials.clear()
            o.data.materials.append(mh if "HUMN" in f else (ms if "SKTN" in f else mk))
            for md in o.modifiers:
                if md.type == "ARMATURE": md.object = rig
            mw = o.matrix_world.copy(); o.parent = rig; o.matrix_world = mw
            for p in o.data.polygons: p.use_smooth = True
    if arm is not rig: bpy.data.objects.remove(arm)
# pose: arms down, slight elbow bend, weight on one leg
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="POSE")
def rot_world(bn, axis, deg):
    pb = rig.pose.bones[bn]
    bpy.context.view_layer.update()
    M = rig.matrix_world @ pb.matrix
    head = M.translation.copy()
    Rw = Matrix.Translation(head) @ Matrix.Rotation(math.radians(deg), 4, axis) @ Matrix.Translation(-head)
    pb.matrix = rig.matrix_world.inverted() @ Rw @ M
    bpy.context.view_layer.update()
# figure out which world direction the left arm points
CHILD = {"upperarm_l": "lowerarm_l", "upperarm_r": "lowerarm_r", "lowerarm_l": "hand_l", "lowerarm_r": "hand_r"}
def bone_dir(bn):
    bpy.context.view_layer.update()
    M = rig.matrix_world
    return ((M @ rig.pose.bones[CHILD[bn]].head) - (M @ rig.pose.bones[bn].head)).normalized()
dl = bone_dir("upperarm_l"); dr = bone_dir("upperarm_r")
print("ARMDIR", dl, dr)
fwd = Vector((0, -1, 0))
for side, d in (("l", dl), ("r", dr)):
    # rotate so the arm swings down toward -Z by ~68 deg, about the axis perpendicular to arm and Z
    ax = d.cross(Vector((0, 0, -1))).normalized()
    rot_world("upperarm_" + side, ax, 70)
    dl2 = bone_dir("lowerarm_" + side)
    ax2 = dl2.cross(fwd).normalized()
    rot_world("lowerarm_" + side, ax2, -14)
bpy.ops.object.mode_set(mode="OBJECT")
# bounds
bpy.context.view_layer.update()
pts = []
dg = bpy.context.evaluated_depsgraph_get()
for o in bpy.data.objects:
    if o.type == "MESH":
        e = o.evaluated_get(dg); me = e.to_mesh()
        pts += [e.matrix_world @ v.co for v in list(me.vertices)[::7]]
        e.to_mesh_clear()
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
ctr = (mn + mx) / 2; ht = mx.z - mn.z
print("BOUNDS", mn, mx)
sc = bpy.context.scene
# floor: dark disc to catch shadow
bpy.ops.mesh.primitive_circle_add(vertices=64, radius=ht * .6, fill_type="NGON", location=(ctr.x, ctr.y, mn.z))
fl = bpy.context.object; fm = bpy.data.materials.new("floor"); fm.use_nodes = True
fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.02, 0.022, 0.026, 1)
fm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
fl.data.materials.append(fm); fl.is_shadow_catcher = True
# camera: 3/4 view, slightly above
cam = bpy.data.cameras.new("cam"); cam.lens = 85
co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co
yaw = math.radians(YAW); dist = ht * 2.75
# character faces -Y (Synty forward after import); orbit around Z
pos = Vector((ctr.x + math.sin(yaw) * dist, ctr.y - math.cos(yaw) * dist, ctr.z + ht * .18))
co.location = pos
look = Vector((ctr.x, ctr.y, ctr.z + ht * .02))
co.rotation_euler = (look - pos).to_track_quat("-Z", "Y").to_euler()
def light(kind, loc, energy, col, size=1.0):
    ld = bpy.data.lights.new(kind, "AREA"); ld.energy = energy; ld.color = col; ld.size = size
    lo = bpy.data.objects.new(kind, ld); sc.collection.objects.link(lo); lo.location = loc
    lo.rotation_euler = (Vector((ctr.x, ctr.y, ctr.z)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
light("key", (ctr.x + 2.2, ctr.y - 2.4, ctr.z + 2.0), 260, (1.0, 0.9, 0.78), 1.6)
light("fill", (ctr.x - 2.6, ctr.y - 1.6, ctr.z + 0.6), 40, (0.75, 0.8, 0.95), 2.5)
light("rim", (ctr.x - 1.6, ctr.y + 2.2, ctr.z + 1.4), 700, L["rim"], 1.2)
light("rim2", (ctr.x + 1.8, ctr.y + 2.0, ctr.z + 0.6), 180, L["rim"], 1.0)
w = bpy.data.worlds.new("w"); w.use_nodes = True
w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.03, 0.03, 0.035, 1)
w.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.6
sc.world = w
sc.render.engine = "CYCLES"; sc.cycles.samples = 96; sc.cycles.use_denoising = True
try: sc.cycles.device = "GPU"
except Exception: pass
sc.render.film_transparent = True
sc.render.resolution_x = 900; sc.render.resolution_y = 1350; sc.render.resolution_percentage = 100
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast" if "AgX - Medium High Contrast" in [i.name for i in bpy.types.ColorManagedViewSettings.bl_rna.properties["look"].enum_items] else "None"
sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
sc.render.filepath = f"{OUT}/look_{LOOK}.png"
bpy.ops.render.render(write_still=True)
print("DONE", sc.render.filepath)
