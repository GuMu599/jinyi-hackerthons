"""给对白纸带的左右两端做虚化（alpha 渐隐），让纸带像样图那样化进场景。

- 左端：2.5% 宽度内 0 -> 1（多数情况被发言者牌挡住，只是防硬边）
- 右端：最后 10% 宽度内 1 -> 0
重复运行不会叠加（检测到已经渐隐就跳过）。

用法：python tools/feather_dialogue_plate.py
"""
from PIL import Image
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PATH = os.path.join(ROOT, "wancheng-game", "UnityProject", "Assets", "Wancheng", "Resources", "PaperUi", "dialogue-plate.png")

LEFT = 0.12
RIGHT = 0.16


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def main():
    im = Image.open(PATH).convert("RGBA")
    w, h = im.size
    alpha = im.getchannel("A")
    probe_x = w - max(1, int(w * RIGHT)) // 2
    mid = alpha.getpixel((probe_x, h // 2))
    if mid < 200:
        print("already feathered (alpha at x=%d is %d), skip" % (probe_x, mid))
        return
    px = alpha.load()
    left_px = max(1, int(w * LEFT))
    right_px = max(1, int(w * RIGHT))
    for x in range(w):
        if x < left_px:
            f = smooth(x / left_px)
        elif x >= w - right_px:
            f = smooth((w - 1 - x) / right_px)
        else:
            continue
        for y in range(h):
            px[x, y] = int(px[x, y] * f)
    im.putalpha(alpha)
    im.save(PATH)
    print("feathered", PATH, im.size, "left=%dpx right=%dpx" % (left_px, right_px))


if __name__ == "__main__":
    main()
