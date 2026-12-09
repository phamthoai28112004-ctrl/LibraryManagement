"""Tai anh bia cho du lieu seed (dau-sach.json) tu Open Library / Google Books.

Anh duoc thu nho, luu vao backend/src/Library.Infrastructure/Persistence/Seed/covers/<slug>.jpg
va ten tep duoc ghi vao truong "anhBia" cua dau-sach.json. CatalogSeeder se nap anh khi seed.

Chay (can Python 3.10+ va Pillow):
    python scripts/fetch-covers.py            # chi tai cho sach chua co anh
    python scripts/fetch-covers.py --force    # tai lai tat ca
    python scripts/fetch-covers.py --only "Clean Code"

Muon dung anh tu chon: dat tep .jpg vao thu muc covers roi sua "anhBia" bang tay, script se khong ghi de
(tru khi dung --force / --only).
Sach dich: them truong "tenGoc" (ten ban goc) de tim theo ten goc.
Anh tai ve bi sai: xoa tep va dat "anhBia": "" -> script bo qua cuon do, web dung bia mau tu dong.
Nen xem lai anh sau khi tai: tim theo ten sach doi khi lay nham bia.
"""

from __future__ import annotations

import argparse
import difflib
import io
import json
import re
import sys
import time
import unicodedata
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SEED_DIR = ROOT / "backend/src/Library.Infrastructure/Persistence/Seed"
DATA_FILE = SEED_DIR / "data/dau-sach.json"
COVER_DIR = SEED_DIR / "covers"

TARGET_WIDTH = 360          # du cho the sach va trang chi tiet; giu dung luong repo nho
MIN_WIDTH = 120             # nho hon thi coi nhu anh loi / anh "khong co bia"
JPEG_QUALITY = 82
USER_AGENT = "LibraryManagement-seed-script/1.0"


google_disabled = False  # Google Books het han muc trong ngay (429) -> bo qua cho het lan chay


def http_get(url: str, timeout: int = 20) -> bytes | None:
    global google_disabled
    req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    for attempt in range(3):
        try:
            with urllib.request.urlopen(req, timeout=timeout) as resp:
                return resp.read()
        except urllib.error.HTTPError as e:
            if e.code in (404, 400):
                return None
            if e.code == 429:
                if "googleapis.com" in url:
                    google_disabled = True
                    print("  !  Google Books het han muc, bo qua nguon nay.")
                    return None
                time.sleep(3 * (attempt + 1))
                continue
            return None
        except (urllib.error.URLError, TimeoutError):
            time.sleep(1 + attempt)
    return None


def http_json(url: str) -> dict | None:
    raw = http_get(url)
    if raw is None:
        return None
    try:
        return json.loads(raw)
    except json.JSONDecodeError:
        return None


def normalize(text: str) -> str:
    # Giu phan biet C / C++ / C# truoc khi bo ky tu dac biet.
    text = re.sub(r"(?i)\bc\+\+", "cpp", text)
    text = re.sub(r"(?i)\bc#", "csharp", text)
    text = unicodedata.normalize("NFD", text.lower()).replace("đ", "d")
    text = "".join(c for c in text if unicodedata.category(c) != "Mn")
    return re.sub(r"[^a-z0-9]+", " ", text).strip()


def slugify(text: str) -> str:
    return normalize(text).replace(" ", "-")[:80] or "sach"


def title_matches(expected: str, found: str | None) -> bool:
    """Chap nhan khi tieu de tim duoc gan giong (bo qua dau) hoac chi dai hon vi co phu de.
    Khong chap nhan tieu de ngan hon (vd. "The Art of Computer Programming" cho "... Volume 2")."""
    if not found:
        return False
    a, b = normalize(expected), normalize(found)
    if not a or not b:
        return False
    if a == b or b.startswith(a):
        return True
    return difflib.SequenceMatcher(None, a, b).ratio() >= 0.85


def to_jpeg(raw: bytes) -> bytes | None:
    try:
        img = Image.open(io.BytesIO(raw))
        img.load()
    except Exception:
        return None
    if img.width < MIN_WIDTH or img.height < img.width:  # bia sach phai la anh doc
        return None
    img = img.convert("RGB")
    if img.width > TARGET_WIDTH:
        img = img.resize((TARGET_WIDTH, round(img.height * TARGET_WIDTH / img.width)), Image.LANCZOS)
    out = io.BytesIO()
    img.save(out, "JPEG", quality=JPEG_QUALITY, optimize=True, progressive=True)
    return out.getvalue()


# ---- Nguon anh -------------------------------------------------------------------------------

def from_openlibrary_isbn(book: dict) -> bytes | None:
    isbn = (book.get("isbn") or "").replace("-", "")
    if not isbn:
        return None
    return http_get(f"https://covers.openlibrary.org/b/isbn/{isbn}-L.jpg?default=false")


def google_image(item: dict) -> bytes | None:
    links = item.get("volumeInfo", {}).get("imageLinks") or {}
    url = links.get("thumbnail") or links.get("smallThumbnail")
    if not url:
        return None
    url = url.replace("http://", "https://").replace("&edge=curl", "")
    # fife=w480 yeu cau ban lon hon; neu that bai thi lay thumbnail goc.
    return http_get(url + "&fife=w480") or http_get(url)


def titles(book: dict) -> list[str]:
    """Ten sach va ten goc (truong "tenGoc", dung cho sach dich) de tim kiem."""
    return [t for t in (book["ten"], book.get("tenGoc")) if t]


def from_google(book: dict) -> bytes | None:
    isbn = (book.get("isbn") or "").replace("-", "")
    author = book["tacGia"][0] if book.get("tacGia") else ""
    queries = []
    if isbn:
        queries.append((f"isbn:{isbn}", None))
    for title in titles(book):
        queries.append((f'intitle:"{title}"' + (f' inauthor:"{author}"' if author else ""), title))
        queries.append((f'intitle:"{title}"', title))

    for q, title in queries:
        if google_disabled:
            return None
        data = http_json("https://www.googleapis.com/books/v1/volumes?maxResults=5&q=" + urllib.parse.quote(q))
        for item in (data or {}).get("items", []):
            if title and not title_matches(title, item.get("volumeInfo", {}).get("title")):
                continue
            raw = google_image(item)
            if raw:
                return raw
    return None


def from_openlibrary_search(book: dict) -> bytes | None:
    author = book["tacGia"][0] if book.get("tacGia") else None
    for title in titles(book):
        attempts = [author] if author else []
        # Bo tac gia khi ten du dai (it nham) - ten tac gia tren Open Library doi khi viet khac.
        if len(normalize(title).split()) >= 3 or not author:
            attempts.append(None)
        for who in attempts:
            params = {"title": title, "limit": "5", "fields": "title,cover_i"}
            if who:
                params["author"] = who
            data = http_json("https://openlibrary.org/search.json?" + urllib.parse.urlencode(params))
            for doc in (data or {}).get("docs", []):
                if doc.get("cover_i") and title_matches(title, doc.get("title")):
                    raw = http_get(f"https://covers.openlibrary.org/b/id/{doc['cover_i']}-L.jpg?default=false")
                    if raw:
                        return raw
    return None


SOURCES = [
    ("openlibrary-isbn", from_openlibrary_isbn),
    ("google", from_google),
    ("openlibrary-search", from_openlibrary_search),
]


def fetch_cover(book: dict) -> tuple[bytes, str] | None:
    for name, source in SOURCES:
        raw = source(book)
        jpeg = to_jpeg(raw) if raw else None
        if jpeg:
            return jpeg, name
    return None


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--force", action="store_true", help="tai lai ca nhung sach da co anh")
    parser.add_argument("--only", help="chi xu ly sach co ten nay")
    args = parser.parse_args()

    books = json.loads(DATA_FILE.read_text(encoding="utf-8"))
    COVER_DIR.mkdir(parents=True, exist_ok=True)

    found, missing = 0, []
    for book in books:
        if args.only and book["ten"] != args.only:
            continue
        current = book.get("anhBia")
        if not args.force and not args.only:
            if current == "":  # co y de trong (anh tim duoc bi sai) -> giu bia mau
                continue
            if current and (COVER_DIR / current).exists():
                continue

        result = fetch_cover(book)
        if result is None:
            missing.append(book["ten"])
            print(f"  -  {book['ten']}")
            continue

        jpeg, source = result
        # Ten khac nhau co the ra cung slug (vd. "C" va "C++"), them hau to de khong ghi de anh cua sach khac.
        used = {b.get("anhBia") for b in books if b is not book}
        base, n = slugify(book["ten"]), 1
        file_name = f"{base}.jpg"
        while file_name in used:
            n += 1
            file_name = f"{base}-{n}.jpg"
        (COVER_DIR / file_name).write_bytes(jpeg)
        book["anhBia"] = file_name
        found += 1
        print(f"  +  {book['ten']}  [{source}, {len(jpeg) // 1024} KB]")

        # Ghi sau moi cuon de lo bi ngat giua chung van giu duoc ket qua.
        DATA_FILE.write_text(json.dumps(books, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")

    print(f"\nDa tai {found} anh bia; {len(missing)} sach khong tim duoc (giu bia mau tu dong).")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
