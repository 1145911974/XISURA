import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { DesignStudioApp } from './DesignStudioApp';
import './studio.css';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <DesignStudioApp />
  </StrictMode>,
);
