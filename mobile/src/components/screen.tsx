import type { ReactNode } from 'react';
import { Platform, ScrollView, useWindowDimensions } from 'react-native';
import { initialWindowMetrics } from 'react-native-safe-area-context';

import { usePlayerRoom } from '@/components/mini-player';

// What iOS draws over the page: the status bar, header, tab bar and home indicator.
const insets = initialWindowMetrics?.insets ?? { top: 0, bottom: 0 };
const BARS = Platform.OS === 'ios' ? insets.top + 54 + 49 + insets.bottom : 147;

type Props = {
  /** Stretch the content to the height of the screen when it is shorter. */
  fill?: boolean;
  children: ReactNode;
};

/** Scrolls under the header and the tab bar; iOS adds the right space for each iPhone. */
export function Screen({ fill = false, children }: Props) {
  const { height } = useWindowDimensions();
  const room = usePlayerRoom();
  return (
    <ScrollView
      contentInsetAdjustmentBehavior="automatic"
      indicatorStyle="white"
      contentContainerStyle={{ minHeight: fill ? height - BARS : undefined, gap: 12, paddingHorizontal: 16, paddingTop: 8, paddingBottom: 16 + room }}>
      {children}
    </ScrollView>
  );
}
