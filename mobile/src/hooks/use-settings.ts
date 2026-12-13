import 'expo-sqlite/localStorage/install';

import { useSyncExternalStore } from 'react';

import { CITIES, DEFAULT_CITY } from '@shared/prayer';

export const LEAD_TIMES = [5, 10, 15, 20, 25, 30];

export type Settings = {
  city: string;
  notifyAtTime: boolean;
  notifyBefore: boolean;
  beforeMinutes: number;
};

const KEY = 'settings';
const listeners = new Set<() => void>();
let settings = load();

export function getSettings() {
  return settings;
}

export function saveSettings(change: Partial<Settings>) {
  settings = { ...settings, ...change };
  localStorage.setItem(KEY, JSON.stringify(settings));
  listeners.forEach((listener) => listener());
}

export function onSettingsChange(listener: () => void) {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

export function useSettings() {
  return useSyncExternalStore(onSettingsChange, getSettings, getSettings);
}

function load(): Settings {
  const defaults = { city: DEFAULT_CITY, notifyAtTime: true, notifyBefore: false, beforeMinutes: 10 };
  try {
    const saved = { ...defaults, ...JSON.parse(localStorage.getItem(KEY) ?? '{}') };
    if (!CITIES.some((city) => city.name === saved.city)) saved.city = DEFAULT_CITY;
    if (!LEAD_TIMES.includes(saved.beforeMinutes)) saved.beforeMinutes = defaults.beforeMinutes;
    return saved;
  } catch {
    return defaults;
  }
}
