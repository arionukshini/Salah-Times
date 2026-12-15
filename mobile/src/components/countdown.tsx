import { useState } from 'react';
import { View, type TextStyle } from 'react-native';
import Animated, { cubicBezier, useReducedMotion } from 'react-native-reanimated';

import { countdown } from '@shared/prayer';

import { Text } from '@/components/text';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

const EASE = cubicBezier(0.23, 1, 0.32, 1);
const ROLL_IN = { from: { opacity: 0, transform: [{ translateY: -14 }] }, to: { opacity: 1, transform: [{ translateY: 0 }] } };
const ROLL_OUT = { from: { opacity: 1, transform: [{ translateY: 0 }] }, to: { opacity: 0, transform: [{ translateY: 14 }] } };

/** Hours, minutes and seconds. Each digit rolls in when it changes. */
export function Countdown({ left, width }: { left: number; width: number }) {
  const size = Math.min(92, width / 4.25);
  const parts = countdown(left);
  const { say } = useTexts();
  const units = [say('orë', 'hrs'), 'min', say('sek', 'sec')];
  return (
    <View
      accessible
      accessibilityRole="timer"
      accessibilityLabel={`${Number(parts[0])} ${say('orë', 'hours')} ${Number(parts[1])} ${say('minuta', 'minutes')}`}
      style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
      {parts.map((part, index) => (
        <View key={index} style={{ flexDirection: 'row' }}>
          {index > 0 && (
            <Text maxFontSizeMultiplier={1} style={{ fontSize: size * 0.86, lineHeight: size * 1.08, fontWeight: '600', color: colors.accent, marginRight: size * 0.06, marginLeft: -size * 0.06 }}>
              :
            </Text>
          )}
          <View style={{ alignItems: 'center' }}>
            <View style={{ flexDirection: 'row' }}>
              <Digit value={part[0]} size={size} />
              <Digit value={part[1]} size={size} />
            </View>
            <Text style={{ fontSize: 13, color: colors.faint }}>{units[index]}</Text>
          </View>
        </View>
      ))}
    </View>
  );
}

function Digit({ value, size }: { value: string; size: number }) {
  const still = useReducedMotion();
  const [shown, setShown] = useState({ value, previous: '' });
  if (shown.value !== value) setShown({ value, previous: shown.value });

  const text: TextStyle = {
    position: 'absolute',
    fontSize: size,
    lineHeight: size * 1.08,
    fontWeight: '600',
    color: colors.ink,
    fontVariant: ['tabular-nums'],
  };
  const rolls = shown.previous !== '' && !still;
  return (
    // Every digit has the same width, so nothing shifts while it counts.
    <View style={{ width: size * 0.62, height: size * 1.08, alignItems: 'center' }}>
      {rolls && (
        <Animated.Text
          key={`old ${shown.previous}`}
          allowFontScaling={false}
          style={[text, { opacity: 0, animationName: ROLL_OUT, animationDuration: 160, animationTimingFunction: EASE }]}>
          {shown.previous}
        </Animated.Text>
      )}
      <Animated.Text
        key={`new ${shown.value}`}
        allowFontScaling={false}
        style={[text, rolls && { animationName: ROLL_IN, animationDuration: 260, animationTimingFunction: EASE }]}>
        {shown.value}
      </Animated.Text>
    </View>
  );
}
