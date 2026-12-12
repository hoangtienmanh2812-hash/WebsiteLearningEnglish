import {
  ArrowRight,
  Award,
  ArrowLeft,
  BookOpen,
  BookOpenCheck,
  Bot,
  Brain,
  CalendarCheck2,
  Check,
  ChevronDown,
  ChevronRight,
  CircleHelp,
  CircleX,
  ClipboardList,
  Crosshair,
  Eye,
  EyeOff,
  FileText,
  Flame,
  Gamepad2,
  Gift,
  Grid3x3,
  Headphones,
  Heart,
  House,
  LibraryBig,
  LockKeyhole,
  Mail,
  Medal,
  MessageCircle,
  Mic,
  NotebookPen,
  PartyPopper,
  Plus,
  Puzzle,
  Rocket,
  RotateCcw,
  Send,
  Settings,
  Shuffle,
  Sparkles,
  Star,
  Trophy,
  UserRound,
  UsersRound,
  Volume2,
  VolumeX,
  X,
  type LucideIcon,
} from 'lucide-react';

const icons = {
  arrowRight: ArrowRight,
  arrowLeft: ArrowLeft,
  award: Award,
  bookOpen: BookOpen,
  bookOpenCheck: BookOpenCheck,
  bot: Bot,
  brain: Brain,
  calendar: CalendarCheck2,
  check: Check,
  chevronDown: ChevronDown,
  chevronRight: ChevronRight,
  circleHelp: CircleHelp,
  circleX: CircleX,
  clipboardList: ClipboardList,
  crosshair: Crosshair,
  eye: Eye,
  eyeOff: EyeOff,
  fileText: FileText,
  flame: Flame,
  gamepad: Gamepad2,
  gift: Gift,
  grid3x3: Grid3x3,
  headphones: Headphones,
  heart: Heart,
  home: House,
  library: LibraryBig,
  lock: LockKeyhole,
  mail: Mail,
  medal: Medal,
  messageCircle: MessageCircle,
  mic: Mic,
  notebook: NotebookPen,
  partyPopper: PartyPopper,
  plus: Plus,
  puzzle: Puzzle,
  rocket: Rocket,
  rotateCcw: RotateCcw,
  send: Send,
  settings: Settings,
  shuffle: Shuffle,
  sparkles: Sparkles,
  star: Star,
  trophy: Trophy,
  user: UserRound,
  users: UsersRound,
  volumeOff: VolumeX,
  volumeOn: Volume2,
  wordScramble: Shuffle,
  vocabularyQuiz: Brain,
  wordBlast: Crosshair,
  wordle: Grid3x3,
  x: X,
} satisfies Record<string, LucideIcon>;

export type AppIconName = keyof typeof icons;

interface AppIconProps {
  name: AppIconName;
  size?: number;
  strokeWidth?: number;
  className?: string;
  title?: string;
}

export default function AppIcon({
  name,
  size = 20,
  strokeWidth = 1.8,
  className,
  title,
}: AppIconProps) {
  const Icon = icons[name];

  return (
    <Icon
      className={className ? `app-icon ${className}` : 'app-icon'}
      size={size}
      strokeWidth={strokeWidth}
      aria-hidden={title ? undefined : true}
      aria-label={title}
      role={title ? 'img' : undefined}
      focusable="false"
    />
  );
}
