import { clock, prayersFor, type PrayerId } from '@shared/prayer';

import type { Settings } from '@/hooks/use-settings';

export type Reminder = { at: number; title: string; body: string };

const MINUTE = 60_000;
const DAY = 86_400_000;

const OF_PRAYER: Record<PrayerId, string> = {
  sabahu: 'sabahut',
  dreka: 'drekës',
  ikindia: 'ikindisë',
  akshami: 'akshamit',
  jacia: 'jacisë',
};

/** The next reminders, at most `limit`. The last one asks to open the app, which plans the next ones. */
export function planReminders(now: number, settings: Settings, limit: number): Reminder[] {
  const reminders: Reminder[] = [];
  if (!settings.notifyAtTime && !settings.notifyBefore) return reminders;

  for (let day = 0; reminders.length < limit; day++) {
    for (const prayer of prayersFor(now, settings.city, day)) {
      const place = `${clock(prayer.at)}, ${settings.city}`;
      if (settings.notifyBefore) {
        reminders.push({
          at: prayer.at - settings.beforeMinutes * MINUTE,
          title: `${prayer.name} pas ${settings.beforeMinutes} minutash`,
          body: `Koha hyn në ${place}`,
        });
      }
      if (settings.notifyAtTime) {
        reminders.push({ at: prayer.at, title: `Hyri koha e ${OF_PRAYER[prayer.id]}`, body: place });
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
      title: 'Hape Salah Times',
      body: 'Që njoftimet e namazit të vazhdojnë edhe ditët në vijim.',
    });
  }
  return planned;
}
