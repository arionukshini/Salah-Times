import { Stack } from 'expo-router';

import { TabStack } from '@/components/tab-stack';
import { useTexts } from '@/texts';

// So a link straight to a page still has a way back.
export const unstable_settings = { anchor: 'index' };

export default function Layout() {
  const { say } = useTexts();
  return (
    <TabStack>
      <Stack.Screen name="index" options={{ title: say('Duatë', 'Duas'), headerLargeTitleEnabled: true }} />
      <Stack.Screen name="grupi" />
      <Stack.Screen name="dita" options={{ title: say('Duatë e ditës', 'Daily duas') }} />
      <Stack.Screen name="plani" options={{ title: say('Ndrysho planin', 'Edit the plan') }} />
      <Stack.Screen name="momenti" />
      <Stack.Screen name="zgjidh" options={{ title: say('Zgjidh duatë', 'Choose duas') }} />
    </TabStack>
  );
}
