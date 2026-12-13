import { Stack } from 'expo-router';

import { TabStack } from '@/components/tab-stack';
import { colors } from '@/theme';

// So a link straight to a list still has a way back.
export const unstable_settings = { anchor: 'index' };

export default function Layout() {
  return (
    <TabStack>
      <Stack.Screen name="index" options={{ title: 'Kurani', headerLargeTitleEnabled: true }} />
      <Stack.Screen name="suret" options={{ title: 'Sipas sures' }} />
      <Stack.Screen name="recituesit" options={{ title: 'Sipas recituesit' }} />
      <Stack.Screen
        name="degjo"
        options={{
          presentation: 'formSheet',
          headerShown: false,
          sheetGrabberVisible: true,
          sheetAllowedDetents: 'fitToContents',
          contentStyle: { backgroundColor: colors.panel },
        }}
      />
    </TabStack>
  );
}
