"""Compare the scene and all prefab instances against the approved pre-overhaul commit."""
import argparse
import math
import re
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SCENE = "Assets/Scenes/NightShift.unity"
NUMBER = r"[-+]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][-+]?\d+)?"
HEADER = re.compile(r"^--- !u!\d+ &(-?\d+)( stripped)?\n(\w+):\n", re.M)
GAMEPLAY = {"PlayerController", "BladeRecall", "Blade", "Pickup", "DropTable", "Health", "UpgradeSystem",
            "ExplosiveBarrel", "Crate", "RusherAI", "BruteAI", "EnemyProjectile", "GuardBotAI", "WaveSpawner", "GameManager"}


def read(path, rev):
    if rev:
        return subprocess.check_output(["git", "show", rev+":"+path], cwd=ROOT).decode("utf-8-sig")
    return (ROOT/path).read_text(encoding="utf-8-sig")


def field(body, key, default=""):
    found = re.search(r"^  "+re.escape(key)+r":[ \t]*(.*)$", body, re.M)
    return found.group(1).strip() if found else default


def file_id(value):
    found = re.search(r"fileID: (-?\d+)",value)
    return int(found.group(1)) if found else 0


def guid(value):
    found = re.search(r"guid: ([\da-f]+)",value)
    return found.group(1) if found else ""


def vector(value):
    return {key:float(v) for key,v in re.findall(r"(\w): ("+NUMBER+r")",value)}


def vec2(value):
    v = vector(value)
    return np.array([v.get("x",0),v.get("y",0)])


class File:
    def __init__(self, source):
        self.parts = {}
        matches = list(HEADER.finditer(source))
        for ix, match in enumerate(matches):
            if not match.group(2):
                self.parts[int(match.group(1))] = (match.group(3), source[match.end():matches[ix+1].start() if ix+1 < len(matches) else None])
        self.transforms = {file_id(field(body,"m_GameObject")):i for i,(typ,body) in self.parts.items()
                           if typ in ("Transform","RectTransform")}
        self.colliders = {file_id(field(body,"m_GameObject")):i for i,(typ,body) in self.parts.items()
                          if typ.endswith("Collider2D")}

    def scan(self, out, scope, prefix="", external=None, overrides=None):
        overrides = overrides or {}
        external = np.eye(3) if external is None else external
        cache = {0: (prefix, external)}

        def absolute(tid):
            if tid not in cache:
                body = self.parts[tid][1]
                go = file_id(field(body,"m_GameObject"))
                name = overrides.get((go,"m_Name"),field(self.parts[go][1],"m_Name"))
                parent, matrix = absolute(file_id(field(body,"m_Father")))
                components = []
                for property_name in ("m_LocalPosition","m_LocalRotation","m_LocalScale"):
                    v = vector(field(body,property_name))
                    for axis in v:
                        v[axis] = float(overrides.get((tid,property_name+"."+axis),v[axis]))
                    components.append(v)
                pos, rot, scale = components
                theta = 2*math.atan2(rot["z"],rot["w"])
                c,s = math.cos(theta),math.sin(theta)
                local = [[c*scale["x"],-s*scale["y"],pos["x"]],[s*scale["x"],c*scale["y"],pos["y"]],[0,0,1]]
                cache[tid] = (parent+"/"+name, matrix @ local)
            return cache[tid]

        for cid,(typ,body) in self.parts.items():
            go = file_id(field(body,"m_GameObject"))
            if go not in self.transforms:
                continue
            path, mat = absolute(self.transforms[go])
            key = (scope,cid)
            if typ.endswith("Collider2D"):
                size = vec2(field(body,"m_Size"))
                if typ == "CircleCollider2D":
                    size[:] = 2*float(field(body,"m_Radius"))
                offset = vec2(field(body,"m_Offset"))
                # Preserve both transformed local axes; matching AABBs alone can hide rotation.
                center = (mat @ [*offset,1])[:2]
                axes = mat[:2,:2] @ np.diag(size)
                shape_state = (field(body,"m_IsTrigger"), field(body,"m_Direction"), field(body,"m_EdgeRadius"), field(body,"m_Enabled"))
                out["colliders"][key] = (path,typ,np.r_[center,axes.ravel()],shape_state)
            elif typ == "SpriteRenderer":
                out["sprites"][key] = (path,np.linalg.norm(mat[:2,:2],axis=0),guid(field(body,"m_Sprite")))
            elif typ == "MonoBehaviour":
                name = field(body,"m_EditorClassIdentifier").split("::")[-1].split(".")[-1]
                if name == "Light2D":
                    out["lights"][path] = body
                elif name == "ShadowCaster2D":
                    out["casters"].append(path)
                    collider_id = self.colliders.get(go)
                    if not collider_id:
                        out["shadow_errors"].append(path+" has no footprint collider")
                    elif field(body,"m_ShadowCastingSource")=="2":
                        if file_id(field(body,"m_ShadowShape2DComponent")) != collider_id:
                            out["shadow_errors"].append(path+" does not reference its footprint collider")
                    else:
                        _, collider = self.parts[collider_id]
                        ext = vec2(field(collider,"m_Size"))/2
                        center = vec2(field(collider,"m_Offset"))
                        corners = sorted(tuple(center+ext*(x,y)) for x in (-1,1) for y in (-1,1))
                        outline = re.search(r"^  m_ShapePath:\n((?:  - \{[^\n]+\}\n)+)", body, re.M)
                        pixels = sorted(tuple(vec2(line)) for line in outline.group(1).splitlines()) if outline else []
                        if len(pixels)!=4 or not np.allclose(pixels,corners,atol=1e-5):
                            out["shadow_errors"].append(path+" shadow differs from collider corners")
                elif name in GAMEPLAY:
                    for k,v in re.findall(r"^  ([a-z]\w*): ("+NUMBER+r")$",body,re.M):
                        if k not in ("serializedVersion", "laserGlowScale", "chargeWarningWidthScale"):
                            value = overrides.get((cid,k),v)
                            k = "bossColliderMultiplier" if k == "bossScale" else k
                            out["tuning"][(scope,cid,k)] = (path,float(value))
        return absolute


def snapshot(rev):
    out = {"colliders":{}, "sprites":{}, "tuning":{}, "lights":{}, "casters":[], "shadow_errors":[]}
    files = {}
    for prefab in sorted((ROOT/"Assets/Prefabs").glob("*.prefab")):
        path = prefab.relative_to(ROOT).as_posix()
        asset_guid = re.search(r"^guid: (\w+)",read(path+".meta",rev),re.M).group(1)
        asset = File(read(path,rev))
        files[asset_guid] = asset
        asset.scan(out,path,prefix="prefab:")
    scene = File(read(SCENE,rev))
    locations = scene.scan(out,SCENE)
    instances = 0
    for iid,(typ,body) in scene.parts.items():
        if typ != "PrefabInstance":
            continue
        instances += 1
        owner = re.search(r"m_TransformParent: (.*)",body)
        parent, matrix = locations(file_id(owner.group(1)))
        modifications = re.findall(r"- target: \{fileID: (-?\d+),[^\n]+\n      propertyPath: ([^\n]+)\n      value: ([^\n]*)",body)
        overrides = {(int(cid),prop):val for cid,prop,val in modifications}
        relevant = [p for (_,p) in overrides if p.startswith(("m_Size","m_Offset","m_Radius","m_Direction"))]
        if relevant:
            raise ValueError("Review new per-instance collider overrides: "+str(relevant))
        files[guid(field(body,"m_SourcePrefab"))].scan(out,str(iid),parent,matrix,overrides)
    out["instances"] = instances
    return out


def eye_centroid(base):
    data = np.asarray(Image.open(base).convert("RGB")).astype(float)
    r,g,b = data.transpose(2,0,1)
    red = (r>140)&(r>1.45*g)&(b>.8*g)&(b>.2*r)
    region = np.zeros_like(red)
    region[30:76,40:78] = True
    red &= region
    components = []
    while red.any():
        y,x = np.argwhere(red)[0]
        queue, component = [(y,x)],[]
        red[y,x] = False
        while queue:
            y,x = queue.pop()
            component.append((y,x))
            for ny,nx in ((y-1,x),(y+1,x),(y,x-1),(y,x+1)):
                if red[ny,nx]:
                    queue.append((ny,nx))
                    red[ny,nx] = False
        components.append(component)
    y,x = np.mean(max(components,key=len),axis=0)
    return x,y


def check(base_revision):
    old, new = snapshot(base_revision),snapshot(None)
    errors = new["shadow_errors"].copy()
    def require(condition, message):
        if not condition:
            errors.append(message)
    for key in old["colliders"].keys() | new["colliders"].keys():
        a,b = old["colliders"].get(key),new["colliders"].get(key)
        require(a and b and a[1] == b[1] and a[3] == b[3] and np.allclose(a[2],b[2],atol=1e-5),
                f"Collider {key}: {a} -> {b}")
    for key,(path,a) in old["tuning"].items():
        b = new["tuning"].get(key)
        require(b and math.isclose(a,b[1],abs_tol=1e-5),f"Tuning {path}.{key[-1]}: {a} -> {b}")
    for path,scale,_ in new["sprites"].values():
        require(np.allclose(scale,np.rint(scale),atol=0.0001),f"Fractional SpriteRenderer {path} {scale}")
    from light_variety import audit
    zones, lighting_errors = audit()
    errors.extend(lighting_errors)
    environmental_count = sum(len(rows) for rows in zones.values())
    lamps = [b for p,b in new["lights"].items() if p.endswith("/Aim Pivot/Flashlight")]
    require(len(lamps)==1 and all(field(lamps[0],p)==value for p,value in
            [("m_PointLightOuterRadius","10"),("m_PointLightOuterAngle","65"),("m_ShadowsEnabled","1")]),
            "Flashlight must enable shadow, 65 degrees, 10 units")
    for path,_,_,_ in new["colliders"].values():
        name = path.rsplit("/",1)[-1]
        if name.startswith(("Wall ","Storage Shelf ","Server Rack ","Steel Support Column","Crate","ExplosiveBarrel")):
            require(path in new["casters"], "Missing footprint shadow: "+path)
    for path in new["casters"]:
        require(not any(part in path for part in ("Kestrel","Rusher","GuardBot","Brute")), "Actor casting a shadow: "+path)
    print(f"{len(old['colliders'])} colliders including {new['instances']} instantiated prefabs; {len(old['tuning'])} original scalar gameplay fields")
    print(f"{len(new['sprites'])} SpriteRenderers; {environmental_count} environmental cookies; {len(new['casters'])} footprint shadow casters")
    boss = read("Assets/Prefabs/Brute.prefab",None)
    origin = vec2(re.search(r"^  laserOriginOffset: (.*)$",boss,re.M).group(1))
    offset_records = re.search(r"^  phaseEyeOffsets:\n((?:  - \{[^\n]+\}\n)+)",boss,re.M)
    phase_offsets = [vec2(v) for v in offset_records.group(1).splitlines()] if offset_records else []
    for i,p in enumerate(sorted((ROOT/"Assets/Art/Sprites48/Enemies").glob("overseer_p[123].png"))):
        x,y = eye_centroid(p)
        expected = np.array([(x+.5)/120-.5,.5-(y+.5)/120])
        require(i < len(phase_offsets) and np.linalg.norm(120*(origin+phase_offsets[i]-expected))<.5,
                f"{p.stem}: serialized beam does not originate inside the central half-pixel")
        print(f"{p.stem} red eye ({x:.2f}, {y:.2f}) top-left pixels; normalized center offset ({expected[0]:.4f}, {expected[1]:.4f})")
    for error in errors:
        print(error,file=sys.stderr)
    return len(errors)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base",default="bd68660")
    args = parser.parse_args()
    if check(args.base):
        sys.exit(1)
    print("SCENE_ART_VERIFY PASS")

