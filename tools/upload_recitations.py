"""Uploads what prepare_recitations.py made to Cloudflare R2. Only new and changed files are sent.

Run:  npx wrangler login                       (once, opens the browser)
      python tools/upload_recitations.py
"""
import hashlib
import json
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from threading import Lock

BUCKET = "salah-times"
OUT = Path(__file__).resolve().parent.parent / "release" / "recitations"
DONE = OUT / "uploaded.json"
NPX = ["npx.cmd" if sys.platform == "win32" else "npx", "--yes", "--package", "wrangler@4"]
lock = Lock()


def find_wrangler():
    """Its script, to run it with node: cmd would break names with & and quotes in them."""
    find = ["where", "wrangler.cmd"] if sys.platform == "win32" else ["which", "wrangler"]
    found = subprocess.run(NPX + find, check=True, capture_output=True, text=True).stdout.split("\n")[0].strip()
    return str(Path(found).parent.parent / "wrangler" / "bin" / "wrangler.js")


def mark(item):
    content = hashlib.sha256(Path(item["file"]).read_bytes()).hexdigest()
    headers = [item["type"], item["cache"], item.get("disposition", "")]
    return hashlib.sha256((content + "|".join(headers)).encode()).hexdigest()[:24]


def send(wrangler, item):
    command = ["node", wrangler, "r2", "object", "put", f"{BUCKET}/{item['key']}", "--remote", "--file", item["file"],
               "--content-type", item["type"], "--cache-control", item["cache"]]
    if "disposition" in item:
        command += ["--content-disposition", item["disposition"]]
    for attempt in range(3):
        result = subprocess.run(command, capture_output=True, text=True, encoding="utf-8", errors="replace", cwd=OUT)
        if result.returncode == 0:
            return True
    print(f"FAILED {item['key']}\n{result.stdout[-600:]}{result.stderr[-600:]}", flush=True)
    return False


def main():
    items = json.loads((OUT / "upload.json").read_text(encoding="utf-8"))
    done = json.loads(DONE.read_text(encoding="utf-8")) if DONE.exists() else {}
    marks = {item["key"]: mark(item) for item in items}
    todo = [item for item in items if done.get(item["key"]) != marks[item["key"]]]
    print(f"{len(todo)} of {len(items)} files to send", flush=True)
    if not todo:
        return
    wrangler = find_wrangler()
    count = 0

    def handle(item):
        nonlocal count
        if not send(wrangler, item):
            return False
        with lock:
            count += 1
            done[item["key"]] = marks[item["key"]]
            DONE.write_text(json.dumps(done, indent=1), encoding="utf-8")
            print(f"{count}/{len(todo)} {item['key']}", flush=True)
        return True

    # The list goes last and alone, so it never names a file that is not there yet.
    first, last = [item for item in todo if item["key"] != "list.json"], [item for item in todo if item["key"] == "list.json"]
    with ThreadPoolExecutor(4) as pool:
        fine = all(list(pool.map(handle, first)))
    if not fine:
        sys.exit("Some files failed, so the list was not updated. Run it again.")
    for item in last:
        if not handle(item):
            sys.exit(1)
    print("UPLOAD DONE")


if __name__ == "__main__":
    main()
