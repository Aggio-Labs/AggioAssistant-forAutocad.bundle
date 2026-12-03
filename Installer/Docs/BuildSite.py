# BuildSite.py - build the docs website of Aggio Assistant for AutoCAD
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   python Installer/Docs/BuildSite.py <folder of the website>
#
# Writes the website published by GitHub Pages from the public repository
# Aggio-Labs/AggioAssistant-forAutocad.docs (https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/),
# as Installer/Docs/BuildSite.py of DynALisp.bundle writes DynALisp.docs:
#   - the User Guide: the help installed with the plug-in (Contents/Help, English and French),
#     en/index.html and fr/index.html, with help.css; index.html opens the English one, or the
#     French one in a browser in French;
#   - the Developer docs: DevDocs/*.md made into pages of dev/ (Developer.md is dev/index.html),
#     and CLAUDE.md, the conventions, as dev/Conventions.html;
#   - README.md, which says the repository is generated, and .nojekyll.
# The docs are edited only in this repository: the website is made again by every run of
# .github/workflows/docs.yml, the pages it already has kept (a version of the plug-in installed
# may still open them). Needs Python 3 and the markdown package (pip install markdown).

import html
import os
import re
import shutil
import sys

import markdown

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
HELP = os.path.join(REPO, 'Contents', 'Help')
DEV = os.path.join(REPO, 'DevDocs')
SOURCE = 'https://github.com/Aggio-Labs/AggioAssistant-forAutocad.bundle'

README = """# Aggio Assistant for AutoCAD - Docs

The documentation of [Aggio Assistant for AutoCAD](https://github.com/Aggio-Labs/AggioAssistant-forAutocad),
published at https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/: the **User Guide** (English and
French, the help installed with the plug-in) and the **Developer docs** (`dev/`: how the code works).

This repository is **generated**: every push to the source,
[AggioAssistant-forAutocad.bundle](%s), that changes the docs builds it again
(`Installer/Docs/BuildSite.py`, `.github/workflows/docs.yml`). Do not edit it here: a change made here
is overwritten by the next publication. A page the docs no longer have is kept.
""" % SOURCE

INDEX = """<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Aggio Assistant for AutoCAD</title>
<script>location.replace(/^fr\\b/i.test(navigator.language || '') ? 'fr/index.html' : 'en/index.html');</script>
<meta http-equiv="refresh" content="1; url=en/index.html">
</head>
<body>
<p><a href="en/index.html">Aggio Assistant for AutoCAD - User Guide</a> &middot;
<a href="fr/index.html" hreflang="fr" lang="fr">Guide de l'utilisateur</a></p>
</body>
</html>
"""

PAGE = """<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>%(title)s - Aggio Assistant for AutoCAD</title>
<link rel="stylesheet" href="../help.css">
</head>
<body>
<header>
  <p>Aggio Assistant for AutoCAD - Developer docs</p>
  <nav aria-label="Pages">%(nav)s</nav>
</header>
<main>
%(body)s
</main>
</body>
</html>
"""


def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        f.write(text)


def dev_pages():
    """(source .md, page name, title) of each page of the Developer docs."""
    pages = []
    for name in sorted(os.listdir(DEV)):
        if name.endswith('.md'):
            page = 'index.html' if name == 'Developer.md' else name[:-3] + '.html'
            pages.append((os.path.join(DEV, name), page))
    pages.append((os.path.join(REPO, 'CLAUDE.md'), 'Conventions.html'))
    pages.sort(key=lambda p: p[1] != 'index.html')
    return pages


def links(text, src, pages):
    """The links of a page of the Developer docs (src), made to point to the website, or to the
    source repository for a file that is not a page."""
    folder = os.path.relpath(os.path.dirname(src), REPO)
    known = {os.path.basename(src): page for src, page in pages}

    def fix(m):
        target = m.group(2)
        base = os.path.basename(target.split('#')[0])
        if base in known and not target.startswith('http'):
            return '%s(%s)' % (m.group(1), known[base] + ('#' + target.split('#', 1)[1] if '#' in target else ''))
        if not re.match(r'[a-z]+:', target) and not target.startswith('#'):
            return '%s(%s/blob/main/%s)' % (m.group(1), SOURCE, os.path.normpath(os.path.join(folder, target)).replace(os.sep, '/'))
        return m.group(0)
    return re.sub(r'(\[[^\]]*\])\(([^)\s]+)\)', fix, text)


def build(site):
    for lang in ('en', 'fr'):
        os.makedirs(os.path.join(site, lang), exist_ok=True)
        shutil.copyfile(os.path.join(HELP, lang, 'index.html'), os.path.join(site, lang, 'index.html'))
    shutil.copyfile(os.path.join(HELP, 'help.css'), os.path.join(site, 'help.css'))
    write(os.path.join(site, 'index.html'), INDEX)
    pages = dev_pages()
    titles = {}
    for src, page in pages:
        with open(src, encoding='utf-8') as f:
            text = f.read()
        m = re.search(r'^#\s+(.+)$', text, re.M)
        titles[page] = m.group(1).strip() if m else page[:-5]
    for src, page in pages:
        with open(src, encoding='utf-8') as f:
            text = links(f.read(), src, pages)
        body = markdown.markdown(text, extensions=['tables', 'fenced_code', 'toc'])
        nav = ' '.join('<span>%s</span>' % html.escape(titles[p]) if p == page else
                       '<a href="%s">%s</a>' % (p, html.escape(titles[p])) for _, p in pages)
        nav += ' <a href="../en/index.html">User Guide</a>'
        write(os.path.join(site, 'dev', page), PAGE % {'title': html.escape(titles[page]), 'nav': nav, 'body': body})
    write(os.path.join(site, 'README.md'), README)
    write(os.path.join(site, '.nojekyll'), '')
    print('Wrote the website in %s: the User Guide (en, fr) and %d pages of the Developer docs.' % (site, len(pages)))


if __name__ == '__main__':
    if len(sys.argv) != 2:
        sys.exit('Usage: python Installer/Docs/BuildSite.py <folder of the website>')
    build(os.path.abspath(sys.argv[1]))
