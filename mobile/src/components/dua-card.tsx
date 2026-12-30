import * as Haptics from 'expo-haptics';
import { useState } from 'react';
import { Pressable, View } from 'react-native';

import { DuaSource } from '@/components/dua-source';
import { DuaWords } from '@/components/dua-words';
import { Icon } from '@/components/icon';
import { ShareRing } from '@/components/share-ring';
import { Text } from '@/components/text';
import { addDua, daily, momentWith, removeDua } from '@/duas/daily';
import { countOf, progressOf, type Dua } from '@/duas/duas';
import { nameOf } from '@/duas/moments';
import { useSettings } from '@/hooks/use-settings';
import { useStore } from '@/store';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

/** One dua to read, to count, and to put into the daily rundown. */
export function DuaCard({ dua }: { dua: Dua }) {
  const { say } = useTexts();
  const when = say(dua.when ?? '', dua.whenEnglish ?? '');
  return (
    <View style={{ padding: 18, gap: 14, borderRadius: 26, borderCurve: 'continuous', borderWidth: 1, borderColor: colors.line, backgroundColor: colors.panel }}>
      <View style={{ gap: 3 }}>
        <Text accessibilityRole="header" style={{ fontSize: 18, fontWeight: '700' }}>{say(dua.name, dua.english)}</Text>
        {when !== '' && <Text style={{ fontSize: 14, color: colors.muted }}>{when}</Text>}
      </View>
      <DuaWords dua={dua} />
      <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: 12 }}>
        <DuaSource dua={dua} />
        <DailyButton dua={dua} />
      </View>
      {countOf(dua) > 1 && <Counter dua={dua} />}
    </View>
  );
}

/** Says in which moment of the day it is, and takes it out from there. */
function DailyButton({ dua }: { dua: Dua }) {
  const { say } = useTexts();
  const settings = useSettings();
  const moment = useStore(daily, (value) => momentWith(value, dua));
  const help = moment ? say('Hiqe nga duatë e ditës', 'Take out of the daily duas') : say('Shtoje te duatë e ditës', 'Add to the daily duas');
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={`${help}: ${say(dua.name, dua.english)}`}
      hitSlop={4}
      onPress={() => {
        void Haptics.selectionAsync();
        if (moment) removeDua(dua);
        else addDua(dua);
      }}
      style={({ pressed }) => ({ flexDirection: 'row', alignItems: 'center', gap: 7, height: 38, paddingHorizontal: 14, borderRadius: 19, borderWidth: 1, borderColor: colors.line, backgroundColor: moment ? colors.accentSoft : colors.raised, opacity: pressed ? 0.6 : 1 })}>
      <Icon name={moment ? 'check' : 'plus'} size={13} color={colors.sky} weight="semibold" />
      <Text maxFontSizeMultiplier={1.15} numberOfLines={1} style={{ maxWidth: 130, fontSize: 14, fontWeight: '600', color: colors.sky }}>{moment ? nameOf(moment, settings) : say('Çdo ditë', 'Daily')}</Text>
    </Pressable>
  );
}

/** Counts with every tap how many times it was said, and starts over after the last one. */
function Counter({ dua }: { dua: Dua }) {
  const { say } = useTexts();
  const [said, setSaid] = useState(0);
  const count = countOf(dua);
  const { text, said: now, of } = progressOf(dua, said);
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={`${say('Numëruesi', 'Counter')}: ${said} ${say('nga', 'of')} ${count}`}
      accessibilityHint={say('Prek sa herë që e thua', 'Tap each time you say it')}
      onPress={() => {
        const next = said >= count ? 0 : said + 1;
        tapped(dua, next);
        setSaid(next);
      }}
      style={({ pressed }) => ({ flexDirection: 'row', alignItems: 'center', gap: 12, minHeight: 56, paddingHorizontal: 14, borderRadius: 28, borderWidth: 1, borderColor: colors.line, backgroundColor: pressed ? colors.accentSoft : colors.raised })}>
      <ShareRing share={said / count} size={28} thick={3}>
        {said >= count && <Icon name="check" size={13} color="#FFFFFF" weight="semibold" />}
      </ShareRing>
      <Text numberOfLines={1} style={{ flex: 1, fontSize: 16, fontWeight: '600' }}>{text !== '' ? text : say('Prek sa herë që e thua', 'Tap each time you say it')}</Text>
      <Text style={{ fontSize: 17, fontWeight: '700', color: colors.sky, fontVariant: ['tabular-nums'] }}>{now} / {of}</Text>
    </Pressable>
  );
}

/** A light tap each time, and a strong one when a part is over, so nobody has to look at the phone. */
export function tapped(dua: Dua, said: number) {
  const { said: now, of } = progressOf(dua, said);
  if (said >= countOf(dua)) void Haptics.notificationAsync(Haptics.NotificationFeedbackType.Success);
  else if (said > 0 && (now === 0 || now === of)) void Haptics.impactAsync(Haptics.ImpactFeedbackStyle.Heavy);
  else void Haptics.impactAsync(Haptics.ImpactFeedbackStyle.Light);
}
