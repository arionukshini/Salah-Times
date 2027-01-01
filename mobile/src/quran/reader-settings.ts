import 'expo-sqlite/localStorage/install';

import { findVerse } from '@/quran/verses';
import { createStore, recall, saveSoon, useStore } from '@/store';

/** What is the same on all devices, as it is sent. */
type Shared = 'place' | 'goal' | 'bookmarks' | 'shortcuts';

/** One of those choices and when it was made, in milliseconds since 1970: the newest one wins. */
export type Stamp = { value: string; at: number };

/** How the Quran is shown, and the place where the reading goes on. */
export type ReaderSettings = {
  /** Verses a day. */
  goal: number;
  hideHasanat: boolean;
  /** The surahs are in two columns with only their names, or else one under the other. */
  surahGrid: boolean;
  /** The colors of the reader, see THEMES. */
  theme: number;
  transliteration: boolean;
  translation: boolean;
  /** Their numbers on Quran.com, the first one on top. */
  translations: number[];
  /** See RECITERS in voice.ts. */
  reciter: number;
  speed: number;
  /** The button for the next verse also plays it, once the user began to listen. */
  playOnNext: boolean;
  /** Or else it waits for the button after each verse. */
  autoNext: boolean;
  arabicSize: number;
  transliterationSize: number;
  transliterationBold: boolean;
  translationSize: number;
  translationBold: boolean;
  /** The main recitation, from the first verse to the last. Reading something else does not move it. */
  place: string;
  /** "16:27", the newest one first. */
  bookmarks: string[];
  /** Written the same way, as the user ordered them. */
  shortcuts: string[];
  stamps: Partial<Record<Shared, Stamp>>;
};

export const GOALS = [1, 3, 5, 10, 15, 20, 30, 50, 75, 100, 150, 200];
export const MOST_TRANSLATIONS = 2;
export const MOST_SHORTCUTS = 16;
/** What many read every week or every night. */
export const USUAL_SHORTCUTS = ['67:1', '73:1', '56:1', '55:1', '36:1', '2:255', '18:1', '32:1'];

const KEY = 'reader';
const DEFAULTS: ReaderSettings = {
  goal: 10,
  hideHasanat: false,
  surahGrid: true,
  theme: 0,
  transliteration: true,
  translation: true,
  translations: [20],
  reciter: 7,
  speed: 1,
  playOnNext: true,
  autoNext: false,
  arabicSize: 32,
  transliterationSize: 17,
  transliterationBold: false,
  translationSize: 17,
  translationBold: false,
  place: '1:1',
  bookmarks: [],
  shortcuts: USUAL_SHORTCUTS,
  stamps: {},
};

export const readerSettings = createStore(recall(KEY, DEFAULTS));

let onShared = () => {};

/** Called when something changed here that the other devices should have. */
export function whenSharedChanges(listener: () => void) {
  onShared = listener;
}

export function saveReader(change: Partial<ReaderSettings>) {
  const before = shared(readerSettings.get());
  const after = shared({ ...readerSettings.get(), ...change });
  const stamps = { ...readerSettings.get().stamps };
  const changed = (Object.keys(after) as Shared[]).filter((name) => before[name] !== after[name]);
  for (const name of changed) stamps[name] = { value: after[name], at: Date.now() };
  keep({ ...change, stamps });
  if (changed.length > 0) onShared();
}

/** All of them with their time. What was never changed here counts less than anything from another device. */
export function sharedStamps(): Record<Shared, Stamp> {
  const { stamps, ...settings } = readerSettings.get();
  const now = shared({ ...settings, stamps });
  const stamp = (name: Shared) => ({ value: now[name], at: stamps[name]?.at ?? 0 });
  return { place: stamp('place'), goal: stamp('goal'), bookmarks: stamp('bookmarks'), shortcuts: stamp('shortcuts') };
}

/** Takes what was changed on another device after it was changed here. */
export function takeStamps(newest: Record<string, Stamp | undefined>) {
  const own = sharedStamps();
  const change: Partial<ReaderSettings> = {};
  const stamps = { ...readerSettings.get().stamps };
  for (const name of Object.keys(own) as Shared[]) {
    const other = newest[name];
    if (!other || typeof other.value !== 'string') continue;
    // It is the one from here. The server knows the real time better than a clock that is ahead.
    if (other.value === own[name].value) stamps[name] = other;
    else if (other.at > own[name].at) {
      const marks = other.value.split(',').filter((mark) => findVerse(mark));
      if (name === 'place' && marks.length === 1) change.place = marks[0];
      else if (name === 'goal' && Number(other.value) > 0) change.goal = Number(other.value);
      else if (name === 'bookmarks' || name === 'shortcuts') change[name] = marks;
      else continue;
      stamps[name] = other;
    }
  }
  keep({ ...change, stamps });
}

export const useReader = () => useStore(readerSettings, (settings) => settings);

/** Where the main recitation goes on. */
export const placeOf = ({ place }: ReaderSettings) => findVerse(place) ?? findVerse(DEFAULTS.place)!;

export function toggleBookmark(mark: string) {
  const { bookmarks } = readerSettings.get();
  saveReader({ bookmarks: bookmarks.includes(mark) ? bookmarks.filter((other) => other !== mark) : [mark, ...bookmarks] });
}

export function toggleShortcut(mark: string) {
  const { shortcuts } = readerSettings.get();
  if (shortcuts.includes(mark)) saveReader({ shortcuts: shortcuts.filter((other) => other !== mark) });
  else if (shortcuts.length < MOST_SHORTCUTS) saveReader({ shortcuts: [...shortcuts, mark] });
}

function keep(change: Partial<ReaderSettings>) {
  readerSettings.set(change);
  saveSoon(KEY, readerSettings.get);
}

function shared({ place, goal, bookmarks, shortcuts }: ReaderSettings): Record<Shared, string> {
  return { place, goal: String(goal), bookmarks: bookmarks.join(','), shortcuts: shortcuts.join(',') };
}
