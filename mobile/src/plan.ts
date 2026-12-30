import { clockIn, ofPrayer, prayersFor } from '@shared/prayer';

import { doneOf, duaOf, type Daily } from '@/duas/daily';
import { atMinute, clockOf, nameOf, timesOf } from '@/duas/moments';
import type { Settings } from '@/hooks/use-settings';
import { textsFor } from '@/texts';

export type Reminder = { at: number; title: string; body: string };

const MINUTE = 60_000;
const DAY = 86_400_000;

/** The next reminders, at most `limit`. The last one asks to open the app, which plans the next ones. */
export function planReminders(now: number, settings: Settings, daily: Daily, limit: number): Reminder[] {
  const reminders: Reminder[] = [];
  if (!settings.notifyAtTime && !settings.notifyBefore && !daily.moments.some(({ remind, duas }) => remind && duas.length > 0)) return reminders;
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
