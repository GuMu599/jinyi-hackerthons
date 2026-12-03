"""把 ReferenceLayers 里七个键位抠图重画成和 key-cap 一致的圆角键帽。

这些图只被 Authored UI 的 layout.json 引用（标题页底部那行按键提示），
尺寸与 GUID 必须保持不变，所以原地覆盖同名 PNG，不新建、不动 .meta。

用法：python tools/gen_field_keys.py
"""
from PIL import Image, ImageDraw, ImageFont
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
UI = os.path.join(ROOT, "wancheng-game", "UnityProject", "Assets", "Wancheng", "Resources")
FONT = os.path.join(UI, "WanchengSerif.ttf")

FILL = (62, 52, 43, 255)
EDGE = (108, 93, 76, 255)
TEXT = (248, 235, 208, 255)
MARGIN = 3
RADIUS = 10

KEYS = [
    ("field-key-w.png", "W", 52, 60),
    ("field-key-a.png", "A", 54, 60),
    ("field-key-s.png", "S", 54, 60),
    ("field-key-d.png", "D", 54, 60),
    ("field-key-shift.png", "Shift", 98, 58),
    ("field-key-tab.png", "Tab", 80, 58),
    ("field-key-esc.png", "Esc", 80, 60),
]


def main():
    out_dir = os.path.join(UI, "PaperUi", "ReferenceLayers")
    for name, text, w, h in KEYS:
        path = os.path.join(out_dir, name)
        if not os.path.exists(path):
            print("skip (missing)", name)
            continue
        size = w, h = (Image.open(path).width, Image.open(path).height) if False else (w, h)
        im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        box = (MARGIN, MARGIN, w - MARGIN - 1, h - MARGIN - 1)
        d.rounded_rectangle(box, radius=RADIUS, fill=FILL)
        d.rounded_rectangle((box[0] + 1, box[1] + 1, box[2] - 1, box[3] - 1), radius=RADIUS - 1, outline=EDGE, width=1)
        font_size = int(h * (0.62 if len(text) == 1 else 0.42))
        font = ImageFont.truetype(FONT, font_size)
        d.text(((w - 1) / 2, (h - 1) / 2 - 1), text, font=font, fill=TEXT, anchor="mm", stroke_width=1, stroke_fill=TEXT)
        im.save(path)
        print("wrote %-18s %dx%d  font=%d" % (name, w, h, font_size))


if __name__ == "__main__":
    main()
