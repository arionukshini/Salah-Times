import { Stack } from 'expo-router';

import { TabStack } from '@/components/tab-stack';
import { useTexts } from '@/texts';

export const unstable_settings = { anchor: 'index' };

/** The reading settings over the reader. The same parts are in the settings of the app. */
export default function Layout() {
  const { say } = useTexts();
  return (
    <TabStack>
      <Stack.Screen name="index" options={{ title: say('Cilësimet e leximit', 'Reading settings') }} />
      <Stack.Screen name="qellimi" options={{ title: say('Leximi', 'Reading') }} />
      <Stack.Screen name="recituesi" options={{ title: say('Recituesi', 'Reciter') }} />
      <Stack.Screen name="perkthimi" options={{ title: say('Përkthimi', 'Translation') }} />
      <Stack.Screen name="teksti" options={{ title: say('Madhësia e tekstit', 'Text size') }} />
    </TabStack>
  );
}
