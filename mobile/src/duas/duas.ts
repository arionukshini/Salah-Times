import data from '@shared/data/duas.json';

import type { IconName } from '@/components/icon';
import { plain, type Texts } from '@/texts';

/** One dua: the words, what they mean, and the hadith they come from. */
export type Dua = {
  id: string;
  category: string;
  /** A second category it belongs to. */
  also?: string;
  name: string;
  english: string;
  arabic: string;
  transliteration: string;
  meaning: string;
  meaningEnglish: string;
  count?: number;
  /** When it is said, or what the hadith promises for it. */
  when?: string;
  whenEnglish?: string;
  source: string;
  /** The number, or the verse. */
  hadith: string;
  /** One that is counted in parts: 33 times Subhanallah. */
  steps?: { times: number; text: string }[];
  /** What else people look for. */
  words?: string;
};

/** The duas that are built into the app, all from hadiths that are sahih and from the Quran. See tools/check_duas.py. */
export const DUAS = data.duas as Dua[];

export type Category = { id: string; albanian: string; english: string; arabic: string; icon: IconName; seed: number };

export const CATEGORIES: Category[] = [
  { id: 'morning', albanian: 'Mëngjesi', english: 'Morning', arabic: 'الصباح', icon: 'lindja', seed: 1 },
  { id: 'night', albanian: 'Mbrëmja dhe nata', english: 'Evening and night', arabic: 'المساء', icon: 'moon', seed: 5 },
  { id: 'prayer', albanian: 'Namazi', english: 'Prayer', arabic: 'الصلاة', icon: 'mosque', seed: 3 },
  { id: 'sleep', albanian: 'Para gjumit', english: 'Before sleep', arabic: 'النوم', icon: 'bed', seed: 7 },
  { id: 'dhikr', albanian: 'Dhikri dhe salavatet', english: 'Dhikr and salawat', arabic: 'الذكر', icon: 'nata', seed: 2 },
  { id: 'life', albanian: 'Gjatë ditës', english: 'Through the day', arabic: 'اليوم', icon: 'door', seed: 9 },
  { id: 'hardship', albanian: 'Në vështirësi', english: 'In hard times', arabic: 'الشدة', icon: 'shelter', seed: 4 },
  { id: 'quran', albanian: 'Nga Kurani', english: 'From the Quran', arabic: 'القرآن', icon: 'book', seed: 8 },
];

const byId = new Map(DUAS.map((dua) => [dua.id, dua]));

/** Nothing when this version does not know it. */
export const findDua = (id: string) => byId.get(id);

export const duasIn = (category: string) => DUAS.filter((dua) => dua.category === category || dua.also === category);

/** How many times it is said each time. One with parts, like the tasbih, has the sum of them. */
export const countOf = ({ steps, count }: Dua) => steps?.reduce((sum, step) => sum + step.times, 0) ?? Math.max(1, count ?? 1);

/** How far the counting is: "12 / 100", or "Alhamdu lillah 12 / 33" when it has parts. */
export function progressOf(dua: Dua, said: number) {
  if (!dua.steps) return { text: '', said, of: countOf(dua) };
  let left = said;
  for (const [index, { text, times }] of dua.steps.entries()) {
    if (left < times || index === dua.steps.length - 1) return { text, said: left, of: times };
    left -= times;
  }
  return { text: '', said, of: countOf(dua) };
}

const BOOKS: Record<string, string> = { bukhari: 'Sahih al-Bukhari', muslim: 'Sahih Muslim', abudawud: 'Sunan Abi Dawud' };

// Some hadiths have several versions under one number, and only this one has these words.
const VERSIONS: Record<string, string> = { 'morning-dominion': 'b', 'evening-dominion': 'b', 'after-wudu': 'b', 'entering-home': 'b', 'strong-wind': 'b' };

export const sourceOf = ({ source, hadith }: Dua, { say }: Texts) => `${BOOKS[source] ?? say('Kurani', 'Quran')} ${hadith}`;

export const linkOf = ({ id, source, hadith }: Dua) =>
  source === 'quran' ? `https://quran.com/${hadith.replace(':', '/')}` : `https://sunnah.com/${source}:${hadith}${VERSIONS[id] ?? ''}`;

const searchable = new Map<Dua, { name: string; text: string }>();

/** Those that have all the words that were typed, first the ones with them in the name. */
export function searchDuas(typed: string) {
  const words = typed.split(' ').map(plain).filter(Boolean);
  if (words.length === 0) return typed.trim() === '' ? [] : DUAS.filter(({ arabic }) => bare(arabic).includes(bare(typed.trim())));
  const fits = (dua: Dua) => {
    const { name, text } = lookFor(dua);
    return words.every((word) => name.includes(word)) ? 2 : words.every((word) => text.includes(word)) ? 1 : 0;
  };
  return DUAS.map((dua) => ({ dua, fit: fits(dua) }))
    .filter(({ fit }) => fit > 0)
    .sort((a, b) => b.fit - a.fit)
    .map(({ dua }) => dua);
}

function lookFor(dua: Dua) {
  let known = searchable.get(dua);
  if (!known) {
    const name = plain(dua.name + dua.english);
    known = { name, text: name + plain([dua.transliteration, dua.meaning, dua.meaningEnglish, dua.when, dua.whenEnglish, dua.words, dua.source, dua.hadith].join('')) };
    searchable.set(dua, known);
  }
  return known;
}

/** Arabic without the signs above and below, as people type it. */
const bare = (arabic: string) => arabic.replace(/[\u064B-\u065F\u0670\u0640]/g, '').replace(/[أإآٱ]/g, 'ا');
