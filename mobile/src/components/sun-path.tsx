import { useEffect, useState } from 'react';
import { View } from 'react-native';
import Animated, { Easing, useAnimatedStyle, useReducedMotion, useSharedValue, withTiming } from 'react-native-reanimated';
import Svg, { Defs, Line, LinearGradient, Path, Stop } from 'react-native-svg';

import { kosovoDate, type Prayer } from '@shared/prayer';

import { Icon } from '@/components/icon';
import { colors } from '@/theme';

const DAY = 1440;
const SUN = 32;
const GLOW = 84;
const ROOM = 4; // around the curve, or its thick line would be cut off
const LOW = 50; // minutes around sunrise and sunset in which the light is warm

type Props = { now: number; prayers: Prayer[]; sunrise: number };

/**
 * The sun over one day: one smooth wave with its top at midday. The horizon crosses it at
 * sunrise and sunset, so it really sits lower in summer and higher in winter.
 */
export function SunPath({ now, prayers, sunrise }: Props) {
  const [size, setSize] = useState({ width: 0, height: 0 });
  return (
    <View
      accessible={false}
      importantForAccessibility="no-hide-descendants"
      accessibilityElementsHidden
      style={{ flex: 1 }}
      onLayout={(event) => setSize(event.nativeEvent.layout)}>
      {size.width > 0 && size.height > 0 && <Drawing {...size} now={now} prayers={prayers} sunrise={sunrise} />}
    </View>
  );
}

/** How high the sun stands at a minute of the day, in points from the top. */
function heightAt(at: number, noon: number, height: number) {
  'worklet';
  return height * (0.5 - 0.4 * Math.cos((2 * Math.PI * (at - noon)) / DAY));
}

function Drawing({ width, height, now, prayers, sunrise }: Props & { width: number; height: number }) {
  const rise = minuteOf(sunrise);
  const set = minuteOf(prayers[3].at);
  const noon = (rise + set) / 2;
  const minute = minuteOf(now);
  const still = useReducedMotion();
  // It begins at midnight and travels to its place. The curves stay as they are, only the sun and the edge move.
  const place = useSharedValue(still ? minute : 0);
  useEffect(() => {
    place.set(withTiming(minute, { duration: still ? 0 : 1500, easing: Easing.out(Easing.cubic) }));
  }, [minute, place, still]);
  const sun = useAnimatedStyle(() => ({ transform: [{ translateX: (place.get() / DAY) * width }, { translateY: heightAt(place.get(), noon, height) }] }));
  const past = useAnimatedStyle(() => ({ width: ROOM + (place.get() / DAY) * width }));

  const x = (at: number) => (at / DAY) * width;
  const y = (at: number) => heightAt(at, noon, height);
  const line = (from: number, to: number) => {
    const steps = Math.max(2, Math.ceil((to - from) / 12));
    return Array.from({ length: steps + 1 }, (_, step) => {
      const at = from + ((to - from) * step) / steps;
      return `${step === 0 ? 'M' : 'L'}${x(at).toFixed(2)} ${y(at).toFixed(2)}`;
    }).join('');
  };
  const wave = line(0, DAY);
  const horizon = y(rise);
  const isDay = minute >= rise && minute < set;
  const isLow = Math.min(Math.abs(minute - rise), Math.abs(minute - set)) < LOW;
  const light = isLow ? '242, 150, 84' : isDay ? '104, 188, 255' : '82, 132, 200';
  const frame = { width: width + 2 * ROOM, height: height + 2 * ROOM, viewBox: `${-ROOM} ${-ROOM} ${width + 2 * ROOM} ${height + 2 * ROOM}` };
  return (
    <>
      <Svg {...frame} style={{ position: 'absolute', left: -ROOM, top: -ROOM }}>
        <Defs>
          <LinearGradient id="daylight" x1="0" y1="0" x2="0" y2="1">
            <Stop offset={0} stopColor={colors.accent} stopOpacity={0.5} />
            <Stop offset={1} stopColor={colors.accent} stopOpacity={0.04} />
          </LinearGradient>
        </Defs>
        <Path d={`${line(rise, set)}Z`} fill="url(#daylight)" />
        <Line x1={0} x2={width} y1={horizon} y2={horizon} stroke={colors.sky} strokeOpacity={0.28} strokeDasharray="4 6" />
        <Path d={wave} stroke={colors.sky} strokeOpacity={0.22} strokeWidth={2} strokeLinecap="round" fill="none" />
      </Svg>
      <Animated.View style={[{ position: 'absolute', left: -ROOM, top: -ROOM, height: frame.height, overflow: 'hidden' }, past]}>
        <Svg {...frame}>
          <Path d={wave} stroke={colors.accent} strokeWidth={3} strokeLinecap="round" fill="none" />
        </Svg>
      </Animated.View>
      {prayers.map(({ id, at }) => {
        const passed = at <= now;
        const point = minuteOf(at);
        return (
          <View
            key={id}
            style={{ position: 'absolute', left: x(point) - 6, top: y(point) - 6, width: 12, height: 12, borderRadius: 6, borderWidth: 2, borderColor: passed ? colors.accent : colors.sky, backgroundColor: passed ? colors.accent : colors.night }}
          />
        );
      })}
      <Animated.View style={[{ position: 'absolute', left: -GLOW / 2, top: -GLOW / 2, width: GLOW, height: GLOW, alignItems: 'center', justifyContent: 'center' }, sun]}>
        <View style={{ position: 'absolute', width: GLOW, height: GLOW, backgroundImage: `radial-gradient(circle ${GLOW / 2}px at 50% 50%, rgba(${light}, 0.6) 0%, rgba(${light}, 0) 100%)` }} />
        <View style={{ width: SUN, height: SUN, borderRadius: SUN / 2, backgroundColor: '#FFFFFF', alignItems: 'center', justifyContent: 'center' }}>
          <Icon name={isDay ? 'sun' : 'moon'} size={18} color={isLow && isDay ? '#E8833A' : colors.accent} />
        </View>
      </Animated.View>
    </>
  );
}

function minuteOf(at: number) {
  const date = kosovoDate(at);
  return date.getUTCHours() * 60 + date.getUTCMinutes();
}
