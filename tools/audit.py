"""Read-only locale audit for the StarsAboveCNUltra client mod. Requires Python 3.10+ and hjson."""
from __future__ import annotations

import argparse
from collections import Counter
from hashlib import sha256
import json
from pathlib import Path
import re
import struct
import sys
import zlib

import hjson

ROOT = Path(__file__).resolve().parents[1]
BASELINE = ROOT / "tools" / "upstream.json"
PATCH = ROOT / "Localization" / "zh-Hans.hjson"
LOCALES = ("en-US", "zh-Hans")
TOKEN = re.compile(r"\{[^{}]+\}")
COLOR = re.compile(r"\[c/[a-fA-F0-9]{6}:[^\]\n]+\]")


def require(ok, reason):
    if not ok:
        raise ValueError(reason)


def strings(tree, parent=""):
    """tML's $parentVal denotes the value of a node which also has children."""
    for name, value in tree.items():
        key = parent if name == "$parentVal" else ".".join(filter(None, (parent, name)))
        if isinstance(value, dict):
            yield from strings(value, key)
        else:
            yield key, str(value)


def unique(pairs):
    result = {}
    for key, value in pairs:
        require(key not in result, f"Duplicate key: {key}")
        result[key] = value
    return result


def locale(data, strict=False):
    text = data.decode("utf-8-sig").replace("\r\n", "\n")
    tree = (json.loads if strict else hjson.loads)(text, object_pairs_hook=unique)
    if strict:
        require(list(tree) == ["Mods"] and list(tree["Mods"]) == ["StarsAbove"],
                "Patch must be scoped only to Mods.StarsAbove")
    return unique(strings(tree["Mods"]["StarsAbove"]))


def read_tmod(path):
    """Read only the two language tables from the installed 1.4.4 mod. Never load its DLL."""
    with path.open("rb") as f:
        def number():
            return struct.unpack("<i", f.read(4))[0]

        def string():
            length = 0
            for shift in range(0, 35, 7):
                b = f.read(1)[0]
                length |= (b & 127) << shift
                if b < 128:
                    require(length < 65536, "Unexpected length in the tmod index")
                    return f.read(length).decode("utf-8")
            raise ValueError("Invalid length in the tmod index")

        require(f.read(4) == b"TMOD", "Expected a .tmod")
        loader = string()
        f.seek(276, 1)
        size = number()
        require(size == path.stat().st_size - f.tell(), "Invalid .tmod size")
        require(string() == "StarsAbove", "Choose the original StarsAbove.tmod")
        version = string()
        count = number()
        require(0 < count <= 300000, "Unexpected tmod layout")
        index = [(string(), number(), number()) for _ in range(count)]
        names = {f"Localization/{lang}.hjson": lang for lang in LOCALES}
        found = {}
        for key, length, stored in index:
            require(0 <= stored <= size and length >= 0, "Invalid file size")
            if key not in names:
                f.seek(stored, 1)
                continue
            require(max(length, stored) < 32 * 1024 * 1024, "Unexpected language table size")
            raw = f.read(stored)
            data = raw if length == stored else zlib.decompressobj(-15).decompress(raw, length + 1)
            require(len(data) == length, f"Invalid language data: {key}")
            found[names[key]] = locale(data)
        require(all(l in found for l in LOCALES), "Localization layout changed. Check the .tmod manually.")
        return version, loader, found


def fingerprints(tables):
    return {lang: {k: sha256(v.encode()).hexdigest()[:24] for k, v in table.items()}
            for lang, table in tables.items()}


INLINE = re.compile(r"\[(?!c/)[A-Za-z]+(?:/[^:\]\s]+)?:[^\]\n]+\]")
CREDIT = "\n[c/C74848:内置简中由][c/912E37:灾厄维基汉化组][c/C74848:提供，感谢各位译者。]"


def color_counts(text):
    return Counter(tag[3:9].upper() for tag in COLOR.findall(text))


# Only these keys may add a status line. Strip the exact line before comparing
# the original colors, item links and parameter counts. Config and prism text
# can also be drawn without Terraria's item chat parser.
def status_lines():
    lines = {}
    def item(name, text, color="FFBE73", *, both=False):
        for suffix in (("Tooltip", "ShortTooltip") if both else ("Tooltip",)):
            lines[f"Items.{name}.{suffix}"] = f"[c/{color}:【{text}】]\n"

    item("OriginInfinity", "武器特效未实装，以下为预留说明", both=True)
    item("RupturedHeaven", "武器开发中，部分效果尚未完成", both=True)
    item("IgnitionAstra", "原作标注为已移除武器", "BCC3D8", both=True)
    item("Persephone", "无法正常获得", "BCC3D8", both=True)
    item("EveryMomentMatters", "当前版本无合成配方", "BCC3D8", both=True)
    item("EssenceOfTheCosmos", "原作标注为不可获得", "BCC3D8")
    for name in ("EssenceOfPerfection", "EssenceOfTheUnderworldGoddess"):
        item(name, "无法正常获得", "BCC3D8")
    for name in ("PrismOfTheCosmicPhoenix", "PrismOfTheRuinedKing"):
        item(name, "旧版棱晶，无法正常获得", "BCC3D8")
    for name in ("BlackSilenceGloves", "BlackSilenceHead", "ManifestationCape",
                 "RedMistBody", "RedMistGloves", "RedMistHead", "RedMistLegs"):
        item(name, "仅作外观，无法单独获得", "A6D7EB")
    item("LunaYSol", "原作预留", "BCC3D8")
    for bonus in ("PaleHeart", "Pyrogenic"):
        lines[f"StellarNova.StellarPrisms.{bonus}AspectBonus"] = "【此加成尚未实装】"
    lines["Configs.StarsAboveServersideConfig.DisableBossAggro.Tooltip"] = "【开发中】"
    return lines


STATUS_LINES = status_lines()


def validate_rich(en, zh, patch):
    """Compare effective text including inherited translations, allowing Chinese word order."""
    counts = Counter()
    require(STATUS_LINES.keys() <= patch.keys(), "Missing status translations")
    for key, original in en.items():
        text = patch.get(key, zh.get(key, original))
        if key in STATUS_LINES:
            prefix = STATUS_LINES[key]
            require(text.startswith(prefix) and text.count(prefix.rstrip()) == 1, f"Status: {key}")
            text = text.removeprefix(prefix)
            require(text.strip() and not text.startswith(("【", "\\n")), f"Status body: {key}")
        if key == "Items.SpatialDisk.Tooltip":
            require(text.endswith(CREDIT), f"Missing translation credits: {key}")
            text = text.removesuffix(CREDIT)
        # The upstream EN slot is blank but its built-in zh-Hans text takes three arguments.
        pattern = zh[key] if key == "Buffs.PowerStrikeBuff.Description" and not original else original
        require(Counter(TOKEN.findall(pattern)) == Counter(TOKEN.findall(text)), f"Arguments: {key}")
        require(text.count("[c/") == len(COLOR.findall(text)), f"Broken color span: {key}")
        require(color_counts(original) == color_counts(text), f"Color mismatch: {key}")
        require(Counter(INLINE.findall(original)) == Counter(INLINE.findall(text)), f"Inline tags: {key}")
        require(original.count("[") == text.count("[") and original.count("]") == text.count("]"),
                f"Square brackets: {key}")
        counts["keys"] += bool(COLOR.search(original))
        counts["colors"] += len(COLOR.findall(original))
        counts["inline"] += len(INLINE.findall(original))
        counts["slots"] += len(TOKEN.findall(pattern))
    print(f"Verified {len(STATUS_LINES)} status labels, including all five long/short pairs.")
    print(f"Matched {counts['colors']} colors in {counts['keys']} keys, "
          f"{counts['inline']} inline tags and {counts['slots']} parameters. Chinese credits checked separately.")


def validate_metadata():
    # Also check fixed text displayed directly from the original mod's code.
    code = (ROOT / "LiteralOverlay.cs").read_text("utf-8-sig").split("[] Sites", 1)[0]
    pairs = re.findall(r'^\s*\["([^"\n]*)"\] = "([^"\n]*)",$', code, re.M)
    require(pairs and len(pairs) == len(set(key for key, _ in pairs)), "Check literal table structure")
    for key, value in pairs:
        require(color_counts(key) == color_counts(value) and value.count("[c/") == len(COLOR.findall(value)),
                f"Runtime color: {key}")
        for pattern in (INLINE, TOKEN):
            require(Counter(pattern.findall(key)) == Counter(pattern.findall(value)), f"Runtime tags: {key}")
    print(f"Checked {len(pairs)} runtime translations.")
    config = {}
    for line in (ROOT / "build.txt").read_text("utf-8-sig").splitlines():
        if "=" in line:
            key, value = line.split("=", 1)
            require(key.strip() not in config, f"Duplicate build option: {key}")
            config[key.strip()] = value.strip()
    for key, value in {"modReferences": "StarsAbove", "translationMod": "true", "side": "Client",
                       "sortAfter": "StarsAbove"}.items():
        require(config.get(key) == value, f"Unexpected build option: {key}")



def validate(en, zh, patch):
    validate_metadata()
    validate_rich(en, zh, patch)
    for k, v in patch.items():
        require(k in en, f"Unknown or retired key: {k}")
        require(not k.endswith(".E") and en[k] not in {"x", "X", "???"}, f"Reserved value: {k}")
        require(v.strip() and "\ufffd" not in v and not v.startswith("Mods."), f"Bad text: {k}")
        require(v != zh.get(k) and v != en[k], f"Redundant override: {k}")
        require(Counter(TOKEN.findall(en[k])) == Counter(TOKEN.findall(v)), f"Format arguments: {k}")
        require(v.count("[") == v.count("]") and v.count("（") == v.count("）"), f"Brackets: {k}")
        require(v.count("[c/") == len(COLOR.findall(v)), f"Color codes: {k}")
    missing = en.keys() - zh.keys()
    excluded = missing - patch.keys()
    unresolved = [k for k in excluded if en[k] and not k.endswith(".E") and en[k] != "???"]
    require(not unresolved, f"Missing text: {sorted(unresolved)[:20]}")
    print(f"English {len(en)}, built-in zh-Hans {len(zh)}, patch {len(patch)}")
    print(f"Added {len(missing & patch.keys())}, revised {len(zh.keys() & patch.keys())}, "
          f"preserved {len(excluded)}, unhandled {len(unresolved)}")
    print("Passed: scope, keys, control values, format arguments, brackets and color tags.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("original", type=Path, help="Path to your installed StarsAbove.tmod")
    parser.add_argument("--patch", type=Path, default=PATCH, help="Optional alternate zh-Hans.hjson")
    args = parser.parse_args()
    version, loader, tables = read_tmod(args.original)
    patch = locale(args.patch.read_bytes(), strict=True)
    baseline = json.loads(BASELINE.read_text("utf-8"))
    print(f"StarsAbove {version}, compiled for tML {loader}. Baseline {baseline['version']}.")
    changed = version != baseline["version"]
    for lang, new in fingerprints(tables).items():
        old = baseline["entries"][lang]
        for kind, keys in (("+", new.keys() - old.keys()), ("-", old.keys() - new.keys()),
                           ("~", {k for k in old.keys() & new.keys() if old[k] != new[k]})):
            for key in sorted(keys):
                changed = True
                print(lang, kind, key, "[overridden]" if key in patch else "")
    validate(tables["en-US"], tables["zh-Hans"], patch)
    if changed:
        print("Upstream changed. Recheck the flagged keys before accepting a new baseline.")
        return 2
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except (OSError, ValueError, KeyError, IndexError, TypeError, struct.error, zlib.error) as exc:
        sys.exit(f"Audit failed: {exc}")
