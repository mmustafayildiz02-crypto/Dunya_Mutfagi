# Bir .blend dosyasındaki koleksiyonu (eğriler mesh e çevrilerek) ortalanmış FBX olarak dışa aktarır.
# Kullanım: blender -b <dosya.blend> --python export_collection_fbx.py -- <KoleksiyonAdı> <cikti.fbx>
import bpy, sys, mathutils
args=sys.argv[sys.argv.index("--")+1:]; colname, out = args[0], args[1]
for sc in bpy.data.scenes:
    if colname in [c.name for c in sc.collection.children_recursive]: bpy.context.window.scene=sc; break
sc=bpy.context.scene
col=bpy.data.collections[colname]
objs=[o for o in col.all_objects if o.type in ('MESH','CURVE')]
bpy.ops.object.select_all(action='DESELECT')
for o in objs:
    o.hide_set(False); o.hide_viewport=False; o.select_set(True)
bpy.context.view_layer.objects.active=objs[0]
curves=[o for o in objs if o.type=='CURVE']
if curves:
    bpy.ops.object.select_all(action='DESELECT')
    for o in curves: o.select_set(True)
    bpy.context.view_layer.objects.active=curves[0]
    bpy.ops.object.convert(target='MESH')
    for o in objs: o.select_set(True)
# merkezle: XY merkez, taban z=0
mn=[1e9]*3; mx=[-1e9]*3
for o in objs:
    for c in o.bound_box:
        w=o.matrix_world@mathutils.Vector(c)
        for i in range(3): mn[i]=min(mn[i],w[i]); mx[i]=max(mx[i],w[i])
off=mathutils.Vector(((mn[0]+mx[0])/2,(mn[1]+mx[1])/2,mn[2]))
for o in objs:
    if o.parent is None or o.parent not in objs: o.location-=off
print("SIZE",[round(mx[i]-mn[i],3) for i in range(3)])
for m in {m for o in objs for m in o.data.materials if m}:
    n=[x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED'] if m.use_nodes else []
    c=n[0].inputs['Base Color'].default_value if n else m.diffuse_color
    print("MAT",m.name,[round(v,3) for v in c[:3]])
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)
print("OK", out, len(objs))
