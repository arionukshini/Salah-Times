import { Stack, useLocalSearchParams } from 'expo-router';
import { FlatList } from 'react-native';

import { DuaCard } from '@/components/dua-card';
import { usePlayerRoom } from '@/components/mini-player';
import { CATEGORIES, duasIn } from '@/duas/duas';
import { useTexts } from '@/texts';

/** All duas of one group. */
export function DuaGroup() {
  const { id } = useLocalSearchParams<{ id?: string }>();
  const { say } = useTexts();
  const room = usePlayerRoom();
  const group = CATEGORIES.find((item) => item.id === id) ?? CATEGORIES[0];
  return (
    <>
      <Stack.Screen options={{ title: say(group.albanian, group.english) }} />
      <FlatList
        data={duasIn(group.id)}
        keyExtractor={(dua) => dua.id}
        renderItem={({ item }) => <DuaCard dua={item} />}
        contentInsetAdjustmentBehavior="automatic"
        indicatorStyle="white"
        initialNumToRender={3}
        contentContainerStyle={{ gap: 12, paddingHorizontal: 16, paddingTop: 8, paddingBottom: 20 + room }}
      />
    </>
  );
}
