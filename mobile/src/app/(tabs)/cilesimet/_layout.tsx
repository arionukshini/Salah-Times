import { Stack } from 'expo-router';

import { TabStack } from '@/components/tab-stack';
import { useTexts } from '@/texts';

// So a link straight to a part still has a way back.
export const unstable_settings = { anchor: 'index' };

export default function Layout() {
  const { say } = useTexts();
  return (
    <TabStack>
      <Stack.Screen name="index" options={{ title: say('Cilësimet', 'Settings'), headerLargeTitleEnabled: true }} />
      <Stack.Screen name="njoftimet" options={{ title: say('Njoftimet', 'Notifications') }} />
      <Stack.Screen name="qyteti" options={{ title: say('Qyteti', 'City') }} />
      <Stack.Screen name="gjuha" options={{ title: say('Gjuha', 'Language') }} />
      <Stack.Screen name="shkarkimet" options={{ title: say('Shkarkimet', 'Downloads') }} />
      <Stack.Screen name="rreth" options={{ title: say('Rreth aplikacionit', 'About the app') }} />
      <Stack.Screen name="qellimi" options={{ title: say('Leximi', 'Reading') }} />
      <Stack.Screen name="recituesi" options={{ title: say('Recituesi', 'Reciter') }} />
      <Stack.Screen name="perkthimi" options={{ title: say('Përkthimi', 'Translation') }} />
      <Stack.Screen name="sinkronizimi" options={{ title: say('Sinkronizimi', 'Sync') }} />
      <Stack.Screen name="teksti" options={{ title: say('Madhësia e tekstit', 'Text size') }} />
    </TabStack>
  );
}
