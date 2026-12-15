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

/** What the phone remembers under a name, with the defaults for what is missing or broken. */
export function recall<T extends object>(key: string, defaults: T): T {
  try {
    return { ...defaults, ...JSON.parse(localStorage.getItem(key) ?? '{}') };
  } catch {
    return defaults;
  }
}
