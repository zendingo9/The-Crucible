"""Find potential two-frame oscillations in an exported loop or a sequence of zero-padded PNGs."""
import argparse
from pathlib import Path

from PIL import Image, ImageChops, ImageSequence, ImageStat


def samples(source):
    if source.is_dir():
        for path in sorted(source.glob("*.png")):
            with Image.open(path) as image:
                yield image.convert("L").resize((112, 63))
    else:
        with Image.open(source) as image:
            for frame in ImageSequence.Iterator(image):
                yield frame.convert("L").resize((112, 63))


def compare(frames, loop):
    def row(index, a, b, c):
        step = delta(b, c)
        back = delta(a, c)
        flag = min(delta(a, b), step) > 1.8 * max(back, .02) and step > 2.5
        return index, step, back, flag

    # Preserve only the two preceding thumbnails and two boundary frames.
    first, previous = [], []
    count = 0
    for count, frame in enumerate(frames, 1):
        if count <= 2:
            first.append(frame)
        previous.append(frame)
        if len(previous) == 3:
            yield row(count - 1, *previous)
            previous.pop(0)
    if count < 3:
        raise ValueError("need at least three frames")
    if loop:
        yield row(0, *previous, first[0])
        yield row(1, previous[1], *first)


def delta(a, b):
    return ImageStat.Stat(ImageChops.difference(a, b)).mean[0]


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="animated GIF or ordered PNG directory")
    parser.add_argument("--loop", action="store_true", help="also compare across the seam")
    args = parser.parse_args()
    try:
        print("frame,previous_delta,two_back_delta,flag")
        for index, step, back, flag in compare(samples(args.source), args.loop):
            print(f"{index},{step:.4f},{back:.4f},{int(flag)}")
    except (OSError, ValueError) as error:
        parser.error(str(error))
