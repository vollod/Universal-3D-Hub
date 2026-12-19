import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import fs from 'fs';
import path from 'path';
import {fileURLToPath} from 'node:url';
import {defineConfig} from 'vite';

const rootDir = path.dirname(fileURLToPath(import.meta.url));

export default defineConfig(() => {
  return {
    plugins: [
      react(),
      tailwindcss(),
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
            const envExamplePath = path.resolve(rootDir, '.env.example');
            const text = fs.existsSync(envExamplePath)
              ? fs.readFileSync(envExamplePath, 'utf-8')
              : '';
            return `export default ${JSON.stringify(text)};`;
          }
          return undefined;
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
        '@': path.resolve(rootDir, '.'),
      },
    },
    server: {
      // Dev-сервер слушает только loopback: панель показывает/экспортирует
      // файлы репозитория, поэтому не выставляем её в локальную сеть.
      host: '127.0.0.1',
      port: 3000,
      allowedHosts: ['localhost', '127.0.0.1'],
      // HMR is disabled in AI Studio via DISABLE_HMR env var.
      hmr: process.env.DISABLE_HMR !== 'true',
      // Disable file watching when DISABLE_HMR is true to save CPU during agent edits.
      watch: process.env.DISABLE_HMR === 'true' ? null : {},
    },
  };
});
