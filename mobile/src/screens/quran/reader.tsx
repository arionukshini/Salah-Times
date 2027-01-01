import * as Haptics from 'expo-haptics';
import { activateKeepAwakeAsync, deactivateKeepAwake } from 'expo-keep-awake';
import { router, useLocalSearchParams } from 'expo-router';
import { useEffect, useRef, useState, type ComponentRef } from 'react';
import { ActivityIndicator, AppState, Pressable, ScrollView, View, type TextStyle } from 'react-native';
import Animated, { FadeIn, FadeInLeft, FadeInRight } from 'react-native-reanimated';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { FillBar } from '@/components/fill-bar';
import { Icon, type IconName } from '@/components/icon';
import { Press } from '@/components/press';
import { Slider } from '@/components/slider';
import { Text } from '@/components/text';
import { ThemeGlow } from '@/components/theme-glow';
import { useLate } from '@/hooks/use-late';
import { hasanatText, surahText, versesText, verseText } from '@/quran/labels';
import { placeOf, readerSettings, saveReader, toggleBookmark, useReader } from '@/quran/reader-settings';
import { closeReading, countTime, finish, goBack, goOn, jumpTo, openReading, reading, switchMain, toggleAgain, toggleAuto, togglePlay, touch } from '@/quran/reading';
import { dayKey, readingLog, readOn } from '@/quran/reading-log';
import { themeOf } from '@/quran/themes';
import { chosenTranslations, useMeaning } from '@/quran/translations';
import { findVerse, leftInJuz, type Verse } from '@/quran/verses';
import { hush, voice } from '@/quran/voice';
import { hasanatOf, openText, quranText, wordsOf } from '@/quran/words';
import { Finish } from '@/screens/quran/finish';
import { useStore } from '@/store';
import { clock, useTexts } from '@/texts';
import { colors, MUSHAF } from '@/theme';

const SOFT = 'rgba(255, 255, 255, 0.72)';

const leave = () => (router.canGoBack() ? router.back() : router.replace('/kurani'));

/** The Quran verse by verse, with its sound and its meaning. */
export function Reader() {
  const { ajeti } = useLocalSearchParams<{ ajeti?: string }>();
  // Not the whole of it, because it counts the seconds.
  const open = useStore(reading, (value) => value.open);
  const finished = useStore(reading, (value) => value.finished);
  const settings = useReader();

  useEffect(() => {
    void openText();
    openReading(ajeti ?? null);
    return closeReading;
  }, [ajeti]);
  useReadingTime();

  return (
    <View style={{ flex: 1, backgroundColor: colors.night }} onTouchStart={touch}>
      <ThemeGlow theme={themeOf(settings)} />
      {open && (finished ? <Finish onClose={leave} /> : <Pages />)}
    </View>
  );
}

/** Counts the time, and keeps the phone from locking while somebody reads. */
function useReadingTime() {
  const [active, setActive] = useState(true);
  useEffect(() => {
    const timer = setInterval(() => setActive(countTime(AppState.currentState === 'active')), 1000);
    return () => clearInterval(timer);
  }, []);
  useEffect(() => {
    if (!active) return;
    void activateKeepAwakeAsync('reader').catch(() => {});
    return () => void deactivateKeepAwake('reader').catch(() => {});
  }, [active]);
}

function Pages() {
  const insets = useSafeAreaInsets();
  const verse = useStore(reading, (value) => value.verse);
  const [pulled, setPulled] = useState<number | null>(null);
  const scroll = useRef<ComponentRef<typeof ScrollView>>(null);

  useEffect(() => scroll.current?.scrollTo({ y: 0, animated: false }), [verse]);

  return (
    <View style={{ flex: 1, paddingTop: insets.top }}>
      <Top verse={verse} ayah={pulled ?? verse.ayah} />
      <ScrollView ref={scroll} indicatorStyle="white" onScrollBeginDrag={touch} contentContainerStyle={{ paddingHorizontal: 16, paddingBottom: 24, gap: 14 }}>
        <Waiting />
        <Today verse={verse} />
        <View style={{ paddingHorizontal: 16, paddingTop: 12, paddingBottom: 8, borderRadius: 28, borderCurve: 'continuous', borderWidth: 1, borderColor: colors.line, backgroundColor: '#010408' }}>
          <Words key={verse.index} verse={verse} />
          <Place verse={verse} pulled={pulled} onPull={setPulled} />
        </View>
        <Meaning key={verse.index} verse={verse} />
      </ScrollView>
      <Buttons verse={verse} bottom={Math.max(12, insets.bottom)} />
    </View>
  );
}

function Top({ verse, ayah }: { verse: Verse; ayah: number }) {
  const { say } = useTexts();
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', minHeight: 52, paddingHorizontal: 8 }}>
      <View style={{ width: 92, alignItems: 'flex-start' }}>
        <Tool icon="back" name={say('Kthehu te Kurani', 'Back to the Quran page')} onPress={leave} />
      </View>
      <View accessible style={{ flex: 1, alignItems: 'center' }}>
        <Text accessibilityRole="header" maxFontSizeMultiplier={1.15} numberOfLines={1} style={{ fontSize: 17, fontWeight: '600' }}>{surahText(verse.surah)}</Text>
        <Text maxFontSizeMultiplier={1.15} style={{ fontSize: 13, color: SOFT, fontVariant: ['tabular-nums'] }}>
          {say('Ajeti', 'Verse')} {ayah} {say('nga', 'of')} {verse.surah.ayahs}
        </Text>
      </View>
      <Pressable
        accessibilityRole="button"
        onPress={() => finish() || leave()}
        style={({ pressed }) => ({ width: 92, minHeight: 44, paddingRight: 8, alignItems: 'flex-end', justifyContent: 'center', opacity: pressed ? 0.5 : 1 })}>
        <Text maxFontSizeMultiplier={1.15} style={{ fontSize: 16, fontWeight: '600', color: colors.sky }}>{say('Përfundo', 'I am done')}</Text>
      </Pressable>
    </View>
  );
}

/** Something else than the main recitation is read, and that one waits. */
function Waiting() {
  const { say } = useTexts();
  const main = useStore(reading, (value) => value.main);
  const waited = useStore(reading, (value) => value.waited);
  const settings = useReader();
  if (main && waited === null) return null;
  const name = verseText(placeOf(settings));
  return (
    <Animated.View entering={FadeIn.duration(200)} style={{ flexDirection: 'row', alignItems: 'center', gap: 12, paddingVertical: 10, paddingHorizontal: 14, borderRadius: 18, borderCurve: 'continuous', borderWidth: 1, borderColor: colors.line, backgroundColor: colors.panel }}>
      <Text style={{ flex: 1, fontSize: 14, color: colors.muted }}>
        {main ? say('Leximi kryesor tani vazhdon këtej.', 'Your main recitation now goes on from here.') : say(`Leximi kryesor të pret te ${name}.`, `Your main recitation waits at ${name}.`)}
      </Text>
      <Pressable accessibilityRole="button" hitSlop={12} onPress={switchMain}>
        <Text style={{ fontSize: 14, fontWeight: '600', color: colors.sky }}>{main ? say('Ktheje', 'Undo') : say('Vazhdoje këtu', 'Move it here')}</Text>
      </Pressable>
    </Animated.View>
  );
}

function Today({ verse }: { verse: Verse }) {
  const { say } = useTexts();
  const settings = useReader();
  const verses = useStore(readingLog, (log) => readOn(log, dayKey()).verses);
  const hasanat = useStore(readingLog, (log) => readOn(log, dayKey()).hasanat);
  const number = { fontSize: 14, fontWeight: '600' as const, color: SOFT, fontVariant: ['tabular-nums' as const] };
  return (
    <View style={{ gap: 8, paddingHorizontal: 4 }}>
      <FillBar share={verses / settings.goal} height={8} color={themeOf(settings).color} name={say('Qëllimi i ditës', 'Daily goal')} />
      <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
        <Text style={number}>{verses}/{settings.goal}</Text>
        <Pressable
          accessibilityRole="button"
          accessibilityLabel={`${hasanatText(hasanat, settings.hideHasanat)} ${say('hasanate', 'hasanat')}`}
          accessibilityHint={settings.hideHasanat ? say('Shfaqe numrin', 'Show the number') : say('Fshihe numrin', 'Hide the number')}
          hitSlop={14}
          onPress={() => {
            void Haptics.selectionAsync();
            saveReader({ hideHasanat: !readerSettings.get().hideHasanat });
          }}
          style={({ pressed }) => ({ flexDirection: 'row', alignItems: 'center', gap: 6, opacity: pressed ? 0.5 : 1 })}>
          <Icon name="hearted" size={14} color="#FF6B9D" />
          <Text style={number}>{hasanatText(hasanat, settings.hideHasanat)}</Text>
        </Pressable>
        <View style={{ flexDirection: 'row', alignItems: 'center', gap: 6 }}>
          <Icon name="clock" size={14} color="#FF9F5A" />
          <TimeToday style={number} />
        </View>
        <Text style={number}>{say('Xhuzi', 'Juz')} {verse.juz}</Text>
      </View>
    </View>
  );
}

/** On its own, because it is another one every second. */
function TimeToday({ style }: { style: TextStyle }) {
  return <Text style={style}>{clock(useStore(readingLog, (log) => readOn(log, dayKey()).seconds))}</Text>;
}

/** What comes on slides in from its side. */
function useEntering() {
  const direction = useStore(reading, (value) => value.direction);
  return direction > 0 ? FadeInRight.duration(220) : direction < 0 ? FadeInLeft.duration(220) : FadeIn.duration(220);
}

function Words({ verse }: { verse: Verse }) {
  const { arabicSize } = useReader();
  const lines = useStore(quranText, (value) => value.lines);
  const { basmala, arabic } = wordsOf(verse, lines);
  const words = { fontFamily: MUSHAF, textAlign: 'center' as const, writingDirection: 'rtl' as const };
  return (
    <Animated.View entering={useEntering()} accessible accessibilityLanguage="ar" style={{ minHeight: 150, justifyContent: 'center', gap: 6 }}>
      {basmala !== '' && <Text maxFontSizeMultiplier={1} style={[words, { fontSize: 24, lineHeight: 56, color: colors.sky }]}>{basmala}</Text>}
      {/* Room for the stop signs, which stand high above the words. */}
      <Text maxFontSizeMultiplier={1} style={[words, { fontSize: arabicSize, lineHeight: Math.round(arabicSize * 2.2), color: '#FFFFFF' }]}>{arabic}</Text>
    </Animated.View>
  );
}

/** The verse in its surah. Pull it to go to another one. */
function Place({ verse, pulled, onPull }: { verse: Verse; pulled: number | null; onPull: (ayah: number | null) => void }) {
  const { say } = useTexts();
  const { surah, ayah } = verse;
  const settings = useReader();
  return (
    <View>
      <Slider
        value={pulled ?? ayah}
        min={1}
        max={surah.ayahs}
        color={themeOf(settings).color}
        name={say('Ajeti në sure', 'Verse in the surah')}
        text={`${ayah} ${say('nga', 'of')} ${surah.ayahs}`}
        onChange={onPull}
        onEnd={(value) => {
          onPull(null);
          jumpTo(findVerse(`${surah.number}:${value}`) ?? verse);
        }}
      />
      <Text style={{ fontSize: 13, color: colors.faint, textAlign: 'center', paddingBottom: 6, fontVariant: ['tabular-nums'] }}>
        {say(`Edhe ${versesText(leftInJuz(verse), say)} në xhuzin ${verse.juz}`, `${versesText(leftInJuz(verse), say)} left in juz ${verse.juz}`)}
      </Text>
    </View>
  );
}

/** How it is read and what it means. */
function Meaning({ verse }: { verse: Verse }) {
  const { say } = useTexts();
  const settings = useReader();
  const { texts, offline } = useMeaning(verse, settings);
  const failed = useStore(voice, (value) => value.failed);
  const entering = useEntering();
  const { transliterationSize, translationSize, transliterationBold, translationBold } = settings;
  return (
    <View style={{ gap: 16, paddingHorizontal: 6 }}>
      {failed && <Trouble text={say('Zëri nuk u ngarkua. Kontrollo internetin dhe provo përsëri.', 'The audio could not be loaded. Check the internet and try again.')} />}
      {offline && !texts && <Trouble text={say('Nuk ka internet. Përkthimi shfaqet sapo të kthehet lidhja.', 'There is no internet. The translation comes as soon as it is back.')} />}
      {texts && (
        <Animated.View entering={entering} style={{ gap: 16 }}>
          {settings.transliteration && (
            <Text style={{ fontSize: transliterationSize, lineHeight: Math.round(transliterationSize * 1.5), fontWeight: transliterationBold ? '600' : '400', color: colors.sky }}>{texts.transliteration}</Text>
          )}
          {chosenTranslations(settings).map(({ id, name, language }) => (
            <View key={id} style={{ gap: 4 }}>
              <Text style={{ fontSize: 13, fontWeight: '600', color: colors.faint }}>{language}, {name}</Text>
              <Text style={{ fontSize: translationSize, lineHeight: Math.round(translationSize * 1.5), fontWeight: translationBold ? '600' : '400' }}>{texts.texts[id]}</Text>
            </View>
          ))}
        </Animated.View>
      )}
    </View>
  );
}

function Trouble({ text }: { text: string }) {
  return (
    <View accessibilityLiveRegion="polite" style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
      <Icon name="offline" size={17} color={colors.sky} />
      <Text style={{ flex: 1, fontSize: 14, color: colors.sky }}>{text}</Text>
    </View>
  );
}

/** Where the thumb is: listening above, and the way to the next verse below. */
function Buttons({ verse, bottom }: { verse: Verse; bottom: number }) {
  const { say } = useTexts();
  const settings = useReader();
  const again = useStore(reading, (value) => value.again);
  const textIsThere = useStore(quranText, (value) => value.lines.length > 0);
  const saved = settings.bookmarks.includes(verse.mark);
  return (
    <View style={{ paddingHorizontal: 16, paddingTop: 8, paddingBottom: bottom, gap: 10 }}>
      <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 4 }}>
        <Tool icon="repeatOne" name={say('Përsërite këtë ajet', 'Repeat this verse')} on={again} onPress={toggleAgain} />
        <Tool icon="goOn" name={say('Vazhdo vetë me ajetin tjetër', 'Go on with the next verse')} on={settings.autoNext} onPress={toggleAuto} />
        <PlayVerse />
        <Tool icon={saved ? 'bookmarked' : 'bookmark'} name={say('Shënoje këtë ajet', 'Bookmark this verse')} on={saved} onPress={() => toggleBookmark(verse.mark)} />
        <Tool
          icon="textSize"
          name={say('Cilësimet e leximit', 'Reading settings')}
          onPress={() => {
            hush();
            router.push('/leximi');
          }}
        />
      </View>
      <View style={{ flexDirection: 'row', gap: 10 }}>
        <Press
          disabled={verse.index === 0}
          accessibilityLabel={say('Ajeti i mëparshëm', 'Previous verse')}
          onPress={() => {
            void Haptics.selectionAsync();
            goBack();
          }}
          style={{ width: 72, height: 54, borderRadius: 27, borderWidth: 1, borderColor: colors.line, backgroundColor: colors.raised, alignItems: 'center', justifyContent: 'center', opacity: verse.index === 0 ? 0.4 : 1 }}>
          <Icon name="back" size={20} color={colors.sky} weight="semibold" />
        </Press>
        <View style={{ flex: 1 }}>
          <Press
            // Without the text the letters could not be counted.
            disabled={!textIsThere}
            accessibilityLabel={say('Ajeti tjetër', 'Next verse')}
            onPress={() => {
              void Haptics.impactAsync(Haptics.ImpactFeedbackStyle.Light);
              goOn();
            }}
            style={{ height: 54, borderRadius: 27, flexDirection: 'row', gap: 10, alignItems: 'center', justifyContent: 'center', backgroundColor: themeOf(settings).color }}>
            <Text maxFontSizeMultiplier={1.15} style={{ fontSize: 18, fontWeight: '600', color: '#FFFFFF' }}>{say('Tjetri', 'Next')}</Text>
            {!settings.hideHasanat && textIsThere && (
              <Text maxFontSizeMultiplier={1.15} style={{ fontSize: 15, fontWeight: '500', color: 'rgba(255, 255, 255, 0.8)', fontVariant: ['tabular-nums'] }}>+{hasanatOf(verse)}</Text>
            )}
            <Icon name="right" size={16} color="#FFFFFF" weight="semibold" />
          </Press>
        </View>
      </View>
    </View>
  );
}

function PlayVerse() {
  const { say } = useTexts();
  const playing = useStore(voice, (value) => value.playing);
  const loading = useLate(useStore(voice, (value) => value.loading));
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={playing ? say('Ndalo', 'Stop') : say('Dëgjo ajetin', 'Listen to the verse')}
      accessibilityState={{ busy: loading }}
      onPress={() => {
        void Haptics.impactAsync(Haptics.ImpactFeedbackStyle.Light);
        togglePlay();
      }}
      style={({ pressed }) => ({ width: 58, height: 58, borderRadius: 29, backgroundColor: '#FFFFFF', alignItems: 'center', justifyContent: 'center', opacity: pressed ? 0.7 : 1 })}>
      {loading ? (
        <ActivityIndicator color={colors.night} />
      ) : (
        // The triangle looks off the middle when it is in the middle.
        <View style={{ marginLeft: playing ? 0 : 3 }}>
          <Icon name={playing ? 'pause' : 'play'} size={25} color={colors.night} />
        </View>
      )}
    </Pressable>
  );
}

function Tool({ icon, name, on = false, onPress }: { icon: IconName; name: string; on?: boolean; onPress: () => void }) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={name}
      accessibilityState={{ selected: on }}
      onPress={() => {
        void Haptics.selectionAsync();
        onPress();
      }}
      style={({ pressed }) => ({ width: 46, height: 46, borderRadius: 23, alignItems: 'center', justifyContent: 'center', backgroundColor: on ? 'rgba(255, 255, 255, 0.16)' : 'transparent', opacity: pressed ? 0.5 : 1 })}>
      <Icon name={icon} size={21} color={on ? '#FFFFFF' : SOFT} weight="medium" />
    </Pressable>
  );
}
