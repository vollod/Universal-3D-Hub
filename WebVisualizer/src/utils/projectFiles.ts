import JSZip from 'jszip';
import stateJson from '../../handoff/STATE.json';

export type ProjectFileGroup =
  | 'stage1'
  | 'wpf'
  | 'scripts'
  | 'docs'
  | 'handoff'
  | 'config'
  | 'src'
  | 'assets';

export interface ProjectFileEntry {
  path: string;
  name: string;
  group: ProjectFileGroup;
  content?: string;
  fetchUrl?: string;
  isBinary?: boolean;
  loader?: () => Promise<string>;
}

const rawTextGlobs = import.meta.glob<string>(
  [
    '/AGENTS.md',
    '/LICENSE',
    '/PROMT.md',
    '/README.md',
    '/USER_GUIDE.md',
    '/bone_mapping.json',
    '/bone_mapping_spec.md',
    '/index.html',
    '/package.json',
    '/tsconfig.json',
    '/vite.config.ts',
    '/Docs/**/*.{md,txt,json}',
    '/Scripts/**/*.{py,dsa,cs}',
    '/Universal3DHub/**/*.{cs,xaml,csproj,sln,md}',
    '/handoff/**/*.{md,json,txt}',
    '/tools/**/*.{py,ps1}',
    '/logs/**/*.txt',
    '/src/**/*.{ts,tsx,css,d.ts}',
  ],
  {
    query: '?raw',
    import: 'default',
  }
);

const manualTextLoaders: Record<string, () => Promise<string>> = {
  '/.gitattributes': () => import('/.gitattributes?raw').then((m) => m.default),
  '/.gitignore': () => import('/.gitignore?raw').then((m) => m.default),
  '/.env.example': () => import('virtual:env-example').then((m) => m.default),
  '/.github/workflows/ci.yml': () => import('/.github/workflows/ci.yml?raw').then((m) => m.default),
  '/.github/workflows/verify.yml': () => import('/.github/workflows/verify.yml?raw').then((m) => m.default),
  '/src/utils/projectFiles.ts': () => import('/src/utils/projectFiles.ts?raw').then((m) => m.default),
};

const binaryAssetUrls = import.meta.glob<string>(
  ['/Docs/**/*.{jpg,jpeg,png,webp,gif}'],
  {
    query: '?url',
    import: 'default',
    eager: true,
  }
);

const PUBLIC_AISTUDIO_ASSETS: string[] = [
  'api_examples_ref_f455f258.txt',
  'daz_Female_spec_f37ec455.json',
  'daz_Male_spec_c63005de.json',
  'daz_g2_Female_spec_1d232222.json',
  'daz_g2_Male_spec_6682af0a.json',
  'daz_g3_Female_spec_c40da837.json',
  'daz_g3_Male_spec_5248f06e.json',
  'daz_g8_Female_spec_e527de57.json',
  'daz_g8_Male_spec_54330296.json',
  'daz_g8_spec_45a899cf.json',
  'daz_g9_spec_7a56a778.json',
  'env_and_contract_989df239.md',
  'inzoi_Female_spec_c0db6248.json',
  'inzoi_Male_spec_42897496.json',
  'inzoi_skeleton_spec_b9439821.json',
  'modkit_rules_21d5cccd.md',
];

const WEB_ROOT_FILES = new Set([
  'index.html',
  'package.json',
  'tsconfig.json',
  'vite.config.ts',
]);

function normalizeRepoPath(rawKey: string): string {
  const clean = rawKey.replace(/^\/+/, '');
  if (clean.startsWith('src/') || WEB_ROOT_FILES.has(clean)) {
    return `WebVisualizer/${clean}`;
  }
  return clean;
}

function classifyGroup(repoPath: string): ProjectFileGroup {
  if (repoPath === 'bone_mapping.json' || repoPath === 'bone_mapping_spec.md') {
    return 'stage1';
  }
  if (repoPath.startsWith('Universal3DHub/')) {
    return 'wpf';
  }
  if (repoPath.startsWith('Scripts/')) {
    return 'scripts';
  }
  if (repoPath.startsWith('Docs/')) {
    return 'docs';
  }
  if (
    repoPath.startsWith('handoff/') ||
    repoPath.startsWith('tools/') ||
    repoPath.startsWith('.github/') ||
    repoPath.startsWith('logs/') ||
    repoPath === 'AGENTS.md' ||
    repoPath === 'PROMT.md'
  ) {
    return 'handoff';
  }
  if (repoPath.startsWith('WebVisualizer/src/')) {
    return 'src';
  }
  if (repoPath.startsWith('WebVisualizer/public/')) {
    return 'assets';
  }
  return 'config';
}

function fileNameFromPath(path: string): string {
  const idx = path.lastIndexOf('/');
  return idx >= 0 ? path.slice(idx + 1) : path;
}

export const CURRENT_PROJECT_TASK: string =
  typeof (stateJson as { task?: unknown }).task === 'string'
    ? (stateJson as { task: string }).task
    : 'snapshot';

export const DEFAULT_GITHUB_ARCHIVE_NAME = `Universal3DHub-GitHub-${CURRENT_PROJECT_TASK}.zip`;

export function getProjectFiles(): ProjectFileEntry[] {
  const entries: ProjectFileEntry[] = [];

  for (const [rawKey, loader] of Object.entries({ ...rawTextGlobs, ...manualTextLoaders })) {
    const repoPath = normalizeRepoPath(rawKey);
    entries.push({
      path: repoPath,
      name: fileNameFromPath(repoPath),
      group: classifyGroup(repoPath),
      loader,
    });
  }

  for (const [rawKey, url] of Object.entries(binaryAssetUrls)) {
    const repoPath = normalizeRepoPath(rawKey);
    entries.push({
      path: repoPath,
      name: fileNameFromPath(repoPath),
      group: classifyGroup(repoPath),
      fetchUrl: url,
      isBinary: true,
    });
  }

  for (const filename of PUBLIC_AISTUDIO_ASSETS) {
    const repoPath = `WebVisualizer/public/assets/aistudio/${filename}`;
    entries.push({
      path: repoPath,
      name: filename,
      group: 'assets',
      fetchUrl: `/assets/aistudio/${filename}`,
    });
  }

  entries.sort((a, b) => a.path.localeCompare(b.path));
  return entries;
}

let cachedRepoBundlePromise: Promise<Record<string, string> | null> | null = null;

function toWorkspaceRelativePath(repoPath: string): string {
  if (repoPath.startsWith('WebVisualizer/')) {
    return repoPath.slice('WebVisualizer/'.length);
  }
  return repoPath;
}

async function fetchTextWithRetry(url: string, attempts = 3): Promise<Response> {
  let lastError: unknown = null;
  for (let i = 0; i < attempts; i++) {
    try {
      const res = await fetch(url, { cache: 'no-store' });
      if (res.ok) {
        return res;
      }
      lastError = new Error(`HTTP ${res.status} for ${url}`);
    } catch (err) {
      lastError = err;
    }
    if (i < attempts - 1) {
      await new Promise((r) => setTimeout(r, 250 * (i + 1)));
    }
  }
  throw lastError instanceof Error ? lastError : new Error(`Failed to fetch ${url}`);
}

async function fetchRepoBundle(forceRefresh = false): Promise<Record<string, string> | null> {
  if (!forceRefresh && cachedRepoBundlePromise) {
    return cachedRepoBundlePromise;
  }
  const loader = (async () => {
    try {
      const res = await fetchTextWithRetry(`/__repo_bundle.json?t=${Date.now()}`, 3);
      const data = (await res.json()) as Record<string, string>;
      return data && typeof data === 'object' ? data : null;
    } catch {
      return null;
    }
  })();
  cachedRepoBundlePromise = loader;
  const result = await loader;
  if (!result) {
    cachedRepoBundlePromise = null;
  }
  return result;
}

export async function resolveFileContent(file: ProjectFileEntry): Promise<string> {
  if (typeof file.content === 'string') {
    return file.content;
  }
  if (file.isBinary) {
    return '';
  }

  const bundle = await fetchRepoBundle();
  if (bundle && typeof bundle[file.path] === 'string') {
    file.content = bundle[file.path];
    return file.content;
  }

  if (file.fetchUrl) {
    const res = await fetchTextWithRetry(file.fetchUrl, 3);
    const text = await res.text();
    file.content = text;
    return text;
  }

  try {
    const rawRel = encodeURIComponent(toWorkspaceRelativePath(file.path));
    const res = await fetchTextWithRetry(`/__repo_raw?path=${rawRel}&t=${Date.now()}`, 2);
    const text = await res.text();
    file.content = text;
    return text;
  } catch {
    // fallback to Vite module loader
  }

  if (file.loader) {
    const text = await file.loader();
    file.content = text;
    return text;
  }
  return '';
}

function triggerBlobDownload(blob: Blob, filename: string): void {
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = filename;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(url);
}

export async function downloadSingleProjectFile(file: ProjectFileEntry): Promise<void> {
  if (file.isBinary && file.fetchUrl) {
    const res = await fetchTextWithRetry(file.fetchUrl, 3);
    const blob = await res.blob();
    triggerBlobDownload(blob, file.name);
    return;
  }
  const text = await resolveFileContent(file);
  const blob = new Blob([text], { type: 'text/plain;charset=utf-8' });
  triggerBlobDownload(blob, file.name);
}

function getZipLocalNow(): Date {
  const now = new Date();
  // JSZip encodes DOS header using getUTCHours/getUTCDate; shift by timezone offset
  // so Windows Explorer / WinRAR / 7-Zip extract the user's real local timestamp.
  return new Date(now.getTime() - now.getTimezoneOffset() * 60_000);
}

async function addEntryToZip(
  zip: JSZip,
  file: ProjectFileEntry,
  date: Date,
  bundle: Record<string, string> | null
): Promise<void> {
  if (file.isBinary && file.fetchUrl) {
    const res = await fetchTextWithRetry(file.fetchUrl, 3);
    const buffer = await res.arrayBuffer();
    zip.file(file.path, buffer, { date });
    return;
  }

  if (bundle && typeof bundle[file.path] === 'string') {
    file.content = bundle[file.path];
    zip.file(file.path, file.content, { date });
    return;
  }

  const text = await resolveFileContent(file);
  zip.file(file.path, text, { date });
}

export async function downloadProjectZip(
  files: ProjectFileEntry[],
  archiveName: string
): Promise<void> {
  const zip = new JSZip();
  const stamp = getZipLocalNow();
  const bundle = await fetchRepoBundle(true);
  for (const file of files) {
    await addEntryToZip(zip, file, stamp, bundle);
  }
  const blob = await zip.generateAsync({
    type: 'blob',
    compression: 'DEFLATE',
    compressionOptions: { level: 6 },
  });
  triggerBlobDownload(blob, archiveName);
}

export async function downloadGitHubRepoZip(
  files: ProjectFileEntry[],
  archiveName = DEFAULT_GITHUB_ARCHIVE_NAME
): Promise<void> {
  await downloadProjectZip(files, archiveName);
}
