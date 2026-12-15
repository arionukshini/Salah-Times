import { clockIn, ofPrayer, prayersFor } from '@shared/prayer';

import type { Settings } from '@/hooks/use-settings';
import { textsFor } from '@/texts';

export type Reminder = { at: number; title: string; body: string };

const MINUTE = 60_000;
const DAY = 86_400_000;

/** The next reminders, at most `limit`. The last one asks to open the app, which plans the next ones. */
export function planReminders(now: number, settings: Settings, limit: number): Reminder[] {
  const reminders: Reminder[] = [];
  if (!settings.notifyAtTime && !settings.notifyBefore) return reminders;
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
    // Times that already passed today do not count.
    while (reminders.length > 0 && reminders[0].at <= now) reminders.shift();
    if (day > limit) break;
  }

  const planned = reminders.sort((a, b) => a.at - b.at).slice(0, limit - 1);
  const last = planned[planned.length - 1];
  if (last && last.at - now > DAY) {
    planned.push({
      at: last.at + 30 * MINUTE,
      title: say('Hape Salah Times', 'Open Salah Times'),
      body: say('Që njoftimet e namazit të vazhdojnë edhe ditët në vijim.', 'So that the prayer notifications go on in the next days too.'),
    });
  }
  return planned;
}
