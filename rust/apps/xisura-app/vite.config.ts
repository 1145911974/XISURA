import { rmSync } from 'node:fs';
import { resolve } from 'node:path';
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Keep experimental BG Studio v5 assets out of the main Release bundle without touching public/BgV5/.
function excludeBgPrototypes() {
  return {
    name: 'exclude-bg-prototypes',
    closeBundle() {
      const distBgV5 = resolve(__dirname, 'dist/BgV5');
      rmSync(distBgV5, { recursive: true, force: true });
    },
  };
}

export default defineConfig({
  base: './',
  plugins: [react(), excludeBgPrototypes()],
  clearScreen: false,
  server: {
    port: 1420,
    strictPort: true,
  },
  build: {
    outDir: 'dist',
    emptyOutDir: true,
    target: 'es2022',
  },
});
