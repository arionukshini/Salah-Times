import { useState } from 'react';
import { View } from 'react-native';
import Svg, { Circle, ClipPath, Defs, G, Line, LinearGradient, Path, RadialGradient, Rect, Stop } from 'react-native-svg';

import { kosovoDate, type Prayer } from '@shared/prayer';

import { Icon } from '@/components/icon';
import { colors } from '@/theme';

const DAY = 1440;
// iOS cuts off what is drawn outside an Svg, so leave room around the curve for the glow.
const GLOW = 38;
const ROOM = GLOW + 2;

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

function Drawing({ width, height, now, prayers, sunrise }: Props & { width: number; height: number }) {
  const rise = minuteOf(sunrise);
  const set = minuteOf(prayers[3].at);
  const noon = (rise + set) / 2;
  const minute = minuteOf(now);

  const x = (at: number) => (at / DAY) * width;
  const y = (at: number) => height * (0.5 - 0.4 * Math.cos((2 * Math.PI * (at - noon)) / DAY));
  const line = (from: number, to: number) => {
    const steps = Math.max(2, Math.ceil((to - from) / 12));
    return Array.from({ length: steps + 1 }, (_, step) => {
      const at = from + ((to - from) * step) / steps;
      return `${step === 0 ? 'M' : 'L'}${x(at).toFixed(2)} ${y(at).toFixed(2)}`;
    }).join('');
  };

  const horizon = y(rise);
  const isDay = minute >= rise && minute < set;
  return (
    <>
      <Svg
        width={width + 2 * ROOM}
        height={height + 2 * ROOM}
        viewBox={`${-ROOM} ${-ROOM} ${width + 2 * ROOM} ${height + 2 * ROOM}`}
        style={{ position: 'absolute', left: -ROOM, top: -ROOM }}>
        <Defs>
          <LinearGradient id="daylight" x1="0" y1="0" x2="0" y2="1">
            <Stop offset={0} stopColor={colors.accent} stopOpacity={0.5} />
            <Stop offset={1} stopColor={colors.accent} stopOpacity={0.04} />
          </LinearGradient>
          <RadialGradient id="glow">
            <Stop offset={0} stopColor={colors.sky} stopOpacity={0.55} />
            <Stop offset={1} stopColor={colors.sky} stopOpacity={0} />
          </RadialGradient>
          <ClipPath id="past">
            <Rect x={-ROOM} y={-ROOM} width={x(minute) + ROOM} height={height + 2 * ROOM} />
          </ClipPath>
        </Defs>
        <Path d={`${line(rise, set)}Z`} fill="url(#daylight)" />
        <Line x1={0} x2={width} y1={horizon} y2={horizon} stroke={colors.sky} strokeOpacity={0.28} strokeDasharray="4 6" />
        <Path d={line(0, DAY)} stroke={colors.sky} strokeOpacity={0.22} strokeWidth={2} strokeLinecap="round" fill="none" />
        <G clipPath="url(#past)">
          <Path d={line(0, DAY)} stroke={colors.accent} strokeWidth={3} strokeLinecap="round" fill="none" />
        </G>
        {prayers.map(({ id, at }) => {
          const passed = at <= now;
          const point = minuteOf(at);
          return (
            <Circle key={id} cx={x(point)} cy={y(point)} r={5} strokeWidth={2} stroke={passed ? colors.accent : colors.sky} fill={passed ? colors.accent : colors.night} />
          );
        })}
        <Circle cx={x(minute)} cy={y(minute)} r={GLOW} fill="url(#glow)" />
        <Circle cx={x(minute)} cy={y(minute)} r={15} fill="#FFFFFF" />
      </Svg>
      <View style={{ position: 'absolute', left: x(minute) - 9, top: y(minute) - 9 }}>
        <Icon name={isDay ? 'sun' : 'moon'} size={18} color={colors.accent} />
      </View>
    </>
  );
}

function minuteOf(at: number) {
  const date = kosovoDate(at);
  return date.getUTCHours() * 60 + date.getUTCMinutes();
}
