"""python gate.py 6 sample.png   or   python gate.py 7 transition.png 6"""
from pathlib import Path
import csv, sys
import numpy as np
from PIL import Image

def measure(path):
    with Image.open(path) as im:
        if im.size != (1280, 800):
            raise ValueError("Expected a 1280 x 800 background without UI")
        y = np.asarray(im.convert("RGB")) @ [0.2126, 0.7152, 0.0722]
    return np.array([(y < 32).mean()*100, *np.percentile(y[:,832:], [95,99]),
                     np.percentile(y[:,:832],99.9)])

def check(frame, refs):
    low, high = refs.min(axis=0), refs.max(axis=0)
    return [name for name, ok in zip(("black32", "right95", "right99", "left99.9"),
        (low[0]-5 <= frame[0] <= high[0]+5, frame[1] <= high[1]+6,
         frame[2] <= high[2]+12, frame[3] >= low[3]*.55)) if not ok]

if __name__ == "__main__":
    if len(sys.argv) not in (3,4):
        raise SystemExit(__doc__)
    with Path(__file__).with_name("baseline.csv").open(encoding="utf8") as src:
        rows = {r[0]:list(map(float,r[4:])) for r in list(csv.reader(src))[1:]}
    frame = measure(sys.argv[2])
    bad = check(frame, np.array([rows[i] for i in sys.argv[1::2]]))
    print(frame.round(2), "FAIL " + ", ".join(bad) if bad else "PASS")
    sys.exit(bool(bad))
