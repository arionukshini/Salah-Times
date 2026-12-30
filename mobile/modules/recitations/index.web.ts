// The browser is only for checking the layout: it plays, and only pretends to download.
import type { PlayerOptions, RecitationsEvents, RecitationsModule, Track } from './index';

export type * from './index';

type Name = keyof RecitationsEvents;
const listeners = new Map<Name, Set<(event: never) => void>>();
const send = (name: Name, event: object) => listeners.get(name)?.forEach((listener) => listener(event as never));

const audio = typeof Audio === 'undefined' ? undefined : new Audio();
const loading = new Map<string, ReturnType<typeof setInterval>>();
let track: Track | undefined;
let next: Track | null = null;
let options: PlayerOptions = { rate: 1, repeatOne: false, sleepAt: 0, sleepAtEnd: false };
let wanted = false;
let failed = false;

function tell() {
  if (!audio || !track) return;
  const moving = wanted && !audio.paused && audio.readyState > 2;
  send('onState', { id: track.id, playing: wanted && !failed, loading: wanted && !failed && !moving, failed, position: audio.currentTime, rate: moving ? audio.playbackRate : 0 });
}

function open(position: number) {
  if (!audio || !track) return;
  failed = false;
  audio.src = track.url;
  audio.currentTime = position;
  audio.playbackRate = options.rate;
  if (wanted) void audio.play().catch(() => {});
  tell();
}

if (audio) {
  for (const name of ['play', 'playing', 'pause', 'waiting', 'seeked']) audio.addEventListener(name, tell);
  audio.addEventListener('error', () => {
    failed = true;
    tell();
  });
  audio.addEventListener('ended', () => {
    if (options.repeatOne) open(0);
    else if (next && !options.sleepAtEnd) {
      track = next;
      next = null;
      open(0);
      send('onMoved', { id: track.id });
    } else {
      if (options.sleepAtEnd) send('onSlept', {});
      wanted = false;
      audio.currentTime = 0;
      tell();
      if (track) send('onEnded', { id: track.id });
    }
  });
  setInterval(() => wanted && tell(), 1000);
}

const web: Partial<Record<keyof RecitationsModule, unknown>> & Pick<RecitationsModule, 'load' | 'setNext' | 'setOptions' | 'seek' | 'download' | 'cancel'> = {
  folder: '',
  addListener(name: Name, listener: (event: never) => void) {
    if (!listeners.has(name)) listeners.set(name, new Set());
    listeners.get(name)?.add(listener);
    return { remove: () => listeners.get(name)?.delete(listener) };
  },
  async load(value, position, play) {
    track = value;
    wanted = play;
    next = null;
    open(position);
  },
  async setNext(value) {
    next = value;
  },
  async describe() {},
  async setOptions(value) {
    options = value;
    if (audio) audio.playbackRate = value.rate;
  },
  async play() {
    wanted = true;
    if (failed) open(audio?.currentTime ?? 0);
    else void audio?.play().catch(() => {});
    tell();
  },
  async pause() {
    wanted = false;
    audio?.pause();
    tell();
  },
  async seek(seconds) {
    if (audio) audio.currentTime = seconds;
    tell();
  },
  async stop() {
    wanted = false;
    track = undefined;
    audio?.pause();
  },
  saved: () => ({ audio: {}, covers: [] }),
  async download(files) {
    for (const { hash, bytes } of files) {
      let done = 0;
      loading.set(hash, setInterval(() => {
        done += 0.1;
        if (done < 1) return send('onProgress', { hash, bytes: bytes * done });
        clearInterval(loading.get(hash));
        send('onSaved', { hash });
      }, 300 + Math.random() * 300));
    }
  },
  async cancel(hashes) {
    for (const hash of hashes) clearInterval(loading.get(hash));
  },
  async remove() {},
  keepCovers: async () => [],
  async clean() {},
};

export default web as unknown as RecitationsModule;
