import * as Haptics from 'expo-haptics';
import type { ReactNode } from 'react';
import { Pressable, Switch, View } from 'react-native';

import { Icon, type IconName } from '@/components/icon';
import { Text } from '@/components/text';
import { colors } from '@/theme';

/** Rows that belong together, with a line between them. */
export function Card({ title, note, children }: { title?: string; note?: string; children: ReactNode }) {
  return (
    <View style={{ gap: 8 }}>
      {title && <Text accessibilityRole="header" style={{ fontSize: 14, fontWeight: '600', color: colors.faint, paddingHorizontal: 14, paddingTop: 8 }}>{title}</Text>}
      <View style={{ borderRadius: 24, borderCurve: 'continuous', borderWidth: 1, borderColor: colors.line, backgroundColor: colors.panel, overflow: 'hidden' }}>{children}</View>
      {note && <Text style={{ fontSize: 14, color: colors.faint, paddingHorizontal: 14 }}>{note}</Text>}
    </View>
  );
}

/** The line between two rows, as far in as their text. */
export function Line({ inset = 16 }: { inset?: number }) {
  return <View style={{ height: 1, marginLeft: inset, backgroundColor: colors.line }} />;
}

/** Opens a part of the settings. */
export function LinkRow({ icon, color, title, value, onPress }: { icon: IconName; color: string; title: string; value?: string; onPress: () => void }) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={value ? `${title}, ${value}` : title}
      onPress={onPress}
      style={({ pressed }) => ({ flexDirection: 'row', alignItems: 'center', gap: 14, minHeight: 56, paddingLeft: 12, paddingRight: 14, backgroundColor: pressed ? colors.accentSoft : 'transparent' })}>
      <View style={{ width: 32, height: 32, borderRadius: 9, borderCurve: 'continuous', backgroundColor: color, alignItems: 'center', justifyContent: 'center' }}>
        <Icon name={icon} size={18} color="#FFFFFF" weight="medium" />
      </View>
      <Text style={{ flexShrink: 0, fontSize: 17 }}>{title}</Text>
      <Text numberOfLines={1} style={{ flex: 1, fontSize: 16, color: colors.faint, textAlign: 'right' }}>{value}</Text>
      <Icon name="right" size={14} color={colors.faint} weight="semibold" />
    </Pressable>
  );
}

export function SwitchRow({ title, note, value, onChange }: { title: string; note?: string; value: boolean; onChange: (value: boolean) => void }) {
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', gap: 16, minHeight: 56, paddingHorizontal: 16, paddingVertical: 10 }}>
      <View style={{ flex: 1, gap: 1 }}>
        <Text style={{ fontSize: 16, fontWeight: '500' }}>{title}</Text>
        {note && <Text style={{ fontSize: 14, color: colors.faint }}>{note}</Text>}
      </View>
      <Switch accessibilityLabel={title} value={value} onValueChange={onChange} trackColor={{ true: colors.accent, false: '#213D5A' }} ios_backgroundColor="#213D5A" />
    </View>
  );
}

type ChoiceProps = { title: string; note?: string; chosen: boolean; disabled?: boolean; /** In place of the check. */ mark?: string; /** One of many, or several of them. */ role?: 'radio' | 'checkbox'; onPress: () => void; children?: ReactNode };

/** One of several, with a check on the chosen one. */
export function ChoiceRow({ title, note, chosen, disabled = false, mark, role = 'radio', onPress, children }: ChoiceProps) {
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', opacity: disabled ? 0.45 : 1 }}>
      <Pressable
        accessibilityRole={role}
        accessibilityState={{ checked: chosen, disabled }}
        accessibilityLabel={note ? `${title}, ${note}` : title}
        disabled={disabled}
        onPress={() => {
          void Haptics.selectionAsync();
          onPress();
        }}
        style={({ pressed }) => ({ flex: 1, flexDirection: 'row', alignItems: 'center', gap: 12, minHeight: 52, paddingHorizontal: 16, paddingVertical: 8, backgroundColor: pressed ? colors.accentSoft : 'transparent' })}>
        <View style={{ flex: 1 }}>
          <Text style={{ fontSize: 16, fontWeight: chosen ? '600' : '400' }}>{title}</Text>
          {note && <Text style={{ fontSize: 14, color: colors.faint }}>{note}</Text>}
        </View>
        {chosen && mark && (
          <View style={{ width: 24, height: 24, borderRadius: 12, backgroundColor: colors.accent, alignItems: 'center', justifyContent: 'center' }}>
            <Text maxFontSizeMultiplier={1} style={{ fontSize: 14, fontWeight: '700', color: '#FFFFFF' }}>{mark}</Text>
          </View>
        )}
        {chosen && !mark && <Icon name="check" size={18} color={colors.sky} weight="semibold" />}
      </Pressable>
      {children}
    </View>
  );
}
