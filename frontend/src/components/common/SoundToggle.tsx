import { useState } from 'react';
import { getSoundEnabled, setSoundEnabled } from '../../services/audioService';
import AppIcon from './AppIcon';
import './SoundToggle.css';

export default function SoundToggle() {
  const [enabled, setEnabled] = useState(getSoundEnabled);

  const handleToggle = () => {
    const nextEnabled = !enabled;
    setEnabled(nextEnabled);
    setSoundEnabled(nextEnabled);
  };

  return (
    <button
      className="sound-toggle sound-toggle--compact"
      type="button"
      aria-label={enabled ? 'Tắt âm thanh' : 'Bật âm thanh'}
      aria-pressed={enabled}
      onClick={handleToggle}
    >
      <AppIcon name={enabled ? 'volumeOn' : 'volumeOff'} size={17} />
      <span>{enabled ? 'Âm thanh' : 'Đã tắt'}</span>
    </button>
  );
}
