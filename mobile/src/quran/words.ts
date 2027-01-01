import { DecodeUTF8, Gunzip } from 'fflate';

import packedText from '@shared/data/quran.txt.gz';

import { readFile } from '@/quran/read-file';
import { COUNT, type Verse } from '@/quran/verses';
import { createStore } from '@/store';

/**
 * The text of the Quran, which is in the app and needs no internet. It is the one of the Tanzil Project,
 * packed by tools/build_quran.py and not changed.
 */
export const quranText = createStore<{ lines: string[] }>({ lines: [] });

const PART = 8192; // bytes at once, which takes a few milliseconds

let reading: Promise<void> | undefined;

/** Unpacks it once. The pages draw again when it is there. */
export function openText() {
  reading ??= read().catch(() => {
    reading = undefined; // to try again the next time
  });
  return reading;
}

async function read() {
  const packed = await readFile(packedText);
  const lines: string[] = [];
  let rest = '';
  const letters = new DecodeUTF8((text, last) => {
    const parts = (rest + text).split('\n');
    rest = last ? '' : (parts.pop() ?? '');
    for (const line of parts) lines.push(line.slice(line.lastIndexOf('|') + 1).trim()); // 16|27|...
  });
  const unpack = new Gunzip((bytes, last) => letters.push(bytes, last));
  for (let at = 0; at < packed.length; at += PART) {
    unpack.push(packed.subarray(at, at + PART), at + PART >= packed.length);
    // In between the phone answers to the finger. All at once it would stand still.
    await new Promise((resolve) => setTimeout(resolve, 0));
  }
  quranText.set({ lines: lines.slice(0, COUNT) });
}

/** The basmala is said before the first verse of a surah, except where it is not, or where it is a verse itself. */
export function wordsOf({ index, surah, ayah }: Verse, lines: string[]) {
  const text = lines[index] ?? '';
  if (ayah !== 1 || surah.number === 1 || surah.number === 9) return { basmala: '', arabic: text };
  // The text has it in the same line. It is four words long.
  const words = text.split(' ');
  return { basmala: words.slice(0, 4).join(' '), arabic: words.slice(4).join(' ') };
}

/** Ten for each letter, as in the hadith in at-Tirmidhi 2910. */
export function hasanatOf(verse: Verse) {
  // The signs above and below, the small letters and the line that makes a word longer are not letters.
  const letters = wordsOf(verse, quranText.get().lines).arabic.match(/[\u0621-\u063F\u0641-\u064A\u0671]/g);
  return (letters?.length ?? 0) * 10;
}
