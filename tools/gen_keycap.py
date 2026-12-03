"""生成通用键帽贴图 PaperUi/key-cap.png。

键帽是 9 宫格拉伸用的小圆角方牌：底色深墨褐，内缘一圈浅描边，外缘一圈极淡投影。
字母不烘进贴图，由 HUD 用 serif 字体加粗叠在上面，这样 W/A/S/D/Shift/Tab/Esc/E
共用同一张图，字号与粗细随参考分辨率走。

用法：python tools/gen_keycap.py
"""
from PIL import Image, ImageDraw
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "wancheng-game", "UnityProject", "Assets", "Wancheng", "Resources", "PaperUi", "key-cap.png")

SIZE = 64          # 贴图边长（2 的幂，避免导入时被缩放）
INSET = 3          # 圆角矩形离画布边缘的留白（给投影留位置）
RADIUS = 11        # 圆角半径，约等于边长的 17%，偏方
FILL = (62, 52, 43, 255)
EDGE = (108, 93, 76, 255)
SHADOW = (18, 14, 11, 90)


def rounded(draw, box, radius, fill=None, outline=None, width=1):
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def main():
    im = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # 投影：整体下移 2px、收缩 1px 的一层
    rounded(d, (INSET + 1, INSET + 3, SIZE - INSET - 1, SIZE - INSET + 1), RADIUS, fill=SHADOW)
    # 主体
    rounded(d, (INSET, INSET, SIZE - INSET, SIZE - INSET), RADIUS, fill=FILL)
    # 内缘浅描边
    rounded(d, (INSET + 1, INSET + 1, SIZE - INSET - 1, SIZE - INSET - 1), RADIUS - 1, outline=EDGE, width=1)

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    im.save(OUT)
    print("wrote", OUT, im.size)


if __name__ == "__main__":
    main()
