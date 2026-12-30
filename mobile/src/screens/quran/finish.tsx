import * as Haptics from 'expo-haptics';
import { useEffect } from 'react';
import { ScrollView, View } from 'react-native';
import Animated, { useReducedMotion } from 'react-native-reanimated';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import Svg, { Circle } from 'react-native-svg';

import { Confetti } from '@/components/confetti';
import { Icon } from '@/components/icon';
import { Press } from '@/components/press';
import { Text } from '@/components/text';
import { daysText, hasanatText, timeText, versesText } from '@/quran/labels';
import { useReader } from '@/quran/reader-settings';
import { reading } from '@/quran/reading';
import { dayKey, readingLog, readOn, streakOf } from '@/quran/reading-log';
import { themeOf } from '@/quran/themes';
import { useStore } from '@/store';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

const RING = 172;
const DAY = 66;

/** What the reading was, and the day it adds to the ones in a row. */
export function Finish({ onClose }: { onClose: () => void }) {
  const { say } = useTexts();
  const insets = useSafeAreaInsets();
  const settings = useReader();
  const log = useStore(readingLog, (value) => value);
  const { verses, hasanat, seconds, readBefore, finished } = useStore(reading, (value) => value);
  const completed = finished === 'completed';
  const { color } = themeOf(settings);
  const streak = streakOf(log);
  const today = readOn(log, dayKey()).verses;
  const left = settings.goal - today;

  useEffect(() => void Haptics.notificationAsync(Haptics.NotificationFeedbackType.Success), []);

  const praise = completed
    ? say('MashaAllah! Allahu ta pranoftë. Leximi kryesor fillon përsëri nga fillimi.', 'MashaAllah! May Allah accept it from you. Your main recitation begins again from the start.')
    : left <= 0
      ? say('MashaAllah, e arrite qëllimin e sotëm.', "MashaAllah, you reached today's goal.")
      : say(`MashaAllah, lexove sot. Edhe ${versesText(left, say)} deri te qëllimi.`, `MashaAllah, you read today. ${versesText(left, say)} to your goal.`);

  return (
    <View style={{ flex: 1 }}>
      <ScrollView contentContainerStyle={{ flexGrow: 1, justifyContent: 'center', gap: 22, paddingHorizontal: 20, paddingTop: insets.top + 20, paddingBottom: 20 }}>
        <View style={{ gap: 6 }}>
          <Text accessibilityRole="header" style={{ fontSize: 29, fontWeight: '700', textAlign: 'center' }}>
            {completed ? say('E përfundove Kuranin!', 'You finished the Quran!') : say('Leximi u krye!', 'Session complete!')}
          </Text>
          <Text style={{ fontSize: 16, color: colors.muted, textAlign: 'center' }}>{praise}</Text>
        </View>
        <Badge share={today / settings.goal} color={color} />
        <View style={{ gap: 4 }}>
          <Days streak={streak} fresh={!readBefore} />
          <Text style={{ color: colors.muted, textAlign: 'center' }}>
            {streak === 1
              ? say('Fillimi i mbarë! Kthehu nesër, që të vazhdojë.', 'A good start! Come back tomorrow to keep it going.')
              : say(`Po lexon ${daysText(streak, say)} radhazi.`, `You have been reading for ${daysText(streak, say)} in a row.`)}
          </Text>
        </View>
        <View style={{ flexDirection: 'row', gap: 10 }}>
          <Tile color="255, 107, 157" name={say('Hasanate', 'Hasanat')} value={hasanatText(hasanat, settings.hideHasanat)} />
          <Tile color="90, 169, 255" name={say('Ajete', 'Verses')} value={String(verses)} />
          <Tile color="255, 159, 90" name={say('Koha', 'Time')} value={timeText(seconds, say)} />
        </View>
      </ScrollView>
      <View style={{ paddingHorizontal: 20, paddingBottom: Math.max(16, insets.bottom) }}>
        <Press onPress={onClose} style={{ height: 54, borderRadius: 27, alignItems: 'center', justifyContent: 'center', backgroundColor: color }}>
          <Text style={{ fontSize: 18, fontWeight: '600', color: '#FFFFFF' }}>{say('Vazhdo', 'Continue')}</Text>
        </Press>
      </View>
      {(!readBefore || completed) && <Confetti />}
    </View>
  );
}

function Badge({ share, color }: { share: number; color: string }) {
  const radius = RING / 2 - 4;
  const length = 2 * Math.PI * radius;
  const circle = { cx: RING / 2, cy: RING / 2, r: radius, strokeWidth: 6, fill: 'none' };
  return (
    <Animated.View
      style={{
        alignSelf: 'center',
        width: RING,
        height: RING,
        alignItems: 'center',
        justifyContent: 'center',
        animationName: { from: { transform: [{ scale: 0.75 }] }, to: { transform: [{ scale: 1 }] } },
        animationDuration: 420,
        animationTimingFunction: 'ease-out',
      }}>
      <Svg width={RING} height={RING} style={{ position: 'absolute', transform: [{ rotate: '-90deg' }] }}>
        <Circle cx={RING / 2} cy={RING / 2} r={radius} fill={color} fillOpacity={0.28} />
        <Circle {...circle} stroke="rgba(255, 255, 255, 0.2)" />
        <Circle {...circle} stroke="#FFFFFF" strokeLinecap="round" strokeDasharray={`${length * Math.min(1, share)} ${length}`} />
      </Svg>
      <Icon name="book" size={70} color="#FFFFFF" />
    </Animated.View>
  );
}

/** The new day comes from below while the old one goes up. */
function Days({ streak, fresh }: { streak: number; fresh: boolean }) {
  const { say } = useTexts();
  const still = useReducedMotion();
  const day = (number: number) => (
    <Text maxFontSizeMultiplier={1} style={{ height: DAY, fontSize: 50, lineHeight: DAY, fontWeight: '800', textAlign: 'center' }}>
      {say('Dita', 'Day')} {number}
    </Text>
  );
  return (
    <View accessible accessibilityLabel={`${say('Dita', 'Day')} ${streak}`} style={{ height: DAY, overflow: 'hidden' }}>
      {fresh && !still ? (
        <Animated.View
          style={{
            animationName: { from: { transform: [{ translateY: 0 }] }, to: { transform: [{ translateY: -DAY }] } },
            animationDuration: 420,
            animationDelay: 700,
            animationTimingFunction: 'ease-in-out',
            animationFillMode: 'both',
          }}>
          {day(streak - 1)}
          {day(streak)}
        </Animated.View>
      ) : (
        day(streak)
      )}
    </View>
  );
}

function Tile({ color, name, value }: { color: string; name: string; value: string }) {
  return (
    <View accessible accessibilityLabel={`${name}: ${value}`} style={{ flex: 1, alignItems: 'center', gap: 2, paddingVertical: 14, paddingHorizontal: 6, borderRadius: 18, borderCurve: 'continuous', borderWidth: 1, borderColor: `rgba(${color}, 0.35)`, backgroundColor: `rgba(${color}, 0.14)` }}>
      <Text numberOfLines={1} adjustsFontSizeToFit minimumFontScale={0.6} style={{ fontSize: 20, fontWeight: '700', fontVariant: ['tabular-nums'] }}>{value}</Text>
      <Text style={{ fontSize: 14, color: colors.muted }}>{name}</Text>
    </View>
  );
}
