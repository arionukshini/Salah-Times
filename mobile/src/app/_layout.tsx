import { useFonts } from 'expo-font';
import { DarkTheme, Stack, ThemeProvider } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { useEffect } from 'react';
import { AppState } from 'react-native';

import { finishSync, refreshSync, startSync } from '@/device-sync';
import { daily } from '@/duas/daily';
import { getSettings, onSettingsChange } from '@/hooks/use-settings';
import { cleanUp } from '@/quran/translations';
import { resumeDownloads, startDownloads } from '@/recitations/downloads';
import { openList, recitations } from '@/recitations/list';
import { keepPlace, restore, startPlayer } from '@/recitations/player';
import { askPermission, getPermission, keepPlanned, syncReminders } from '@/reminders';
import { saveNow } from '@/store';
import { ARABIC, colors, MUSHAF } from '@/theme';

const theme = {
  ...DarkTheme,
  colors: { ...DarkTheme.colors, primary: colors.sky, background: colors.night, card: colors.night, text: colors.ink, border: colors.line },
};

// So a link straight to the player still has the app behind it.
export const unstable_settings = { anchor: '(tabs)' };

export default function Layout() {
  useFonts({ [ARABIC]: require('../../assets/Amiri-Bold.ttf'), [MUSHAF]: require('../../assets/AmiriQuran-Regular.ttf') });

  useEffect(() => {
    void start();
    cleanUp();
    startSync();
    startListening();
    const stop = onSettingsChange(() => void syncReminders());
    const stopDuas = followDuas();
    const app = AppState.addEventListener('change', (state) => {
      if (state === 'active') {
        void syncReminders();
        refreshSync();
      } else {
        keepPlace();
        saveNow();
        finishSync();
      }
    });
    return () => {
      stop();
      stopDuas();
      app.remove();
    };
  }, []);

  return (
    <ThemeProvider value={theme}>
      <StatusBar style="light" />
      <Stack screenOptions={{ headerShown: false, contentStyle: { backgroundColor: colors.night } }}>
        <Stack.Screen name="(tabs)" />
        <Stack.Screen name="luajtesi" options={{ presentation: 'modal' }} dangerouslySingular />
        <Stack.Screen name="lexo" dangerouslySingular />
        <Stack.Screen name="duaja" dangerouslySingular />
        <Stack.Screen name="leximi" options={{ presentation: 'modal' }} dangerouslySingular />
      </Stack>
    </ThemeProvider>
  );
}

/** What was said needs no reminder any more, and the plan may have other ones. */
function followDuas() {
  let timer: ReturnType<typeof setTimeout>;
  const hasBell = () => daily.get().moments.some(({ remind }) => remind);
  let had = hasBell();
  return daily.follow(() => {
    if (!had && !hasBell()) return;
    had = hasBell();
    clearTimeout(timer);
    timer = setTimeout(() => void syncReminders(), 1500);
  });
}

async function start() {
  const { notifyAtTime, notifyBefore } = getSettings();
  if ((notifyAtTime || notifyBefore) && (await getPermission()) === 'unknown') await askPermission();
  await syncReminders();
  await keepPlanned();
}

/** The last recitation and the unfinished downloads are there as soon as the list is. */
function startListening() {
  startPlayer();
  startDownloads();
  const begin = () => {
    if (recitations.get().items.length === 0) return;
    stop();
    resumeDownloads();
    restore();
  };
  const stop = recitations.follow(begin);
  void openList();
}
