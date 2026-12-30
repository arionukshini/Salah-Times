import { useState } from 'react';
import { StyleSheet, useWindowDimensions, View } from 'react-native';
import Animated, { useReducedMotion } from 'react-native-reanimated';

const COLORS = ['#68BCFF', '#FF6B9D', '#FF9F5A', '#3DDC97', '#FFFFFF'];

/** Falls once over the page. */
export function Confetti() {
  const { width, height } = useWindowDimensions();
  const still = useReducedMotion();
  const [pieces] = useState(() =>
    Array.from({ length: 36 }, (_, index) => ({
      left: Math.random(),
      side: 6 + Math.random() * 5,
      color: COLORS[index % COLORS.length],
      drift: (Math.random() - 0.5) * 120,
      turn: `${360 + Math.random() * 720}deg`,
      wait: Math.random() * 600,
      fall: 2200 + Math.random() * 1400,
    })),
  );
  if (still) return null;
  return (
    <View pointerEvents="none" style={[StyleSheet.absoluteFill, { overflow: 'hidden' }]}>
      {pieces.map(({ left, side, color, drift, turn, wait, fall }, index) => (
        <Animated.View
          key={index}
          style={{
            position: 'absolute',
            top: -20,
            left: left * width,
            width: side,
            height: side * 1.6,
            borderRadius: 2,
            backgroundColor: color,
            animationName: {
              from: { opacity: 1, transform: [{ translateY: 0 }, { translateX: 0 }, { rotate: '0deg' }] },
              to: { opacity: 0, transform: [{ translateY: height * 0.9 }, { translateX: drift }, { rotate: turn }] },
            },
            animationDuration: fall,
            animationDelay: wait,
            animationTimingFunction: 'ease-in',
            animationFillMode: 'both',
          }}
        />
      ))}
    </View>
  );
}
