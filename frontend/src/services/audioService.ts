const SOUND_ENABLED_KEY = 'english-edu:sound-enabled';

type WindowWithWebkitAudioContext = Window & {
  webkitAudioContext?: typeof AudioContext;
};

type SoundNote = {
  frequency: number;
  duration: number;
  waveform: OscillatorType;
};

const correctNotes: SoundNote[] = [
  { frequency: 523.25, duration: 0.17, waveform: 'triangle' },
  { frequency: 659.25, duration: 0.17, waveform: 'sine' },
  { frequency: 783.99, duration: 0.19, waveform: 'triangle' },
];

const wrongNotes: SoundNote[] = [
  { frequency: 392, duration: 0.17, waveform: 'sine' },
  { frequency: 329.63, duration: 0.19, waveform: 'triangle' },
];

const shotNotes: SoundNote[] = [
  { frequency: 260, duration: 0.07, waveform: 'sawtooth' },
  { frequency: 180, duration: 0.09, waveform: 'triangle' },
];

const completeNotes: SoundNote[] = [
  { frequency: 523.25, duration: 0.13, waveform: 'triangle' },
  { frequency: 659.25, duration: 0.13, waveform: 'triangle' },
  { frequency: 783.99, duration: 0.13, waveform: 'sine' },
  { frequency: 1046.5, duration: 0.24, waveform: 'triangle' },
];

let soundEnabled = readSoundEnabled();
let audioContext: AudioContext | null = null;
let masterGain: GainNode | null = null;
let nextSequenceTime = 0;
const activeOscillators = new Set<OscillatorNode>();

export function getSoundEnabled(): boolean {
  return soundEnabled;
}

export function setSoundEnabled(enabled: boolean): void {
  soundEnabled = enabled;

  if (typeof window !== 'undefined') {
    try {
      window.localStorage.setItem(SOUND_ENABLED_KEY, String(enabled));
    } catch (error) {
      console.warn('Could not save the sound preference.', error);
    }
  }

  if (!enabled) {
    stopActiveSounds();
  }
}

export function prepareAudio(): void {
  if (!soundEnabled) {
    return;
  }

  try {
    const context = getAudioContext();
    if (context && context.state !== 'running') {
      void context.resume().catch(reportAudioError);
    }
  } catch (error) {
    reportAudioError(error);
  }
}

export function playCorrectSound(): void {
  playSequence(correctNotes);
}

export function playWrongSound(): void {
  playSequence(wrongNotes);
}

export function playShotSound(): void {
  playSequence(shotNotes);
}

export function playCompleteSound(): void {
  playSequence(completeNotes);
}

function playSequence(notes: SoundNote[]): void {
  if (!soundEnabled) {
    return;
  }

  try {
    const context = getAudioContext();
    if (!context) {
      return;
    }

    if (context.state !== 'running') {
      void context.resume()
        .then(() => {
          if (soundEnabled && audioContext === context) {
            scheduleSequence(context, notes);
          }
        })
        .catch(reportAudioError);
      return;
    }

    scheduleSequence(context, notes);
  } catch (error) {
    reportAudioError(error);
  }
}

function getAudioContext(): AudioContext | null {
  if (typeof window === 'undefined') {
    return null;
  }

  if (audioContext?.state === 'closed') {
    audioContext = null;
    masterGain = null;
  }

  if (audioContext) {
    return audioContext;
  }

  const audioWindow = window as WindowWithWebkitAudioContext;
  const AudioContextConstructor = window.AudioContext ?? audioWindow.webkitAudioContext;
  if (!AudioContextConstructor) {
    return null;
  }

  audioContext = new AudioContextConstructor();
  masterGain = audioContext.createGain();
  masterGain.gain.setValueAtTime(0.22, audioContext.currentTime);
  masterGain.connect(audioContext.destination);
  nextSequenceTime = audioContext.currentTime;
  return audioContext;
}

function scheduleSequence(context: AudioContext, notes: SoundNote[]): void {
  if (!masterGain) {
    return;
  }

  let startTime = Math.max(context.currentTime + 0.015, nextSequenceTime);

  for (const note of notes) {
    const oscillator = context.createOscillator();
    const envelope = context.createGain();
    const endTime = startTime + note.duration;

    oscillator.type = note.waveform;
    oscillator.frequency.setValueAtTime(note.frequency, startTime);
    envelope.gain.setValueAtTime(0.0001, startTime);
    envelope.gain.exponentialRampToValueAtTime(0.65, startTime + 0.012);
    envelope.gain.exponentialRampToValueAtTime(0.0001, endTime);
    oscillator.connect(envelope);
    envelope.connect(masterGain);

    oscillator.onended = () => {
      activeOscillators.delete(oscillator);
      oscillator.disconnect();
      envelope.disconnect();
    };

    oscillator.start(startTime);
    oscillator.stop(endTime + 0.01);
    activeOscillators.add(oscillator);
    startTime = endTime + 0.025;
  }

  nextSequenceTime = startTime;
}

function stopActiveSounds(): void {
  for (const oscillator of activeOscillators) {
    try {
      oscillator.stop();
    } catch (error) {
      reportAudioError(error);
    }
    oscillator.disconnect();
  }

  activeOscillators.clear();
  nextSequenceTime = audioContext?.currentTime ?? 0;
}

function readSoundEnabled(): boolean {
  if (typeof window === 'undefined') {
    return true;
  }

  try {
    return window.localStorage.getItem(SOUND_ENABLED_KEY) !== 'false';
  } catch (error) {
    console.warn('Could not read the sound preference.', error);
    return true;
  }
}

function reportAudioError(error: unknown): void {
  console.warn('Audio feedback is unavailable.', error);
}
