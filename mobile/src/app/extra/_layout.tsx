import { Stack } from 'expo-router';

import { TabStack } from '@/components/tab-stack';

export default function Layout() {
  return (
    <TabStack>
      <Stack.Screen name="index" options={{ title: 'Kohët shtesë', headerLargeTitleEnabled: true }} />
    </TabStack>
  );
}
