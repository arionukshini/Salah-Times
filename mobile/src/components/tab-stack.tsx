import { Stack } from 'expo-router';
import type { ReactNode } from 'react';
import { Platform } from 'react-native';

import { colors } from '@/theme';

// iOS 26 blurs what scrolls under the header by itself. Before that it has to be asked for.
const BLUR = Platform.OS === 'ios' && Number.parseInt(String(Platform.Version), 10) < 26;

/** Header and navigation that every tab shares. */
export function TabStack({ children }: { children: ReactNode }) {
  return (
    <Stack
      screenOptions={{
        contentStyle: { backgroundColor: colors.night },
        headerTintColor: colors.sky,
        headerTitleStyle: { color: colors.ink },
        headerLargeTitleStyle: { color: colors.ink },
        headerLargeTitleShadowVisible: false,
        headerShadowVisible: false,
        headerTransparent: Platform.OS === 'ios',
        headerBlurEffect: BLUR ? 'systemChromeMaterialDark' : undefined,
        headerStyle: Platform.OS === 'ios' ? undefined : { backgroundColor: colors.night },
        headerLargeStyle: { backgroundColor: 'transparent' },
        headerBackButtonDisplayMode: 'minimal',
      }}>
      {children}
    </Stack>
  );
}
