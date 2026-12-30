import 'expo-sqlite/localStorage/install';

import { dayKey } from '@/quran/reading-log';
import { findDua, type Dua } from '@/duas/duas';
import { currentOf, inOrder, inRange, nextOf, partDue, repairMoments, TIME, usualMoments, usualTimes, type DuaClock, type Entry, type Moment } from '@/duas/moments';
import type { Stamp } from '@/quran/reader-settings';
import { createStore, recall } from '@/store';

/** One day of the history: how many were said, of how many. */
export type DuaDay = { day: string; done: number; of: number };

/** What one device knows about the days: what was said on it today, and the days before. */
export type DuaShare = { day: string; done: Record<string, number>; run: number; runDay: string | null; days: DuaDay[] };

/** One dua at its place in the day. */
export type Spot = { moment: Moment; entry: Entry };

/**
 * The daily rundown: the moments the user chose, what was said today, and for how many days in a row everything was said.
 * Each day in Kosovo starts empty. With other devices in sync, what was said there counts too.
 */
export type Daily = {
  moments: Moment[];
  /** When the plan was made, in milliseconds since 1970, or 0 when it is the usual one. */
  planned: number;
  day: string;
  /** "moment/dua" and how many times today, on this phone. Below zero when something is taken back that was said elsewhere. */
  done: Record<string, number>;
  /** Days in a row, up to runDay. */
  run: number;
  runDay: string | null;
  /** Before today, the oldest first. */
  days: DuaDay[];
  others: DuaShare[];
};

const KEY = 'duas';
const DAYS_KEPT = 30;
const DAY = 86_400_000;

export const daily = createStore<Daily>(load());

let onShared = () => {};
let editing = false;
let waiting = false; // a newer plan came in the meantime

/** Called when something changed here that the other devices should have. */
export function whenDuasChange(listener: () => void) {
  onShared = listener;
}

const keyOf = (moment: Moment, entry: Entry) => `${moment.id}/${entry.id}`;
const before = (day: string) => new Date(Date.parse(day) - DAY).toISOString().slice(0, 10);
const sum = (values: number[]) => values.reduce((all, value) => all + value, 0);

// What was said

const saidElsewhere = ({ others, day }: Daily, key: string) => sum(others.filter((other) => other.day === day).map(({ done }) => done[key] ?? 0));

/** On all devices together. */
export function doneOf(value: Daily, moment: Moment, entry: Entry) {
  const key = keyOf(moment, entry);
  return Math.max(0, Math.min(entry.times, (value.done[key] ?? 0) + saidElsewhere(value, key)));
}

export const totalOf = ({ moments }: Daily) => sum(moments.flatMap(({ duas }) => duas.map(({ times }) => times)));
export const doneIn = (value: Daily, moment: Moment) => sum(moment.duas.map((entry) => doneOf(value, moment, entry)));
export const doneToday = (value: Daily) => sum(value.moments.map((moment) => doneIn(value, moment)));
export const isSaid = (value: Daily, { moment, entry }: Spot) => doneOf(value, moment, entry) >= entry.times;
export const isComplete = (value: Daily) => totalOf(value) > 0 && doneToday(value) >= totalOf(value);

const today = (value: Daily): DuaDay => ({ day: value.day, done: doneToday(value), of: totalOf(value) });

/** Days in a row up to a day, from the device that has seen the most of them. */
function runOf({ run, runDay, others }: Daily) {
  const all = [{ run, runDay }, ...others].map((item) => ({ run: item.run, day: item.runDay ?? '' }));
  return all.reduce((best, item) => (item.day > best.day || (item.day === best.day && item.run > best.run) ? item : best));
}

const rowBefore = (value: Daily, day: string) => (runOf(value).day === before(day) ? runOf(value).run : 0);

/** Today counts as soon as it is complete. Until then the days before it still stand. */
export const streakOf = (value: Daily) => rowBefore(value, value.day) + (isComplete(value) ? 1 : 0);

/** The last seven days with today at the end. Days without the app are empty. */
export function weekOf(value: Daily): DuaDay[] {
  const all = [...value.days, ...value.others.flatMap(({ days }) => days)];
  return Array.from({ length: 7 }, (_, index) => {
    if (index === 6) return today(value);
    const day = new Date(Date.parse(value.day) - (6 - index) * DAY).toISOString().slice(0, 10);
    const known = all.filter((item) => item.day === day).sort((a, b) => shareOf(b) - shareOf(a));
    return known[0] ?? { day, done: 0, of: 0 };
  });
}

export const shareOf = ({ done, of }: DuaDay) => (of <= 0 ? 0 : Math.max(0, Math.min(1, done / of)));

/**
 * What can be said now: the moment it is, then what was missed earlier today. After the third prayer
 * a dua of every prayer is only due three times.
 */
export function dueNow(value: Daily, clock: DuaClock): Spot[] {
  const now = currentOf(value.moments, clock);
  const order = inOrder(value.moments, clock);
  return [...order.filter((moment) => moment === now), ...order.filter((moment) => moment !== now)].flatMap((moment) =>
    moment.duas.filter((entry) => doneOf(value, moment, entry) < Math.ceil(entry.times * partDue(moment, clock))).map((entry) => ({ moment, entry })),
  );
}

/** The next moment that still has something to say. */
export function upcoming(value: Daily, clock: DuaClock) {
  return value.moments
    .filter((moment) => moment.duas.some((entry) => !isSaid(value, { moment, entry })))
    .map((moment) => ({ moment, at: nextOf(moment, clock) }))
    .filter((item): item is { moment: Moment; at: number } => item.at !== undefined)
    .sort((a, b) => a.at - b.at)[0];
}

/** What comes after this one: first the others of its moment, then whatever else is due, on from here through the day. */
export function nextSpot(value: Daily, clock: DuaClock, { moment, entry }: Spot): Spot | undefined {
  const round = doneOf(value, moment, entry);
  const place = moment.duas.findIndex(({ id }) => id === entry.id);
  const next = [...moment.duas.slice(place + 1), ...moment.duas.slice(0, Math.max(0, place))].find((other) => doneOf(value, moment, other) < Math.min(round, other.times));
  if (next) return { moment, entry: next };
  const order = inOrder(value.moments, clock);
  const from = order.indexOf(moment);
  const far = (spot: Spot) => (order.indexOf(spot.moment) - from + order.length) % order.length;
  return dueNow(value, clock)
    .filter((spot) => spot.moment !== moment)
    .sort((a, b) => far(a) - far(b))[0];
}

/** One more time, or with -1 one time less. */
export function sayDua(moment: Moment, entry: Entry, more = 1) {
  turnDay();
  const value = daily.get();
  const times = Math.max(0, Math.min(entry.times, doneOf(value, moment, entry) + more));
  daily.set({ done: withTimes(value, keyOf(moment, entry), times) });
  save();
}

/** So many times on all devices together. */
function withTimes(value: Daily, key: string, times: number) {
  const own = times - saidElsewhere(value, key);
  const { [key]: _, ...rest } = value.done;
  return own === 0 ? rest : { ...rest, [key]: own };
}

/** Starts a new day when it is one, and puts the last one into the history. */
export function turnDay() {
  const value = daily.get();
  const day = dayKey();
  if (day === value.day) return;
  const last = today(value);
  const complete = isComplete(value);
  daily.set({
    day,
    done: {},
    days: [...value.days.filter((item) => item.day !== last.day), last].slice(-DAYS_KEPT),
    ...(complete && { run: rowBefore(value, last.day) + 1, runDay: last.day }),
  });
  write();
}

// The plan

export const momentWith = ({ moments }: Daily, dua: Dua) => moments.find(({ duas }) => duas.some(({ id }) => id === dua.id));

/** Puts it where it belongs, or else in the first moment there is. */
export function addDua(dua: Dua) {
  const { moments } = daily.get();
  const usual = usualMoments();
  const place = usual.find(({ duas }) => duas.some(({ id }) => id === dua.id))?.id ?? HOMES[dua.category] ?? 'leaving';
  const home = moments.find(({ id }) => id === place) ?? moments[0];
  if (home) changeMoment(home.id, { duas: [...home.duas, { id: dua.id, times: usualTimes(home) }] });
  else keepPlan(usual.filter(({ id }) => id === place).map((moment) => ({ ...moment, duas: [{ id: dua.id, times: usualTimes(moment) }] })));
}

const HOMES: Record<string, string> = { morning: 'fajr', night: 'evening', prayer: 'prayer', sleep: 'sleep', dhikr: 'dhikr', hardship: 'dhikr', quran: 'dhikr' };

/** Takes it out of every moment. */
export const removeDua = (dua: Dua) => keepPlan(daily.get().moments.map((moment) => ({ ...moment, duas: moment.duas.filter(({ id }) => id !== dua.id) })));

/** A new one at this time of the day. Answers with its id. */
export function addMoment(minutes: number) {
  const id = Math.random().toString(36).slice(2, 10).padEnd(8, '0');
  keepPlan([...daily.get().moments, { id, name: null, time: TIME.clock, prayer: 0, minutes, remind: false, duas: [] }]);
  return id;
}

export const removeMoment = (id: string) => keepPlan(daily.get().moments.filter((moment) => moment.id !== id));

export const changeMoment = (id: string, change: Partial<Moment>) =>
  keepPlan(
    daily.get().moments.map((moment) => {
      if (moment.id !== id) return moment;
      const next = { ...moment, ...change };
      return { ...next, minutes: inRange(next.time, next.minutes) };
    }),
  );

/** Back to the plan it came with. What was said today stays where it still fits. */
export const resetPlan = () => keepPlan(usualMoments());

/** While the plan is open to be changed, another one may not come in between. It is asked for again afterwards. */
export function setEditing(value: boolean) {
  const missed = editing && !value && waiting;
  editing = value;
  waiting = false;
  if (missed) onShared();
}

function keepPlan(moments: Moment[]) {
  daily.set({ moments, planned: Date.now() });
  save();
}

// The other devices

/** The plan as it is sent. */
export const planStamp = (): Stamp => ({ value: JSON.stringify(daily.get().moments), at: daily.get().planned });

/** What this phone knows, for the others. */
export function duaShare(): DuaShare {
  const { day, done, run, runDay, days } = daily.get();
  return { day, done, run, runDay, days };
}

/** What the other devices have said, and their plan when it is newer. False when the plan has to wait. */
export function takeDuas(plan: Stamp | undefined, others: DuaShare[]) {
  const newer = plan && plan.at > daily.get().planned ? parsePlan(plan.value) : null;
  daily.set({ others: repairShares(others), ...(newer && !editing && { moments: newer, planned: plan!.at }) });
  write();
  waiting = newer !== null && editing;
  return !waiting;
}

function parsePlan(text: string) {
  try {
    return repairMoments(JSON.parse(text));
  } catch {
    return null;
  }
}

function repairShares(shares: unknown): DuaShare[] {
  if (!Array.isArray(shares)) return [];
  return (shares as Partial<DuaShare>[]).filter(Boolean).map(({ day = '', done, run = 0, runDay = null, days }) => ({ day, done: done ?? {}, run, runDay, days: days ?? [] }));
}

function save() {
  write();
  onShared();
}

const write = () => localStorage.setItem(KEY, JSON.stringify(daily.get()));

function load(): Daily {
  const saved = recall<Daily>(KEY, { moments: usualMoments(), planned: 0, day: dayKey(), done: {}, run: 0, runDay: null, days: [], others: [] });
  return { ...saved, moments: repairMoments(saved.moments) ?? usualMoments(), others: repairShares(saved.others) };
}

/** The dua of an entry. Entries without one are taken out when the plan is read. */
export const duaOf = ({ id }: Entry) => findDua(id)!;
