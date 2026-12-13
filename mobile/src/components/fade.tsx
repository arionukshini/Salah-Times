import type { ReactNode } from 'react';
import { StyleSheet } from 'react-native';
import Animated, { cubicBezier } from 'react-native-reanimated';

/** A layer that fades in and out over its parent. */
export function Fade({ show, children }: { show: boolean; children: ReactNode }) {
  return (
    <Animated.View
      pointerEvents="none"
      style={[
        StyleSheet.absoluteFill,
        {
          opacity: show ? 1 : 0,
          transitionProperty: 'opacity',
          transitionDuration: 180,
          transitionTimingFunction: cubicBezier(0.23, 1, 0.32, 1),
        },
      ]}>
      {children}
    </Animated.View>
  );
}
