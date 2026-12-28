"""Makes the Quran files in shared/data from the ones of the Tanzil Project (tanzil.net).

Download these two into a folder:
  uthmani.txt      https://tanzil.net/download: Uthmani, with pause marks, sajdah signs and rub-el-hizb signs,
                   as "Text (with aya numbers)"
  quran-data.xml   https://tanzil.net/res/text/metadata/quran-data.xml

and run: python tools/build_quran.py "path/to/the/folder"

The text may be shared, but not changed, and its notice has to stay in it. So it is only packed here, as it is.
"""
import gzip
import json
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

DATA = Path(__file__).resolve().parent.parent / 'shared' / 'data'


def main(folder):
    text = (folder / 'uthmani.txt').read_bytes()
    lines = text.decode('utf-8').splitlines()
    verses = [line.split('|') for line in lines if line.count('|') == 2]
    root = ET.parse(folder / 'quran-data.xml').getroot()
    surahs = root.find('suras').findall('sura')

    # Every surah has to be there with all of its verses, in order.
    expected = [(int(s.get('index')), ayah + 1) for s in surahs for ayah in range(int(s.get('ayas')))]
    assert [(int(v[0]), int(v[1])) for v in verses] == expected and len(verses) == 6236
    assert 'Tanzil Project' in text.decode('utf-8'), 'the notice is missing'
    ours = json.loads((DATA / 'surahs.json').read_text('utf-8'))
    assert [s['ayahs'] for s in ours] == [int(s.get('ayas')) for s in surahs]

    def starts(group, item):
        return [[int(e.get('sura')), int(e.get('aya'))] for e in root.find(group).findall(item)]

    parts = {'juzs': starts('juzs', 'juz'), 'pages': starts('pages', 'page')}
    assert len(parts['juzs']) == 30 and len(parts['pages']) == 604

    (DATA / 'quran.txt.gz').write_bytes(gzip.compress(text, 9, mtime=0))
    (DATA / 'quran-parts.json').write_text(json.dumps(parts, separators=(',', ':')) + '\n', 'utf-8')
    print(f'{len(verses)} verses, {(DATA / "quran.txt.gz").stat().st_size // 1024} KB')


if __name__ == '__main__':
    main(Path(sys.argv[1]))
