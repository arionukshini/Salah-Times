import Constants from 'expo-constants';
import { useFocusEffect } from 'expo-router';
import * as Haptics from 'expo-haptics';
import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { AppState, Linking, Pressable, Switch, View } from 'react-native';
import Animated, { FadeIn, FadeOut, LinearTransition } from 'react-native-reanimated';

import { CITIES } from '@shared/prayer';

import { Icon, type IconName } from '@/components/icon';
import { Press } from '@/components/press';
import { Screen } from '@/components/screen';
import { Text } from '@/components/text';
import { LEAD_TIMES, saveSettings, useSettings } from '@/hooks/use-settings';
import { askPermission, getPermission, syncReminders, testReminder, type Permission } from '@/reminders';
import { colors } from '@/theme';

const MOVE = LinearTransition.duration(220);

export function SettingsScreen() {
  const settings = useSettings();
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
      <Group title="Njoftimet" icon="bell">
        {wanted && permission === 'denied' && (
          <Animated.View entering={FadeIn.duration(200)} exiting={FadeOut.duration(150)} style={{ flexDirection: 'row', gap: 10, padding: 14, borderRadius: 16, borderCurve: 'continuous', backgroundColor: colors.accentSoft }}>
            <Icon name="warning" size={18} color={colors.sky} />
            <View style={{ flex: 1, gap: 4 }}>
              <Text style={{ fontSize: 15, color: colors.sky }}>Njoftimet janë të ndalura për këtë aplikacion.</Text>
              <Pressable accessibilityRole="link" hitSlop={10} onPress={() => Linking.openSettings()}>
                <Text style={{ fontSize: 15, fontWeight: '600', textDecorationLine: 'underline' }}>Hap cilësimet e iPhone</Text>
              </Pressable>
            </View>
          </Animated.View>
        )}
        <SwitchRow title="Kur hyn koha e namazit" note="Njoftim sapo të hyjë koha." value={settings.notifyAtTime} onChange={(notifyAtTime) => turn({ notifyAtTime })} />
        <SwitchRow title="Para kohës së namazit" note="Një kujtesë pak më herët." value={settings.notifyBefore} onChange={(notifyBefore) => turn({ notifyBefore })} />
        {settings.notifyBefore && (
          <Animated.View entering={FadeIn.duration(200)} exiting={FadeOut.duration(120)} style={{ gap: 10 }}>
            <Text style={{ fontSize: 15, color: colors.muted }}>Sa minuta para</Text>
            <Minutes value={settings.beforeMinutes} onChange={(beforeMinutes) => saveSettings({ beforeMinutes })} />
          </Animated.View>
        )}
        {permission === 'granted' && (
          <Animated.View layout={MOVE}>
            <Press
              onPress={testReminder}
              style={{ height: 46, borderRadius: 23, borderWidth: 1, borderColor: colors.line, backgroundColor: colors.raised, alignItems: 'center', justifyContent: 'center' }}>
              <Text style={{ fontSize: 16, fontWeight: '600', color: colors.sky }}>Provo njoftimin</Text>
            </Press>
          </Animated.View>
        )}
      </Group>

      <Group title="Qyteti" icon="pin" note="Minuta ndaj orarit bazë të Takvimit.">
        <View style={{ marginHorizontal: -8 }} accessibilityRole="radiogroup">
          {CITIES.map((city) => (
            <CityRow
              key={city.name}
              name={city.name}
              offset={`${city.offset > 0 ? '+' : '−'}${Math.abs(city.offset)} min`}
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
        Burimi: Takvimi 2026, fq. 6.{'\n'}Salah Times {Constants.expoConfig?.version}
      </Text>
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
  return (
    <View accessibilityRole="radiogroup" style={{ flexDirection: 'row', padding: 4, borderRadius: 24, backgroundColor: colors.night }}>
      {LEAD_TIMES.map((minutes) => {
        const chosen = minutes === value;
        return (
          <Pressable
            key={minutes}
            accessibilityRole="radio"
            accessibilityState={{ checked: chosen }}
            accessibilityLabel={`${minutes} minuta`}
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
