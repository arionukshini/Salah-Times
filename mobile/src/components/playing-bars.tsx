import { View } from 'react-native';
import Animated, { useReducedMotion } from 'react-native-reanimated';

const TIMES = [620, 480, 740];
const RISE = { from: { transform: [{ scaleY: 0.3 }] }, to: { transform: [{ scaleY: 1 }] } };

/** Small moving bars over the cover of what is playing. */
export function PlayingBars({ moving }: { moving: boolean }) {
  const still = useReducedMotion();
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', gap: 3 }}>
      {TIMES.map((time, index) => (
        <Animated.View
          key={time}
          style={[
            { width: 3.5, height: 18, borderRadius: 2, backgroundColor: '#FFFFFF', transform: [{ scaleY: [0.55, 0.9, 0.4][index] }] },
            moving && !still && {
              animationName: RISE,
              animationDuration: time,
              animationIterationCount: 'infinite',
              animationDirection: 'alternate',
              animationTimingFunction: 'ease-in-out',
            },
          ]}
        />
      ))}
    </View>
  );
}
