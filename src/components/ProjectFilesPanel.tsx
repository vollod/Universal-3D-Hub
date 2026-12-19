import { useEffect, useMemo, useState } from 'react';
import { Check, Copy, Download, FileArchive, FileCode2, Search } from 'lucide-react';
import {
  CURRENT_PROJECT_TASK,
  DEFAULT_GITHUB_ARCHIVE_NAME,
  downloadGitHubRepoZip,
  downloadProjectZip,
  downloadSingleProjectFile,
  resolveFileContent,
  type ProjectFileEntry,
} from '../utils/projectFiles';

interface ProjectFilesPanelProps {
  files: ProjectFileEntry[];
}

const GROUP_LABELS: Record<ProjectFileEntry['group'] | 'all', string> = {
  all: 'Все файлы',
  stage1: 'Этап 1 (Маппинг)',
  wpf: 'C# WPF (.NET 9)',
  scripts: 'Скрипты и Live-мосты',
  docs: 'База знаний (Docs)',
  handoff: 'Передача и тесты (handoff/tools)',
  config: 'Конфигурация',
  src: 'Код веб-приложения',
  assets: 'Исходные спеки (assets)',
};

export function ProjectFilesPanel({ files }: ProjectFilesPanelProps) {
  const [query, setQuery] = useState('');
  const [group, setGroup] = useState<ProjectFileEntry['group'] | 'all'>('all');
  const [selectedPath, setSelectedPath] = useState<string>(
    files[0]?.path ?? ''
  );
  const [previewText, setPreviewText] = useState<string>('');
  const [loadingPreview, setLoadingPreview] = useState(false);
  const [previewError, setPreviewError] = useState<string | null>(null);
  const [copied, setCopied] = useState(false);
  const [zipLoading, setZipLoading] = useState(false);
  const [zipError, setZipError] = useState<string | null>(null);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    return files.filter((f) => {
      if (group !== 'all' && f.group !== group) return false;
      if (!q) return true;
      return f.path.toLowerCase().includes(q);
    });
  }, [files, query, group]);

  const selectedFile = useMemo(
    () => files.find((f) => f.path === selectedPath) ?? filtered[0] ?? null,
    [files, filtered, selectedPath]
  );

  useEffect(() => {
    let cancelled = false;
    async function load() {
      if (!selectedFile) {
        setPreviewText('');
        return;
      }
      setLoadingPreview(true);
      setPreviewError(null);
      try {
        const txt = await resolveFileContent(selectedFile);
        if (!cancelled) {
          setPreviewText(txt);
        }
      } catch (err) {
        if (!cancelled) {
          setPreviewError(
            err instanceof Error ? err.message : 'Ошибка чтения файла'
          );
        }
      } finally {
        if (!cancelled) {
          setLoadingPreview(false);
        }
      }
    }
    load();
    return () => {
      cancelled = true;
    };
  }, [selectedFile]);

  const handleDownloadZip = async (subset: ProjectFileEntry[], archiveName: string) => {
    setZipLoading(true);
    setZipError(null);
    try {
      await downloadProjectZip(subset, archiveName);
    } catch (err) {
      setZipError(err instanceof Error ? err.message : 'Ошибка сборки ZIP-архива');
    } finally {
      setZipLoading(false);
    }
  };

  const handleDownloadGitHubZip = async () => {
    setZipLoading(true);
    setZipError(null);
    try {
      await downloadGitHubRepoZip(files, DEFAULT_GITHUB_ARCHIVE_NAME);
    } catch (err) {
      setZipError(err instanceof Error ? err.message : 'Ошибка сборки ZIP-архива');
    } finally {
      setZipLoading(false);
    }
  };

  const handleCopy = async () => {
    if (!previewText) return;
    try {
      await navigator.clipboard.writeText(previewText);
      setCopied(true);
      window.setTimeout(() => setCopied(false), 1800);
    } catch {
      // Clipboard blocked in restricted iframe
    }
  };

  const stage1Files = useMemo(
    () => files.filter((f) => f.group === 'stage1'),
    [files]
  );

  const stage2BundleFiles = useMemo(
    () =>
      files.filter(
        (f) =>
          f.group === 'wpf' ||
          f.group === 'scripts' ||
          f.group === 'docs' ||
          f.group === 'stage1' ||
          f.path === 'README.md' ||
          f.path === 'USER_GUIDE.md'
      ),
    [files]
  );

  return (
    <div className="bg-white border border-slate-200 rounded-lg overflow-hidden">
      <div className="flex flex-wrap items-center justify-between gap-4 px-5 py-3.5 border-b border-slate-200">
        <div>
          <h2 className="text-sm font-semibold text-slate-900">
            Файлы проекта ({filtered.length} из {files.length})
          </h2>
          <p className="text-xs text-slate-500 mt-0.5">
            Скачайте полное решение VS 2026 (C# WPF + Скрипты + Docs + Маппинг) в .zip или любой отдельный файл
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          <button
            type="button"
            disabled={zipLoading || stage1Files.length === 0}
            onClick={() =>
              handleDownloadZip(stage1Files, 'stage1-bone-mapping.zip')
            }
            className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium text-slate-700 bg-white border border-slate-200 rounded-md hover:bg-slate-50 disabled:opacity-50 transition-colors whitespace-nowrap shrink-0"
          >
            <FileArchive className="w-3.5 h-3.5" />
            Этап 1 (.zip)
          </button>
          <button
            type="button"
            disabled={zipLoading || stage2BundleFiles.length === 0}
            onClick={() =>
              handleDownloadZip(stage2BundleFiles, 'Universal3DHub-Windows.zip')
            }
            className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium text-slate-700 bg-white border border-slate-200 rounded-md hover:bg-slate-50 disabled:opacity-50 transition-colors whitespace-nowrap shrink-0"
          >
            <FileArchive className="w-3.5 h-3.5" />
            Сборка VS 2026 + Скрипты + Docs (.zip)
          </button>
          <button
            type="button"
            disabled={zipLoading || files.length === 0}
            onClick={handleDownloadGitHubZip}
            className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium text-white bg-blue-600 rounded-md hover:bg-blue-700 disabled:opacity-50 transition-colors whitespace-nowrap shrink-0"
          >
            <Download className="w-3.5 h-3.5" />
            {zipLoading ? 'Сборка архива…' : `Репозиторий ${CURRENT_PROJECT_TASK} (.zip)`}
          </button>
        </div>
      </div>

      {zipError && (
        <div className="px-5 py-2.5 bg-red-50 border-b border-red-200 text-xs text-red-700">
          Ошибка сборки архива: {zipError}
        </div>
      )}

      <div className="grid grid-cols-1 lg:grid-cols-12 divide-y lg:divide-y-0 lg:divide-x divide-slate-200">
        {/* Left file tree */}
        <div className="lg:col-span-5 flex flex-col">
          <div className="p-3 border-b border-slate-200 space-y-2.5 bg-slate-50/50">
            <div className="relative">
              <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={query}
                onChange={(e) => setQuery(e.target.value)}
                placeholder="Фильтр по пути файла..."
                className="w-full pl-8 pr-3 py-1.5 text-xs bg-white border border-slate-200 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500/20 focus:border-blue-500"
              />
            </div>

            <div className="flex flex-wrap gap-1">
              {(['all', 'wpf', 'scripts', 'docs', 'handoff', 'stage1', 'src', 'config', 'assets'] as const).map(
                (g) => (
                  <button
                    key={g}
                    type="button"
                    onClick={() => setGroup(g)}
                    className={`px-2 py-1 text-[11px] font-medium rounded transition-colors whitespace-nowrap shrink-0 ${
                      group === g
                        ? 'bg-slate-900 text-white'
                        : 'bg-white border border-slate-200 text-slate-600 hover:text-slate-900'
                    }`}
                  >
                    {GROUP_LABELS[g]}
                  </button>
                )
              )}
            </div>
          </div>

          <div className="overflow-y-auto max-h-[540px] divide-y divide-slate-100">
            {filtered.length === 0 ? (
              <div className="p-8 text-center text-xs text-slate-500">
                Файлы по заданному фильтру не найдены.
              </div>
            ) : (
              filtered.map((file) => {
                const isSelected = selectedFile?.path === file.path;
                const sizeKb =
                  typeof file.content === 'string'
                    ? `${(new Blob([file.content]).size / 1024).toFixed(1)} КБ`
                    : 'asset';
                return (
                  <div
                    key={file.path}
                    className={`flex items-center justify-between gap-2 px-4 py-2.5 text-xs transition-colors ${
                      isSelected ? 'bg-blue-50/70' : 'hover:bg-slate-50'
                    }`}
                  >
                    <button
                      type="button"
                      onClick={() => setSelectedPath(file.path)}
                      className="flex items-center gap-2 min-w-0 text-left flex-1"
                    >
                      <FileCode2 className="w-3.5 h-3.5 text-slate-400 shrink-0" />
                      <div className="min-w-0">
                        <div className="font-mono text-slate-900 truncate">
                          {file.path}
                        </div>
                        <div className="text-[11px] text-slate-500">
                          {GROUP_LABELS[file.group]} ·{' '}
                          <span className="font-mono tabular-nums">{sizeKb}</span>
                        </div>
                      </div>
                    </button>

                    <button
                      type="button"
                      onClick={() => {
                        void downloadSingleProjectFile(file).catch((err) => {
                          window.alert(`Не удалось скачать файл ${file.name}: ${err instanceof Error ? err.message : String(err)}`);
                        });
                      }}
                      title={`Скачать ${file.name}`}
                      className="inline-flex items-center gap-1 px-2.5 py-1 text-[11px] font-medium text-slate-700 bg-white border border-slate-200 rounded hover:bg-slate-100 transition-colors whitespace-nowrap shrink-0"
                    >
                      <Download className="w-3 h-3" />
                      Скачать
                    </button>
                  </div>
                );
              })
            )}
          </div>
        </div>

        {/* Right preview pane */}
        <div className="lg:col-span-7 flex flex-col min-w-0">
          {selectedFile ? (
            <>
              <div className="flex flex-wrap items-center justify-between gap-3 px-4 py-3 border-b border-slate-200 bg-slate-50/50">
                <div className="font-mono text-xs font-medium text-slate-900 truncate">
                  {selectedFile.path}
                </div>
                <div className="flex items-center gap-2 shrink-0">
                  <button
                    type="button"
                    onClick={handleCopy}
                    disabled={!previewText}
                    className="inline-flex items-center gap-1.5 px-2.5 py-1 text-xs font-medium text-slate-700 bg-white border border-slate-200 rounded hover:bg-slate-50 disabled:opacity-50 transition-colors whitespace-nowrap shrink-0"
                  >
                    {copied ? (
                      <Check className="w-3.5 h-3.5 text-emerald-600" />
                    ) : (
                      <Copy className="w-3.5 h-3.5" />
                    )}
                    {copied ? 'Скопировано' : 'Копировать'}
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      void downloadSingleProjectFile(selectedFile).catch((err) => {
                        window.alert(`Не удалось скачать файл ${selectedFile.name}: ${err instanceof Error ? err.message : String(err)}`);
                      });
                    }}
                    className="inline-flex items-center gap-1.5 px-2.5 py-1 text-xs font-medium text-white bg-slate-900 rounded hover:bg-slate-800 transition-colors whitespace-nowrap shrink-0"
                  >
                    <Download className="w-3.5 h-3.5" />
                    Скачать файл
                  </button>
                </div>
              </div>

              {loadingPreview ? (
                <div className="p-8 text-xs text-slate-500">Загрузка содержимого…</div>
              ) : previewError ? (
                <div className="p-8 text-xs text-red-700">{previewError}</div>
              ) : selectedFile.isBinary && selectedFile.fetchUrl ? (
                <div className="p-4 bg-slate-50/30 overflow-auto max-h-[540px]">
                  <img
                    src={selectedFile.fetchUrl}
                    alt={selectedFile.path}
                    className="max-w-full rounded border border-slate-200"
                  />
                </div>
              ) : (
                <pre className="p-4 text-xs font-mono text-slate-800 bg-slate-50/30 overflow-auto max-h-[540px] leading-relaxed whitespace-pre-wrap">
                  {previewText}
                </pre>
              )}
            </>
          ) : (
            <div className="p-8 text-xs text-slate-500">
              Выберите файл слева для просмотра или скачивания.
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
