import * as Haptics from 'expo-haptics';
import { useEffect, useState } from 'react';
import { View } from 'react-native';
import { GestureDetector, GestureHandlerRootView, useExclusiveGestures, usePanGesture, useTapGesture } from 'react-native-gesture-handler';
import Animated, { useAnimatedStyle, useSharedValue } from 'react-native-reanimated';
import { scheduleOnRN } from 'react-native-worklets';

import { colors } from '@/theme';

const KNOB = 26;

type Props = {
  value: number;
  min: number;
  max: number;
  step?: number;
  color?: string;
  /** What it changes, and how the value is read out. */
  name: string;
  text: string;
  /** While it is pulled. */
  onChange?: (value: number) => void;
  /** Once the finger is gone. */
  onEnd?: (value: number) => void;
};

/** Tap or pull to choose a number. */
export function Slider({ value, min, max, step = 1, color = colors.accent, name, text, onChange, onEnd }: Props) {
  const [width, setWidth] = useState(0);
  const [pulling, setPulling] = useState(false);
  const share = useSharedValue(0);
  const room = Math.max(1, width - KNOB);
  const range = Math.max(step, max - min);

  useEffect(() => {
    if (!pulling) share.set((value - min) / range);
  }, [value, min, range, pulling, share]);

  const toValue = (place: number) => Math.min(max, min + Math.round((place * range) / step) * step);
  const pull = (place: number) => {
    void Haptics.selectionAsync();
    setPulling(true);
    onChange?.(toValue(place));
  };
  const end = (place: number) => {
    setPulling(false);
    onEnd?.(toValue(place));
  };
  const jump = (place: number) => {
    void Haptics.selectionAsync();
    onChange?.(toValue(place));
    onEnd?.(toValue(place));
  };

  const pan = usePanGesture({
    // Up and down belongs to the page.
    activeOffsetX: [-5, 5],
    failOffsetY: [-14, 14],
    hitSlop: { vertical: 8 },
    onActivate: (event) => {
      'worklet';
      const place = Math.max(0, Math.min(1, (event.x - KNOB / 2) / room));
      share.set(place);
      scheduleOnRN(pull, place);
    },
    onUpdate: (event) => {
      'worklet';
      const place = Math.max(0, Math.min(1, (event.x - KNOB / 2) / room));
      const steps = range / step;
      const moved = Math.round(share.get() * steps) !== Math.round(place * steps);
      share.set(place);
      if (moved) scheduleOnRN(pull, place);
    },
    onDeactivate: () => {
      'worklet';
      scheduleOnRN(end, share.get());
    },
  });
  const tap = useTapGesture({
    hitSlop: { vertical: 8 },
    onDeactivate: (event) => {
      'worklet';
      if (!event.canceled) scheduleOnRN(jump, Math.max(0, Math.min(1, (event.x - KNOB / 2) / room)));
    },
  });

  const filled = useAnimatedStyle(() => ({ width: KNOB / 2 + share.get() * room }));
  const knob = useAnimatedStyle(() => ({ transform: [{ translateX: share.get() * room }] }));
  const move = (by: number) => {
    const next = Math.max(min, Math.min(max, value + by));
    onChange?.(next);
    onEnd?.(next);
  };

  return (
    <GestureHandlerRootView>
      <GestureDetector gesture={useExclusiveGestures(pan, tap)}>
        <View
          accessible
          accessibilityRole="adjustable"
          accessibilityLabel={name}
          accessibilityValue={{ text }}
          accessibilityActions={[{ name: 'increment' }, { name: 'decrement' }]}
          onAccessibilityAction={({ nativeEvent }) => move(nativeEvent.actionName === 'increment' ? step : -step)}
          onLayout={({ nativeEvent }) => setWidth(nativeEvent.layout.width)}
          style={{ height: 40, justifyContent: 'center' }}>
          <View style={{ height: 6, borderRadius: 3, overflow: 'hidden', backgroundColor: 'rgba(255, 255, 255, 0.12)' }}>
            <Animated.View style={[{ height: 6, borderRadius: 3, backgroundColor: color }, filled]} />
          </View>
          <Animated.View style={[{ position: 'absolute', width: KNOB, height: KNOB, borderRadius: KNOB / 2, backgroundColor: '#FFFFFF', boxShadow: '0 2px 6px rgba(0, 0, 0, 0.4)' }, knob]} />
        </View>
      </GestureDetector>
    </GestureHandlerRootView>
  );
}
