import * as Haptics from 'expo-haptics';
import { router, useLocalSearchParams } from 'expo-router';
import { useEffect, useRef, useState } from 'react';
import { Pressable, ScrollView, View } from 'react-native';
import Animated, { FadeIn } from 'react-native-reanimated';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { BigButton } from '@/components/big-button';
import { tapped } from '@/components/dua-card';
import { DuaSource } from '@/components/dua-source';
import { DuaWords } from '@/components/dua-words';
import { Icon, type IconName } from '@/components/icon';
import { Text } from '@/components/text';
import { ThemeGlow } from '@/components/theme-glow';
import { daily, doneOf, dueNow, duaOf, isComplete, isSaid, nextSpot, sayDua, streakOf, upcoming, type Spot } from '@/duas/daily';
import { countOf, progressOf } from '@/duas/duas';
import { minutesText, nameOf } from '@/duas/moments';
import { useDaily } from '@/hooks/use-dua-clock';
import { useSettings } from '@/hooks/use-settings';
import { daysText } from '@/quran/labels';
import { THEMES } from '@/quran/themes';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

const SHORT = 450; // to see that it counted, before the next one comes
const leave = () => (router.canGoBack() ? router.back() : router.replace('/duate/dita'));

/** The duas of the day one after another, each to be said and counted. */
export function SayDuas() {
  const { momenti, duaja } = useLocalSearchParams<{ momenti?: string; duaja?: string }>();
  const { value, clock } = useDaily();
  const insets = useSafeAreaInsets();
  const [place, setPlace] = useState<{ moment?: string; dua?: string }>({ moment: momenti, dua: duaja });
  const goOn = useRef<ReturnType<typeof setTimeout>>(undefined);
  useEffect(() => () => clearTimeout(goOn.current), []);

  const moment = value.moments.find(({ id }) => id === place.moment);
  const entry = moment?.duas.find(({ id }) => id === place.dua);
  const show = (spot: Spot | undefined) => setPlace({ moment: spot?.moment.id, dua: spot?.entry.id });
  const next = (from: Spot) => show(nextSpot(daily.get(), clock, from));

  return (
    <View style={{ flex: 1, paddingTop: insets.top, paddingBottom: Math.max(12, insets.bottom), backgroundColor: colors.night }}>
      <ThemeGlow theme={THEMES[0]} />
      {moment && entry ? (
        <Say
          key={`${moment.id}/${entry.id}`}
          spot={{ moment, entry }}
          onNext={(at) => {
            clearTimeout(goOn.current);
            goOn.current = setTimeout(() => next(at), SHORT);
          }}
          onSkip={next}
        />
      ) : (
        <Rest onOpen={show} />
      )}
    </View>
  );
}

type SayProps = { spot: Spot; onNext: (from: Spot) => void; onSkip: (from: Spot) => void };

function Say({ spot, onNext, onSkip }: SayProps) {
  const { say } = useTexts();
  const settings = useSettings();
  const { value } = useDaily();
  const [taps, setTaps] = useState(0); // of one that is said many times
  const [leaving, setLeaving] = useState(false);
  const { moment, entry } = spot;
  const dua = duaOf(entry);
  const count = countOf(dua);
  const times = doneOf(value, moment, entry);
  const said = isSaid(value, spot);
  const { text, said: now, of } = progressOf(dua, taps);
  const when = say(dua.when ?? '', dua.whenEnglish ?? '');

  const finish = () => {
    setTaps(0);
    setLeaving(true);
    void Haptics.notificationAsync(Haptics.NotificationFeedbackType.Success);
    sayDua(moment, entry);
    onNext(spot);
  };
  const press = () => {
    if (leaving) return;
    if (said) onSkip(spot);
    else if (taps + 1 >= count) finish();
    else {
      tapped(dua, taps + 1);
      setTaps(taps + 1);
    }
  };
  const undo = () => {
    void Haptics.selectionAsync();
    if (taps > 0) setTaps(0);
    else sayDua(moment, entry, -1);
  };

  const label = leaving
    ? say('U krye', 'Done')
    : said
      ? say('U krye. Vazhdo', 'Done. Go on')
      : count > 1
        ? `${text}  ${now} / ${of}`.trim()
        : say('E thashë', 'I said it');
  const share = leaving || said || count === 1 ? 1 : taps / count;
  return (
    <>
      <View style={{ flexDirection: 'row', alignItems: 'center', minHeight: 52, paddingHorizontal: 8 }}>
        <Round icon="back" name={say('Kthehu', 'Back')} plain onPress={leave} />
        <View accessible style={{ flex: 1, alignItems: 'center' }}>
          <Text maxFontSizeMultiplier={1.15} numberOfLines={1} style={{ fontSize: 17, fontWeight: '600' }}>{nameOf(moment, settings)}</Text>
          {entry.times > 1 && <Text maxFontSizeMultiplier={1.15} style={{ fontSize: 13, color: colors.muted, fontVariant: ['tabular-nums'] }}>{times} {say('nga', 'of')} {entry.times}</Text>}
        </View>
        <Round icon="right" name={say('Duaja tjetër', 'Next dua')} plain onPress={() => onSkip(spot)} />
      </View>
      <ScrollView indicatorStyle="white" contentContainerStyle={{ flexGrow: 1, justifyContent: 'center', paddingHorizontal: 22, paddingVertical: 16 }}>
        <Animated.View entering={FadeIn.duration(220)} style={{ gap: 16, alignItems: 'center' }}>
          <Text accessibilityRole="header" style={{ fontSize: 22, fontWeight: '700', textAlign: 'center' }}>{say(dua.name, dua.english)}</Text>
          <DuaWords dua={dua} centered />
          {when !== '' && <Text style={{ fontSize: 14, color: colors.muted, textAlign: 'center' }}>{when}</Text>}
          <DuaSource dua={dua} />
        </Animated.View>
      </ScrollView>
      <View style={{ flexDirection: 'row', gap: 10, paddingHorizontal: 16, paddingTop: 8 }}>
        {(taps > 0 || times > 0) && <Round icon="undo" name={say('Zhbëje', 'Undo')} onPress={undo} />}
        <Pressable
          accessibilityRole="button"
          accessibilityLabel={label}
          onPress={press}
          style={({ pressed }) => ({ flex: 1, height: 64, borderRadius: 32, overflow: 'hidden', alignItems: 'center', justifyContent: 'center', backgroundColor: colors.raised, borderWidth: 1, borderColor: colors.line, opacity: pressed ? 0.85 : 1 })}>
          <Animated.View style={{ position: 'absolute', left: 0, top: 0, bottom: 0, width: `${share * 100}%`, backgroundColor: colors.accent, transitionProperty: 'width', transitionDuration: 140 }} />
          <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
            {(leaving || said || count === 1) && <Icon name="check" size={17} color="#FFFFFF" weight="semibold" />}
            <Text maxFontSizeMultiplier={1.15} style={{ fontSize: 18, fontWeight: '600', color: '#FFFFFF', fontVariant: ['tabular-nums'] }}>{label}</Text>
          </View>
        </Pressable>
        {!said && !leaving && count > 1 && <Round icon="allDone" name={say('I thashë të gjitha', 'I said all of them')} onPress={finish} />}
      </View>
    </>
  );
}

function Round({ icon, name, plain = false, onPress }: { icon: IconName; name: string; plain?: boolean; onPress: () => void }) {
  const side = plain ? 46 : 64;
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={name}
      onPress={onPress}
      style={({ pressed }) => ({ width: side, height: side, borderRadius: side / 2, alignItems: 'center', justifyContent: 'center', borderWidth: plain ? 0 : 1, borderColor: colors.line, backgroundColor: plain ? 'transparent' : colors.raised, opacity: pressed ? 0.5 : 1 })}>
      <Icon name={icon} size={plain ? 20 : 22} color={colors.sky} weight="medium" />
    </Pressable>
  );
}

/** Nothing is due right now: what comes next, or that all of them were said. */
function Rest({ onOpen }: { onOpen: (spot: Spot) => void }) {
  const { say } = useTexts();
  const settings = useSettings();
  const { value, clock } = useDaily();
  const complete = isComplete(value);
  const due = dueNow(value, clock)[0];
  const next = upcoming(value, clock);
  const streak = streakOf(value);
  const later = next && next.moment.duas.find((entry) => !isSaid(value, { moment: next.moment, entry }));
  const spot = due ?? (next && later ? { moment: next.moment, entry: later } : undefined);
  return (
    <View style={{ flex: 1, padding: 20, justifyContent: 'center', gap: 28 }}>
      <Animated.View entering={FadeIn.duration(250)} style={{ alignItems: 'center', gap: 12 }}>
        <View style={{ width: 92, height: 92, borderRadius: 46, backgroundColor: complete ? 'rgba(255, 159, 90, 0.18)' : colors.accentSoft, alignItems: 'center', justifyContent: 'center' }}>
          <Icon name={complete ? 'flame' : 'saved'} size={44} color={complete ? '#FF9F5A' : colors.sky} />
        </View>
        <Text accessibilityRole="header" style={{ fontSize: 25, fontWeight: '700', textAlign: 'center' }}>{complete ? say('I the të gjitha sot', 'You said all of them today') : say('Mbarove për tani', 'Done for now')}</Text>
        <Text style={{ fontSize: 16, color: colors.muted, textAlign: 'center' }}>
          {complete
            ? `MashaAllah! ${streak === 1 ? say('Kjo është dita e parë.', 'This is the first day.') : say(`${daysText(streak, say)} radhazi.`, `${daysText(streak, say)} in a row.`)}`
            : next
              ? `${say('Më pas', 'Next')}: ${nameOf(next.moment, settings)}, ${minutesText(next.at)}`
              : ''}
        </Text>
      </Animated.View>
      <View style={{ gap: 10 }}>
        <BigButton label={say('Mbyll', 'Close')} onPress={leave} />
        {!complete && spot && <BigButton quiet label={say('Vazhdo tani', 'Go on now')} onPress={() => onOpen(spot)} />}
      </View>
    </View>
  );
}
