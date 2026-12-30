import parts from '@shared/data/quran-parts.json';
import surahs from '@shared/data/surahs.json';

import type { Surah } from '@/texts';

/** Where a verse is. Its words come from words.ts, which has to read them first. */
export type Verse = {
  /** From 0 to 6235, through the whole Quran. */
  index: number;
  surah: Surah;
  ayah: number;
  /** "2:255", as it is saved. */
  mark: string;
  juz: number;
  page: number;
};

export const COUNT = 6236;
export const JUZS = parts.juzs.length;

// The place of the first verse of each surah, juz and page.
const surahStarts = surahs.map((_, index) => surahs.slice(0, index).reduce((sum, { ayahs }) => sum + ayahs, 0));
const place = ([surah, ayah]: number[]) => surahStarts[surah - 1] + ayah - 1;
const juzStarts = parts.juzs.map(place);
const pageStarts = parts.pages.map(place);

export function verseAt(index: number): Verse {
  const at = Math.max(0, Math.min(COUNT - 1, index));
  const surah = surahs[lastUpTo(surahStarts, at)];
  const ayah = at - surahStarts[surah.number - 1] + 1;
  return { index: at, surah, ayah, mark: `${surah.number}:${ayah}`, juz: lastUpTo(juzStarts, at) + 1, page: lastUpTo(pageStarts, at) + 1 };
}

/** The verse of a mark like "2:255", or null. A verse that is too high is the last one of its surah. */
export function findVerse(mark: string): Verse | null {
  const [, surah, ayah] = /^(\d{1,3}):(\d{1,3})$/.exec(mark) ?? [];
  const found = surahs[Number(surah) - 1];
  if (!found || Number(ayah) < 1) return null;
  return verseAt(place([found.number, Math.min(found.ayahs, Number(ayah))]));
}

export const startOfJuz = (juz: number) => verseAt(juzStarts[juz - 1]);

export const leftInSurah = ({ surah, ayah }: Verse) => surah.ayahs - ayah;
export const leftInJuz = ({ juz, index }: Verse) => (juzStarts[juz] ?? COUNT) - index - 1;

/** The last one of its page, so the page is read with it. */
export const endsPage = ({ index }: Verse) => index + 1 === COUNT || pageStarts.includes(index + 1);

/** The index of the last start that is not after this place. */
function lastUpTo(starts: number[], at: number) {
  let low = 0;
  let high = starts.length - 1;
  while (low < high) {
    const middle = Math.ceil((low + high) / 2);
    if (starts[middle] <= at) low = middle;
    else high = middle - 1;
  }
  return low;
}
