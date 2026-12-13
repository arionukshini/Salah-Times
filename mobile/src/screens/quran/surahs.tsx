import { Stack, useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { FlatList, View } from 'react-native';

import { RECITERS } from '@shared/reciters';
import surahs from '@shared/data/surahs.json';

import { Press } from '@/components/press';
import { StarNumber } from '@/components/star-number';
import { Text } from '@/components/text';
import { ARABIC, colors } from '@/theme';

type Surah = (typeof surahs)[number];

/** All surahs. Opened from a reciter it already knows who recites. */
export function Surahs() {
  const router = useRouter();
  const { reciter } = useLocalSearchParams<{ reciter?: string }>();
  const [search, setSearch] = useState('');
  const chosen = RECITERS.find((item) => item.id === reciter);
  const found = surahs.filter((surah) => matches(surah, search));

  const open = (surah: Surah) => {
    const params = { surah: String(surah.number), ...(chosen && { reciter: chosen.id }) };
    router.push({ pathname: chosen ? '/kurani/degjo' : '/kurani/recituesit', params });
  };

  return (
    <>
      <Stack.Screen options={{ title: chosen?.name ?? 'Sipas sures' }} />
      <Stack.SearchBar
        placement="stacked"
        placeholder="Kërko suren"
        cancelButtonText="Anulo"
        autoCapitalize="none"
        hideWhenScrolling={false}
        onChangeText={(event) => setSearch(event.nativeEvent.text)}
      />
      <FlatList
        data={found}
        keyExtractor={(surah) => String(surah.number)}
        renderItem={({ item }) => <SurahRow surah={item} onPress={() => open(item)} />}
        ListEmptyComponent={<Text style={{ color: colors.muted, textAlign: 'center', paddingVertical: 48 }}>Nuk ka sure me emrin „{search.trim()}“.</Text>}
        contentInsetAdjustmentBehavior="automatic"
        keyboardDismissMode="on-drag"
        keyboardShouldPersistTaps="handled"
        indicatorStyle="white"
        initialNumToRender={14}
        contentContainerStyle={{ gap: 8, paddingHorizontal: 16, paddingTop: 8, paddingBottom: 20 }}
      />
    </>
  );
}

function SurahRow({ surah, onPress }: { surah: Surah; onPress: () => void }) {
  return (
    <Press
      onPress={onPress}
      accessibilityLabel={`${surah.number}, ${surah.name}, ${surah.ayahs} ajete`}
      style={{
        flexDirection: 'row',
        alignItems: 'center',
        gap: 12,
        paddingLeft: 10,
        paddingRight: 16,
        minHeight: 64,
        borderRadius: 18,
        borderCurve: 'continuous',
        borderWidth: 1,
        borderColor: colors.line,
        backgroundColor: colors.panel,
      }}>
      <StarNumber value={surah.number} />
      <View style={{ flex: 1 }}>
        <Text numberOfLines={1} style={{ fontSize: 16, fontWeight: '600' }}>{surah.name}</Text>
        <Text numberOfLines={1} style={{ fontSize: 14, color: colors.faint }}>
          {surah.ayahs} ajete, {surah.place}
        </Text>
      </View>
      <Text maxFontSizeMultiplier={1.1} style={{ fontFamily: ARABIC, fontSize: 21, lineHeight: 36, color: colors.sky }}>{surah.arabic}</Text>
    </Press>
  );
}

function matches(surah: Surah, search: string) {
  const typed = search.trim();
  const wanted = plain(typed);
  return typed === '' || String(surah.number) === typed || (wanted !== '' && plain(surah.name).includes(wanted)) || surah.arabic.includes(typed);
}

/** "El-Fet'h" and "elfeth" are the same when searching. */
function plain(text: string) {
  return text.normalize('NFD').toLowerCase().replace(/[^a-z0-9]/g, '');
}
