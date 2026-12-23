"""Проверка навигации и вложений в клоне. Запуск из корня: python tests/check_docs.py."""
from pathlib import Path
import posixpath
import re
import sys
import xml.etree.ElementTree as ET
from urllib.parse import unquote, urlsplit
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
SKIP = {".git", "bin", "obj", "publish", ".vs", "__pycache__"}
files = {p.relative_to(ROOT).as_posix() for p in ROOT.rglob("*")
         if p.is_file() and not SKIP.intersection(p.relative_to(ROOT).parts)}
errors = []


def check(ok, message):
    if not ok:
        errors.append(message)


def read(path):
    return (ROOT / path).read_text(encoding="utf-8-sig")


def target(source, name):
    return posixpath.normpath(posixpath.join(posixpath.dirname(source), unquote(name)))


def headings(path):
    titles = re.findall(r"^#{1,6} (.+)$", read(path), re.M)
    return {re.sub(r"[^\w -]", "", t.lower()).replace(" ", "-") for t in titles}


for directory in ("", "docs/", "modules/", "projects/", "source-material/", "teams/", "tests/"):
    path = directory + "README.md"
    check(path in files and read(path).strip(), f"Отсутствует или пуст {path}")

for name in ("CONTRIBUTING.md", ".gitignore", "docs/report.docx"):
    check(name in files and (ROOT / name).stat().st_size, f"Нет содержимого {name}")

links = 0
for path in sorted(files):
    if not path.endswith(".md"):
        continue
    for raw in re.findall(r"\]\(([^)]+)\)", read(path)):
        url = urlsplit(raw)
        if url.scheme in ("https", "http"):
            continue
        dest = target(path, url.path) if url.path else path
        check(not url.scheme and dest in files, f"{path} -> {raw}")
        if dest in files and url.fragment and dest.endswith(".md"):
            check(unquote(url.fragment) in headings(dest), f"{path} -> {raw}")
        links += 1

report = "docs/README.md"
if report in files:
    index = read(report)
    for folder, ext in (("md", ".md"), ("doc", ".docx"), ("draw", ".puml")):
        for path in sorted(files):
            if path.startswith("docs/" + folder + "/") and path.endswith(ext):
                check("(" + path[5:] + ")" in unquote(index), f"Нет ссылки в общем отчёте на {path}")
                if ext == ".puml":
                    text = read(path)
                    check(text.count("@startuml") == text.count("@enduml") == 1, path)
    for md, word in (("docs/README.md", "docs/report.docx"),
                     ("docs/md/shakhvorostov-report.md", "docs/doc/shakhvorostov-report.docx")):
        check(md in files and word in files, f"Неполная пара {md} и {word}")
        if md not in files or word not in files:
            continue
        with ZipFile(ROOT / word) as z:
            check(z.testzip() is None, word)
            tree = ET.fromstring(z.read("word/document.xml"))
            bookmarks = {a.get("{http://schemas.openxmlformats.org/wordprocessingml/2006/main}name")
                         for a in tree.iter() if a.tag.endswith("}bookmarkStart")}
            for element in tree.iter():
                anchor = element.get("{http://schemas.openxmlformats.org/wordprocessingml/2006/main}anchor")
                if anchor:
                    check(anchor in bookmarks, f"{word} -> {anchor}")
            for item in ET.fromstring(z.read("word/_rels/document.xml.rels")):
                link = item.get("Target")
                if item.get("TargetMode") == "External" and not urlsplit(link).scheme:
                    check(target(word, link) in files, f"{word} -> {link}")
            sources = re.findall(r"!\[[^\]]*\]\(([^)]+)\)", read(md))
            images = [z.read(n) for n in z.namelist() if n.startswith("word/media/")]
            for img in sources:
                path = ROOT / target(md, img)
                check(path.is_file() and path.read_bytes() in images, f"{word} -> {img}")
            check(len(images) == len(sources), f"Количество рисунков в {word}")
            if md == report:
                check(len(sources) >= 5, "Неполный комплект UML")
for item in sorted(files):
    check(not posixpath.basename(item).startswith("~$"), f"Временный файл {item}")

if errors:
    print(*errors, sep="\n", file=sys.stderr)
    sys.exit(1)
print(f"OK: 7 README, {links} relative Markdown links, DOCX links and images")
