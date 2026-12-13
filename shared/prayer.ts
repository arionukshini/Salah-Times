// Prayer times for Kosovo. Used by the Windows UI and the iOS app.
import table from './data/prayer-times.json';

const MINUTE = 60_000;
const DAY = 86_400_000;

// Minutes compared to the base Takvimi timetable (Takvimi 2026, page 6).
export const CITIES = [
  { name: 'Default', offset: 0 },
  { name: 'Prishtina', offset: -1 },
  { name: 'Ferizaj', offset: -1 },
  { name: 'Gjilani', offset: -1 },
  { name: 'Presheva', offset: -2 },
  { name: 'Podujeva', offset: -1 },
  { name: 'Sharri', offset: 2 },
  { name: 'Vushtrria', offset: -1 },
] as const;

export const DEFAULT_CITY = 'Default';

export function offsetText(offset: number) {
  return `${offset > 0 ? '+' : offset < 0 ? '−' : ''}${Math.abs(offset)} min`;
}

export type PrayerId = 'sabahu' | 'dreka' | 'ikindia' | 'akshami' | 'jacia';
export type ExtraId = 'lindja' | 'duha' | 'treta' | 'mesnata' | 'nata';

export type Prayer = { id: PrayerId; name: string; at: number };
export type Extra = { id: ExtraId; name: string; note: string; from: number; to?: number };

const PRAYERS: { id: PrayerId; name: string }[] = [
  { id: 'sabahu', name: 'Sabahu' },
  { id: 'dreka', name: 'Dreka' },
  { id: 'ikindia', name: 'Ikindia' },
  { id: 'akshami', name: 'Akshami' },
  { id: 'jacia', name: 'Jacia' },
];

/** Last Sunday of a month, as the day of the month. */
function lastSunday(year: number, month: number) {
  const last = new Date(Date.UTC(year, month + 1, 0));
  return last.getUTCDate() - last.getUTCDay();
}

/** Kosovo's distance from UTC at a moment: one hour, or two in summer. */
export function zoneOffset(at: number) {
  const year = new Date(at).getUTCFullYear();
  const start = Date.UTC(year, 2, lastSunday(year, 2), 1);
  const end = Date.UTC(year, 9, lastSunday(year, 9), 1);
  return at >= start && at < end ? 120 * MINUTE : 60 * MINUTE;
}

/** The moment as a Date whose UTC fields read as the clock in Kosovo. */
export function kosovoDate(at: number) {
  return new Date(at + zoneOffset(at));
}

export function clock(at: number) {
  return kosovoDate(at).toISOString().slice(11, 16);
}

/** "11:34, Ferizaj". Default is the plain timetable, so there is no city to name. */
export function clockIn(at: number, city: string) {
  return city === DEFAULT_CITY ? clock(at) : `${clock(at)}, ${city}`;
}

/** Midnight UTC of the calendar day it is in Kosovo, moved by `shift` days. */
function dayStart(at: number, shift: number) {
  const local = at + zoneOffset(at);
  return local - (((local % DAY) + DAY) % DAY) + shift * DAY;
}

function readDay(now: number, shift: number, city: string) {
  const start = dayStart(now, shift);
  const key = new Date(start).toISOString().slice(5, 10);
  const row = (table as unknown as Record<string, number[]>)[key];
  const offset = CITIES.find((item) => item.name === city)?.offset ?? CITIES[0].offset;
  // The table holds winter time (UTC+1), so one hour earlier is UTC.
  const [imsaku, lindja, dreka, ikindia, akshami, jacia] = row.map((m) => start + (m - 60 + offset) * MINUTE);
  return { sabahu: imsaku + 20 * MINUTE, lindja, dreka, ikindia, akshami, jacia };
}

export function prayersFor(now: number, city: string, shift = 0): Prayer[] {
  const day = readDay(now, shift, city);
  return PRAYERS.map((prayer) => ({ ...prayer, at: day[prayer.id] }));
}

export function extrasFor(now: number, city: string): Extra[] {
  const day = readDay(now, 0, city);
  const { akshami, sabahu } = nightFor(now, city);
  const night = sabahu - akshami;
  return [
    { id: 'lindja', name: 'Lindja e diellit', note: 'Mbaron koha e sabahut', from: day.lindja },
    { id: 'duha', name: 'Duha', note: '15 min pas lindjes, deri 10 min para drekës', from: day.lindja + 15 * MINUTE, to: day.dreka - 10 * MINUTE },
    { id: 'treta', name: '1/3 e natës', note: 'Mbaron e treta e parë e natës', from: akshami + night / 3 },
    { id: 'mesnata', name: 'Mesi i natës', note: 'Gjysma mes akshamit dhe sabahut', from: akshami + night / 2 },
    { id: 'nata', name: 'Namazi i natës', note: 'Fillon e treta e fundit e natës', from: akshami + (night * 2) / 3 },
  ];
}

/** Akshami to sabahu: the night we are in, also after midnight, or else the coming one. */
export function nightFor(now: number, city: string) {
  const evening = now < readDay(now, 0, city).sabahu ? -1 : 0;
  return { akshami: readDay(now, evening, city).akshami, sabahu: readDay(now, evening + 1, city).sabahu };
}

/**
 * The prayer whose time it is now and the one that comes next. From sunrise to dreka it is
 * not the time of any prayer, so there is no current one.
 */
export function around(now: number, city: string) {
  const all = [-1, 0, 1].flatMap((shift) => prayersFor(now, city, shift));
  const index = all.findIndex((prayer) => prayer.at > now);
  const last = all[index - 1];
  const over = last.id === 'sabahu' && now >= readDay(now, 0, city).lindja;
  return { current: over ? undefined : last, next: all[index] };
}

export function countdown(ms: number) {
  const total = Math.max(0, Math.ceil(ms / 1000));
  return [Math.floor(total / 3600), Math.floor(total / 60) % 60, total % 60]
    .map((part) => String(part).padStart(2, '0')) as [string, string, string];
}

const WEEKDAYS = ['E diel', 'E hënë', 'E martë', 'E mërkurë', 'E enjte', 'E premte', 'E shtunë'];
const MONTHS = ['janar', 'shkurt', 'mars', 'prill', 'maj', 'qershor', 'korrik', 'gusht', 'shtator', 'tetor', 'nëntor', 'dhjetor'];

export function dateLabel(now: number) {
  const date = kosovoDate(now);
  return `${WEEKDAYS[date.getUTCDay()]}, ${date.getUTCDate()} ${MONTHS[date.getUTCMonth()]} ${date.getUTCFullYear()}`;
}
