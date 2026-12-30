import { router, Stack } from 'expo-router';
import { useState } from 'react';
import { FlatList, View } from 'react-native';

import { DuaCard } from '@/components/dua-card';
import { FillBar } from '@/components/fill-bar';
import { Icon } from '@/components/icon';
import { usePlayerRoom } from '@/components/mini-player';
import { Press } from '@/components/press';
import { StarArt } from '@/components/star-art';
import { Text } from '@/components/text';
import { doneToday, dueNow, duaOf, isComplete, streakOf, totalOf, upcoming } from '@/duas/daily';
import { CATEGORIES, duasIn, searchDuas, type Category } from '@/duas/duas';
import { minutesText, nameOf } from '@/duas/moments';
import { useDaily } from '@/hooks/use-dua-clock';
import { useSettings } from '@/hooks/use-settings';
import { daysText } from '@/quran/labels';
import { useTexts } from '@/texts';
import { ARABIC, colors } from '@/theme';

const GAP = 12;
const SOFT = 'rgba(255, 255, 255, 0.8)';

/** The daily rundown, the eight groups, and a search through all duas. */
export function Duas() {
  const { say } = useTexts();
  const [search, setSearch] = useState('');
  const room = usePlayerRoom();
  const searching = search.trim() !== '';
  return (
    <>
      <Stack.SearchBar
        placement="stacked"
        placeholder={say('Kërko: ushqimi, gjumi, stresi…', 'Search: food, sleep, stress…')}
        cancelButtonText={say('Anulo', 'Cancel')}
        autoCapitalize="none"
        hideWhenScrolling={false}
        onChangeText={(event) => setSearch(event.nativeEvent.text)}
      />
      <FlatList
        data={searching ? searchDuas(search) : []}
        keyExtractor={({ id }) => id}
        renderItem={({ item }) => <DuaCard dua={item} />}
        ListHeaderComponent={searching ? undefined : <Groups />}
        ListEmptyComponent={searching ? <Text style={{ color: colors.muted, textAlign: 'center', paddingVertical: 48 }}>{say('Nuk u gjet asnjë dua.', 'No dua was found.')}</Text> : undefined}
        contentInsetAdjustmentBehavior="automatic"
        keyboardDismissMode="on-drag"
        keyboardShouldPersistTaps="handled"
        indicatorStyle="white"
        initialNumToRender={4}
        contentContainerStyle={{ gap: GAP, paddingHorizontal: 16, paddingTop: 8, paddingBottom: 20 + room }}
      />
    </>
  );
}

function Groups() {
  return (
    <View style={{ gap: GAP }}>
      <TodayCard />
      <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: GAP }}>
        {CATEGORIES.map((category) => (
          // Two in a row, on every iPhone.
          <View key={category.id} style={{ flexBasis: '40%', flexGrow: 1 }}>
            <GroupTile category={category} />
          </View>
        ))}
      </View>
    </View>
  );
}

function TodayCard() {
  const { say } = useTexts();
  const settings = useSettings();
  const { value, clock } = useDaily();
  const done = doneToday(value);
  const total = totalOf(value);
  const streak = streakOf(value);
  const due = dueNow(value, clock)[0];
  const next = upcoming(value, clock);
  const note =
    total === 0
      ? say('Zgjidh duatë që do t’i thuash çdo ditë', 'Choose the duas you want to say every day')
      : isComplete(value)
        ? say('I the të gjitha sot. MashaAllah!', 'You said all of them today. MashaAllah!')
        : due
          ? `${say('Tani', 'Now')}: ${nameOf(due.moment, settings)}, ${say(duaOf(due.entry).name, duaOf(due.entry).english)}`
          : next
            ? `${say('Më pas', 'Next')}: ${nameOf(next.moment, settings)}, ${minutesText(next.at)}`
            : '';
  return (
    <Press onPress={() => router.push(total === 0 ? '/duate/plani' : '/duate/dita')} accessibilityLabel={`${say('Duatë e ditës', 'Daily duas')}, ${note}`} style={{ padding: 20, gap: 16, borderRadius: 28, borderCurve: 'continuous', overflow: 'hidden' }}>
      <StarArt seed={6} bright />
      <View style={{ flexDirection: 'row', gap: 12 }}>
        <View style={{ flex: 1, gap: 2 }}>
          <Text style={{ fontSize: 23, fontWeight: '700', color: '#FFFFFF' }}>{say('Duatë e ditës', 'Daily duas')}</Text>
          <Text numberOfLines={2} style={{ fontSize: 15, color: SOFT }}>{note}</Text>
        </View>
        {streak > 0 && (
          <View style={{ flexDirection: 'row', alignItems: 'center', gap: 6, alignSelf: 'flex-start', height: 34, paddingHorizontal: 12, borderRadius: 17, backgroundColor: 'rgba(255, 255, 255, 0.16)' }}>
            <Icon name="flame" size={15} color="#FFFFFF" />
            <Text style={{ fontSize: 14, fontWeight: '600', color: '#FFFFFF' }}>{daysText(streak, say)}</Text>
          </View>
        )}
      </View>
      {total > 0 && (
        <View style={{ gap: 8 }}>
          <FillBar share={done / total} height={10} color="#FFFFFF" name={say('Duatë e ditës', 'Daily duas')} />
          <Text style={{ fontSize: 14, color: SOFT, fontVariant: ['tabular-nums'] }}>{done} {say('nga', 'of')} {total}</Text>
        </View>
      )}
    </Press>
  );
}

function GroupTile({ category }: { category: Category }) {
  const { say } = useTexts();
  const name = say(category.albanian, category.english);
  const note = `${duasIn(category.id).length} ${say('dua', 'duas')}`;
  return (
    <Press
      onPress={() => router.push({ pathname: '/duate/grupi', params: { id: category.id } })}
      accessibilityLabel={`${name}, ${note}`}
      style={{ minHeight: 138, padding: 16, borderRadius: 24, borderCurve: 'continuous', overflow: 'hidden', justifyContent: 'space-between' }}>
      {(pressed) => (
        <>
          <StarArt seed={category.seed} bright={pressed} />
          <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
            <View style={{ width: 40, height: 40, borderRadius: 13, borderCurve: 'continuous', backgroundColor: 'rgba(255, 255, 255, 0.1)', alignItems: 'center', justifyContent: 'center' }}>
              <Icon name={category.icon} size={20} color="#FFFFFF" />
            </View>
            <Text maxFontSizeMultiplier={1} style={{ fontFamily: ARABIC, fontSize: 21, lineHeight: 36, color: '#FFFFFF', opacity: 0.35 }}>{category.arabic}</Text>
          </View>
          <View>
            <Text numberOfLines={2} style={{ fontSize: 17, fontWeight: '700', color: '#FFFFFF' }}>{name}</Text>
            <Text style={{ fontSize: 14, color: colors.sky }}>{note}</Text>
          </View>
        </>
      )}
    </Press>
  );
}
