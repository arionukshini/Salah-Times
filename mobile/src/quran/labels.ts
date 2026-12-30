import type { Verse } from '@/quran/verses';
import type { Surah } from '@/texts';

type Say = (albanian: string, english: string) => string;

// How numbers and places of the reading are written, the same everywhere.

export const versesText = (count: number, say: Say) => (count === 1 ? say('1 ajet', '1 verse') : `${count} ${say('ajete', 'verses')}`);

export const daysText = (count: number, say: Say) => (count === 1 ? say('1 ditë', '1 day') : `${count} ${say('ditë', 'days')}`);

/** "16. An-Nahl" */
export const surahText = (surah: Surah) => `${surah.number}. ${surah.english}`;

/** "16. An-Nahl 27" */
export const verseText = ({ surah, ayah }: Verse) => `${surahText(surah)} ${ayah}`;

/** "An-Nahl 27", or only the surah when it is its first verse. */
export function shortText({ mark, surah, ayah }: Verse, say: Say) {
  if (mark === '2:255') return say('Ajeti Kursi', 'Ayat al-Kursi');
  return ayah === 1 ? surah.english : `${surah.english} ${ayah}`;
}

/** 1390, 10.9K, 1.2M. Stars when the user does not want to see it. */
export function hasanatText(number: number, hidden: boolean) {
  if (hidden) return '∗∗∗';
  if (number < 10_000) return String(number);
  return number < 1_000_000 ? `${Math.floor(number / 100) / 10}K` : `${Math.floor(number / 100_000) / 10}M`;
}

export function timeText(seconds: number, say: Say) {
  if (seconds < 60) return `${seconds} s`;
  const minutes = Math.floor(seconds / 60);
  return minutes < 60 ? `${minutes} min` : `${Math.floor(minutes / 60)} ${say('orë', 'h')} ${minutes % 60} min`;
}
