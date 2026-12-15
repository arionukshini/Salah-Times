import { Stack } from 'expo-router';

import { TabStack } from '@/components/tab-stack';
import { useTexts } from '@/texts';

export default function Layout() {
  const { say } = useTexts();
  return (
    <TabStack>
      <Stack.Screen name="index" options={{ title: say('Kohët shtesë', 'Extra times'), headerLargeTitleEnabled: true }} />
    </TabStack>
  );
}
