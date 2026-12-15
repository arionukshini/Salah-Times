"""Gets a folder of tagged MP3 files ready to be hosted, so the apps can stream them.

Makes release/recitations with list.json and the covers. The audio is not copied: upload.json
says which file goes to which address. Run it again after adding or changing recitations.

Run:  python tools/prepare_recitations.py "E:/Other/Nasheeds/Spotify Quran"
Needs ffmpeg and ffprobe.
"""
import hashlib
import json
import re
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "release" / "recitations"
LEVELS = 200  # the bars of the waveform
PIECE = 0.35  # seconds
RATE = 8000


def run(*command):
    return subprocess.run(command, check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE).stdout


def slug(name):
    """"Surah Al-Ma'un - Ibrahim Idris" becomes "surah-al-maun-ibrahim-idris"."""
    plain = name.lower().replace("&", " and ").replace("'", "")
    return re.sub(r"[^a-z0-9]+", "-", plain).strip("-")


def levels(path, seconds):
    """How loud a short piece at the start of each bar is, from 0 to 100. The pauses show better than in whole bars."""
    step = seconds / LEVELS
    piece = min(PIECE, step)
    filters = (f"aresample={RATE},asetnsamples=n={round(piece * RATE)}:p=1,astats=metadata=1:reset=1,"
               "ametadata=mode=print:key=lavfi.astats.Overall.RMS_level:file=-")
    text = run("ffmpeg", "-v", "error", "-i", str(path), "-map", "0:a", "-ac", "1", "-af", filters, "-f", "null", "-").decode()
    pieces = [10 ** (float(value) / 20) for value in re.findall(r"RMS_level=(\S+)", text)]
    loud = [pieces[min(len(pieces) - 1, round(i * step / piece))] for i in range(LEVELS)]
    # The loudest few would push all others down, so they are cut a little.
    top = sorted(loud)[LEVELS * 96 // 100] or 1
    return [round(min(1, value / top) * 100) for value in loud]


def read(path):
    info = json.loads(run("ffprobe", "-v", "error", "-show_entries", "format=duration:format_tags:stream=codec_type", "-of", "json", str(path)))
    tags = info["format"]["tags"]
    seconds = float(info["format"]["duration"])
    cover = run("ffmpeg", "-v", "error", "-i", str(path), "-map", "0:v:0", "-c", "copy", "-f", "image2pipe", "-")
    cover_name = f"covers/{hashlib.sha256(cover).hexdigest()[:12]}.jpg"
    (OUT / cover_name).write_bytes(cover)
    item = {
        "id": slug(path.stem),
        "name": path.name,
        "title": tags["title"],
        "reciter": tags["artist"],
        "surah": int(tags["track"]) if "track" in tags else None,
        "seconds": round(seconds, 2),
        "bytes": path.stat().st_size,
        "hash": hashlib.sha256(path.read_bytes()).hexdigest()[:16],
        "audio": f"audio/{slug(path.stem)}.mp3",
        "cover": cover_name,
        "levels": levels(path, seconds),
    }
    return item


def main():
    folder = Path(sys.argv[1])
    (OUT / "covers").mkdir(parents=True, exist_ok=True)
    for old in (OUT / "covers").glob("*.jpg"):
        old.unlink()
    with ThreadPoolExecutor(8) as pool:
        items = list(pool.map(read, sorted(folder.glob("*.mp3"))))
    ids = [item["id"] for item in items]
    assert len(set(ids)) == len(ids), "two files would get the same address"
    items.sort(key=lambda item: (item["surah"] or 115, item["id"]))

    lines = ",\n".join("    " + json.dumps(item, ensure_ascii=False, separators=(",", ":")) for item in items)
    (OUT / "list.json").write_text('{\n  "version": 1,\n  "recitations": [\n' + lines + "\n  ]\n}\n", encoding="utf-8")

    week, year = "public, max-age=604800", "public, max-age=31536000, immutable"
    uploads = [{"key": item["audio"], "file": str(folder / item["name"]), "type": "audio/mpeg", "cache": week,
                "disposition": f'inline; filename="{item["name"]}"'} for item in items]
    uploads += [{"key": key, "file": str(OUT / key), "type": "image/jpeg", "cache": year} for key in sorted({item["cover"] for item in items})]
    # Last, so it never names a file that is not there yet.
    uploads.append({"key": "list.json", "file": str(OUT / "list.json"), "type": "application/json; charset=utf-8", "cache": "public, max-age=300"})
    (OUT / "upload.json").write_text(json.dumps(uploads, ensure_ascii=False, indent=1), encoding="utf-8")

    total = sum(item["bytes"] for item in items)
    print(f"{len(items)} recitations, {total / 1e9:.2f} GB, {len(uploads) - len(items) - 1} covers, list.json {(OUT / 'list.json').stat().st_size / 1000:.0f} KB")


if __name__ == "__main__":
    main()
