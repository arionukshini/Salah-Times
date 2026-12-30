import 'expo-sqlite/localStorage/install';

import { kosovoDate } from '@shared/prayer';

import { endsPage, type Verse } from '@/quran/verses';
import { hasanatOf } from '@/quran/words';
import { createStore, recall } from '@/store';

/** What was read on one day, or on many of them together. */
export type ReadingDay = {
  verses: number;
  hasanat: number;
  seconds: number;
  pages: number;
  /** It was reached, with the goal of that day. */
  goal: boolean;
};

export type Days = Record<string, ReadingDay | undefined>;

const KEY = 'reading';
const DAY = 86_400_000;
const NOTHING: ReadingDay = { verses: 0, hasanat: 0, seconds: 0, pages: 0, goal: false };

/** Read on this phone, and on the devices it is in sync with. */
export const readingLog = createStore<{ days: Days; others: Days }>(recall(KEY, { days: {}, others: {} }));

let counted = { day: '', verses: new Set<number>() }; // today. Going back and forth does not count a verse again
let onRead = () => {};

/** Called when there is something new to send to the other devices. */
export function whenRead(listener: () => void) {
  onRead = listener;
}

/** "2026-12-28", the day in Kosovo, like everywhere in the app. */
export const dayKey = (shift = 0) => new Date(kosovoDate(Date.now()).getTime() + shift * DAY).toISOString().slice(0, 10);

/** How many days ago the week began. */
export const sinceMonday = () => (kosovoDate(Date.now()).getUTCDay() + 6) % 7;

type Log = { days: Days; others: Days };

/** One day on all devices together. */
export const readOn = ({ days, others }: Log, day: string) => add(days[day] ?? NOTHING, others[day]);

/** Everything since that day. */
export function readSince({ days, others }: Log, first: string) {
  let sum = NOTHING;
  for (const part of [days, others]) for (const day of Object.keys(part)) if (day >= first) sum = add(sum, part[day]);
  return sum;
}

export const wasRead = (log: Log, day: string) => readOn(log, day).verses > 0;

/** Days in a row on which something was read. Today still has time, so it does not end them. */
export function streakOf(log: Log) {
  let count = wasRead(log, dayKey()) ? 1 : 0;
  for (let shift = -1; wasRead(log, dayKey(shift)); shift--) count++;
  return count;
}

/** False when it was counted today already. */
export function countVerse(verse: Verse, goal: number) {
  const day = dayKey();
  if (counted.day !== day) counted = { day, verses: new Set() };
  if (counted.verses.has(verse.index)) return false;
  counted.verses.add(verse.index);
  const own = readingLog.get().days[day] ?? NOTHING;
  change({ verses: own.verses + 1, hasanat: own.hasanat + hasanatOf(verse), pages: own.pages + (endsPage(verse) ? 1 : 0) });
  checkGoal(goal);
  saveLog();
  return true;
}

export const countSeconds = (seconds: number) => change({ seconds: (readingLog.get().days[dayKey()]?.seconds ?? 0) + seconds });

/** Also when a smaller goal was chosen in the meantime. */
export function checkGoal(goal: number) {
  const today = readOn(readingLog.get(), dayKey());
  if (today.verses >= goal && !today.goal) change({ goal: true });
}

export function saveLog() {
  write();
  onRead();
}

/** What the other devices have read by now. */
export function setOthers(others: Days) {
  readingLog.set({ others });
  write();
}

function change(part: Partial<ReadingDay>) {
  const { days } = readingLog.get();
  const day = dayKey();
  readingLog.set({ days: { ...days, [day]: { ...NOTHING, ...days[day], ...part } } });
}

const write = () => localStorage.setItem(KEY, JSON.stringify(readingLog.get()));

function add(day: ReadingDay, other: ReadingDay | undefined): ReadingDay {
  if (!other) return day;
  return {
    verses: day.verses + other.verses,
    hasanat: day.hasanat + other.hasanat,
    seconds: day.seconds + other.seconds,
    pages: day.pages + other.pages,
    goal: day.goal || other.goal,
  };
}
