// Registro de íconos de interfaz POR SIGNIFICADO (polish-ui-and-ux, design D10).
//
// QUÉ: cada nombre es un significado de la app (tema oscuro, planificar mañana, fase sin
// pantalla…) mapeado a un componente de lucide-react. Es el ÚNICO archivo que importa la
// librería (lo vigila icons.test.ts) y no se repite un componente para dos significados.
// POR QUÉ: el 🌙 servía para tres cosas distintas; con un ícono por significado el símbolo
// comunica una sola idea (Learning How to Learn: menos carga cognitiva al escanear la UI) y
// cambiar de librería o de dibujo se hace aquí, sin tocar componentes.
//
// Se conservan como emoji de marca/emocionales: 🍅, 🔥 y 🧠.
//
// EXCEPCIONES (UI-4b, tarea 13.2): lo que SIGUE con emoji o con texto plano, y por qué.
//  - `<option>` de los `<select>`: el navegador solo admite texto ahí, no componentes SVG. Incluye
//    el prefijo de tipo de materia (`icon` en subjects/types.ts) y la opción de dificultad de la
//    Biblioteca.
//  - Notificaciones del sistema (`useRemindersWatcher`): la API Notification recibe una cadena.
//  - Cadenas de datos de `banksService` (formato de banco y mensajes del parser): son contrato de
//    entrada; hoy no llevan emoji y, si algún día lo llevaran, no se migran a SVG para no romper
//    el pegado.
//  - Prompt copiado al portapapeles de Bancos: es texto para pegar en otro chat, no UI.
//  - Atributos de texto (`title`, `placeholder`): no admiten componentes; ahí el emoji se quitó
//    y queda solo el texto.
//  - Glifos tipográficos que no son emoji (→ ← ↩ ✓ ○ ★): se quedan como texto.
// QUÉ/POR QUÉ: documentarlas aquí evita que alguien "complete" la migración rompiendo un contrato
// o una API que no soporta SVG.
export {
  Sun as ThemeLightIcon,
  Moon as ThemeDarkIcon,
  CalendarClock as PlanTomorrowIcon,
  EyeOff as OffScreenIcon,
  BookOpen as StudyIcon,
  CalendarDays as ReviewIcon,
  Repeat as PracticeIcon,
  Library as LibraryIcon,
  Target as FocusIcon,
  ChevronDown as MoreIcon,
  CheckCircle2 as DoneIcon,
  PartyPopper as CompletedIcon,
  Sparkles as NothingPendingIcon,
  // UI-4b: íconos del contenido, un componente distinto por significado.
  GraduationCap as SubjectIcon,
  Briefcase as ProjectIcon,
  Anchor as StuckIcon,
  RefreshCw as UpdatedIcon,
  PenLine as WriteIcon,
  Pencil as EditIcon,
  CircleHelp as QuestionIcon,
  FileText as NoteIcon,
  Import as ImportIcon,
  Link2 as LinkIcon,
  Cable as BridgeIcon,
  Compass as MethodologyIcon,
  Settings as SettingsIcon,
  Clapperboard as VideoIcon,
  Pin as PendingIcon,
  Circle as NotAchievedIcon,
  CircleAlert as OverdueIcon,
  CalendarCheck as OnTimeIcon,
  CircleDashed as OptionalIcon,
  ClipboardCopy as CopyIcon,
  NotebookPen as JournalIcon,
  ListChecks as SuggestionsIcon,
  ChartColumn as MetricsIcon,
  Search as PreviewIcon,
  Landmark as BanksIcon,
  TrendingUp as GrowthIcon,
  Trophy as MasteredIcon,
  TriangleAlert as WarningIcon,
  Send as SendIcon,
  Calendar as CalendarIcon,
  AlarmClock as RemindersIcon,
  Server as ServerIcon,
  Bell as NotificationsOnIcon,
  BellOff as NotificationsOffIcon,
  Square as StopIcon,
  Pause as PauseIcon,
  Siren as EmergencyIcon,
  MessageCircle as DistractionIcon,
  AudioLines as DictateIcon,
  Presentation as TeachIcon,
  Flag as ClosureIcon,
  Dumbbell as ConstancyIcon,
  Hourglass as TimerIcon,
  Timer as StopwatchIcon,
  Gauge as EstimateIcon,
  Save as SaveIcon,
  Layers as CardsIcon,
  Folders as TopicsIcon,
  Package as ExportIcon,
  Mountain as HardFirstIcon,
  Zap as TurboIcon,
  Mic as RoundIcon,
  History as HistoryIcon,
  Shuffle as InterleaveIcon,
  Dices as SuggestRandomIcon,
  Plus as AddedIcon,
  ThumbsUp as HitIcon,
  ThumbsDown as MissIcon,
  Lightbulb as MetaphorIcon,
  Info as TipIcon,
  BookText as ReferencesIcon,
  ClipboardList as GuideIcon,
  Ban as ForbiddenIcon,
  Paperclip as AttachIcon,
  BrainCog as BrandIcon,
} from 'lucide-react'
