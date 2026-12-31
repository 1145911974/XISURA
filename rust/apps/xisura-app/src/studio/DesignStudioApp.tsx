import { useEffect, useMemo, useState } from 'react';
import { MorphIcon } from 'morphicons/react';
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
  type IconGroupId,
  type IconStyleOption,
  type VariantChoice,
} from './iconCatalog';
import { PANEL_DEMO_GROUPS } from './PanelDemos';

const STORAGE_KEY = 'xisura.designStudio.choices.v1';

interface SavedChoices {
  panels: Record<string, VariantChoice>;
  icons: Record<string, VariantChoice>;
}

const ACCENTS = [
  { id: 'office', label: '办公蓝', hex: '#38a8ff', rgb: '56, 168, 255' },
  { id: 'gaming', label: '游戏橙', hex: '#ff7a18', rgb: '255, 122, 24' },
  { id: 'turbo', label: '狂飙红', hex: '#ff2438', rgb: '255, 36, 56' },
  { id: 'custom2', label: '翡翠绿', hex: '#10b981', rgb: '16, 185, 129' },
  { id: 'custom3', label: '极光紫', hex: '#a855f7', rgb: '168, 85, 247' },
] as const;

function loadChoices(): SavedChoices {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) return { panels: {}, icons: {} };
    const parsed = JSON.parse(raw) as Partial<SavedChoices>;
    return {
      panels: parsed.panels && typeof parsed.panels === 'object' ? parsed.panels : {},
      icons: parsed.icons && typeof parsed.icons === 'object' ? parsed.icons : {},
    };
  } catch {
    return { panels: {}, icons: {} };
  }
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
          <>
            <circle cx="12" cy="12" r="9.5" strokeDasharray={checked ? '60 0' : '4 3.5'} style={{ transition: 'stroke-dasharray 280ms ease' }} />
          </>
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

export function DesignStudioApp() {
  const params = useMemo(() => new URLSearchParams(window.location.search), []);
  const [tab, setTab] = useState<'panels' | 'icons'>(() => (params.get('tab') === 'icons' ? 'icons' : 'panels'));
  const [activePanelId, setActivePanelId] = useState<string>(PANEL_DEMO_GROUPS[0].id);
  const [iconGroup, setIconGroup] = useState<'all' | IconGroupId>('all');
  const [search, setSearch] = useState('');
  const [globalOn, setGlobalOn] = useState(false);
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

  const panelCount = Object.keys(choices.panels).length;
  const iconCount = Object.keys(choices.icons).length;
  const activePanel = PANEL_DEMO_GROUPS.find((p) => p.id === activePanelId) ?? PANEL_DEMO_GROUPS[0];

  const filteredIcons = useMemo(() => {
    const q = search.trim().toLowerCase();
    return ICON_CATALOG.filter((item) => {
      if (iconGroup !== 'all' && item.group !== iconGroup) return false;
      if (!q) return true;
      return item.label.toLowerCase().includes(q) || item.id.toLowerCase().includes(q);
    });
  }, [iconGroup, search]);

  const pickPanel = (id: string, variant: VariantChoice) => {
    setChoices((prev) => ({ ...prev, panels: { ...prev.panels, [id]: variant } }));
  };

  const pickIcon = (id: string, variant: VariantChoice) => {
    setChoices((prev) => ({ ...prev, icons: { ...prev.icons, [id]: variant } }));
  };

  const resetAll = () => {
    setChoices({ panels: {}, icons: {} });
  };

  const exportMarkdown = useMemo(() => {
    const lines: string[] = [
      '# XISURA 设计选择清单',
      '',
      `> 导出时间：${new Date().toLocaleString('zh-CN')}`,
      `> 进度：板块 ${panelCount}/${PANEL_DEMO_GROUPS.length} · 图标 ${iconCount}/${ICON_CATALOG.length}`,
      '',
      '## 一、板块排版方案',
    ];
    for (const p of PANEL_DEMO_GROUPS) {
      const pick = choices.panels[p.id];
      const info = p.variants.find((v) => v.id === pick);
      lines.push(`- **${p.page} · ${p.title}** (\`${p.id}\`)：${pick ? `方案 ${pick} · ${info?.name}` : '未选择'}`);
    }
    lines.push('', '## 二、图标样式选择');
    for (const ic of ICON_CATALOG) {
      const pick = choices.icons[ic.id];
      const info = ic.options.find((o) => o.id === pick);
      lines.push(`- **${ic.label}** (\`${ic.id}\`)：${pick ? `样式 ${pick} · ${info?.name} (${info?.pairLabel})` : '未选择'}`);
    }
    lines.push('', '## 三、JSON 数据', '```json', JSON.stringify(choices, null, 2), '```');
    return lines.join('\n');
  }, [choices, panelCount, iconCount]);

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
    a.download = 'xisura-design-choices.json';
    a.click();
    URL.revokeObjectURL(url);
  };

  return (
    <div className={`studio-shell ${lightTheme ? 'studio-light' : ''}`}>
      {/* Top Bar */}
      <header className="studio-topbar">
        <div className="studio-brand">
          <img src="./Brand/JiaolongWaveApp.svg" width={28} height={28} alt="XISURA" />
          <div style={{ display: 'flex', flexDirection: 'column', lineHeight: 1.15 }}>
            <strong style={{ fontSize: 14.5, letterSpacing: '0.02em' }}>XISURA 设计选择工坊</strong>
            <span style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>交互原型与全量图标对比</span>
          </div>
        </div>

        <nav className="studio-tabs" aria-label="工坊模式切换">
          <button type="button" className={`studio-tab ${tab === 'panels' ? 'is-active' : ''}`} onClick={() => setTab('panels')}>
            <span>板块排版方案</span>
            <span className="tabular" style={{ fontSize: 11, opacity: 0.8 }}>{panelCount}/{PANEL_DEMO_GROUPS.length}</span>
          </button>
          <button type="button" className={`studio-tab ${tab === 'icons' ? 'is-active' : ''}`} onClick={() => setTab('icons')}>
            <span>全量图标工坊</span>
            <span className="tabular" style={{ fontSize: 11, opacity: 0.8 }}>{iconCount}/{ICON_CATALOG.length}</span>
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
        {tab === 'panels' ? (
          <>
            <aside className="studio-nav">
              <div style={{ padding: '4px 10px 8px', fontSize: 11, fontWeight: 600, color: 'var(--studio-muted)' }}>
                待选板块（{PANEL_DEMO_GROUPS.length} 组）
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
                    {picked ? <span className="studio-badge-ok" title={`已选方案 ${picked}`}>{picked}</span> : null}
                  </button>
                );
              })}
            </aside>

            <main className="studio-main">
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-end', marginBottom: 18, gap: 16 }}>
                <div>
                  <div style={{ fontSize: 11.5, color: 'var(--studio-accent)', fontWeight: 620, marginBottom: 2 }}>
                    {activePanel.page}页面 · 交互对比
                  </div>
                  <h1 style={{ margin: 0, fontSize: 24, fontWeight: 700 }}>{activePanel.title}</h1>
                  <p style={{ margin: '4px 0 0', fontSize: 13, color: 'var(--studio-muted)' }}>{activePanel.summary}</p>
                </div>
                <span className="studio-badge-tag">
                  {choices.panels[activePanel.id] ? `当前已选：方案 ${choices.panels[activePanel.id]}` : '尚未选定方案'}
                </span>
              </div>

              <div className={activePanel.layout === 'stack' ? 'panel-grid-stack' : 'panel-grid-3'}>
                {activePanel.variants.map((v) => {
                  const picked = choices.panels[activePanel.id] === v.id;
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
        ) : (
          <main className="studio-main" style={{ width: '100%' }}>
            {/* Icon Toolbar */}
            <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 12, marginBottom: 16 }}>
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
                <button
                  type="button"
                  className={`pick-btn ${iconGroup === 'all' ? 'is-picked' : ''}`}
                  style={{ height: 30, padding: '0 12px' }}
                  onClick={() => setIconGroup('all')}
                >
                  全部 {ICON_CATALOG.length}
                </button>
                {ICON_GROUPS.map((g) => (
                  <button
                    key={g.id}
                    type="button"
                    className={`pick-btn ${iconGroup === g.id ? 'is-picked' : ''}`}
                    style={{ height: 30, padding: '0 12px' }}
                    onClick={() => setIconGroup(g.id)}
                  >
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

            <div style={{ fontSize: 11.5, color: 'var(--studio-muted)', marginBottom: 12 }}>
              点击每个样式的图标方框可单独切换 <strong style={{ color: 'var(--studio-fg)' }}>未勾选 ↔ 已勾选</strong> 实时观察 `morphicons` 弹簧变形动画，点击 <strong style={{ color: 'var(--studio-fg)' }}>选定</strong> 记录结果。
            </div>

            {/* Icon Rows */}
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              {filteredIcons.map((item) => {
                const picked = choices.icons[item.id];
                return (
                  <div key={item.id} className="icon-row">
                    <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 3 }}>
                      <div style={{ display: 'flex', alignItems: 'center', gap: 7 }}>
                        <strong style={{ fontSize: 13.5 }}>{item.label}</strong>
                        {picked && <span className="studio-badge-ok">{picked}</span>}
                      </div>
                      <span style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>{item.id}</span>
                      <span style={{ fontSize: 10, color: 'var(--studio-muted)', opacity: 0.8 }}>{item.currentNote}</span>
                    </div>

                    {item.options.map((opt) => {
                      const tKey = `${item.id}-${opt.id}`;
                      const isOn = localToggle[tKey] ?? globalOn;
                      const isPicked = picked === opt.id;
                      const glyphColor = lightTheme ? (isOn ? '#ffffff' : '#334155') : isOn ? '#ffffff' : 'rgba(241,245,249,0.8)';
                      const staticOffColor = lightTheme ? '#64748b' : 'rgba(226,232,240,0.58)';
                      return (
                        <div key={opt.id} className={`icon-option-card ${isPicked ? 'is-picked' : ''}`}>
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
                                className={`pick-btn ${isPicked ? 'is-picked' : ''}`}
                                style={{ height: 22, padding: '0 9px', fontSize: 10.5 }}
                                onClick={() => pickIcon(item.id, opt.id)}
                              >
                                {isPicked ? '已选' : '选定'}
                              </button>
                            </div>
                            <span style={{ fontSize: 10.5, color: 'var(--studio-muted)', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                              {opt.note}
                            </span>
                            <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
                              <span className="icon-pair-chip">
                                <StudioIconGlyph opt={opt} checked={false} size={12} color={staticOffColor} />
                                <span>→</span>
                                <StudioIconGlyph opt={opt} checked={true} size={12} color={accent.hex} />
                              </span>
                              <span style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>
                                {isOn ? '当前：已勾选' : '当前：未勾选'}
                              </span>
                            </div>
                          </div>
                        </div>
                      );
                    })}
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
                  板块 {panelCount}/{PANEL_DEMO_GROUPS.length} · 图标 {iconCount}/{ICON_CATALOG.length}（自动本地保存）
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
                <span>清空重选</span>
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
