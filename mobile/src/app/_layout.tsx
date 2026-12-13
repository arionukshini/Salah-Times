import { useFonts } from 'expo-font';
import { DarkTheme, ThemeProvider } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { useEffect } from 'react';
import { AppState } from 'react-native';

import { AppTabs } from '@/components/tabs';
import { getSettings, onSettingsChange } from '@/hooks/use-settings';
import { askPermission, getPermission, keepPlanned, syncReminders } from '@/reminders';
import { ARABIC, colors } from '@/theme';

const theme = {
  ...DarkTheme,
  colors: { ...DarkTheme.colors, primary: colors.sky, background: colors.night, card: colors.night, text: colors.ink, border: colors.line },
};

export default function Layout() {
  useFonts({ [ARABIC]: require('../../assets/Amiri-Bold.ttf') });

  useEffect(() => {
    void start();
    const stop = onSettingsChange(() => void syncReminders());
    const app = AppState.addEventListener('change', (state) => state === 'active' && void syncReminders());
    return () => {
      stop();
      app.remove();
    };
  }, []);

  return (
    <ThemeProvider value={theme}>
      <StatusBar style="light" />
      <AppTabs />
    </ThemeProvider>
  );
}

async function start() {
  const { notifyAtTime, notifyBefore } = getSettings();
  if ((notifyAtTime || notifyBefore) && (await getPermission()) === 'unknown') await askPermission();
  await syncReminders();
  await keepPlanned();
}
