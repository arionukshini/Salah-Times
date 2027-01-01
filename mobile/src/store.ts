import { useSyncExternalStore } from 'react';

/** Values outside of React that the screens follow. */
export type Store<T extends object> = {
  get: () => T;
  set: (change: Partial<T>) => void;
  follow: (listener: () => void) => () => void;
};

export function createStore<T extends object>(value: T): Store<T> {
  const listeners = new Set<() => void>();
  return {
    get: () => value,
    set(change) {
      value = { ...value, ...change };
      listeners.forEach((listener) => listener());
    },
    follow(listener) {
      listeners.add(listener);
      return () => {
        listeners.delete(listener);
      };
    },
  };
}

/** Draws again only when the picked part is another one. */
export function useStore<T extends object, Part>(store: Store<T>, pick: (value: T) => Part): Part {
  const read = () => pick(store.get());
  return useSyncExternalStore(store.follow, read, read);
}

const unsaved = new Map<string, () => object>();
let saving: ReturnType<typeof setTimeout> | undefined;

/** Writes it in a moment and only once, because a button that waits for the disk feels slow. */
export function saveSoon(key: string, read: () => object) {
  unsaved.set(key, read);
  saving ??= setTimeout(saveNow, 400);
}

/** Before the app rests, when nothing may be left to write. */
export function saveNow() {
  clearTimeout(saving);
  saving = undefined;
  for (const [key, read] of unsaved) localStorage.setItem(key, JSON.stringify(read()));
  unsaved.clear();
}

/** What the phone remembers under a name, with the defaults for what is missing or broken. */
export function recall<T extends object>(key: string, defaults: T): T {
  try {
    return { ...defaults, ...JSON.parse(localStorage.getItem(key) ?? '{}') };
  } catch {
    return defaults;
  }
}
