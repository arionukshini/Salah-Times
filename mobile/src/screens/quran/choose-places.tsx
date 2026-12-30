import * as Haptics from 'expo-haptics';
import { router, Stack, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { FlatList, Pressable, View } from 'react-native';

import { Chip } from '@/components/chip';
import { HeaderButton } from '@/components/header-button';
import { PlaceRow } from '@/components/place-row';
import { Segments } from '@/components/segments';
import { Text } from '@/components/text';
import { shortText } from '@/quran/labels';
import { juzPlaces, searchPlaces, surahPlaces, type Place } from '@/quran/places';
import { MOST_SHORTCUTS, saveReader, toggleShortcut, USUAL_SHORTCUTS, useReader } from '@/quran/reader-settings';
import { findVerse } from '@/quran/verses';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

/** Where the main recitation goes on, or which shortcuts there are. */
export function ChoosePlaces() {
  const texts = useTexts();
  const { say } = texts;
  const { cfare } = useLocalSearchParams<{ cfare?: string }>();
  const { place, shortcuts } = useReader();
  const [kind, setKind] = useState<'surahs' | 'juzs'>('surahs');
  const [search, setSearch] = useState('');
  const forShortcuts = cfare === 'shkurtoret';
  const searching = search.trim() !== '';
  const places = searching ? searchPlaces(search, texts) : kind === 'surahs' ? surahPlaces(texts) : juzPlaces(texts);

  const take = ({ verse }: Place) => {
    void Haptics.selectionAsync();
    if (forShortcuts) toggleShortcut(verse.mark);
    else {
      saveReader({ place: verse.mark });
      router.back();
    }
  };

  return (
    <>
      <Stack.Screen options={{ title: forShortcuts ? say('Shkurtoret', 'Shortcuts') : say('Leximi kryesor', 'Main recitation') }} />
      <HeaderButton label={forShortcuts ? say('Gati', 'Done') : say('Anulo', 'Cancel')} onPress={() => router.back()} />
      <Stack.SearchBar
        placement="stacked"
        placeholder={say('Surja ose ajeti, p.sh. 2:255', 'Surah or verse, like 2:255')}
        cancelButtonText={say('Anulo', 'Cancel')}
        autoCapitalize="none"
        hideWhenScrolling={false}
        onChangeText={(event) => setSearch(event.nativeEvent.text)}
      />
      <FlatList
        data={places}
        keyExtractor={(item) => item.id}
        renderItem={({ item }) => <PlaceRow {...item} checked={forShortcuts ? shortcuts.includes(item.verse.mark) : item.verse.mark === place} onPress={() => take(item)} />}
        ListHeaderComponent={
          <View style={{ gap: 12, paddingBottom: 6 }}>
            <Text style={{ fontSize: 15, color: colors.muted }}>
              {forShortcuts
                ? say('Shtyp një sure për ta shtuar ose hequr. Një ajet kërkoje me numra, p.sh. 2:255.', 'Tap a surah to add it or take it out. Find a verse by its numbers, like 2:255.')
                : say('Ku të vazhdojë leximi? Zgjidh një sure ose një xhuz, ose kërko ajetin, p.sh. 18:10.', 'Where should the reading go on? Choose a surah or a juz, or find a verse like 18:10.')}
            </Text>
            {forShortcuts && !searching && <Chosen />}
            {!searching && (
              <Segments
                items={[
                  { id: 'surahs', label: say('Suret', 'Surahs') },
                  { id: 'juzs', label: say('Xhuzet', 'Juzs') },
                ]}
                chosen={kind}
                onChoose={setKind}
              />
            )}
          </View>
        }
        ListEmptyComponent={<Text style={{ color: colors.muted, textAlign: 'center', paddingVertical: 40 }}>{say('Nuk u gjet asgjë.', 'Nothing was found.')}</Text>}
        contentInsetAdjustmentBehavior="automatic"
        keyboardDismissMode="on-drag"
        keyboardShouldPersistTaps="handled"
        indicatorStyle="white"
        initialNumToRender={12}
        contentContainerStyle={{ gap: 8, paddingHorizontal: 16, paddingTop: 12, paddingBottom: 40 }}
      />
    </>
  );
}

/** The shortcuts there are now. A tap takes one out. */
function Chosen() {
  const { say } = useTexts();
  const { shortcuts } = useReader();
  const verses = shortcuts.map(findVerse).filter((verse) => verse !== null);
  return (
    <View style={{ gap: 10 }}>
      <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 8 }}>
        {verses.map((verse) => (
          <Chip key={verse.mark} label={shortText(verse, say)} name={`${say('Hiqe: ', 'Take out: ')}${shortText(verse, say)}`} icon="close" onPress={() => toggleShortcut(verse.mark)} />
        ))}
      </View>
      <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
        <Text style={{ fontSize: 14, color: colors.faint, fontVariant: ['tabular-nums'] }}>{verses.length}/{MOST_SHORTCUTS}</Text>
        <Pressable accessibilityRole="button" hitSlop={10} onPress={() => saveReader({ shortcuts: USUAL_SHORTCUTS })}>
          <Text style={{ fontSize: 15, fontWeight: '600', color: colors.sky }}>{say('Si në fillim', 'Reset')}</Text>
        </Pressable>
      </View>
    </View>
  );
}
