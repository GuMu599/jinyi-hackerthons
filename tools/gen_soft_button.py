"""生成 PaperUi/soft-button.png —— 次级按钮的纸质条带。

替代原来的 complete-secondary.png（纯描边方框）：一条两端渐隐的纸带，
像标题页那张带晕染的纸，贴在面板上不显得是硬邦邦的矩形。

用法：python tools/gen_soft_button.py
"""
from PIL import Image, ImageDraw, ImageFilter
import os
import random

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "wancheng-game", "UnityProject", "Assets", "Wancheng", "Resources", "PaperUi", "soft-button.png")

W, H = 640, 140          # 2 的幂比例附近，导入不会有非二次幂缩放问题（640×140 -> 512×128）
FADE = 0.14              # 左右各自渐隐宽度占比
BASE = (236, 217, 186)
EDGE = (168, 143, 112)


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def main():
    random.seed(17)
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = im.load()
    for x in range(W):
        left = smooth(x / (W * FADE))
        right = smooth((W - 1 - x) / (W * FADE))
        a = min(left, right)
        # 竖向：中间略亮，靠上下边缘压暗一点，像压过的手工纸
        for y in range(H):
            ty = y / (H - 1)
            shade = 1.0 + 0.05 * (0.5 - abs(ty - 0.5)) * 2
            r = int(BASE[0] * shade)
            g = int(BASE[1] * shade)
            b = int(BASE[2] * shade)
            grain = random.uniform(-4, 4)
            r = max(0, min(255, int(r + grain)))
            g = max(0, min(255, int(g + grain)))
            b = max(0, min(255, int(b + grain)))
            # 上下一条淡淡的边
            edge = 0.0
            if y < 2 or y >= H - 2:
                edge = 0.35
            elif y < 4 or y >= H - 4:
                edge = 0.18
            if edge > 0:
                r = int(r * (1 - edge) + EDGE[0] * edge)
                g = int(g * (1 - edge) + EDGE[1] * edge)
                b = int(b * (1 - edge) + EDGE[2] * edge)
            px[x, y] = (r, g, b, int(255 * a * 0.94))
    im = im.filter(ImageFilter.GaussianBlur(0.6))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    im.save(OUT)
    print("wrote", OUT, im.size)


if __name__ == "__main__":
    main()
