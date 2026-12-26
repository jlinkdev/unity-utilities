#!/usr/bin/env python3
"""Check the visual catalog in a Git checkout. Python 3.9+, no Unity or network."""
from collections import defaultdict
from hashlib import sha256
from html.parser import HTMLParser
import json
import os
from pathlib import Path
import re
import subprocess
import sys
from urllib.parse import unquote, urlsplit

ROOT = Path(__file__).resolve().parents[1]
MEDIA = {".png", ".jpg", ".jpeg", ".webp", ".gif", ".mp4"}
KIB = 1024


class Links(HTMLParser):
    """The root uses HTML cells. Package pages use inline Markdown links."""

    def __init__(self, path):
        super().__init__()
        self.images = []
        self.links = []
        self.anchor = None
        self.destinations = {}
        text = path.read_text(encoding="utf-8-sig")
        text = re.sub(r"^```.*?^```[^\n]*", "", text, flags=re.M | re.S)
        self.feed(text)
        for marker, label, url in re.findall(r"(!?)\[([^\]\n]*)\]\((<[^>]+>|[^\s)]+)\)", text):
            self.add(marker == "!", label, url.strip("<>"))

    def add(self, image, alt, url):
        if image:
            self.images.append((url, alt))
        else:
            self.links.append(url)

    def handle_starttag(self, tag, attrs):
        attrs = dict(attrs)
        if tag == "a":
            self.anchor = attrs.get("href")
        if tag == "img":
            self.destinations[attrs.get("src")] = self.anchor
        if tag in ("a", "img"):
            self.add(tag == "img", attrs.get("alt") or "",
                     attrs.get("src" if tag == "img" else "href") or "")

    def handle_endtag(self, tag):
        if tag == "a":
            self.anchor = None


def media_header(path):
    """Catch common truncation and extension errors before browser review."""
    with path.open("rb") as stream:
        head = stream.read(24)
        if len(head) < 24:
            return False
        stream.seek(-12, os.SEEK_END)
        tail = stream.read()
    suffix = path.suffix.lower()
    if suffix == ".png":
        return head.startswith(b"\x89PNG\r\n\x1a\n") and tail[4:8] == b"IEND"
    if suffix in (".jpg", ".jpeg"):
        return head.startswith(b"\xff\xd8\xff") and tail.endswith(b"\xff\xd9")
    if suffix == ".webp":
        return (head[:4] == b"RIFF" and head[8:12] == b"WEBP"
                and int.from_bytes(head[4:8], "little") + 8 == path.stat().st_size)
    if suffix == ".gif":
        return head[:6] in (b"GIF87a", b"GIF89a") and tail.endswith(b";")
    return suffix == ".mp4" and head[4:8] == b"ftyp"


def validate(tracked):
    errors = []
    packages = sorted(p for p in ROOT.glob("Packages/com.jlinkdev.*") if p.is_dir())
    inventory = ROOT / "docs/visual-catalog.md"
    sources = inventory.read_text(encoding="utf-8") if inventory.is_file() else ""
    catalog = ROOT / "README.md"
    pages = [catalog, inventory] + [p / "README.md" for p in packages]
    navigation = []
    destinations = {}
    used = defaultdict(list)
    media = set()

    def check(path):
        name = path.relative_to(ROOT).as_posix()
        if not path.is_file():
            errors.append(f"Missing file: {name}")
        elif name not in tracked:
            errors.append(f"Untracked or wrong case: {name}")

    def target(page, url):
        parts = urlsplit(url)
        if parts.scheme or parts.netloc or not parts.path:
            return None
        # On Windows, resolve() can repair a misspelled link's case. Keep the
        # original spelling for Git and resolve separately for containment.
        path = Path(os.path.abspath(page.parent / unquote(parts.path)))
        boundary = ROOT if page == inventory else page.parent
        if not path.is_relative_to(boundary) or not path.resolve().is_relative_to(boundary):
            errors.append(f"{page.relative_to(ROOT)}: link leaves its directory: {url}")
            return None
        check(path)
        return path

    if not packages:
        errors.append("No package manifests found")
    for page in pages:
        check(page)
        if not page.is_file():
            continue
        links = Links(page)
        for link in links.links:
            path = target(page, link)
            if path and path.suffix.lower() in MEDIA:
                media.add(path)
        for url, alt in links.images:
            path = target(page, url)
            if not path or not alt.strip() or path.suffix.lower() not in MEDIA - {".mp4"}:
                errors.append(f"{page.relative_to(ROOT)}: need a local image and alt text: {url}")
            elif path.is_file():
                used[page].append(path)
                media.add(path)
                if page == catalog:
                    destinations[path] = links.destinations.get(url)
        if page == catalog:
            navigation = links.links

    check_root = set()
    for package in packages:
        manifest = package / "package.json"
        check(manifest)
        if not manifest.is_file():
            continue
        name = package.name
        data = json.loads(manifest.read_text(encoding="utf-8-sig"))
        page = package / "README.md"
        path = page.relative_to(ROOT).as_posix()
        if navigation.count(path) < 2:
            errors.append(f"Link both the title and preview to {path}")
        for anchor in ("#requirements", "#installation"):
            if path + anchor not in navigation:
                errors.append(f"Missing catalog link: {path}{anchor}")
        media.update(f for f in (package / "Documentation~").rglob("*")
                     if f.is_file() and f.suffix.lower() in MEDIA)
        if not used[page]:
            errors.append(f"{name}: no package preview")
            continue
        preview = used[page][0]
        check_root.add(preview)
        if not preview.is_relative_to(package / "Documentation~") or used[catalog].count(preview) != 1:
            errors.append(f"{name}: use one shared Documentation~ preview on both pages")
        if destinations.get(preview) != path:
            errors.append(f"{name}: preview should link to {path}")
        if preview.suffix.lower() not in (".jpg", ".jpeg", ".png"):
            errors.append(f"{name}: use a static JPEG or PNG before motion examples")
        if len(set(used[page])) < 2:
            errors.append(f"{name}: missing second sample or feature image")
        entries = [block for block in sources.split("\n\n") if f"(../{path})" in block]
        if len(entries) != 1 or any(p.name not in entries[0] for p in used[page]):
            errors.append(f"{name}: missing or outdated source inventory entry")
        elif not any(f'**{s["displayName"]}**' in entries[0] for s in data.get("samples", [])):
            errors.append(f"{name}: inventory needs a registered sample name")

    if len(used[catalog]) != len(packages) or set(used[catalog]) != check_root:
        errors.append("Catalog previews do not match the package list")
    sizes = {}
    by_hash = defaultdict(list)
    for path in sorted(media):
        check(path)
        if not path.is_file():
            continue
        size = sizes[path] = path.stat().st_size
        if size == 0 or size > 5 * 1024 * KIB:
            errors.append(f"Empty or oversized media: {path.relative_to(ROOT)}")
            continue
        if not media_header(path):
            errors.append(f"Check media format or truncation: {path.relative_to(ROOT)}")
        if size >= 256 * KIB:
            by_hash[sha256(path.read_bytes()).digest()].append(str(path.relative_to(ROOT)))
    for paths in by_hash.values():
        if len(paths) > 1:
            errors.append("Duplicate large media: " + ", ".join(paths))
    total = sum(sizes.get(p, 0) for p in used[catalog])
    if total > 3 * 1024 * KIB:
        errors.append("Catalog previews exceed 3 MiB")
    print(f"{len(packages)} packages, {len(used[catalog])} previews ({total / KIB:.0f} KiB), "
          f"{len(media)} documentation media files.")
    for error in sorted(set(errors)):
        print(error, file=sys.stderr)
    return int(bool(errors))


if __name__ == "__main__":
    paths = subprocess.check_output(["git", "ls-files", "-z"], cwd=ROOT)
    sys.exit(validate(set(paths.decode("utf-8").split("\0"))))
