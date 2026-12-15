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
  headphones: ['headphones', 'headphones'],
  play: ['play.fill', 'play_arrow'],
  pause: ['pause.fill', 'pause'],
  next: ['forward.fill', 'fast_forward'],
  previous: ['backward.fill', 'fast_rewind'],
  forward10: ['goforward.10', 'forward_10'],
  back10: ['gobackward.10', 'replay_10'],
  shuffle: ['shuffle', 'shuffle'],
  repeat: ['repeat', 'repeat'],
  repeatOne: ['repeat.1', 'repeat_one'],
  heart: ['heart', 'favorite'],
  hearted: ['heart.fill', 'heart_check'],
  download: ['arrow.down.circle', 'download'],
  saved: ['checkmark.circle.fill', 'check_circle'],
  stop: ['stop.fill', 'stop'],
  timer: ['moon.zzz', 'bedtime'],
  offline: ['wifi.slash', 'wifi_off'],
  down: ['chevron.down', 'keyboard_arrow_down'],
  language: ['character.bubble', 'translate'],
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
