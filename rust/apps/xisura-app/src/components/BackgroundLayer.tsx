import { useEffect, useState } from 'react';
import type { BackgroundAssetDescriptor } from '../types/contracts';

/**
 * SINGLE REPLACEMENT SEAM FOR BACKGROUNDS.
 * Currently renders the 9 original static `ModeScenes/<folder>/plate-16x10.png` plates
 * with smooth opacity cross-rendering and zero black-screen risk.
 * Once custom procedural backgrounds are finished, ONLY this file needs to be swapped.
 */
interface BackgroundLayerProps {
  asset: BackgroundAssetDescriptor;
}

export function BackgroundLayer({ asset }: BackgroundLayerProps) {
  const [slotA, setSlotA] = useState(`./${asset.assetPath}`);
  const [slotB, setSlotB] = useState(`./${asset.assetPath}`);
  const [activeIsA, setActiveIsA] = useState(true);

  useEffect(() => {
    const nextUrl = `./${asset.assetPath}`;
    const currentUrl = activeIsA ? slotA : slotB;
    if (currentUrl === nextUrl) return;
    if (activeIsA) {
      setSlotB(nextUrl);
      setActiveIsA(false);
    } else {
      setSlotA(nextUrl);
      setActiveIsA(true);
    }
  }, [asset.assetPath]); // eslint-disable-line react-hooks/exhaustive-deps

  return (
    <div className="bg-layer" aria-hidden="true" data-scene-id={asset.sceneId}>
      <img className={`bg-plate ${activeIsA ? 'active' : ''}`} src={slotA} alt="" decoding="async" />
      <img className={`bg-plate ${!activeIsA ? 'active' : ''}`} src={slotB} alt="" decoding="async" />
      <div className="bg-scrim" />
    </div>
  );
}
