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
import type { BoneMappingData, PrimaryPair, RawSkeletonSpec, TargetSkeletonProfile } from './types/mapping';
import {
  CURRENT_PROJECT_TASK,
  DEFAULT_GITHUB_ARCHIVE_NAME,
  downloadGitHubRepoZip,
  getProjectFiles,
} from './utils/projectFiles';

type ActiveTab =
  | 'overview'
  | 'primary'
  | 'toModKit'
  | 'toDaz'
  | 'spec'
  | 'json'
  | 'files';

const mappingData = mappingDataRaw as unknown as BoneMappingData;

const PROFILE_SPEC_URLS: Record<string, string> = {
  Genesis1Female: '/assets/aistudio/daz_Female_spec_f37ec455.json',
  Genesis1Male: '/assets/aistudio/daz_Male_spec_c63005de.json',
  Genesis2Female: '/assets/aistudio/daz_g2_Female_spec_1d232222.json',
  Genesis2Male: '/assets/aistudio/daz_g2_Male_spec_6682af0a.json',
  Genesis3Female: '/assets/aistudio/daz_g3_Female_spec_c40da837.json',
  Genesis3Male: '/assets/aistudio/daz_g3_Male_spec_5248f06e.json',
  Genesis8Female: '/assets/aistudio/daz_g8_Female_spec_e527de57.json',
  Genesis8Male: '/assets/aistudio/daz_g8_Male_spec_54330296.json',
  Genesis9: '/assets/aistudio/daz_g9_spec_7a56a778.json',
};

export default function App() {
  const profileKeys = useMemo(
    () => Object.keys(mappingData.profiles ?? { Genesis8Female: mappingData }),
    []
  );
  const targetKeys = useMemo(
    () => Object.keys(mappingData.targetProfiles ?? {}),
    []
  );
  const [selectedProfileKey, setSelectedProfileKey] = useState<string>('Genesis8Female');
  const [selectedTargetKey, setSelectedTargetKey] = useState<string>('InzoiBase');

  const activeProfile: BoneMappingData = useMemo(() => {
    const prof = mappingData.profiles?.[selectedProfileKey];
    return prof ? { ...mappingData, ...prof } : mappingData;
  }, [selectedProfileKey]);

  const activeTargetProfile: TargetSkeletonProfile | null = useMemo(() => {
    return mappingData.targetProfiles?.[selectedTargetKey] ?? null;
  }, [selectedTargetKey]);

  const [activeTab, setActiveTab] = useState<ActiveTab>('overview');
  const [dazSpec, setDazSpec] = useState<RawSkeletonSpec | null>(null);
  const [inzoiSpec, setInzoiSpec] = useState<RawSkeletonSpec | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [selectedPair, setSelectedPair] = useState<PrimaryPair | null>(
    activeProfile.primaryPairs[11] ?? activeProfile.primaryPairs[0] ?? null
  );
  const [zipLoading, setZipLoading] = useState(false);
  const [zipError, setZipError] = useState<string | null>(null);

  const projectFiles = useMemo(() => getProjectFiles(), []);

  useEffect(() => {
    setSelectedPair(activeProfile.primaryPairs[0] ?? null);
  }, [activeProfile]);

  useEffect(() => {
    let cancelled = false;
    async function loadSpecs() {
      try {
        const dazUrl =
          PROFILE_SPEC_URLS[selectedProfileKey] ??
          '/assets/aistudio/daz_g8_spec_45a899cf.json';
        const [dazRes, inzRes] = await Promise.all([
          fetch(dazUrl),
          inzoiSpec ? Promise.resolve(null) : fetch('/assets/aistudio/inzoi_skeleton_spec_b9439821.json'),
        ]);
        if (!dazRes.ok || (inzRes && !inzRes.ok)) {
          throw new Error('Не удалось загрузить эталонные спецификации скелетов.');
        }
        const dazJson = (await dazRes.json()) as RawSkeletonSpec;
        const inzJson = inzRes
          ? ((await inzRes.json()) as RawSkeletonSpec)
          : inzoiSpec;
        if (!cancelled) {
          // Убираем дубликаты под-фигур (.001+) для чистой проекции базового скелета
          setDazSpec({
            ...dazJson,
            bones: dazJson.bones.filter((b) => !/\.\d{3}$/.test(b.name)),
          });
          if (inzJson) setInzoiSpec(inzJson);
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
  }, [selectedProfileKey]);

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
      count: String(activeProfile.primaryPairs.length),
      icon: ArrowLeftRight,
    },
    {
      id: 'toModKit',
      label: 'Слияние ToModKit',
      count: String(Object.keys(activeProfile.toModKit.weightMergeRules).length),
      icon: GitMerge,
    },
    {
      id: 'toDaz',
      label: 'Слияние ToDaz',
      count: String(
        Object.keys(activeProfile.toDaz.weightMergeRules).length +
          activeProfile.toDaz.nonDeformingUtilityBones.length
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
    setZipError(null);
    try {
      await downloadGitHubRepoZip(projectFiles, DEFAULT_GITHUB_ARCHIVE_NAME);
    } catch (err) {
      setZipError(
        err instanceof Error ? err.message : 'Не удалось собрать ZIP-архив.'
      );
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
            Контракт v{mappingData.schemaVersion} · G1–G9 + UE5 + Unity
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
            <span>{activeProfile.sourceSkeleton}</span>
            <span className="font-mono tabular-nums text-slate-900">
              {activeProfile.sourceBoneCount} костей
            </span>
          </div>
          <div className="flex items-center justify-between">
            <span>{activeTargetProfile?.targetKey ?? 'InzoiBase'}</span>
            <span className="font-mono tabular-nums text-slate-900">
              {activeTargetProfile ? `${activeTargetProfile.upAxis}-Up · ${activeTargetProfile.rootBone}` : `${activeProfile.targetBoneCount} костей`}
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
          <div className="text-xs text-slate-500 flex flex-wrap items-center gap-2 min-w-0">
            <span className="whitespace-nowrap">Профиль:</span>
            <select
              value={selectedProfileKey}
              onChange={(e) => setSelectedProfileKey(e.target.value)}
              aria-label="Выбор поколения скелета DAZ"
              className="px-2.5 py-1 text-xs font-semibold text-slate-900 bg-white border border-slate-200 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500/20 focus:border-blue-500"
            >
              {profileKeys.map((k) => (
                <option key={k} value={k}>
                  {mappingData.profiles?.[k]?.displayName ?? k}
                </option>
              ))}
            </select>
            <span aria-hidden="true">→</span>
            {targetKeys.length > 0 ? (
              <select
                value={selectedTargetKey}
                onChange={(e) => setSelectedTargetKey(e.target.value)}
                aria-label="Выбор целевого движка"
                className="px-2.5 py-1 text-xs font-semibold text-slate-900 bg-white border border-slate-200 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500/20 focus:border-blue-500"
              >
                {targetKeys.map((tk) => (
                  <option key={tk} value={tk}>
                    {mappingData.targetProfiles?.[tk]?.displayName ?? tk}
                  </option>
                ))}
              </select>
            ) : (
              <span className="font-semibold text-slate-900 truncate">InzoiBase</span>
            )}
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
              {zipLoading ? 'Сборка .zip…' : `Скачать ${CURRENT_PROJECT_TASK} (.zip)`}
            </button>
          </div>
        </header>

        <main className="p-6 space-y-6 max-w-[1280px] w-full">
          {zipError && (
            <div className="bg-red-50 border border-red-200 rounded-lg px-4 py-3 text-xs text-red-700">
              Ошибка сборки архива: {zipError}
            </div>
          )}
          {/* Summary metrics strip */}
          <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
            <div className="bg-white border border-slate-200 rounded-lg p-4">
              <div className="text-xs text-slate-500">Прямые пары 1:1</div>
              <div className="text-2xl font-semibold font-mono tabular-nums text-slate-900 mt-1">
                {activeProfile.primaryPairs.length}
              </div>
              <div className="text-xs text-slate-500 mt-1">
                {activeProfile.referencePoseDelta.dazPose} → {activeProfile.referencePoseDelta.inzoiPose}
              </div>
            </div>
            <div className="bg-white border border-slate-200 rounded-lg p-4">
              <div className="text-xs text-slate-500">ToModKit слияние</div>
              <div className="text-2xl font-semibold font-mono tabular-nums text-slate-900 mt-1">
                {Object.keys(activeProfile.toModKit.weightMergeRules).length}
              </div>
              <div className="text-xs text-slate-500 mt-1">
                hip, грудь, стопа, лицо → head/pelvis
              </div>
            </div>
            <div className="bg-white border border-slate-200 rounded-lg p-4">
              <div className="text-xs text-slate-500">ToDaz свертка</div>
              <div className="text-2xl font-semibold font-mono tabular-nums text-slate-900 mt-1">
                {Object.keys(activeProfile.toDaz.weightMergeRules).length}
              </div>
              <div className="text-xs text-slate-500 mt-1">
                + {activeProfile.toDaz.nonDeformingUtilityBones.length} IK/Interaction костей
              </div>
            </div>
            <div className="bg-white border border-slate-200 rounded-lg p-4">
              <div className="text-xs text-slate-500">Лимит влияний ({activeTargetProfile?.targetKey ?? 'UE5'})</div>
              <div className="text-2xl font-semibold font-mono tabular-nums text-slate-900 mt-1">
                {activeTargetProfile?.maxBoneInfluencesPerVertex ?? activeProfile.toModKit.maxBoneInfluencesPerVertex}
              </div>
              <div className="text-xs text-slate-500 mt-1">
                {activeTargetProfile?.fbxGlobalScaleFromCm
                  ? `масштаб FBX ×${activeTargetProfile.fbxGlobalScaleFromCm} (м)`
                  : `масштаб ×${activeProfile.coordinateSystem.uniformHeightScaleToModKit}`}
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
                  Загрузка эталонных координат костей…
                </div>
              ) : (
                <SkeletonVisualizer
                  dazSpec={dazSpec}
                  inzoiSpec={inzoiSpec}
                  mapping={activeProfile}
                  selectedPair={selectedPair}
                  onSelectPair={setSelectedPair}
                  targetProfile={activeTargetProfile}
                />
              )}

              <PrimaryMappingTable
                pairs={activeProfile.primaryPairs}
                selectedPair={selectedPair}
                onSelectPair={setSelectedPair}
                sourceLabel={activeProfile.sourceSkeleton}
                targetProfile={activeTargetProfile}
              />
            </div>
          )}

          {activeTab === 'primary' && (
            <PrimaryMappingTable
              pairs={activeProfile.primaryPairs}
              selectedPair={selectedPair}
              onSelectPair={setSelectedPair}
              sourceLabel={activeProfile.sourceSkeleton}
              targetProfile={activeTargetProfile}
            />
          )}

          {activeTab === 'toModKit' && (
            <MergeRulesTable
              direction="ToModKit"
              rules={activeProfile.toModKit.weightMergeRules}
              sourceLabel={activeProfile.sourceSkeleton}
              targetProfile={activeTargetProfile}
            />
          )}

          {activeTab === 'toDaz' && (
            <MergeRulesTable
              direction="ToDaz"
              rules={activeProfile.toDaz.weightMergeRules}
              utilityBones={activeProfile.toDaz.nonDeformingUtilityBones}
              utilityFallback={activeProfile.toDaz.utilityBoneFallback}
              sourceLabel={activeProfile.sourceSkeleton}
              targetProfile={activeTargetProfile}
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
              title="Мульти-движковый маппинг костей (bone_mapping.json)"
              subtitle={`v${mappingData.schemaVersion} · ${profileKeys.length} профилей G1–G9 ↔ InzoiBase / Ue5Mannequin / UnityHumanoid`}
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
