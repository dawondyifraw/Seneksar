#!/usr/bin/env python3
"""Collect daily Synaxarium commemoration titles (English + Amharic + Ge'ez)
from Atrons.et's public Senkessar pages.

Only titles and source URLs are stored. Full readings stay on Atrons.et and
the app links there for the complete text. Pages are cached in tools/cache.
"""
from __future__ import annotations

import concurrent.futures
import json
import re
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
CACHE = ROOT / "tools" / "cache" / "atrons"
OUT = ROOT / "src" / "Seneksar" / "Assets" / "Data" / "synaxarium.json"
BASE = "https://atrons.et/senkessar/{slug}/{day}"
UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) SeneksarCalendar/1.0 (personal calendar reader)"

MONTHS = [
    ("meskerem", 30),
    ("tekemt", 30),
    ("hedar", 30),
    ("tahsas", 30),
    ("ter", 30),
    ("yekatit", 30),
    ("megabit", 30),
    ("miyazya", 30),
    ("genbot", 30),
    ("sene", 30),
    ("hamle", 30),
    ("nehase", 30),
    ("pagume", 5),
]

PUSH_RE = re.compile(r'self\.__next_f\.push\(\[1,("(?:[^"\\]|\\.)*")\]\)', re.S)


def fetch(slug: str, day: int) -> tuple[str, int, str]:
    cache = CACHE / f"{slug}-{day}.html"
    if cache.exists() and cache.stat().st_size > 5000:
        return slug, day, cache.read_text(encoding="utf-8", errors="ignore")
    url = BASE.format(slug=slug, day=day)
    req = urllib.request.Request(url, headers={"User-Agent": UA, "Accept-Language": "en,am;q=0.8"})
    last_err: Exception | None = None
    for attempt in range(4):
        try:
            with urllib.request.urlopen(req, timeout=40) as r:
                data = r.read().decode("utf-8", errors="ignore")
            cache.write_text(data, encoding="utf-8")
            return slug, day, data
        except Exception as e:  # noqa: BLE001
            last_err = e
            time.sleep(1.5 * (attempt + 1))
    raise RuntimeError(f"{slug}/{day}: {last_err}")


def parse_page(html: str) -> list[dict]:
    chunks = PUSH_RE.findall(html)
    if not chunks:
        raise ValueError("no RSC payload")
    payload = "".join(json.loads(c) for c in chunks)
    marker = '7:["$","$9",null,'
    i = payload.find(marker)
    if i < 0:
        # fallback: locate the props row directly
        m = re.search(r'"monthSlug":"[a-z]+","day":\d+,"editions"', payload)
        if not m:
            raise ValueError("props not found")
        start = payload.rfind('["$",', 0, m.start())
        if start < 0:
            start = payload.rfind('[', 0, m.start())
        arr, _ = json.JSONDecoder().raw_decode(payload[start:])
    else:
        arr, _ = json.JSONDecoder().raw_decode(payload[i + 2:])
    props = arr[3]["children"][3]
    out = []
    for com in props.get("commemorations", []):
        titles = com.get("titles") or {}
        out.append(
            {
                "n": com.get("ordinal"),
                "en": (titles.get("EN") or "").strip(),
                "am": (titles.get("AM") or "").strip(),
                "ge": (titles.get("GEZ") or "").strip(),
            }
        )
    return out


def main() -> int:
    CACHE.mkdir(parents=True, exist_ok=True)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    jobs = [(slug, d) for slug, n in MONTHS for d in range(1, n + 1)]
    pages: dict[tuple[str, int], str] = {}
    errors = []
    with concurrent.futures.ThreadPoolExecutor(max_workers=5) as ex:
        futs = {ex.submit(fetch, s, d): (s, d) for s, d in jobs}
        for fut in concurrent.futures.as_completed(futs):
            s, d = futs[fut]
            try:
                slug, day, html = fut.result()
                pages[(slug, day)] = html
            except Exception as e:  # noqa: BLE001
                errors.append(str(e))
                print("ERR", e, file=sys.stderr)
    data = {"source": "https://atrons.et/senkessar", "months": {}}
    total = 0
    for slug, n in MONTHS:
        month_data = {}
        for day in range(1, n + 1):
            html = pages.get((slug, day))
            if not html:
                continue
            try:
                coms = parse_page(html)
            except Exception as e:  # noqa: BLE001
                errors.append(f"parse {slug}/{day}: {e}")
                continue
            month_data[str(day)] = [c for c in coms if c["en"] or c["am"]]
            total += len(month_data[str(day)])
        data["months"][slug] = month_data
    OUT.write_text(json.dumps(data, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(f"pages={len(pages)}/{len(jobs)} commemorations={total} errors={len(errors)}")
    for m, _ in MONTHS:
        print(f"  {m}: {len(data['months'][m])} days, {sum(len(v) for v in data['months'][m].values())} entries")
    for e in errors[:10]:
        print("  !", e)
    return 1 if errors else 0


if __name__ == "__main__":
    raise SystemExit(main())
