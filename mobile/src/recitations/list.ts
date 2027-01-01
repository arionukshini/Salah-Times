import 'expo-sqlite/localStorage/install';

import Native from '@modules/recitations';
import hosting from '@shared/data/hosting.json';
import surahs from '@shared/data/surahs.json';

import type { Sort } from '@/recitations/remembered';
import { createStore } from '@/store';
import { plain } from '@/texts';

/** What list.json says about one recitation. Made by tools/prepare_recitations.py. */
type Entry = {
  name: string;
  title: string;
  reciter: string;
  surah: number | null;
  seconds: number;
  bytes: number;
  hash: string;
  audio: string;
  cover: string;
  levels: number[];
};

export type Recitation = Omit<Entry, 'name' | 'title'> & {
  /** The name of the original file. Favorites and the last one heard are remembered by it. */
  id: string;
  /** "Surah Al-Ahzab", and what stands behind it: "63–73" or "3 surahs". */
  name: string;
  detail: string;
  detailAlbanian: string;
  /** The first verse in it. */
  ayah: number;
  /** Everything the search looks through. */
  search: string;
};

const KEY = 'recitations-list';
// Another number would mean that this version of the app cannot read it.
const VERSION = 1;
const FRESH = 30 * 60_000;

/** The list is kept on the phone, so it is there at once and without internet. */
export const recitations = createStore<{ items: Recitation[]; loading: boolean; covers: ReadonlySet<string> }>({
  items: [],
  loading: false,
  covers: new Set(),
});

let asked = 0;
let taken = ''; // the list that is shown, as it came
let onAudioGone = (_wanted: ReadonlySet<string>) => {};

export const link = (key: string) => hosting.address + key;

/** The cover on the phone, or online until it is there. */
export function coverOf(item: Recitation, covers: ReadonlySet<string>) {
  const name = item.cover.split('/')[1];
  return covers.has(name) ? `${Native.folder}${item.cover}` : link(item.cover);
}

/** Called with what is in the newest list, before the rest is deleted. */
export function whenListChanges(listener: typeof onAudioGone) {
  onAudioGone = listener;
}

/** Shows what is on the phone and then looks online, but not again and again. */
export async function openList(now = false) {
  const { items, loading } = recitations.get();
  if (loading || (!now && items.length > 0 && Date.now() - asked < FRESH)) return;
  recitations.set({ loading: true });
  if (items.length === 0) {
    const saved = localStorage.getItem(KEY);
    take(saved);
    recitations.set({ covers: new Set(Native.saved().covers) });
  }
  const text = await read('list.json');
  const came = take(text);
  recitations.set({ loading: false });
  if (came && text) {
    asked = Date.now();
    localStorage.setItem(KEY, text);
  }
  if (recitations.get().items.length > 0) await keepFiles(came);
}

/** Saves the covers for the times without internet, and removes what is not in the list any more. */
async function keepFiles(clean: boolean) {
  const { items } = recitations.get();
  const covers = [...new Set(items.map((item) => item.cover))].map((key) => ({ name: key.split('/')[1], url: link(key) }));
  if (clean) {
    const hashes = items.map((item) => item.hash);
    onAudioGone(new Set(hashes));
    await Native.clean(hashes, covers.map(({ name }) => name));
  }
  recitations.set({ covers: new Set(await Native.keepCovers(covers)) });
}

/** A small file, or null without internet. */
async function read(key: string) {
  for (let attempt = 0; attempt < 3; attempt++) {
    const stop = new AbortController();
    const timer = setTimeout(() => stop.abort(), 15_000);
    try {
      const answer = await fetch(link(key), { signal: stop.signal });
      if (answer.ok) return await answer.text();
    } catch {
      // Once more.
    } finally {
      clearTimeout(timer);
    }
    await new Promise((resolve) => setTimeout(resolve, 600));
  }
  return null;
}

function take(text: string | null) {
  if (!text) return false;
  if (text === taken) return true;
  try {
    const list = JSON.parse(text) as { version: number; recitations: Entry[] };
    if (list.version !== VERSION || !list.recitations?.length) return false;
    const items = list.recitations.map(describe);
    const { items: old } = recitations.get();
    // The same list again is not worth drawing everything once more.
    const same = old.length === items.length && old.every((item, index) => item.id === items[index].id && item.hash === items[index].hash);
    if (!same) recitations.set({ items });
    taken = text;
    return true;
  } catch {
    return false;
  }
}

export function sorted(items: Recitation[], sort: Sort, reversed: boolean) {
  // One that goes through many surahs comes after the others.
  const surah = (item: Recitation) => item.surah ?? 115;
  const turn = reversed ? -1 : 1;
  const byPlace = (a: Recitation, b: Recitation) => a.ayah - b.ayah || a.reciter.localeCompare(b.reciter);
  return [...items].sort((a, b) => {
    if (sort === 'reciter') return a.reciter.localeCompare(b.reciter) * turn || surah(a) - surah(b) || a.ayah - b.ayah;
    if (sort === 'length') return (a.seconds - b.seconds) * turn;
    return (surah(a) - surah(b)) * turn || byPlace(a, b);
  });
}

/** The titles are in English, like "Surah Al-Ahzab (63-73)". */
function describe({ name: id, title, ...entry }: Entry): Recitation {
  const words = wordsOf(title.replace(/(\d)-(?=\d)/g, '$1–'), entry.surah);
  return { ...entry, ...words, id, search: plain(`${title} ${inAlbanian(title)} ${entry.reciter}`) };
}

function wordsOf(title: string, surah: number | null): Pick<Recitation, 'name' | 'detail' | 'detailAlbanian' | 'ayah'> {
  const whole = { name: title, detail: '', detailAlbanian: '', ayah: 0 };
  const detail = /\(([^()]+)\)$/.exec(title)?.[1] ?? '';
  if (detail === '' || title.includes('&')) return whole;
  const name = title.slice(0, -detail.length - 3);
  if (surah === null) {
    const count = detail.startsWith('Surahs ') ? detail.split(',').length : 0;
    return count > 0 ? { name, detail: `${count} surahs`, detailAlbanian: `${count} sure`, ayah: 0 } : whole;
  }
  const detailAlbanian = detail.replace('Version', 'versioni').replace('Maqams', 'makame');
  return { name, detail, detailAlbanian, ayah: Number(/^\d+/.exec(detail)?.[0] ?? 0) };
}

const albanianNames = new Map(surahs.map((surah) => [plain(surah.english), surah.name]));

/** The surahs in a title as they are called in Albanian, for the search. */
function inAlbanian(title: string) {
  const names = title.split('&').map((part) => plain(part.replace(/\([^()]*\)/g, '').replace(/^\s*Surah /, '')));
  return names.map((name) => albanianNames.get(name) ?? '').join(' ');
}
