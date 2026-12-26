"""Original 3D mesh components, icon stickers and UI textures for Sakura Slice.

Run with Python 3.10+ and Pillow. OBJ components have unit-sized, editable geometry;
Unity assembles them into furniture, ovens, food, props and articulated characters.
"""
from pathlib import Path
import math
import json
import colorsys
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
RES = ROOT / "Assets" / "Resources" / "SakuraSlice"
MESHES = RES / "Meshes"
UI = RES / "UI"
for folder in (MESHES, UI):
    folder.mkdir(parents=True, exist_ok=True)

PI = math.pi


def dot(a, b):
    return sum(x * y for x, y in zip(a, b))


def sub(a, b):
    return tuple(x - y for x, y in zip(a, b))


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2],
            a[0] * b[1] - a[1] * b[0])


def normalized(v):
    length = math.sqrt(dot(v, v))
    return tuple(x / length for x in v) if length > 1e-9 else (0., 1., 0.)


class Mesh:
    def __init__(self):
        self.vertices, self.normals, self.faces = [], [], []

    def vertex(self, point, normal):
        self.vertices.append(point)
        self.normals.append(normalized(normal))
        return len(self.vertices) - 1

    def tri(self, a, b, c):
        n = cross(sub(self.vertices[b], self.vertices[a]), sub(self.vertices[c], self.vertices[a]))
        if dot(n, n) < 1e-12:
            return
        expected = tuple(sum(self.normals[i][j] for i in (a, b, c)) for j in range(3))
        if dot(n, expected) < 0:
            b, c = c, b
        self.faces.append((a, b, c))

    def quad(self, a, b, c, d):
        self.tri(a, b, c)
        self.tri(a, c, d)

    def flat_face(self, points, normal):
        ids = [self.vertex(p, normal) for p in points]
        for i in range(1, len(ids) - 1):
            self.tri(ids[0], ids[i], ids[i + 1])

    def smooth(self):
        """Replace hand-estimated normals with area-weighted ones. Vertices sharing a position share a normal,
        so seams disappear. Use only on shapes that are meant to look round."""
        total = {}
        key = [tuple(round(x, 5) for x in p) for p in self.vertices]
        for a, b, c in self.faces:
            n = cross(sub(self.vertices[b], self.vertices[a]), sub(self.vertices[c], self.vertices[a]))
            for i in (a, b, c):
                t = total.setdefault(key[i], [0., 0., 0.])
                for k in range(3):
                    t[k] += n[k]
        self.normals = [normalized(total[k]) if k in total and dot(total[k], total[k]) > 1e-20 else old
                        for k, old in zip(key, self.normals)]
        return self

    def merge(self, other, scale=(1, 1, 1), at=(0, 0, 0), yaw=0.):
        """Add a copy of another mesh, scaled, turned about Y and moved."""
        first, c, s = len(self.vertices), math.cos(yaw), math.sin(yaw)
        for p, n in zip(other.vertices, other.normals):
            x, y, z = (p[i] * scale[i] for i in range(3))
            u, v, w = (n[i] / scale[i] for i in range(3))
            self.vertex((x * c + z * s + at[0], y + at[1], z * c - x * s + at[2]), (u * c + w * s, v, w * c - u * s))
        self.faces += [tuple(first + i for i in face) for face in other.faces]
        return self

    def warp(self, move):
        self.vertices = [move(*p) for p in self.vertices]
        return self

    def export(self, name):
        path = MESHES / (name + ".obj")
        with path.open("w", encoding="utf-8", newline="\n") as out:
            out.write("# Sakura Slice original procedural mesh\no " + name + "\n")
            for p in self.vertices:
                out.write("v %.6f %.6f %.6f\n" % p)
            for n in self.normals:
                out.write("vn %.6f %.6f %.6f\n" % n)
            out.write("s 1\n")
            for a, b, c in self.faces:
                out.write("f " + " ".join(f"{i + 1}//{i + 1}" for i in (a, b, c)) + "\n")
        return {"id": name, "role": "editable 3D mesh", "path": path.relative_to(ROOT).as_posix(),
                "vertices": len(self.vertices), "triangles": len(self.faces),
                "source": {"kind": "original procedural", "url_or_tool": "Tools/GenerateArt.py"}}


def rounded_cube():
    mesh = Mesh()
    axes = [
        ((1, 0, 0), (0, 1, 0), (0, 0, 1)),
        ((-1, 0, 0), (0, 0, 1), (0, 1, 0)),
        ((0, 1, 0), (0, 0, 1), (1, 0, 0)),
        ((0, -1, 0), (1, 0, 0), (0, 0, 1)),
        ((0, 0, 1), (1, 0, 0), (0, 1, 0)),
        ((0, 0, -1), (0, 1, 0), (1, 0, 0)),
    ]
    # Extra samples at the bevel so large faces are flat and thin highlights read.
    samples = [-.5, -.47, -.425, -.36, -.25, 0, .25, .36, .425, .47, .5]
    n = len(samples)
    for normal, u, v in axes:
        start = len(mesh.vertices)
        for row in samples:
            for col in samples:
                p = tuple(.5 * normal[i] + col * u[i] + row * v[i] for i in range(3))
                core = tuple(max(-.36, min(.36, x)) for x in p)
                rounded_normal = normalized(sub(p, core))
                mesh.vertex(tuple(core[i] + .14 * rounded_normal[i] for i in range(3)), rounded_normal)
        for y in range(n - 1):
            for x in range(n - 1):
                a = start + y * n + x
                mesh.quad(a, a + 1, a + n + 1, a + n)
    return mesh


def lathe(profile, segments=32):
    mesh = Mesh()
    for ring, (radius, y) in enumerate(profile):
        before = profile[max(0, ring - 1)]
        after = profile[min(len(profile) - 1, ring + 1)]
        dr, dy = after[0] - before[0], after[1] - before[1]
        for i in range(segments):
            a = 2 * PI * i / segments
            c, s = math.cos(a), math.sin(a)
            mesh.vertex((radius * c, y, radius * s), (dy * c, -dr, dy * s))
    for ring in range(len(profile) - 1):
        for i in range(segments):
            j = (i + 1) % segments
            mesh.quad(ring * segments + i, ring * segments + j,
                      (ring + 1) * segments + j, (ring + 1) * segments + i)
    return mesh


def sphere():
    return lathe([(.5 * math.sin(PI * i / 20), -.5 * math.cos(PI * i / 20))
                  for i in range(21)], 32)


def torus():
    mesh = Mesh()
    outer, tube, ring_count, sides = .39, .11, 40, 12
    for i in range(ring_count):
        a = 2 * PI * i / ring_count
        for j in range(sides):
            b = 2 * PI * j / sides
            r = outer + tube * math.cos(b)
            mesh.vertex((r * math.cos(a), tube * math.sin(b), r * math.sin(a)),
                        (math.cos(b) * math.cos(a), math.sin(b), math.cos(b) * math.sin(a)))
    for i in range(ring_count):
        for j in range(sides):
            ni, nj = (i + 1) % ring_count, (j + 1) % sides
            mesh.quad(i * sides + j, ni * sides + j, ni * sides + nj, i * sides + nj)
    return mesh


def arch_outline(radius):
    return [(-radius, -.5)] + [
        (radius * math.cos(PI - PI * i / 24), radius * math.sin(PI - PI * i / 24))
        for i in range(25)
    ] + [(radius, -.5)]


def arch(ring):
    mesh = Mesh()
    outer = arch_outline(.5)
    if ring:
        inner = arch_outline(.355)
        for i in range(len(outer) - 1):
            o, n, p, q = outer[i], outer[i+1], inner[i+1], inner[i]
            for z, sign in ((-.5, -1), (.5, 1)):
                mesh.flat_face([(x, y, z) for x, y in (o, n, p, q)], (0, 0, sign))
        for border, invert in ((outer, 1), (inner, -1)):
            for a, b in zip(border, border[1:]):
                normal = (invert * (a[1] - b[1]), invert * (b[0] - a[0]), 0)
                mesh.flat_face([(a[0], a[1], -.5), (b[0], b[1], -.5),
                                (b[0], b[1], .5), (a[0], a[1], .5)], normal)
        for i in (0, -1):
            mesh.flat_face([(outer[i][0], -.5, -.5), (inner[i][0], -.5, -.5),
                            (inner[i][0], -.5, .5), (outer[i][0], -.5, .5)], (0, -1, 0))
    else:
        for z, sign in ((-.5, -1), (.5, 1)):
            mesh.flat_face([(x,y,z) for x,y in outer], (0, 0, sign))
        boundary = outer + [outer[0]]
        for a, b in zip(boundary, boundary[1:]):
            mesh.flat_face([(a[0], a[1], -.5), (b[0], b[1], -.5),
                            (b[0], b[1], .5), (a[0], a[1], .5)],
                           (a[1] - b[1], b[0] - a[0], 0))
    return mesh


def tapered_shape(kind):
    mesh = Mesh()
    sides, rings = 16, 17
    for i in range(rings):
        t = i / (rings - 1)
        y = t - .5
        if kind == "hair":
            width = .45 * math.sin(PI * t) ** .68 * (.43 + .57 * t)
            depth = width * .73
            offset = .21 * (1 - t) ** 2 - .03
            bend = .14 * (1 - t) ** 2
        else:
            width = .46 * math.sin(PI * t) ** (.6 if kind == "petal" else .95)
            width *= .68 + .32 * t if kind == "petal" else 1
            depth = .09 * math.sin(PI * t)
            offset = 0.
            bend = .13 * (t - .3) ** 2
        for j in range(sides):
            angle = 2 * PI * j / sides
            mesh.vertex((offset + width * math.cos(angle), y, bend + depth * math.sin(angle)),
                        (math.cos(angle), (t - .5) * 1.4, math.sin(angle)))
    for i in range(rings - 1):
        for j in range(sides):
            k = (j + 1) % sides
            mesh.quad(i * sides + j, i * sides + k, (i + 1) * sides + k, (i + 1) * sides + j)
    return mesh


# ---------------------------------------------------------------- detail meshes
def wave(x, y, seed=0.):
    """Cheap repeatable bumps in -1..1."""
    return (math.sin(x * 3.1 + seed * 1.7 + 1.3 * math.sin(y * 2.3 + seed)) +
            math.sin(y * 3.7 - seed * 2.1 + 1.1 * math.sin(x * 1.9 - seed))) * .5


def pepperoni():
    """A cupped slice: thick bevelled lip, sunken middle and a slightly wavy edge from the oven."""
    mesh = lathe([(0, -.5), (.38, -.5), (.46, -.34), (.5, 0), (.49, .30), (.45, .48), (.40, .5),
                  (.34, .30), (.22, .10), (0, .04)], 18)

    def cup(x, y, z):
        r, a = math.hypot(x, z), math.atan2(z, x)
        k = 1 + .035 * math.sin(3 * a + .6) + .02 * math.sin(5 * a)
        return x * k, y + r * r * (.55 * math.sin(2 * a + .4) + .25 * math.sin(3 * a)), z * k
    return mesh.warp(cup).smooth()


def basil():
    """A glossy leaf lying in XZ: raised halves, a pressed midrib, side veins and a curled tip."""
    mesh, long, wide = Mesh(), 13, 9
    for side in (1, -1):
        first = len(mesh.vertices)
        for i in range(long):
            t = i / (long - 1)
            half = .33 * math.sin(PI * min(1, t * .93 + .035)) ** .8 * (1.18 - .42 * t)
            for j in range(wide):
                u = j / (wide - 1) * 2 - 1
                dome = .20 * (1 - (abs(u) - .55) ** 2 * 2.2) - .13 * max(0, 1 - abs(u) * 3.2)
                vein = .022 * math.sin((t * 5.5 - abs(u) * 1.1) * 2 * PI) * abs(u)
                y = dome * math.sin(PI * t) ** .6 + vein + .34 * (t - .45) ** 2 * (1 if t > .45 else -.5)
                mesh.vertex((u * half, y + side * .012, t - .5), (0, side, 0))
        for i in range(long - 1):
            for j in range(wide - 1):
                a = first + i * wide + j
                mesh.quad(a, a + 1, a + wide + 1, a + wide)
    top = Mesh()
    top.vertices, top.normals = mesh.vertices, mesh.normals
    top.faces = mesh.faces
    return top.smooth()


def cheese():
    """Melted cheese: an uneven, drooping edge and fifteen bubbles of different sizes."""
    mesh, segments = Mesh(), 48
    rings = [0, .05, .10, .15, .20, .25, .30, .345, .39, .43, .465, .488, .5]
    last = len(rings) - 4
    bubbles = []
    for i in range(15):
        a, r = i * 2.39996, .42 * math.sqrt((i + .5) / 15)
        size = .066 + .046 * ((i * 7) % 5) / 4
        bubbles.append((r * math.cos(a), r * math.sin(a), size, .24 + .30 * ((i * 3) % 4) / 3))

    def height(x, z, k):
        y = .20 + .10 * wave(x * 9, z * 9, 2)
        for bx, bz, size, tall in bubbles:
            d = ((x - bx) ** 2 + (z - bz) ** 2) / (size * size)
            if d < 1:
                y = max(y, y * .4 + .10 + tall * math.sqrt(1 - d))
            elif d < 1.9:
                y -= .07 * (1.9 - d)          # the ring that sinks around each bubble
        return y if k <= last else y * (1, .62, .10)[k - last - 1] + (0, -.10, -.45)[k - last - 1]
    mesh.vertex((0, height(0, 0, 0), 0), (0, 1, 0))
    for k, r in enumerate(rings[1:], 1):
        for i in range(segments):
            a = 2 * PI * i / segments
            edge = 1 + max(0, r - .30) / .20 * (.045 * math.sin(a * 5 + 1) + .035 * math.sin(a * 8 + 2.2) + .02 * math.sin(a * 13))
            x, z = r * edge * math.cos(a), r * edge * math.sin(a)
            mesh.vertex((x, height(x, z, k), z), (0, 1, 0) if k <= last + 1 else (math.cos(a), .4, math.sin(a)))
    ring = lambda k, i: 1 + (k - 1) * segments + i % segments
    for i in range(segments):
        mesh.tri(0, ring(1, i), ring(1, i + 1))
        for k in range(1, len(rings) - 1):
            mesh.quad(ring(k, i), ring(k, i + 1), ring(k + 1, i + 1), ring(k + 1, i))
    return mesh.smooth()


def arch_brick():
    """One hand-made voussoir: narrower at the bottom, with soft corners and a slightly rough face."""
    return rounded_cube().warp(lambda x, y, z: (
        x * (1 + .20 * y) + .012 * wave(y * 5, z * 5, 1), y + .012 * wave(x * 5, z * 4, 4),
        z + (.05 * wave(x * 4, y * 4, 7) if abs(z) > .4 else 0))).smooth()


def rivet():
    return lathe([(0, -.5), (.5, -.5), (.5, -.30), (.46, -.22), (.36, -.20), (.34, 0), (.26, .28), (.14, .45), (0, .5)], 14)


def coal():
    """A broken lump: a sphere pushed in and out, left slightly faceted."""
    return lathe([(.5 * math.sin(PI * i / 7), -.5 * math.cos(PI * i / 7)) for i in range(8)], 9).warp(
        lambda x, y, z: tuple(c * (1 + .15 * wave(x * 5 + y * 3, z * 5 - y * 4, 3)) for c in (x, y, z))).smooth()


def sweep(path, profile, closed_ends=True):
    """Run a moulding profile along a path in XY. Profile points are (outward, z); corners of the profile stay crisp."""
    mesh = Mesh()
    sides = []
    for i, p in enumerate(path):
        a, b = path[max(0, i - 1)], path[min(len(path) - 1, i + 1)]
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        n = ((a[1] - b[1]) / length, (b[0] - a[0]) / length)
        if 0 < i < len(path) - 1:             # keep the width even around a mitred corner
            c = (path[i + 1][0] - p[0], path[i + 1][1] - p[1])
            k = max(.5, abs(n[0] * -c[1] + n[1] * c[0]) / max(1e-9, math.hypot(*c)))
            n = (n[0] / k, n[1] / k)
        sides.append(n)
    for (o0, z0), (o1, z1) in zip(profile, profile[1:]):
        first = len(mesh.vertices)
        for p, n in zip(path, sides):
            normal = (n[0] * (z1 - z0), n[1] * (z1 - z0), o0 - o1)
            for o, z in ((o0, z0), (o1, z1)):
                mesh.vertex((p[0] + n[0] * o, p[1] + n[1] * o, z), normal)
        for i in range(len(path) - 1):
            mesh.quad(first + i * 2, first + i * 2 + 1, first + i * 2 + 3, first + i * 2 + 2)
    if closed_ends:
        for i, sign in ((0, -1), (-1, 1)):
            j = i + 1 if i == 0 else i - 1
            normal = (sign * abs(path[i][0] - path[j][0]), -abs(path[i][1] - path[j][1]), 0)
            mesh.flat_face([(path[i][0] + sides[i][0] * o, path[i][1] + sides[i][1] * o, z) for o, z in profile], normal)
    return mesh


def window_frame():
    """Arched casing with a flat face, a round outer bead and a step down to the glass. Fits a unit window."""
    path = [(x * .92, y * .92 if y > 0 else y) for x, y in arch_outline(.5)]
    return sweep(path, [(-.045, .5), (-.045, -.10), (-.028, -.28), (-.006, -.28), (.0, -.42), (.030, -.42),
                        (.036, -.5), (.052, -.5), (.066, -.36), (.066, .5)])


def baseboard():
    """Ogee skirting with a quarter-round shoe. Unit length along X, height along Y, thickness toward -Z."""
    mesh = Mesh()
    profile = [(-.5, .5), (-.5, -.5), (-.44, -.48), (-.36, -.40), (-.31, -.27), (-.30, -.16), (.16, -.16), (.20, -.21), (.25, -.20),
               (.33, -.05), (.41, .04), (.45, .12), (.5, .14), (.5, .5)]
    for (y0, z0), (y1, z1) in zip(profile, profile[1:]):
        mesh.flat_face([(-.5, y0, z0), (.5, y0, z0), (.5, y1, z1), (-.5, y1, z1)], (0, z1 - z0, y0 - y1))
    for x in (-.5, .5):
        for (y0, z0), (y1, z1) in zip(profile[1:], profile[2:-1]):
            mesh.flat_face([(x, y0, z0), (x, y1, z1), (x, y1, .5), (x, y0, .5)], (x, 0, 0))
    return mesh


def table_leg():
    """Turned leg: square-shouldered top, ring, long vase and a slim ankle."""
    return lathe([(0, -.5), (.24, -.5), (.26, -.46), (.24, -.42), (.30, -.36), (.40, -.18), (.46, 0), (.44, .12), (.32, .24),
                  (.28, .27), (.42, .29), (.46, .315), (.42, .34), (.28, .36), (.32, .39), (.5, .41), (.5, .5), (0, .5)], 18)


def iron_foot():
    """Cast-iron claw foot: a collar for the leg, a ball, and three gripping toes."""
    mesh = lathe([(0, .18), (.24, .18), (.27, .24), (.27, .40), (.31, .43), (.31, .5), (.22, .5), (0, .47)], 14)
    ball = lathe([(.5 * math.sin(PI * i / 8), -.5 * math.cos(PI * i / 8)) for i in range(9)], 12)
    mesh.merge(ball, (.62, .62, .62), (0, -.18, 0))
    for i in range(3):
        a = 2 * PI * i / 3 + PI / 2
        for reach, y, size in ((.17, .14, .32), (.24, -.02, .33), (.29, -.20, .31), (.30, -.37, .26)):
            mesh.merge(ball, (size, size * 1.35, size), (reach * math.cos(a), y, reach * math.sin(a)))
    return mesh


def napkin_fan():
    """Folded paper napkins standing in a holder: thin wavy sheets, each a little out of line."""
    mesh = Mesh()
    for sheet in range(7):
        z0 = (sheet - 3) * .13
        first, lean, rise = len(mesh.vertices), .05 * wave(sheet, 2), .10 * wave(sheet * 2, 5)
        for side in (-1, 1):
            for i in range(9):
                u = i / 8 - .5
                for v in (0, .5, 1):
                    ripple = .035 * math.sin(u * 9 + sheet) * v
                    mesh.vertex((u * .94 + lean * v, v * (.90 + rise - .12 * abs(u)) - .5, z0 + ripple + side * .028), (0, 0, side))
        for side in range(2):
            for i in range(8):
                for v in range(2):
                    a = first + side * 27 + i * 3 + v
                    mesh.quad(a, a + 1, a + 4, a + 3)
        for i in range(8):                    # the folded top edge
            a, c = first + i * 3 + 2, first + 27 + i * 3 + 2
            mesh.flat_face([mesh.vertices[a], mesh.vertices[a + 3], mesh.vertices[c + 3], mesh.vertices[c]], (0, 1, 0))
    return mesh


def peel():
    """Baker's peel along Y: a rounded blade that thins to its lip, a shoulder and a long round handle."""
    mesh, outline = Mesh(), []
    for i in range(13):                       # blade, lip at the top
        a = PI * i / 12
        outline.append((.5 * math.cos(a) * (1 - .10 * math.sin(a) ** 6), .36 + .14 * math.sin(a)))
    outline += [(-.5, .16), (-.45, .06), (-.30, .0), (-.12, -.035), (-.075, -.07)]
    outline = [(-x, y) for x, y in reversed(outline[13:])] [::1] + outline
    n = len(outline)
    for z, sign in ((-.5, -1), (.5, 1)):
        rings = []
        for inset, depth in ((1, .55), (.955, 1.)):
            rings.append([mesh.vertex((x * inset, .2 + (y - .2) * inset, z * depth * (1 if y < .30 else 1 - (y - .30) * 2.6)),
                                      (x * (1 - inset) * 6, 0, sign)) for x, y in outline])
        for i in range(n):
            mesh.quad(rings[0][i], rings[0][(i + 1) % n], rings[1][(i + 1) % n], rings[1][i])
        middle = mesh.vertex((0, .2, z), (0, 0, sign))
        for i in range(n):
            mesh.tri(middle, rings[1][i], rings[1][(i + 1) % n])
    for i in range(n):
        (x0, y0), (x1, y1) = outline[i], outline[(i + 1) % n]
        k0, k1 = (.275 * (1 if y < .30 else 1 - (y - .30) * 2.6) for y in (y0, y1))
        mesh.flat_face([(x0, y0, -k0), (x1, y1, -k1), (x1, y1, k1), (x0, y0, k0)], (y1 - y0, x0 - x1, 0))
    handle = lathe([(0, -.5), (.6, -.5), (.9, -.485), (1, -.46), (.72, -.43), (.62, -.40), (.62, .40), (.55, .5), (0, .5)], 10)
    return mesh.merge(handle, (.085, .47, .55), (0, -.265, 0))


def sakura_branch():
    """A cherry branch that bends twice and thins to its tip, with a knuckle where a twig would leave."""
    mesh, rings, sides = Mesh(), 12, 9
    for i in range(rings):
        t = i / (rings - 1)
        x, y, z = .16 * math.sin(t * PI * 1.35), t - .5, .07 * math.sin(t * PI * 2.1)
        radius = (.105 - .078 * t) * (1 + .22 * math.exp(-((t - .46) / .05) ** 2))
        for j in range(sides):
            a = 2 * PI * j / sides
            bark = 1 + .07 * math.sin(3 * a + i)
            mesh.vertex((x + radius * bark * math.cos(a), y, z + radius * bark * math.sin(a)), (math.cos(a), .1, math.sin(a)))
    for i in range(rings - 1):
        for j in range(sides):
            k = (j + 1) % sides
            mesh.quad(i * sides + j, i * sides + k, (i + 1) * sides + k, (i + 1) * sides + j)
    return mesh.smooth()


def blossom_puff():
    """A cloud of cherry blossom: a ball covered in soft overlapping lobes."""
    lobes = []
    for i in range(26):
        y = 1 - 2 * (i + .5) / 26
        a, r = i * 2.39996, math.sqrt(1 - y * y)
        lobes.append((r * math.cos(a), y, r * math.sin(a), .80 + .20 * ((i * 5) % 7) / 6))

    def puff(x, y, z):
        d = normalized((x, y, z))
        reach = max(size * max(0, 1 - (1 - dot(d, (lx, ly, lz))) * 6.4) ** .5 for lx, ly, lz, size in lobes)
        return tuple(c * (.27 + .26 * reach) for c in d)
    return lathe([(.5 * math.sin(PI * i / 18), -.5 * math.cos(PI * i / 18)) for i in range(19)], 28).warp(puff).smooth()


manifest = {"schema_version": 1, "title": "Sakura Slice", "art_direction_brief": "ART_DIRECTION.md", "assets": []}
for name, model in [
    ("RoundBox", rounded_cube()),
    ("RoundBall", sphere()),
    ("BevelDisc", lathe([(0,-.5),(.36,-.5),(.45,-.46),(.485,-.38),(.5,-.25),(.5,.25),
                        (.485,.38),(.45,.46),(.36,.5),(0,.5)])),
    ("Donut", torus()),
    ("ArchRim", arch(True)),
    ("ArchFill", arch(False)),
    ("HairLock", tapered_shape("hair").smooth()),
    ("Petal", tapered_shape("petal").smooth()),
    ("Leaf", tapered_shape("leaf").smooth()),
    ("PizzaCrust", lathe([(0,-.45),(.35,-.45),(.43,-.43),(.48,-.24),(.5,.12),(.485,.37),
                         (.458,.5),(.416,.45),(.384,.1),(.35,-.12),(0,-.12)], 40)),
    ("FlowerPot", lathe([(0,-.5),(.31,-.5),(.36,-.45),(.43,.3),(.48,.32),(.49,.5),
                         (.41,.5),(.39,.34),(.31,-.24),(0,-.24)])),
    ("ChefCap", lathe([(0,-.5),(.38,-.5),(.4,-.42),(.38,-.12),(.46,0),
                       (.5,.24),(.43,.43),(.29,.5),(0,.5)])),
    ("Pepperoni", pepperoni()),
    ("BasilLeaf", basil()),
    ("BubblyCheese", cheese()),
    ("ArchBrick", arch_brick()),
    ("Rivet", rivet()),
    ("Coal", coal()),
    ("Peel", peel()),
    ("WindowFrame", window_frame()),
    ("Baseboard", baseboard()),
    ("TableLeg", table_leg()),
    ("IronFoot", iron_foot()),
    ("NapkinFan", napkin_fan()),
    ("SakuraBranch", sakura_branch()),
    ("BlossomPuff", blossom_puff()),
]:
    manifest["assets"].append(model.export(name))


INK = "#603B52"
PINK = "#F6A6BA"
RED = "#DF5675"
CREAM = "#FFF0D6"
GOLD = "#FFC56E"
MINT = "#A6D9BF"
PALE = "#FFF8EE"
S = 4


class Sticker:
    def __init__(self):
        self.im = Image.new("RGBA", (128*S, 128*S))
        self.draw = ImageDraw.Draw(self.im)

    @staticmethod
    def _box(box):
        return tuple(round(x*S) for x in box)

    def round(self, box, radius, fill, outline=INK, width=3):
        self.draw.rounded_rectangle(self._box(box), radius=radius*S, fill=fill,
                                    outline=outline, width=width*S)

    def oval(self, box, fill, outline=INK, width=3):
        self.draw.ellipse(self._box(box), fill=fill, outline=outline, width=width*S)

    def poly(self, points, fill, outline=INK, width=3):
        points = [(round(x*S), round(y*S)) for x,y in points]
        self.draw.polygon(points, fill=fill)
        if outline:
            self.draw.line(points + [points[0]], fill=outline, width=width*S, joint="curve")

    def line(self, points, fill=INK, width=4):
        self.draw.line([(round(x*S), round(y*S)) for x,y in points],
                       fill=fill, width=width*S, joint="curve")

    def arc(self, box, start, end, fill=INK, width=4):
        self.draw.arc(self._box(box), start, end, fill=fill, width=width*S)

    def star(self, x, y, size, color=CREAM):
        self.poly([(x,y-size),(x+size*.26,y-size*.28),(x+size,y),(x+size*.28,y+size*.28),
                   (x,y+size),(x-size*.28,y+size*.28),(x-size,y),(x-size*.28,y-size*.28)],
                  color, None)

    def save(self, name):
        path = UI / (name + ".png")
        self.im.resize((128,128), Image.Resampling.LANCZOS).save(path)
        manifest["assets"].append({
            "id": name, "role": "UI sticker", "path": path.relative_to(ROOT).as_posix(),
            "technical": {"dimensions": "128x128", "alpha": True, "anchor": "center", "filtering": "bilinear", "frames": 1},
            "source": {"kind": "original procedural", "url_or_tool": "Tools/GenerateArt.py"},
            "verification": {"native_scale_reviewed": False, "in_engine_reviewed": False, "technical_checks_passed": False}
        })


def flower(st, cx=64, cy=63, size=42):
    for i in range(5):
        a = -PI/2 + i*2*PI/5
        x, y = cx + math.cos(a)*size*.58, cy + math.sin(a)*size*.58
        st.oval((x-size*.45, y-size*.45, x+size*.45, y+size*.45), PINK, INK, 2)
    st.oval((cx-size*.28,cy-size*.28,cx+size*.28,cy+size*.28), GOLD, INK, 2)
    for i in range(4):
        a = i*PI/2
        st.oval((cx+math.cos(a)*5-1.5,cy+math.sin(a)*5-1.5,
                 cx+math.cos(a)*5+1.5,cy+math.sin(a)*5+1.5), "#CA8950", None)


def pizza(st):
    st.poly([(22,35),(105,36),(68,112)], "#CF8950")
    st.poly([(27,42),(101,42),(67,104)], "#FFE28C", RED, 3)
    st.round((18,23,110,46), 11, GOLD, INK, 3)
    for box in [(40,49,58,67),(73,51,91,68),(60,75,76,90)]:
        st.oval(box, RED, "#A83750", 2)
    st.line([(55,60),(60,63)], "#FFE4AF", 2)
    st.star(99,18,8, PINK)


def coin(st):
    st.oval((22,19,111,112), "#C67E38")
    st.oval((17,13,105,103), GOLD)
    st.oval((29,25,93,90), "#F5AA4E", "#FFE79C", 4)
    st.poly([(58,38),(74,38),(74,80),(56,80),(56,51),(48,51)], "#FFF0BC", "#CA7F38", 2)
    st.star(102,16,12,"#FFF0D6")


def oven(st):
    st.round((18,31,111,108), 18, RED)
    st.oval((18,13,111,82), RED)
    st.round((17,52,112,109), 16, RED)
    st.round((33,51,96,95), 20, "#563047", CREAM, 4)
    st.poly([(45,90),(56,65),(64,78),(79,60),(86,90)], "#FFB377", None)
    st.round((21,99,109,112), 6, GOLD)
    st.oval((84,31,97,44), CREAM, INK,2)


def shoe(st):
    st.poly([(17,73),(34,39),(59,48),(72,69),(105,77),(114,94),(108,104),(19,104),(12,91)], PINK)
    st.round((12,88,115,108), 9, CREAM)
    st.line([(37,53),(51,61)], PALE, 5)
    st.line([(30,62),(45,71)], PALE, 5)
    st.oval((84,78,93,87), RED, None)


def table(st):
    st.round((34,55,46,109), 5, "#B87E58")
    st.round((83,55,95,109), 5, "#B87E58")
    st.oval((13,25,115,76), "#C68760")
    st.oval((13,18,115,67), CREAM)
    st.oval((43,28,86,51), PINK, None)
    flower(st, 66, 38, 13)


def chef(st):
    st.round((29,56,99,105), 12, CREAM)
    for box in [(13,23,58,70),(38,12,91,70),(72,23,115,70)]:
        st.oval(box, CREAM)
    st.round((24,66,103,86), 5, PINK)
    st.line([(28,86),(99,86)], INK, 3)
    flower(st, 64, 75, 12)


def tray(st):
    st.oval((15,85,113,107), "#D59B79")
    st.oval((21,30,107,88), PINK)
    st.poly([(21,82),(21,63),(31,42),(50,31),(78,31),(98,45),(107,63),(107,82)], PINK, None)
    st.arc((20,29,107,90), 180, 360, INK, 3)
    st.round((45,24,83,35), 6, GOLD)
    st.oval((42,43,56,56), CREAM, None)
    st.line([(15,88),(113,88)], INK, 4)


def bag(st):
    st.round((23,35,106,112), 10, CREAM)
    st.arc((42,12,86,65),180,360,INK,5)
    st.round((23,35,106,52),5,PINK)
    flower(st,64,78,24)


def sparkle(st):
    st.star(58,66,45,GOLD)
    st.star(89,37,23,PINK)
    st.star(93,91,17,MINT)
    st.star(27,24,12,RED)


def settings(st):
    for i in range(8):
        a = i * PI/4
        x, y = 64 + math.cos(a)*41,64+math.sin(a)*41
        st.round((x-10,y-10,x+10,y+10),4,PINK)
    st.oval((28,28,100,100), PINK)
    st.oval((48,48,80,80), CREAM, INK, 3)


def pause(st):
    st.round((28,23,53,105), 9, RED)
    st.round((75,23,100,105), 9, RED)


def people(st):
    st.oval((13,29,66,83), GOLD)
    st.oval((62,29,115,83), MINT)
    st.round((10,63,69,108), 18, PINK)
    st.round((59,63,118,108), 18, MINT)
    st.oval((24,21,69,68), CREAM)
    st.oval((66,20,108,66), CREAM)
    for x in (38,56,79,96):
        st.oval((x-3,42,x+3,48), INK, None)


def sound(st):
    st.poly([(22,48),(42,48),(65,26),(65,102),(42,79),(22,79)], RED)
    st.arc((54,36,100,93),-70,70,INK,5)
    st.arc((51,22,116,107),-70,70,INK,5)


def upgrade(st):
    st.poly([(25,66),(63,22),(102,66),(83,66),(83,106),(44,106),(44,66)], MINT)
    st.star(97,24,13,GOLD)


def heart(st):
    st.oval((18,19,65,70), PINK)
    st.oval((62,19,109,70), PINK)
    st.poly([(18,51),(63,108),(109,51),(64,43)], PINK, None)
    st.line([(18,53),(63,108),(109,53)], INK, 3)
    st.star(40,36,10,PALE)


def mood(st, value):
    bg = {"happy": "#FFE3A6", "neutral":"#F9E1BB", "impatient":"#FBB8C3", "satisfied":"#B6E3CD"}[value]
    st.oval((17,17,111,111), bg)
    if value == "happy" or value == "satisfied":
        st.arc((35,39,53,56),180,360,INK,4)
        st.arc((75,39,93,56),180,360,INK,4)
        st.arc((45,51,83,84),0,180,INK,5)
    else:
        for x in (43,84):
            st.oval((x-4,46,x+4,58), INK, None)
        if value == "impatient":
            st.line([(30,42),(49,47)], INK,3)
            st.line([(78,47),(96,42)], INK,3)
            st.arc((49,69,79,87),180,360,INK,4)
        else:
            st.line([(52,76),(76,76)], INK,4)
    for x in (33,94):
        st.oval((x-6,65,x+6,73), "#EF91A5", None)


for name, painter in {
    "pizza":pizza, "coin":coin, "oven":oven, "shoe":shoe, "table":table,
    "chef":chef, "tray":tray, "bag":bag, "sparkle":sparkle, "flower":flower,
    "settings":settings, "pause":pause, "people":people, "sound":sound,
    "upgrade":upgrade, "heart":heart,
}.items():
    icon = Sticker()
    painter(icon)
    icon.save(name)

for name in ("happy","neutral","impatient","satisfied"):
    icon = Sticker()
    mood(icon,name)
    icon.save(name)

# White, tintable nine-slice panel and rounded disk.
for name, radius in (("Panel", 20), ("Circle", 64)):
    image = Image.new("RGBA", (128*S,128*S))
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((2*S,2*S,126*S,126*S), radius=radius*S, fill="white")
    image.resize((128,128), Image.Resampling.LANCZOS).save(UI / (name+".png"))

shadow = Image.new("RGBA", (128,128))
pixels = shadow.load()
for y in range(128):
    for x in range(128):
        d = math.sqrt(((x-63.5)/63.5)**2 + ((y-63.5)/63.5)**2)
        pixels[x,y] = (92,52,68,round(150*max(0,1-d*d)**2))
shadow.save(UI / "Shadow.png")

(ROOT / "ASSET_MANIFEST.json").write_text(json.dumps(manifest, indent=2, ensure_ascii=False), encoding="utf-8")
print(f"Generated {len(manifest['assets'])} original mesh and UI asset entries.")
