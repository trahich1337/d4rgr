from decimal import Decimal
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET


SATURATION = re.compile(rb"(<postfx_desaturation>)([^<]*)(</postfx_desaturation>)")
NUMBER = re.compile(rb"[-+]?\d+\.\d+")
BOOST = Decimal("1.20")
UPPER_BOUND = Decimal("1.30")


def boost_number(match):
    original = Decimal(match.group().decode("ascii"))
    if original <= 0:
        return match.group()
    adjusted = max(original, min(original * BOOST, UPPER_BOUND))
    return format(adjusted, ".4f").encode("ascii")


def boost_channel(match):
    body, count = NUMBER.subn(boost_number, match[2])
    if count != 13 or len(body.split()) != count:
        raise ValueError("Unexpected number of timecycle keyframes")
    return match[1] + body + match[3]


def tweak_weather(data):
    updated, count = SATURATION.subn(boost_channel, data)
    original_nodes = list(ET.fromstring(data).iter("postfx_desaturation"))
    edited_nodes = list(ET.fromstring(updated).iter("postfx_desaturation"))
    if count != 2 or len(original_nodes) != count or len(edited_nodes) != count:
        raise ValueError("Unexpected number of weather regions")
    if updated == data or SATURATION.sub(b"", updated) != SATURATION.sub(b"", data):
        raise ValueError("The edit must change only the saturation curves")
    return updated


def main():
    source, output = map(Path, sys.argv[1:])
    files = sorted(source.glob("w_*.xml"))
    if not files:
        raise ValueError("No source weather files")
    output.mkdir(parents=True, exist_ok=False)
    for file in files:
        (output / file.name).write_bytes(tweak_weather(file.read_bytes()))
    print(f"Verified {len(files)} weather profiles, {len(files) * 2 * 13} saturation keyframes.")


if __name__ == "__main__":
    main()
