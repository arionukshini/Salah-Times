import Constants from 'expo-constants';
import { useFocusEffect } from 'expo-router';
import * as Haptics from 'expo-haptics';
import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { AppState, Linking, Pressable, Switch, View } from 'react-native';
import Animated, { FadeIn, FadeOut, LinearTransition } from 'react-native-reanimated';

import { CITIES, offsetText } from '@shared/prayer';

import { Icon, type IconName } from '@/components/icon';
import { Press } from '@/components/press';
import { Screen } from '@/components/screen';
import { Text } from '@/components/text';
import { LEAD_TIMES, saveSettings, useSettings } from '@/hooks/use-settings';
import { choose } from '@/choose';
import { deleteAll, downloads } from '@/recitations/downloads';
import { recitations } from '@/recitations/list';
import { askPermission, getPermission, syncReminders, testReminder, type Permission } from '@/reminders';
import { ReadingRows } from '@/screens/settings/reading-rows';
import { useStore } from '@/store';
import { size, useTexts } from '@/texts';
import { colors } from '@/theme';

const MOVE = LinearTransition.duration(220);

export function SettingsScreen() {
  const settings = useSettings();
  const { say } = useTexts();
  const [permission, setPermission] = usePermission();
  const wanted = settings.notifyAtTime || settings.notifyBefore;

  const turn = async (change: { notifyAtTime: boolean } | { notifyBefore: boolean }) => {
    saveSettings(change);
    if (permission === 'unknown' && Object.values(change)[0]) {
      setPermission(await askPermission());
      await syncReminders();
    }
  };

  return (
    <Screen>
      <Group title={say('Njoftimet', 'Notifications')} icon="bell">
        {wanted && permission === 'denied' && (
          <Animated.View entering={FadeIn.duration(200)} exiting={FadeOut.duration(150)} style={{ flexDirection: 'row', gap: 10, padding: 14, borderRadius: 16, borderCurve: 'continuous', backgroundColor: colors.accentSoft }}>
            <Icon name="warning" size={18} color={colors.sky} />
            <View style={{ flex: 1, gap: 4 }}>
              <Text style={{ fontSize: 15, color: colors.sky }}>{say('Njoftimet janë të ndalura për këtë aplikacion.', 'Notifications are turned off for this app.')}</Text>
              <Pressable accessibilityRole="link" hitSlop={10} onPress={() => Linking.openSettings()}>
                <Text style={{ fontSize: 15, fontWeight: '600', textDecorationLine: 'underline' }}>{say('Hap cilësimet e iPhone', 'Open the iPhone settings')}</Text>
              </Pressable>
            </View>
          </Animated.View>
        )}
        <SwitchRow
          title={say('Kur hyn koha e namazit', 'When a prayer time begins')}
          note={say('Njoftim sapo të hyjë koha.', 'A notification as soon as it begins.')}
          value={settings.notifyAtTime}
          onChange={(notifyAtTime) => turn({ notifyAtTime })}
        />
        <SwitchRow
          title={say('Para kohës së namazit', 'Before a prayer time')}
          note={say('Një kujtesë pak më herët.', 'A reminder a little earlier.')}
          value={settings.notifyBefore}
          onChange={(notifyBefore) => turn({ notifyBefore })}
        />
        {settings.notifyBefore && (
          <Animated.View entering={FadeIn.duration(200)} exiting={FadeOut.duration(120)} style={{ gap: 10 }}>
            <Text style={{ fontSize: 15, color: colors.muted }}>{say('Sa minuta para', 'Minutes before')}</Text>
            <Minutes value={settings.beforeMinutes} onChange={(beforeMinutes) => saveSettings({ beforeMinutes })} />
          </Animated.View>
        )}
        {permission === 'granted' && (
          <Animated.View layout={MOVE}>
            <Press
              onPress={testReminder}
              style={{ height: 46, borderRadius: 23, borderWidth: 1, borderColor: colors.line, backgroundColor: colors.raised, alignItems: 'center', justifyContent: 'center' }}>
              <Text style={{ fontSize: 16, fontWeight: '600', color: colors.sky }}>{say('Provo njoftimin', 'Test the notification')}</Text>
            </Press>
          </Animated.View>
        )}
      </Group>

      <ReadingRows folder="/cilesimet" />

      <Saved />

      <Group title={say('Gjuha', 'Language')} icon="language">
        <SwitchRow
          title={say('Kurani në anglisht', 'Quran in English')}
          note={say('Surah Al-Kahf në vend të El-Kehf, edhe te recituesit.', 'Surah Al-Kahf and not El-Kehf, for reciters too.')}
          value={settings.englishQuran}
          onChange={(englishQuran) => saveSettings({ englishQuran })}
        />
        <SwitchRow
          title={say('Namazet në anglisht', 'Prayers in English')}
          note={say('Fajr, Dhuhr, Asr, Maghrib dhe Isha.', 'Fajr, Dhuhr, Asr, Maghrib and Isha.')}
          value={settings.englishPrayers}
          onChange={(englishPrayers) => saveSettings({ englishPrayers })}
        />
        <SwitchRow
          title={say('Teksti tjetër në anglisht', 'Other text in English')}
          note={say('Menytë, cilësimet, data dhe njoftimet.', 'Menus, settings, the date and notifications.')}
          value={settings.englishText}
          onChange={(englishText) => saveSettings({ englishText })}
        />
      </Group>

      <Group title={say('Qyteti', 'City')} icon="pin" note={say('Minuta ndaj orarit bazë të Takvimit.', 'Minutes compared to the base Takvimi timetable.')}>
        <View style={{ marginHorizontal: -8 }} accessibilityRole="radiogroup">
          {CITIES.map((city) => (
            <CityRow
              key={city.name}
              name={city.name}
              offset={offsetText(city.offset)}
              chosen={city.name === settings.city}
              onPress={() => {
                void Haptics.selectionAsync();
                saveSettings({ city: city.name });
              }}
            />
          ))}
        </View>
      </Group>

      <Text style={{ fontSize: 14, lineHeight: 21, color: colors.faint, textAlign: 'center', paddingTop: 8 }}>
        {say('Kohët: Takvimi 2026, fq. 6.', 'Times: Takvimi 2026, page 6.')}
        {'\n'}{say('Teksti i Kuranit: Tanzil Project, tanzil.net.', 'Quran text: Tanzil Project, tanzil.net.')}
        {'\n'}{say('Përkthimet dhe zëri i ajeteve: Quran.com.', 'Translations and audio of the verses: Quran.com.')}
        {'\n'}Salah Times {Constants.expoConfig?.version}
      </Text>
    </Screen>
  );
}

/** The downloaded recitations, and a way to get the space back. */
function Saved() {
  const { say } = useTexts();
  const files = useStore(downloads, (value) => value.files);
  const items = useStore(recitations, (list) => list.items);
  const saved = items.filter((item) => files[item.hash]?.state === 'saved');
  const bytes = saved.reduce((sum, item) => sum + item.bytes, 0);
  const count = saved.length === 1 ? say('1 recitim', '1 recitation') : `${saved.length} ${say('recitime', 'recitations')}`;
  const ask = () =>
    choose([{ label: say('Fshiji të gjitha', 'Delete all'), danger: true, onPress: deleteAll }], `${say('Të shkarkuara', 'Downloaded')}: ${count}, ${size(bytes)}`);
  return (
    <Group title={say('Recitimet', 'Recitations')} icon="headphones">
      <View style={{ flexDirection: 'row', alignItems: 'center', gap: 16 }}>
        <View style={{ flex: 1, gap: 1 }}>
          <Text style={{ fontSize: 16, fontWeight: '500' }}>{say('Të shkarkuara', 'Downloaded')}</Text>
          <Text style={{ fontSize: 14, color: colors.faint }}>
            {saved.length === 0
              ? say('Ende asnjë. Shkarkoji te Kurani, për t’i dëgjuar edhe pa internet.', 'None yet. Download them in Quran, to hear them without internet too.')
              : `${count}, ${size(bytes)}. ${say('Luhen edhe pa internet.', 'They play without internet too.')}`}
          </Text>
        </View>
        {saved.length > 0 && (
          <Press
            onPress={ask}
            style={{ height: 40, paddingHorizontal: 18, borderRadius: 20, borderWidth: 1, borderColor: colors.line, backgroundColor: colors.raised, alignItems: 'center', justifyContent: 'center' }}>
            <Text style={{ fontSize: 15, fontWeight: '600', color: colors.sky }}>{say('Fshiji', 'Delete')}</Text>
          </Press>
        )}
      </View>
    </Group>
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

function Group({ title, icon, note, children }: { title: string; icon: IconName; note?: string; children: ReactNode }) {
  return (
    <Animated.View layout={MOVE} style={{ padding: 18, gap: 16, borderRadius: 26, borderCurve: 'continuous', borderWidth: 1, borderColor: colors.line, backgroundColor: colors.panel }}>
      <View style={{ gap: 8 }}>
        <View style={{ flexDirection: 'row', alignItems: 'center', gap: 12 }}>
          <View style={{ width: 36, height: 36, borderRadius: 12, borderCurve: 'continuous', backgroundColor: colors.accentSoft, alignItems: 'center', justifyContent: 'center' }}>
            <Icon name={icon} size={19} color={colors.sky} />
          </View>
          <Text accessibilityRole="header" style={{ fontSize: 19, fontWeight: '700' }}>{title}</Text>
        </View>
        {note && <Text style={{ fontSize: 14, color: colors.muted }}>{note}</Text>}
      </View>
      {children}
    </Animated.View>
  );
}

function SwitchRow({ title, note, value, onChange }: { title: string; note: string; value: boolean; onChange: (value: boolean) => void }) {
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', gap: 16 }}>
      <View style={{ flex: 1, gap: 1 }}>
        <Text style={{ fontSize: 16, fontWeight: '500' }}>{title}</Text>
        <Text style={{ fontSize: 14, color: colors.faint }}>{note}</Text>
      </View>
      <Switch accessibilityLabel={title} value={value} onValueChange={onChange} trackColor={{ true: colors.accent, false: '#213D5A' }} ios_backgroundColor="#213D5A" />
    </View>
  );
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

function CityRow({ name, offset, chosen, onPress }: { name: string; offset: string; chosen: boolean; onPress: () => void }) {
  return (
    <Pressable
      accessibilityRole="radio"
      accessibilityState={{ checked: chosen }}
      accessibilityLabel={`${name}, ${offset}`}
      onPress={onPress}
      style={({ pressed }) => ({
        flexDirection: 'row',
        alignItems: 'center',
        justifyContent: 'space-between',
        minHeight: 46,
        paddingHorizontal: 14,
        borderRadius: 15,
        borderCurve: 'continuous',
        backgroundColor: chosen ? colors.accent : pressed ? colors.accentSoft : 'transparent',
      })}>
      <Text style={{ fontSize: 16, fontWeight: '500', color: chosen ? '#FFFFFF' : colors.muted }}>{name}</Text>
      <Text style={{ fontSize: 15, color: chosen ? '#FFFFFF' : colors.faint, fontVariant: ['tabular-nums'] }}>{offset}</Text>
    </Pressable>
  );
}
