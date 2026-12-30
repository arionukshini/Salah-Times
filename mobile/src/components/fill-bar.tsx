import { View } from 'react-native';
import Animated, { cubicBezier } from 'react-native-reanimated';

type Props = { share: number; height: number; color: string; name: string };

/** How much of something is done. */
export function FillBar({ share, height, color, name }: Props) {
  const percent = Math.max(0, Math.min(1, share)) * 100;
  const round = { height, borderRadius: height / 2 };
  return (
    <View
      accessible
      accessibilityRole="progressbar"
      accessibilityLabel={name}
      accessibilityValue={{ min: 0, max: 100, now: Math.round(percent) }}
      style={[round, { overflow: 'hidden', backgroundColor: 'rgba(255, 255, 255, 0.16)' }]}>
      <Animated.View
        style={[
          round,
          {
            // Something is seen as soon as it began.
            width: `${percent}%`,
            minWidth: percent > 0 ? height : 0,
            backgroundColor: color,
            transitionProperty: 'width',
            transitionDuration: 420,
            transitionTimingFunction: cubicBezier(0.23, 1, 0.32, 1),
          },
        ]}
      />
    </View>
  );
}
