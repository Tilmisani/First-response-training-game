"""Generates the wound decal and water effect textures (CC0, made for this project).

Each wound gets three 512 px maps: <name>.png (colour + coverage alpha), <name>_n.png (tangent-space
normal map from a height field) and <name>_g.png (smoothness in R: high where the tissue is moist).
The images are clinical training illustrations, not photographs: colours follow first-aid teaching
references (red, moist, blistered partial-thickness burns; a gaping laceration with a glistening bed;
a charred electrical entry wound with a smaller exit; raised pale urticarial wheals with red flare).

Usage: python make_effect_textures.py <output folder>
"""
import os
import sys

import numpy as np
from PIL import Image

N = 1024
rng = np.random.default_rng(7)
yy, xx = np.mgrid[0:N, 0:N] / (N - 1) * 2 - 1   # -1..1, x along the limb, y across


def noise(scale, octaves=4, seed=0):
    """Smooth fractal value noise in 0..1."""
    r = np.random.default_rng(seed)
    out = np.zeros((N, N))
    amp, total = 1.0, 0.0
    for o in range(octaves):
        cells = int(scale * 2 ** o) + 2
        grid = r.random((cells, cells))
        gy, gx = np.mgrid[0:N, 0:N] / N * (cells - 1)
        x0, y0 = gx.astype(int), gy.astype(int)
        fx, fy = gx - x0, gy - y0
        fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
        x1, y1 = np.minimum(x0 + 1, cells - 1), np.minimum(y0 + 1, cells - 1)
        v = (grid[y0, x0] * (1 - fx) + grid[y0, x1] * fx) * (1 - fy) + (grid[y1, x0] * (1 - fx) + grid[y1, x1] * fx) * fy
        out += v * amp
        total += amp
        amp *= .5
    return out / total


def smooth(edge0, edge1, x):
    t = np.clip((x - edge0) / np.maximum(edge1 - edge0, 1e-6), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    return a + (np.asarray(b) - a) * t[..., None]


def normal_map(height, strength):
    gy, gx = np.gradient(height)
    strength = strength * N / 512          # strengths were tuned at 512 px
    n = np.dstack([-gx * strength, gy * strength, np.ones_like(height)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * .5 + .5


def save(folder, name, colour, alpha, height, gloss, strength=60, depth=False):
    if depth:
        # Height for parallax (0 = deepest, .5 = skin level, 1 = raised).
        h = np.clip(height * .5 + .5, 0, 1)
        Image.fromarray((np.dstack([h, h, h]) * 255).astype(np.uint8), 'RGB').save(os.path.join(folder, name + '_h.png'))
    rgba = np.dstack([np.clip(colour, 0, 1), np.clip(alpha, 0, 1)])
    Image.fromarray((rgba * 255).astype(np.uint8), 'RGBA').save(os.path.join(folder, name + '.png'))
    Image.fromarray((normal_map(height, strength) * 255).astype(np.uint8), 'RGB').save(os.path.join(folder, name + '_n.png'))
    g = np.clip(gloss, 0, 1)
    Image.fromarray((np.dstack([g, g, g]) * 255).astype(np.uint8), 'RGB').save(os.path.join(folder, name + '_g.png'))
    print('wrote', name)


def hives(folder):
    """Urticaria: raised pale-centred wheals with red flare, irregular and partly merging."""
    flare = np.zeros((N, N))
    wheal = np.zeros((N, N))
    for _ in range(26):
        cx, cy = rng.uniform(-.85, .85), rng.uniform(-.85, .85)
        rad = rng.uniform(.05, .17)
        warp = noise(6, 2, seed=int(rng.integers(1000))) - .5
        d = np.sqrt(((xx - cx) / 1.2) ** 2 + (yy - cy) ** 2) / rad + warp * .6
        wheal = np.maximum(wheal, 1 - smooth(.6, 1.0, d))
        flare = np.maximum(flare, 1 - smooth(.8, 1.9, d))
    colour = mix(np.broadcast_to(np.array([.86, .42, .40]), (N, N, 3)), [.93, .76, .70], wheal * .75)
    alpha = np.clip(flare * .75 + wheal * .25, 0, 1) * (1 - smooth(.85, 1.0, np.maximum(np.abs(xx), np.abs(yy))))
    save(folder, 'Hives', colour, alpha, wheal * .5, wheal * .35 + .15, 40)


def blood_soak(folder):
    """Blood soaking through gauze: a darker centre and a lighter, wicking fringe."""
    n1 = noise(6, seed=8)
    r = np.sqrt((xx / .8) ** 2 + (yy / .55) ** 2) + (n1 - .5) * .45
    core = 1 - smooth(.15, .55, r)
    fringe = 1 - smooth(.45, .80, r)
    colour = mix(np.broadcast_to(np.array([.56, .09, .11]), (N, N, 3)), [.36, .03, .05], core)
    Image.fromarray((np.dstack([colour, fringe * .85]) * 255).astype(np.uint8), 'RGBA').save(os.path.join(folder, 'BloodSoak.png'))
    print('wrote BloodSoak')


def blood_pool(folder):
    """Pooled blood on the floor: irregular outline, dark centre, a couple of satellite drops."""
    n1 = noise(4, seed=9)
    r = np.sqrt(xx ** 2 + (yy * 1.2) ** 2) + (n1 - .5) * .35 + (noise(11, seed=13) - .5) * .12
    pool = 1 - smooth(.62, .70, r)
    for cx, cy, rad in ((.78, .3, .06), (-.7, -.45, .045), (.55, -.7, .03)):
        pool = np.maximum(pool, 1 - smooth(rad * .8, rad, np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)))
    colour = mix(np.broadcast_to(np.array([.42, .03, .05]), (N, N, 3)), [.26, .01, .03], 1 - smooth(.1, .6, r))
    Image.fromarray((np.dstack([colour, pool]) * 255).astype(np.uint8), 'RGBA').save(os.path.join(folder, 'BloodPool.png'))
    print('wrote BloodPool')


def water_shapes(folder):
    a = np.arctan2(yy, xx)
    r = np.sqrt(xx ** 2 + yy ** 2)
    n1 = noise(10, seed=11)
    # Foam ring where the stream lands on skin: bright, broken, bubbly.
    ring = np.exp(-((r - .55) / .16) ** 2) * (.55 + .45 * n1) + (1 - smooth(.0, .3, r)) * .5
    ring *= 1 - smooth(.85, 1.0, r)
    Image.fromarray((np.dstack([np.ones((N, N, 3)), np.clip(ring, 0, 1)]) * 255).astype(np.uint8), 'RGBA').save(os.path.join(folder, 'FoamRing.png'))
    # Drain swirl: logarithmic spiral arms fading towards the plughole.
    arms = .5 + .5 * np.cos(3 * (a + np.log(r + .05) * 2.4))
    swirl = arms ** 3 * smooth(.08, .25, r) * (1 - smooth(.7, 1.0, r)) * (.7 + .3 * n1)
    Image.fromarray((np.dstack([np.ones((N, N, 3)), np.clip(swirl, 0, 1)]) * 255).astype(np.uint8), 'RGBA').save(os.path.join(folder, 'DrainSwirl.png'))
    # Floor puddle outline.
    edge = r + (noise(2, seed=12) - .5) * .45 + (noise(9, seed=14) - .5) * .12
    puddle = 1 - smooth(.62, .72, edge)
    Image.fromarray((np.dstack([np.ones((N, N, 3)), puddle]) * 255).astype(np.uint8), 'RGBA').save(os.path.join(folder, 'PuddleMask.png'))
    print('wrote water shapes')


def periodic_noise(octaves, seed, base=2):
    """Seamless (tiling) smooth noise in 0..1: integer-frequency waves with random phases."""
    r = np.random.default_rng(seed)
    u, v = (xx + 1) / 2, (yy + 1) / 2
    out = np.zeros((N, N))
    total = 0.0
    for o in range(octaves):
        f = base * 2 ** o
        amp = .5 ** o
        for _ in range(6):
            fx, fy = r.integers(-f, f + 1), r.integers(-f, f + 1)
            if fx == 0 and fy == 0:
                continue
            out += amp * np.cos(2 * np.pi * (fx * u + fy * v) + r.uniform(0, 2 * np.pi))
            total += amp
    return np.clip(out / total * 1.6 * .5 + .5, 0, 1)


def hives_tile(folder):
    """Seamless urticaria: raised wheals with pale centres and a red flare, irregular, merging into
    polycyclic plaques in places. Tiles every ~7.5 cm on the skin; coverage is broken up further by
    vertex alpha on the skinned overlay."""
    u, v = (xx + 1) / 2, (yy + 1) / 2
    field = np.zeros((N, N))
    r = np.random.default_rng(31)
    warp = (periodic_noise(3, 32, 3) - .5)
    for _ in range(34):
        cx, cy = r.uniform(0, 1), r.uniform(0, 1)
        rad = r.uniform(.035, .10)
        stretch = r.uniform(.75, 1.35)
        dx = (u - cx + .5) % 1 - .5
        dy = (v - cy + .5) % 1 - .5
        d = np.sqrt((dx * stretch) ** 2 + (dy / stretch) ** 2) / rad + warp * 1.1
        field += np.exp(-d ** 2 * 1.6)
    fine = periodic_noise(4, 33, 6)
    field = field * (.85 + .3 * fine)
    wheal = smooth(.50, .72, field)                      # the raised, oedematous wheal
    centre = smooth(1.0, 1.5, field)                     # slightly paler centre of larger wheals
    flare = smooth(.06, .42, field)                      # surrounding red flare (erythema)
    erythema = np.array([.76, .24, .26])
    colour = np.broadcast_to(erythema, (N, N, 3)).copy()
    colour = mix(colour, [.88, .48, .46], wheal)         # raised skin: pink
    colour = mix(colour, [.93, .68, .62], centre * .6)   # paler centre
    alpha = np.clip(flare * .88 + wheal * .12, 0, 1)
    height = wheal * .8 + centre * .15 + flare * .1
    gloss = .18 + wheal * .15
    save(folder, 'HivesTile', colour, alpha, height, gloss, 30)


def gauze_roll(folder):
    """Cotton gauze roller bandage, one tile = one full turn (x) by one bandage width (y). Open weave
    with soft yarn relief, and the overlapping edge of the next turn at y = 0: a folded selvedge
    and the slight shadow it casts on the turn beneath."""
    u, v = (xx + 1) / 2, (yy + 1) / 2
    warp_threads = .5 + .5 * np.cos(2 * np.pi * u * 160)
    weft_threads = .5 + .5 * np.cos(2 * np.pi * v * 42)
    lumpy = periodic_noise(4, 41, 8)
    yarn = np.maximum(warp_threads ** 2, weft_threads ** 2)
    holes = (1 - smooth(.15, .45, warp_threads)) * (1 - smooth(.15, .45, weft_threads))
    shade = .93 + .05 * lumpy - holes * .12
    selvedge = 1 - smooth(.0, .035, v)
    shadow = smooth(.90, 1.0, v)
    shade = shade * (1 - shadow * .22) + selvedge * .04
    colour = np.dstack([shade * .99, shade * .975, shade * .945])
    height = yarn * .35 + lumpy * .15 + selvedge * .6 - shadow * .3
    rgba = np.dstack([np.clip(colour, 0, 1), np.ones((N, N))])
    Image.fromarray((rgba * 255).astype(np.uint8), 'RGBA').save(os.path.join(folder, 'GauzeRoll.png'))
    Image.fromarray((normal_map(height, 25) * 255).astype(np.uint8), 'RGB').save(os.path.join(folder, 'GauzeRoll_n.png'))
    print('wrote GauzeRoll')


# ---------------------------------------------------------------- round 4 injuries
# UV convention for limb decals: x (columns) runs along the limb, y (rows) round it. Image rows
# grow downwards, so +yy is the direction drips run in (gravity, round the side of the forearm).

def warped_distance(cx, cy, rx, ry, seed, amount=.35, scale=5):
    """Distance to an ellipse centre in units of its radii, with a noisy outline (irregular shapes)."""
    d = np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2)
    return d + (noise(scale, 3, seed) - .5) * amount * 2


def blur(field, passes, step):
    for _ in range(passes):
        field = (np.roll(field, step, 0) + np.roll(field, -step, 0) + np.roll(field, step, 1) + np.roll(field, -step, 1) + field * 4) / 8
    return field


def teardrop(cx, cy, length, width, angle, seed):
    """An elongated droplet pointing along angle (oil or blood thrown outwards)."""
    c, s_ = np.cos(angle), np.sin(angle)
    u = (xx - cx) * c + (yy - cy) * s_
    v = -(xx - cx) * s_ + (yy - cy) * c
    taper = np.where(u > 0, 1 - np.clip(u / length, 0, 1) * .75, 1)
    d = np.sqrt((u / length) ** 2 + (v / (width * taper)) ** 2) + (noise(9, 2, seed) - .5) * .3
    return 1 - smooth(.8, 1.0, d)


def oil_burn(folder):
    """Superficial partial-thickness scald from splashed hot oil: an irregular splash with satellite
    droplets and drip runs, bright red and moist, with intact (tense, pale yellow, translucent) and
    broken blisters (shiny red base with fragments of peeled white skin), and erythema that fades into
    normal skin. Partial-thickness burns are red, wet/weeping, blistered and painful."""
    r = np.random.default_rng(101)
    splash = np.zeros((N, N))
    lobes = ((-.15, -.20, .50, .34), (.25, -.10, .34, .26), (-.45, .02, .24, .22), (.02, .10, .30, .20),
             (.45, -.34, .16, .13), (-.20, -.45, .20, .14), (.30, .16, .16, .12))
    for i, (cx, cy, rx, ry) in enumerate(lobes):
        splash = np.maximum(splash, 1 - smooth(.88, 1.0, warped_distance(cx, cy, rx, ry, 200 + i, .45, 4)))
    # Satellite droplets thrown outward along the splash direction.
    for i in range(30):
        ang = r.uniform(-2.8, .5)
        dist = r.uniform(.55, .95)
        cx, cy = np.cos(ang) * dist * 1.0, np.sin(ang) * dist * .8 - .12
        size = r.uniform(.015, .05) * (1.25 - dist * .7)
        splash = np.maximum(splash, teardrop(cx, cy, size * r.uniform(1.3, 2.6), size, ang, 300 + i))
    # Drip runs round the forearm, of different widths and lengths, each ending in a bead.
    for i, (x0, y0, length, w0) in enumerate(((-.34, .12, .48, .06), (.12, .16, .36, .042), (.36, .04, .26, .03))):
        t = np.clip((yy - y0) / length, 0, 1)
        wobble = (noise(4, 2, 400 + i) - .5) * .12 + np.sin(t * 6 + i * 2) * .012
        width = w0 * (1 - .55 * t) * (1 + (noise(10, 2, 410 + i) - .5) * .5)
        run = (1 - smooth(width * .65, width, np.abs(xx - x0 - wobble))) * (yy > y0 - .05) * (yy < y0 + length)
        end_x = x0 + wobble[min(N - 1, int((y0 + length + 1) / 2 * N)), min(N - 1, int((x0 + 1) / 2 * N))]
        bead = 1 - smooth(.8, 1.0, warped_distance(end_x, y0 + length, w0 * .75, w0 * .9, 450 + i, .15, 9))
        splash = np.maximum(splash, np.maximum(run, bead))
    burn = splash
    n_fine, n_mid, n_big = noise(16, 3, 501), noise(7, 3, 502), noise(3, 2, 503)
    soft = blur(burn, 5, 10)
    halo = np.clip(soft * 2.4, 0, 1) * (1 - burn) * (.7 + .3 * n_mid)
    interior = smooth(.35, .8, blur(burn, 3, 6))            # centre of the splash vs its margins
    # Burn bed: bright red, moist, mottled; deeper red patches; paler pink at thin margins and drips.
    colour = mix(np.broadcast_to(np.array([.80, .27, .29]), (N, N, 3)), [.62, .12, .15], smooth(.45, .8, n_mid) * .9)
    colour = mix(colour, [.88, .50, .50], (1 - interior) * .45)
    colour = mix(colour, [.80, .20, .20], smooth(.55, .75, n_fine) * .35)
    # Patches of whitish, lifting epidermis over parts of the splash.
    slough = smooth(.62, .72, n_big) * interior * smooth(.4, .6, n_fine)
    colour = mix(colour, [.93, .86, .80], slough * .75)
    height = burn * .05 + slough * .12
    gloss = burn * (.80 + n_fine * .15) * (1 - slough * .5)
    colour = mix(colour, [.86, .48, .47], halo)
    alpha = np.clip(burn + halo * .55, 0, 1)
    # Blisters: intact tense domes of pale yellow fluid, and broken ones showing raw, shiny dermis.
    for i in range(16):
        cx, cy = r.uniform(-.55, .50), r.uniform(-.45, .15)
        rad = r.uniform(.035, .10)
        d = warped_distance(cx, cy, rad, rad * r.uniform(.7, 1.3), 600 + i, .22, 7)
        inside = (1 - smooth(.85, 1.0, d)) * interior
        if inside.max() < .6:
            continue
        if i % 3 != 2:
            dome = np.sqrt(np.clip(1 - d * d, 0, 1)) * inside
            colour = mix(colour, [.92, .74, .62], dome * .42)
            colour = mix(colour, [.96, .88, .80], smooth(.92, .99, dome) * .12)
            height = np.maximum(height, dome * .45)
            gloss = np.maximum(gloss, dome * .98)
        else:
            base = (1 - smooth(.65, .85, d)) * inside
            flap = (smooth(.55, .75, d) * (1 - smooth(.85, 1.05, d))) * inside * smooth(.58, .66, noise(9, 2, 650 + i))
            colour = mix(colour, [.90, .32, .32], base * .85)
            colour = mix(colour, [.95, .91, .85], flap * .9)
            height = height - base * .12 + flap * .3
            gloss = np.maximum(gloss, base * .97)
    save(folder, 'WoundOilBurn', colour, alpha, height, gloss, 32)


def laceration(folder):
    """Saw laceration: a linear-to-jagged gaping wound with irregular, torn edges and visible depth
    (a dark red bed, yellowish subcutaneous fat at the margins, blood welling in it), blood running
    from the lower edge round the arm and dripping, and smeared blood on the skin around it."""
    r = np.random.default_rng(202)
    along = xx / .80
    n1, n2, n3 = noise(5, 3, 701), noise(16, 3, 702), noise(30, 2, 703)
    centre = -.10 + .06 * np.sin(xx * 3.2) + (n1 - .5) * .07
    jag = (noise(20, 2, 704) - .5) * .05 + (noise(45, 2, 705) - .5) * .022
    open_w = .11 * np.clip(1 - along ** 2, 0, 1) ** .55 * (1 + (n1 - .5) * .7)
    d = np.abs(yy - centre - jag)
    inside_len = np.abs(along) < 1
    gap = (1 - smooth(open_w * .85, open_w + .005, d)) * inside_len
    margin = (1 - smooth(open_w, open_w + .03 + n2 * .02, d)) * (1 - gap) * (np.abs(along) < 1.05)
    depth = np.clip(1 - d / np.maximum(open_w, 1e-3), 0, 1) * gap
    fat = smooth(.5, .8, n3) * (1 - smooth(.15, .45, depth)) * gap
    pool = smooth(.45, .6, noise(6, 2, 706)) * smooth(.3, .6, depth)
    bed = mix(np.broadcast_to(np.array([.46, .05, .06]), (N, N, 3)), [.18, .015, .02], depth)
    colour = mix(np.broadcast_to(np.array([.60, .22, .20]), (N, N, 3)), [.52, .12, .12], n2)
    colour = mix(colour, [.48, .09, .09], margin * .85)
    colour = mix(colour, bed, gap)
    colour = mix(colour, [.80, .66, .42], fat * .3)
    colour = mix(colour, [.26, .02, .03], pool * .8)
    height = -depth * .95 + margin * .18
    gloss = gap * .96 + margin * .55
    alpha = np.clip(gap + margin, 0, 1)
    # Blood running out of the lower edge and round the arm, joining, and beading where it drips.
    trails = np.zeros((N, N))
    for i, (x0, length, w0) in enumerate(((-.30, .52, .026), (.20, .74, .034), (.44, .22, .016))):
        y0 = np.interp(x0, xx[N // 2], (centre + open_w)[N // 2])
        t = np.clip((yy - y0) / length, 0, 1)
        wob = (noise(4, 2, 720 + i) - .5) * .14 + np.sin(t * 7 + i) * .01
        width = w0 * (1 - .6 * t) * (1 + (noise(12, 2, 740 + i) - .5) * .5)
        trail = (1 - smooth(width * .6, width, np.abs(xx - x0 - wob))) * (yy > y0 - .03) * (yy < y0 + length)
        end_x = x0 + wob[min(N - 1, int((y0 + length + 1) / 2 * N)), min(N - 1, int((x0 + 1) / 2 * N))]
        drop = 1 - smooth(.75, 1.0, warped_distance(end_x, y0 + length, w0 * .8, w0 * 1.1, 760 + i, .12, 9))
        trails = np.maximum(trails, np.maximum(trail, drop))
    colour = mix(colour, mix(np.broadcast_to(np.array([.28, .02, .03]), (N, N, 3)), [.40, .04, .05], n2 * .5), trails * .92)
    gloss = np.maximum(gloss, trails * .93)
    height = np.maximum(height, trails * .06)
    alpha = np.maximum(alpha, trails)
    # Smears: streaky, semi-transparent blood wiped along the arm near the wound.
    streak = noise(2, 3, 730) * .6 + noise(9, 3, 731) * .4
    wipe = smooth(.5, .7, streak) * smooth(.35, .65, noise(4, 3, 732))
    smear = wipe * (1 - smooth(.35, .9, np.sqrt((xx / 1.0) ** 2 + ((yy - .35) / .45) ** 2))) * (yy > centre) * (1 - gap) * (1 - trails)
    colour = mix(colour, [.52, .09, .09], smear)
    alpha = np.maximum(alpha, smear * .5)
    gloss = np.maximum(gloss, smear * .4)
    save(folder, 'WoundLaceration', colour, alpha, height, gloss, 70, depth=True)


def electrical(folder, name, size, seed, exit_wound=False):
    """Electrical burns. Entry: small, round-to-irregular and depressed, a charred grey-black centre
    in a pale grey-yellow leathery (coagulated) area, cracked, with a narrow red rim. Exit: irregular,
    a little larger, the skin split and blown outward with charred edges. Built from independent noisy
    outlines and offsets, so it never reads as concentric target rings."""
    n2, n3 = noise(14, 3, seed + 1), noise(28, 2, seed + 2)
    rx, ry = size * (1.2 if exit_wound else 1), size * (.85 if exit_wound else 1)
    d_out = warped_distance(.02, -.01, rx, ry, seed + 3, .40 if exit_wound else .30, 4)
    d_mid = warped_distance(-.04, .03, rx * .78, ry * .70, seed + 4, .45, 6)
    d_in = warped_distance(.06, -.05, rx * .36, ry * .30, seed + 5, .55, 8)
    rim = (1 - smooth(.95, 1.12, d_out)) * (.75 + .25 * n2)
    zone = 1 - smooth(.9, 1.0, d_mid)
    char = (1 - smooth(.75, 1.0, d_in)) * (.85 + .15 * n2)
    colour = mix(np.broadcast_to(np.array([.74, .30, .27]), (N, N, 3)), [.82, .44, .38], n2 * .6)
    colour = mix(colour, mix(np.broadcast_to(np.array([.76, .70, .52]), (N, N, 3)), [.62, .58, .47], n2), zone)
    cracks = smooth(.47, .50, n3) * (1 - smooth(.50, .53, n3)) * zone
    colour = mix(colour, [.45, .39, .32], cracks * .35)
    colour = mix(colour, mix(np.broadcast_to(np.array([.11, .09, .08]), (N, N, 3)), [.32, .27, .22], n2), char)
    crater = np.clip(1 - d_mid, 0, 1)
    height = -crater * .55 - char * .25
    gloss = zone * .15 + rim * (1 - zone) * .3
    alpha = np.clip(np.maximum(rim, zone), 0, 1)
    if exit_wound:
        # Split, everted skin: a ragged, irregular blow-out inside the burnt area, edges charred.
        d_tear = warped_distance(.0, .0, rx * .42, ry * .22, seed + 6, .55, 7)
        tear = (1 - smooth(.8, 1.0, d_tear)) * smooth(.35, .55, noise(12, 2, seed + 7) + .25)
        lip = (1 - smooth(1.0, 1.45, d_tear)) * (1 - tear)
        colour = mix(colour, [.40, .07, .07], tear)
        colour = mix(colour, [.20, .15, .12], lip * .6)
        height = height - tear * .25 + lip * .12
        gloss = np.maximum(gloss, tear * .7)
        alpha = np.maximum(alpha, tear)
    save(folder, name, colour, alpha, height, gloss, 55, depth=True)


def toothpaste(folder):
    """The wrong treatment: white mint toothpaste squeezed and smeared over the burn in finger-wide
    streaks, thick and glossy with ridges, a few lumps, the red burn showing through thin parts."""
    n1, n2 = noise(4, 3, 801), noise(20, 2, 802)
    paste = np.zeros((N, N))
    ridge = np.zeros((N, N))
    for i, (y0, ang, w) in enumerate(((-.25, .12, .16), (.0, -.08, .19), (.24, .05, .15))):
        centre = y0 + xx * ang + (noise(3, 2, 810 + i) - .5) * .12
        d = np.abs(yy - centre)
        ends = 1 - smooth(.55, .85, np.abs(xx - (i - 1) * .08) + (noise(6, 2, 820 + i) - .5) * .3)
        stroke = (1 - smooth(w * .7, w, d)) * ends
        paste = np.maximum(paste, stroke)
        ridge = np.maximum(ridge, stroke * (.5 + .5 * np.cos(d / w * 9 + n2 * 3)))
    for i in range(6):
        cx, cy = np.random.default_rng(830 + i).uniform(-.5, .5, 2) * [1, .6]
        lump = 1 - smooth(.6, 1.0, warped_distance(cx, cy, .06, .05, 840 + i, .2, 8))
        paste = np.maximum(paste, lump)
        ridge = np.maximum(ridge, lump)
    thin = paste * (1 - smooth(.3, .7, n1))
    colour = mix(np.broadcast_to(np.array([.95, .97, .95]), (N, N, 3)), [.86, .93, .90], n2 * .5)
    alpha = np.clip(paste * (.95 - thin * .35), 0, 1)
    height = paste * .4 + ridge * .4
    gloss = paste * .72
    save(folder, 'ToothpasteSmear', colour, alpha, height, gloss, 45)


def flush_tile(folder):
    """Facial flushing: mottled red erythema (a tiling map); coverage comes from vertex alpha."""
    n1 = periodic_noise(4, 901, 3)
    colour = mix(np.broadcast_to(np.array([.86, .30, .30]), (N, N, 3)), [.78, .20, .24], n1)
    alpha = .75 + .25 * n1
    save(folder, 'FlushTile', colour, alpha, n1 * .1, np.full((N, N), .2), 10)


if __name__ == '__main__':
    folder = sys.argv[1]
    os.makedirs(folder, exist_ok=True)
    oil_burn(folder)
    laceration(folder)
    electrical(folder, 'WoundElectricalEntry', .62, 1001)
    electrical(folder, 'WoundElectricalExit', .70, 1101, exit_wound=True)
    hives(folder)
    blood_soak(folder)
    blood_pool(folder)
    water_shapes(folder)
    hives_tile(folder)
    gauze_roll(folder)
    toothpaste(folder)
    flush_tile(folder)
