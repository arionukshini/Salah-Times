import { useFocusEffect } from 'expo-router';
import * as Haptics from 'expo-haptics';
import { useCallback, useEffect, useState } from 'react';
import { AppState, Linking, Pressable, View } from 'react-native';
import Animated, { FadeIn, FadeOut } from 'react-native-reanimated';

import { clock, nightPrayerAt, ofPrayer, prayerName, prayersFor, sunriseAt } from '@shared/prayer';

import { BigButton } from '@/components/big-button';
import { Icon } from '@/components/icon';
import { Screen } from '@/components/screen';
import { Card, Line, SwitchRow } from '@/components/settings';
import { Text } from '@/components/text';
import { daily } from '@/duas/daily';
import { LEAD_TIMES, saveSettings, useSettings, wantsTimes, type Settings } from '@/hooks/use-settings';
import { useNow } from '@/hooks/use-now';
import { askPermission, getPermission, syncReminders, testReminder, type Permission } from '@/reminders';
import { useStore } from '@/store';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

/** When the phone says something. */
export function NotificationsPart() {
  const settings = useSettings();
  const { say } = useTexts();
  const [permission, setPermission] = usePermission();
  const duas = useStore(daily, ({ moments }) => moments.some(({ remind }) => remind));
  const wanted = wantsTimes(settings) || duas;
  const now = useNow('minute');
  // After midnight the night of yesterday is not over yet.
  const tonight = now < prayersFor(now, settings.city)[0].at ? -1 : 0;

  const turn = async (change: Partial<Settings>) => {
    saveSettings(change);
    if (permission === 'unknown' && Object.values(change)[0]) {
      setPermission(await askPermission());
      await syncReminders();
    }
  };

  return (
    <Screen>
      {wanted && permission === 'denied' && (
        <Animated.View entering={FadeIn.duration(200)} exiting={FadeOut.duration(150)} style={{ flexDirection: 'row', gap: 10, padding: 14, borderRadius: 18, borderCurve: 'continuous', backgroundColor: colors.accentSoft }}>
          <Icon name="warning" size={18} color={colors.sky} />
          <View style={{ flex: 1, gap: 4 }}>
            <Text style={{ fontSize: 15, color: colors.sky }}>{say('Njoftimet janë të ndalura për këtë aplikacion.', 'Notifications are turned off for this app.')}</Text>
            <Pressable accessibilityRole="link" hitSlop={10} onPress={() => Linking.openSettings()}>
              <Text style={{ fontSize: 15, fontWeight: '600', textDecorationLine: 'underline' }}>{say('Hap cilësimet e iPhone', 'Open the iPhone settings')}</Text>
            </Pressable>
          </View>
        </Animated.View>
      )}
      <Card>
        <SwitchRow
          title={say('Kur hyn koha e namazit', 'When a prayer time begins')}
          note={say('Njoftim sapo të hyjë koha.', 'A notification as soon as it begins.')}
          value={settings.notifyAtTime}
          onChange={(notifyAtTime) => turn({ notifyAtTime })}
        />
        <Line />
        <SwitchRow
          title={say('Para kohës së namazit', 'Before a prayer time')}
          note={say('Një kujtesë pak më herët.', 'A reminder a little earlier.')}
          value={settings.notifyBefore}
          onChange={(notifyBefore) => turn({ notifyBefore })}
        />
        {settings.notifyBefore && (
          <Animated.View entering={FadeIn.duration(200)} exiting={FadeOut.duration(120)} style={{ gap: 10, paddingHorizontal: 16, paddingBottom: 16 }}>
            <Text style={{ fontSize: 15, color: colors.muted }}>{say('Sa minuta para', 'Minutes before')}</Text>
            <Minutes value={settings.beforeMinutes} onChange={(beforeMinutes) => saveSettings({ beforeMinutes })} />
          </Animated.View>
        )}
      </Card>
      <Card title={say('Dielli dhe nata', 'The sun and the night')}>
        <SwitchRow
          title={say('Namazi i natës', 'Night prayer')}
          note={say(`Kur fillon e treta e fundit e natës, sonte në ${clock(nightPrayerAt(now, settings.city, tonight))}.`, `When the last third of the night begins, tonight at ${clock(nightPrayerAt(now, settings.city, tonight))}.`)}
          value={settings.notifyNight}
          onChange={(notifyNight) => turn({ notifyNight })}
        />
        <Line />
        <SwitchRow
          title={say('Lindja e diellit', 'Sunrise')}
          note={say(`Kur mbaron koha e ${ofPrayer('sabahu', settings)}, sot në ${clock(sunriseAt(now, settings.city))}.`, `When the time of ${prayerName('sabahu', settings)} ends, today at ${clock(sunriseAt(now, settings.city))}.`)}
          value={settings.notifySunrise}
          onChange={(notifySunrise) => turn({ notifySunrise })}
        />
      </Card>
      <Card>
        <View style={{ gap: 1, paddingHorizontal: 16, paddingVertical: 12 }}>
          <Text style={{ fontSize: 16, fontWeight: '500' }}>{say('Duatë e ditës', 'Daily duas')}</Text>
          <Text style={{ fontSize: 14, color: colors.faint }}>{say('Ndizi për secilin moment te Duatë, Duatë e ditës, Ndrysho.', 'Turn them on for each moment in Duas, Daily duas, Edit.')}</Text>
        </View>
      </Card>
      {permission === 'granted' && <BigButton quiet label={say('Provo njoftimin', 'Test the notification')} onPress={testReminder} />}
    </Screen>
  );
}

/** Looks again whenever the screen or the app opens, since it is changed in the iPhone settings. */
function usePermission() {
  const [permission, setPermission] = useState<Permission>();
  const check = useCallback(() => void getPermission().then(setPermission), []);
  useFocusEffect(check);
  useEffect(() => {
    const app = AppState.addEventListener('change', (state) => state === 'active' && check());
    return () => app.remove();
  }, [check]);
  return [permission, setPermission] as const;
}

function Minutes({ value, onChange }: { value: number; onChange: (value: number) => void }) {
  const { say } = useTexts();
  return (
    <View accessibilityRole="radiogroup" style={{ flexDirection: 'row', padding: 4, borderRadius: 24, backgroundColor: colors.night }}>
      {LEAD_TIMES.map((minutes) => {
        const chosen = minutes === value;
        return (
          <Pressable
            key={minutes}
            accessibilityRole="radio"
            accessibilityState={{ checked: chosen }}
            accessibilityLabel={`${minutes} ${say('minuta', 'minutes')}`}
            onPress={() => {
              void Haptics.selectionAsync();
              onChange(minutes);
            }}
            style={{ flex: 1, height: 40, borderRadius: 20, alignItems: 'center', justifyContent: 'center', backgroundColor: chosen ? colors.accent : 'transparent' }}>
            <Text maxFontSizeMultiplier={1.1} style={{ fontSize: 16, fontWeight: '600', color: chosen ? '#FFFFFF' : colors.muted, fontVariant: ['tabular-nums'] }}>{minutes}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}
