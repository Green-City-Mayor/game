"""Put Kenney UI Pack (CC0) shapes onto the existing UI sprites.

Keeps pixel sizes and .meta GUIDs so prefabs stay linked. The Extra (grey)
Kenney buttons stay white-filled so Image.color still tints them. Icons stay
Lucide. Audio is not touched.

    python scripts/uikit/apply_kenney_ui.py
"""
import os
import re
import shutil

from PIL import Image

ROOT = "Assets/_/UI/Sprites/"
SRC = "scripts/uikit/kenney/"
LOCAL = "_local/kenney-ui/png/"

NEEDED = {
    "button.png": "Extra_Double_button_rectangle_depth_line.png",
    "button-outline.png": "Extra_Double_button_rectangle_line.png",
    "round.png": "Extra_Double_button_round_depth_line.png",
    "square.png": "Extra_Double_button_square_depth_line.png",
}


def rgba(path):
    im = Image.open(path)
    return im.convert("RGBA")


def nine(src, w, h, border):
    sw, sh = src.size
    b = min(border, sw // 2, sh // 2, w // 2, h // 2)
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    corners = (
        ((0, 0, b, b), (0, 0)),
        ((sw - b, 0, sw, b), (w - b, 0)),
        ((0, sh - b, b, sh), (0, h - b)),
        ((sw - b, sh - b, sw, sh), (w - b, h - b)),
    )
    for box, dest in corners:
        out.paste(src.crop(box), dest)
    edges = (
        ((b, 0, sw - b, b), (b, 0, w - b, b)),
        ((b, sh - b, sw - b, sh), (b, h - b, w - b, h)),
        ((0, b, b, sh - b), (0, b, b, h - b)),
        ((sw - b, b, sw, sh - b), (w - b, b, w, h - b)),
    )
    for box, dest in edges:
        piece = src.crop(box).resize((dest[2] - dest[0], dest[3] - dest[1]), Image.Resampling.NEAREST)
        out.paste(piece, (dest[0], dest[1]))
    center = src.crop((b, b, sw - b, sh - b)).resize((w - 2 * b, h - 2 * b), Image.Resampling.NEAREST)
    out.paste(center, (b, b))
    return out


def set_border(meta_path, left, bottom, right, top):
    text = open(meta_path, encoding="utf-8").read()
    text, n = re.subn(
        r"spriteBorder: \{x: [^,]+, y: [^,]+, z: [^,]+, w: [^}]+\}",
        f"spriteBorder: {{x: {left}, y: {bottom}, z: {right}, w: {top}}}",
        text,
        count=1,
    )
    if n != 1:
        raise SystemExit(f"could not set spriteBorder in {meta_path}")
    open(meta_path, "w", encoding="utf-8", newline="\n").write(text)


def ensure_sources():
    os.makedirs(SRC, exist_ok=True)
    for dest_name, local_name in NEEDED.items():
        dest = os.path.join(SRC, dest_name)
        if os.path.exists(dest):
            continue
        src = os.path.join(LOCAL, local_name)
        if not os.path.exists(src):
            raise SystemExit(f"missing Kenney source {src}")
        shutil.copy2(src, dest)


def main():
    ensure_sources()
    button = rgba(os.path.join(SRC, "button.png"))
    outline = rgba(os.path.join(SRC, "button-outline.png"))
    round_btn = rgba(os.path.join(SRC, "round.png"))
    square = rgba(os.path.join(SRC, "square.png"))
    border = 36

    filled = [
        "Shapes/Rounded300.png",
        "Shapes/Rounded400.png",
        "Shapes/Rounded500.png",
        "Shapes/Rounded600.png",
        "Shapes/Rounded800.png",
    ]
    for rel in filled:
        path = ROOT + rel
        nine(button, 256, 256, border).save(path)
        set_border(path + ".meta", border, border, border, border)

    path = ROOT + "Shapes/RoundedOutline300.png"
    nine(outline, 256, 256, border).save(path)
    set_border(path + ".meta", border, border, border, border)

    path = ROOT + "Shapes/WhiteSquare.png"
    nine(square, 128, 128, 28).save(path)
    set_border(path + ".meta", 28, 28, 28, 28)

    for rel, size in (
        ("Shapes/Disc.png", 1024),
        ("Shapes/DiscSmall.png", 1024),
        ("Shapes/Disc140.png", 140),
    ):
        round_btn.resize((size, size), Image.Resampling.LANCZOS).save(ROOT + rel)

    print("wrote Kenney UI shapes")


if __name__ == "__main__":
    main()
