import Native, { type Track } from '@modules/recitations';

import { onSettingsChange } from '@/hooks/use-settings';
import { beforeDeleting, downloads, isSaved } from '@/recitations/downloads';
import { coverOf, link, recitations, sorted, type Recitation } from '@/recitations/list';
import { remember, remembered, type Repeat } from '@/recitations/remembered';
import { createStore } from '@/store';
import { texts } from '@/texts';

export const SPEEDS = [0.75, 1, 1.25, 1.5, 2];
export const SLEEP_STEPS = [15, 30, 60];
/** Stands for "when this recitation ends" in the sleep timer. */
export const AT_END = -1;

type Now = {
  current: Recitation | null;
  following: Recitation | null;
  place: number;
  count: number;
  playing: boolean;
  /** It should play, but the sound is still on its way. */
  loading: boolean;
  failed: boolean;
  /** In milliseconds since 1970, or AT_END, or 0 for never. */
  sleep: number;
};

const NOTHING: Now = { current: null, following: null, place: 0, count: 0, playing: false, loading: false, failed: false, sleep: 0 };
const KEEP_EVERY = 15_000;

export const player = createStore<Now>(NOTHING);

let list: Recitation[] = []; // as it was chosen
let queue: Recitation[] = []; // as it is played, shuffled or not
let opened = false; // the sound is loaded, and not only shown as the last one
let heard = { seconds: 0, at: 0, rate: 0 };
let kept = 0;
let started = false;
let onTaken = () => {};

/** Where it is right now, in seconds. */
export function position() {
  const { current } = player.get();
  if (!current) return 0;
  const since = heard.rate > 0 ? ((Date.now() - heard.at) / 1000) * heard.rate : 0;
  return Math.min(current.seconds, heard.seconds + since);
}

export function startPlayer() {
  if (started) return;
  started = true;

  Native.addListener('onState', (state) => {
    const { current, playing, loading, failed } = player.get();
    if (!current || state.id !== current.id || !opened) return;
    heard = { seconds: state.position, at: Date.now(), rate: state.rate };
    if (state.failed && isSaved(current)) {
      // The file is broken or gone, so it goes on from the internet.
      downloads.set({ files: Object.fromEntries(Object.entries(downloads.get().files).filter(([hash]) => hash !== current.hash)) });
      open(state.position, true);
      return;
    }
    const changed = state.playing !== playing || state.loading !== loading || state.failed !== failed;
    if (changed) player.set({ playing: state.playing, loading: state.loading, failed: state.failed });
    if (state.playing !== playing || Date.now() - kept > KEEP_EVERY) keepPlace();
  });
  Native.addListener('onMoved', ({ id }) => {
    const index = queue.findIndex((item) => item.id === id);
    if (index < 0) return;
    heard = { seconds: 0, at: Date.now(), rate: 0 };
    show(index);
    sendNext();
    keepPlace();
  });
  Native.addListener('onButton', ({ name }) => {
    if (!opened) return; // it was for a verse of the Quran
    if (name === 'next') next();
    else previous();
  });
  Native.addListener('onSlept', () => player.set({ sleep: 0 }));
  Native.addListener('onSaved', ({ hash }) => {
    if (player.get().following?.hash === hash) sendNext();
  });

  // The names may be in another language now, also on the lock screen.
  onSettingsChange(() => {
    const { current } = player.get();
    if (!current || !opened) return;
    void Native.describe(track(current));
    sendNext();
  });
  // The cover may be on the phone now, and a newer list has other objects for the same recitations.
  recitations.follow(() => {
    const { items } = recitations.get();
    const { current } = player.get();
    if (!current || items.length === 0 || items.includes(current)) return;
    const newest = new Map(items.map((item) => [item.id, item]));
    list = list.map((item) => newest.get(item.id) ?? item);
    queue = queue.map((item) => newest.get(item.id) ?? item);
    show(queue.findIndex((item) => item.id === current.id));
  });
  beforeDeleting((hashes) => {
    const { current, following, playing } = player.get();
    if (!current || !opened) return;
    if (hashes.includes(current.hash)) {
      // It goes on from the internet, at the same place.
      const place = position();
      if (playing) open(place, true);
      else rest(place);
    } else if (following && hashes.includes(following.hash)) {
      sendNext();
    }
  });
}

/** Puts the last one back where it was left, without playing it. */
export function restore() {
  const { last, lastSeconds, sort, reversed } = remembered.get();
  const items = sorted(recitations.get().items, sort, reversed);
  const item = items.find(({ id }) => id === last);
  if (player.get().current || !item) return;
  line(items, item);
  rest(lastSeconds);
}

/** Called when a recitation takes the player, which a verse of the Quran may be using. */
export function whenTaken(listener: () => void) {
  onTaken = listener;
}

/** The player is needed for a verse of the Quran. It stays here, to go on later. */
export function giveWay() {
  if (!opened) return;
  keepPlace();
  // The verse takes its place in the player. To stop it first would turn the sound of the phone off and on again.
  opened = false;
  rest(position());
}

/** Plays one, and then the others of the list it was chosen from. */
export function play(items: Recitation[], item: Recitation) {
  line(items, item);
  open(0, true);
}

export function playShuffled(items: Recitation[]) {
  if (items.length === 0) return;
  remember({ shuffle: true });
  play(items, items[Math.floor(Math.random() * items.length)]);
}

export function toggle() {
  const { current, playing } = player.get();
  if (!current) return;
  if (playing) {
    player.set({ playing: false, loading: false });
    void Native.pause();
  } else if (!opened) {
    open(heard.seconds, true);
  } else {
    player.set({ playing: true, failed: false });
    void Native.play();
  }
}

export const next = () => go(player.get().place);

/** Back to the start first, and to the one before when it had only just begun. */
export function previous() {
  if (position() > 4) seek(0);
  else go(player.get().place - 2);
}

export const skip = (seconds: number) => seek(position() + seconds);

export function seek(seconds: number) {
  const { current } = player.get();
  if (!current) return;
  heard = { seconds: Math.max(0, Math.min(current.seconds - 0.5, seconds)), at: Date.now(), rate: 0 };
  if (opened) void Native.seek(heard.seconds);
  keepPlace();
}

export function stop() {
  keepPlace();
  const mine = opened;
  opened = false;
  list = queue = [];
  player.set(NOTHING);
  if (mine) void Native.stop();
}

export function toggleShuffle() {
  remember({ shuffle: !remembered.get().shuffle });
  const { current } = player.get();
  if (!current) return;
  line(list, current);
  sendNext();
}

export function nextRepeat() {
  const steps: Repeat[] = ['off', 'all', 'one'];
  remember({ repeat: steps[(steps.indexOf(remembered.get().repeat) + 1) % steps.length] });
  show(player.get().place - 1);
  sendOptions();
  sendNext();
}

export function setSpeed(speed: number) {
  remember({ speed });
  sendOptions();
}

/** Minutes, AT_END, or 0 to play on. */
export function setSleep(minutes: number) {
  player.set({ sleep: minutes > 0 ? Date.now() + minutes * 60_000 : minutes });
  sendOptions();
}

/** Saves where it is, to go on from there another day. */
export function keepPlace() {
  const { current } = player.get();
  kept = Date.now();
  if (current) remember({ last: current.id, lastSeconds: Math.round(position()) });
}

function line(items: Recitation[], first: Recitation) {
  list = items;
  queue = items;
  if (remembered.get().shuffle) {
    const others = items.filter((item) => item !== first);
    for (let i = others.length - 1; i > 0; i--) {
      const other = Math.floor(Math.random() * (i + 1));
      [others[i], others[other]] = [others[other], others[i]];
    }
    queue = [first, ...others];
  }
  show(Math.max(0, queue.indexOf(first)));
}

function show(index: number) {
  if (queue.length === 0 || index < 0) return;
  const isLast = index + 1 === queue.length;
  const following = queue.length < 2 || (isLast && remembered.get().repeat !== 'all') ? null : queue[(index + 1) % queue.length];
  player.set({ current: queue[index], following, place: index + 1, count: queue.length });
}

function go(index: number) {
  if (queue.length === 0) return;
  show((index + queue.length) % queue.length);
  open(0, true);
}

/** Loads the current one. */
function open(seconds: number, playing: boolean) {
  const { current } = player.get();
  if (!current) return;
  if (!opened) onTaken();
  opened = true;
  heard = { seconds, at: Date.now(), rate: 0 };
  player.set({ playing, loading: playing, failed: false });
  sendOptions();
  void Native.load(track(current), seconds, playing);
  sendNext();
  keepPlace();
}

/** Only shown, until it is played. */
function rest(seconds: number) {
  if (opened) void Native.stop();
  opened = false;
  heard = { seconds, at: Date.now(), rate: 0 };
  player.set({ playing: false, loading: false, failed: false });
}

function sendNext() {
  const { following } = player.get();
  if (opened) void Native.setNext(following && track(following));
}

function sendOptions() {
  if (!opened) return; // they are sent when it opens
  let { sleep } = player.get();
  if (sleep > 0 && sleep <= Date.now()) player.set({ sleep: (sleep = 0) });
  const { speed, repeat } = remembered.get();
  void Native.setOptions({ rate: speed, repeatOne: repeat === 'one', sleepAt: Math.max(0, sleep), sleepAtEnd: sleep === AT_END });
}

function track(item: Recitation): Track {
  const { full, reciter } = texts().recitation(item);
  return {
    id: item.id,
    url: isSaved(item) ? `${Native.folder}audio/${item.hash}.mp3` : link(item.audio),
    title: full,
    artist: reciter,
    album: texts().album,
    cover: coverOf(item, recitations.get().covers),
    seconds: item.seconds,
  };
}
