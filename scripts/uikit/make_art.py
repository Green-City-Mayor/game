"""Draw the game's UI sprites (9-slice shapes + confetti) from code.

Shapes here are original work. The icons are Lucide (see scripts/uikit/lucide/LICENSE),
not drawn by this file. Each output
overwrites an existing PNG in Assets/_/UI/Sprites at the *same pixel size*, so the .meta files
(GUID, sprite borders, pixels-per-unit) and therefore every scene reference keep working.

    python scripts/uikit/make_art.py            # write all sprites
    python scripts/uikit/make_art.py --preview  # also write TestResults/uikit_new.png contact sheet
"""
import math
import os
import sys

from PIL import Image, ImageDraw

S = 4  # supersampling factor
ROOT = 'Assets/_/UI/Sprites/'
WHITE = (255, 255, 255)


class Icon:
    """Layered drawing in a 100x100 unit box (or w x h units for non-square sprites)."""

    def __init__(self, w, h=None, units=100.0):
        self.w, self.h = w, h or w
        self.k = self.w * S / units
        self.layers = []

    def u(self, *vals):
        return [v * self.k for v in vals]

    def mask(self):
        m = Image.new('L', (self.w * S, self.h * S), 0)
        return m, ImageDraw.Draw(m)

    def add(self, mask, color):
        self.layers.append((mask, color))

    def image(self):
        out = Image.new('RGBA', (self.w * S, self.h * S), WHITE + (0,))
        for mask, color in self.layers:
            solid = Image.new('RGBA', out.size, tuple(color[:3]) + (255,))
            solid.putalpha(mask)
            out = Image.alpha_composite(out, solid)
        return out.resize((self.w, self.h), Image.LANCZOS)

    # drawing helpers (unit coordinates) -------------------------------------------------
    def stroke(self, d, pts, width, fill=255):
        p = [tuple(self.u(x, y)) for x, y in pts]
        r = width * self.k / 2
        d.line(p, fill=fill, width=int(round(width * self.k)), joint='curve')
        for x, y in p:
            d.ellipse([x - r, y - r, x + r, y + r], fill=fill)

    def circle(self, d, cx, cy, r, fill=255):
        d.ellipse(self.u(cx - r, cy - r, cx + r, cy + r), fill=fill)

    def ring(self, d, cx, cy, r, width, fill=255):
        d.ellipse(self.u(cx - r, cy - r, cx + r, cy + r), outline=fill, width=int(round(width * self.k)))

    def rrect(self, d, x0, y0, x1, y1, r, fill=255, outline=None, width=0):
        d.rounded_rectangle(self.u(x0, y0, x1, y1), radius=r * self.k, fill=fill if outline is None else None,
                            outline=outline, width=int(round(width * self.k)))

    def poly(self, d, pts, fill=255):
        d.polygon([tuple(self.u(x, y)) for x, y in pts], fill=fill)

    def arc(self, d, cx, cy, r, a0, a1, width, fill=255, caps=True):
        d.arc(self.u(cx - r, cy - r, cx + r, cy + r), a0, a1, fill=fill, width=int(round(width * self.k)))
        if caps:
            rr = r - width / 2
            for a in (a0, a1):
                t = math.radians(a)
                self.circle(d, cx + rr * math.cos(t), cy + rr * math.sin(t), width / 2, fill)


# ---------------------------------------------------------------------------------------
# Shapes
# ---------------------------------------------------------------------------------------
def rounded_rect(w, h, r, outline=0):
    im = Image.new('L', (w * S, h * S), 0)
    d = ImageDraw.Draw(im)
    if outline:
        d.rounded_rectangle([0, 0, w * S - 1, h * S - 1], radius=r * S, outline=255, width=outline * S)
    else:
        d.rounded_rectangle([0, 0, w * S - 1, h * S - 1], radius=r * S, fill=255)
    out = Image.new('RGBA', (w * S, h * S), WHITE + (0,))
    out.putalpha(im)
    return out.resize((w, h), Image.LANCZOS)


def circle_sprite(size):
    ic = Icon(size)
    m, d = ic.mask()
    d.ellipse([0, 0, size * S - 1, size * S - 1], fill=255)
    ic.add(m, WHITE)
    return ic.image()


# ---------------------------------------------------------------------------------------
# Particles
# ---------------------------------------------------------------------------------------
def confetti(size):
    ic = Icon(size)
    colors = [(46, 204, 113), (231, 76, 60), (52, 152, 219), (241, 196, 15)]
    for i, c in enumerate(colors):
        m, d = ic.mask()
        qx, qy = (i % 2) * 50, (i // 2) * 50
        start = [200, 290, 110, 20][i]
        ic.arc(d, qx + 50 - (i % 2) * 50, qy + 50 - (i // 2) * 50, 40, start, start + 50, 9)
        ic.add(m, c)
    return ic.image()


SPRITES = {
    # Icons (chevrons, settings, home, play, close, bell, book, pin,
    # image, exit, droplet, reload, quest, info) are Lucide strokes.
    # See scripts/uikit/lucide/LICENSE and render_lucide.mjs.
    'Shapes/ConfettiPiece.png': lambda: confetti(512),
    'Shapes/Disc140.png': lambda: circle_sprite(140),
    'Shapes/Disc.png': lambda: circle_sprite(1024),
    'Shapes/DiscSmall.png': lambda: circle_sprite(1024),
    # Radii / widths below were measured from the previous sprites so 9-slice borders still fit.
    'Shapes/Rounded300.png': lambda: rounded_rect(256, 256, R['300']),
    'Shapes/Rounded400.png': lambda: rounded_rect(256, 256, R['400']),
    'Shapes/Rounded500.png': lambda: rounded_rect(256, 256, R['500']),
    'Shapes/Rounded600.png': lambda: rounded_rect(256, 256, R['600']),
    'Shapes/Rounded800.png': lambda: rounded_rect(256, 256, R['800']),
    'Shapes/RoundedOutline300.png':
        lambda: rounded_rect(256, 256, R['outline'][0], outline=R['outline'][1]),
    'Shapes/WhiteSquare.png': lambda: Image.new('RGB', (128, 128), WHITE),
}

R = {'300': 51, '400': 51, '500': 39, '600': 39, '800': 26, 'outline': (51, 6)}


def main():
    written = []
    for rel, make in SPRITES.items():
        path = os.path.normpath(ROOT + rel).replace('\\', '/')
        old = Image.open(path)
        im = make()
        assert im.size == old.size, f'{path}: {im.size} != {old.size}'
        old.close()
        im.save(path)
        written.append(path)
    print(f'wrote {len(written)} sprites')
    # Shapes are then replaced by Kenney UI Pack (CC0) so a rerun of this file
    # does not bring back the generated rounded rectangles.
    from apply_kenney_ui import main as kenney
    kenney()
    if '--preview' in sys.argv:
        cell = 160
        sheet = Image.new('RGBA', (8 * cell, ((len(written) + 7) // 8) * (cell + 14)), (90, 110, 130, 255))
        d = ImageDraw.Draw(sheet)
        for i, p in enumerate(written):
            im = Image.open(p).convert('RGBA')
            im.thumbnail((cell - 10, cell - 10))
            x, y = (i % 8) * cell, (i // 8) * (cell + 14)
            sheet.alpha_composite(im, (x + 5, y + 5))
            d.text((x + 3, y + cell), os.path.basename(p)[:26], fill=(255, 255, 255, 255))
        sheet.save('TestResults/uikit_new.png')


if __name__ == '__main__':
    main()
