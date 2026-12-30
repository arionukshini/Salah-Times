import * as Haptics from 'expo-haptics';
import { router, Stack, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { Pressable, TextInput, View } from 'react-native';

import { prayerName } from '@shared/prayer';

import { choose } from '@/choose';
import { Icon, type IconName } from '@/components/icon';
import { Screen } from '@/components/screen';
import { Segments } from '@/components/segments';
import { Card, Line, SwitchRow } from '@/components/settings';
import { Slider } from '@/components/slider';
import { Text } from '@/components/text';
import { changeMoment, daily, duaOf, removeMoment } from '@/duas/daily';
import { DAY_MINUTES, FARTHEST, minutesText, MOST_TIMES, nameOf, PRAYERS, TIME, usualName, type Moment } from '@/duas/moments';
import { useSettings } from '@/hooks/use-settings';
import { askPermission, getPermission, syncReminders } from '@/reminders';
import { useStore } from '@/store';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

/** One moment of the plan: its name, its time, the bell, and its duas. */
export function MomentEditor() {
  const { id } = useLocalSearchParams<{ id?: string }>();
  const { say } = useTexts();
  const settings = useSettings();
  const moment = useStore(daily, ({ moments }) => moments.find((item) => item.id === id));
  if (!moment) return <Screen>{null}</Screen>;

  const remind = async (value: boolean) => {
    changeMoment(moment.id, { remind: value });
    if (value && (await getPermission()) === 'unknown') {
      await askPermission();
      await syncReminders();
    }
  };
  const askRemove = () =>
    choose(
      [
        {
          label: say('Po, hiqe', 'Yes, remove'),
          danger: true,
          onPress: () => {
            router.back();
            removeMoment(moment.id);
          },
        },
      ],
      nameOf(moment, settings),
    );

  return (
    <>
      <Stack.Screen options={{ title: nameOf(moment, settings) }} />
      <Screen>
        <Card>
          <Name key={moment.id} moment={moment} />
          <Line />
          <SwitchRow title={say('Njoftim kur vjen koha', 'Notification when it is time')} value={moment.remind} onChange={remind} />
        </Card>
        <Card title={say('Koha', 'Time')}>
          <Time moment={moment} />
        </Card>
        <Card title={say('Duatë', 'Duas')}>
          {moment.duas.length === 0 && <Text style={{ fontSize: 15, color: colors.faint, padding: 16 }}>{say('Këtu ende nuk ka dua.', 'There are no duas here yet.')}</Text>}
          {moment.duas.map((entry, index) => (
            <View key={entry.id}>
              {index > 0 && <Line />}
              <EntryRow moment={moment} index={index} />
            </View>
          ))}
          <Line />
          <Pressable
            accessibilityRole="button"
            onPress={() => router.push({ pathname: '/duate/zgjidh', params: { id: moment.id } })}
            style={({ pressed }) => ({ flexDirection: 'row', alignItems: 'center', gap: 10, minHeight: 52, paddingHorizontal: 16, backgroundColor: pressed ? colors.accentSoft : 'transparent' })}>
            <Icon name="plus" size={15} color={colors.sky} weight="semibold" />
            <Text style={{ fontSize: 16, fontWeight: '600', color: colors.sky }}>{say('Zgjidh duatë', 'Choose duas')}</Text>
          </Pressable>
        </Card>
        <Pressable accessibilityRole="button" hitSlop={8} onPress={askRemove} style={({ pressed }) => ({ alignSelf: 'center', padding: 12, opacity: pressed ? 0.5 : 1 })}>
          <Text style={{ fontSize: 16, fontWeight: '600', color: '#FF7A7A' }}>{say('Hiqe momentin', 'Remove the moment')}</Text>
        </Pressable>
      </Screen>
    </>
  );
}

function Name({ moment }: { moment: Moment }) {
  const { say } = useTexts();
  const settings = useSettings();
  const usual = usualName(moment, settings);
  const [text, setText] = useState(moment.name ?? usual);
  // Without a name of its own it goes with the language of the app.
  const keep = () => {
    const name = text.trim();
    if (name === '') setText(usual);
    const own = name === '' || name === usual ? null : name;
    if (own !== moment.name) changeMoment(moment.id, { name: own });
  };
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', gap: 12, minHeight: 54, paddingHorizontal: 16 }}>
      <Text style={{ fontSize: 16, fontWeight: '500' }}>{say('Emri', 'Name')}</Text>
      <TextInput
        value={text}
        onChangeText={setText}
        onBlur={keep}
        accessibilityLabel={say('Emri i momentit', 'Name of the moment')}
        maxLength={40}
        returnKeyType="done"
        keyboardAppearance="dark"
        clearButtonMode="while-editing"
        style={{ flex: 1, minHeight: 48, fontSize: 16, color: colors.muted, textAlign: 'right' }}
      />
    </View>
  );
}

const STARTS = { clock: 12 * 60, prayer: 0, every: 10 };

function Time({ moment }: { moment: Moment }) {
  const { say } = useTexts();
  const settings = useSettings();
  const { id, time, prayer, minutes } = moment;
  const kind = time === TIME.clock ? 'clock' : time === TIME.prayer ? 'prayer' : 'every';
  const isClock = kind === 'clock';
  const distance = `${Math.abs(minutes)} min`;
  const text = isClock ? minutesText(minutes) : minutes === 0 ? say('në kohë', 'on time') : `${distance} ${minutes < 0 ? say('para', 'before') : say('pas', 'after')}`;
  const change = (by: number) => {
    void Haptics.selectionAsync();
    changeMoment(id, { minutes: minutes + by });
  };
  return (
    <View style={{ padding: 14, gap: 14 }}>
      <Segments
        items={[
          { id: 'clock', label: say('Ora', 'Clock') },
          { id: 'prayer', label: say('Namazi', 'Prayer') },
          { id: 'every', label: say('Çdo namaz', 'Every prayer') },
        ]}
        chosen={kind}
        onChoose={(next) => next !== kind && changeMoment(id, { time: next === 'clock' ? TIME.clock : next === 'prayer' ? TIME.prayer : TIME.everyPrayer, minutes: STARTS[next] })}
      />
      {kind === 'prayer' && (
        <Segments items={PRAYERS.map((name) => ({ id: name, label: prayerName(name, settings) }))} chosen={PRAYERS[prayer]} onChoose={(name) => changeMoment(id, { prayer: PRAYERS.indexOf(name) })} />
      )}
      <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' }}>
        <Tool icon="minus" name={say('Më herët', 'Earlier')} onPress={() => change(-5)} />
        <Text accessibilityLiveRegion="polite" style={{ fontSize: 26, fontWeight: '700', fontVariant: ['tabular-nums'] }}>{text}</Text>
        <Tool icon="plus" name={say('Më vonë', 'Later')} onPress={() => change(5)} />
      </View>
      <Slider
        value={minutes}
        min={isClock ? 0 : -FARTHEST}
        max={isClock ? DAY_MINUTES - 15 : FARTHEST}
        step={isClock ? 15 : 5}
        name={say('Ora e momentit', 'Time of the moment')}
        text={text}
        onChange={(value) => changeMoment(id, { minutes: value })}
      />
    </View>
  );
}

function EntryRow({ moment, index }: { moment: Moment; index: number }) {
  const { say } = useTexts();
  const settings = useSettings();
  const entry = moment.duas[index];
  const dua = duaOf(entry);
  const name = say(dua.name, dua.english);
  const put = (duas: Moment['duas']) => changeMoment(moment.id, { duas });
  const times = (by: number) => {
    void Haptics.selectionAsync();
    put(moment.duas.map((other) => (other === entry ? { ...entry, times: Math.max(1, Math.min(MOST_TIMES, entry.times + by)) } : other)));
  };
  const move = (to: number) => {
    const rest = moment.duas.filter((other) => other !== entry);
    put([...rest.slice(0, to), entry, ...rest.slice(to)]);
  };
  const more = () =>
    choose(
      [
        ...(index > 0 ? [{ label: say('Lëvize lart', 'Move up'), onPress: () => move(index - 1) }] : []),
        ...(index < moment.duas.length - 1 ? [{ label: say('Lëvize poshtë', 'Move down'), onPress: () => move(index + 1) }] : []),
        { label: say('Hiqe', 'Remove'), danger: true, onPress: () => put(moment.duas.filter((other) => other !== entry)) },
      ],
      `${name}, ${nameOf(moment, settings)}`,
    );
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', gap: 4, minHeight: 62, paddingLeft: 16, paddingRight: 6 }}>
      <View style={{ flex: 1 }}>
        <Text numberOfLines={2} style={{ fontSize: 16 }}>{name}</Text>
        <Text style={{ fontSize: 14, color: colors.faint }}>{entry.times === 1 ? say('Një herë në ditë', 'Once a day') : say(`${entry.times} herë në ditë`, `${entry.times} times a day`)}</Text>
      </View>
      <Tool icon="minus" name={say('Më rrallë në ditë', 'Fewer times a day')} disabled={entry.times <= 1} onPress={() => times(-1)} />
      <Tool icon="plus" name={say('Më shpesh në ditë', 'More times a day')} disabled={entry.times >= MOST_TIMES} onPress={() => times(1)} />
      <Tool icon="more" name={`${say('Më shumë', 'More')}: ${name}`} onPress={more} />
    </View>
  );
}

function Tool({ icon, name, disabled = false, onPress }: { icon: IconName; name: string; disabled?: boolean; onPress: () => void }) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={name}
      disabled={disabled}
      onPress={onPress}
      style={({ pressed }) => ({ width: 40, height: 44, alignItems: 'center', justifyContent: 'center', opacity: disabled ? 0.3 : pressed ? 0.5 : 1 })}>
      <Icon name={icon} size={17} color={colors.sky} weight="semibold" />
    </Pressable>
  );
}
