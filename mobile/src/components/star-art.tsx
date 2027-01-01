import { useId } from 'react';
import { StyleSheet, View } from 'react-native';
import Svg, { Defs, G, LinearGradient, Path, Rect, Stop } from 'react-native-svg';

import { Fade } from '@/components/fade';
import { colors } from '@/theme';

const TILE = 60;
const VIEW = 360;

/** Eight-point star tiling on a blue gradient. Stands in for pictures until there are real ones. */
export function StarArt({ seed, bright = false }: { seed: number; bright?: boolean }) {
  const id = useId().replace(/[^a-zA-Z0-9]/g, '');
  return (
    <View style={StyleSheet.absoluteFill} pointerEvents="none">
      <Svg width="100%" height="100%" viewBox={`${-VIEW / 2} ${-VIEW / 2} ${VIEW} ${VIEW}`} preserveAspectRatio="xMidYMid slice">
        <Defs>
          <LinearGradient id={id} x1="0" y1="0" x2="1" y2="1">
            <Stop offset={0} stopColor="#0B3A6B" />
            <Stop offset={0.55} stopColor="#0A2340" />
            <Stop offset={1} stopColor="#091523" />
          </LinearGradient>
        </Defs>
        <Rect x={-VIEW / 2} y={-VIEW / 2} width={VIEW} height={VIEW} fill={`url(#${id})`} />
        <G rotation={(seed * 37) % 90} scale={1 + (seed % 3) * 0.2}>
          <Path d={PATTERN} stroke="#FFFFFF" strokeOpacity={0.13} strokeWidth={1.4} fill="none" />
        </G>
      </Svg>
      <Fade show={bright}>
        <View style={{ flex: 1, backgroundColor: colors.accent, opacity: 0.7 }} />
      </Fade>
    </View>
  );
}

// All tiles in one path, so a picture is a single shape to draw. Ten in a row still fill it when it is turned.
const ROW = 10;
const PATTERN = Array.from({ length: ROW * ROW }, (_, index) => star(((index % ROW) - ROW / 2) * TILE, (Math.floor(index / ROW) - ROW / 2) * TILE)).join('');

function star(x: number, y: number) {
  const move = (dx: number, dy: number) => `M${x + dx} ${y + dy}`;
  const line = (dx: number, dy: number) => `L${x + dx} ${y + dy}`;
  return [
    `${move(15, 15)}h30v30h-30z`,
    `${move(30, 8.8)}l21.2 21.2-21.2 21.2-21.2-21.2z`,
    move(30, 8.8) + line(30, 0),
    move(30, 51.2) + line(30, 60),
    move(8.8, 30) + line(0, 30),
    move(51.2, 30) + line(60, 30),
    move(15, 15) + line(0, 0),
    move(45, 15) + line(60, 0),
    move(15, 45) + line(0, 60),
    move(45, 45) + line(60, 60),
  ].join('');
}
