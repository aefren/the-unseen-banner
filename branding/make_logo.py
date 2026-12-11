"""Generate a flat SVG logo: ten-tooth gear with a serif A inside."""
import math
import sys

C = 256.0
TEETH = 10
R_TIP, R_ROOT, R_HOLE = 232.0, 198.0, 160.0
ROOT_HALF, TIP_HALF = 12.5, 8.5          # degrees, half-width of a tooth
RIVET_R, RIVET_SIZE = 179.0, 8.0

COL = {
    "bg": "#17110e",
    "gear": "#5c4334",
    "rivet": "#8c6a50",
    "hole": "#241a15",
    "spoke": "#3d2d24",
    "edge": "#c2551d",
    "outline": "#17110e",
}


def pt(r, deg):
    a = math.radians(deg)
    return C + r * math.cos(a), C + r * math.sin(a)


def f(p):
    return f"{p[0]:.2f},{p[1]:.2f}"


def gear_path():
    d = []
    for i in range(TEETH):
        t = i * 360.0 / TEETH - 90.0
        r1 = pt(R_ROOT, t - ROOT_HALF)
        t1 = pt(R_TIP, t - TIP_HALF)
        t2 = pt(R_TIP, t + TIP_HALF)
        r2 = pt(R_ROOT, t + ROOT_HALF)
        nxt = pt(R_ROOT, t + 360.0 / TEETH - ROOT_HALF)
        d.append(("M" if i == 0 else "L") + f(r1))
        d.append("L" + f(t1))
        d.append(f"A{R_TIP},{R_TIP} 0 0 1 {f(t2)}")
        d.append("L" + f(r2))
        d.append(f"A{R_ROOT},{R_ROOT} 0 0 1 {f(nxt)}")
    d.append("Z")
    # hole, drawn as a full circle; evenodd punches it out
    a, b = (C - R_HOLE, C), (C + R_HOLE, C)
    d.append(f"M{f(a)}A{R_HOLE},{R_HOLE} 0 1 0 {f(b)}A{R_HOLE},{R_HOLE} 0 1 0 {f(a)}Z")
    return "".join(d)


def letter_a():
    top, base = 134.0, 350.0
    apex_half = 21.0                       # flat top of the A
    foot_out = 96.0                       # outer foot distance from centre
    leg = 46.0                             # horizontal leg width at the baseline
    bar_top, bar_bot = 276.0, 302.0
    slope = (foot_out - apex_half) / (base - top)   # dx per dy, outward

    def outer(y):
        return apex_half + (y - top) * slope

    def inner(y):
        return outer(y) - leg

    y_in_apex = top + (leg - apex_half) / slope     # inner(y) == 0
    L = lambda dx, y: (C - dx, y)
    R = lambda dx, y: (C + dx, y)

    body = [L(apex_half, top), R(apex_half, top), R(outer(base), base),
            R(inner(base), base), R(inner(bar_bot), bar_bot), L(inner(bar_bot), bar_bot),
            L(inner(base), base), L(outer(base), base)]
    counter = [(C, y_in_apex), R(inner(bar_top), bar_top), L(inner(bar_top), bar_top)]

    def poly(ps):
        return "M" + "L".join(f(p) for p in ps) + "Z"

    a_path = poly(body) + poly(counter)

    # slab serifs at the feet
    sh, ext = 14.0, 14.0
    serifs = []
    for side in (-1, 1):
        x_out = C + side * (outer(base) + ext)
        x_in = C + side * (inner(base) - ext * 0.55)
        x0, x1 = sorted((x_out, x_in))
        serifs.append((x0, base - sh + 1, x1 - x0, sh + 4))
    # small serif cap on the apex
    serifs.append((C - apex_half - 9, top - 4, 2 * apex_half + 18, 13))
    return a_path, serifs, (top, base)


def spokes():
    out = []
    for deg in (45, 135, 225, 315):
        p0, p1 = pt(60, deg), pt(R_HOLE + 2, deg)
        out.append(f'<line x1="{p0[0]:.2f}" y1="{p0[1]:.2f}" x2="{p1[0]:.2f}" y2="{p1[1]:.2f}"/>')
    return "".join(out)


def svg(with_bg):
    a_path, serifs, (top, base) = letter_a()
    rivets = "".join(
        f'<circle cx="{pt(RIVET_R, d)[0]:.2f}" cy="{pt(RIVET_R, d)[1]:.2f}" r="{RIVET_SIZE}"/>'
        for d in (-90, 0, 90, 180))
    serif_rects = "".join(
        f'<rect x="{x:.2f}" y="{y:.2f}" width="{w:.2f}" height="{h:.2f}"/>' for x, y, w, h in serifs)
    bg = f'<circle cx="256" cy="256" r="256" fill="{COL["bg"]}"/>' if with_bg else ""
    return f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512" width="512" height="512" role="img" aria-labelledby="t">
<title id="t">Accessible Forge logo: an iron gear with a glowing letter A in the centre</title>
<defs>
<linearGradient id="glow" gradientUnits="userSpaceOnUse" x1="0" y1="{top}" x2="0" y2="{base + 20}">
<stop offset="0" stop-color="#ffd45c"/><stop offset="0.55" stop-color="#f58a20"/><stop offset="1" stop-color="#d8431a"/>
</linearGradient>
</defs>
{bg}
<circle cx="256" cy="256" r="{R_HOLE}" fill="{COL["hole"]}"/>
<path d="{gear_path()}" fill="{COL["gear"]}" fill-rule="evenodd"/>
<circle cx="256" cy="256" r="{R_HOLE + 1.5}" fill="none" stroke="{COL["edge"]}" stroke-width="3"/>
<g fill="{COL["rivet"]}">{rivets}</g>
<g fill="url(#glow)" stroke="{COL["outline"]}" stroke-width="7" stroke-linejoin="miter" paint-order="stroke">
<path d="{a_path}" fill-rule="evenodd"/>{serif_rects}
</g>
<g fill="url(#glow)"><path d="{a_path}" fill-rule="evenodd"/>{serif_rects}</g>
</svg>
'''


if __name__ == "__main__":
    out_dir = sys.argv[1]
    with open(f"{out_dir}/accessible-forge-logo.svg", "w", encoding="utf-8") as fh:
        fh.write(svg(True))
    with open(f"{out_dir}/accessible-forge-logo-transparent.svg", "w", encoding="utf-8") as fh:
        fh.write(svg(False))
    print("ok")
