import * as Haptics from 'expo-haptics';
import { router, Stack } from 'expo-router';
import { useEffect, useState, type ReactNode } from 'react';
import { ActivityIndicator, Pressable, SectionList, View } from 'react-native';

import { choose } from '@/choose';
import { Cover } from '@/components/cover';
import { DownloadButton } from '@/components/download-button';
import { Icon, type IconName } from '@/components/icon';
import { usePlayerRoom } from '@/components/mini-player';
import { PlayingBars } from '@/components/playing-bars';
import { Press } from '@/components/press';
import { Text } from '@/components/text';
import { deleteDownload, download, downloads, stopAll, stopDownload, useDownload } from '@/recitations/downloads';
import { openList, recitations, sorted, type Recitation } from '@/recitations/list';
import { play, player, playShuffled } from '@/recitations/player';
import { remember, remembered, toggleFavorite, type Sort } from '@/recitations/remembered';
import { useStore } from '@/store';
import { clock, plain, size, useTexts } from '@/texts';
import { colors } from '@/theme';

type Texts = ReturnType<typeof useTexts>;

/** The hand-picked recordings: sorted, searched, played and downloaded from here. */
export function Recitations() {
  const texts = useTexts();
  const { say } = texts;
  const room = usePlayerRoom();
  const items = useStore(recitations, (list) => list.items);
  const sort = useStore(remembered, (value) => value.sort);
  const reversed = useStore(remembered, (value) => value.reversed);
  const favorites = useStore(remembered, (value) => value.favorites);
  const [search, setSearch] = useState('');
  const [onlyFavorites, setOnlyFavorites] = useState(false);
  const [onlySaved, setOnlySaved] = useState(false);
  // Only this filter has to know about all files, and not on each step of a download.
  const saved = useStore(downloads, ({ files }) =>
    onlySaved ? Object.keys(files).filter((hash) => files[hash].state === 'saved').sort().join(' ') : '',
  );

  useEffect(() => void openList(), []);
  if (items.length === 0) return <Empty />;

  const shown = sorted(items, sort, reversed)
    .filter((item) => !onlyFavorites || favorites.includes(item.id))
    .filter((item) => !onlySaved || saved.includes(item.hash))
    .filter((item) => matches(item, search));
  const sections = groupsOf(shown, sort, texts);

  const start = (group: Recitation[], item: Recitation) => {
    void Haptics.selectionAsync();
    if (player.get().current !== item) play(group, item);
    router.push('/luajtesi');
  };

  return (
    <>
      <SortMenu sort={sort} reversed={reversed} />
      <Stack.SearchBar
        placement="stacked"
        placeholder={say('Kërko suren ose recituesin', 'Search surahs and reciters')}
        cancelButtonText={say('Anulo', 'Cancel')}
        autoCapitalize="none"
        hideWhenScrolling={false}
        onChangeText={(event) => setSearch(event.nativeEvent.text)}
      />
      <SectionList
        sections={sections}
        keyExtractor={(item) => item.id}
        renderItem={({ item }) => <Row item={item} onPress={() => start(shown, item)} />}
        renderSectionHeader={({ section }) =>
          section.title ? <GroupTitle title={section.title} note={summary(section.data, texts)} onPlay={() => start(section.data, section.data[0])} /> : null
        }
        ListHeaderComponent={
          <Tools
            shown={shown}
            onlyFavorites={onlyFavorites}
            onlySaved={onlySaved}
            onFavorites={() => setOnlyFavorites(!onlyFavorites)}
            onSaved={() => setOnlySaved(!onlySaved)}
          />
        }
        ListEmptyComponent={<Nothing search={search.trim()} onlySaved={onlySaved} />}
        stickySectionHeadersEnabled={false}
        contentInsetAdjustmentBehavior="automatic"
        keyboardDismissMode="on-drag"
        keyboardShouldPersistTaps="handled"
        indicatorStyle="white"
        initialNumToRender={12}
        windowSize={9}
        contentContainerStyle={{ paddingHorizontal: 16, paddingTop: 8, paddingBottom: 20 + room }}
      />
    </>
  );
}

function SortMenu({ sort, reversed }: { sort: Sort; reversed: boolean }) {
  const { say } = useTexts();
  const sorts: [Sort, string][] = [
    ['surah', say('Surja', 'Surah')],
    ['reciter', say('Recituesi', 'Reciter')],
    ['length', say('Kohëzgjatja', 'Length')],
  ];
  return (
    <Stack.Toolbar placement="right">
      <Stack.Toolbar.Menu icon="arrow.up.arrow.down" title={say('Rendit sipas', 'Sort by')} accessibilityLabel={say('Rendit sipas', 'Sort by')}>
        {sorts.map(([value, label]) => (
          <Stack.Toolbar.MenuAction key={value} isOn={value === sort} onPress={() => remember({ sort: value, reversed: false })}>
            {label}
          </Stack.Toolbar.MenuAction>
        ))}
        <Stack.Toolbar.Menu inline>
          <Stack.Toolbar.MenuAction icon="arrow.up.arrow.down" isOn={reversed} onPress={() => remember({ reversed: !reversed })}>
            {say('Ktheje renditjen', 'Reverse the order')}
          </Stack.Toolbar.MenuAction>
        </Stack.Toolbar.Menu>
      </Stack.Toolbar.Menu>
    </Stack.Toolbar>
  );
}

type ToolsProps = { shown: Recitation[]; onlyFavorites: boolean; onlySaved: boolean; onFavorites: () => void; onSaved: () => void };

function Tools({ shown, onlyFavorites, onlySaved, onFavorites, onSaved }: ToolsProps) {
  const texts = useTexts();
  const { say } = texts;
  const left = useStore(downloads, ({ files }) => Object.values(files).filter((file) => file.state !== 'saved').length);
  const missing = useStore(downloads, ({ files }) => shown.reduce((sum, item) => sum + (files[item.hash] ? 0 : item.bytes), 0));
  const online = useStore(downloads, (value) => value.online);
  const diskFull = useStore(downloads, (value) => value.diskFull);

  const downloadAll = () => {
    void Haptics.selectionAsync();
    if (left > 0) return stopAll();
    const label = `${say('Shkarko', 'Download')} ${size(missing)}`;
    choose([{ label, onPress: () => download(shown) }], say('Të gjitha recitimet në këtë listë', 'All recitations in this list'));
  };

  return (
    <View style={{ gap: 12, paddingBottom: 14 }}>
      <View style={{ flexDirection: 'row', gap: 8 }}>
        <Pill
          icon="shuffle"
          label={say('Luaj përzier', 'Shuffle play')}
          filled
          disabled={shown.length === 0}
          onPress={() => {
            playShuffled(shown);
            router.push('/luajtesi');
          }}
        />
        {(left > 0 || missing > 0) && (
          <Pill
            icon={left > 0 ? 'stop' : 'download'}
            label={left > 0 ? `${left} ${say('mbeten', 'left')}` : size(missing)}
            name={left > 0 ? say('Ndalo shkarkimet', 'Stop the downloads') : say('Shkarko krejt listën', 'Download the whole list')}
            onPress={downloadAll}
          />
        )}
        <View style={{ flexDirection: 'row', gap: 8, marginLeft: 'auto' }}>
          <Toggle icon={onlyFavorites ? 'hearted' : 'heart'} name={say('Vetëm të preferuarat', 'Only favorites')} on={onlyFavorites} onPress={onFavorites} />
          <Toggle icon="saved" name={say('Vetëm të shkarkuarat', 'Only downloaded')} on={onlySaved} onPress={onSaved} />
        </View>
      </View>
      {(diskFull || (left > 0 && !online)) && (
        <View style={{ flexDirection: 'row', gap: 10, padding: 14, borderRadius: 16, borderCurve: 'continuous', backgroundColor: colors.accentSoft }}>
          <Icon name={diskFull ? 'warning' : 'offline'} size={18} color={colors.sky} />
          <Text style={{ flex: 1, fontSize: 15, color: colors.sky }}>
            {diskFull
              ? say('Nuk mund të ruhej. Shiko a ka vend të lirë në telefon.', 'It could not be saved. Check if there is free space on the phone.')
              : say('Nuk ka internet. Shkarkimi vazhdon vetë sapo të kthehet lidhja.', 'There is no internet. The download goes on by itself once it is back.')}
          </Text>
        </View>
      )}
      {shown.length > 0 && <Text style={{ fontSize: 14, color: colors.faint, paddingHorizontal: 4 }}>{summary(shown, texts)}</Text>}
    </View>
  );
}

type PillProps = { icon: IconName; label: string; name?: string; filled?: boolean; disabled?: boolean; onPress: () => void };

function Pill({ icon, label, name, filled = false, disabled = false, onPress }: PillProps) {
  const color = filled ? '#FFFFFF' : colors.sky;
  return (
    <Press
      onPress={onPress}
      disabled={disabled}
      accessibilityLabel={name ?? label}
      style={{
        flexDirection: 'row',
        alignItems: 'center',
        gap: 7,
        height: 44,
        paddingHorizontal: 12,
        borderRadius: 22,
        borderWidth: 1,
        borderColor: filled ? colors.accent : colors.line,
        backgroundColor: filled ? colors.accent : colors.panel,
        opacity: disabled ? 0.4 : 1,
      }}>
      <Icon name={icon} size={18} color={color} weight="medium" />
      <Text maxFontSizeMultiplier={1.1} style={{ fontSize: 15, fontWeight: '600', color, fontVariant: ['tabular-nums'] }}>
        {label}
      </Text>
    </Press>
  );
}

function Toggle({ icon, name, on, onPress }: { icon: IconName; name: string; on: boolean; onPress: () => void }) {
  return (
    <Press
      onPress={() => {
        void Haptics.selectionAsync();
        onPress();
      }}
      accessibilityLabel={name}
      accessibilityState={{ selected: on }}
      style={{
        width: 44,
        height: 44,
        borderRadius: 22,
        borderWidth: 1,
        borderColor: on ? colors.accent : colors.line,
        backgroundColor: on ? colors.accent : colors.panel,
        alignItems: 'center',
        justifyContent: 'center',
      }}>
      <Icon name={icon} size={19} color={on ? '#FFFFFF' : colors.sky} />
    </Press>
  );
}

function GroupTitle({ title, note, onPlay }: { title: string; note: string; onPlay: () => void }) {
  const { say } = useTexts();
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', paddingTop: 14, paddingBottom: 10, paddingHorizontal: 4 }}>
      <View style={{ flex: 1 }}>
        <Text accessibilityRole="header" numberOfLines={1} style={{ fontSize: 20, fontWeight: '700' }}>{title}</Text>
        <Text style={{ fontSize: 14, color: colors.faint }}>{note}</Text>
      </View>
      <Press
        onPress={onPlay}
        accessibilityLabel={`${say('Luaj të gjitha', 'Play all')}: ${title}`}
        style={{ width: 44, height: 44, borderRadius: 22, backgroundColor: colors.accent, alignItems: 'center', justifyContent: 'center', paddingLeft: 2 }}>
        <Icon name="play" size={18} color="#FFFFFF" />
      </Press>
    </View>
  );
}

function Row({ item, onPress }: { item: Recitation; onPress: () => void }) {
  const { say, recitation } = useTexts();
  const current = useStore(player, (now) => now.current?.id === item.id);
  const playing = useStore(player, (now) => now.current?.id === item.id && now.playing);
  const favorite = useStore(remembered, (value) => value.favorites.includes(item.id));
  const file = useDownload(item);
  const { name, detail, full, reciter } = recitation(item);

  const more = () => {
    void Haptics.impactAsync(Haptics.ImpactFeedbackStyle.Medium);
    const loads = !file
      ? { label: say('Shkarko', 'Download'), onPress: () => download([item]) }
      : file.state === 'saved'
        ? { label: say('Fshije nga telefoni', 'Delete from the phone'), danger: true, onPress: () => deleteDownload([item]) }
        : { label: say('Ndalo shkarkimin', 'Stop the download'), onPress: () => stopDownload([item]) };
    const hearts = favorite ? say('Hiqe nga të preferuarat', 'Remove from favorites') : say('Shto te të preferuarat', 'Add to favorites');
    choose([{ label: hearts, onPress: () => toggleFavorite(item.id) }, loads], `${full}\n${reciter}`);
  };

  return (
    <View
      style={{
        flexDirection: 'row',
        alignItems: 'center',
        marginBottom: 8,
        paddingRight: 4,
        borderRadius: 18,
        borderCurve: 'continuous',
        borderWidth: 1,
        borderColor: current ? 'rgba(15, 135, 241, 0.7)' : colors.line,
        backgroundColor: current ? colors.raised : colors.panel,
      }}>
      <Pressable
        accessibilityRole="button"
        accessibilityLabel={`${full}, ${reciter}, ${clock(item.seconds)}${favorite ? say(', e preferuar', ', favorite') : ''}`}
        accessibilityState={{ selected: current }}
        onPress={onPress}
        onLongPress={more}
        style={({ pressed }) => ({ flex: 1, flexDirection: 'row', alignItems: 'center', gap: 12, padding: 8, opacity: pressed ? 0.6 : 1 })}>
        <View>
          <Cover item={item} size={52} radius={13} />
          {current && (
            <View style={{ position: 'absolute', inset: 0, borderRadius: 13, borderCurve: 'continuous', backgroundColor: 'rgba(3, 10, 18, 0.6)', alignItems: 'center', justifyContent: 'center' }}>
              <PlayingBars moving={playing} />
            </View>
          )}
        </View>
        <View style={{ flex: 1, gap: 1 }}>
          <Text numberOfLines={1} style={{ fontSize: 16, fontWeight: '600', color: current ? colors.sky : colors.ink }}>
            {name}
            {detail !== '' && <Text style={{ fontSize: 15, fontWeight: '400', color: colors.muted }}> {detail}</Text>}
          </Text>
          <View style={{ flexDirection: 'row', alignItems: 'center', gap: 5 }}>
            {favorite && <Icon name="hearted" size={13} color={colors.sky} />}
            <Text numberOfLines={1} style={{ flex: 1, fontSize: 14, color: colors.faint }}>{reciter}</Text>
            <Text style={{ fontSize: 14, color: colors.faint, fontVariant: ['tabular-nums'] }}>{clock(item.seconds)}</Text>
          </View>
        </View>
      </Pressable>
      <DownloadButton item={item} />
    </View>
  );
}

function Nothing({ search, onlySaved }: { search: string; onlySaved: boolean }) {
  const { say } = useTexts();
  const text = search
    ? say(`Nuk ka recitim për „${search}“.`, `There is no recitation for “${search}”.`)
    : onlySaved
      ? say('Këtu ende nuk ka asgjë të shkarkuar.', 'Nothing is downloaded here yet.')
      : say('Ende nuk ke të preferuara. Shtoji me zemrën te recitimi.', 'No favorites yet. Add them with the heart on a recitation.');
  return <Text style={{ color: colors.muted, textAlign: 'center', paddingVertical: 48, paddingHorizontal: 24 }}>{text}</Text>;
}

/** The first time, until the list is there. */
function Empty() {
  const { say } = useTexts();
  const loading = useStore(recitations, (list) => list.loading);
  let help: ReactNode = <ActivityIndicator color={colors.sky} size="large" />;
  if (!loading) {
    help = (
      <>
        <Icon name="offline" size={40} color={colors.sky} />
        <Text style={{ fontSize: 15, lineHeight: 22, color: colors.muted, textAlign: 'center' }}>
          {say(
            'Lista e recitimeve vjen nga interneti herën e parë. Pastaj hapet edhe pa të.',
            'The list of recitations comes from the internet the first time. After that it opens without it too.',
          )}
        </Text>
        <Press
          onPress={() => void openList()}
          style={{ height: 46, paddingHorizontal: 22, borderRadius: 23, backgroundColor: colors.accent, alignItems: 'center', justifyContent: 'center' }}>
          <Text style={{ fontSize: 16, fontWeight: '600', color: '#FFFFFF' }}>{say('Provo përsëri', 'Try again')}</Text>
        </Press>
      </>
    );
  }
  return (
    <View style={{ flex: 1, alignItems: 'center', justifyContent: 'center', gap: 16, padding: 36 }}>
      <Text accessibilityRole="header" style={{ fontSize: 20, fontWeight: '700' }}>
        {loading ? say('Po ngarkohen recitimet', 'Loading the recitations') : say('Nuk ka internet', 'There is no internet')}
      </Text>
      {help}
    </View>
  );
}

/** Under a title when they are sorted by reciter or length. */
function groupsOf(items: Recitation[], sort: Sort, { say, recitation }: Texts) {
  const groups: { title: string; data: Recitation[] }[] = [];
  const titleOf = (item: Recitation) => {
    if (sort === 'surah') return '';
    if (sort === 'reciter') return recitation(item).reciter;
    const minutes = item.seconds / 60;
    return minutes < 5 ? say('Deri në 5 minuta', 'Up to 5 minutes') : minutes < 20 ? say('5 deri në 20 minuta', '5 to 20 minutes') : say('Mbi 20 minuta', 'Over 20 minutes');
  };
  for (const item of items) {
    const title = titleOf(item);
    const last = groups[groups.length - 1];
    if (last?.title === title) last.data.push(item);
    else groups.push({ title, data: [item] });
  }
  return groups;
}

function summary(items: Recitation[], { say }: Texts) {
  const minutes = Math.round(items.reduce((sum, item) => sum + item.seconds, 0) / 60);
  const count = items.length === 1 ? say('1 recitim', '1 recitation') : `${items.length} ${say('recitime', 'recitations')}`;
  return minutes >= 60 ? `${count}, ${Math.floor(minutes / 60)} ${say('orë', 'h')} ${minutes % 60} min` : `${count}, ${Math.max(1, minutes)} min`;
}

function matches(item: Recitation, search: string) {
  const typed = search.trim();
  if (typed === '') return true;
  if (/^\d+$/.test(typed)) return item.surah === Number(typed);
  const wanted = plain(typed);
  return wanted !== '' && item.search.includes(wanted);
}
