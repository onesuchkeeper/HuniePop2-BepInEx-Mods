#!/usr/bin/env python3
"""Render each <root>/<Mod>/page.md into <Mod>/README.md (GitHub) and
<script_dir>/<Mod>/description.html (itch.io).

Directives (ignored inside code):
  <!-- itch-only --> ... <!-- /itch-only -->
  <!-- readme-only --> ... <!-- /readme-only -->
  <!-- mod-grid -->                 covers for every other mod in mods.csv
  <!-- mod-grid: A, B -->           covers for just these, in this order

  <!-- contributions               section built from contributors.csv;
  ScallyCapFan: Main Artist         one "Name" or "Name: Role" per line
  -->

  <!-- dependencies                 section built from mods.csv;
  Hp2BaseMod                        one name per line
  -->

Generated mod links go to the README on GitHub and to itch.io on itch.

Links are ordinary relative paths. On itch.io: images -> raw URL, files ->
blob, folders -> tree, another mod's page.md/README.md -> its itch page.

Requires Python 3.9+ and:
  pip install "markdown-it-py[linkify]" mdit-py-plugins beautifulsoup4 emoji
"""
from __future__ import annotations

import argparse
import base64
import csv
import hashlib
import os
import re
import subprocess
import sys
from pathlib import Path
from urllib.parse import quote, unquote, urlsplit

import emoji
from bs4 import BeautifulSoup, NavigableString
from markdown_it import MarkdownIt
from mdit_py_plugins.attrs import attrs_plugin
from mdit_py_plugins.deflist import deflist_plugin
from mdit_py_plugins.dollarmath import dollarmath_plugin
from mdit_py_plugins.footnote import footnote_plugin
from mdit_py_plugins.tasklists import tasklists_plugin

REPO_URL = "https://github.com/onesuchkeeper/HuniePop2-BepInEx-Mods"
__version__ = "2.2.0"
# the hash changes on any script edit, even if the version isn't bumped
SCRIPT_HASH = hashlib.sha256(
    Path(__file__).read_bytes().replace(b"\r\n", b"\n")).hexdigest()[:8]
BANNER = ("<!--\n  GENERATED FILE -- DO NOT EDIT. Source: {}\n"
          f"  Generator: {__version__} ({SCRIPT_HASH})\n-->\n")


def math_img(tex: str, options=None) -> str:
    alt = tex.strip().replace("&", "&amp;").replace('"', "&quot;").replace("<", "&lt;")
    return f'<img alt="{alt}" src="https://latex.codecogs.com/png.image?{quote(tex.strip())}">'


def build_parser() -> MarkdownIt:
    md = MarkdownIt("gfm-like", {"html": True, "linkify": True})
    # fuzzy links would turn "page.md" into a web link (.md is a domain)
    md.linkify.set({"fuzzy_link": False})
    md.use(attrs_plugin).use(deflist_plugin).use(footnote_plugin).use(tasklists_plugin)
    md.use(dollarmath_plugin, allow_space=False, allow_digits=False, renderer=math_img)
    return md


# ---- source preprocessing -------------------------------------------------

def mask_code(text: str) -> tuple[str, list[str]]:
    """Swap code blocks and code spans for placeholders."""
    saved: list[str] = []

    def stash(value: str) -> str:
        saved.append(value)
        return f"\x00{len(saved) - 1}\x00"

    lines = text.split("\n")
    spans = [t.map for t in MarkdownIt("commonmark").parse(text)
             if t.type in ("fence", "code_block") and t.map]
    for start, end in sorted(spans, reverse=True):
        lines[start:end] = [stash("\n".join(lines[start:end]))]
    masked = re.sub(r"(?<!`)(`+)(?!`)(?:(?!\n\s*\n).)+?(?<!`)\1(?!`)",
                    lambda m: stash(m.group(0)), "\n".join(lines), flags=re.S)
    return masked, saved


def unmask(text: str, saved: list[str]) -> str:
    return re.sub(r"\x00(\d+)\x00", lambda m: saved[int(m[1])], text)


def load_mods(path: Path, repo: Path, pages: Path, source_name: str) -> dict:
    """name,title,url[,cover] rows. A name matching a folder with a source
    file is one of our mods; anything else is an external dependency."""
    if not path.is_file():
        return {}
    mods = {}
    with path.open(encoding="utf-8-sig", newline="") as f:
        for row in csv.DictReader(f, skipinitialspace=True):
            row = {k: (v or "").strip() for k, v in row.items() if k}
            name = row.get("name")
            if not name:
                continue
            cover = row.get("cover")
            mods[name] = {
                "title": row.get("title") or name,
                "url": row.get("url", ""),
                "cover": repo / cover if cover else pages / name / "cover.png",
                "local": (repo / name / source_name).is_file(),
            }
    return mods


def mod_link(name: str, target: str, page_dir: Path, repo: Path,
             mods: dict, warnings: list[str]) -> str:
    mod = mods[name]
    if target == "readme" and mod["local"]:
        return Path(os.path.relpath(repo / name / "README.md", page_dir)).as_posix()
    if not mod["url"]:
        warnings.append(f"'{name}' has no url in mods.csv")
    return mod["url"]


def find_mod(name: str, mods: dict) -> str | None:
    return next((m for m in mods if m.lower() == name.lower()), None)


def mod_grid(names: str | None, target: str, page_dir: Path, repo: Path,
             mods: dict, warnings: list[str]) -> str:
    wanted = ([n.strip() for n in names.split(",")] if names else
              [m for m, v in mods.items() if v["local"] and m != page_dir.name])
    cells = []
    for wanted_name in wanted:
        name = find_mod(wanted_name, mods)
        if name is None:
            warnings.append(f"mod-grid: '{wanted_name}' is not in mods.csv")
            continue
        mod = mods[name]
        link = mod_link(name, target, page_dir, repo, mods, warnings)
        cover = Path(os.path.relpath(mod["cover"], page_dir)).as_posix()
        cells.append(f"[![{mod['title']}](<{cover}>)](<{link}>)")
    return "\n".join(cells)


def dependencies(body: str, target: str, page_dir: Path, repo: Path,
                 mods: dict, warnings: list[str]) -> str:
    items = []
    for line in filter(None, (l.strip() for l in body.splitlines())):
        name = find_mod(line, mods)
        if name is None:
            warnings.append(f"dependency '{line}' is not in mods.csv")
            items.append(f"* **{line}**")
            continue
        link = mod_link(name, target, page_dir, repo, mods, warnings)
        items.append(f"* [**{mods[name]['title']}**](<{link}>)")
    return "## Dependencies\n\n" + "\n".join(items)


def load_contributors(path: Path) -> dict:
    """name,link[,label] rows, keyed by lowercased name."""
    if not path.is_file():
        return {}
    with path.open(encoding="utf-8-sig", newline="") as f:
        return {row["name"].strip().lower(): row
                for row in csv.DictReader(f, skipinitialspace=True)
                if row.get("name")}


def contributions(body: str, contributors: dict, warnings: list[str]) -> str:
    items = []
    for line in body.splitlines():
        name, _, role = (part.strip() for part in line.partition(":"))
        if not name:
            continue
        row = contributors.get(name.lower())
        link = (row.get("link") or "").strip() if row else ""
        if link:
            name = row["name"].strip()
            host = urlsplit(link).netloc.removeprefix("www.")
            label = (row.get("label") or "").strip() or host
            entry = f"{name} ([{label}](<{link}>))"
        else:
            warnings.append(f"contributor '{name}' has no link in contributors.csv")
            entry = name
        items.append(f"* **{role}**: {entry}" if role else f"* {entry}")
    return "## Contributions\n\n" + "\n".join(items)


def preprocess(source: str, target: str, page_dir: Path, repo: Path,
               mods: dict, contributors: dict, warnings: list[str]) -> str:
    text, saved = mask_code(source)
    text = re.sub(r"<!--\s*(itch|readme)-only\s*-->(.*?)<!--\s*/\1-only\s*-->",
                  lambda m: m[2] if m[1].lower() == target else "", text,
                  flags=re.S | re.I)
    if re.search(r"<!--\s*/?(?:itch|readme)-only\s*-->", text, re.I):
        warnings.append("unmatched itch-only/readme-only marker")
    text = re.sub(r"<!--\s*mod-grid\s*(?::\s*(.*?))?\s*-->",
                  lambda m: mod_grid(m[1], target, page_dir, repo, mods, warnings),
                  text, flags=re.S)
    text = re.sub(r"<!--\s*dependencies\b:?(.*?)-->",
                  lambda m: dependencies(m[1], target, page_dir, repo, mods, warnings),
                  text, flags=re.S)
    text = re.sub(r"<!--\s*contributions\b:?(.*?)-->",
                  lambda m: contributions(m[1], contributors, warnings),
                  text, flags=re.S)
    if target == "itch":
        text = re.sub(r"<!--.*?-->", "", text, flags=re.S)  # keep notes private
    # CommonMark needs blank lines for markdown inside <details>
    text = re.sub(r"(</summary>)[ \t]*\n(?!\n)", r"\1\n\n", text)
    text = re.sub(r"(?<!\n)\n([ \t]*</details>)", r"\n\n\1", text)
    text = re.sub(r"\n{3,}", "\n\n", text)
    return unmask(text, saved).strip() + "\n"


# ---- links ----------------------------------------------------------------

def is_local(value: str) -> bool:
    parts = urlsplit(value)
    return bool(parts.path) and not parts.scheme and not parts.netloc


def resolve(value: str, page_dir: Path, repo: Path, is_image: bool,
            ref: str, mods: dict, warnings: list[str]) -> str:
    parts = urlsplit(value)
    path = unquote(parts.path)
    base = repo if path.startswith("/") else page_dir
    target = (base / path.lstrip("/")).resolve()
    fragment = f"#{parts.fragment}" if parts.fragment else ""

    if (not is_image and target.name.lower() in ("page.md", "readme.md")
            and mods.get(target.parent.name, {}).get("url")):
        return mods[target.parent.name]["url"] + fragment
    if not target.is_relative_to(repo) or not target.exists():
        warnings.append(f"missing or outside repo: {value}")
        return value
    rel = quote(target.relative_to(repo).as_posix())
    if is_image:
        raw = REPO_URL.replace("github.com", "raw.githubusercontent.com")
        return f"{raw}/{ref}/{rel}"
    kind = "tree" if target.is_dir() else "blob"
    return f"{REPO_URL}/{kind}/{ref}/{rel}{fragment}"


# ---- HTML post-processing -------------------------------------------------

def slugify(text: str) -> str:
    """Match GitHub's heading anchors."""
    return re.sub(r"[^\w\- ]", "", text.strip().lower()).replace(" ", "-")


def autolink_and_emoji(soup: BeautifulSoup) -> None:
    pattern = re.compile(
        r"(?<![\w/.@-])(www\.[^\s<]*[\w/]|#\d+\b|@[A-Za-z0-9](?:[A-Za-z0-9-]*[A-Za-z0-9])?(?![\w.]))")
    for node in list(soup.find_all(string=True)):
        if type(node) is not NavigableString or node.find_parent(["code", "pre"]):
            continue
        text = emoji.emojize(str(node), language="alias")
        pieces = [text] if node.find_parent("a") else pattern.split(text)
        for i in range(1, len(pieces), 2):
            word = pieces[i]
            link = soup.new_tag("a")
            link.string = word
            if word.startswith("#"):
                link["href"] = f"{REPO_URL}/issues/{word[1:]}"
            elif word.startswith("@"):
                link["href"] = f"https://github.com/{word[1:]}"
            else:
                link["href"] = f"https://{word}"
            pieces[i] = link
        node.replace_with(*[p for p in pieces if p != ""])


def alerts(soup: BeautifulSoup) -> None:
    icons = {"NOTE": "ℹ️", "TIP": "💡", "IMPORTANT": "❗", "WARNING": "⚠️", "CAUTION": "🛑"}
    for quote_tag in soup.find_all("blockquote"):
        first = quote_tag.find("p")
        if not first or not first.contents or not isinstance(first.contents[0], str):
            continue
        match = re.match(r"\[!(\w+)\]\s*", first.contents[0])
        if not match or match[1].upper() not in icons:
            continue
        kind = match[1].upper()
        first.contents[0].replace_with(first.contents[0][match.end():])
        label, title = soup.new_tag("p"), soup.new_tag("strong")
        title.string = f"{icons[kind]} {kind.title()}"
        label.append(title)
        first.insert_before(label)
        if not first.get_text(strip=True) and not first.find("img"):
            first.decompose()


def render_html(text: str, page_dir: Path, repo: Path, ref: str,
                mods: dict, warnings: list[str]) -> str:
    soup = BeautifulSoup(build_parser().render(text), "html.parser")

    for code in soup.select("pre > code.language-mermaid"):
        data = base64.urlsafe_b64encode(code.get_text().encode()).decode()
        img = soup.new_tag("img", src=f"https://mermaid.ink/img/{data}", alt="Diagram")
        code.parent.replace_with(img)

    alerts(soup)

    seen: dict[str, int] = {}
    for heading in soup.find_all(re.compile(r"^h[1-6]$")):
        slug = slugify(heading.get_text())
        count = seen.get(slug, 0)
        seen[slug] = count + 1
        heading["id"] = f"{slug}-{count}" if count else slug

    for tag_name, attr in (("img", "src"), ("a", "href")):
        for tag in soup.find_all(tag_name):
            value = tag.get(attr, "")
            if not value:
                warnings.append(f"empty {tag_name} {attr}: {tag.get_text() or tag.get('alt')}")
            elif is_local(value):
                tag[attr] = resolve(value, page_dir, repo, tag_name == "img",
                                    ref, mods, warnings)

    autolink_and_emoji(soup)

    for p in soup.find_all("p"):
        kids = [c for c in p.contents if not (isinstance(c, str) and not c.strip())]
        if len(kids) == 1 and kids[0].name == "img":
            img = kids[0].extract()
            figure = soup.new_tag("figure")
            figure.append(img)
            caption = img.get("title") or img.get("alt")
            if caption and not img["src"].startswith("https://latex."):
                figcaption = soup.new_tag("figcaption")
                figcaption.string = caption
                figure.append(figcaption)
            p.replace_with(figure)

    return f'<div class="custom-markdown">\n{str(soup).strip()}\n</div>\n'


# ---- main -----------------------------------------------------------------

def write_if_changed(path: Path, content: str, dry_run: bool) -> None:
    if path.is_file() and path.read_text(encoding="utf-8") == content:
        return
    print(f"  {'would write' if dry_run else 'wrote'} {path}")
    if not dry_run:
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(content, encoding="utf-8")


def main() -> int:
    here = Path(__file__).resolve().parent
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--root", type=Path, default=here.parent)
    ap.add_argument("--out-dir", type=Path, default=here)
    ap.add_argument("--repo-root", type=Path)
    ap.add_argument("--mods", type=Path, default=here / "mods.csv")
    ap.add_argument("--contributors", type=Path, default=here / "contributors.csv")
    ap.add_argument("--source-name", default="page.md")
    ap.add_argument("--ref", default="main", help="branch, tag or commit for links")
    ap.add_argument("--dry-run", action="store_true")
    args = ap.parse_args()
    if args.source_name.lower() == "readme.md":
        ap.error("the source can't be README.md, it would be overwritten")

    repo = args.repo_root
    if repo is None:
        try:
            repo = Path(subprocess.run(
                ["git", "-C", str(args.root), "rev-parse", "--show-toplevel"],
                capture_output=True, text=True, check=True).stdout.strip())
        except (OSError, subprocess.CalledProcessError):
            ap.error("can't find the git repo; pass --repo-root")
    repo = repo.resolve()

    mods = load_mods(args.mods, repo, args.out_dir.resolve(), args.source_name)

    contributors = load_contributors(args.contributors)

    sources = sorted(args.root.resolve().glob(f"*/{args.source_name}"))
    if not sources:
        print(f"No {args.source_name} files found under {args.root}")

    for source_path in sources:
        page_dir = source_path.parent
        source = source_path.read_text(encoding="utf-8-sig")
        banner = BANNER.format(Path(os.path.relpath(source_path, repo)).as_posix())
        warnings: list[str] = []

        readme = preprocess(source, "readme", page_dir, repo, mods,
                            contributors, warnings)
        # in the README, point page.md links at the generated README.md
        masked, saved = mask_code(readme)
        masked = re.sub(rf"(\]\([^)\s]*?){re.escape(args.source_name)}(?=[)#])",
                        r"\1README.md", masked)
        readme = unmask(masked, saved)

        itch_md = preprocess(source, "itch", page_dir, repo, mods,
                            contributors, warnings)
        html = render_html(itch_md, page_dir, repo, args.ref, mods, warnings)

        write_if_changed(page_dir / "README.md", f"{banner}\n{readme}", args.dry_run)
        write_if_changed(args.out_dir / page_dir.name / "description.html",
                         banner + html, args.dry_run)
        for warning in dict.fromkeys(warnings):
            print(f"  ! [{page_dir.name}] {warning}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())