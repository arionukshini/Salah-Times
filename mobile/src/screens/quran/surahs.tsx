import { Stack, useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { FlatList, View } from 'react-native';

import { RECITERS } from '@shared/reciters';
import surahs from '@shared/data/surahs.json';

import { Press } from '@/components/press';
import { StarNumber } from '@/components/star-number';
import { Text } from '@/components/text';
import { usePlayerRoom } from '@/components/mini-player';
import { plain, useTexts, type Surah } from '@/texts';
import { ARABIC, colors } from '@/theme';

/** All surahs. Opened from a reciter it already knows who recites. */
export function Surahs() {
  const router = useRouter();
  const { reciter } = useLocalSearchParams<{ reciter?: string }>();
  const [search, setSearch] = useState('');
  const { say, reciter: reciterName } = useTexts();
  const room = usePlayerRoom();
  const chosen = RECITERS.find((item) => item.id === reciter);
  const found = surahs.filter((surah) => matches(surah, search));

  const open = (surah: Surah) => {
    const params = { surah: String(surah.number), ...(chosen && { reciter: chosen.id }) };
    router.push({ pathname: chosen ? '/kurani/degjo' : '/kurani/recituesit', params });
  };

  return (
    <>
      <Stack.Screen options={{ title: chosen ? reciterName(chosen) : say('Sipas sures', 'By surah') }} />
      <Stack.SearchBar
        placement="stacked"
        placeholder={say('Kërko suren', 'Search for a surah')}
        cancelButtonText={say('Anulo', 'Cancel')}
        autoCapitalize="none"
        hideWhenScrolling={false}
        onChangeText={(event) => setSearch(event.nativeEvent.text)}
      />
      <FlatList
        data={found}
        keyExtractor={(surah) => String(surah.number)}
        renderItem={({ item }) => <SurahRow surah={item} onPress={() => open(item)} />}
        ListEmptyComponent={<Text style={{ color: colors.muted, textAlign: 'center', paddingVertical: 48 }}>{say(`Nuk ka sure me emrin „${search.trim()}“.`, `There is no surah called “${search.trim()}”.`)}</Text>}
        contentInsetAdjustmentBehavior="automatic"
        keyboardDismissMode="on-drag"
        keyboardShouldPersistTaps="handled"
        indicatorStyle="white"
        initialNumToRender={14}
        contentContainerStyle={{ gap: 8, paddingHorizontal: 16, paddingTop: 8, paddingBottom: 20 + room }}
      />
    </>
  );
}

function SurahRow({ surah, onPress }: { surah: Surah; onPress: () => void }) {
  const texts = useTexts();
  const name = texts.surah(surah);
  const note = texts.surahNote(surah);
  return (
    <Press
      onPress={onPress}
      accessibilityLabel={`${surah.number}, ${name}, ${note}`}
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
        <Text numberOfLines={1} style={{ fontSize: 16, fontWeight: '600' }}>{name}</Text>
        <Text numberOfLines={1} style={{ fontSize: 14, color: colors.faint }}>{note}</Text>
      </View>
      <Text maxFontSizeMultiplier={1.1} style={{ fontFamily: ARABIC, fontSize: 21, lineHeight: 36, color: colors.sky }}>{surah.arabic}</Text>
    </Press>
  );
}

function matches(surah: Surah, search: string) {
  const typed = search.trim();
  const wanted = plain(typed);
  return typed === '' || String(surah.number) === typed || (wanted !== '' && plain(`Surah ${surah.english} ${surah.name}`).includes(wanted)) || surah.arabic.includes(typed);
}
