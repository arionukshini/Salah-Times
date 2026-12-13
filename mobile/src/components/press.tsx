import { useState, type ReactNode } from 'react';
import { Pressable, type PressableProps, type StyleProp, type ViewStyle } from 'react-native';
import Animated, { cubicBezier, useReducedMotion } from 'react-native-reanimated';

type Props = Omit<PressableProps, 'children' | 'style'> & {
  children: ReactNode | ((pressed: boolean) => ReactNode);
  style?: StyleProp<ViewStyle>;
};

/** Gives way a little under the finger. */
export function Press({ children, style, ...props }: Props) {
  const [pressed, setPressed] = useState(false);
  const still = useReducedMotion();
  return (
    <Pressable
      accessibilityRole="button"
      {...props}
      onPressIn={() => setPressed(true)}
      onPressOut={() => setPressed(false)}>
      <Animated.View
        style={[
          style,
          {
            transform: [{ scale: pressed && !still ? 0.97 : 1 }],
            transitionProperty: 'transform',
            transitionDuration: 140,
            transitionTimingFunction: cubicBezier(0.23, 1, 0.32, 1),
          },
        ]}>
        {typeof children === 'function' ? children(pressed) : children}
      </Animated.View>
    </Pressable>
  );
}
