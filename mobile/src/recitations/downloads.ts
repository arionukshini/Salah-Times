import Native from '@modules/recitations';

import { link, openList, recitations, whenListChanges, type Recitation } from '@/recitations/list';
import { remember, remembered } from '@/recitations/remembered';
import { createStore, useStore } from '@/store';

export type Download = { state: 'waiting' | 'loading' | 'saved'; progress: number };

/** The files on the phone and the ones on their way, by the hash of the file. */
export const downloads = createStore<{ files: Record<string, Download>; online: boolean; diskFull: boolean }>({
  files: {},
  online: true,
  diskFull: false,
});

const RETRY = 15_000;

/** What iOS gave up on. It is asked for again. */
const lost = new Set<string>();
let letGo = (_hashes: string[]) => {};
let started = false;

export function useDownload(item: Recitation): Download | undefined {
  return useStore(downloads, ({ files }) => files[item.hash]);
}

/** How many are on the phone, and the space they take. */
export function useSaved() {
  const files = useStore(downloads, (value) => value.files);
  const items = useStore(recitations, (list) => list.items);
  const saved = items.filter((item) => files[item.hash]?.state === 'saved');
  return { count: saved.length, bytes: saved.reduce((sum, item) => sum + item.bytes, 0) };
}

export const isSaved = (item: Recitation) => downloads.get().files[item.hash]?.state === 'saved';

const isOnTheWay = (item: Recitation) => {
  const file = downloads.get().files[item.hash];
  return file !== undefined && file.state !== 'saved';
};

/** Called with the files that are about to be deleted, because one may be playing. */
export function beforeDeleting(listener: typeof letGo) {
  letGo = listener;
}

/** Looks at what is on the phone, and follows what comes. */
export function startDownloads() {
  if (started) return;
  started = true;
  const files: Record<string, Download> = {};
  for (const hash of Object.keys(Native.saved().audio)) files[hash] = { state: 'saved', progress: 1 };
  downloads.set({ files });

  Native.addListener('onNetwork', ({ online }) => {
    downloads.set({ online });
    if (!online) return;
    askAgain();
    if (recitations.get().items.length === 0) void openList();
  });
  Native.addListener('onProgress', ({ hash, bytes }) => {
    const item = find(hash);
    if (item && isOnTheWay(item)) change({ [hash]: { state: 'loading', progress: Math.min(1, bytes / item.bytes) } });
  });
  Native.addListener('onSaved', ({ hash }) => {
    change({ [hash]: { state: 'saved', progress: 1 } });
    keep();
  });
  Native.addListener('onLost', ({ hash, reason }) => {
    const item = find(hash);
    if (!item || !isOnTheWay(item)) return;
    if (reason === 'network') {
      change({ [hash]: { state: 'waiting', progress: 0 } });
      lost.add(hash);
      setTimeout(askAgain, RETRY);
    } else if (reason === 'space') {
      stopAll();
      downloads.set({ diskFull: true });
    } else {
      // Online there is another file than the one in this list, so the list is old.
      change({ [hash]: undefined });
      keep();
      void openList(true);
    }
  });
  whenListChanges((wanted) => {
    const gone = Object.keys(downloads.get().files).filter((hash) => !wanted.has(hash));
    if (gone.length > 0) forget(gone);
  });
}

/** Goes on with what was not finished the last time, once the list is there. */
export function resumeDownloads() {
  const unfinished = new Set(remembered.get().downloads);
  resume(recitations.get().items.filter((item) => unfinished.has(item.id) && !isSaved(item)));
}

export function download(items: Recitation[]) {
  downloads.set({ diskFull: false });
  resume(items.filter((item) => downloads.get().files[item.hash] === undefined));
}

export function stopDownload(items: Recitation[]) {
  forget(items.filter(isOnTheWay).map((item) => item.hash));
}

export const stopAll = () => stopDownload(recitations.get().items);

export function deleteDownload(items: Recitation[]) {
  const hashes = items.filter(isSaved).map((item) => item.hash);
  change(Object.fromEntries(hashes.map((hash) => [hash, undefined])));
  letGo(hashes);
  void Native.remove(hashes);
}

/** Also what is not in the list. */
export function deleteAll() {
  const { files } = downloads.get();
  const saved = Object.keys(files).filter((hash) => files[hash].state === 'saved');
  forget(Object.keys(files));
  letGo(saved);
  void Native.remove(saved);
}

function resume(items: Recitation[]) {
  change(Object.fromEntries(items.map((item) => [item.hash, { state: 'waiting', progress: 0 } as const])));
  keep();
  // Also when there is nothing, because iOS may still have something to tell.
  void Native.download(items.map(({ hash, audio, bytes }) => ({ hash, bytes, url: link(audio) })));
}

function forget(hashes: string[]) {
  hashes.forEach((hash) => lost.delete(hash));
  change(Object.fromEntries(hashes.map((hash) => [hash, undefined])));
  keep();
  void Native.cancel(hashes);
}

function askAgain() {
  const items = recitations.get().items.filter((item) => lost.has(item.hash));
  lost.clear();
  if (items.length > 0) resume(items);
}

const find = (hash: string) => recitations.get().items.find((item) => item.hash === hash);

function change(some: Record<string, Download | undefined>) {
  const files = { ...downloads.get().files };
  for (const [hash, file] of Object.entries(some)) {
    if (file) files[hash] = file;
    else delete files[hash];
  }
  downloads.set({ files });
}

function keep() {
  const { items } = recitations.get();
  // Without the list it is not known which ones they are.
  if (items.length > 0) remember({ downloads: items.filter(isOnTheWay).map((item) => item.id) });
}
