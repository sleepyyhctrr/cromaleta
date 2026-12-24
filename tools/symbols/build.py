"""Makes src/Studio.Art/Symbols.z, the large shelf of symbols, from the package @tabler/icons 3.58.0 (MIT).

    npm pack @tabler/icons@3.58.0 && tar xzf tabler-icons-3.58.0.tgz
    python build.py package

One line for each symbol: name|outline|solid. Marks of companies, crossed out ones, loose numbers and letters, and the ones
that Tabler.txt already has are left out. words.txt gets the words of their names, which SymbolWords.txt translates.
"""
import json, os, re, sys, zlib
here = os.path.dirname(os.path.abspath(__file__)); art = os.path.join(here, '..', '..', 'src', 'Studio.Art')
have = {line.split('|')[0] for line in open(os.path.join(art, 'Tabler.txt'), encoding='utf8')}
FIRST = ['Animals', 'Food', 'Nature', 'Vehicles', 'Buildings', 'Sport', 'Games', 'Mood', 'Weather', 'Health', 'Photography', 'Media', 'Computers', 'Devices',
         'E-commerce', 'Document', 'Communication', 'Map', 'Symbols', 'Badges', 'Zodiac']

def path(file):
    return ' '.join(p for p in re.findall(r'<path[^>]*? d="([^"]+)"', open(file, encoding='utf8').read()) if p != 'M0 0h24v24H0z')

rows = []
for name, about in json.load(open(os.path.join(sys.argv[1], 'icons.json'), encoding='utf8')).items():
    kind = about.get('category') or 'System'
    if kind in ('Brand', 'Numbers', 'Letters', 'Extensions', 'Version control') or name.startswith('brand-') or name in have: continue
    if re.search(r'(^|-)off(-|$)|(^|-)number-|letter-', name): continue
    solid = os.path.join(sys.argv[1], 'icons', 'filled', name + '.svg')
    line = path(os.path.join(sys.argv[1], 'icons', 'outline', name + '.svg'))
    # What makes a good sticker comes first, and among it, the simplest names.
    rows.append((FIRST.index(kind) if kind in FIRST else len(FIRST), name.count('-'), name, line, path(solid) if os.path.exists(solid) else ''))
rows.sort()
open(os.path.join(art, 'Symbols.z'), 'wb').write(zlib.compress('\n'.join('|'.join(r[2:]) for r in rows).encode(), 9))
words = {w for r in rows for w in r[2].split('-') if not re.fullmatch(r'\d+[a-z]?|[a-z]', w)}
open(os.path.join(here, 'words.txt'), 'w', newline='\n').write('\n'.join(sorted(words)) + '\n')
print(len(rows), 'symbols,', len(words), 'words')
