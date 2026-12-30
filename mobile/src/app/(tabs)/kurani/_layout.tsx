import { Stack } from 'expo-router';

import { TabStack } from '@/components/tab-stack';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

// So a link straight to a list still has a way back.
export const unstable_settings = { anchor: 'index' };

export default function Layout() {
  const { say } = useTexts();
  return (
    <TabStack>
      <Stack.Screen name="index" options={{ title: say('Kurani', 'Quran'), headerLargeTitleEnabled: true }} />
      <Stack.Screen
        name="zgjidh"
        options={{
          presentation: 'modal',
          headerTransparent: false,
          headerStyle: { backgroundColor: colors.panel },
        }}
      />
      <Stack.Screen name="audio" options={{ title: say('Dëgjo', 'Listen') }} />
      <Stack.Screen name="suret" options={{ title: say('Sipas sures', 'By surah') }} />
      <Stack.Screen name="recituesit" options={{ title: say('Sipas recituesit', 'By reciter') }} />
      <Stack.Screen name="recitimet" options={{ title: say('Recitimet', 'Recitations') }} />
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
