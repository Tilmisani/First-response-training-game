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

N = 512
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
    n = np.dstack([-gx * strength, gy * strength, np.ones_like(height)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * .5 + .5


def save(folder, name, colour, alpha, height, gloss, strength=60):
    rgba = np.dstack([np.clip(colour, 0, 1), np.clip(alpha, 0, 1)])
    Image.fromarray((rgba * 255).astype(np.uint8), 'RGBA').save(os.path.join(folder, name + '.png'))
    Image.fromarray((normal_map(height, strength) * 255).astype(np.uint8), 'RGB').save(os.path.join(folder, name + '_n.png'))
    g = np.clip(gloss, 0, 1)
    Image.fromarray((np.dstack([g, g, g]) * 255).astype(np.uint8), 'RGB').save(os.path.join(folder, name + '_g.png'))
    print('wrote', name)


def oil_burn(folder):
    """Partial-thickness scald on the forearm: moist red base, blisters, pale sloughing rim, red flare."""
    n1, n2 = noise(3, seed=1), noise(9, seed=2)
    r = np.sqrt((xx / .78) ** 2 + (yy / .62) ** 2) + (n1 - .5) * .35
    burn = 1 - smooth(.72, .80, r)                    # the burnt area
    rim = smooth(.62, .74, r) * burn                  # pale, lifting epidermis at the edge
    flare = (1 - smooth(.75, 1.0, r)) * (1 - burn)    # surrounding erythema
    base = np.array([.78, .22, .20])
    deep = np.array([.62, .12, .13])
    colour = mix(np.broadcast_to(base, (N, N, 3)), deep, n2 * .8)
    colour = mix(colour, [.93, .82, .76], rim * .85)
    colour = mix(colour, [.86, .44, .38], flare)
    height = -burn * .2 + rim * .25
    gloss = burn * (.86 + n2 * .1) * (1 - rim * .5) + flare * .2
    # Blisters: domed, slightly translucent fluid-filled bubbles.
    for _ in range(9):
        cx, cy = rng.uniform(-.55, .55), rng.uniform(-.40, .40)
        rad = rng.uniform(.07, .16)
        d = np.sqrt((xx - cx) ** 2 + ((yy - cy) * 1.15) ** 2) / rad
        dome = np.sqrt(np.clip(1 - d * d, 0, 1)) * burn
        colour = mix(colour, [.96, .88, .80], dome * .7)
        colour = mix(colour, [.80, .45, .40], smooth(.85, 1.0, d) * (d < 1.05) * burn * .5)
        height = np.maximum(height, dome * .9)
        gloss = np.maximum(gloss, dome * .97)
    alpha = np.maximum(burn, flare * .65)
    save(folder, 'WoundOilBurn', colour, alpha, height, gloss, 70)


def laceration(folder):
    """Gaping laceration: dark red edges, a glistening deep-red bed, slight bruising around it."""
    n1, n2 = noise(5, seed=3), noise(14, seed=4)
    along = xx / .82
    open_w = .13 * np.sqrt(np.clip(1 - along ** 2, 0, 1)) * (1 + (n1 - .5) * .5)
    centre = .03 * np.sin(xx * 5) + (n1 - .5) * .05
    d = np.abs(yy - centre)
    gap = 1 - smooth(open_w * .75, open_w, d)
    lip = (1 - smooth(open_w, open_w + .09, d)) * (1 - gap) * (np.abs(along) < 1.02)
    bruise = (1 - smooth(.0, .55, np.sqrt((xx / 1.0) ** 2 + (yy / .45) ** 2))) * (1 - gap)
    bed = mix(np.broadcast_to(np.array([.40, .03, .05]), (N, N, 3)), [.62, .08, .10], n2)
    colour = mix(np.broadcast_to(np.array([.70, .38, .34]), (N, N, 3)), [.56, .28, .30], bruise)
    colour = mix(colour, [.36, .06, .06], lip)
    colour = mix(colour, bed, gap)
    height = -gap * (1 - d / np.maximum(open_w, 1e-3)) * .9 + lip * .25
    gloss = gap * (.92 + n2 * .06) + lip * .6
    alpha = np.clip(gap + lip + bruise * .55, 0, 1)
    save(folder, 'WoundLaceration', colour, alpha, height, gloss, 80)


def electrical(folder, name, size):
    """Electrical burn: charred depressed centre, pale grey-yellow coagulated ring, red margin."""
    n1, n2 = noise(4, seed=5 + int(size * 10)), noise(12, seed=6)
    n3 = noise(7, seed=21)
    r = np.sqrt(xx ** 2 + (yy * 1.15) ** 2) / size + (n1 - .5) * .45 + (n3 - .5) * .15
    char = 1 - smooth(.22, .40, r)
    ring = (1 - smooth(.48, .66, r)) * (1 - char) * (.6 + .4 * n3)
    margin = (1 - smooth(.70, 1.0, r)) * (1 - char) * (1 - ring)
    colour = mix(np.broadcast_to(np.array([.76, .34, .28]), (N, N, 3)), [.84, .46, .38], n2)
    colour = mix(colour, [.70, .64, .54], ring)
    colour = mix(colour, mix(np.broadcast_to(np.array([.10, .08, .07]), (N, N, 3)), [.26, .19, .15], n2), char)
    height = -char * .6 + ring * .25
    gloss = ring * .25 + char * .15 + margin * .2
    alpha = np.clip(char + ring + margin * .8, 0, 1)
    save(folder, name, colour, alpha, height, gloss, 70)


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
    colour = mix(np.broadcast_to(np.array([.66, .14, .15]), (N, N, 3)), [.42, .05, .07], core)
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
    wheal = smooth(.55, .70, field)                      # the raised, oedematous wheal
    centre = smooth(.95, 1.4, field)                     # paler, blanched centre of larger wheals
    flare = smooth(.18, .55, field)                      # surrounding red flare (erythema)
    erythema = np.array([.80, .26, .26])
    colour = np.broadcast_to(erythema, (N, N, 3)).copy()
    colour = mix(colour, [.90, .50, .46], wheal)         # raised skin: pink-red
    colour = mix(colour, [.97, .82, .76], centre * .85)  # blanched centre
    colour = mix(colour, [.74, .22, .24], wheal * (1 - smooth(.65, .9, field)) * .6)   # red margin of the wheal
    alpha = np.clip(flare * .55 + wheal * .35, 0, 1)
    height = wheal * .8 + centre * .2 + flare * .1
    gloss = .18 + wheal * .22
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


if __name__ == '__main__':
    folder = sys.argv[1]
    os.makedirs(folder, exist_ok=True)
    oil_burn(folder)
    laceration(folder)
    electrical(folder, 'WoundElectricalEntry', .85)
    electrical(folder, 'WoundElectricalExit', .55)
    hives(folder)
    blood_soak(folder)
    blood_pool(folder)
    water_shapes(folder)
    hives_tile(folder)
    gauze_roll(folder)
