import { resolve } from 'node:path';
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  base: './',
  plugins: [react()],
  clearScreen: false,
  server: {
    port: 4280,
    strictPort: true,
  },
  build: {
    outDir: '../../prototypes/design-studio/dist',
    emptyOutDir: true,
    target: 'es2022',
    rollupOptions: {
      input: {
        studio: resolve(__dirname, 'design-studio.html'),
      },
    },
  },
});
