import { Icon, type IconName } from '@/components/icon';
import { Press } from '@/components/press';
import { Text } from '@/components/text';
import { colors } from '@/theme';

type Props = { label?: string; /** Read out in place of the label. */ name?: string; icon?: IconName; onPress: () => void };

/** A small round button with a word, an icon, or both. */
export function Chip({ label, name, icon, onPress }: Props) {
  return (
    <Press
      onPress={onPress}
      accessibilityLabel={name ?? label}
      style={{ height: 42, minWidth: 42, paddingHorizontal: label ? 16 : 12, borderRadius: 21, borderWidth: 1, borderColor: colors.line, backgroundColor: colors.raised, flexDirection: 'row', gap: 8, alignItems: 'center', justifyContent: 'center' }}>
      {label && <Text maxFontSizeMultiplier={1.15} style={{ fontSize: 15, fontWeight: '600', color: colors.sky }}>{label}</Text>}
      {icon && <Icon name={icon} size={15} color={colors.sky} weight="semibold" />}
    </Press>
  );
}
