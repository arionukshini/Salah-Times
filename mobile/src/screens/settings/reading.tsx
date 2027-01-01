import * as Haptics from 'expo-haptics';
import { Pressable, View } from 'react-native';

import { Icon } from '@/components/icon';
import { Screen } from '@/components/screen';
import { Card, Line, SwitchRow } from '@/components/settings';
import { Text } from '@/components/text';
import { ThemeGlow } from '@/components/theme-glow';
import { GOALS, saveReader, useReader } from '@/quran/reader-settings';
import { checkGoal } from '@/quran/reading-log';
import { THEMES } from '@/quran/themes';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

/** The goal, what happens after a verse, and the colors. */
export function ReadingPart() {
  const { say } = useTexts();
  const settings = useReader();
  return (
    <Screen>
      <Card>
        <Goal />
        <Line />
        <SwitchRow
          title={say('Fshih hasanatet', 'Hide hasanat')}
          note={say('Në vend të numrit shfaqet ∗∗∗, por vazhdon të numërohet. Mund ta prekësh edhe vetë numrin.', 'You see ∗∗∗ in place of the number, but it is still counted. You can also tap the number itself.')}
          value={settings.hideHasanat}
          onChange={(hideHasanat) => saveReader({ hideHasanat })}
        />
      </Card>
      <Card title={say('Zëri i ajeteve', 'Audio of the verses')}>
        <SwitchRow
          title={say('Luaj vetë', 'Autoplay')}
          note={say('Pasi e nis zërin, edhe ajeti tjetër luhet kur shtyp Tjetri. Pa e nisur, lexon në qetësi.', 'Once you started the audio, the next verse also plays when you press Next. Until then it stays quiet.')}
          value={settings.playOnNext}
          onChange={(playOnNext) => saveReader({ playOnNext })}
        />
        <Line />
        <SwitchRow
          title={say('Vazhdo vetë', 'Auto next')}
          note={say('Kur mbaron zëri, vjen vetë ajeti tjetër. Pa këtë, pret derisa të shtypësh Tjetri.', 'When the audio ends, the next verse comes by itself. Without this, it waits until you press Next.')}
          value={settings.autoNext}
          onChange={(autoNext) => saveReader({ autoNext })}
        />
      </Card>
      <Card title={say('Ngjyrat e leximit', 'Reading colors')}>
        <View accessibilityRole="radiogroup" style={{ flexDirection: 'row', justifyContent: 'space-between', padding: 14 }}>
          {THEMES.map((theme, index) => {
            const chosen = index === settings.theme;
            return (
              <Pressable
                key={theme.english}
                accessibilityRole="radio"
                accessibilityState={{ checked: chosen }}
                accessibilityLabel={say(theme.albanian, theme.english)}
                onPress={() => {
                  void Haptics.selectionAsync();
                  saveReader({ theme: index });
                }}
                style={{ alignItems: 'center', gap: 6 }}>
                <View style={{ padding: 3, borderRadius: 19, borderCurve: 'continuous', borderWidth: 2, borderColor: chosen ? colors.sky : 'transparent' }}>
                  <View style={{ width: 48, height: 68, borderRadius: 14, borderCurve: 'continuous', overflow: 'hidden', backgroundColor: colors.night, justifyContent: 'flex-end', padding: 7 }}>
                    <ThemeGlow theme={theme} />
                    <View style={{ height: 10, borderRadius: 5, backgroundColor: theme.color }} />
                  </View>
                </View>
                <Text maxFontSizeMultiplier={1} style={{ fontSize: 13, color: chosen ? colors.ink : colors.muted }}>{say(theme.albanian, theme.english)}</Text>
              </Pressable>
            );
          })}
        </View>
      </Card>
    </Screen>
  );
}

function Goal() {
  const { say } = useTexts();
  const { goal } = useReader();
  const change = (next: number | undefined) => {
    if (!next) return;
    void Haptics.selectionAsync();
    saveReader({ goal: next });
    checkGoal(next);
  };
  const less = GOALS.findLast((item) => item < goal);
  const more = GOALS.find((item) => item > goal);
  return (
    <View
      accessible
      accessibilityRole="adjustable"
      accessibilityLabel={say('Qëllimi i ditës', 'Daily goal')}
      accessibilityValue={{ text: String(goal) }}
      accessibilityActions={[{ name: 'increment' }, { name: 'decrement' }]}
      onAccessibilityAction={({ nativeEvent }) => change(nativeEvent.actionName === 'increment' ? more : less)}
      style={{ flexDirection: 'row', alignItems: 'center', gap: 12, paddingHorizontal: 16, paddingVertical: 12 }}>
      <View style={{ flex: 1, gap: 1 }}>
        <Text style={{ fontSize: 16, fontWeight: '500' }}>{say('Qëllimi i ditës', 'Daily goal')}</Text>
        <Text style={{ fontSize: 14, color: colors.faint }}>{say('Sa ajete do të lexosh çdo ditë.', 'How many verses you want to read every day.')}</Text>
      </View>
      <View style={{ flexDirection: 'row', alignItems: 'center', borderRadius: 20, backgroundColor: colors.night }}>
        <Step icon="minus" disabled={!less} onPress={() => change(less)} />
        <Text maxFontSizeMultiplier={1.15} style={{ minWidth: 38, fontSize: 17, fontWeight: '600', textAlign: 'center', fontVariant: ['tabular-nums'] }}>{goal}</Text>
        <Step icon="plus" disabled={!more} onPress={() => change(more)} />
      </View>
    </View>
  );
}

function Step({ icon, disabled, onPress }: { icon: 'plus' | 'minus'; disabled: boolean; onPress: () => void }) {
  return (
    <Pressable disabled={disabled} onPress={onPress} style={({ pressed }) => ({ width: 42, height: 40, alignItems: 'center', justifyContent: 'center', opacity: disabled ? 0.35 : pressed ? 0.5 : 1 })}>
      <Icon name={icon} size={16} color={colors.sky} weight="semibold" />
    </Pressable>
  );
}
