import { resolve } from 'node:path';
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  base: './',
  plugins: [react()],
  clearScreen: false,
  server: {
    port: 4285,
    strictPort: true,
  },
  build: {
    outDir: '../../prototypes/bg-studio/dist',
    emptyOutDir: true,
    target: 'es2022',
    rollupOptions: {
      input: {
        bgStudio: resolve(__dirname, 'bg-studio.html'),
      },
    },
  },
});
