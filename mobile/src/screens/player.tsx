import * as Haptics from 'expo-haptics';
import { Image } from 'expo-image';
import { router } from 'expo-router';
import { useEffect, useId, useState } from 'react';
import { Pressable, StyleSheet, useWindowDimensions, View } from 'react-native';
import { GestureHandlerRootView } from 'react-native-gesture-handler';
import { initialWindowMetrics } from 'react-native-safe-area-context';
import Svg, { Defs, LinearGradient, Rect, Stop } from 'react-native-svg';

import surahs from '@shared/data/surahs.json';

import { choose } from '@/choose';
import { Cover } from '@/components/cover';
import { DownloadButton } from '@/components/download-button';
import { Icon, type IconName } from '@/components/icon';
import { PlayButton } from '@/components/play-button';
import { Press } from '@/components/press';
import { Text } from '@/components/text';
import { Waveform } from '@/components/waveform';
import { coverOf, recitations, type Recitation } from '@/recitations/list';
import { AT_END, next, nextRepeat, player, position, previous, setSleep, setSpeed, skip, SLEEP_STEPS, SPEEDS, toggleShuffle } from '@/recitations/player';
import { remembered, toggleFavorite } from '@/recitations/remembered';
import { useStore } from '@/store';
import { clock, useTexts } from '@/texts';
import { colors } from '@/theme';

const SIDE = 26;
const WHITE = '#FFFFFF';
const SOFT = 'rgba(255, 255, 255, 0.72)';

const close = () => (router.canGoBack() ? router.back() : router.replace('/kurani'));

/** The recitation that plays, over its own cover. Swipe down to go back to the list. */
export function PlayerScreen() {
  const { width } = useWindowDimensions();
  const [height, setHeight] = useState(0);
  const item = useStore(player, (now) => now.current);

  useEffect(() => {
    if (!item) close();
  }, [item]);
  if (!item) return null;

  // On a small phone the cover gets smaller, and what comes next has no room.
  const bottom = Math.max(16, initialWindowMetrics?.insets.bottom ?? 0);
  const roomy = height > 700;
  const cover = Math.max(140, Math.min(width - SIDE * 2, height - bottom - (roomy ? 480 : 400)));
  return (
    <GestureHandlerRootView style={{ flex: 1, backgroundColor: colors.night }} onLayout={({ nativeEvent }) => setHeight(nativeEvent.layout.height)}>
      <Glow item={item} />
      {height > 0 && (
        <View style={{ flex: 1, paddingBottom: bottom, justifyContent: 'space-between' }}>
          <Top item={item} />
          <View style={{ alignItems: 'center' }}>
            <View style={{ borderRadius: 28, borderCurve: 'continuous', boxShadow: '0 18px 44px rgba(0, 0, 0, 0.45)' }}>
              <Cover item={item} size={cover} radius={28} />
            </View>
          </View>
          <Names item={item} />
          <Place key={item.id} item={item} />
          <Buttons />
          <Options />
          {roomy && <Following />}
        </View>
      )}
    </GestureHandlerRootView>
  );
}

/** The cover, far out of focus and darker towards the buttons. */
function Glow({ item }: { item: Recitation }) {
  const covers = useStore(recitations, (list) => list.covers);
  const id = useId().replace(/[^a-zA-Z0-9]/g, '');
  return (
    <View style={StyleSheet.absoluteFill} pointerEvents="none">
      <Image source={coverOf(item, covers)} contentFit="cover" blurRadius={60} transition={500} style={[StyleSheet.absoluteFill, { transform: [{ scale: 1.25 }] }]} />
      <Svg width="100%" height="100%" style={StyleSheet.absoluteFill}>
        <Defs>
          <LinearGradient id={id} x1="0" y1="0" x2="0" y2="1">
            <Stop offset={0} stopColor={colors.night} stopOpacity={0.5} />
            <Stop offset={0.5} stopColor={colors.night} stopOpacity={0.7} />
            <Stop offset={1} stopColor={colors.night} stopOpacity={0.94} />
          </LinearGradient>
        </Defs>
        <Rect width="100%" height="100%" fill={`url(#${id})`} />
      </Svg>
    </View>
  );
}

function Top({ item }: { item: Recitation }) {
  const { say } = useTexts();
  const place = useStore(player, (now) => now.place);
  const count = useStore(player, (now) => now.count);
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: SIDE - 12, paddingTop: 12 }}>
      <Action icon="down" name={say('Kthehu te lista', 'Back to the list')} size={22} onPress={close} />
      <Text style={{ fontSize: 15, fontWeight: '500', color: SOFT, fontVariant: ['tabular-nums'] }}>{count > 1 ? `${place} ${say('nga', 'of')} ${count}` : ''}</Text>
      <DownloadButton item={item} color={WHITE} />
    </View>
  );
}

function Names({ item }: { item: Recitation }) {
  const { say, recitation, surahNote } = useTexts();
  const favorite = useStore(remembered, (value) => value.favorites.includes(item.id));
  const { full, reciter } = recitation(item);
  const surah = item.surah === null ? undefined : surahs[item.surah - 1];
  const note = surah ? `${say('Surja', 'Surah')} ${surah.number}, ${surahNote(surah)}` : say('Pjesë nga disa sure', 'Parts of several surahs');
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', gap: 8, paddingLeft: SIDE, paddingRight: SIDE - 12 }}>
      <View style={{ flex: 1 }}>
        <Text accessibilityRole="header" numberOfLines={full.length > 34 ? 2 : 1} adjustsFontSizeToFit minimumFontScale={0.7} style={{ fontSize: full.length > 34 ? 21 : 25, fontWeight: '700', color: WHITE }}>
          {full}
        </Text>
        <Text numberOfLines={1} style={{ fontSize: 17, color: SOFT }}>{reciter}</Text>
        <Text numberOfLines={1} style={{ fontSize: 14, color: 'rgba(255, 255, 255, 0.5)', paddingTop: 2 }}>{note}</Text>
      </View>
      <Action
        icon={favorite ? 'hearted' : 'heart'}
        name={favorite ? say('Hiqe nga të preferuarat', 'Remove from favorites') : say('Shto te të preferuarat', 'Add to favorites')}
        size={25}
        on={favorite}
        onPress={() => toggleFavorite(item.id)}
      />
    </View>
  );
}

function Place({ item }: { item: Recitation }) {
  const { say } = useTexts();
  const failed = useStore(player, (now) => now.failed);
  const [pulled, setPulled] = useState<number | null>(null);
  const [seconds, setSeconds] = useState(position);

  useEffect(() => {
    const timer = setInterval(() => setSeconds(Math.floor(position())), 250);
    return () => clearInterval(timer);
  }, []);

  const shown = pulled ?? seconds;
  const time = { fontSize: 14, color: SOFT, fontVariant: ['tabular-nums' as const] };
  return (
    <View style={{ gap: 8, paddingHorizontal: SIDE }}>
      <Waveform item={item} height={64} onPull={setPulled} />
      <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' }}>
        <Text style={[time, pulled !== null && { color: WHITE, fontWeight: '600' }]}>{clock(shown)}</Text>
        {failed && (
          <View accessibilityLiveRegion="polite" style={{ flexDirection: 'row', alignItems: 'center', gap: 6 }}>
            <Icon name="offline" size={15} color={colors.sky} />
            <Text style={{ fontSize: 14, color: colors.sky }}>{say('Nuk ka internet', 'No internet')}</Text>
          </View>
        )}
        <Text style={time}>-{clock(item.seconds - Math.floor(shown))}</Text>
      </View>
    </View>
  );
}

function Buttons() {
  const { say } = useTexts();
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: SIDE - 4 }}>
      <Action icon="back10" name={say('10 sekonda mbrapa', 'Back 10 seconds')} size={25} onPress={() => skip(-10)} />
      <Action icon="previous" name={say('Recitimi i mëparshëm', 'Previous recitation')} size={30} room={56} onPress={previous} />
      <PlayButton size={72} icon={32} color={colors.night} background={WHITE} />
      <Action icon="next" name={say('Recitimi tjetër', 'Next recitation')} size={30} room={56} onPress={next} />
      <Action icon="forward10" name={say('10 sekonda para', 'Forward 10 seconds')} size={25} onPress={() => skip(10)} />
    </View>
  );
}

function Options() {
  const { say } = useTexts();
  const { shuffle, repeat, speed } = useStore(remembered, (value) => value);
  const left = useSleepLeft();

  const chooseSpeed = () =>
    choose(
      SPEEDS.map((value) => ({ label: `${value === speed ? '✓ ' : ''}${value}×`, onPress: () => setSpeed(value) })),
      say('Shpejtësia', 'Speed'),
    );
  const chooseSleep = () =>
    choose(
      [
        ...(left ? [{ label: say('Mos e ndalo', 'Do not stop'), onPress: () => setSleep(0) }] : []),
        ...SLEEP_STEPS.map((minutes) => ({ label: say(`Pas ${minutes} minutash`, `After ${minutes} minutes`), onPress: () => setSleep(minutes) })),
        { label: say('Kur të mbarojë ky recitim', 'When this recitation ends'), onPress: () => setSleep(AT_END) },
      ],
      say('Ndalo vetë pas një kohe', 'Sleep timer'),
    );

  const repeatName =
    repeat === 'off' ? say('Përsërit', 'Repeat') : repeat === 'all' ? say('Po përsëritet lista', 'Repeating the list') : say('Po përsëritet ky recitim', 'Repeating this recitation');
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: SIDE - 4 }}>
      <Action icon="shuffle" name={say('Përziej', 'Shuffle')} size={20} on={shuffle} onPress={toggleShuffle} />
      <Action icon={repeat === 'one' ? 'repeatOne' : 'repeat'} name={repeatName} size={20} on={repeat !== 'off'} onPress={nextRepeat} />
      <Press
        onPress={chooseSpeed}
        accessibilityLabel={`${say('Shpejtësia', 'Speed')} ${speed}`}
        style={{ minWidth: 58, height: 44, alignItems: 'center', justifyContent: 'center' }}>
        <Text maxFontSizeMultiplier={1.1} style={{ fontSize: 17, fontWeight: '700', color: speed === 1 ? SOFT : colors.sky }}>{speed}×</Text>
      </Press>
      <Press
        onPress={chooseSleep}
        accessibilityLabel={`${say('Ndalo vetë pas një kohe', 'Sleep timer')} ${left}`}
        style={{ minWidth: 44, height: 44, flexDirection: 'row', gap: 6, alignItems: 'center', justifyContent: 'center' }}>
        <Icon name="timer" size={20} color={left ? colors.sky : SOFT} weight="medium" />
        {left !== '' && <Text maxFontSizeMultiplier={1.1} style={{ fontSize: 14, fontWeight: '600', color: colors.sky, fontVariant: ['tabular-nums'] }}>{left}</Text>}
      </Press>
    </View>
  );
}

/** What is left until it stops by itself, or nothing. */
function useSleepLeft() {
  const { say } = useTexts();
  const sleep = useStore(player, (now) => now.sleep);
  const [now, setNow] = useState(Date.now);
  useEffect(() => {
    if (sleep <= 0) return;
    const show = () => setNow(Date.now());
    const timer = setInterval(show, 1000);
    show();
    return () => clearInterval(timer);
  }, [sleep]);
  if (sleep === AT_END) return say('në fund', 'at the end');
  return sleep > now ? clock(Math.ceil((sleep - now) / 1000)) : '';
}

function Following() {
  const { say, recitation } = useTexts();
  const item = useStore(player, (now) => now.following);
  if (!item) return <View style={{ height: 58 }} />;
  const { full, reciter } = recitation(item);
  return (
    <Press
      onPress={next}
      accessibilityLabel={`${say('Më pas', 'Up next')}: ${full}, ${reciter}`}
      style={{
        flexDirection: 'row',
        alignItems: 'center',
        gap: 12,
        height: 58,
        marginHorizontal: SIDE - 6,
        paddingLeft: 9,
        paddingRight: 16,
        borderRadius: 18,
        borderCurve: 'continuous',
        backgroundColor: 'rgba(255, 255, 255, 0.09)',
      }}>
      <Cover item={item} size={40} radius={11} />
      <View style={{ flex: 1 }}>
        <Text maxFontSizeMultiplier={1.1} style={{ fontSize: 12, color: SOFT }}>{say('Më pas', 'Up next')}</Text>
        <Text maxFontSizeMultiplier={1.1} numberOfLines={1} style={{ fontSize: 15, fontWeight: '600', color: WHITE }}>
          {full} <Text style={{ fontSize: 15, color: SOFT }}>{reciter}</Text>
        </Text>
      </View>
      <Text maxFontSizeMultiplier={1.1} style={{ fontSize: 14, color: SOFT, fontVariant: ['tabular-nums'] }}>{clock(item.seconds)}</Text>
    </Press>
  );
}

type ActionProps = { icon: IconName; name: string; size: number; room?: number; on?: boolean; onPress: () => void };

function Action({ icon, name, size, room = 46, on, onPress }: ActionProps) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={name}
      accessibilityState={on === undefined ? undefined : { selected: on }}
      onPress={() => {
        void Haptics.selectionAsync();
        onPress();
      }}
      style={({ pressed }) => ({ width: room, height: room, alignItems: 'center', justifyContent: 'center', opacity: pressed ? 0.45 : 1 })}>
      <Icon name={icon} size={size} color={on ? colors.sky : on === undefined ? WHITE : SOFT} weight="medium" />
    </Pressable>
  );
}
