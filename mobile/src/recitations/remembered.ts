import 'expo-sqlite/localStorage/install';

import { createStore, recall } from '@/store';

export type Sort = 'surah' | 'reciter' | 'length';
export type Repeat = 'off' | 'all' | 'one';

export type Remembered = {
  sort: Sort;
  reversed: boolean;
  favorites: string[];
  /** The ones that are not finished. */
  downloads: string[];
  last: string;
  lastSeconds: number;
  speed: number;
  shuffle: boolean;
  repeat: Repeat;
};

const KEY = 'recitations';

/** What the recitations remember between starts. */
export const remembered = createStore<Remembered>(
  recall(KEY, { sort: 'surah', reversed: false, favorites: [], downloads: [], last: '', lastSeconds: 0, speed: 1, shuffle: false, repeat: 'off' }),
);

export function remember(change: Partial<Remembered>) {
  remembered.set(change);
  localStorage.setItem(KEY, JSON.stringify(remembered.get()));
}

export function toggleFavorite(id: string) {
  const { favorites } = remembered.get();
  remember({ favorites: favorites.includes(id) ? favorites.filter((other) => other !== id) : [...favorites, id] });
}
