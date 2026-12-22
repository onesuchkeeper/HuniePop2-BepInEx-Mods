# Writing page.md

Each mod folder has one `page.md`. The generator turns it into:

- `<Mod>/README.md` for GitHub
- `ItchPages/<Mod>/description.html` for itch.io

Edit `page.md` only. The other two files are overwritten.

## Running

From `ItchPages` (Python 3.9+):

```
pip install "markdown-it-py[linkify]" mdit-py-plugins beautifulsoup4 emoji
python mdToItchHtml.py --dry-run
python mdToItchHtml.py
```

Fix any warnings (lines starting with `!`), commit and push, then paste `description.html` into the HTML view of the itch.io description editor.

## Custom syntax

### Target-specific content

```
<!-- itch-only -->
Only on itch.io.
<!-- /itch-only -->

<!-- readme-only -->
Only in the README.
<!-- /readme-only -->
```

These also work inline. Don't nest them.

### Contributions

This generates the whole section, including the heading.

```
<!-- contributions
ScallyCapFan: Main Artist
OneSuchKeeper
-->
```

Use one `Name` or `Name: Role` per line. Links come from `ItchPages/contributors.csv`:

```
name,link,label
OneSuchKeeper,https://linktr.ee/onesuchkeeper,Linktree
```

### Dependencies

Generates the whole section, including the heading. One name per line.

```
<!-- dependencies
HuniePop2
BepInEx
Hp2BaseMod
-->
```

### Mod grid

Cover images that link to each mod:

```
<!-- mod-grid -->
<!-- mod-grid: SingleDate, Randomizer -->
```

The first lists every other mod in this repo. The second lists only those named, in that order.

### mods.csv

Both of the above read `ItchPages/mods.csv`:

```
name,title,url,cover
SingleDate,Single Date,https://onesuchkeeper.itch.io/huniepop-2-single-date,
BepInEx,BepInEx,https://github.com/BepInEx/BepInEx/releases,
```

- `name`: the mod's folder name, or any short name for an external dependency.
- `url`: the itch.io page, or the external site.
- `cover`: optional, from the repo root. Defaults to `ItchPages/<name>/cover.png`.

For mods in this repo, the README links to that mod's README and itch.io links to its itch page.

## Links and images

Write paths relative to the mod folder. On itch.io they are converted:

| You link to | itch.io gets |
|---|---|
| an image | the raw file on GitHub |
| a file, e.g. `Plugin.cs#L10` | the file on GitHub |
| a folder | the folder on GitHub |
| `../SingleDate/page.md` | that mod's itch page |

Links point to `main` unless you pass `--ref <tag or commit>`. Use that when line numbers need to stay accurate.

## Markdown notes

- Standard GitHub Markdown works, including tables, task lists, footnotes and `<details>`.
- Alerts: `> [!NOTE]`, `TIP`, `IMPORTANT`, `WARNING`, `CAUTION`.
- `#12` becomes an issue link and `@name` a GitHub profile link. Put them in backticks to keep them as text.
- Emoji shortcodes such as `:smile:` are converted on itch.io.
- `$math$` and `mermaid` blocks become images from external services on itch.io.
- `~subscript~` and abbreviation definitions aren't supported.
- Ordinary HTML comments are removed from the itch.io output.
- Custom syntax shown inside code is left as written.