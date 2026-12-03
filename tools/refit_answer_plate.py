"""把应答牌处理成和对白纸带同一色温，并给四周加一点柔边。

1) 取两块纸面内部的平均色，按通道比例把应答牌校正到纸带的色调；
2) 四周按比例做 smoothstep alpha 渐隐（左右 8%、上下 6%），让牌边缘柔和。

用法：python tools/refit_answer_plate.py
"""
from PIL import Image
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
UI = os.path.join(ROOT, "wancheng-game", "UnityProject", "Assets", "Wancheng", "Resources", "PaperUi")
DIALOGUE = os.path.join(UI, "dialogue-plate.png")
ANSWER = os.path.join(UI, "answer-plate.png")

FEATHER_X = 0.04
FEATHER_Y = 0.03


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def interior_mean(im, x0, x1, y0, y1, step=4):
    rs = gs = bs = n = 0
    for y in range(y0, y1, step):
        for x in range(x0, x1, step):
            r, g, b, a = im.getpixel((x, y))
            if a > 200:
                rs += r
                gs += g
                bs += b
                n += 1
    return rs / max(1, n), gs / max(1, n), bs / max(1, n)


def main():
    dialog = Image.open(DIALOGUE).convert("RGBA")
    answer = Image.open(ANSWER).convert("RGBA")
    dw, dh = dialog.size
    aw, ah = answer.size

    d_mean = interior_mean(dialog, int(dw * .15), int(dw * .85), int(dh * .30), int(dh * .70))
    a_mean = interior_mean(answer, int(aw * .15), int(aw * .85), int(ah * .25), int(ah * .75))
    gain = [d / a for d, a in zip(d_mean, a_mean)]
    print("dialogue mean=%s answer mean=%s gain=%s" % (
        tuple(round(v) for v in d_mean), tuple(round(v) for v in a_mean), tuple(round(g, 3) for g in gain)))

    px = answer.load()
    fx, fy = max(1, int(aw * FEATHER_X)), max(1, int(ah * FEATHER_Y))
    for y in range(ah):
        fy_alpha = min(smooth(y / fy), smooth((ah - 1 - y) / fy))
        for x in range(aw):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            fx_alpha = min(smooth(x / fx), smooth((aw - 1 - x) / fx))
            r = min(255, int(r * gain[0]))
            g = min(255, int(g * gain[1]))
            b = min(255, int(b * gain[2]))
            px[x, y] = (r, g, b, int(a * fx_alpha * fy_alpha))
    answer.save(ANSWER)
    print("rewrote", ANSWER, answer.size)


if __name__ == "__main__":
    main()
