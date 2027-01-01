import 'expo-sqlite/localStorage/install';

import { CITIES, DEFAULT_CITY } from '@shared/prayer';

import { createStore, recall, useStore } from '@/store';

export const LEAD_TIMES = [5, 10, 15, 20, 25, 30];

export type Settings = {
  city: string;
  notifyAtTime: boolean;
  notifyBefore: boolean;
  beforeMinutes: number;
  /** When the last third of the night begins. Off at first, because it comes while people sleep. */
  notifyNight: boolean;
  notifySunrise: boolean;
  /** The language of the app. The names of the surahs and the reciters are always in English. */
  englishText: boolean;
  /** "Fajr" and not "Sabahu". Only together with the English texts. */
  englishPrayers: boolean;
};

/** The one choice of a language that there is. */
export const LANGUAGES = [
  { name: 'Shqip', prayers: 'Sabahu, Dreka, Ikindia…', englishText: false, englishPrayers: false },
  { name: 'English', prayers: 'Sabahu, Dreka, Ikindia…', englishText: true, englishPrayers: false },
  { name: 'English', prayers: 'Fajr, Dhuhr, Asr…', englishText: true, englishPrayers: true },
];

const KEY = 'settings';
const store = createStore(load());

export const getSettings = store.get;
export const onSettingsChange = store.follow;

export function saveSettings(change: Partial<Settings>) {
  store.set(change);
  localStorage.setItem(KEY, JSON.stringify(store.get()));
}

/** One of the notifications about the times is on. */
export const wantsTimes = ({ notifyAtTime, notifyBefore, notifyNight, notifySunrise }: Settings) => notifyAtTime || notifyBefore || notifyNight || notifySunrise;

export function useSettings() {
  return useStore(store, (settings) => settings);
}

function load(): Settings {
  const defaults: Settings = {
    city: DEFAULT_CITY,
    notifyAtTime: true,
    notifyBefore: false,
    beforeMinutes: 10,
    notifyNight: false,
    notifySunrise: false,
    englishText: false,
    englishPrayers: false,
  };
  const { city, notifyAtTime, notifyBefore, beforeMinutes, notifyNight, notifySunrise, englishText, englishPrayers } = recall(KEY, defaults);
  // Before there was one choice, the prayers could be in English on their own.
  const saved = { city, notifyAtTime, notifyBefore, beforeMinutes, notifyNight, notifySunrise, englishText, englishPrayers: englishText && englishPrayers };
  if (!CITIES.some((city) => city.name === saved.city)) saved.city = DEFAULT_CITY;
  if (!LEAD_TIMES.includes(saved.beforeMinutes)) saved.beforeMinutes = defaults.beforeMinutes;
  return saved;
}
