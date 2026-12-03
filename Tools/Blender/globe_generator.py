# Menü küresini (okyanus + kabarık kıtalar) Natural Earth 110m ülke GeoJSON verisinden üretir.
# Kullanım: blender -b --factory-startup --python globe_generator.py -- <countries.geojson> <cikti.fbx> <cikti.blend>
# Veri: https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/ne_110m_admin_0_countries.geojson
# Yön Unity WorldData.LatLonToDirection ile eşleşir. Türkiye Avrupa sayılır; Rusya/Kazakistan 60°D doğusu Asya.
import bpy, bmesh, json, math, sys, random
from mathutils import Vector
a=sys.argv[sys.argv.index("--")+1:]; geo, out_fbx, out_blend = a
R=1.0; H_TOP=1.025; H_BOT=0.975
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
feats=json.load(open(geo,encoding='utf-8'))['features']
polys=[]  # (continent, name, rings, bbox)
for f in feats:
    p=f['properties']; cont=p['CONTINENT']; name=p['ADMIN']
    if name=='Turkey': cont='Europe'
    g=f['geometry']; parts=g['coordinates'] if g['type']=='MultiPolygon' else [g['coordinates']]
    for part in parts:
        ring=part[0]; xs=[q[0] for q in ring]; ys=[q[1] for q in ring]
        polys.append((cont,name,part,(min(xs),max(xs),min(ys),max(ys))))
def inring(x,y,r):
    c=False; j=len(r)-1
    for i in range(len(r)):
        xi,yi=r[i]; xj,yj=r[j]
        if (yi>y)!=(yj>y) and x<(xj-xi)*(y-yi)/(yj-yi+1e-12)+xi: c=not c
        j=i
    return c
def lookup(lon,lat):
    for cont,name,part,(x0,x1,y0,y1) in polys:
        if x0<=lon<=x1 and y0<=lat<=y1 and inring(lon,lat,part[0]) and not any(inring(lon,lat,h) for h in part[1:]):
            return cont,name
    return None,None
# Unity yönü u=(cos lat sin lon, sin lat, -cos lat cos lon); Blender'da (ux, -uz, uy) olarak kurulur
def latlon(v):
    ux,uy,uz=-v.x,v.z,-v.y
    lat=math.degrees(math.asin(max(-1,min(1,uy/v.length)))); lon=math.degrees(math.atan2(ux,-uz)); return lat,lon
def mat(name,col):
    m=bpy.data.materials.new(name); m.diffuse_color=(*col,1); m.use_nodes=True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(*col,1); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=0.8; return m
M={k:mat('Globe_'+k,c) for k,c in {'Ocean':(0.10,0.42,0.85),'OceanLight':(0.13,0.47,0.88),'Grass':(0.36,0.70,0.22),'GrassLight':(0.50,0.78,0.30),'Sand':(0.93,0.80,0.52),'Savanna':(0.72,0.76,0.36),'Snow':(0.95,0.97,1.0),'Mountain':(0.72,0.62,0.50),'Coast':(1.0,0.83,0.35)}.items()}
def biome(cont,name,lat,lon):
    if name in('Greenland','Antarctica') or cont=='Antarctica' or lat>70: return 'Snow'
    if 27<=lat<=40 and 70<=lon<=100: return 'Mountain'
    if cont=='Africa':
        # Sahra: güney sınırı boylama göre dalgalanır, arada kuru savan kuşağı
        e=15+3.2*math.sin(math.radians(lon)*9+0.7)+1.8*math.sin(math.radians(lon)*23+2.1)+1.0*math.sin(math.radians(lat)*31)
        n=31+2.0*math.sin(math.radians(lon)*13+1.3)   # kuzeyde Akdeniz kıyısı yeşil kalsın
        if e<=lat<=n: return 'Sand'
        if e-4.5<=lat<e or n<lat<=n+2.5: return 'Savanna'
        # Kalahari: yamuk leke
        k=((lat+23)/7.5)**2+((lon-21)/8.5)**2
        w=1+0.28*math.sin(math.atan2(lat+23,lon-21)*3+0.8)
        if k<w*0.75: return 'Sand'
        if k<w*1.35: return 'Savanna'
        return 'Grass'
    if 12<=lat<=37 and 34<=lon<=62: return 'Sand'
    if 25<=lat<=45 and 52<=lon<=70: return 'Sand'
    if 38<=lat<=47 and 92<=lon<=115: return 'Sand'
    if cont=='Oceania' and -32<=lat<=-19 and 118<=lon<=145: return 'Sand'
    if cont=='Africa' and -28<=lat<=-17 and 12<=lon<=25: return 'Sand'
    return 'Grass'
# --- Okyanus
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=5, radius=R*0.995)
oc=bpy.context.object; oc.name='Ocean'; oc.data.materials.append(M['Ocean']); oc.data.materials.append(M['OceanLight'])
random.seed(3)
for f in oc.data.polygons: f.material_index=0; f.use_smooth=True
# --- Kara
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=7, radius=R)
src=bpy.context.object; bm=bmesh.new(); bm.from_mesh(src.data)
info={}
for f in bm.faces:
    c=f.calc_center_median(); lat,lon=latlon(c); cont,name=lookup(lon,lat)
    if cont in (None,'Seven seas (open ocean)'): continue
    if name in('Russia','Kazakhstan') and lon>60: cont='Asia'
    if name=='Russia' and lon<=60: cont='Europe'
    info[f.index]=(cont,biome(cont,name,lat,lon),lat,lon)
bm.faces.ensure_lookup_table()
conts=sorted({v[0] for v in info.values()})
order=['Grass','GrassLight','Sand','Snow','Mountain','Coast','Savanna']
for cont in conts:
    b=bm.copy(); b.faces.ensure_lookup_table()
    keep={i for i,v in info.items() if v[0]==cont}
    pre={f:info[f.index] for f in b.faces if f.index in keep}
    bmesh.ops.delete(b, geom=[f for f in b.faces if f.index not in keep], context="FACES")
    top=list(b.faces); tags={}
    for f in top:
        _,bi,lat,lon=pre[f]
        if bi=='Grass' and ((lat>50 or lat<-25 or (cont=="Africa" and abs(lat-2.5*math.sin(math.radians(lon)*11))<5))): bi='GrassLight'
        tags[f]=bi
    for f in top: f.material_index=order.index(tags[f])
    res=bmesh.ops.extrude_face_region(b, geom=top, use_keep_orig=False)
    newv=[e for e in res['geom'] if isinstance(e,bmesh.types.BMVert)]
    newf=[e for e in res['geom'] if isinstance(e,bmesh.types.BMFace)]
    for v in newv: v.co=v.co.normalized()*R*H_TOP
    for v in b.verts:
        if v not in set(newv): v.co=v.co.normalized()*R*H_BOT
    nf=set(newf)
    for f in b.faces:
        if f not in nf: f.material_index=order.index('Coast')
    bmesh.ops.recalc_face_normals(b, faces=b.faces)
    me=bpy.data.meshes.new('Land_'+cont.replace(' ','')); b.to_mesh(me); b.free()
    ob=bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(ob)
    for k in order: me.materials.append(M[k])
    for p in me.polygons: p.use_smooth=False
    print('CONT',cont,len(keep))
bm.free(); bpy.data.objects.remove(src)
bpy.ops.wm.save_as_mainfile(filepath=out_blend)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=out_fbx, use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)
print('OK')
