import { useEffect } from 'react';

import { daily, turnDay } from '@/duas/daily';
import { clockOf } from '@/duas/moments';
import { useNow } from '@/hooks/use-now';
import { useSettings } from '@/hooks/use-settings';
import { useStore } from '@/store';

/** The daily duas and the clock they go by, which begins a new day at midnight. */
export function useDaily() {
  const now = useNow('minute');
  const { city } = useSettings();
  useEffect(turnDay, [now]);
  return { value: useStore(daily, (all) => all), clock: clockOf(now, city) };
}
