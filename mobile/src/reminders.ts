import * as BackgroundTask from 'expo-background-task';
import * as Notifications from 'expo-notifications';
import * as TaskManager from 'expo-task-manager';

import { around, clockIn } from '@shared/prayer';

import { daily, turnDay } from '@/duas/daily';
import { getSettings } from '@/hooks/use-settings';
import { planReminders } from '@/plan';
import { texts } from '@/texts';

// iOS keeps at most 64 planned notifications for an app. That is 6 to 12 days, and the
// plan is made again whenever the app opens and now and then in the background.
const MOST = 60;
const TASK = 'plan-reminders';
const EVERY_12_HOURS = 12 * 60;

Notifications.setNotificationHandler({
  handleNotification: async () => ({
    shouldShowBanner: true,
    shouldShowList: true,
    shouldPlaySound: true,
    shouldSetBadge: false,
  }),
});

TaskManager.defineTask(TASK, async () => {
  try {
    await syncReminders();
    return BackgroundTask.BackgroundTaskResult.Success;
  } catch {
    return BackgroundTask.BackgroundTaskResult.Failed;
  }
});

export type Permission = 'granted' | 'denied' | 'unknown';

export async function getPermission(): Promise<Permission> {
  const { granted, canAskAgain } = await Notifications.getPermissionsAsync();
  return granted ? 'granted' : canAskAgain ? 'unknown' : 'denied';
}

export async function askPermission(): Promise<Permission> {
  const { granted } = await Notifications.requestPermissionsAsync();
  return granted ? 'granted' : 'denied';
}

let running: Promise<void> = Promise.resolve();
let planned = ''; // what the plan was made from

/** Replaces all planned notifications when something changed. Calls wait for each other, so two changes never mix. */
export function syncReminders(): Promise<void> {
  running = running.catch(() => {}).then(async () => {
    const allowed = (await getPermission()) === 'granted';
    turnDay();
    const { day, moments, done, others } = daily.get();
    const wanted = JSON.stringify([allowed, day, getSettings(), moments, done, others]);
    if (wanted === planned) return;
    planned = ''; // until all of them are there
    await Notifications.cancelAllScheduledNotificationsAsync();
    if (!allowed) return;
    for (const { at, title, body } of planReminders(Date.now(), getSettings(), daily.get(), MOST)) {
      await Notifications.scheduleNotificationAsync({
        content: { title, body, sound: 'default' },
        trigger: { type: Notifications.SchedulableTriggerInputTypes.DATE, date: at },
      });
    }
    planned = wanted;
  });
  return running;
}

export async function keepPlanned() {
  if ((await BackgroundTask.getStatusAsync()) !== BackgroundTask.BackgroundTaskStatus.Available) return;
  await BackgroundTask.registerTaskAsync(TASK, { minimumInterval: EVERY_12_HOURS });
}

export async function testReminder() {
  const settings = getSettings();
  const { say } = texts();
  const { next } = around(Date.now(), settings.city, settings);
  await Notifications.scheduleNotificationAsync({
    content: {
      title: say('Njoftimet funksionojnë', 'Notifications work'),
      body: `${next.name} ${say('hyn në', 'begins at')} ${clockIn(next.at, settings.city)}`,
      sound: 'default',
    },
    trigger: null,
  });
}
