import { router } from 'expo-router';
import { useEffect } from 'react';
import { Pressable, View } from 'react-native';

import { choose } from '@/choose';
import { BigButton } from '@/components/big-button';
import { Icon } from '@/components/icon';
import { Screen } from '@/components/screen';
import { Card, Line } from '@/components/settings';
import { Text } from '@/components/text';
import { addMoment, resetPlan, setEditing } from '@/duas/daily';
import { iconOf, inOrder, nameOf, timeText } from '@/duas/moments';
import { useDaily } from '@/hooks/use-dua-clock';
import { useSettings } from '@/hooks/use-settings';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

const open = (id: string) => router.push({ pathname: '/duate/momenti', params: { id } });

/** The moments of the day, each to be opened and changed. */
export function Plan() {
  const { say } = useTexts();
  const settings = useSettings();
  const { value, clock } = useDaily();

  useEffect(() => {
    setEditing(true);
    return () => setEditing(false);
  }, []);

  const askReset = () =>
    choose([{ label: say('Po, ktheje planin', 'Yes, bring it back'), danger: true, onPress: resetPlan }], say('Kthen momentet dhe duatë me të cilat vjen aplikacioni.', 'Brings back the moments and duas the app comes with.'));

  return (
    <Screen>
      {value.moments.length > 0 && (
        <Card>
          {inOrder(value.moments, clock).map((moment, index) => {
            const count = `${moment.duas.length} ${say('dua', moment.duas.length === 1 ? 'dua' : 'duas')}`;
            return (
              <View key={moment.id}>
                {index > 0 && <Line inset={66} />}
                <Pressable
                  accessibilityRole="button"
                  onPress={() => open(moment.id)}
                  style={({ pressed }) => ({ flexDirection: 'row', alignItems: 'center', gap: 12, minHeight: 64, paddingHorizontal: 14, backgroundColor: pressed ? colors.accentSoft : 'transparent' })}>
                  <View style={{ width: 40, height: 40, borderRadius: 13, borderCurve: 'continuous', backgroundColor: colors.accentSoft, alignItems: 'center', justifyContent: 'center' }}>
                    <Icon name={iconOf(moment)} size={20} color={colors.sky} />
                  </View>
                  <View style={{ flex: 1 }}>
                    <Text numberOfLines={1} style={{ fontSize: 16, fontWeight: '600' }}>{nameOf(moment, settings)}</Text>
                    <Text numberOfLines={1} style={{ fontSize: 14, color: colors.faint, fontVariant: ['tabular-nums'] }}>{timeText(moment, clock, settings)}, {count}</Text>
                  </View>
                  {moment.remind && <Icon name="bell" size={17} color={colors.sky} />}
                  <Icon name="right" size={13} color={colors.faint} weight="semibold" />
                </Pressable>
              </View>
            );
          })}
        </Card>
      )}
      <BigButton quiet label={say('Shto një moment', 'Add a moment')} onPress={() => open(addMoment(12 * 60))} />
      <Pressable accessibilityRole="button" hitSlop={8} onPress={askReset} style={({ pressed }) => ({ alignSelf: 'center', padding: 12, opacity: pressed ? 0.5 : 1 })}>
        <Text style={{ fontSize: 15, fontWeight: '600', color: colors.faint }}>{say('Plani fillestar', 'Default plan')}</Text>
      </Pressable>
    </Screen>
  );
}
