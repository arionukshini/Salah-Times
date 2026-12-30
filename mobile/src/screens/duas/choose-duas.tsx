import { Stack, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { SectionList, View } from 'react-native';

import { usePlayerRoom } from '@/components/mini-player';
import { ChoiceRow } from '@/components/settings';
import { Text } from '@/components/text';
import { changeMoment, daily } from '@/duas/daily';
import { CATEGORIES, DUAS, searchDuas, type Dua } from '@/duas/duas';
import { usualTimes } from '@/duas/moments';
import { useStore } from '@/store';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

/** Which duas a moment has. */
export function ChooseDuas() {
  const { id } = useLocalSearchParams<{ id?: string }>();
  const { say } = useTexts();
  const [search, setSearch] = useState('');
  const room = usePlayerRoom();
  const moment = useStore(daily, ({ moments }) => moments.find((item) => item.id === id));
  if (!moment) return null;

  const sections =
    search.trim() !== ''
      ? [{ title: '', data: searchDuas(search) }]
      : CATEGORIES.map((category) => ({ title: say(category.albanian, category.english), data: DUAS.filter((dua) => dua.category === category.id) }));
  const isHere = (dua: Dua) => moment.duas.some((entry) => entry.id === dua.id);
  const toggle = (dua: Dua) =>
    changeMoment(moment.id, { duas: isHere(dua) ? moment.duas.filter((entry) => entry.id !== dua.id) : [...moment.duas, { id: dua.id, times: usualTimes(moment) }] });

  return (
    <>
      <Stack.SearchBar
        placement="stacked"
        placeholder={say('Kërko një dua', 'Search for a dua')}
        cancelButtonText={say('Anulo', 'Cancel')}
        autoCapitalize="none"
        hideWhenScrolling={false}
        onChangeText={(event) => setSearch(event.nativeEvent.text)}
      />
      <SectionList
        sections={sections}
        keyExtractor={(dua) => dua.id}
        renderItem={({ item }) => (
          <View style={{ marginBottom: 6, borderRadius: 18, borderCurve: 'continuous', borderWidth: 1, borderColor: isHere(item) ? colors.accent : colors.line, backgroundColor: isHere(item) ? colors.accentSoft : colors.panel, overflow: 'hidden' }}>
            <ChoiceRow role="checkbox" title={say(item.name, item.english)} chosen={isHere(item)} onPress={() => toggle(item)} />
          </View>
        )}
        renderSectionHeader={({ section }) =>
          section.title === '' ? null : <Text accessibilityRole="header" style={{ fontSize: 14, fontWeight: '600', color: colors.faint, paddingHorizontal: 14, paddingTop: 14, paddingBottom: 8 }}>{section.title}</Text>
        }
        ListEmptyComponent={<Text style={{ color: colors.muted, textAlign: 'center', paddingVertical: 40 }}>{say('Nuk u gjet asnjë dua.', 'No dua was found.')}</Text>}
        stickySectionHeadersEnabled={false}
        contentInsetAdjustmentBehavior="automatic"
        keyboardDismissMode="on-drag"
        keyboardShouldPersistTaps="handled"
        indicatorStyle="white"
        contentContainerStyle={{ paddingHorizontal: 16, paddingBottom: 20 + room }}
      />
    </>
  );
}
