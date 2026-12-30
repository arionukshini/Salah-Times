import { useEffect, type ReactNode } from 'react';
import { View } from 'react-native';

import { Icon } from '@/components/icon';
import { Screen } from '@/components/screen';
import { Card, Line, SwitchRow } from '@/components/settings';
import { Slider } from '@/components/slider';
import { Text } from '@/components/text';
import { saveReader, useReader } from '@/quran/reader-settings';
import { verseAt } from '@/quran/verses';
import { openText, quranText, wordsOf } from '@/quran/words';
import { useStore } from '@/store';
import { useTexts } from '@/texts';
import { colors, MUSHAF } from '@/theme';

/** How big each text is, with an example that grows with it. */
export function TextPart() {
  const { say } = useTexts();
  const settings = useReader();
  const lines = useStore(quranText, (value) => value.lines);
  useEffect(() => void openText(), []);
  const bold = say('Shkronja të trasha', 'Bold');
  return (
    <Screen>
      <Card title={say('Arabishtja', 'Arabic')}>
        <Size value={settings.arabicSize} min={24} max={60} step={4} onChange={(arabicSize) => saveReader({ arabicSize })}>
          <Text maxFontSizeMultiplier={1} style={{ fontFamily: MUSHAF, fontSize: settings.arabicSize, lineHeight: settings.arabicSize * 2, textAlign: 'center', writingDirection: 'rtl', color: '#FFFFFF' }}>
            {wordsOf(verseAt(0), lines).arabic}
          </Text>
        </Size>
      </Card>
      <Card title={say('Transliterimi', 'Transliteration')}>
        <Size value={settings.transliterationSize} min={13} max={31} step={2} onChange={(transliterationSize) => saveReader({ transliterationSize })}>
          <Text style={{ fontSize: settings.transliterationSize, fontWeight: settings.transliterationBold ? '600' : '400', textAlign: 'center', color: colors.sky }}>bismi l-lahi l-raḥmāni l-raḥīmi</Text>
        </Size>
        <Line />
        <SwitchRow title={bold} value={settings.transliterationBold} onChange={(transliterationBold) => saveReader({ transliterationBold })} />
      </Card>
      <Card title={say('Përkthimi', 'Translation')}>
        <Size value={settings.translationSize} min={13} max={31} step={2} onChange={(translationSize) => saveReader({ translationSize })}>
          <Text style={{ fontSize: settings.translationSize, fontWeight: settings.translationBold ? '600' : '400', textAlign: 'center' }}>
            {say('Me emrin e Allahut, të Gjithëmëshirshmit, Mëshirëplotit.', 'In the name of Allah, the Most Gracious, the Most Merciful.')}
          </Text>
        </Size>
        <Line />
        <SwitchRow title={bold} value={settings.translationBold} onChange={(translationBold) => saveReader({ translationBold })} />
      </Card>
    </Screen>
  );
}

type SizeProps = { value: number; min: number; max: number; step: number; onChange: (value: number) => void; children: ReactNode };

function Size({ value, min, max, step, onChange, children }: SizeProps) {
  const { say } = useTexts();
  return (
    <View style={{ paddingHorizontal: 16, paddingTop: 14, paddingBottom: 8, gap: 8 }}>
      <View style={{ minHeight: 76, justifyContent: 'center' }}>{children}</View>
      <View style={{ flexDirection: 'row', alignItems: 'center', gap: 12 }}>
        <Icon name="textSize" size={15} color={colors.muted} />
        <View style={{ flex: 1 }}>
          <Slider value={value} min={min} max={max} step={step} name={say('Madhësia e tekstit', 'Text size')} text={String(value)} onChange={onChange} />
        </View>
        <Icon name="textSize" size={24} color={colors.muted} />
      </View>
    </View>
  );
}
