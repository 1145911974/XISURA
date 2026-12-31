import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BgStudioApp } from './BgStudioApp';
import './bg-studio.css';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BgStudioApp />
  </StrictMode>,
);
