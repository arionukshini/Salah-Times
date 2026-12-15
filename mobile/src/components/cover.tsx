import { Image } from 'expo-image';

import { coverOf, recitations, type Recitation } from '@/recitations/list';
import { useStore } from '@/store';
import { colors } from '@/theme';

/** The picture of a recitation. From the phone when it is there. */
export function Cover({ item, size, radius }: { item: Recitation; size: number; radius: number }) {
  const covers = useStore(recitations, (list) => list.covers);
  return (
    <Image
      source={coverOf(item, covers)}
      cachePolicy="memory-disk"
      contentFit="cover"
      transition={150}
      accessible={false}
      style={{ width: size, height: size, borderRadius: radius, borderCurve: 'continuous', backgroundColor: colors.raised }}
    />
  );
}
