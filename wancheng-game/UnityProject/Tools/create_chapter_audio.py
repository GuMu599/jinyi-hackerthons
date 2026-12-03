"""Build Chapter One's original sound beds and optional local scratch voice clips."""

import argparse
import array
import math
from pathlib import Path
import random
import subprocess
import tempfile
import wave


RATE = 22050
RESOURCES = Path(__file__).resolve().parents[1] / "Assets" / "Wancheng" / "Resources"
ZH = " (中文（中国大陆）)"
ACTORS = {
    "wu": ("Reed" + ZH, 175, 0.85), "zhao": ("Rocko" + ZH, 184, 1.08),
    "chen": ("Eddy" + ZH, 170, 1.04), "father": ("Grandpa" + ZH, 166, 0.94),
    "mother": ("Grandma" + ZH, 177, 1.03), "sister": ("Flo" + ZH, 174, 1.11),
    "corporal": ("Reed" + ZH, 164, 0.95), "soldier": ("Eddy" + ZH, 196, 0.95),
    "cart": ("Rocko" + ZH, 188, 0.91),
}
LINES = [
    ("wu", "陈安！"), ("zhao", "陈安，听见没有？"), ("wu", "能动就应一声！"),
    ("zhao", "陈安！"), ("father", "陈安，扶住这边，覅松手。"), ("chen", "实梗？"),
    ("father", "对。等我扎牢。"), ("mother", "陈安，吃饭哉。叫你爹把手上的活放下。"),
    ("sister", "阿哥，坐我旁边。"), ("chen", "姆妈，等我洗手。"),
    ("corporal", "散了就认这面旗，回运送队。"), ("wu", "陈安！往旗这边！"),
    ("soldier", "让开！后面还要过！"), ("wu", "陈安，过来搭手。咱们这队运器材。"),
    ("corporal", "墙下的前队等这车上的器材。车过不了窄路，他们就接不到。"),
    ("chen", "哪儿卡住了？"), ("zhao", "右轮压住牵绳，前头又有木料。我抬车，你抽绳，再把木料移开。"),
    ("wu", "外侧我挡着。你们动手。"), ("cart", "车尾我扶住。"),
]


def pcm(name, seconds, signal):
    destination = RESOURCES / "WorldAudio" / (name + ".wav")
    destination.parent.mkdir(parents=True, exist_ok=True)
    samples = array.array("h")
    for index in range(round(seconds * RATE)):
        value = signal(index / RATE)
        samples.append(round(32767 * max(-1.0, min(value, 1.0))))
    with wave.open(str(destination), "wb") as output:
        output.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        output.writeframes(samples.tobytes())


def tone(time, frequency):
    return math.sin(math.tau * time * frequency)


def smooth_attack(time, duration):
    fraction = min(time / duration, 1.0)
    return fraction * fraction * (3.0 - 2.0 * fraction)


def falling_tone(time, floor, sweep, speed):
    cycles = floor * time - sweep * math.expm1(-speed * time) / speed
    return tone(cycles, 1)


def hide_drum(time):
    if not 0 <= time < 1.6:
        return 0.0
    skin = smooth_attack(time, 0.047) * math.exp(-time * 7.5) * (
        0.24 * falling_tone(time, 122, 22, 13) + 0.10 * tone(time, 171)
    )
    resonance = smooth_attack(time, 0.071) * math.exp(-time * 4.8) * (
        0.46 * falling_tone(time, 67, 17, 7) + 0.13 * tone(time, 91)
    )
    return (skin + resonance) * smooth_attack(1.6 - time, 0.18)


def field(seconds, outdoors):
    generator = random.Random(214 if outdoors else 31)
    slow = 0.0
    rustle = 0.0
    wind = 0.0
    distant = ((1.6, 0.18), (2.35, 0.09), (8.1, 0.16), (8.66, 0.12), (13.2, 0.15))
    creaks = (1.7, 5.3, 6.0, 8.8, 11.9)

    def signal(time):
        nonlocal slow, rustle, wind
        grain = generator.uniform(-1, 1)
        slow += (grain - slow) * 0.024
        rustle += (grain - rustle) * 0.18
        fade = min(1.0, time * 3.0, (seconds - time) * 3.0)
        if outdoors:
            wind += (slow - wind) * 0.035
            wash = (0.17 + 0.065 * tone(time, 0.27)) * wind
            drums = sum(weight * hide_drum(time - start) for start, weight in distant)
            return fade * (wash + drums)

        passage = 0.17 * slow + 0.016 * rustle
        for start in creaks:
            age = time - start
            if 0 <= age < 0.31:
                passage += min(age * 90, 1) * math.exp(-age * 15) * (
                    0.055 * rustle + 0.016 * tone(age, 565 + age * 360)
                )
        return fade * passage

    return signal


def world_audio():
    pcm("battle", 17, field(17, True))
    pcm("home", 13, field(13, False))
    pcm("drum", 1.6, hide_drum)
    grain = random.Random(101)
    tread = 0.0
    cloth = 0.0

    def footstep(time):
        nonlocal tread, cloth
        noise = grain.uniform(-1, 1)
        tread += (noise - tread) * 0.038
        cloth += (tread - cloth) * 0.27
        heel = smooth_attack(time, 0.032) * math.exp(-time * 18) * (
            0.24 * falling_tone(time, 53, 42, 17) + 0.38 * tread
        )
        brush = smooth_attack(time, 0.055) * math.exp(-time * 13) * 0.30 * cloth
        return (heel + brush) * smooth_attack(0.33 - time, 0.07)

    pcm("steps", 0.33, footstep)
    pcm("order", 1.08, lambda t: min(t * 36, 1) * math.exp(-t * 5.6) * (
        0.16 * tone(t, 384) + 0.045 * tone(t, 792)
    ))


def battlefield_audio():
    def sound_bed(seconds, seed, boots=(), equipment=(), drum_calls=()):
        rng = random.Random(seed)
        low = 0.0
        mid = 0.0
        grit = 0.0

        def signal(time):
            nonlocal low, mid, grit
            noise = rng.uniform(-1.0, 1.0)
            low += (noise - low) * 0.016
            mid += (noise - mid) * 0.042
            grit += (noise - grit) * 0.088
            value = 0.0

            # Heel, sliding tread and equipment give each passing group an uneven cadence.
            for start, weight in boots:
                age = time - start
                if 0 <= age < 0.34:
                    onset = smooth_attack(age, 0.033) * math.exp(-age * 19)
                    heel = 0.37 * falling_tone(age, 49, 55, 24) + 0.35 * mid
                    drag = smooth_attack(age, 0.095) * math.exp(-age * 12) * (0.39 * grit + 0.34 * mid)
                    value += weight * (onset * heel + drag) * smooth_attack(0.34 - age, 0.07)

            # Wood shield, strap and mail settle at different rates after a person moves.
            for start, weight in equipment:
                age = time - start
                if 0 <= age < 0.68:
                    wood = smooth_attack(age, 0.037) * math.exp(-age * 20) * (
                        0.28 * falling_tone(age, 141, 53, 20) + 0.16 * tone(age, 223) + 0.22 * mid
                    )
                    gear = smooth_attack(age, 0.098) * math.exp(-age * 8) * (
                        0.41 * mid + 0.25 * grit + 0.056 * falling_tone(age, 263, 92, 12)
                    )
                    value += weight * (wood + gear) * smooth_attack(0.68 - age, 0.17)

            # Signals from defenders on the intact wall, softened by the distance.
            if drum_calls:
                value += 0.037 * low
            for start, weight in drum_calls:
                value += weight * hide_drum(time - start)

            return value * min(1.0, time * 6, (seconds - time) * 4)

        return signal

    left_steps = (
        (0.72, 0.68), (1.10, 0.95), (1.35, 0.54), (1.82, 0.81), (2.15, 0.47), (2.58, 0.69),
        (3.01, 0.37), (4.67, 0.56), (5.12, 0.72), (5.38, 0.42), (5.89, 0.60), (6.24, 0.43),
        (7.51, 0.36), (8.19, 0.50), (8.67, 0.31), (10.98, 0.64), (11.30, 0.77), (11.77, 0.66),
        (12.05, 0.48), (12.63, 0.41), (13.06, 0.39),
    )
    right_steps = ((1.09, 0.39), (1.59, 0.53), (4.36, 0.51), (4.80, 0.37), (7.99, 0.65),
                   (8.32, 0.46), (8.87, 0.61), (9.2, 0.51), (12.83, 0.57), (13.26, 0.49), (14.42, 0.40))
    right_gear = ((0.8, 0.59), (2.43, 0.44), (3.78, 0.63), (5.72, 0.75), (5.95, 0.32),
                  (7.53, 0.45), (8.42, 0.69), (10.67, 0.56), (12.18, 0.54), (12.53, 0.45),
                  (15.15, 0.63), (15.65, 0.37), (16.65, 0.42))
    wall_drums = ((0.72, 0.43), (1.38, 0.29), (5.13, 0.38), (5.94, 0.26), (6.37, 0.23),
                  (10.2, 0.44), (10.85, 0.35), (15.69, 0.34), (16.45, 0.21),
                  (19.75, 0.38), (20.32, 0.30), (21.19, 0.19))
    pcm("detachment_left", 15, sound_bed(15, 20, boots=left_steps,
                                        equipment=((2.5, 0.38), (6.27, 0.32), (12.13, 0.28))))
    pcm("camp_right", 18, sound_bed(18, 27, boots=right_steps, equipment=right_gear))
    pcm("walls_far", 23, sound_bed(23, 69, drum_calls=wall_drums))


def voice_audio():
    destination = RESOURCES / "Voice"
    destination.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="wancheng-voice-") as scratch:
        original = Path(scratch) / "utterance.aiff"
        for index, (speaker, line) in enumerate(LINES, 1):
            name, speed, pitch = ACTORS[speaker]
            stem = f"{index:02d}_{speaker}"
            subprocess.run(["say", "-v", name, "-r", str(speed), "-o", str(original), line], check=True)
            # A lightly rolled-off scratch track leaves headroom for wind, footfalls and subtitles.
            destination_clip = destination / (stem + ".wav")
            filters = f"asetrate={round(22050 * pitch)},aresample=22050,highpass=f=100,lowpass=f=6500,volume=0.85"
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(original), "-af", filters,
                            "-ac", "1", "-c:a", "pcm_s16le", str(destination_clip)], check=True)
            with wave.open(str(destination_clip), "rb") as clip:
                if clip.getnframes() < RATE // 4:
                    raise RuntimeError(f"Local speech service returned a silent clip: {stem}")
            print(stem, flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    tracks = {"world": world_audio, "battlefield": battlefield_audio, "voice": voice_audio}
    parser.add_argument("track", choices=tracks)
    tracks[parser.parse_args().track]()
