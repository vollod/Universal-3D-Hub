import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import fs from 'fs';
import path from 'path';
import {defineConfig} from 'vite';

const REPO_ROOT_TEXT_FILES = [
  'AGENTS.md',
  'LICENSE',
  'PROMT.md',
  'README.md',
  'USER_GUIDE.md',
  'bone_mapping.json',
  'bone_mapping_spec.md',
  'index.html',
  'package.json',
  'tsconfig.json',
  'vite.config.ts',
  '.gitattributes',
  '.gitignore',
  '.env.example',
];

const REPO_WEB_ROOT_FILES = new Set([
  'index.html',
  'package.json',
  'tsconfig.json',
  'vite.config.ts',
]);

const REPO_DIR_EXTS: Array<{dir: string; exts: string[]}> = [
  {dir: '.github', exts: ['.yml', '.yaml']},
  {dir: 'Docs', exts: ['.md', '.txt', '.json']},
  {dir: 'Scripts', exts: ['.py', '.dsa', '.cs']},
  {dir: 'Universal3DHub', exts: ['.cs', '.xaml', '.csproj', '.sln', '.md']},
  {dir: 'handoff', exts: ['.md', '.json', '.txt']},
  {dir: 'tools', exts: ['.py', '.ps1']},
  {dir: 'logs', exts: ['.txt']},
  {dir: 'src', exts: ['.ts', '.tsx', '.css', '.d.ts']},
];

function buildRepoTextBundle(rootDir: string): Record<string, string> {
  const bundle: Record<string, string> = {};

  const normalizeKey = (relPosix: string): string => {
    const clean = relPosix.replace(/^\/+/, '');
    if (clean.startsWith('src/') || REPO_WEB_ROOT_FILES.has(clean)) {
      return `WebVisualizer/${clean}`;
    }
    return clean;
  };

  for (const rel of REPO_ROOT_TEXT_FILES) {
    const full = path.join(rootDir, rel);
    if (fs.existsSync(full) && fs.statSync(full).isFile()) {
      bundle[normalizeKey(rel)] = fs.readFileSync(full, 'utf-8');
    }
  }

  const walk = (absDir: string, relDir: string, exts: string[]): void => {
    if (!fs.existsSync(absDir)) {
      return;
    }
    for (const entry of fs.readdirSync(absDir, {withFileTypes: true})) {
      if (
        entry.name === 'node_modules' ||
        entry.name === 'dist' ||
        entry.name === '.git' ||
        entry.name === 'bin' ||
        entry.name === 'obj'
      ) {
        continue;
      }
      const nextAbs = path.join(absDir, entry.name);
      const nextRel = `${relDir}/${entry.name}`;
      if (entry.isDirectory()) {
        walk(nextAbs, nextRel, exts);
      } else if (entry.isFile() && exts.some((ext) => entry.name.endsWith(ext))) {
        bundle[normalizeKey(nextRel)] = fs.readFileSync(nextAbs, 'utf-8');
      }
    }
  };

  for (const {dir, exts} of REPO_DIR_EXTS) {
    walk(path.join(rootDir, dir), dir, exts);
  }

  return bundle;
}

export default defineConfig(() => {
  return {
    plugins: [
      react(),
      tailwindcss(),
      // Copies src/assets into dist/ so root-relative URLs like
      // "/src/assets/images/..." (e.g. generate_image output) still resolve
      // in production builds. Do not remove.
      {
        name: 'copy-unbundled-src-assets',
        apply: 'build',
        closeBundle(error?: Error): void {
          if (error) {
            return;
          }
          const distDir = path.resolve(__dirname, 'dist');
          const srcAssets = path.resolve(__dirname, 'src/assets');
          const distAssets = path.resolve(distDir, 'src/assets');
          if (fs.existsSync(distDir) && fs.existsSync(srcAssets)) {
            fs.cpSync(srcAssets, distAssets, {recursive: true, force: true});
          }
        },
      },
      {
        name: 'env-example-virtual',
        resolveId(id: string): string | undefined {
          if (id === 'virtual:env-example') {
            return '\0virtual:env-example';
          }
          return undefined;
        },
        load(id: string): string | undefined {
          if (id === '\0virtual:env-example') {
            const envExamplePath = path.resolve(__dirname, '.env.example');
            const text = fs.existsSync(envExamplePath)
              ? fs.readFileSync(envExamplePath, 'utf-8')
              : '';
            return `export default ${JSON.stringify(text)};`;
          }
          return undefined;
        },
      },
      {
        name: 'repo-raw-files',
        configureServer(server) {
          const rootDir = path.resolve(__dirname);
          const collectBundle = (): Record<string, string> => {
            return buildRepoTextBundle(rootDir);
          };

          server.middlewares.use((req, res, next) => {
            const reqUrl = (req.url || '').split('?')[0];
            if (req.method === 'GET' && reqUrl === '/__repo_bundle.json') {
              try {
                const json = JSON.stringify(collectBundle());
                res.statusCode = 200;
                res.setHeader('Content-Type', 'application/json; charset=utf-8');
                res.setHeader('Cache-Control', 'no-store');
                res.end(json);
              } catch (err) {
                res.statusCode = 500;
                res.end(err instanceof Error ? err.message : 'Failed to collect repo bundle');
              }
              return;
            }
            if (req.method === 'GET' && reqUrl === '/__repo_raw') {
              try {
                const parsedUrl = new URL(req.url || '/', 'http://localhost');
                const rel = (parsedUrl.searchParams.get('path') || '').replace(/^\/+/, '');
                const fullPath = path.resolve(rootDir, rel);
                if (!rel || (!fullPath.startsWith(rootDir + path.sep) && fullPath !== rootDir)) {
                  res.statusCode = 400;
                  res.end('Invalid path');
                  return;
                }
                if (!fs.existsSync(fullPath) || !fs.statSync(fullPath).isFile()) {
                  res.statusCode = 404;
                  res.end('Not found');
                  return;
                }
                res.statusCode = 200;
                res.setHeader('Content-Type', 'text/plain; charset=utf-8');
                res.setHeader('Cache-Control', 'no-store');
                res.end(fs.readFileSync(fullPath, 'utf-8'));
              } catch (err) {
                res.statusCode = 500;
                res.end(err instanceof Error ? err.message : 'Read error');
              }
              return;
            }
            next();
          });
        },
        generateBundle() {
          const rootDir = path.resolve(__dirname);
          const json = JSON.stringify(buildRepoTextBundle(rootDir));
          this.emitFile({
            type: 'asset',
            fileName: '__repo_bundle.json',
            source: json,
          });
        },
      },
    ],
    // Pre-bundle pre-installed React hook libraries at boot so lazy discovery
    // with HMR disabled cannot split React across mismatched .vite/deps hashes.
    optimizeDeps: {
      include: ['react', 'react-dom', 'react-dom/client', 'lucide-react', 'jszip'],
    },
    resolve: {
      dedupe: ['react', 'react-dom'],
      alias: {
        '@': path.resolve(__dirname, '.'),
      },
    },
    server: {
      host: '0.0.0.0',
      port: 3000,
      allowedHosts: true as const,
      // HMR is disabled in AI Studio via DISABLE_HMR env var.
      // Do not modify—file watching is disabled to prevent flickering during agent edits.
      hmr: process.env.DISABLE_HMR !== 'true',
      // Disable file watching when DISABLE_HMR is true to save CPU during agent edits.
      watch: process.env.DISABLE_HMR === 'true' ? null : {},
    },
  };
});
