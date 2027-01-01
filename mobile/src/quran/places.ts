import surahs from '@shared/data/surahs.json';

import { surahText, verseText } from '@/quran/labels';
import { findVerse, JUZS, startOfJuz, verseAt, type Verse } from '@/quran/verses';
import { plain, type Texts } from '@/texts';

/** Something to read from: a surah, a juz, a bookmark, or a verse that was typed. */
export type Place = { id: string; number: number; name: string; /** For where there is little room. */ short: string; note: string; arabic: string; verse: Verse; search: string };

const known = new Map<string, Place[]>();

/** The lists only change with the language, and the search looks through them with every letter. */
function once(kind: string, { say }: Texts, make: () => Place[]) {
  const key = `${kind} ${say('sq', 'en')}`;
  const places = known.get(key) ?? make();
  known.set(key, places);
  return places;
}

export const surahPlaces = (texts: Texts) =>
  once('surahs', texts, () =>
    surahs.map((surah) => ({
      id: `surah ${surah.number}`,
      number: surah.number,
      name: `Surah ${surah.english}`,
      short: surah.english,
      note: texts.surahNote(surah),
      arabic: surah.arabic,
      verse: findVerse(`${surah.number}:1`)!,
      search: `${plain(`Surah ${surah.english} ${surah.name}`)} ${surah.arabic}`,
    })),
  );

export const juzPlaces = (texts: Texts) =>
  once('juzs', texts, () =>
    Array.from({ length: JUZS }, (_, index) => {
      const verse = startOfJuz(index + 1);
      const name = `${texts.say('Xhuzi', 'Juz')} ${index + 1}`;
      return { id: `juz ${index + 1}`, number: index + 1, name, short: verse.ayah === 1 ? verse.surah.english : `${verse.surah.english} ${verse.ayah}`, note: verseText(verse), arabic: verse.surah.arabic, verse, search: `xhuzi${index + 1} juz${index + 1}` };
    }),
  );

export const savedPlaces = (marks: string[], { say }: Texts): Place[] =>
  marks.flatMap((mark) => {
    const verse = findVerse(mark);
    return verse ? [versePlace(verse, say('Ajeti', 'Verse'), say('xhuzi', 'juz'))] : [];
  });

/** What fits to what was typed. A verse like "2:255" or "2 255" comes first. */
export function searchPlaces(typed: string, texts: Texts): Place[] {
  const text = typed.trim();
  const wanted = plain(text);
  const verse = findVerse(text.replace(/[\s.,]+/, ':'));
  const found = [...surahPlaces(texts), ...juzPlaces(texts)].filter(
    ({ number, search }) => String(number) === text || (wanted !== '' && Number.isNaN(Number(wanted)) && search.includes(wanted)) || (wanted === '' && search.includes(text)),
  );
  return verse && verse.index !== found[0]?.verse.index ? [versePlace(verseAt(verse.index), texts.say('Ajeti', 'Verse'), texts.say('xhuzi', 'juz')), ...found] : found;
}

const versePlace = (verse: Verse, name: string, juz: string): Place => ({
  id: `verse ${verse.mark}`,
  number: verse.ayah,
  name: surahText(verse.surah),
  short: surahText(verse.surah),
  note: `${name} ${verse.ayah}, ${juz} ${verse.juz}`,
  arabic: verse.surah.arabic,
  verse,
  search: '',
});
