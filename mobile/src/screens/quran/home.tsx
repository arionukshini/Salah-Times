import * as Haptics from 'expo-haptics';
import { router, Stack, useFocusEffect } from 'expo-router';
import { useCallback, useEffect, useState } from 'react';
import { FlatList, Pressable, ScrollView, View } from 'react-native';

import { Chip } from '@/components/chip';
import { FillBar } from '@/components/fill-bar';
import { Icon, type IconName } from '@/components/icon';
import { usePlayerRoom } from '@/components/mini-player';
import { PlaceRow, PlaceTile } from '@/components/place-row';
import { Press } from '@/components/press';
import { Segments } from '@/components/segments';
import { StarArt } from '@/components/star-art';
import { Text } from '@/components/text';
import { refreshSync } from '@/device-sync';
import { useNow } from '@/hooks/use-now';
import { daysText, hasanatText, shortText, surahText, timeText, versesText } from '@/quran/labels';
import { juzPlaces, savedPlaces, searchPlaces, surahPlaces, type Place } from '@/quran/places';
import { placeOf, readerSettings, saveReader, useReader } from '@/quran/reader-settings';
import { dayKey, readingLog, readOn, readSince, sinceMonday, streakOf, wasRead } from '@/quran/reading-log';
import { COUNT, findVerse, JUZS } from '@/quran/verses';
import { openText } from '@/quran/words';
import { useStore } from '@/store';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

const SOFT = 'rgba(255, 255, 255, 0.8)';
const ORANGE = '#FF9F5A';

type Kind = 'surahs' | 'juzs' | 'saved';

/** One under the other, or two in a row. */
const rowsOf = (places: Place[], grid: boolean) => (grid ? Array.from({ length: Math.ceil(places.length / 2) }, (_, row) => places.slice(row * 2, row * 2 + 2)) : places.map((place) => [place]));

/** To the reader, at this verse, or on with the main recitation. */
const read = (mark?: string) => router.push({ pathname: '/lexo', params: mark ? { ajeti: mark } : {} });

/** The first page of the Quran: the goal, the days, the numbers, and everything there is to read. */
export function QuranHome() {
  const texts = useTexts();
  const { say } = texts;
  const bookmarks = useStore(readerSettings, (settings) => settings.bookmarks);
  const grid = useStore(readerSettings, (settings) => settings.surahGrid);
  const main = useStore(readerSettings, ({ place }) => Number(place.split(':')[0]));
  const [kind, setKind] = useState<Kind>('surahs');
  const [search, setSearch] = useState('');
  const room = usePlayerRoom();
  const searching = search.trim() !== '';
  const places = searching ? searchPlaces(search, texts) : kind === 'surahs' ? surahPlaces(texts) : kind === 'juzs' ? juzPlaces(texts) : savedPlaces(bookmarks, texts);
  // What was found and the bookmarks need their second line.
  const tiles = grid && !searching && kind !== 'saved';

  // So the first verse is there as soon as the reader opens.
  useEffect(() => void openText(), []);
  useFocusEffect(useCallback(() => refreshSync(), []));

  const open = (item: Place) => read(item.verse.mark);

  return (
    <>
      <Stack.SearchBar
        placement="stacked"
        placeholder={say('Surja ose ajeti, p.sh. 2:255', 'Surah or verse, like 2:255')}
        cancelButtonText={say('Anulo', 'Cancel')}
        autoCapitalize="none"
        hideWhenScrolling={false}
        onChangeText={(event) => setSearch(event.nativeEvent.text)}
        onSearchButtonPress={() => places[0] && searching && open(places[0])}
      />
      <FlatList
        data={rowsOf(places, tiles)}
        keyExtractor={([item]) => `${tiles ? 'two ' : ''}${item.id}`}
        renderItem={({ item: row }) => {
          const isMain = (item: Place) => !searching && kind === 'surahs' && item.number === main;
          if (!tiles) return <PlaceRow {...row[0]} marked={isMain(row[0])} onPress={() => open(row[0])} />;
          return (
            <View style={{ flexDirection: 'row', gap: 6 }}>
              {row.map((item) => (
                <PlaceTile key={item.id} number={item.number} name={item.short} note={item.note} marked={isMain(item)} onPress={() => open(item)} />
              ))}
            </View>
          );
        }}
        ListHeaderComponent={searching ? undefined : <Overview kind={kind} onKind={setKind} />}
        ListEmptyComponent={
          <Text style={{ color: colors.muted, textAlign: 'center', paddingVertical: 40, paddingHorizontal: 24 }}>
            {searching
              ? say('Nuk u gjet asgjë.', 'Nothing was found.')
              : say('Ende nuk ke shënuar asnjë ajet. Shtyp shenjën te ajeti që do ta gjesh përsëri.', 'No bookmarks yet. Press the bookmark on a verse you want to find again.')}
          </Text>
        }
        contentInsetAdjustmentBehavior="automatic"
        keyboardDismissMode="on-drag"
        keyboardShouldPersistTaps="handled"
        indicatorStyle="white"
        initialNumToRender={8}
        maxToRenderPerBatch={16}
        contentContainerStyle={{ gap: 6, paddingHorizontal: 16, paddingTop: 8, paddingBottom: 20 + room }}
      />
    </>
  );
}

function Overview({ kind, onKind }: { kind: Kind; onKind: (kind: Kind) => void }) {
  const { say } = useTexts();
  useNow('minute'); // a new day begins at midnight
  const day = dayKey();
  return (
    <View style={{ gap: 12, paddingBottom: 6 }}>
      <Goal day={day} />
      <Streak day={day} />
      <Numbers day={day} />
      <Shortcuts />
      <Press
        onPress={() => router.push('/kurani/audio')}
        accessibilityLabel={say('Dëgjo recitime', 'Listen to recitations')}
        style={{ flexDirection: 'row', alignItems: 'center', gap: 12, padding: 12, paddingRight: 16, borderRadius: 20, borderCurve: 'continuous', borderWidth: 1, borderColor: colors.line, backgroundColor: colors.panel }}>
        <View style={{ width: 42, height: 42, borderRadius: 14, borderCurve: 'continuous', backgroundColor: colors.accentSoft, alignItems: 'center', justifyContent: 'center' }}>
          <Icon name="headphones" color={colors.sky} />
        </View>
        <View style={{ flex: 1 }}>
          <Text style={{ fontSize: 16, fontWeight: '600' }}>{say('Dëgjo recitime', 'Listen to recitations')}</Text>
          <Text style={{ fontSize: 14, color: colors.faint }}>{say('Të zgjedhura, edhe pa internet', 'Hand-picked, also without internet')}</Text>
        </View>
        <Icon name="right" size={15} color={colors.faint} weight="semibold" />
      </Press>
      <View style={{ flexDirection: 'row', alignItems: 'center', gap: 8, paddingTop: 6 }}>
        <View style={{ flex: 1 }}>
          <Segments
            items={[
              { id: 'surahs', label: say('Suret', 'Surahs') },
              { id: 'juzs', label: say('Xhuzet', 'Juzs') },
              { id: 'saved', label: say('Të shënuarat', 'Bookmarks') },
            ]}
            chosen={kind}
            onChoose={onKind}
          />
        </View>
        <ViewButton disabled={kind === 'saved'} />
      </View>
    </View>
  );
}

/** Between two columns with the names and a list that also says more about each. */
function ViewButton({ disabled }: { disabled: boolean }) {
  const { say } = useTexts();
  const grid = useStore(readerSettings, (settings) => settings.surahGrid);
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={grid ? say('Shfaqe si listë', 'Show as a list') : say('Shfaqe në dy kolona', 'Show in two columns')}
      disabled={disabled}
      hitSlop={4}
      onPress={() => {
        void Haptics.selectionAsync();
        saveReader({ surahGrid: !grid });
      }}
      style={({ pressed }) => ({ width: 46, height: 46, borderRadius: 23, borderWidth: 1, borderColor: colors.line, backgroundColor: colors.panel, alignItems: 'center', justifyContent: 'center', opacity: disabled ? 0.35 : pressed ? 0.5 : 1 })}>
      <Icon name={grid ? 'list' : 'grid'} size={19} color={colors.sky} weight="medium" />
    </Pressable>
  );
}

// The reader counts every second while it is open over this page. So each part only follows what it shows.

/** The goal of today and the place in the Quran. */
function Goal({ day }: { day: string }) {
  const { say } = useTexts();
  const settings = useReader();
  const verses = useStore(readingLog, (log) => readOn(log, day).verses);
  const place = placeOf(settings);
  const share = place.index / COUNT;
  const note =
    verses >= settings.goal
      ? say('MashaAllah, e arrite për sot.', 'MashaAllah, you reached it today.')
      : verses > 0
        ? say(`Edhe ${versesText(settings.goal - verses, say)} për sot.`, `${versesText(settings.goal - verses, say)} to go today.`)
        : say('Sot ende nuk ke lexuar.', 'You have not read today yet.');
  return (
    <View style={{ padding: 20, gap: 16, borderRadius: 28, borderCurve: 'continuous', overflow: 'hidden' }}>
      <StarArt seed={4} bright />
      <View style={{ flexDirection: 'row', gap: 12 }}>
        <View style={{ flex: 1, gap: 2 }}>
          <Text accessibilityRole="header" style={{ fontSize: 23, fontWeight: '700', color: '#FFFFFF' }}>{say('Qëllimi i ditës', 'Daily goal')}</Text>
          <Text style={{ fontSize: 15, color: SOFT }}>{note}</Text>
        </View>
        <View style={{ alignItems: 'flex-end' }}>
          <Text maxFontSizeMultiplier={1.1} style={{ fontSize: 32, lineHeight: 38, fontWeight: '700', color: '#FFFFFF', fontVariant: ['tabular-nums'] }}>{verses}/{settings.goal}</Text>
          <Text style={{ fontSize: 14, color: SOFT }}>{say('ajete sot', 'verses today')}</Text>
        </View>
      </View>
      <FillBar share={verses / settings.goal} height={12} color="#FFFFFF" name={say('Qëllimi i ditës', 'Daily goal')} />
      <View style={{ gap: 8 }}>
        <View style={{ flexDirection: 'row', alignItems: 'center', gap: 8 }}>
          <View style={{ flex: 1, gap: 1 }}>
            <Text style={{ fontSize: 14, color: SOFT }}>{say('Leximi kryesor', 'Main recitation')}</Text>
            <Text numberOfLines={1} style={{ fontSize: 16, fontWeight: '600', color: '#FFFFFF' }}>
              {surahText(place.surah)}, {place.ayah}/{place.surah.ayahs}
            </Text>
          </View>
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={say('Ndrysho vendin e leximit kryesor', 'Change the place of the main recitation')}
            onPress={() => router.push({ pathname: '/kurani/zgjidh', params: { cfare: 'vendi' } })}
            hitSlop={6}
            style={({ pressed }) => ({ width: 36, height: 36, borderRadius: 18, alignItems: 'center', justifyContent: 'center', backgroundColor: 'rgba(255, 255, 255, 0.16)', opacity: pressed ? 0.6 : 1 })}>
            <Icon name="edit" size={16} color="#FFFFFF" weight="medium" />
          </Pressable>
        </View>
        <FillBar share={share} height={6} color="rgba(255, 255, 255, 0.75)" name={say('Sa e ke lexuar Kuranin', 'How much of the Quran you have read')} />
        <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
          <Text style={{ fontSize: 14, color: SOFT, fontVariant: ['tabular-nums'] }}>{say('Xhuzi', 'Juz')} {place.juz}/{JUZS}</Text>
          <Text style={{ fontSize: 14, color: SOFT, fontVariant: ['tabular-nums'] }}>{(share * 100).toFixed(1)}%</Text>
        </View>
      </View>
      <Press
        onPress={() => {
          void Haptics.impactAsync(Haptics.ImpactFeedbackStyle.Light);
          read();
        }}
        style={{ height: 52, borderRadius: 26, flexDirection: 'row', gap: 10, alignItems: 'center', justifyContent: 'center', backgroundColor: colors.night }}>
        <Icon name="book" size={20} color="#FFFFFF" />
        <Text style={{ fontSize: 17, fontWeight: '600', color: '#FFFFFF' }}>{place.index === 0 ? say('Lexo Kuranin', 'Read the Quran') : say('Vazhdo leximin', 'Keep reading')}</Text>
      </Press>
    </View>
  );
}

const card = { padding: 16, gap: 14, borderRadius: 26, borderCurve: 'continuous', borderWidth: 1, borderColor: colors.line, backgroundColor: colors.panel } as const;

/** The days in a row, and the ones of this week. */
function Streak({ day }: { day: string }) {
  const { say } = useTexts();
  const streak = useStore(readingLog, streakOf);
  const today = (new Date(day).getUTCDay() + 6) % 7;
  const week = useStore(readingLog, (log) => Array.from({ length: today + 1 }, (_, index) => (wasRead(log, dayKey(index - today)) ? 'x' : '-')).join(''));
  const letters = say('HMMEPSD', 'MTWTFSS');
  const names = [
    ['e hënë', 'Monday'], ['e martë', 'Tuesday'], ['e mërkurë', 'Wednesday'], ['e enjte', 'Thursday'], ['e premte', 'Friday'], ['e shtunë', 'Saturday'], ['e diel', 'Sunday'],
  ];
  return (
    <View style={card}>
      <View accessible style={{ flexDirection: 'row', alignItems: 'center', gap: 12 }}>
        <View style={{ width: 42, height: 42, borderRadius: 14, borderCurve: 'continuous', backgroundColor: 'rgba(255, 159, 90, 0.18)', alignItems: 'center', justifyContent: 'center' }}>
          <Icon name="flame" color={streak > 0 ? ORANGE : colors.faint} />
        </View>
        <View style={{ flex: 1 }}>
          <Text style={{ fontSize: 19, fontWeight: '700' }}>{daysText(streak, say)}</Text>
          <Text style={{ fontSize: 14, color: colors.faint }}>{say('radhazi', 'in a row')}</Text>
        </View>
      </View>
      <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
        {names.map(([albanian, english], index) => {
          const read = week[index] === 'x';
          return (
            <View
              key={english}
              accessible
              accessibilityLabel={`${say(albanian, english)}, ${read ? say('lexove', 'you read') : say('nuk lexove', 'you did not read')}`}
              style={{
                width: 36,
                height: 36,
                borderRadius: 18,
                borderWidth: 1.5,
                borderColor: read || index === today ? colors.accent : colors.line,
                backgroundColor: read ? colors.accent : 'transparent',
                alignItems: 'center',
                justifyContent: 'center',
              }}>
              <Text maxFontSizeMultiplier={1} style={{ fontSize: 14, fontWeight: '600', color: read ? '#FFFFFF' : index === today ? colors.sky : colors.faint }}>{letters[index]}</Text>
            </View>
          );
        })}
      </View>
    </View>
  );
}

function Numbers({ day }: { day: string }) {
  const { say } = useTexts();
  const hideHasanat = useStore(readerSettings, (settings) => settings.hideHasanat);
  const [span, setSpan] = useState<'today' | 'week' | 'all'>('today');
  const first = span === 'today' ? day : span === 'week' ? dayKey(-sinceMonday()) : '';
  const hasanat = useStore(readingLog, (log) => readSince(log, first).hasanat);
  const verses = useStore(readingLog, (log) => readSince(log, first).verses);
  const pages = useStore(readingLog, (log) => readSince(log, first).pages);
  const time = useStore(readingLog, (log) => timeText(readSince(log, first).seconds, say));
  return (
    <View style={[card, { padding: 12, gap: 10 }]}>
      <Segments
        items={[
          { id: 'today', label: say('Sot', 'Today') },
          { id: 'week', label: say('Java', 'Week') },
          { id: 'all', label: say('Gjithsej', 'All') },
        ]}
        chosen={span}
        onChoose={setSpan}
      />
      <View style={{ flexDirection: 'row', gap: 10 }}>
        <NumberTile
          icon="hearted"
          color="255, 107, 157"
          name={say('Hasanate', 'Hasanat')}
          value={hasanatText(hasanat, hideHasanat)}
          end={hideHasanat ? 'hidden' : 'shown'}
          hint={hideHasanat ? say('Shfaqe numrin', 'Show the number') : say('Fshihe numrin', 'Hide the number')}
          onPress={() => {
            void Haptics.selectionAsync();
            saveReader({ hideHasanat: !hideHasanat });
          }}
        />
        <NumberTile icon="verses" color="90, 169, 255" name={say('Ajete', 'Verses')} value={String(verses)} />
      </View>
      <View style={{ flexDirection: 'row', gap: 10 }}>
        <NumberTile icon="clock" color="255, 159, 90" name={say('Koha', 'Time')} value={time} />
        <NumberTile icon="pages" color="61, 220, 151" name={say('Faqe', 'Pages')} value={String(pages)} />
      </View>
    </View>
  );
}

type TileProps = { icon: IconName; color: string; name: string; value: string; /** In its corner, when a tap does something. */ end?: IconName; hint?: string; onPress?: () => void };

function NumberTile({ icon, color, name, value, end, hint, onPress }: TileProps) {
  return (
    <Pressable
      accessible
      accessibilityRole={onPress ? 'button' : undefined}
      accessibilityLabel={`${name}: ${value}`}
      accessibilityHint={hint}
      disabled={!onPress}
      onPress={onPress}
      style={({ pressed }) => ({ flex: 1, flexDirection: 'row', alignItems: 'center', gap: 12, padding: 14, borderRadius: 18, borderCurve: 'continuous', borderWidth: 1, borderColor: `rgba(${color}, 0.32)`, backgroundColor: `rgba(${color}, 0.09)`, opacity: pressed ? 0.6 : 1 })}>
      <Icon name={icon} size={22} color={`rgb(${color})`} />
      <View style={{ flex: 1 }}>
        <Text numberOfLines={1} adjustsFontSizeToFit minimumFontScale={0.7} style={{ fontSize: 19, fontWeight: '700', fontVariant: ['tabular-nums'] }}>{value}</Text>
        <Text numberOfLines={1} style={{ fontSize: 14, color: colors.muted }}>{name}</Text>
      </View>
      {end && (
        <View style={{ position: 'absolute', top: 10, right: 10 }}>
          <Icon name={end} size={14} color={colors.faint} />
        </View>
      )}
    </Pressable>
  );
}

/** What the user reads often. */
function Shortcuts() {
  const { say } = useTexts();
  const shortcuts = useStore(readerSettings, (settings) => settings.shortcuts);
  const verses = shortcuts.map(findVerse).filter((verse) => verse !== null);
  const change = say('Zgjidh shkurtoret', 'Choose your shortcuts');
  const choose = () => router.push({ pathname: '/kurani/zgjidh', params: { cfare: 'shkurtoret' } });
  return (
    <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ marginHorizontal: -16 }} contentContainerStyle={{ gap: 8, paddingHorizontal: 16 }}>
      {verses.map((verse) => (
        <Chip key={verse.mark} label={shortText(verse, say)} onPress={() => read(verse.mark)} />
      ))}
      <Chip label={verses.length === 0 ? change : undefined} name={change} icon="edit" onPress={choose} />
    </ScrollView>
  );
}
