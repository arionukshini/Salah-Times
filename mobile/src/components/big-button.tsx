import { ActivityIndicator } from 'react-native';

import { Press } from '@/components/press';
import { Text } from '@/components/text';
import { colors } from '@/theme';

type Props = { label: string; quiet?: boolean; busy?: boolean; disabled?: boolean; onPress: () => void };

/** The main button of a page, or a quiet one next to it. */
export function BigButton({ label, quiet = false, busy = false, disabled = false, onPress }: Props) {
  return (
    <Press
      disabled={disabled || busy}
      accessibilityLabel={label}
      accessibilityState={{ busy, disabled }}
      onPress={onPress}
      style={{
        height: 48,
        borderRadius: 24,
        borderWidth: 1,
        borderColor: quiet ? colors.line : colors.accent,
        backgroundColor: quiet ? colors.raised : colors.accent,
        alignItems: 'center',
        justifyContent: 'center',
        opacity: disabled ? 0.45 : 1,
      }}>
      {busy ? <ActivityIndicator color="#FFFFFF" /> : <Text style={{ fontSize: 16, fontWeight: '600', color: quiet ? colors.sky : '#FFFFFF' }}>{label}</Text>}
    </Press>
  );
}
