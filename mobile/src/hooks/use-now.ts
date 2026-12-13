import { useFocusEffect } from 'expo-router';
import { useCallback, useState } from 'react';
import { AppState } from 'react-native';

const SECOND = 1000;
const MINUTE = 60_000;

/** The time, updated right as each second or minute changes while the screen is open. */
export function useNow(every: 'second' | 'minute' = 'second') {
  const step = every === 'second' ? SECOND : MINUTE;
  const [now, setNow] = useState(Date.now);

  useFocusEffect(
    useCallback(() => {
      let timer: ReturnType<typeof setTimeout>;
      const tick = () => {
        clearTimeout(timer);
        setNow(Date.now());
        timer = setTimeout(tick, step - (Date.now() % step) + 5);
      };
      tick();
      // Timers stop while the phone is locked, so catch up when the app comes back.
      const app = AppState.addEventListener('change', (state) => state === 'active' && tick());
      return () => {
        clearTimeout(timer);
        app.remove();
      };
    }, [step]),
  );

  return now;
}
