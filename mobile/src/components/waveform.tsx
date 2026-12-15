import * as Haptics from 'expo-haptics';
import { useEffect, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { GestureDetector, useExclusiveGestures, usePanGesture, useTapGesture } from 'react-native-gesture-handler';
import Animated, { useAnimatedStyle, useSharedValue } from 'react-native-reanimated';
import Svg, { Path } from 'react-native-svg';
import { scheduleOnRN } from 'react-native-worklets';

import type { Recitation } from '@/recitations/list';
import { position, seek } from '@/recitations/player';
import { clock, useTexts } from '@/texts';

const BAR = 3;
const GAP = 3;

type Props = {
  item: Recitation;
  height: number;
  /** Where the finger is, in seconds, or null when it is not there. */
  onPull: (seconds: number | null) => void;
};

/** The recitation drawn as its sound. Tap or pull to go to another place. */
export function Waveform({ item, height, onPull }: Props) {
  const { say } = useTexts();
  const [width, setWidth] = useState(0);
  const [pulling, setPulling] = useState(false);
  const share = useSharedValue(0);

  useEffect(() => {
    if (pulling || width === 0) return;
    const show = () => share.set(position() / item.seconds);
    show();
    // Often enough that it moves less than a point each time.
    const timer = setInterval(show, Math.max(60, Math.min(1000, (item.seconds / width) * 800)));
    return () => clearInterval(timer);
  }, [item, pulling, share, width]);

  const pull = (place: number) => onPull(place * item.seconds);
  const begin = (place: number) => {
    void Haptics.selectionAsync();
    setPulling(true);
    pull(place);
  };
  const end = (place: number, done: boolean) => {
    if (done) seek(place * item.seconds);
    setPulling(false);
    onPull(null);
  };
  const jump = (place: number) => {
    void Haptics.selectionAsync();
    share.set(place);
    seek(place * item.seconds);
  };

  const pan = usePanGesture({
    // Up and down belongs to the sheet.
    activeOffsetX: [-5, 5],
    failOffsetY: [-14, 14],
    hitSlop: { vertical: 12 },
    onActivate: (event) => {
      'worklet';
      const place = Math.max(0, Math.min(1, event.x / width));
      share.set(place);
      scheduleOnRN(begin, place);
    },
    onUpdate: (event) => {
      'worklet';
      const place = Math.max(0, Math.min(1, event.x / width));
      const before = share.get();
      share.set(place);
      // The time next to it only changes with each second.
      if (Math.floor(before * item.seconds) !== Math.floor(place * item.seconds)) scheduleOnRN(pull, place);
    },
    onDeactivate: (event) => {
      'worklet';
      scheduleOnRN(end, share.get(), !event.canceled);
    },
  });
  const tap = useTapGesture({
    hitSlop: { vertical: 12 },
    onDeactivate: (event) => {
      'worklet';
      if (!event.canceled) scheduleOnRN(jump, Math.max(0, Math.min(1, event.x / width)));
    },
  });

  const played = useAnimatedStyle(() => ({ width: share.get() * width }));
  const bars = width > 0 ? draw(item.levels, width, height) : '';

  return (
    <GestureDetector gesture={useExclusiveGestures(pan, tap)}>
      <View
        accessible
        accessibilityRole="adjustable"
        accessibilityLabel={say('Vendi në recitim', 'Place in the recitation')}
        accessibilityValue={{ text: `${clock(position())} ${say('nga', 'of')} ${clock(item.seconds)}` }}
        accessibilityActions={[{ name: 'increment' }, { name: 'decrement' }]}
        onAccessibilityAction={({ nativeEvent }) => seek(position() + (nativeEvent.actionName === 'increment' ? 10 : -10))}
        onLayout={({ nativeEvent }) => setWidth(nativeEvent.layout.width)}
        style={{ height }}>
        <Bars path={bars} width={width} height={height} opacity={0.28} />
        <Animated.View style={[StyleSheet.absoluteFill, { right: undefined, overflow: 'hidden' }, played]}>
          <Bars path={bars} width={width} height={height} opacity={1} />
        </Animated.View>
      </View>
    </GestureDetector>
  );
}

function Bars({ path, width, height, opacity }: { path: string; width: number; height: number; opacity: number }) {
  return (
    <Svg width={width} height={height} style={{ position: 'absolute' }}>
      <Path d={path} stroke="#FFFFFF" strokeOpacity={opacity} strokeWidth={BAR} strokeLinecap="round" />
    </Svg>
  );
}

/** All bars in one path. The quiet ones are lower, so the pauses stand out. */
function draw(levels: number[], width: number, height: number) {
  const count = Math.max(1, Math.floor((width + GAP) / (BAR + GAP)));
  const step = (width - BAR) / Math.max(1, count - 1);
  let path = '';
  for (let bar = 0; bar < count; bar++) {
    const from = Math.floor((bar * levels.length) / count);
    const to = Math.max(from + 1, Math.floor(((bar + 1) * levels.length) / count));
    const level = levels.slice(from, to).reduce((sum, value) => sum + value, 0) / (to - from) / 100;
    // The round ends come on top of the line.
    const tall = Math.max(0.1, (height - BAR) * level ** 1.8);
    const x = BAR / 2 + bar * step;
    path += `M${x.toFixed(1)} ${((height - tall) / 2).toFixed(1)}v${tall.toFixed(1)}`;
  }
  return path;
}
