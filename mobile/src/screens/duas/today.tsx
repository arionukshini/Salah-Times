import * as Haptics from 'expo-haptics';
import { router } from 'expo-router';
import { Pressable, View } from 'react-native';

import { BigButton } from '@/components/big-button';
import { FillBar } from '@/components/fill-bar';
import { HeaderButton } from '@/components/header-button';
import { Icon } from '@/components/icon';
import { Screen } from '@/components/screen';
import { Line } from '@/components/settings';
import { ShareRing } from '@/components/share-ring';
import { Text } from '@/components/text';
import { doneIn, doneOf, doneToday, dueNow, duaOf, isSaid, sayDua, shareOf, streakOf, totalOf, weekOf, type Daily, type Spot } from '@/duas/daily';
import { currentOf, iconOf, inOrder, nameOf, timeText, type DuaClock, type Moment } from '@/duas/moments';
import { useDaily } from '@/hooks/use-dua-clock';
import { useSettings } from '@/hooks/use-settings';
import { daysText } from '@/quran/labels';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

const open = ({ moment, entry }: Spot) => router.push({ pathname: '/duaja', params: { momenti: moment.id, duaja: entry.id } });

/** Today: how much was said, and the moments of the day with their duas. */
export function Today() {
  const { say } = useTexts();
  const { value, clock } = useDaily();
  const now = currentOf(value.moments, clock);
  const due = dueNow(value, clock)[0];
  return (
    <>
      <HeaderButton label={say('Ndrysho', 'Edit')} onPress={() => router.push('/duate/plani')} />
      <Screen>
        <Summary value={value} />
        {due && <BigButton label={doneToday(value) === 0 ? say('Fillo', 'Begin') : say('Vazhdo', 'Continue')} onPress={() => open(due)} />}
        {inOrder(value.moments, clock)
          .filter(({ duas }) => duas.length > 0)
          .map((moment) => (
            <MomentCard key={moment.id} moment={moment} value={value} clock={clock} isNow={moment === now} />
          ))}
        {totalOf(value) === 0 && <Text style={{ color: colors.muted, textAlign: 'center', paddingVertical: 40 }}>{say('Plani është bosh. Zgjidh duatë te Ndrysho.', 'The plan is empty. Choose your duas in Edit.')}</Text>}
      </Screen>
    </>
  );
}

function Summary({ value }: { value: Daily }) {
  const { say } = useTexts();
  const done = doneToday(value);
  const total = totalOf(value);
  const streak = streakOf(value);
  const letters = say('DHMMEPS', 'SMTWTFS');
  return (
    <View style={{ padding: 16, gap: 14, borderRadius: 26, borderCurve: 'continuous', borderWidth: 1, borderColor: colors.line, backgroundColor: colors.panel }}>
      <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' }}>
        <Text style={{ fontSize: 19, fontWeight: '700', fontVariant: ['tabular-nums'] }}>{done} {say('nga', 'of')} {total}</Text>
        <View accessible style={{ flexDirection: 'row', alignItems: 'center', gap: 6 }}>
          <Icon name="flame" size={17} color={streak > 0 ? '#FF9F5A' : colors.faint} />
          <Text style={{ fontSize: 16, fontWeight: '600' }}>{daysText(streak, say)}</Text>
        </View>
      </View>
      <FillBar share={total === 0 ? 0 : done / total} height={10} color={colors.accent} name={say('Duatë e ditës', 'Daily duas')} />
      <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
        {weekOf(value).map((day, index) => {
          const share = shareOf(day);
          return (
            <View key={day.day} accessible accessibilityLabel={`${day.day}: ${day.done} ${say('nga', 'of')} ${day.of}`}>
              <ShareRing share={share} size={34}>
                <Text maxFontSizeMultiplier={1} style={{ fontSize: 13, fontWeight: index === 6 ? '700' : '500', color: share >= 1 || index === 6 ? '#FFFFFF' : colors.faint }}>
                  {letters[new Date(`${day.day}T00:00:00Z`).getUTCDay()]}
                </Text>
              </ShareRing>
            </View>
          );
        })}
      </View>
    </View>
  );
}

function MomentCard({ moment, value, clock, isNow }: { moment: Moment; value: Daily; clock: DuaClock; isNow: boolean }) {
  const { say } = useTexts();
  const settings = useSettings();
  const total = moment.duas.reduce((sum, { times }) => sum + times, 0);
  const done = doneIn(value, moment);
  return (
    <View style={{ borderRadius: 24, borderCurve: 'continuous', borderWidth: 1, borderColor: isNow ? colors.accent : colors.line, backgroundColor: colors.panel, overflow: 'hidden' }}>
      <View style={{ flexDirection: 'row', alignItems: 'center', gap: 12, padding: 14 }}>
        <View style={{ width: 40, height: 40, borderRadius: 13, borderCurve: 'continuous', backgroundColor: colors.accentSoft, alignItems: 'center', justifyContent: 'center' }}>
          <Icon name={iconOf(moment)} size={20} color={colors.sky} />
        </View>
        <View style={{ flex: 1 }}>
          <Text numberOfLines={1} style={{ fontSize: 17, fontWeight: '700' }}>{nameOf(moment, settings)}</Text>
          <Text numberOfLines={1} style={{ fontSize: 14, color: colors.faint, fontVariant: ['tabular-nums'] }}>{timeText(moment, clock, settings)}</Text>
        </View>
        {isNow && (
          <View style={{ height: 26, paddingHorizontal: 10, borderRadius: 13, backgroundColor: colors.accent, justifyContent: 'center' }}>
            <Text maxFontSizeMultiplier={1.1} style={{ fontSize: 13, fontWeight: '600', color: '#FFFFFF' }}>{say('Tani', 'Now')}</Text>
          </View>
        )}
        <Text style={{ fontSize: 15, fontWeight: '600', color: done >= total ? colors.sky : colors.muted, fontVariant: ['tabular-nums'] }}>{done}/{total}</Text>
      </View>
      {moment.duas.map((entry) => (
        <DuaRow key={entry.id} spot={{ moment, entry }} value={value} />
      ))}
    </View>
  );
}

function DuaRow({ spot, value }: { spot: Spot; value: Daily }) {
  const { say } = useTexts();
  const { moment, entry } = spot;
  const dua = duaOf(entry);
  const name = say(dua.name, dua.english);
  const times = doneOf(value, moment, entry);
  const said = isSaid(value, spot);
  return (
    <>
      <Line inset={14} />
      <View style={{ flexDirection: 'row', alignItems: 'center' }}>
        <Pressable
          accessibilityRole="button"
          accessibilityLabel={`${said ? say('Zhbëje', 'Undo') : say('E thashë', 'I said it')}: ${name}`}
          onPress={() => {
            void Haptics.impactAsync(Haptics.ImpactFeedbackStyle.Light);
            sayDua(moment, entry, said ? -1 : 1);
          }}
          style={({ pressed }) => ({ width: 60, height: 54, alignItems: 'center', justifyContent: 'center', opacity: pressed ? 0.5 : 1 })}>
          <ShareRing share={times / entry.times} size={27}>
            {said && <Icon name="check" size={13} color="#FFFFFF" weight="semibold" />}
          </ShareRing>
        </Pressable>
        <Pressable accessibilityRole="button" onPress={() => open(spot)} style={({ pressed }) => ({ flex: 1, minHeight: 54, flexDirection: 'row', alignItems: 'center', gap: 10, paddingRight: 16, opacity: pressed ? 0.5 : 1 })}>
          <Text numberOfLines={2} style={{ flex: 1, fontSize: 16, color: said ? colors.faint : colors.ink }}>{name}</Text>
          {entry.times > 1 && <Text style={{ fontSize: 14, color: colors.faint, fontVariant: ['tabular-nums'] }}>{times}/{entry.times}</Text>}
          <Icon name="right" size={13} color={colors.faint} weight="semibold" />
        </Pressable>
      </View>
    </>
  );
}
