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
  bookmark: ['bookmark', 'bookmark'],
  bookmarked: ['bookmark.fill', 'bookmark_added'],
  flame: ['flame.fill', 'local_fire_department'],
  clock: ['clock', 'schedule'],
  verses: ['text.book.closed', 'auto_stories'],
  pages: ['doc.plaintext', 'description'],
  edit: ['pencil', 'edit'],
  back: ['chevron.left', 'arrow_back_ios_new'],
  right: ['chevron.right', 'chevron_right'],
  close: ['xmark', 'close'],
  plus: ['plus', 'add'],
  minus: ['minus', 'remove'],
  check: ['checkmark', 'check'],
  textSize: ['textformat.size', 'format_size'],
  speaker: ['speaker.wave.2.fill', 'volume_up'],
  reciter: ['person.wave.2', 'record_voice_over'],
  goOn: ['forward.end.fill', 'skip_next'],
  mosque: ['building.columns', 'mosque'],
  bed: ['bed.double', 'bed'],
  door: ['door.left.hand.open', 'door_open'],
  shelter: ['umbrella', 'umbrella'],
  home: ['house', 'home'],
  daily: ['checklist', 'checklist'],
  undo: ['arrow.uturn.backward', 'undo'],
  allDone: ['checkmark.circle', 'done_all'],
  more: ['ellipsis', 'more_horiz'],
  globe: ['globe', 'language'],
  storage: ['arrow.down.circle.fill', 'download_for_offline'],
  info: ['info.circle.fill', 'info'],
  sync: ['arrow.triangle.2.circlepath', 'sync'],
  gear: ['gearshape', 'settings'],
  grid: ['square.grid.2x2', 'grid_view'],
  list: ['list.bullet', 'format_list_bulleted'],
  shown: ['eye', 'visibility'],
  hidden: ['eye.slash', 'visibility_off'],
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
