"""Audit serialized regional Light2D coverage, cookies and spacing in NightShift.unity."""
from collections import Counter, defaultdict
from itertools import combinations
import re

import numpy as np

from verify_scene import File, ROOT, SCENE, field, file_id, guid, read, vec2

COOKIES = ROOT / "Assets/Art/Sprites48/Lighting"


def audit():
    known = {re.search(r"^guid: (\w+)", p.read_text(), re.M)[1]: p.name.split(".")[0] for p in COOKIES.glob("*.png.meta")}
    scene = File(read(SCENE,None))
    zones = defaultdict(list)
    errors = []
    for kind, body in scene.parts.values():
        if kind != "MonoBehaviour" or not field(body,"m_EditorClassIdentifier").endswith(".Light2D"):
            continue
        go = file_id(field(body,"m_GameObject"))
        transform = scene.parts[scene.transforms[go]][1]
        parent = file_id(field(transform,"m_Father"))
        parent_go = file_id(field(scene.parts[parent][1],"m_GameObject")) if parent else 0
        if not parent_go or field(scene.parts[parent_go][1],"m_Name") != "Environmental Lighting":
            continue
        name = field(scene.parts[go][1],"m_Name")
        if name == "Night Ambient":
            continue
        shape = known.get(guid(field(body,"m_LightCookieSprite")))
        if field(body,"m_LightType") != "2" or not shape:
            errors.append(f"{name}: missing registered sprite light cookie")
        location = vec2(field(transform,"m_LocalPosition"))
        scale = vec2(field(transform,"m_LocalScale"))
        size = tuple(np.round(abs(scale)*4, 2)) # all authored cookies are 192px at PPU 48
        zones[name.split()[0]].append((name, location, (round(float(field(body,"m_Intensity")),2), size, shape)))
    for zone in ("Storage","Server","Loading","Security","Corridor","Vent"):
        if not zones[zone]:
            errors.append(f"{zone}: missing fixtures")
    for zone, lamps in zones.items():
        for key, count in Counter(row[2] for row in lamps).items():
            if count>2:
                errors.append(f"{zone}: {count} matching intensity, size and cookie: {key}")
        for a,b,c in combinations(lamps,3):
            for left,mid,right in ((a,b,c),(a,c,b),(b,a,c)):
                # A middle light within 10cm of the exact midpoint is an evenly spaced row.
                if np.linalg.norm((left[1]+right[1])/2-mid[1]) < .10:
                    errors.append(f"{zone}: equally spaced {left[0]}, {mid[0]}, {right[0]}")
    return zones,errors


if __name__=="__main__":
    zones,errors=audit()
    for name,rows in sorted(zones.items()):
        print(f"{name}: {len(rows)} fixtures")
    print("\n".join(errors) if errors else "LIGHT_VARIETY PASS")
    raise SystemExit(int(bool(errors)))
