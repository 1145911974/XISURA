import { useEffect, useMemo, useState } from 'react';
import { MorphIcon, type IconNode } from 'morphicons/react';
import {
  Check,
  Copy,
  Download,
  Moon,
  Pause,
  Play,
  RotateCcw,
  Search,
  Sun,
  X,
} from 'lucide';
import {
  ICON_CATALOG,
  ICON_GROUPS,
  type IconCatalogEntry,
  type IconGroupId,
  type IconStyleOption,
} from './iconCatalog';
import {
  FINALIZED_PANELS_SUMMARY,
  GLOBAL_REPLACED_HIGHLIGHTS,
  PANEL_DEMO_GROUPS,
} from './PanelDemos';
import {
  CONTROL_DEMO_GROUPS,
  type ControlVariantId,
} from './ControlDemos';

const STORAGE_KEY = 'xisura.designStudio.choices.v8';

export type DecisionChoice = ControlVariantId | 'keep' | 'unsatisfied';
export type SingleStateRef = ControlVariantId | 'current';
export type IconChoiceValue = DecisionChoice | { off: SingleStateRef; on: SingleStateRef };

interface SavedChoices {
  controls: Record<string, DecisionChoice>;
  panels: Record<string, DecisionChoice>;
  icons: Record<string, IconChoiceValue>;
}

const DEFAULT_LOCKED_CHOICES: SavedChoices = {
  controls: {
    'slider-styles': 'D',
    'freq-offset-control': 'A',
    'numeric-stepper': 'C',
    'temp-power-limits': 'A',
    'rpm-target-control': 'keep',
    'auto-threshold-tuning': 'B',
    'lighting-numeric-control': 'keep',
    'toggle-segmented-controls': 'keep',
    'preset-slot-actions': 'keep',
  },
  panels: {
    'home-sys-cards': 'keep',
    'perf-boundary': 'keep',
    'perf-advanced': 'B',
    'gpu-overview': 'C',
    'gpu-tuning': 'A',
    'fan-curve': 'keep',
    'lighting-studio': 'keep',
    'auto-rules': 'A',
    'quick-console-layout': 'keep',
    'auto-decision': 'keep',
    'quick-console-fan': 'keep',
    'preset-picker': 'A',
  },
  icons: {
    home: 'C',
    performance: 'B',
    fan: 'A',
    'mode-office': 'C',
    'mode-gaming': 'C',
    'mode-turbo': 'B',
    'mode-turbo-extreme': 'C',
    'mode-custom': 'C',
    osd: 'B',
    'high-refresh': 'C',
    'kb-backlight': 'B',
    'mux-integrated': 'A',
    'strategy-balanced': 'A',
    'strategy-response': 'C',
    cpu: 'A',
    'storage-drive': 'A',
    'perf-curve': 'B',
    'perf-clock': 'B',
    'perf-temp': 'A',
    'perf-spl': 'A',
    gpu: 'B',
    wifi: 'A',
    bluetooth: 'B',
    'fn-lock': 'B',
    touchpad: 'A',
    'lid-logo': 'A',
    'strong-cooling': 'A',
    'mic-mute': 'A',
    'keep-awake': 'A',
    'mux-discrete': 'A',
    'strategy-quiet': 'B',
    'ram-stick': 'B',
    automation: 'B',
    settings: 'A',
    'mode-turbo-quiet': 'keep',
    'win-lock': 'keep',
    'perf-sppt': 'C',
    'auto-schedule': 'C',
    'mux-hybrid': 'C',
    lighting: 'keep',
  },
};

function fpNode(node: IconNode, special?: string): string {
  return special ? `special:${special}` : JSON.stringify(node);
}

function isSplitChoice(v: IconChoiceValue | undefined): v is { off: SingleStateRef; on: SingleStateRef } {
  return typeof v === 'object' && v !== null && 'off' in v && 'on' in v;
}

function resolveIconState(item: IconCatalogEntry, choice: IconChoiceValue | undefined) {
  let offRef: SingleStateRef = 'current';
  let onRef: SingleStateRef = 'current';
  if (isSplitChoice(choice)) {
    offRef = choice.off;
    onRef = choice.on;
  } else if (choice && choice !== 'keep' && choice !== 'unsatisfied') {
    offRef = choice;
    onRef = choice;
  }
  const offOpt = offRef !== 'current' ? item.options.find((o) => o.id === offRef) : undefined;
  const onOpt = onRef !== 'current' ? item.options.find((o) => o.id === onRef) : undefined;
  const isSplit = offRef !== onRef;
  return {
    offRef,
    onRef,
    offOpt,
    onOpt,
    offNode: offOpt ? offOpt.offIcon : item.currentOff,
    offSpecial: offOpt ? offOpt.special : item.currentSpecial,
    onNode: onOpt ? onOpt.onIcon : item.currentOn,
    onSpecial: onOpt ? onOpt.special : item.currentSpecial,
    isSplit,
    label: isSplit
      ? `关:${offRef === 'current' ? '原' : offRef}·开:${onRef === 'current' ? '原' : onRef}`
      : choice === 'keep'
      ? '保持'
      : choice === 'unsatisfied'
      ? '重做'
      : choice
      ? String(choice)
      : '待选',
  };
}

function loadChoices(): SavedChoices {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) {
      return {
        controls: { ...DEFAULT_LOCKED_CHOICES.controls },
        panels: { ...DEFAULT_LOCKED_CHOICES.panels },
        icons: { ...DEFAULT_LOCKED_CHOICES.icons },
      };
    }
    const parsed = JSON.parse(raw) as Partial<SavedChoices>;
    return {
      controls: {
        ...DEFAULT_LOCKED_CHOICES.controls,
        ...(parsed.controls && typeof parsed.controls === 'object' ? parsed.controls : {}),
      },
      panels: {
        ...DEFAULT_LOCKED_CHOICES.panels,
        ...(parsed.panels && typeof parsed.panels === 'object' ? parsed.panels : {}),
      },
      icons: {
        ...DEFAULT_LOCKED_CHOICES.icons,
        ...(parsed.icons && typeof parsed.icons === 'object' ? parsed.icons : {}),
      },
    };
  } catch {
    return {
      controls: { ...DEFAULT_LOCKED_CHOICES.controls },
      panels: { ...DEFAULT_LOCKED_CHOICES.panels },
      icons: { ...DEFAULT_LOCKED_CHOICES.icons },
    };
  }
}

const ACCENTS = [
  { id: 'office', label: '办公蓝', hex: '#38a8ff', rgb: '56, 168, 255' },
  { id: 'gaming', label: '游戏橙', hex: '#ff7a18', rgb: '255, 122, 24' },
  { id: 'turbo', label: '狂飙红', hex: '#ff2438', rgb: '255, 36, 56' },
  { id: 'custom2', label: '翡翠绿', hex: '#10b981', rgb: '16, 185, 129' },
  { id: 'custom3', label: '极光紫', hex: '#a855f7', rgb: '168, 85, 247' },
] as const;

function StudioBaselineGlyph({
  entry,
  checked,
  size = 20,
  color,
}: {
  entry: IconCatalogEntry;
  checked: boolean;
  size?: number;
  color: string;
}) {
  if (entry.currentSpecial === 'high-refresh-current') {
    return (
      <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth={checked ? 2.0 : 1.75} strokeLinecap="round" strokeLinejoin="round">
        <rect x="2.5" y="4" width="19" height="16" rx="3.5" />
        <text x="12" y="14.5" textAnchor="middle" fill={color} stroke="none" fontSize={checked ? '7.3' : '8.3'} fontWeight="700">
          {checked ? '240' : '60'}
        </text>
      </svg>
    );
  }
  const node: IconNode = checked ? entry.currentOn : entry.currentOff;
  return (
    <MorphIcon
      icon={node}
      size={size}
      color={color}
      strokeWidth={checked ? 2.0 : 1.75}
      spring="snappy"
      reducedMotion="user"
    />
  );
}

function StudioIconGlyph({
  opt,
  checked,
  size = 26,
  color,
}: {
  opt: IconStyleOption;
  checked: boolean;
  size?: number;
  color: string;
}) {
  if (opt.special === 'high-refresh-a' || opt.special === 'high-refresh-b' || opt.special === 'high-refresh-c') {
    const label = opt.special === 'high-refresh-b' ? (checked ? '240Hz' : '60Hz') : checked ? '240' : '60';
    return (
      <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth={checked ? 2.0 : 1.75} strokeLinecap="round" strokeLinejoin="round">
        {opt.special === 'high-refresh-a' && <rect x="2.5" y="4" width="19" height="16" rx="3.5" />}
        {opt.special === 'high-refresh-b' && <rect x="1.5" y="5.5" width="21" height="13" rx="6.5" />}
        {opt.special === 'high-refresh-c' && (
          <circle cx="12" cy="12" r="9.5" strokeDasharray={checked ? '60 0' : '4 3.5'} style={{ transition: 'stroke-dasharray 280ms ease' }} />
        )}
        <text
          x="12"
          y="14.5"
          textAnchor="middle"
          fill={color}
          stroke="none"
          fontSize={opt.special === 'high-refresh-b' ? (checked ? '5.6' : '6.4') : checked ? '7.2' : '8.2'}
          fontWeight="700"
          fontFamily="Segoe UI, system-ui, sans-serif"
          style={{ transition: 'font-size 180ms ease' }}
        >
          {label}
        </text>
      </svg>
    );
  }

  if (opt.special === 'osd-b') {
    return (
      <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth={checked ? 2.0 : 1.75} strokeLinecap="round" strokeLinejoin="round">
        <rect x="2.5" y="4" width="19" height="13" rx="2.5" />
        <path d="M8.5 20h7M12 17v3" />
        <text
          x="12"
          y="12.6"
          textAnchor="middle"
          fill={color}
          stroke="none"
          fontSize="5.8"
          fontWeight="700"
          opacity={checked ? 1 : 0.4}
          style={{ transition: 'opacity 200ms ease' }}
        >
          OSD
        </text>
        {!checked && <line x1="4" y1="3" x2="20" y2="18" stroke={color} strokeWidth="1.9" />}
      </svg>
    );
  }

  if (opt.special === 'fn-a' || opt.special === 'fn-b') {
    return (
      <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth={checked ? 2.0 : 1.75} strokeLinecap="round" strokeLinejoin="round">
        <rect
          x="2.5"
          y="5"
          width="19"
          height="14"
          rx="3.8"
          strokeDasharray={opt.special === 'fn-a' && !checked ? '3.2 2.4' : 'none'}
          fill={opt.special === 'fn-a' && checked ? 'rgba(255,255,255,0.16)' : 'none'}
          style={{ transition: 'all 220ms ease' }}
        />
        <text
          x={opt.special === 'fn-b' && checked ? '10.6' : '12'}
          y="14.7"
          textAnchor="middle"
          fill={color}
          stroke="none"
          fontSize="8.6"
          fontWeight="700"
          fontFamily="Segoe UI, system-ui, sans-serif"
          style={{ transition: 'all 200ms ease' }}
        >
          Fn
        </text>
        {opt.special === 'fn-b' && (
          <g style={{ opacity: checked ? 1 : 0, transform: checked ? 'scale(1)' : 'scale(0.5)', transformOrigin: '18.5px 6.5px', transition: 'all 220ms cubic-bezier(0.22,1,0.36,1)' }}>
            <rect x="16" y="4.5" width="5.5" height="4.8" rx="1.2" fill={color} stroke="none" />
            <path d="M17.2 4.5V3.4a1.55 1.55 0 0 1 3.1 0v1.1" strokeWidth="1.4" />
          </g>
        )}
      </svg>
    );
  }

  if (opt.special === 'win-a' || opt.special === 'win-b') {
    return (
      <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth={checked ? 2.0 : 1.7} strokeLinecap="round" strokeLinejoin="round">
        {opt.special === 'win-a' && (
          <rect x="2" y="2" width="20" height="20" rx="5" opacity={checked ? 1 : 0.25} style={{ transition: 'opacity 220ms ease' }} />
        )}
        <rect x="5.5" y="5.5" width="5.5" height="5.5" rx="1.2" fill={checked ? color : 'none'} fillOpacity={checked ? 0.22 : 0} />
        <rect x="13" y="5.5" width="5.5" height="5.5" rx="1.2" fill={checked ? color : 'none'} fillOpacity={checked ? 0.22 : 0} />
        <rect x="5.5" y="13" width="5.5" height="5.5" rx="1.2" fill={checked ? color : 'none'} fillOpacity={checked ? 0.22 : 0} />
        <rect x="13" y="13" width="5.5" height="5.5" rx="1.2" fill={checked ? color : 'none'} fillOpacity={checked ? 0.22 : 0} />
        {opt.special === 'win-b' && checked && (
          <g>
            <circle cx="18.2" cy="5.8" r="4.2" fill="#0f172a" fillOpacity="0.82" stroke="none" />
            <rect x="15.8" y="5.2" width="4.8" height="3.8" rx="0.9" fill={color} stroke="none" />
            <path d="M16.9 5.2V4.1a1.3 1.3 0 0 1 2.6 0v1.1" stroke={color} strokeWidth="1.3" />
          </g>
        )}
      </svg>
    );
  }

  if (opt.special === 'touchpad-b') {
    return (
      <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth={checked ? 2.0 : 1.75} strokeLinecap="round" strokeLinejoin="round">
        <rect x="2.5" y="4.5" width="19" height="15" rx="3" />
        <line x1="2.5" y1="14.5" x2="21.5" y2="14.5" />
        <line x1="12" y1="14.5" x2="12" y2="19.5" />
        {checked ? (
          <>
            <circle cx="12" cy="9.5" r="2.2" fill={color} stroke="none" />
            <circle cx="12" cy="9.5" r="4.2" opacity="0.55" strokeWidth="1.2" />
          </>
        ) : (
          <path d="M9.5 7l5 5M14.5 7l-5 5" strokeWidth="1.7" />
        )}
      </svg>
    );
  }

  if (opt.special === 'lid-wave-b') {
    return (
      <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth={checked ? 2.0 : 1.7} strokeLinecap="round" strokeLinejoin="round">
        <rect x="2.5" y="4" width="19" height="14" rx="3" fill={checked ? 'rgba(255,255,255,0.12)' : 'none'} />
        <line x1="7" y1="20.5" x2="17" y2="20.5" strokeWidth="1.8" />
        <path
          d="M5.8 11.4c2.1-3.2 4.1-3.2 6.2 0s4.1 3.2 6.2 0"
          strokeWidth={checked ? 2.35 : 1.6}
          opacity={checked ? 1 : 0.45}
          style={{ transition: 'all 240ms ease' }}
        />
        {checked && <path d="M12 1.2v1.6M4.2 1.9l1.1 1.1M19.8 1.9l-1.1 1.1" strokeWidth="1.6" />}
      </svg>
    );
  }

  if (opt.special === 'lid-emblem-c') {
    return (
      <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth={checked ? 2.0 : 1.7} strokeLinecap="round" strokeLinejoin="round">
        <rect x="2.5" y="4" width="19" height="14" rx="3" />
        <line x1="7" y1="20.5" x2="17" y2="20.5" strokeWidth="1.8" />
        <polygon
          points="12,7.2 15.6,11 12,14.8 8.4,11"
          fill={checked ? color : 'none'}
          fillOpacity={checked ? 0.35 : 0}
          style={{ transition: 'all 220ms ease' }}
        />
        {checked && <path d="M12 1.2v1.5M18.6 7.4h1.3M4.1 7.4h1.3" strokeWidth="1.5" />}
      </svg>
    );
  }

  if (opt.special === 'auto-ring-a') {
    return (
      <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth={checked ? 2.0 : 1.75} strokeLinecap="round" strokeLinejoin="round">
        <circle
          cx="12"
          cy="12"
          r="9.5"
          strokeDasharray={checked ? '60 0' : '3.8 3.2'}
          style={{ transition: 'stroke-dasharray 280ms ease' }}
        />
        <text
          x="12"
          y="14.1"
          textAnchor="middle"
          fill={color}
          stroke="none"
          fontSize="5.4"
          fontWeight="750"
          fontFamily="Segoe UI, system-ui, sans-serif"
          opacity={checked ? 1 : 0.72}
          style={{ transition: 'opacity 200ms ease' }}
        >
          AUTO
        </text>
        {checked && <path d="M18.6 5.2l1.8 1.2-1.8 1.2" strokeWidth="1.5" />}
      </svg>
    );
  }

  if (opt.special === 'auto-badge-b') {
    return (
      <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke={color} strokeWidth={checked ? 2.0 : 1.75} strokeLinecap="round" strokeLinejoin="round">
        <rect
          x="3.5"
          y="4.5"
          width="17"
          height="15"
          rx="4"
          fill={checked ? 'rgba(255,255,255,0.14)' : 'none'}
          style={{ transition: 'fill 200ms ease' }}
        />
        <text
          x="12"
          y="15.1"
          textAnchor="middle"
          fill={color}
          stroke="none"
          fontSize="9.6"
          fontWeight="750"
          fontFamily="Segoe UI, system-ui, sans-serif"
        >
          A
        </text>
        {checked && <path d="M16.2 3.2a8.2 8.2 0 0 1 4.6 4.4" strokeWidth="1.6" />}
      </svg>
    );
  }

  return (
    <MorphIcon
      icon={checked ? opt.onIcon : opt.offIcon}
      size={size}
      color={color}
      strokeWidth={checked ? 2.0 : 1.75}
      spring="snappy"
      reducedMotion="user"
    />
  );
}

function StudioResolvedGlyph({
  entry,
  choice,
  checked,
  size = 18,
  color,
}: {
  entry: IconCatalogEntry;
  choice: IconChoiceValue | undefined;
  checked: boolean;
  size?: number;
  color: string;
}) {
  const st = resolveIconState(entry, choice);
  const activeOpt = checked ? st.onOpt : st.offOpt;
  const activeSpecial = checked ? st.onSpecial : st.offSpecial;

  if (activeSpecial && activeOpt) {
    return <StudioIconGlyph opt={activeOpt} checked={checked} size={size} color={color} />;
  }
  if (activeSpecial && !activeOpt) {
    return <StudioBaselineGlyph entry={entry} checked={checked} size={size} color={color} />;
  }
  return (
    <MorphIcon
      icon={checked ? st.onNode : st.offNode}
      size={size}
      color={color}
      strokeWidth={checked ? 2.0 : 1.75}
      spring="snappy"
      reducedMotion="user"
    />
  );
}

export function DesignStudioApp() {
  const params = useMemo(() => new URLSearchParams(window.location.search), []);
  const [tab, setTab] = useState<'controls' | 'panels' | 'icons' | 'compare'>(() => {
    const t = params.get('tab');
    if (t === 'panels' || t === 'compare' || t === 'icons' || t === 'controls') return t;
    return 'icons';
  });
  const [activeControlId, setActiveControlId] = useState<string>(
    () => params.get('control') ?? CONTROL_DEMO_GROUPS[0].id,
  );
  const [activePanelId, setActivePanelId] = useState<string>(() => params.get('panel') ?? 'gpu-overview');
  const [iconGroup, setIconGroup] = useState<'conflicts' | 'round7' | 'all' | IconGroupId>(() => {
    const g = params.get('group');
    if (g === 'all' || g === 'round7' || g === 'conflicts' || g === 'nav' || g === 'modes' || g === 'quick' || g === 'muxStrategy' || g === 'hardware') return g;
    return 'conflicts';
  });
  const [search, setSearch] = useState('');
  const [globalOn, setGlobalOn] = useState(() => params.get('checked') === '1');
  const [autoCycle, setAutoCycle] = useState(false);
  const [localToggle, setLocalToggle] = useState<Record<string, boolean>>({});
  const [lightTheme, setLightTheme] = useState(() => params.get('theme') === 'light');
  const [accentIdx, setAccentIdx] = useState(0);
  const [choices, setChoices] = useState<SavedChoices>(loadChoices);
  const [exportOpen, setExportOpen] = useState(() => params.get('export') === '1');
  const [copied, setCopied] = useState(false);

  const accent = ACCENTS[accentIdx];

  useEffect(() => {
    document.documentElement.style.setProperty('--studio-accent', accent.hex);
    document.documentElement.style.setProperty('--studio-accent-rgb', accent.rgb);
  }, [accent]);

  useEffect(() => {
    try {
      window.localStorage.setItem(STORAGE_KEY, JSON.stringify(choices));
    } catch {
      // ignore storage errors
    }
  }, [choices]);

  useEffect(() => {
    if (!autoCycle) return;
    const id = window.setInterval(() => {
      setGlobalOn((prev) => !prev);
      setLocalToggle({});
    }, 1700);
    return () => window.clearInterval(id);
  }, [autoCycle]);

  const controlsCount = Object.keys(choices.controls).length;
  const panelCount = Object.keys(choices.panels).length;
  const iconCount = Object.keys(choices.icons).length;
  const activeControl = CONTROL_DEMO_GROUPS.find((c) => c.id === activeControlId) ?? CONTROL_DEMO_GROUPS[0];
  const activePanel = PANEL_DEMO_GROUPS.find((p) => p.id === activePanelId) ?? PANEL_DEMO_GROUPS[0];
  const round7IconsCount = ICON_CATALOG.filter((ic) => ic.round7).length;

  // Corrected live collision engine:
  // 1) Shared OFF silhouettes are ALLOWED (never flagged!).
  // 2) TRUE conflict (red) = SAME group sharing identical ON silhouette!
  // 3) Cross-group shared ON silhouette = calm info note only (not counted as conflict!).
  const collisionAudit = useMemo(() => {
    const onByGroup = new Map<string, Map<string, Array<{ id: string; label: string }>>>();
    const onGlobal = new Map<string, Array<{ id: string; label: string; group: IconGroupId }>>();

    for (const item of ICON_CATALOG) {
      const st = resolveIconState(item, choices.icons[item.id]);
      const onFp = fpNode(st.onNode, st.onSpecial);
      let gMap = onByGroup.get(item.group);
      if (!gMap) {
        gMap = new Map();
        onByGroup.set(item.group, gMap);
      }
      (gMap.get(onFp) ?? gMap.set(onFp, []).get(onFp)!).push({ id: item.id, label: item.label });
      (onGlobal.get(onFp) ?? onGlobal.set(onFp, []).get(onFp)!).push({ id: item.id, label: item.label, group: item.group });
    }

    const sameGroupOnCollisions: Record<string, string[]> = {};
    const crossGroupOnNotes: Record<string, string[]> = {};
    let sameGroupPairCount = 0;
    let crossGroupPairCount = 0;

    for (const gMap of onByGroup.values()) {
      for (const list of gMap.values()) {
        if (list.length > 1) {
          sameGroupPairCount += 1;
          for (const it of list) {
            sameGroupOnCollisions[it.id] = list.filter((o) => o.id !== it.id).map((o) => o.label);
          }
        }
      }
    }

    for (const list of onGlobal.values()) {
      const distinctGroups = new Set(list.map((x) => x.group));
      if (distinctGroups.size > 1) {
        crossGroupPairCount += 1;
        for (const it of list) {
          const others = list.filter((o) => o.group !== it.group).map((o) => o.label);
          if (others.length > 0) crossGroupOnNotes[it.id] = others;
        }
      }
    }

    const conflictIds = new Set<string>(Object.keys(sameGroupOnCollisions));

    const optionSameGroupTakenBy = (item: IconCatalogEntry, opt: IconStyleOption): string[] => {
      const fp = fpNode(opt.onIcon, opt.special);
      const owners = onByGroup.get(item.group)?.get(fp) ?? [];
      return owners.filter((o) => o.id !== item.id).map((o) => o.label);
    };

    const optionCrossGroupUsedBy = (item: IconCatalogEntry, opt: IconStyleOption): string[] => {
      const fp = fpNode(opt.onIcon, opt.special);
      const owners = onGlobal.get(fp) ?? [];
      return owners.filter((o) => o.group !== item.group).map((o) => o.label);
    };

    return {
      sameGroupOnCollisions,
      crossGroupOnNotes,
      sameGroupPairCount,
      crossGroupPairCount,
      conflictIds,
      optionSameGroupTakenBy,
      optionCrossGroupUsedBy,
    };
  }, [choices.icons]);

  const filteredIcons = useMemo(() => {
    const q = search.trim().toLowerCase();
    return ICON_CATALOG.filter((item) => {
      if (iconGroup === 'conflicts') {
        // Show true same-group colliding icons + sibling mode cluster so user can mix/match effortlessly
        if (!collisionAudit.conflictIds.has(item.id) && item.group !== 'modes') return false;
      }
      if (iconGroup === 'round7' && !item.round7) return false;
      if (iconGroup !== 'all' && iconGroup !== 'conflicts' && iconGroup !== 'round7' && item.group !== iconGroup) return false;
      if (!q) return true;
      return item.label.toLowerCase().includes(q) || item.id.toLowerCase().includes(q);
    });
  }, [iconGroup, search, collisionAudit.conflictIds]);

  const pickControl = (id: string, variant: DecisionChoice) => {
    setChoices((prev) => ({ ...prev, controls: { ...prev.controls, [id]: variant } }));
  };

  const pickPanel = (id: string, variant: DecisionChoice) => {
    setChoices((prev) => ({ ...prev, panels: { ...prev.panels, [id]: variant } }));
  };

  const pickIcon = (id: string, variant: IconChoiceValue) => {
    setChoices((prev) => ({ ...prev, icons: { ...prev.icons, [id]: variant } }));
  };

  const pickIconSingleState = (item: IconCatalogEntry, side: 'off' | 'on', optId: ControlVariantId) => {
    setChoices((prev) => {
      const st = resolveIconState(item, prev.icons[item.id]);
      const nextOff: SingleStateRef = side === 'off' ? optId : st.offRef;
      const nextOn: SingleStateRef = side === 'on' ? optId : st.onRef;
      const nextVal: IconChoiceValue = nextOff === nextOn && nextOff !== 'current'
        ? nextOff
        : { off: nextOff, on: nextOn };
      return { ...prev, icons: { ...prev.icons, [item.id]: nextVal } };
    });
  };

  const resetAll = () => {
    setChoices({
      controls: {},
      panels: { ...DEFAULT_LOCKED_CHOICES.panels },
      icons: { ...DEFAULT_LOCKED_CHOICES.icons },
    });
  };

  const formatDecision = (d: DecisionChoice | undefined, infoName?: string) => {
    if (!d) return '未选择';
    if (d === 'keep') return '不修改（保持现状）';
    if (d === 'unsatisfied') return '均不满意（需重新设计）';
    return `${infoName ? `方案 ${d} · ${infoName}` : `样式 ${d}`}`;
  };

  const exportMarkdown = useMemo(() => {
    const lines: string[] = [
      '# XISURA 设计选择清单（第 6 轮 · 全板块 + 拖动条与数值调节 + 图标）',
      '',
      `> 导出时间：${new Date().toLocaleString('zh-CN')}`,
      `> 进度：拖动条与数值调节 ${controlsCount}/${CONTROL_DEMO_GROUPS.length} · 板块 ${panelCount}/${PANEL_DEMO_GROUPS.length} · 图标 ${iconCount}/${ICON_CATALOG.length}`,
      '',
      '## 一、拖动条与数值调节选择（9 项）',
    ];
    for (const c of CONTROL_DEMO_GROUPS) {
      const pick = choices.controls[c.id];
      const info = c.variants.find((v) => v.id === pick);
      lines.push(`- **${c.scope} · ${c.title}** (\`${c.id}\`)：${formatDecision(pick, info?.name)}`);
    }
    lines.push('', '## 二、控制台已定案 / 保持现状清单');
    for (const fp of FINALIZED_PANELS_SUMMARY) {
      lines.push(`- **${fp.page} · ${fp.title}** (\`${fp.id}\`)：${fp.status} — ${fp.note}`);
    }
    lines.push('', '## 三、全板块选择结果（12 项）');
    for (const p of PANEL_DEMO_GROUPS) {
      const pick = choices.panels[p.id];
      const info = p.variants.find((v) => v.id === pick);
      lines.push(`- **${p.page} · ${p.title}** (\`${p.id}\`)：${formatDecision(pick, info?.name)}`);
    }
    lines.push('', '## 四、全量图标结果（40 项）');
    for (const ic of ICON_CATALOG) {
      const pick = choices.icons[ic.id];
      if (isSplitChoice(pick)) {
        const offName = pick.off === 'current' ? '原关闭态' : `样式 ${pick.off}`;
        const onName = pick.on === 'current' ? '原启用态' : `样式 ${pick.on}`;
        lines.push(`- **${ic.label}** (\`${ic.id}\`)：单态混搭（关闭态：${offName} / 启用态：${onName}）`);
      } else {
        const info = ic.options.find((o) => o.id === pick);
        lines.push(
          `- **${ic.label}** (\`${ic.id}\`)：${
            pick && pick !== 'keep' && pick !== 'unsatisfied'
              ? `样式 ${pick} · ${info?.name} (${info?.pairLabel})`
              : formatDecision(pick)
          }`,
        );
      }
    }
    lines.push('', '## 五、JSON 数据', '```json', JSON.stringify(choices, null, 2), '```');
    return lines.join('\n');
  }, [choices, controlsCount, panelCount, iconCount]);

  const copyExport = async () => {
    try {
      await navigator.clipboard.writeText(exportMarkdown);
    } catch {
      const ta = document.createElement('textarea');
      ta.value = exportMarkdown;
      document.body.appendChild(ta);
      ta.select();
      document.execCommand('copy');
      ta.remove();
    }
    setCopied(true);
    window.setTimeout(() => setCopied(false), 1800);
  };

  const downloadJson = () => {
    const blob = new Blob([JSON.stringify(choices, null, 2)], { type: 'application/json;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'xisura-design-choices-r8.json';
    a.click();
    URL.revokeObjectURL(url);
  };

  const activeControlPick = choices.controls[activeControl.id];
  const activeControlVariant = activeControl.variants.find((v) => v.id === activeControlPick);
  const activePick = choices.panels[activePanel.id];
  const activeVariantObj = activePanel.variants.find((v) => v.id === activePick);

  return (
    <div className={`studio-shell ${lightTheme ? 'studio-light' : ''}`}>
      {/* Top Bar */}
      <header className="studio-topbar">
        <div className="studio-brand">
          <img src="./Brand/JiaolongWaveApp.svg" width={28} height={28} alt="XISURA" />
          <div style={{ display: 'flex', flexDirection: 'column', lineHeight: 1.15 }}>
            <strong style={{ fontSize: 14.5, letterSpacing: '0.02em' }}>XISURA 设计选择工坊</strong>
            <span style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>第 6 轮 · 全覆盖：6 套拖动条 + 8 类数值调节 + 12 板块 + 40 图标</span>
          </div>
        </div>

        <nav className="studio-tabs" aria-label="工坊模式切换">
          <button type="button" className={`studio-tab ${tab === 'controls' ? 'is-active' : ''}`} onClick={() => setTab('controls')}>
            <span>拖动条与数值调节</span>
            <span className="tabular" style={{ fontSize: 11, opacity: 0.8 }}>{controlsCount}/{CONTROL_DEMO_GROUPS.length}</span>
          </button>
          <button type="button" className={`studio-tab ${tab === 'panels' ? 'is-active' : ''}`} onClick={() => setTab('panels')}>
            <span>板块排版方案</span>
            <span className="tabular" style={{ fontSize: 11, opacity: 0.8 }}>{panelCount}/{PANEL_DEMO_GROUPS.length}</span>
          </button>
          <button type="button" className={`studio-tab ${tab === 'icons' ? 'is-active' : ''}`} onClick={() => setTab('icons')}>
            <span>全量图标工坊</span>
            <span className="tabular" style={{ fontSize: 11, opacity: 0.8 }}>{iconCount}/{ICON_CATALOG.length}</span>
          </button>
          <button type="button" className={`studio-tab ${tab === 'compare' ? 'is-active' : ''}`} onClick={() => setTab('compare')}>
            <span>更换前后总览</span>
          </button>
        </nav>

        <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }} title="切换模式氛围色">
            {ACCENTS.map((a, i) => (
              <button
                key={a.id}
                type="button"
                className={`studio-accent-dot ${accentIdx === i ? 'is-active' : ''}`}
                title={a.label}
                onClick={() => setAccentIdx(i)}
                style={{ background: a.hex }}
              />
            ))}
          </div>

          <button
            type="button"
            className="studio-btn"
            style={{ width: 32, padding: 0, justifyContent: 'center' }}
            title={lightTheme ? '切换深色背景' : '切换浅色背景'}
            onClick={() => setLightTheme((v) => !v)}
          >
            <MorphIcon icon={lightTheme ? Moon : Sun} size={15} color="currentColor" strokeWidth={1.9} />
          </button>

          <button type="button" className="studio-btn studio-btn-primary" onClick={() => setExportOpen(true)}>
            <MorphIcon icon={Check} size={14} color="#fff" strokeWidth={2.2} />
            <span>导出选择清单</span>
          </button>
        </div>
      </header>

      {/* Main Body */}
      <div className="studio-body">
        {tab === 'controls' && (
          <>
            <aside className="studio-nav">
              <div style={{ padding: '2px 8px 8px', fontSize: 10.5, fontWeight: 640, color: 'var(--studio-accent)', letterSpacing: '0.02em' }}>
                拖动条与数值调节 ({controlsCount}/{CONTROL_DEMO_GROUPS.length})
              </div>
              {CONTROL_DEMO_GROUPS.map((g) => {
                const picked = choices.controls[g.id];
                const isAct = g.id === activeControl.id;
                return (
                  <button
                    key={g.id}
                    type="button"
                    className={`studio-nav-item ${isAct ? 'is-active' : ''}`}
                    onClick={() => setActiveControlId(g.id)}
                  >
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 1, minWidth: 0 }}>
                      <span style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>{g.scope}</span>
                      <span style={{ fontSize: 12.2, fontWeight: isAct ? 640 : 540, color: 'var(--studio-fg)', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                        {g.title}
                      </span>
                    </div>
                    {picked === 'keep' ? (
                      <span className="studio-badge-keep">保持</span>
                    ) : picked === 'unsatisfied' ? (
                      <span className="studio-badge-redo">重做</span>
                    ) : picked ? (
                      <span className="studio-badge-ok">{picked}</span>
                    ) : (
                      <span style={{ fontSize: 10, color: 'var(--studio-muted)', opacity: 0.78, whiteSpace: 'nowrap', flexShrink: 0 }}>
                        {g.variants.length}套
                      </span>
                    )}
                  </button>
                );
              })}
            </aside>

            <main className="studio-main">
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-end', marginBottom: 14, gap: 16, flexWrap: 'wrap' }}>
                <div>
                  <div style={{ fontSize: 11.5, color: 'var(--studio-accent)', fontWeight: 620, marginBottom: 2 }}>
                    {activeControl.scope} · 交互控件与数值调节（{activeControl.variants.length} 套可选）
                  </div>
                  <h1 style={{ margin: 0, fontSize: 24, fontWeight: 700 }}>{activeControl.title}</h1>
                  <p style={{ margin: '4px 0 0', fontSize: 13, color: 'var(--studio-muted)' }}>{activeControl.summary}</p>
                </div>
                <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
                  <button
                    type="button"
                    className={`pick-btn ${activeControlPick === 'keep' ? 'is-keep' : ''}`}
                    style={{ height: 30, padding: '0 13px' }}
                    onClick={() => pickControl(activeControl.id, 'keep')}
                  >
                    {activeControlPick === 'keep' ? '✓ 已标记不修改' : '不修改此板块'}
                  </button>
                  <button
                    type="button"
                    className={`pick-btn ${activeControlPick === 'unsatisfied' ? 'is-unsatisfied' : ''}`}
                    style={{ height: 30, padding: '0 13px' }}
                    onClick={() => pickControl(activeControl.id, 'unsatisfied')}
                  >
                    {activeControlPick === 'unsatisfied' ? '✓ 已标记均不满意' : '均不满意'}
                  </button>
                </div>
              </div>

              {/* Live Before / After Comparison Banner */}
              <div className="compare-banner">
                <div className="compare-box">
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <strong style={{ fontSize: 12.5 }}>当前效果（更换前）</strong>
                    <span style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>控制台现有样式</span>
                  </div>
                  <div style={{ flex: 1, display: 'flex', flexDirection: 'column', justifyContent: 'center', minHeight: 54 }}>
                    {activeControl.renderCurrent()}
                  </div>
                </div>
                <div className="compare-arrow">→</div>
                <div className="compare-box is-after">
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <strong style={{ fontSize: 12.5, color: 'var(--studio-accent)' }}>更换后效果（实时预览）</strong>
                    <span className="studio-badge-tag">
                      {activeControlPick === 'keep'
                        ? '保持当前效果'
                        : activeControlPick === 'unsatisfied'
                        ? '待重新设计'
                        : activeControlVariant
                        ? `方案 ${activeControlVariant.id} · ${activeControlVariant.name}`
                        : `请在下方选定 A–${activeControl.variants[activeControl.variants.length - 1].id}`}
                    </span>
                  </div>
                  <div style={{ flex: 1, display: 'flex', flexDirection: 'column', justifyContent: 'center', minHeight: 54 }}>
                    {activeControlPick === 'keep'
                      ? activeControl.renderCurrent()
                      : activeControlVariant
                      ? activeControlVariant.render()
                      : activeControl.variants[Math.min(1, activeControl.variants.length - 1)].render()}
                  </div>
                </div>
              </div>

              <div className={activeControl.columns === 2 ? 'panel-grid-2' : 'panel-grid-3'}>
                {activeControl.variants.map((v) => {
                  const picked = activeControlPick === v.id;
                  return (
                    <section key={v.id} className={`variant-card ${picked ? 'is-picked' : ''}`}>
                      <div className="variant-head">
                        <div style={{ display: 'flex', flexDirection: 'column', gap: 1, minWidth: 0 }}>
                          <strong style={{ fontSize: 13.5 }}>方案 {v.id} · {v.name}</strong>
                          <span style={{ fontSize: 11.5, color: 'var(--studio-muted)' }}>{v.desc}</span>
                        </div>
                        <button
                          type="button"
                          className={`pick-btn ${picked ? 'is-picked' : ''}`}
                          onClick={() => pickControl(activeControl.id, v.id)}
                        >
                          {picked ? '✓ 已选定' : '选定此方案'}
                        </button>
                      </div>
                      <div className="variant-stage" style={{ minHeight: 132 }}>{v.render()}</div>
                    </section>
                  );
                })}
              </div>
            </main>
          </>
        )}

        {tab === 'panels' && (
          <>
            <aside className="studio-nav">
              <div style={{ padding: '2px 8px 8px', fontSize: 10.5, fontWeight: 640, color: '#34d399', letterSpacing: '0.02em' }}>
                全部板块已定案 ({PANEL_DEMO_GROUPS.length}/{PANEL_DEMO_GROUPS.length})
              </div>
              {PANEL_DEMO_GROUPS.map((g) => {
                const picked = choices.panels[g.id];
                const isAct = g.id === activePanelId;
                return (
                  <button
                    key={g.id}
                    type="button"
                    className={`studio-nav-item ${isAct ? 'is-active' : ''}`}
                    onClick={() => setActivePanelId(g.id)}
                  >
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 1, minWidth: 0 }}>
                      <span style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>{g.page}</span>
                      <span style={{ fontSize: 12.5, fontWeight: isAct ? 640 : 540, color: 'var(--studio-fg)', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                        {g.title}
                      </span>
                    </div>
                    {picked === 'keep' ? (
                      <span className="studio-badge-keep">保持</span>
                    ) : picked === 'unsatisfied' ? (
                      <span className="studio-badge-redo">重做</span>
                    ) : picked ? (
                      <span className="studio-badge-ok">{picked}</span>
                    ) : (
                      <span className="studio-badge-redo">待定</span>
                    )}
                  </button>
                );
              })}

              <div style={{ marginTop: 10, padding: '10px 8px 4px', borderTop: '1px solid var(--studio-hairline)', fontSize: 10.5, color: 'var(--studio-muted)', display: 'flex', flexDirection: 'column', gap: 4 }}>
                <strong style={{ fontSize: 10.5, color: 'var(--studio-fg)', opacity: 0.78 }}>控制台已定案汇总</strong>
                {FINALIZED_PANELS_SUMMARY.slice(0, 6).map((fp) => (
                  <div key={fp.id} style={{ display: 'flex', justifyContent: 'space-between', gap: 6, fontSize: 10 }}>
                    <span style={{ whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{fp.title}</span>
                    <span style={{ opacity: 0.8, whiteSpace: 'nowrap', color: '#34d399' }}>已定</span>
                  </div>
                ))}
              </div>
            </aside>

            <main className="studio-main">
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-end', marginBottom: 14, gap: 16, flexWrap: 'wrap' }}>
                <div>
                  <div style={{ fontSize: 11.5, color: 'var(--studio-accent)', fontWeight: 620, marginBottom: 2 }}>
                    {activePanel.page} · {activePanel.round4 ? '第 4 轮新设计' : '对比回顾'}
                  </div>
                  <h1 style={{ margin: 0, fontSize: 24, fontWeight: 700 }}>{activePanel.title}</h1>
                  <p style={{ margin: '4px 0 0', fontSize: 13, color: 'var(--studio-muted)' }}>{activePanel.summary}</p>
                </div>
                <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
                  <button
                    type="button"
                    className={`pick-btn ${activePick === 'keep' ? 'is-keep' : ''}`}
                    style={{ height: 30, padding: '0 13px' }}
                    onClick={() => pickPanel(activePanel.id, 'keep')}
                  >
                    {activePick === 'keep' ? '✓ 已标记不修改' : '不修改此板块'}
                  </button>
                  <button
                    type="button"
                    className={`pick-btn ${activePick === 'unsatisfied' ? 'is-unsatisfied' : ''}`}
                    style={{ height: 30, padding: '0 13px' }}
                    onClick={() => pickPanel(activePanel.id, 'unsatisfied')}
                  >
                    {activePick === 'unsatisfied' ? '✓ 已标记均不满意' : '均不满意'}
                  </button>
                </div>
              </div>

              {/* Prominent Live Before / After Comparison Banner */}
              <div className="compare-banner">
                <div className="compare-box">
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <strong style={{ fontSize: 12.5 }}>当前效果（更换前）</strong>
                    <span style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>控制台现有样式</span>
                  </div>
                  <div style={{ flex: 1, display: 'flex', flexDirection: 'column', justifyContent: 'center' }}>
                    {activePanel.renderCurrent()}
                  </div>
                </div>
                <div className="compare-arrow">→</div>
                <div className="compare-box is-after">
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <strong style={{ fontSize: 12.5, color: 'var(--studio-accent)' }}>更换后效果（实时预览）</strong>
                    <span className="studio-badge-tag">
                      {activePick === 'keep'
                        ? '保持当前效果'
                        : activePick === 'unsatisfied'
                        ? '待重新设计'
                        : activeVariantObj
                        ? `方案 ${activeVariantObj.id} · ${activeVariantObj.name}`
                        : '请在下方选定 A / B / C'}
                    </span>
                  </div>
                  <div style={{ flex: 1, display: 'flex', flexDirection: 'column', justifyContent: 'center' }}>
                    {activePick === 'keep'
                      ? activePanel.renderCurrent()
                      : activeVariantObj
                      ? activeVariantObj.render()
                      : activePanel.variants[0].render()}
                  </div>
                </div>
              </div>

              <div className={activePanel.layout === 'stack' ? 'panel-grid-stack' : 'panel-grid-3'}>
                {activePanel.variants.map((v) => {
                  const picked = activePick === v.id;
                  return (
                    <section key={v.id} className={`variant-card ${picked ? 'is-picked' : ''}`}>
                      <div className="variant-head">
                        <div style={{ display: 'flex', flexDirection: 'column', gap: 1, minWidth: 0 }}>
                          <strong style={{ fontSize: 13.5 }}>方案 {v.id} · {v.name}</strong>
                          <span style={{ fontSize: 11.5, color: 'var(--studio-muted)' }}>{v.desc}</span>
                        </div>
                        <button
                          type="button"
                          className={`pick-btn ${picked ? 'is-picked' : ''}`}
                          onClick={() => pickPanel(activePanel.id, v.id)}
                        >
                          {picked ? '✓ 已选定' : '选定此方案'}
                        </button>
                      </div>
                      <div className="variant-stage">{v.render()}</div>
                    </section>
                  );
                })}
              </div>
            </main>
          </>
        )}

        {tab === 'icons' && (
          <main className="studio-main" style={{ width: '100%' }}>
            {/* Icon Toolbar */}
            <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 12, marginBottom: 14 }}>
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
                <button type="button" className={`pick-btn ${iconGroup === 'conflicts' ? 'is-picked' : ''}`} style={{ height: 30, padding: '0 12px' }} onClick={() => setIconGroup('conflicts')}>
                  同区撞车 {collisionAudit.sameGroupPairCount}（含模式组）
                </button>
                <button type="button" className={`pick-btn ${iconGroup === 'round7' ? 'is-picked' : ''}`} style={{ height: 30, padding: '0 12px' }} onClick={() => setIconGroup('round7')}>
                  6 样式扩充 {round7IconsCount}
                </button>
                <button type="button" className={`pick-btn ${iconGroup === 'all' ? 'is-picked' : ''}`} style={{ height: 30, padding: '0 12px' }} onClick={() => setIconGroup('all')}>
                  全部 {ICON_CATALOG.length}
                </button>
                {ICON_GROUPS.map((g) => (
                  <button key={g.id} type="button" className={`pick-btn ${iconGroup === g.id ? 'is-picked' : ''}`} style={{ height: 30, padding: '0 12px' }} onClick={() => setIconGroup(g.id)}>
                    {g.label} {g.count}
                  </button>
                ))}
              </div>

              <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                <div style={{ position: 'relative', display: 'inline-flex', alignItems: 'center' }}>
                  <span style={{ position: 'absolute', left: 9, display: 'inline-flex', pointerEvents: 'none', color: 'var(--studio-muted)' }}>
                    <MorphIcon icon={Search} size={13.5} color="currentColor" strokeWidth={2} />
                  </span>
                  <input
                    type="text"
                    value={search}
                    onChange={(e) => setSearch(e.target.value)}
                    placeholder="搜索图标名称…"
                    style={{
                      height: 30,
                      width: 170,
                      paddingLeft: 28,
                      paddingRight: 10,
                      borderRadius: 8,
                      border: '1px solid var(--studio-border)',
                      background: 'var(--studio-card)',
                      fontSize: 12,
                      outline: 'none',
                    }}
                  />
                </div>

                <button
                  type="button"
                  className="studio-btn"
                  style={{ height: 30 }}
                  onClick={() => {
                    setGlobalOn((v) => !v);
                    setLocalToggle({});
                  }}
                >
                  <span>全部状态：{globalOn ? '已启用' : '未启用'}</span>
                </button>

                <button
                  type="button"
                  className={`studio-btn ${autoCycle ? 'studio-btn-primary' : ''}`}
                  style={{ height: 30 }}
                  onClick={() => setAutoCycle((v) => !v)}
                >
                  <MorphIcon icon={autoCycle ? Pause : Play} size={13} color={autoCycle ? '#fff' : 'currentColor'} strokeWidth={2} />
                  <span>{autoCycle ? '停止循环' : '自动循环动画'}</span>
                </button>
              </div>
            </div>

            {/* Corrected Live Same-Group Collision Banner */}
            <div className={`conflict-banner ${collisionAudit.sameGroupPairCount > 0 ? 'has-issues' : 'is-clean'}`}>
              <div style={{ display: 'flex', alignItems: 'center', gap: 10, flexWrap: 'wrap' }}>
                <strong style={{ fontSize: 13 }}>
                  {collisionAudit.sameGroupPairCount > 0
                    ? `⚠ 同区启用态撞车：${collisionAudit.sameGroupPairCount} 组（共 ${collisionAudit.conflictIds.size} 枚）`
                    : '✓ 同区启用态零撞车！'}
                </strong>
                <span style={{ fontSize: 11.5, color: 'var(--studio-muted)' }}>
                  已修正规则：允许同系列共享关闭态、允许跨页面同语义复用；每个候选卡支持「选定整套」或单独「仅用关闭态 / 仅用启用态」
                </span>
              </div>
              <span className="tabular" style={{ fontSize: 11, fontWeight: 620, color: collisionAudit.sameGroupPairCount > 0 ? '#fda4af' : '#34d399' }}>
                同区撞车 {collisionAudit.sameGroupPairCount} · 跨区参考 {collisionAudit.crossGroupPairCount}
              </span>
            </div>

            {/* Icon Rows */}
            <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              {filteredIcons.map((item) => {
                const picked = choices.icons[item.id];
                const resolved = resolveIconState(item, picked);
                const cmpKey = `cmp-${item.id}`;
                const cmpOn = localToggle[cmpKey] ?? globalOn;
                const onCols = collisionAudit.sameGroupOnCollisions[item.id] ?? [];
                const crossNotes = collisionAudit.crossGroupOnNotes[item.id] ?? [];
                const hasRowConflict = onCols.length > 0;
                const glyphBaseColor = lightTheme ? (cmpOn ? '#ffffff' : '#334155') : cmpOn ? '#ffffff' : 'rgba(241,245,249,0.8)';
                return (
                  <div key={item.id} className={`icon-row ${hasRowConflict ? 'has-row-conflict' : ''}`}>
                    <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 6 }}>
                      <div style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
                        <strong style={{ fontSize: 13.5 }}>{item.label}</strong>
                        {resolved.isSplit ? (
                          <span className="studio-badge-tag" style={{ fontSize: 9.5 }}>{resolved.label}</span>
                        ) : picked === 'keep' ? (
                          <span className="studio-badge-keep">保持</span>
                        ) : picked === 'unsatisfied' ? (
                          <span className="studio-badge-redo">重做</span>
                        ) : picked ? (
                          <span className="studio-badge-ok">{String(picked)}</span>
                        ) : null}
                        {item.round7 && (
                          <span className="studio-badge-tag" style={{ fontSize: 9.5 }}>{item.options.length} 套</span>
                        )}
                      </div>

                      {/* Real-time same-group error vs calm cross-group info note */}
                      {onCols.length > 0 && (
                        <span className="conflict-pill is-on" style={{ width: 'fit-content' }}>
                          ⚠ 同区撞车：{onCols.join('、')}
                        </span>
                      )}
                      {onCols.length === 0 && crossNotes.length > 0 && (
                        <span className="conflict-pill is-info" style={{ width: 'fit-content' }}>
                          跨区同图：{crossNotes.join('、')}
                        </span>
                      )}

                      {/* Live Current -> Resolved After Preview Pair (supports split states!) */}
                      <button
                        type="button"
                        onClick={() => setLocalToggle((prev) => ({ ...prev, [cmpKey]: !cmpOn }))}
                        title="点击同步切换 当前 vs 更换后 状态"
                        style={{
                          display: 'inline-flex',
                          alignItems: 'center',
                          gap: 6,
                          padding: '4px 6px',
                          borderRadius: 9,
                          background: 'var(--studio-card)',
                          border: '1px solid var(--studio-hairline)',
                          cursor: 'default',
                          width: 'fit-content',
                        }}
                      >
                        <span className={`icon-mini-well ${cmpOn ? 'is-on' : ''}`}>
                          <StudioBaselineGlyph entry={item} checked={cmpOn} size={18} color={glyphBaseColor} />
                        </span>
                        <span style={{ fontSize: 11, color: 'var(--studio-accent)', fontWeight: 700 }}>→</span>
                        <span className={`icon-mini-well ${cmpOn ? 'is-on' : ''}`}>
                          <StudioResolvedGlyph entry={item} choice={picked} checked={cmpOn} size={18} color={glyphBaseColor} />
                        </span>
                        <span style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>
                          {resolved.isSplit ? '混搭' : '对比'}
                        </span>
                      </button>

                      <span style={{ fontSize: 9.8, color: 'var(--studio-muted)', opacity: 0.85 }}>{item.currentNote}</span>
                      <div style={{ display: 'flex', gap: 4 }}>
                        <button type="button" className={`pick-btn ${picked === 'keep' ? 'is-keep' : ''}`} style={{ height: 21, padding: '0 7px', fontSize: 9.5 }} onClick={() => pickIcon(item.id, 'keep')}>
                          不修改
                        </button>
                        <button type="button" className={`pick-btn ${picked === 'unsatisfied' ? 'is-unsatisfied' : ''}`} style={{ height: 21, padding: '0 7px', fontSize: 9.5 }} onClick={() => pickIcon(item.id, 'unsatisfied')}>
                          均不满意
                        </button>
                      </div>
                    </div>

                    <div className="icon-options-grid">
                      {item.options.map((opt) => {
                        const tKey = `${item.id}-${opt.id}`;
                        const isOn = localToggle[tKey] ?? globalOn;
                        const isFullPicked = !isSplitChoice(picked) && picked === opt.id;
                        const isOffPicked = resolved.offRef === opt.id;
                        const isOnPicked = resolved.onRef === opt.id;
                        const sameTaken = collisionAudit.optionSameGroupTakenBy(item, opt);
                        const crossUsed = collisionAudit.optionCrossGroupUsedBy(item, opt);
                        const glyphColor = lightTheme ? (isOn ? '#ffffff' : '#334155') : isOn ? '#ffffff' : 'rgba(241,245,249,0.8)';
                        const staticOffColor = lightTheme ? '#64748b' : 'rgba(226,232,240,0.58)';
                        return (
                          <div key={opt.id} className={`icon-option-card ${isFullPicked ? 'is-picked' : ''} ${sameTaken.length > 0 ? 'has-conflict' : ''}`}>
                            <button
                              type="button"
                              className={`icon-preview-well ${isOn ? 'is-on' : ''}`}
                              title="点击切换 未勾选 / 已勾选 播放过渡动画"
                              onClick={() => setLocalToggle((prev) => ({ ...prev, [tKey]: !isOn }))}
                            >
                              <StudioIconGlyph opt={opt} checked={isOn} size={26} color={glyphColor} />
                            </button>

                            <div style={{ flex: 1, minWidth: 0, display: 'flex', flexDirection: 'column', gap: 5 }}>
                              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6 }}>
                                <strong style={{ fontSize: 12, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                                  样式 {opt.id} · {opt.name}
                                </strong>
                                <button
                                  type="button"
                                  className={`pick-btn ${isFullPicked ? 'is-picked' : ''}`}
                                  style={{ height: 22, padding: '0 8px', fontSize: 10 }}
                                  onClick={() => pickIcon(item.id, opt.id)}
                                >
                                  {isFullPicked ? '已选整套' : '选定整套'}
                                </button>
                              </div>
                              <span style={{ fontSize: 10.5, color: 'var(--studio-muted)', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                                {opt.note}
                              </span>
                              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 6, flexWrap: 'wrap' }}>
                                <span className="icon-pair-chip">
                                  <StudioIconGlyph opt={opt} checked={false} size={12} color={staticOffColor} />
                                  <span>→</span>
                                  <StudioIconGlyph opt={opt} checked={true} size={12} color={accent.hex} />
                                </span>
                                <div className="state-split-btns">
                                  <button
                                    type="button"
                                    className={`state-mini-btn ${isOffPicked ? 'is-state-picked' : ''}`}
                                    title="仅将此样式的关闭态图标应用到当前项"
                                    onClick={() => pickIconSingleState(item, 'off', opt.id)}
                                  >
                                    {isOffPicked ? '✓ 关闭态' : '仅用关闭态'}
                                  </button>
                                  <button
                                    type="button"
                                    className={`state-mini-btn ${isOnPicked ? 'is-state-picked' : ''}`}
                                    title="仅将此样式的启用态图标应用到当前项"
                                    onClick={() => pickIconSingleState(item, 'on', opt.id)}
                                  >
                                    {isOnPicked ? '✓ 启用态' : '仅用启用态'}
                                  </button>
                                </div>
                              </div>
                              {sameTaken.length > 0 && (
                                <span className="conflict-pill is-on" style={{ fontSize: 9, width: 'fit-content' }}>
                                  同区已被「{sameTaken[0]}」占用
                                </span>
                              )}
                              {sameTaken.length === 0 && crossUsed.length > 0 && (
                                <span className="conflict-pill is-info" style={{ fontSize: 9, width: 'fit-content' }}>
                                  跨区同图：{crossUsed[0]}
                                </span>
                              )}
                            </div>
                          </div>
                        );
                      })}
                    </div>
                  </div>
                );
              })}
            </div>
          </main>
        )}

        {tab === 'compare' && (
          <main className="studio-main" style={{ width: '100%' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-end', marginBottom: 16, gap: 12 }}>
              <div>
                <h1 style={{ margin: 0, fontSize: 23, fontWeight: 700 }}>更换前后总览</h1>
                <p style={{ margin: '4px 0 0', fontSize: 12.5, color: 'var(--studio-muted)' }}>
                  直观核对全部已修改板块与 40 枚图标的更换前 / 更换后实时效果。
                </p>
              </div>
              <button
                type="button"
                className="studio-btn"
                style={{ height: 30 }}
                onClick={() => setGlobalOn((v) => !v)}
              >
                <span>图标预览状态：{globalOn ? '已启用' : '未启用'}</span>
              </button>
            </div>

            {/* Section 0: Selected Controls & Numeric Tuning */}
            {CONTROL_DEMO_GROUPS.some((c) => {
              const pk = choices.controls[c.id];
              return pk && pk !== 'keep' && pk !== 'unsatisfied';
            }) && (
              <>
                <h2 style={{ fontSize: 14.5, margin: '0 0 10px' }}>零、已选拖动条与数值调节对比</h2>
                <div className="compare-overview-grid" style={{ marginBottom: 24 }}>
                  {CONTROL_DEMO_GROUPS.filter((c) => {
                    const pk = choices.controls[c.id];
                    return pk && pk !== 'keep' && pk !== 'unsatisfied';
                  }).map((c) => {
                    const pk = choices.controls[c.id];
                    const chosen = c.variants.find((v) => v.id === pk);
                    if (!chosen) return null;
                    return (
                      <div key={c.id} className="compare-box">
                        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                          <strong style={{ fontSize: 12.5 }}>{c.scope} · {c.title}</strong>
                          <span className="studio-badge-tag">方案 {chosen.id} · {chosen.name}</span>
                        </div>
                        <div style={{ display: 'grid', gridTemplateColumns: '1fr 22px 1fr', gap: 8, alignItems: 'center' }}>
                          <div><div style={{ fontSize: 9.5, color: 'var(--studio-muted)', marginBottom: 4 }}>更换前</div>{c.renderCurrent()}</div>
                          <div className="compare-arrow" style={{ fontSize: 14 }}>→</div>
                          <div><div style={{ fontSize: 9.5, color: 'var(--studio-accent)', marginBottom: 4 }}>更换后</div>{chosen.render()}</div>
                        </div>
                      </div>
                    );
                  })}
                </div>
              </>
            )}

            {/* Section 1: Replaced Panels */}
            <h2 style={{ fontSize: 14.5, margin: '0 0 10px' }}>一、已应用 / 待定板块对比</h2>
            <div className="compare-overview-grid" style={{ marginBottom: 24 }}>
              {GLOBAL_REPLACED_HIGHLIGHTS.map((item) => (
                <div key={item.id} className="compare-box">
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <strong style={{ fontSize: 12.5 }}>{item.page} · {item.title}</strong>
                    <span className="studio-badge-tag">{item.status}</span>
                  </div>
                  <div style={{ display: 'grid', gridTemplateColumns: '1fr 22px 1fr', gap: 8, alignItems: 'center' }}>
                    <div><div style={{ fontSize: 9.5, color: 'var(--studio-muted)', marginBottom: 4 }}>更换前</div>{item.renderBefore()}</div>
                    <div className="compare-arrow" style={{ fontSize: 14 }}>→</div>
                    <div><div style={{ fontSize: 9.5, color: 'var(--studio-accent)', marginBottom: 4 }}>更换后</div>{item.renderAfter()}</div>
                  </div>
                </div>
              ))}

              {PANEL_DEMO_GROUPS.filter((p) => {
                const pk = choices.panels[p.id];
                return pk === 'A' || pk === 'B' || pk === 'C' || p.id === 'gpu-overview';
              }).map((p) => {
                const pk = choices.panels[p.id];
                const chosen = p.variants.find((v) => v.id === pk);
                return (
                  <div key={p.id} className="compare-box">
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                      <strong style={{ fontSize: 12.5 }}>{p.page} · {p.title}</strong>
                      <span className={chosen ? 'studio-badge-tag' : 'studio-badge-redo'}>
                        {chosen ? `方案 ${chosen.id} · 已应用` : '待第 4 轮选定'}
                      </span>
                    </div>
                    <div style={{ display: 'grid', gridTemplateColumns: '1fr 22px 1fr', gap: 8, alignItems: 'center' }}>
                      <div><div style={{ fontSize: 9.5, color: 'var(--studio-muted)', marginBottom: 4 }}>更换前</div>{p.renderCurrent()}</div>
                      <div className="compare-arrow" style={{ fontSize: 14 }}>→</div>
                      <div>
                        <div style={{ fontSize: 9.5, color: 'var(--studio-accent)', marginBottom: 4 }}>
                          {chosen ? `更换后（方案 ${chosen.id}）` : '预览（方案 A）'}
                        </div>
                        {(chosen ?? p.variants[0]).render()}
                      </div>
                    </div>
                  </div>
                );
              })}
            </div>

            {/* Section 2: All 40 Icons Grid */}
            <h2 style={{ fontSize: 14.5, margin: '0 0 10px' }}>二、全量 40 枚图标对比（原图标 → 新图标）</h2>
            <div className="compare-icon-grid">
              {ICON_CATALOG.map((item) => {
                const pk = choices.icons[item.id];
                const resolved = resolveIconState(item, pk);
                const opt = !isSplitChoice(pk) ? item.options.find((o) => o.id === pk) : undefined;
                const glyphColor = lightTheme ? (globalOn ? '#ffffff' : '#334155') : globalOn ? '#ffffff' : 'rgba(241,245,249,0.85)';
                return (
                  <div key={item.id} className="compare-icon-tile">
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6 }}>
                      <strong style={{ fontSize: 12 }}>{item.label}</strong>
                      {resolved.isSplit ? (
                        <span className="studio-badge-tag" style={{ fontSize: 9 }}>{resolved.label}</span>
                      ) : opt ? (
                        <span className="studio-badge-ok" title={`已更换：样式 ${opt.id}`}>{opt.id}</span>
                      ) : pk === 'keep' ? (
                        <span className="studio-badge-keep">保持</span>
                      ) : (
                        <span className="studio-badge-redo">待选</span>
                      )}
                    </div>
                    <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
                      <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                        <span className={`icon-mini-well ${globalOn ? 'is-on' : ''}`}>
                          <StudioBaselineGlyph entry={item} checked={globalOn} size={18} color={glyphColor} />
                        </span>
                        <span style={{ color: 'var(--studio-accent)', fontWeight: 700 }}>→</span>
                        <span className={`icon-mini-well ${globalOn ? 'is-on' : ''}`}>
                          <StudioResolvedGlyph entry={item} choice={pk} checked={globalOn} size={18} color={glyphColor} />
                        </span>
                      </div>
                      <span style={{ fontSize: 9.5, color: 'var(--studio-muted)', textAlign: 'right' }}>
                        {resolved.isSplit ? '单态混搭' : opt ? opt.name : pk === 'keep' ? '保持原样' : '待选'}
                      </span>
                    </div>
                  </div>
                );
              })}
            </div>
          </main>
        )}
      </div>

      {/* Export Drawer */}
      {exportOpen && (
        <div className="drawer-backdrop" onMouseDown={() => setExportOpen(false)}>
          <div className="drawer-panel" onMouseDown={(e) => e.stopPropagation()}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <div>
                <h2 style={{ margin: 0, fontSize: 17, fontWeight: 700 }}>导出选择清单</h2>
                <span style={{ fontSize: 11.5, color: 'var(--studio-muted)' }}>
                  控件 {controlsCount}/{CONTROL_DEMO_GROUPS.length} · 板块 {panelCount}/{PANEL_DEMO_GROUPS.length} · 图标 {iconCount}/{ICON_CATALOG.length}（自动本地保存）
                </span>
              </div>
              <button
                type="button"
                className="studio-btn"
                style={{ width: 30, height: 30, padding: 0, justifyContent: 'center' }}
                onClick={() => setExportOpen(false)}
              >
                <MorphIcon icon={X} size={15} color="currentColor" strokeWidth={2} />
              </button>
            </div>

            <textarea
              readOnly
              value={exportMarkdown}
              style={{
                flex: 1,
                minHeight: 0,
                width: '100%',
                borderRadius: 10,
                border: '1px solid var(--studio-border)',
                background: 'var(--studio-card)',
                color: 'var(--studio-fg)',
                padding: 12,
                fontFamily: 'Consolas, "Cascadia Mono", monospace',
                fontSize: 11.5,
                lineHeight: 1.5,
                resize: 'none',
                outline: 'none',
              }}
            />

            <div style={{ display: 'flex', justifyContent: 'space-between', gap: 10 }}>
              <button type="button" className="studio-btn" onClick={resetAll}>
                <MorphIcon icon={RotateCcw} size={13.5} color="currentColor" strokeWidth={2} />
                <span>重置第 4 轮待选项</span>
              </button>
              <div style={{ display: 'inline-flex', gap: 8 }}>
                <button type="button" className="studio-btn" onClick={downloadJson}>
                  <MorphIcon icon={Download} size={13.5} color="currentColor" strokeWidth={2} />
                  <span>下载 JSON</span>
                </button>
                <button type="button" className="studio-btn studio-btn-primary" onClick={copyExport}>
                  <MorphIcon icon={copied ? Check : Copy} size={13.5} color="#fff" strokeWidth={2} />
                  <span>{copied ? '已复制清单' : '一键复制清单'}</span>
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
