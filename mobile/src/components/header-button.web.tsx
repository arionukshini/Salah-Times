import { Stack } from 'expo-router';
import { Pressable } from 'react-native';

import { Text } from '@/components/text';
import { colors } from '@/theme';

/** Only for checking the layout in a browser. */
export function HeaderButton({ label, onPress }: { label: string; onPress: () => void }) {
  const button = () => (
    <Pressable accessibilityRole="button" onPress={onPress} style={{ paddingHorizontal: 16 }}>
      <Text style={{ color: colors.sky, fontWeight: '600' }}>{label}</Text>
    </Pressable>
  );
  return <Stack.Screen options={{ headerRight: button }} />;
}
