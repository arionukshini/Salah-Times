import { clock, clockIn, nightPrayerAt, ofPrayer, prayerName, prayersFor, sunriseAt } from '@shared/prayer';

import { doneOf, duaOf, type Daily } from '@/duas/daily';
import { atMinute, clockOf, nameOf, timesOf } from '@/duas/moments';
import { wantsTimes, type Settings } from '@/hooks/use-settings';
import { textsFor } from '@/texts';

export type Reminder = { at: number; title: string; body: string };

const MINUTE = 60_000;
const DAY = 86_400_000;

/** The next reminders, at most `limit`. The last one asks to open the app, which plans the next ones. */
export function planReminders(now: number, settings: Settings, daily: Daily, limit: number): Reminder[] {
  const reminders: Reminder[] = [];
  if (!wantsTimes(settings) && !daily.moments.some(({ remind, duas }) => remind && duas.length > 0)) return reminders;
  const { say } = textsFor(settings);
  const { beforeMinutes } = settings;

  for (let day = 0; reminders.length < limit; day++) {
    for (const prayer of prayersFor(now, settings.city, day, settings)) {
      const place = clockIn(prayer.at, settings.city);
      if (settings.notifyBefore) {
        reminders.push({
          at: prayer.at - beforeMinutes * MINUTE,
          title: say(`${prayer.name} pas ${beforeMinutes} minutash`, `${prayer.name} in ${beforeMinutes} minutes`),
          body: say('Koha hyn në ', 'The time begins at ') + place,
        });
      }
      if (settings.notifyAtTime) {
        const title = say(`Hyri koha e ${ofPrayer(prayer.id, settings)}`, `It is time for ${prayer.name}`);
        reminders.push({ at: prayer.at, title, body: place });
      }
    }
    // After midnight it is still the night of the day before.
    if (day === 0) reminders.push(...sunAndNight(now, settings, -1));
    reminders.push(...sunAndNight(now, settings, day));
    reminders.push(...duaReminders(now, settings, daily, day));
    // Times that already passed today do not count.
    if (day === 0) reminders.splice(0, reminders.length, ...reminders.filter(({ at }) => at > now));
    if (day > limit) break;
  }

  const planned = reminders.sort((a, b) => a.at - b.at).slice(0, limit - 1);
  const last = planned[planned.length - 1];
  if (last && last.at - now > DAY) {
    planned.push({
      at: last.at + 30 * MINUTE,
      title: say('Hape Salah Times', 'Open Salah Times'),
      body: say('Që njoftimet të vazhdojnë edhe ditët në vijim.', 'So that the notifications go on in the next days too.'),
    });
  }
  return planned;
}

/** The sunrise of a day, and the last third of the night that follows it. */
function sunAndNight(now: number, settings: Settings, day: number): Reminder[] {
  const { say } = textsFor(settings);
  const { city } = settings;
  const sunrise = sunriseAt(now, city, day);
  const night = nightPrayerAt(now, city, day);
  return [
    ...(settings.notifySunrise
      ? [
          {
            at: sunrise,
            title: say('Lindi dielli', 'The sun has risen'),
            body: say(`Mbaroi koha e ${ofPrayer('sabahu', settings)}. Duha fillon në ${clock(sunrise + 15 * MINUTE)}.`, `The time of ${prayerName('sabahu', settings)} is over. Duha begins at ${clock(sunrise + 15 * MINUTE)}.`),
          },
        ]
      : []),
    ...(settings.notifyNight
      ? [
          {
            at: night,
            title: say('Koha e namazit të natës', 'Time for the night prayer'),
            body: say(`Filloi e treta e fundit e natës, ${clock(night)}. ${prayerName('sabahu', settings)} hyn në ${clock(prayersFor(now, city, day + 1)[0].at)}.`, `The last third of the night began at ${clock(night)}. ${prayerName('sabahu', settings)} is at ${clock(prayersFor(now, city, day + 1)[0].at)}.`),
          },
        ]
      : []),
  ];
}

/** The moments with a bell, when something in them was not said yet. On the days to come that is everything. */
function duaReminders(now: number, settings: Settings, daily: Daily, day: number): Reminder[] {
  const clock = clockOf(now, settings.city, day);
  return daily.moments
    .filter(({ remind }) => remind)
    .flatMap((moment) =>
      timesOf(moment, clock).flatMap((time, index, all) => {
        const left = moment.duas.filter((entry) => (day === 0 ? doneOf(daily, moment, entry) : 0) < Math.ceil((entry.times * (index + 1)) / all.length));
        if (left.length === 0) return [];
        const names = left.slice(0, 3).map((entry) => (settings.englishText ? duaOf(entry).english : duaOf(entry).name));
        return [{ at: atMinute(now, day, time), title: nameOf(moment, settings), body: names.join(', ') + (left.length > 3 ? '…' : '') }];
      }),
    );
}
