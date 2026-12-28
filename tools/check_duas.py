"""Checks shared/data/duas.json against the texts of the hadith books and the Quran, letter by letter and vowel by vowel.

    python tools/check_duas.py [duas.json] [folder with the downloaded texts]

The texts are not in the repository. They go into the folder "hadithdata" next to it:
  ara-bukhari.json, ara-muslim.json, ara-abudawud.json    github.com/fawazahmed0/hadith-api
  quran/quran-simple.json                                 api.alquran.cloud, edition quran-simple (Tanzil)
  quran/imlaei.json                                       api.quran.com, text_imlaei
A Muslim entry is looked up by "arabicnumber" (2723.02 = 2723b), the numbering sunnah.com shows,
and not by "hadithnumber", which is a running number of the dataset.
"""
import json, os, re, sys, unicodedata

HERE = os.path.dirname(os.path.abspath(__file__))
FILE = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, '..', 'shared', 'data', 'duas.json')
DATA = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, '..', '..', 'hadithdata')
sys.stdout.reconfigure(encoding='utf-8')

CATEGORIES = ['morning', 'night', 'prayer', 'sleep', 'dhikr', 'life', 'hardship', 'quran']
SOURCES = ['bukhari', 'muslim', 'abudawud']
REQUIRED = ['id', 'category', 'name', 'english', 'arabic', 'transliteration', 'meaning', 'meaningEnglish', 'count', 'source', 'hadith']
OPTIONAL = ['when', 'whenEnglish', 'also', 'steps', 'words']
LATIN = ['name', 'english', 'transliteration', 'meaning', 'meaningEnglish', 'when', 'whenEnglish']

# Every entry whose text is not found as it stands in its hadith, with the reason.
#   pieces  the dua cut in parts that together are the whole text; a part with a reference must stand in that hadith,
#           a part with None is not literally in any hadith and the reason says where it comes from
#   support phrases that must stand in the named hadith and carry what the reason claims
#   quran   verses the text must equal, checked against two Quran texts
#   mirror  the text must become that other entry when these words are swapped
EXCEPTIONS = {
    'morning-dominion': dict(
        reason='Muslim 2723 gives the evening wording in full and says that in the morning he said the same with "asbahna wa asbahal-mulku lillah". The rest is the evening text with "this day" for "this night".',
        mirror=('evening-dominion', [('أَصْبَحْنَا وَأَصْبَحَ', 'أَمْسَيْنَا وَأَمْسَى'), ('هَذَا الْيَوْمِ', 'هَذِهِ اللَّيْلَةِ'), ('بَعْدَهُ', 'بَعْدَهَا')]),
        support=[('muslim:2723', 'واذا اصبح قال ذلك ايضا اصبحنا واصبح الملك لله')]),
    'evening-dominion': dict(
        reason='The narrator breaks into the text of Muslim 2723 ("I think he said in them") after "la sharika lah". Both halves are literal.',
        pieces=[('muslim:2723', 'امسينا وامسي الملك لله والحمد لله لا اله الا الله وحده لا شريك له'),
                ('muslim:2723', 'له الملك وله الحمد وهو علي كل شي قدير رب اسالك خير ما في هذه الليله وخير ما بعدها واعوذ بك من شر ما في هذه الليله وشر ما بعدها رب اعوذ بك من الكسل وسو الكبر رب اعوذ بك من عذاب في النار وعذاب في القبر')]),
    'waking-at-night': dict(
        reason='Bukhari 1154 has "then he says" before the last words "allahummaghfir li". Both parts are literal.',
        pieces=[('bukhari:1154', 'لا اله الا الله وحده لا شريك له له الملك وله الحمد وهو علي كل شي قدير الحمد لله وسبحان الله ولا اله الا الله والله اكبر ولا حول ولا قوه الا بالله'),
                ('bukhari:1154', 'اللهم اغفر لي')]),
    'after-salam': dict(
        reason='Muslim 591 says he asked for forgiveness three times; al-Awzai explains it there as "astaghfirullah, astaghfirullah". It is written out three times, the rest is literal.',
        pieces=[('muslim:591', 'استغفر الله استغفر الله'), (None, 'استغفر الله'),
                ('muslim:591', 'اللهم انت السلام ومنك السلام تباركت ذا الجلال والاكرام')],
        support=[('muslim:591', 'استغفر ثلاثا')]),
    'tasbih-after-prayer': dict(
        reason='Muslim 597 describes the first three phrases ("whoever glorifies Allah 33 times, praises Allah 33 times, says Allah is the greatest 33 times") and quotes the last one. The words of the three are quoted in Bukhari 843 on the same practice.',
        pieces=[('bukhari:843', 'سبحان الله والحمد لله والله اكبر'),
                ('muslim:597', 'لا اله الا الله وحده لا شريك له له الملك وله الحمد وهو علي كل شي قدير')],
        support=[('muslim:597', 'من سبح الله في دبر كل صلاه ثلاثا وثلاثين وحمد الله ثلاثا وثلاثين وكبر الله ثلاثا وثلاثين'),
                 ('muslim:597', 'غفرت خطاياه وان كانت مثل زبد البحر')]),
    'tasbih-before-sleep': dict(
        reason='Bukhari 5362 describes the phrases with verbs ("glorify Allah 33 times, praise Allah 33 times, say Allah is the greatest 34 times") and does not quote them.',
        pieces=[(None, 'سبحان الله الحمد لله الله اكبر')],
        support=[('bukhari:5362', 'تسبحين الله عند منامك ثلاثا وثلاثين وتحمدين الله ثلاثا وثلاثين وتكبرين الله اربعا وثلاثين')]),
    'bad-dream': dict(
        reason='Muslim 2262 gives it as a command, "let him seek refuge in Allah from Satan three times". Only the verb is turned into "a\'udhu", I seek refuge.',
        pieces=[(None, 'اعوذ'), ('muslim:2262', 'بالله من الشيطان')],
        support=[('muslim:2262', 'فليبصق عن يساره ثلاثا وليستعذ بالله من الشيطان ثلاثا وليتحول عن جنبه الذي كان عليه')]),
    'entering-home': dict(
        reason='Muslim 2018 says to mention Allah, in its second chain "the name of Allah", on entering the house, and does not quote a wording. "Bismillah" is the mention of His name.',
        pieces=[(None, 'بسم الله')],
        support=[('muslim:2018', 'اذا دخل الرجل بيته فذكر الله عند دخوله وعند طعامه'), ('muslim:2018', 'لم يذكر اسم الله عند دخوله')]),
    'before-eating': dict(
        reason='Bukhari 5376 gives it as a command, "say the name of Allah", and does not quote the wording "Bismillah".',
        pieces=[(None, 'بسم الله')],
        support=[('bukhari:5376', 'يا غلام سم الله وكل بيمينك وكل مما يليك')]),
    'istighfar': dict(
        reason='Bukhari 6307 has the verb with the emphatic prefix after "inni" (la\'astaghfirullaha). Without that one letter the words are the same.',
        pieces=[('bukhari:6307~', 'استغفر الله واتوب اليه')],
        support=[('bukhari:6307', 'اني لاستغفر الله واتوب اليه في اليوم اكثر من سبعين مره')]),
    'istikhara': dict(
        reason='The narrator of Bukhari 1166 was not sure of three words and gives a second version of them ("or he said"). The first version is taken, everything else is literal.',
        pieces=[('bukhari:1166', 'اللهم اني استخيرك بعلمك واستقدرك بقدرتك واسالك من فضلك العظيم فانك تقدر ولا اقدر وتعلم ولا اعلم وانت علام الغيوب اللهم ان كنت تعلم ان هذا الامر خير لي في ديني ومعاشي وعاقبه امري'),
                ('bukhari:1166', 'فاقدره لي ويسره لي ثم بارك لي فيه وان كنت تعلم ان هذا الامر شر لي في ديني ومعاشي وعاقبه امري'),
                ('bukhari:1166', 'فاصرفه عني واصرفني عنه واقدر لي الخير حيث كان ثم ارضني به')],
        support=[('bukhari:1166', 'فليركع ركعتين من غير الفريضه ثم ليقل'), ('bukhari:1166', 'ويسمي حاجته')]),
    'pain': dict(
        reason='Muslim 2202 has "three times, and say seven times" between the two phrases. Both are literal.',
        pieces=[('muslim:2202', 'باسم الله'), ('muslim:2202', 'اعوذ بالله وقدرته من شر ما اجد واحاذر')],
        support=[('muslim:2202', 'ضع يدك علي الذي تالم من جسدك وقل باسم الله ثلاثا وقل سبع مرات')]),
    'ayat-al-kursi': dict(
        reason='Quran 2:255. Bukhari 2311 names the verse and quotes its beginning, the text is from the Quran.',
        quran=['2:255'], support=[('bukhari:2311', 'اذا اويت الي فراشك فاقرا ايه الكرسي')]),
    'last-verses-baqarah': dict(
        reason='Quran 2:285 and 2:286. Bukhari 5009 names the two verses, the text is from the Quran.',
        quran=['2:285', '2:286'], support=[('bukhari:5009', 'من قرا بالايتين من اخر سوره البقره في ليله كفتاه')]),
    'three-quls': dict(
        reason='Quran 112, 113 and 114, each with the basmala that stands before it. Bukhari 5017 names the three surahs, the text is from the Quran.',
        quran=['1:1', '112:1-4', '1:1', '113:1-5', '1:1', '114:1-6'],
        support=[('bukhari:5017', 'فقرا فيهما قل هو الله احد و قل اعوذ برب الفلق و قل اعوذ برب الناس')]),
    'last-third-of-night': dict(
        reason='Quran 3:190. Bukhari 4569 quotes the whole verse, only spelling "the heavens" in the older way, so the text is from the Quran.',
        quran=['3:190'], # the dataset has a broken character at the start of "al-layl" in this hadith, so the verse is looked up around it
        support=[('bukhari:4569', 'ان في خلق السموات والارض واختلاف'), ('bukhari:4569', 'والنهار لايات لاولي الالباب')]),
}

# What the hadith itself says about the number, for every count above 1.
COUNTS = {
    'subhanallah-wa-bihamdihi-100': (100, 'muslim:2692', 'مائة مرة'),
    'tahlil-100': (100, 'bukhari:6403', 'مائة مرة'),
    'morning-four-phrases': (3, 'muslim:2726', 'ثلاث مرات'),
    'three-quls': (3, 'bukhari:5017', 'ثلاث مرات'),
    'bad-dream': (3, 'muslim:2262', 'وليستعذ بالله من الشيطان ثلاثا'),
    'istighfar': (70, 'bukhari:6307', 'اكثر من سبعين مره'),
}

# What the hadith says about each part of the ones that are counted in parts.
STEPS = {
    'tasbih-after-prayer': ([33, 33, 33, 1], 'muslim:597', 'من سبح الله في دبر كل صلاه ثلاثا وثلاثين وحمد الله ثلاثا وثلاثين وكبر الله ثلاثا وثلاثين'),
    'tasbih-before-sleep': ([33, 33, 34], 'bukhari:5362', 'تسبحين الله عند منامك ثلاثا وثلاثين وتحمدين الله ثلاثا وثلاثين وتكبرين الله اربعا وثلاثين'),
    'pain': ([3, 7], 'muslim:2202', 'وقل باسم الله ثلاثا وقل سبع مرات'),
}

# One word that the book writes as it stands alone, although it is read together with the next one.
SPELLED = {'visiting-graves': ('وَلَكُمُ', 'وَلَكُمْ')} # before "al-" it is read "lakumu"

MARKS = '\u0610-\u061a\u064b-\u065f\u0670\u06d6-\u06dc\u06df-\u06ed'
def letters(s):
    """Letters only: no tashkeel, tatweel or punctuation, one form for alef, ya, ta marbuta and hamza."""
    s = re.sub('[' + MARKS + '\u0640\u200b-\u200f\u202a-\u202e\ufeff]', '', unicodedata.normalize('NFC', s))
    s = re.sub('[أإآٱ]', 'ا', s).replace('ى', 'ي').replace('ة', 'ه').replace('ئ', '').replace('ؤ', '').replace('ء', '')
    return re.sub(r'\s+', ' ', re.sub('[^\u0621-\u064a]', ' ', s)).strip()

def vowels(s):
    """Letters and vowel signs, so that a wrong vowel shows. Only ways of writing the same thing are made equal."""
    s = re.sub('[\u0640\u200b-\u200f\u202a-\u202e\ufeff\u06d6-\u06ed\u0670]', '', unicodedata.normalize('NFC', s))
    s = re.sub('([\u064b-\u0652]+)', lambda m: ''.join(sorted(m[1])), s)
    s = re.sub('ا([\u064b-\u0651]+)', r'\1ا', s)                        # the sign on or before the alef: لاَ and لَا
    s = re.sub('([\u064b-\u0652]+)', lambda m: ''.join(sorted(set(m[1]))), s)
    s = s.replace('\u0652', '').replace('وَهوَ', 'وَهُوَ').replace('ى', 'ي').replace('ئ', 'ء').replace('ؤ', 'ء')
    s = re.sub('[^\u0621-\u064a\u064b-\u0651]', ' ', s)
    return re.sub(r'\s+', ' ', s).strip()

BOOKS = {}
for b in SOURCES:
    BOOKS[b] = {}
    for h in json.load(open(os.path.join(DATA, f'ara-{b}.json'), encoding='utf-8'))['hadiths']:
        n = h.get('arabicnumber')
        if n is not None: BOOKS[b].setdefault(str(n).split('.')[0], []).append(h)
def texts(ref):
    b, n = ref.rstrip('~').split(':')
    return [h['text'] for h in BOOKS[b].get(n, [])]
def has(ref, phrase, form=letters):
    if ref.endswith('~'): return any(form(phrase) in form(t) for t in texts(ref))
    return any(f' {form(phrase)} ' in f' {form(t)} ' for t in texts(ref))

QURAN = [{}, {}]
for su in json.load(open(os.path.join(DATA, 'quran', 'quran-simple.json'), encoding='utf-8'))['data']['surahs']:
    for a in su['ayahs']: QURAN[0][f"{su['number']}:{a['numberInSurah']}"] = a['text']
for s in range(2, 115):
    if s != 9: QURAN[0][f'{s}:1'] = QURAN[0][f'{s}:1'].split(' ', 4)[4]        # the basmala stands before the first verse
for v in json.load(open(os.path.join(DATA, 'quran', 'imlaei.json'), encoding='utf-8'))['verses']:
    QURAN[1][v['verse_key']] = v['text_imlaei']
def verses(keys):
    for k in keys:
        s, a = k.split(':'); lo, _, hi = a.partition('-')
        for n in range(int(lo), int(hi or lo) + 1): yield f'{s}:{n}'

errors = []
def bad(id, text): errors.append(f'{id}: {text}')

raw = open(FILE, 'rb').read()
if raw.startswith(b'\xef\xbb\xbf'): bad('file', 'has a BOM')
root = json.loads(raw.decode('utf-8'))
if list(root) != ['duas']: bad('file', 'the root must hold only "duas"')
duas = root['duas']; by = {d.get('id'): d for d in duas}

if len(by) != len(duas): bad('file', 'ids are not unique')
if [c for c in dict.fromkeys(d['category'] for d in duas)] != CATEGORIES: bad('file', 'categories missing or not in order')
for field in ('name', 'english'):
    seen = [d[field] for d in duas]
    for x in {x for x in seen if seen.count(x) > 1}: bad('file', f'{field} used twice: {x}')
for id in list(EXCEPTIONS) + list(COUNTS) + list(STEPS):
    if id not in by: bad(id, 'is in a table of this script but not in the file')

rows = []
for d in duas:
    id = d.get('id', '?')
    for k in REQUIRED:
        if k not in d or d[k] in ('', None): bad(id, f'{k} is missing or empty')
    for k in d:
        if k not in REQUIRED + OPTIONAL: bad(id, f'unknown field {k}')
        if isinstance(d[k], str) and (d[k] != d[k].strip() or '  ' in d[k] or not d[k]): bad(id, f'{k} is empty or has stray spaces')
        if isinstance(d[k], str) and re.search('[\u2012-\u2015]', d[k]): bad(id, f'{k} has a dash')
    if ('when' in d) != ('whenEnglish' in d): bad(id, 'when and whenEnglish must come together')
    if not re.fullmatch('[a-z0-9]+(-[a-z0-9]+)*', id): bad(id, 'id is not kebab-case')
    if d['category'] not in CATEGORIES: bad(id, 'unknown category')
    if d['source'] not in SOURCES + ['quran']: bad(id, 'unknown source')
    if (d['source'] == 'quran') != (d['category'] == 'quran'): bad(id, 'the Quran is a category and a source, never only one')
    if not (isinstance(d['hadith'], str) and re.fullmatch('[0-9]+:[0-9]+(-[0-9]+)?' if d['source'] == 'quran' else '[0-9]+', d['hadith'])): bad(id, 'the place must be digits in a string')
    if 'also' in d and (d['also'] not in CATEGORIES or d['also'] == d['category']): bad(id, 'also must be another category')
    if ('steps' in d) != (id in STEPS): bad(id, 'steps and the table STEPS do not fit')
    elif 'steps' in d:
        numbers, r, phrase = STEPS[id]
        if [x['times'] for x in d['steps']] != numbers or not has(r, phrase): bad(id, 'the steps are not what the hadith says')
        spoken = re.sub('[^a-z]', '', d['transliteration'].lower())
        for x in d['steps']:
            if re.sub('[^a-z]', '', x['text'].lower()) not in spoken: bad(id, f'step not in the transliteration: {x["text"]}')
    if not (isinstance(d['count'], int) and d['count'] >= 1): bad(id, 'count must be a whole number')
    for k in ('name', 'english'):
        if len(d[k]) > 34: bad(id, f'{k} has {len(d[k])} characters')
    for k in LATIN:
        if re.search('[\u0600-\u06ff\u0750-\u077f\ufb50-\ufdff\ufe70-\ufeff]', d.get(k, '')): bad(id, f'Arabic in {k}')
    ar = d['arabic']
    wrong = re.findall('[^\u0621-\u063a\u0641-\u064a' + MARKS + '\u06dd\u060c \n]', ar)
    if wrong: bad(id, f'foreign characters in the Arabic: {wrong}')
    n, m = len(re.findall('[\u0621-\u063a\u0641-\u064a]', ar)), len(re.findall('[\u064b-\u0652]', ar))
    if m < 0.6 * n: bad(id, f'too little tashkeel ({m} signs on {n} letters)')
    for w in ar.split():
        if len(re.findall('[\u0621-\u063a\u0641-\u064a]', w)) > 1 and not re.search('[\u064b-\u0652]', w): bad(id, f'no tashkeel on {w}')

    ref = f"{d['source']}:{d['hadith']}"
    if d['source'] == 'quran':
        for q, title in zip(QURAN, ('Tanzil', 'Quran.com')):
            whole = letters(' '.join(q[k] for k in verses([d['hadith']])))
            if not f' {whole} '.endswith(f' {letters(ar)} '): bad(id, f'is not the end of the verse in the text of {title}')
        if not f" {vowels(' '.join(QURAN[0][k] for k in verses([d['hadith']])))} ".endswith(f' {vowels(ar)} '): bad(id, 'the vowel signs differ from the Quran text')
        if d['count'] != 1: bad(id, 'has a count')
        rows.append((d['category'], id, ref, 1, 'Quran')); continue
    if not texts(ref): bad(id, f'{ref} is not in the dataset'); continue
    e = EXCEPTIONS.get(id); how = 'literal'
    if not e:
        if not has(ref, ar): bad(id, f'the text is not in {ref}')
        elif not has(ref, ar.replace(*SPELLED.get(id, ('', ''))), vowels): bad(id, f'the vowel signs differ from {ref}')
    else:
        how = 'exception'
        if has(ref, ar): bad(id, 'is in the EXCEPTIONS but stands in the hadith as it is')
        if not ({'pieces', 'quran', 'mirror'} & set(e)): bad(id, 'exception without a check')
        for r, phrase in e.get('support', []):
            if not has(r, phrase): bad(id, f'support not found in {r}: {phrase}')
        if 'pieces' in e:
            if letters(' '.join(p for _, p in e['pieces'])) != letters(ar): bad(id, 'the pieces are not the whole text')
            for r, p in e['pieces']:
                if r and not has(r, p): bad(id, f'piece not found in {r}: {p}')
            # the same pieces with their vowels, cut out of the text by counting words
            words, i = vowels(ar).split(' '), 0
            for r, p in e['pieces']:
                k = len(letters(p).split(' ')); part = ' '.join(words[i:i + k]); i += k
                if r and not has(r, part, vowels): bad(id, f'the vowel signs differ from {r}: {part}')
        if 'quran' in e:
            for q, title in zip(QURAN, ('Tanzil', 'Quran.com')):
                if letters(' '.join(q[k] for k in verses(e['quran']))) != letters(ar): bad(id, f'differs from the Quran text of {title}')
            if vowels(' '.join(QURAN[0][k] for k in verses(e['quran']))) != vowels(ar): bad(id, 'the vowel signs differ from the Quran text')
        if 'mirror' in e:
            other, swaps = e['mirror']; t = f' {vowels(ar)} '
            for a, b in swaps:
                a, b = vowels(a), vowels(b)
                if f' {a} ' not in t: bad(id, f'mirror word not found: {a}')
                t = t.replace(f' {a} ', f' {b} ')
            if t.strip() != vowels(by[other]['arabic']): bad(id, f'is not the mirror of {other}')
    if d['count'] > 1:
        c = COUNTS.get(id)
        if not c: bad(id, 'count above 1 without a line in COUNTS')
        elif c[0] != d['count'] or not has(c[1], c[2]): bad(id, 'the count is not what the hadith says')
    elif id in COUNTS: bad(id, 'count should be ' + str(COUNTS[id][0]))
    if d['source'] == 'abudawud':
        g = [x['grade'] for h in BOOKS['abudawud'][d['hadith']] for x in h['grades'] if 'Albani' in x['name']]
        if g != ['Sahih']: bad(id, f'grade by al-Albani: {g}')
        if id != 'leaving-home': bad(id, 'only leaving-home may come from Abu Dawud')
    rows.append((d['category'], id, ref, d['count'], how))

print(f'{len(duas)} duas: ' + ', '.join(f"{c} {sum(d['category'] == c for d in duas)}" for c in CATEGORIES))
print(', '.join(f"{s} {sum(d['source'] == s for d in duas)}" for s in SOURCES + ['quran']) + '\n')
for r in rows: print('{:8} {:30} {:15} x{:<4} {}'.format(*r))
print(f'\nEXCEPTIONS ({len(EXCEPTIONS)}), each checked in its own way:')
for id, e in EXCEPTIONS.items(): print(f'  {id}: {e["reason"]}')
print(f'\nErrors ({len(errors)}):')
for x in errors: print('  ' + x)
print('\nPASSED' if not errors else '\nFAILED')
sys.exit(bool(errors))
