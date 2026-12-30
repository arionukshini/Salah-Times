import 'expo-sqlite/localStorage/install';

import { getRandomBytes } from 'expo-crypto';

import hosting from '@shared/data/hosting.json';

import { duaShare, planStamp, takeDuas, turnDay, whenDuasChange, type DuaShare } from '@/duas/daily';
import { sharedStamps, takeStamps, whenSharedChanges, type Stamp } from '@/quran/reader-settings';
import { followPlace } from '@/quran/reading';
import { dayKey, readingLog, setOthers, whenRead, type Days } from '@/quran/reading-log';
import { createStore, recall } from '@/store';

/** What is remembered about it. Without a code it is off. */
type Saved = {
  code: string;
  /** It stays the same, also after it was off. Or else what was read here would count as another device. */
  device: string;
  /** The server does not know the code yet. */
  start: boolean;
  /** The day it was last sent. Older days do not change any more. */
  sent: string;
  /** When that was, in milliseconds since 1970. */
  last: number;
};

type Sync = Saved & {
  state: 'done' | 'working' | 'offline' | 'refused';
  /** The code was deleted from another device, so it is off here as well. */
  deleted: boolean;
  /** The first try with the code of another device, and how it went. */
  joining: boolean;
  joined: JoinResult | '';
};

export type JoinResult = 'done' | 'wrong' | 'offline' | 'unknown' | 'refused';

// Without the letters that look like a number: I, L, O and U.
const SIGNS = '0123456789ABCDEFGHJKMNPQRSTVWXYZ';
const LENGTH = 20;
const KEY = 'sync';
const MOMENT = 15_000;
const AFTER_TROUBLE = 120_000;
const OLD = 20_000;
const OFF: Saved = { code: '', device: '', start: false, sent: '', last: 0 };

/**
 * Keeps the reading of the Quran and the daily duas the same on all devices that share a code, and nothing else of the app. It is off until
 * the user turns it on. Everything is saved here first, so it also works without internet and is sent later.
 * See server/sync for what the server does with it.
 */
export const deviceSync = createStore<Sync>({ ...recall(KEY, OFF), state: 'done', deleted: false, joining: false, joined: '' });

let version = 0; // of the last answer. After a start everything is answered once more
let again = false; // something changed while it was on its way
let timer: ReturnType<typeof setTimeout> | undefined;
let due = 0;

export function startSync() {
  whenSharedChanges(syncSoon);
  whenRead(syncSoon);
  whenDuasChange(syncSoon);
  syncNow();
}

/** In four parts, so it is easier to type. */
export const codeText = (code: string) => code.match(/.{5}/g)?.join('-') ?? '';

/** The code as it was typed or came with a link, or nothing when it is not one. */
export function readCode(typed: string) {
  const code = typed.toUpperCase().replace(/O/g, '0').replace(/[IL]/g, '1').replace(/[^0-9A-Z]/g, '');
  return code.length === LENGTH && [...code].every((sign) => SIGNS.includes(sign)) ? code : '';
}

/** With a new code. */
export function turnOn() {
  begin(Array.from(getRandomBytes(LENGTH), (part) => SIGNS[part % SIGNS.length]).join(''), true);
  syncNow();
}

/** With the code of another device. */
export async function join(typed: string) {
  const code = readCode(typed);
  if (!code) {
    deviceSync.set({ joined: 'wrong' });
    return;
  }
  begin(code, false);
  deviceSync.set({ joining: true });
  await send();
  const { state, deleted, code: now } = deviceSync.get();
  const done = now === code && state === 'done';
  if (!done) turnOff();
  deviceSync.set({ joining: false, joined: done ? 'done' : state === 'offline' ? 'offline' : deleted ? 'unknown' : 'refused' });
}

/** Only here. The other devices go on, and what they have read stays in the numbers. */
export const turnOff = () => end(false);

/** From the server, so it ends on all devices. False without internet. */
export async function deleteEverywhere() {
  const { status } = await ask('DELETE', deviceSync.get().code);
  if (status !== 204) return false;
  turnOff();
  return true;
}

/** Now. */
export function syncNow() {
  const { code, state } = deviceSync.get();
  if (!code) return;
  if (state === 'working') again = true;
  else void send();
}

/** In a moment, together with what else changes until then. */
export const syncSoon = () => wait(MOMENT);

/** A page is opened that shows what the other devices may have changed in the meantime. */
export function refreshSync() {
  if (Date.now() - deviceSync.get().last > OLD) syncNow();
}

/** Before the app rests: sends what was not sent yet. */
export function finishSync() {
  if (timer) syncNow();
}

function wait(time: number) {
  if (!deviceSync.get().code || (timer && due <= Date.now() + time)) return;
  clearTimeout(timer);
  due = Date.now() + time;
  timer = setTimeout(() => {
    timer = undefined;
    syncNow();
  }, time);
}

function begin(code: string, start: boolean) {
  const device = deviceSync.get().device || Array.from(getRandomBytes(8), (part) => part.toString(16).padStart(2, '0')).join('');
  version = 0;
  deviceSync.set({ state: 'done', deleted: false, joined: '' });
  save({ code, device, start, sent: '', last: 0 });
}

function end(deleted: boolean) {
  clearTimeout(timer);
  timer = undefined;
  deviceSync.set({ state: 'done', deleted });
  save({ code: '' });
}

async function send() {
  clearTimeout(timer);
  timer = undefined;
  deviceSync.set({ state: 'working' });
  do {
    again = false;
    turnDay();
    const { code, device, start, sent } = deviceSync.get();
    const today = dayKey();
    const days = Object.fromEntries(Object.entries(readingLog.get().days).filter(([day]) => day >= sent));
    const { status, answer } = await ask('POST', code, { device, version, start, days, duas: duaShare(), values: { ...sharedStamps(), plan: planStamp() } });
    if (deviceSync.get().code !== code) {
      // It was turned off in the meantime.
      deviceSync.set({ state: 'done' });
      return;
    }
    if (status === 404) {
      end(true);
      return;
    }
    if (status !== 200 || !answer) {
      deviceSync.set({ state: status === 0 ? 'offline' : 'refused' });
      wait(AFTER_TROUBLE);
      return;
    }
    version = answer.version;
    save({ start: false, sent: today, last: Date.now() });
    if (answer.others) {
      setOthers(answer.others);
      takeStamps(answer.values ?? {});
      // When the plan has to wait, everything is answered again the next time.
      if (!takeDuas(answer.values?.plan, answer.duas ?? [])) version = 0;
      followPlace();
    }
  } while (again);
  deviceSync.set({ state: 'done' });
}

function save(change: Partial<Saved>) {
  deviceSync.set(change);
  const { code, device, start, sent, last } = deviceSync.get();
  localStorage.setItem(KEY, JSON.stringify({ code, device, start, sent, last }));
}

type Answer = { version: number; others?: Days; duas?: DuaShare[]; values?: Record<string, Stamp> };

/** What the server says, or the status 0 when it cannot be reached. */
async function ask(method: 'POST' | 'DELETE', code: string, question?: object): Promise<{ status: number; answer?: Answer }> {
  const stop = new AbortController();
  const limit = setTimeout(() => stop.abort(), 15_000);
  try {
    const response = await fetch(`${hosting.sync}v1/reading`, {
      method,
      headers: { Authorization: `Bearer ${code}`, 'Content-Type': 'application/json' },
      body: question && JSON.stringify(question),
      signal: stop.signal,
    });
    return { status: response.status, answer: response.status === 200 ? ((await response.json()) as Answer) : undefined };
  } catch {
    return { status: 0 };
  } finally {
    clearTimeout(limit);
  }
}
