import { kosovoDate, ofPrayer, prayerName, prayersFor, zoneOffset, type PrayerId } from '@shared/prayer';

import type { IconName } from '@/components/icon';
import type { Settings } from '@/hooks/use-settings';
import { findDua } from '@/duas/duas';
import { textsFor } from '@/texts';

/** What decides the time of a moment. The numbers are the ones of the Windows app, which reads the same plan. */
export const TIME = { clock: 0, prayer: 1, everyPrayer: 2 } as const;

export type Entry = {
  id: string;
  /** How many times a day it is said there. */
  times: number;
};

/** A part of the day with its duas, like "Before sleep". */
export type Moment = {
  id: string;
  /** Only when the user gave it one. */
  name: string | null;
  time: number;
  /** The place of the prayer in PRAYERS. */
  prayer: number;
  /** The clock as minutes since midnight, or the minutes after the prayer. Before it they are negative. */
  minutes: number;
  /** A notification when it comes. */
  remind: boolean;
  duas: Entry[];
};

export const PRAYERS: PrayerId[] = ['sabahu', 'dreka', 'ikindia', 'akshami', 'jacia'];
export const MOST_TIMES = 10;
export const DAY_MINUTES = 24 * 60;
export const FARTHEST = 180; // minutes from a prayer

const MINUTE = 60_000;
const DAY = 86_400_000;

const between = (value: number, least: number, most: number) => Math.max(least, Math.min(most, value));

/** The plan that comes with the app. */
export function usualMoments(): Moment[] {
  const make = (id: string, time: number, minutes: number, times: number, duas: string[], prayer = 0): Moment => ({ id, name: null, time, prayer, minutes, remind: false, duas: duas.map((dua) => ({ id: dua, times })) });
  return [
    make('waking', TIME.prayer, -30, 1, ['waking-up']),
    make('fajr', TIME.prayer, 0, 1, ['morning-dominion', 'sayyid-al-istighfar']),
    make('leaving', TIME.clock, 7 * 60 + 30, 1, ['leaving-home']),
    make('prayer', TIME.everyPrayer, 10, 5, ['after-salam', 'after-every-fard', 'tasbih-after-prayer']),
    make('dhikr', TIME.clock, 14 * 60, 1, ['two-light-phrases', 'la-hawla']),
    make('salawat', TIME.clock, 15 * 60, 1, ['salawat-ibrahimiyya']),
    make('home', TIME.clock, 16 * 60, 1, ['entering-home']),
    make('evening', TIME.prayer, 15, 1, ['evening-dominion', 'evening-protection'], 3),
    make('sleep', TIME.clock, 22 * 60 + 30, 1, ['ayat-al-kursi', 'three-quls', 'going-to-sleep']),
  ];
}

/** Only what this version can use, for example when the plan comes from another device. */
export function repairMoments(value: unknown): Moment[] | null {
  if (!Array.isArray(value)) return null;
  const seen = new Set<string>();
  return (value as Partial<Moment>[]).flatMap((moment) => {
    if (!moment || typeof moment.id !== 'string' || !/^[\w-]{1,40}$/.test(moment.id) || seen.has(moment.id)) return [];
    const { time = 0, prayer = 0, minutes = 0 } = moment;
    if (![0, 1, 2].includes(time) || !PRAYERS[prayer] || !Number.isFinite(minutes)) return [];
    seen.add(moment.id);
    const duas = (Array.isArray(moment.duas) ? moment.duas : [])
      .filter((entry, index, all) => findDua(entry?.id) && all.findIndex((other) => other?.id === entry.id) === index)
      .map(({ id, times }) => ({ id, times: between(Math.round(times) || 1, 1, MOST_TIMES) }));
    return [{ id: moment.id, name: moment.name || null, time, prayer, minutes: inRange(time, minutes), remind: moment.remind === true, duas }];
  });
}

export const inRange = (time: number, minutes: number) => (time === TIME.clock ? ((minutes % DAY_MINUTES) + DAY_MINUTES) % DAY_MINUTES : between(minutes, -FARTHEST, FARTHEST));

/** How many times a day something new in it is said. */
export const usualTimes = ({ time }: Moment) => (time === TIME.everyPrayer ? 5 : 1);

const ICONS: Record<string, IconName> = { waking: 'lindja', fajr: 'sabahu', leaving: 'door', prayer: 'mosque', dhikr: 'nata', salawat: 'heart', home: 'home', evening: 'akshami', sleep: 'bed' };

export const iconOf = ({ id }: Moment): IconName => ICONS[id] ?? 'clock';

export const nameOf = (moment: Moment, settings: Settings) => moment.name ?? usualName(moment, settings);

export function usualName({ id }: Moment, settings: Settings) {
  const { say } = textsFor(settings);
  const names: Record<string, string> = {
    waking: say('Kur zgjohesh', 'Waking up'),
    fajr: prayerName('sabahu', settings),
    leaving: say('Kur del nga shtëpia', 'Leaving the house'),
    prayer: say('Pas namazit', 'After the prayer'),
    dhikr: say('Dhikër', 'Dhikr'),
    salawat: say('Salavate', 'Salawat'),
    home: say('Kur kthehesh në shtëpi', 'Coming home'),
    evening: say('Mbrëmja', 'Evening'),
    sleep: say('Para gjumit', 'Before sleep'),
  };
  return names[id] ?? say('Moment i ri', 'New moment');
}

/** "30 min before Fajr", or nothing when it has a clock time of its own. */
export function relationOf({ time, prayer, minutes }: Moment, settings: Settings) {
  if (time === TIME.clock) return '';
  const { say } = textsFor(settings);
  const every = time === TIME.everyPrayer;
  const albanian = every ? 'çdo namazi' : ofPrayer(PRAYERS[prayer], settings);
  const english = every ? 'every prayer' : prayerName(PRAYERS[prayer], settings);
  const distance = Math.abs(minutes);
  if (minutes === 0) return every ? say('Me çdo namaz', 'With every prayer') : say(`Kur hyn koha e ${albanian}`, `When ${english} begins`);
  return minutes < 0 ? say(`${distance} min para ${albanian}`, `${distance} min before ${english}`) : say(`${distance} min pas ${albanian}`, `${distance} min after ${english}`);
}

/** The clock in Kosovo and the prayers of one day, to know which moment it is. */
export type DuaClock = { now: number; prayers: number[] };

export const minuteOf = (at: number) => Math.floor((kosovoDate(at).getTime() % DAY) / MINUTE);

export const clockOf = (now: number, city: string, shift = 0): DuaClock => ({ now: minuteOf(now), prayers: prayersFor(now, city, shift).map(({ at }) => minuteOf(at)) });

/** The moment of a clock time in Kosovo, some days from now. */
export function atMinute(now: number, shift: number, minutes: number) {
  const local = kosovoDate(now).getTime();
  const wanted = local - (local % DAY) + shift * DAY + minutes * MINUTE;
  return wanted - zoneOffset(wanted - 90 * MINUTE);
}

export const minutesText = (minutes: number) => `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`;

/** Every time it comes in a day, in minutes since midnight. */
export function timesOf({ time, prayer, minutes }: Moment, { prayers }: DuaClock) {
  const near = (value: number) => between(value + minutes, 0, DAY_MINUTES - 1);
  return time === TIME.clock ? [minutes] : time === TIME.prayer ? [near(prayers[prayer])] : prayers.map(near);
}

/** When it comes. A moment of every prayer stands in the middle of the day, by its second one. */
const timeOf = (moment: Moment, clock: DuaClock) => timesOf(moment, clock)[moment.time === TIME.everyPrayer ? 1 : 0];

export const timeText = (moment: Moment, clock: DuaClock, settings: Settings) => (moment.time === TIME.everyPrayer ? relationOf(moment, settings) : minutesText(timeOf(moment, clock)));

export const inOrder = (moments: Moment[], clock: DuaClock) => [...moments].sort((a, b) => timeOf(a, clock) - timeOf(b, clock));

/** The one that came last, or the first of the day while none has come yet. Those without duas are passed over. */
export function currentOf(moments: Moment[], clock: DuaClock): Moment | undefined {
  const all = inOrder(moments.filter(({ duas }) => duas.length > 0), clock);
  let last: { moment: Moment; time: number } | undefined;
  for (const moment of all) for (const time of timesOf(moment, clock)) if (time <= clock.now && (!last || time >= last.time)) last = { moment, time };
  return last?.moment ?? all[0];
}

/** How much of it is due by now, from 0 to 1: after the third prayer it is 3/5. */
export function partDue(moment: Moment, clock: DuaClock) {
  const times = timesOf(moment, clock);
  return times.filter((time) => time <= clock.now).length / times.length;
}

/** When it comes the next time today, or nothing when it was here for the last time. */
export function nextOf(moment: Moment, clock: DuaClock): number | undefined {
  return timesOf(moment, clock).filter((time) => time > clock.now).sort((a, b) => a - b)[0];
}
