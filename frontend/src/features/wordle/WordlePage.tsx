import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  getDailyGame,
  getGame,
  startPracticeGame,
  submitWordleGuess,
  WordleApiError,
  type WordleGame,
  type WordleLetterStatus,
} from './wordleApi';
import './wordle.css';

type GameMode = 'daily' | 'practice';

const PRACTICE_GAME_ID_KEY = 'wordle.practice.gameId';
const KEY_ROWS = ['QWERTYUIOP', 'ASDFGHJKL', 'ZXCVBNM'];

export default function WordlePage() {
  const [mode, setMode] = useState<GameMode>('daily');
  const [game, setGame] = useState<WordleGame | null>(null);
  const [typed, setTyped] = useState('');
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const loadGeneration = useRef(0);
  const submissionGeneration = useRef(0);

  const loadGame = useCallback(async (selectedMode: GameMode) => {
    const generation = ++loadGeneration.current;
    const isCurrentRequest = () => generation === loadGeneration.current;

    try {
      if (selectedMode === 'daily') {
        const dailyGame = await getDailyGame();
        if (isCurrentRequest()) {
          setGame(dailyGame);
        }
        return;
      }

      const savedGameId = sessionStorage.getItem(PRACTICE_GAME_ID_KEY);
      if (savedGameId) {
        try {
          const savedGame = await getGame(savedGameId);
          if (isCurrentRequest()) {
            setGame(savedGame);
          }
          return;
        } catch (loadError) {
          if (!(loadError instanceof WordleApiError) || loadError.status !== 404) {
            throw loadError;
          }
          sessionStorage.removeItem(PRACTICE_GAME_ID_KEY);
        }
      }

      const newGame = await startPracticeGame();
      if (isCurrentRequest()) {
        sessionStorage.setItem(PRACTICE_GAME_ID_KEY, newGame.gameId);
        setGame(newGame);
      }
    } catch (loadError) {
      if (isCurrentRequest()) {
        setError(loadError instanceof Error ? loadError.message : 'Không thể tải trò chơi.');
      }
    } finally {
      if (isCurrentRequest()) {
        setLoading(false);
      }
    }
  }, []);

  useEffect(() => {
    // The loader applies state only after its API request resolves.
    // oxlint-disable-next-line react/set-state-in-effect
    void loadGame(mode);
  }, [loadGame, mode]);

  const keyboardStatuses = useMemo(() => {
    const priority: Record<WordleLetterStatus, number> = {
      absent: 1,
      present: 2,
      correct: 3,
    };
    const statuses = new Map<string, WordleLetterStatus>();

    for (const guess of game?.guesses ?? []) {
      for (const item of guess.feedback) {
        const current = statuses.get(item.letter);
        if (!current || priority[item.status] > priority[current]) {
          statuses.set(item.letter, item.status);
        }
      }
    }

    return statuses;
  }, [game?.guesses]);

  const handleGuess = useCallback(async () => {
    if (!game || game.status !== 'inProgress' || submitting || typed.length !== 5) {
      return;
    }

    setSubmitting(true);
    setError(null);
    const requestGeneration = ++submissionGeneration.current;
    try {
      const updatedGame = await submitWordleGuess(game.gameId, typed);
      submissionGeneration.current++;
      setError(null);
      setGame(updatedGame);
      setTyped('');
    } catch (submitError) {
      if (requestGeneration === submissionGeneration.current) {
        setError(submitError instanceof Error ? submitError.message : 'Không thể gửi đáp án.');
      }
    } finally {
      setSubmitting(false);
    }
  }, [game, submitting, typed]);

  const handleKey = useCallback((key: string) => {
    if (!game || game.status !== 'inProgress' || loading || submitting) {
      return;
    }

    if (key === 'ENTER') {
      void handleGuess();
    } else if (key === 'BACKSPACE') {
      submissionGeneration.current++;
      setTyped((current) => current.slice(0, -1));
      setError(null);
    } else if (/^[A-Z]$/.test(key)) {
      submissionGeneration.current++;
      setTyped((current) => current.length < 5 ? current + key : current);
      setError(null);
    }
  }, [game, handleGuess, loading, submitting]);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.ctrlKey || event.metaKey || event.altKey) {
        return;
      }

      if (event.key === 'Enter') {
        event.preventDefault();
        handleKey('ENTER');
      } else if (event.key === 'Backspace') {
        event.preventDefault();
        handleKey('BACKSPACE');
      } else if (/^[a-zA-Z]$/.test(event.key)) {
        handleKey(event.key.toUpperCase());
      }
    };

    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [handleKey]);

  const handleModeChange = (nextMode: GameMode) => {
    if (nextMode !== mode) {
      loadGeneration.current++;
      setLoading(true);
      setError(null);
      setTyped('');
      setGame(null);
      setMode(nextMode);
    }
  };

  const isFinished = game !== null && game.status !== 'inProgress';
  const activeRow = game?.guesses.length ?? 0;
  const remainingLetters = typed.padEnd(5, ' ').split('');
  const statusText = game?.status === 'won'
    ? 'Tuyệt vời! Bạn đã tìm được từ bí mật.'
    : game?.status === 'lost'
      ? 'Hết lượt rồi. Hãy ghi nhớ từ mới nhé!'
      : null;

  return (
    <section className="wordle-page">
      <header className="wordle-heading">
        <div>
          <p className="wordle-eyebrow">LUYỆN TỪ VỰNG MỖI NGÀY</p>
          <h1>Wordle tiếng Anh</h1>
          <p>Đoán từ gồm 5 chữ cái trong tối đa 6 lượt.</p>
        </div>
        <div className="wordle-mode-switch" role="group" aria-label="Chế độ chơi">
          <button
            type="button"
            className={mode === 'daily' ? 'is-selected' : ''}
            aria-pressed={mode === 'daily'}
            disabled={loading || submitting}
            onClick={() => handleModeChange('daily')}
          >
            Daily Word
          </button>
          <button
            type="button"
            className={mode === 'practice' ? 'is-selected' : ''}
            aria-pressed={mode === 'practice'}
            disabled={loading || submitting}
            onClick={() => handleModeChange('practice')}
          >
            Practice
          </button>
        </div>
      </header>

      {game?.dailyDate && (
        <p className="wordle-date">Từ hôm nay · {game.dailyDate} (UTC)</p>
      )}
      {error && <p className="wordle-message wordle-message--error" role="alert">{error}</p>}

      <main className="wordle-card">
        <div className="wordle-board" aria-label="Bảng Wordle gồm 6 hàng và 5 cột">
          {Array.from({ length: 6 }, (_, rowIndex) => {
            const submittedGuess = game?.guesses[rowIndex];
            const letters = submittedGuess
              ? submittedGuess.guess.split('')
              : rowIndex === activeRow && !isFinished
                ? remainingLetters
                : Array.from({ length: 5 }, () => ' ');

            return (
              <div className="wordle-board__row" key={rowIndex}>
                {letters.map((letter, columnIndex) => {
                  const status = submittedGuess?.feedback[columnIndex]?.status;
                  const classes = [
                    'wordle-tile',
                    status ? `wordle-tile--${status}` : '',
                    status ? 'wordle-tile--revealed' : '',
                    letter.trim() ? 'wordle-tile--filled' : '',
                  ].filter(Boolean).join(' ');

                  return (
                    <div
                      className={classes}
                      key={columnIndex}
                      style={status ? { animationDelay: `${columnIndex * 90}ms` } : undefined}
                      aria-label={status ? `${letter}, ${status}` : letter.trim() || 'ô trống'}
                    >
                      {letter.trim()}
                    </div>
                  );
                })}
              </div>
            );
          })}
        </div>

        <p className="wordle-attempts" aria-live="polite">
          {game ? `Còn ${game.remainingAttempts} lượt đoán` : 'Đang tải lượt chơi…'}
        </p>

        {statusText && game?.answer && (
          <section className="wordle-result" aria-live="polite">
            <h2>{statusText}</h2>
            <p className="wordle-result__answer">{game.answer.word}</p>
            <p><strong>Nghĩa:</strong> {game.answer.meaning}</p>
            {game.answer.phonetic && <p><strong>Phiên âm:</strong> {game.answer.phonetic}</p>}
            {game.answer.example && <p><strong>Ví dụ:</strong> {game.answer.example}</p>}
          </section>
        )}

        <div className="wordle-keyboard" aria-label="Bàn phím chữ cái">
          {KEY_ROWS.map((row, rowIndex) => (
            <div className="wordle-keyboard__row" key={row}>
              {rowIndex === 2 && (
                <button
                  type="button"
                  className="wordle-key wordle-key--action"
                  onClick={() => handleKey('ENTER')}
                  disabled={loading || submitting || isFinished}
                >
                  Enter
                </button>
              )}
              {row.split('').map((letter) => {
                const status = keyboardStatuses.get(letter);
                return (
                  <button
                    type="button"
                    className={`wordle-key${status ? ` wordle-key--${status}` : ''}`}
                    key={letter}
                    onClick={() => handleKey(letter)}
                    disabled={loading || submitting || isFinished}
                    aria-label={`Chữ ${letter}`}
                  >
                    {letter}
                  </button>
                );
              })}
              {rowIndex === 2 && (
                <button
                  type="button"
                  className="wordle-key wordle-key--action"
                  onClick={() => handleKey('BACKSPACE')}
                  disabled={loading || submitting || isFinished}
                  aria-label="Xóa chữ"
                >
                  ⌫
                </button>
              )}
            </div>
          ))}
        </div>

        {isFinished && mode === 'practice' && (
          <button
            type="button"
            className="wordle-play-again"
            onClick={() => {
              loadGeneration.current++;
              setLoading(true);
              setError(null);
              setTyped('');
              setGame(null);
              sessionStorage.removeItem(PRACTICE_GAME_ID_KEY);
              void loadGame('practice');
            }}
          >
            Chơi Practice mới
          </button>
        )}
      </main>
    </section>
  );
}
