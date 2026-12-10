import { useEffect, useMemo, useState } from 'react';
import {
  ArrowLeftRight,
  Compass,
  Download,
  FileCode2,
  FileText,
  FolderArchive,
  GitMerge,
  Layers,
} from 'lucide-react';
import mappingDataRaw from '../bone_mapping.json';
import specMarkdownRaw from '../bone_mapping_spec.md?raw';
import { MergeRulesTable, PrimaryMappingTable } from './components/MappingTables';
import { ProjectFilesPanel } from './components/ProjectFilesPanel';
import { SkeletonVisualizer } from './components/SkeletonVisualizer';
import { SpecViewer } from './components/SpecViewer';
import type { BoneMappingData, PrimaryPair, RawSkeletonSpec } from './types/mapping';
import { downloadGitHubRepoZip, getProjectFiles } from './utils/projectFiles';

type ActiveTab =
  | 'overview'
  | 'primary'
  | 'toModKit'
  | 'toDaz'
  | 'spec'
  | 'json'
  | 'files';

const mappingData = mappingDataRaw as BoneMappingData;

export default function App() {
  const [activeTab, setActiveTab] = useState<ActiveTab>('overview');
  const [dazSpec, setDazSpec] = useState<RawSkeletonSpec | null>(null);
  const [inzoiSpec, setInzoiSpec] = useState<RawSkeletonSpec | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [selectedPair, setSelectedPair] = useState<PrimaryPair | null>(
    mappingData.primaryPairs[11] ?? mappingData.primaryPairs[0] ?? null
  );
  const [zipLoading, setZipLoading] = useState(false);

  const projectFiles = useMemo(() => getProjectFiles(), []);

  useEffect(() => {
    let cancelled = false;
    async function loadSpecs() {
      try {
        const [dazRes, inzRes] = await Promise.all([
          fetch('/assets/aistudio/daz_g8_spec_45a899cf.json'),
          fetch('/assets/aistudio/inzoi_skeleton_spec_b9439821.json'),
        ]);
        if (!dazRes.ok || !inzRes.ok) {
          throw new Error('Не удалось загрузить эталонные спецификации скелетов.');
        }
        const [dazJson, inzJson] = (await Promise.all([
          dazRes.json(),
          inzRes.json(),
        ])) as [RawSkeletonSpec, RawSkeletonSpec];
        if (!cancelled) {
          setDazSpec(dazJson);
          setInzoiSpec(inzJson);
        }
      } catch (err) {
        if (!cancelled) {
          setLoadError(
            err instanceof Error ? err.message : 'Ошибка загрузки файлов скелетов.'
          );
        }
      }
    }
    loadSpecs();
    return () => {
      cancelled = true;
    };
  }, []);

  const formattedJson = useMemo(
    () => JSON.stringify(mappingData, null, 2),
    []
  );

  const navItems: {
    id: ActiveTab;
    label: string;
    count?: string;
    icon: typeof Compass;
  }[] = [
    { id: 'overview', label: 'Обзор и оси', icon: Compass },
    {
      id: 'primary',
      label: 'Прямые пары 1:1',
      count: String(mappingData.primaryPairs.length),
      icon: ArrowLeftRight,
    },
    {
      id: 'toModKit',
      label: 'Слияние ToModKit',
      count: String(Object.keys(mappingData.toModKit.weightMergeRules).length),
      icon: GitMerge,
    },
    {
      id: 'toDaz',
      label: 'Слияние ToDaz',
      count: String(
        Object.keys(mappingData.toDaz.weightMergeRules).length +
          mappingData.toDaz.nonDeformingUtilityBones.length
      ),
      icon: Layers,
    },
    { id: 'spec', label: 'Спецификация (MD)', icon: FileText },
    { id: 'json', label: 'Файл bone_mapping.json', icon: FileCode2 },
    {
      id: 'files',
      label: 'Файлы проекта',
      count: String(projectFiles.length),
      icon: FolderArchive,
    },
  ];

  const handleDownloadFullZip = async () => {
    setZipLoading(true);
    try {
      await downloadGitHubRepoZip(projectFiles, 'Universal3DHub-GitHub.zip');
    } finally {
      setZipLoading(false);
    }
  };

  return (
    <div className="min-h-screen bg-slate-50 text-slate-900 flex flex-col lg:flex-row">
      {/* Sidebar */}
      <aside className="w-full lg:w-64 shrink-0 bg-white border-b lg:border-b-0 lg:border-r border-slate-200 flex flex-col">
        <div className="px-5 py-4 border-b border-slate-200">
          <div className="text-sm font-bold tracking-tight text-slate-900">
            Universal 3D Hub
          </div>
          <div className="text-xs text-slate-500 mt-0.5">
            Этапы 1–4 · Контракт + WPF + Бриджи + 3D-Копилот
          </div>
        </div>

        <nav className="p-3 flex lg:flex-col gap-1 overflow-x-auto">
          {navItems.map((item) => {
            const Icon = item.icon;
            const active = activeTab === item.id;
            return (
              <button
                key={item.id}
                type="button"
                onClick={() => setActiveTab(item.id)}
                className={`flex items-center justify-between gap-2.5 px-3 py-2 rounded-md text-xs font-medium transition-colors whitespace-nowrap shrink-0 ${
                  active
                    ? 'bg-slate-900 text-white'
                    : 'text-slate-600 hover:bg-slate-100 hover:text-slate-900'
                }`}
              >
                <span className="flex items-center gap-2.5">
                  <Icon className="w-4 h-4 shrink-0" />
                  <span>{item.label}</span>
                </span>
                {item.count && (
                  <span
                    className={`font-mono tabular-nums text-[11px] ${
                      active ? 'text-slate-300' : 'text-slate-400'
                    }`}
                  >
                    {item.count}
                  </span>
                )}
              </button>
            );
          })}
        </nav>

        <div className="hidden lg:block mt-auto p-4 border-t border-slate-200 text-xs text-slate-500 space-y-2">
          <div className="flex items-center justify-between">
            <span>Genesis8Female</span>
            <span className="font-mono tabular-nums text-slate-900">
              {mappingData.sourceBoneCount} костей
            </span>
          </div>
          <div className="flex items-center justify-between">
            <span>InzoiBase</span>
            <span className="font-mono tabular-nums text-slate-900">
              {mappingData.targetBoneCount} костей
            </span>
          </div>
          <div className="flex items-center justify-between">
            <span>Покрытие валидации</span>
            <span className="font-mono tabular-nums text-emerald-700 font-medium">
              100%
            </span>
          </div>
        </div>
      </aside>

      {/* Main Content */}
      <div className="flex-1 min-w-0 flex flex-col">
        <header className="bg-white border-b border-slate-200 px-6 py-3.5 flex flex-wrap items-center justify-between gap-4">
          <div className="text-xs text-slate-500 flex items-center gap-2 min-w-0">
            <span className="whitespace-nowrap">Этапы 1–4</span>
            <span aria-hidden="true">/</span>
            <span className="font-semibold text-slate-900 truncate">
              Genesis8Female ↔ InzoiBase · Universal3DHub + Live Bridges + AI Copilot
            </span>
          </div>

          <div className="flex items-center gap-2.5 shrink-0">
            <button
              type="button"
              onClick={() => setActiveTab('files')}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium text-slate-700 bg-white border border-slate-200 rounded-md hover:bg-slate-50 transition-colors whitespace-nowrap shrink-0"
            >
              <FolderArchive className="w-3.5 h-3.5" />
              Отдельные файлы
            </button>
            <button
              type="button"
              disabled={zipLoading}
              onClick={handleDownloadFullZip}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium text-white bg-blue-600 rounded-md hover:bg-blue-700 disabled:opacity-50 transition-colors whitespace-nowrap shrink-0"
            >
              <Download className="w-3.5 h-3.5" />
              {zipLoading ? 'Сборка .zip…' : 'Скачать для GitHub (.zip)'}
            </button>
          </div>
        </header>

        <main className="p-6 space-y-6 max-w-[1280px] w-full">
          {/* Summary metrics strip */}
          <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
            <div className="bg-white border border-slate-200 rounded-lg p-4">
              <div className="text-xs text-slate-500">Прямые пары 1:1</div>
              <div className="text-2xl font-semibold font-mono tabular-nums text-slate-900 mt-1">
                {mappingData.primaryPairs.length}
              </div>
              <div className="text-xs text-slate-500 mt-1">
                Двусторонний маппинг
              </div>
            </div>
            <div className="bg-white border border-slate-200 rounded-lg p-4">
              <div className="text-xs text-slate-500">ToModKit слияние</div>
              <div className="text-2xl font-semibold font-mono tabular-nums text-slate-900 mt-1">
                {Object.keys(mappingData.toModKit.weightMergeRules).length}
              </div>
              <div className="text-xs text-slate-500 mt-1">
                hip, грудь (spine_05), плюсна, 77 лицевых
              </div>
            </div>
            <div className="bg-white border border-slate-200 rounded-lg p-4">
              <div className="text-xs text-slate-500">ToDaz свертка</div>
              <div className="text-2xl font-semibold font-mono tabular-nums text-slate-900 mt-1">
                {Object.keys(mappingData.toDaz.weightMergeRules).length}
              </div>
              <div className="text-xs text-slate-500 mt-1">
                + {mappingData.toDaz.nonDeformingUtilityBones.length} IK/Interaction костей
              </div>
            </div>
            <div className="bg-white border border-slate-200 rounded-lg p-4">
              <div className="text-xs text-slate-500">Лимит влияний UE5</div>
              <div className="text-2xl font-semibold font-mono tabular-nums text-slate-900 mt-1">
                {mappingData.toModKit.maxBoneInfluencesPerVertex}
              </div>
              <div className="text-xs text-slate-500 mt-1">
                кости / вершину (Normalize All)
              </div>
            </div>
          </div>

          {activeTab === 'overview' && (
            <div className="space-y-6">
              {loadError ? (
                <div className="bg-white border border-red-200 rounded-lg p-5 text-xs text-red-700">
                  {loadError}
                </div>
              ) : !dazSpec || !inzoiSpec ? (
                <div className="bg-white border border-slate-200 rounded-lg p-8 text-xs text-slate-500">
                  Загрузка эталонных координат костей (170 + 363)…
                </div>
              ) : (
                <SkeletonVisualizer
                  dazSpec={dazSpec}
                  inzoiSpec={inzoiSpec}
                  mapping={mappingData}
                  selectedPair={selectedPair}
                  onSelectPair={setSelectedPair}
                />
              )}

              <PrimaryMappingTable
                pairs={mappingData.primaryPairs}
                selectedPair={selectedPair}
                onSelectPair={setSelectedPair}
              />
            </div>
          )}

          {activeTab === 'primary' && (
            <PrimaryMappingTable
              pairs={mappingData.primaryPairs}
              selectedPair={selectedPair}
              onSelectPair={setSelectedPair}
            />
          )}

          {activeTab === 'toModKit' && (
            <MergeRulesTable
              direction="ToModKit"
              rules={mappingData.toModKit.weightMergeRules}
            />
          )}

          {activeTab === 'toDaz' && (
            <MergeRulesTable
              direction="ToDaz"
              rules={mappingData.toDaz.weightMergeRules}
              utilityBones={mappingData.toDaz.nonDeformingUtilityBones}
              utilityFallback={mappingData.toDaz.utilityBoneFallback}
            />
          )}

          {activeTab === 'spec' && (
            <SpecViewer
              title="Спецификация пересчета осей и A-позы (bone_mapping_spec.md)"
              subtitle="Документация по преобразованию Y-Up ↔ Z-Up, корневой кости root и выравниванию весов"
              filename="bone_mapping_spec.md"
              mimeType="text/markdown;charset=utf-8"
              content={specMarkdownRaw}
            />
          )}

          {activeTab === 'json' && (
            <SpecViewer
              title="Двусторонний маппинг костей (bone_mapping.json)"
              subtitle="170 костей Genesis8Female ↔ 363 кости InzoiBase · 100% покрытие"
              filename="bone_mapping.json"
              mimeType="application/json;charset=utf-8"
              content={formattedJson}
            />
          )}

          {activeTab === 'files' && <ProjectFilesPanel files={projectFiles} />}
        </main>
      </div>
    </div>
  );
}
