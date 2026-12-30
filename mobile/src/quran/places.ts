import surahs from '@shared/data/surahs.json';

import { surahText, verseText } from '@/quran/labels';
import { findVerse, JUZS, startOfJuz, verseAt, type Verse } from '@/quran/verses';
import { plain, type Texts } from '@/texts';

/** Something to read from: a surah, a juz, a bookmark, or a verse that was typed. */
export type Place = { id: string; number: number; name: string; note: string; arabic: string; verse: Verse; search: string };

export const surahPlaces = ({ surahNote }: Texts): Place[] =>
  surahs.map((surah) => ({
    id: `surah ${surah.number}`,
    number: surah.number,
    name: `Surah ${surah.english}`,
    note: surahNote(surah),
    arabic: surah.arabic,
    verse: findVerse(`${surah.number}:1`)!,
    search: `${plain(`Surah ${surah.english} ${surah.name}`)} ${surah.arabic}`,
  }));

export const juzPlaces = ({ say }: Texts): Place[] =>
  Array.from({ length: JUZS }, (_, index) => {
    const verse = startOfJuz(index + 1);
    const name = `${say('Xhuzi', 'Juz')} ${index + 1}`;
    return { id: `juz ${index + 1}`, number: index + 1, name, note: verseText(verse), arabic: verse.surah.arabic, verse, search: `xhuzi${index + 1} juz${index + 1}` };
  });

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
  note: `${name} ${verse.ayah}, ${juz} ${verse.juz}`,
  arabic: verse.surah.arabic,
  verse,
  search: '',
});
