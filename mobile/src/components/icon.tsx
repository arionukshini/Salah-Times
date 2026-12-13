import { SymbolView, type SymbolViewProps } from 'expo-symbols';

type Names = Extract<SymbolViewProps['name'], object>;

// Apple's own icons on the phone. The second name is only for checking the layout in a browser.
const ICONS = {
  sabahu: ['sun.horizon', 'wb_twilight'],
  dreka: ['sun.max', 'sunny'],
  ikindia: ['sun.min', 'brightness_medium'],
  akshami: ['sunset', 'routine'],
  jacia: ['moon.stars', 'moon_stars'],
  lindja: ['sunrise', 'wb_twilight'],
  duha: ['sun.max', 'sunny'],
  treta: ['moon', 'bedtime'],
  mesnata: ['moon.stars', 'moon_stars'],
  nata: ['sparkles', 'star_shine'],
  book: ['book', 'menu_book'],
  voice: ['waveform', 'graphic_eq'],
  arrow: ['arrow.right', 'arrow_forward'],
  bell: ['bell.badge', 'notifications_active'],
  pin: ['mappin.and.ellipse', 'location_on'],
  warning: ['exclamationmark.triangle', 'warning'],
  sun: ['sun.max.fill', 'sunny'],
  moon: ['moon.fill', 'bedtime'],
} as const satisfies Record<string, readonly [Names['ios'], Names['web']]>;

export type IconName = keyof typeof ICONS;

type Props = { name: IconName; size?: number; color: string; weight?: 'regular' | 'medium' | 'semibold' };

export function Icon({ name, size = 22, color, weight = 'regular' }: Props) {
  const [ios, web] = ICONS[name];
  return (
    <SymbolView
      name={{ ios, android: web, web }}
      size={size}
      tintColor={color}
      weight={weight}
      style={{ width: size, height: size }}
    />
  );
}
