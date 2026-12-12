import { useCallback, useEffect, useRef, useState } from 'react';
import type { MouseEvent, PointerEvent, CSSProperties } from 'react';
import { Link } from 'react-router-dom';
import AppIcon from '../../components/common/AppIcon';
import SoundToggle from '../../components/common/SoundToggle';
import {
  playCorrectSound,
  playCompleteSound,
  playShotSound,
  playWrongSound,
  prepareAudio,
} from '../../services/audioService';
import {
  advanceWordBlastGame,
  getWordBlastGame,
  shootWordBlastTarget,
  startWordBlastGame,
  WordBlastApiError,
  type WordBlastGame,
  type WordBlastOutcome,
  type WordBlastOption,
} from './wordBlastApi';
import './wordBlast.css';

const SESSION_KEY = 'wordblast.sessionId';
const ROUND_DURATION_MS = 10_000;
const TARGET_POSITIONS = [
  { left: 26, top: 27 },
  { left: 74, top: 25 },
  { left: 30, top: 57 },
  { left: 70, top: 56 },
];

interface Projectile {
  id: number;
  dx: number;
  dy: number;
}

interface AimPosition {
  x: number;
  y: number;
}

function getTargetPositions(gameId: string, questionNumber: number) {
  const seed = [...gameId].reduce((total, character) => total + character.charCodeAt(0), questionNumber);
  const offset = seed % TARGET_POSITIONS.length;
  return TARGET_POSITIONS.map((_, index) =>
    TARGET_POSITIONS[(index + offset) % TARGET_POSITIONS.length]);
}

function readSavedGameId(): string | null {
  try {
    return sessionStorage.getItem(SESSION_KEY);
  } catch (error) {
    console.warn('Could not read the Word Blast session.', error);
    return null;
  }
}

export default function WordBlastPage() {
  const [game, setGame] = useState<WordBlastGame | null>(null);
  const [loading, setLoading] = useState(Boolean(readSavedGameId()));
  const [shotPending, setShotPending] = useState(false);
  const [advancePending, setAdvancePending] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [remainingMs, setRemainingMs] = useState(ROUND_DURATION_MS);
  const [feedback, setFeedback] = useState<{
    outcome: WordBlastOutcome;
    correctWord: string | null;
    pointsEarned: number;
  } | null>(null);
  const [projectile, setProjectile] = useState<Projectile | null>(null);
  const [aimPosition, setAimPosition] = useState<AimPosition | null>(null);
  const [gunAngle, setGunAngle] = useState(0);
  const arenaRef = useRef<HTMLDivElement>(null);
  const transitionLock = useRef(false);
  const projectileSequence = useRef(0);

  const advanceQuestion = useCallback(async (gameId: string) => {
    if (transitionLock.current) {
      return;
    }

    transitionLock.current = true;
    setAdvancePending(true);
    try {
      const response = await advanceWordBlastGame(gameId);
      setGame(response.game);
      setError(null);
      if (response.game.status === 'completed') {
        playCompleteSound();
      }
      if (response.previousOutcome === 'timeout') {
        setFeedback({
          outcome: 'timeout',
          correctWord: response.correctWord,
          pointsEarned: 0,
        });
        playWrongSound();
      } else {
        setFeedback(null);
      }
    } catch (advanceError) {
      if (advanceError instanceof WordBlastApiError && advanceError.status === 409) {
        try {
          setGame(await getWordBlastGame(gameId));
        } catch (refreshError) {
          const refreshMessage = refreshError instanceof Error
            ? refreshError.message
            : 'Không thể đồng bộ trạng thái lượt chơi.';
          setError(`${advanceError.message} ${refreshMessage}`);
        }
      } else {
        setError(advanceError instanceof Error
          ? advanceError.message
          : 'Không thể chuyển sang câu tiếp theo.');
      }
    } finally {
      transitionLock.current = false;
      setAdvancePending(false);
    }
  }, []);

  useEffect(() => {
    const savedGameId = readSavedGameId();
    if (!savedGameId) {
      return;
    }

    let isCurrent = true;
    void getWordBlastGame(savedGameId)
      .then((loadedGame) => {
        if (isCurrent) {
          setGame(loadedGame);
        }
      })
      .catch((loadError: unknown) => {
        if (loadError instanceof WordBlastApiError && loadError.status === 404) {
          try {
            sessionStorage.removeItem(SESSION_KEY);
          } catch (storageError) {
            console.warn('Could not clear the expired Word Blast session.', storageError);
          }
          return;
        }

        if (isCurrent) {
          setError(loadError instanceof Error
            ? loadError.message
            : 'Không thể tải lại lượt Word Blast.');
        }
      })
      .finally(() => {
        if (isCurrent) {
          setLoading(false);
        }
      });

    return () => {
      isCurrent = false;
    };
  }, []);

  const startGame = useCallback(async () => {
    prepareAudio();
    setLoading(true);
    setError(null);
    setFeedback(null);
    setProjectile(null);
    try {
      const newGame = await startWordBlastGame();
      setGame(newGame);
      try {
        sessionStorage.setItem(SESSION_KEY, newGame.gameId);
      } catch (storageError) {
        console.warn('Could not persist the Word Blast session.', storageError);
      }
    } catch (startError) {
      setError(startError instanceof Error ? startError.message : 'Không thể bắt đầu Word Blast.');
    } finally {
      setLoading(false);
    }
  }, []);

  const retryGameSync = useCallback(async () => {
    if (!game) {
      const savedGameId = readSavedGameId();
      if (!savedGameId) {
        await startGame();
        return;
      }

      setLoading(true);
      try {
        setGame(await getWordBlastGame(savedGameId));
        setError(null);
      } catch (syncError) {
        if (syncError instanceof WordBlastApiError && syncError.status === 404) {
          try {
            sessionStorage.removeItem(SESSION_KEY);
          } catch (storageError) {
            console.warn('Could not clear the expired Word Blast session.', storageError);
          }
          setError('Lượt chơi đã hết hạn. Hãy bắt đầu lượt mới.');
        } else {
          setError(syncError instanceof Error
            ? syncError.message
            : 'Không thể đồng bộ trạng thái lượt chơi.');
        }
      } finally {
        setLoading(false);
      }
      return;
    }

    setLoading(true);
    try {
      setGame(await getWordBlastGame(game.gameId));
      setError(null);
    } catch (syncError) {
      if (syncError instanceof WordBlastApiError && syncError.status === 404) {
        try {
          sessionStorage.removeItem(SESSION_KEY);
        } catch (storageError) {
          console.warn('Could not clear the expired Word Blast session.', storageError);
        }
        setGame(null);
        setError('Lượt chơi đã hết hạn. Hãy bắt đầu lượt mới.');
      } else {
        setError(syncError instanceof Error
          ? syncError.message
          : 'Không thể đồng bộ trạng thái lượt chơi.');
      }
    } finally {
      setLoading(false);
    }
  }, [game, startGame]);

  useEffect(() => {
    const question = game?.currentQuestion;
    if (!game || game.status !== 'inProgress' || !question || question.outcome) {
      return;
    }

    const updateTimer = () => {
      const milliseconds = Math.max(0, Date.parse(question.deadlineUtc) - Date.now());
      setRemainingMs(milliseconds);
      if (milliseconds === 0) {
        void advanceQuestion(game.gameId);
      }
    };

    updateTimer();
    const timerId = window.setInterval(updateTimer, 250);
    return () => window.clearInterval(timerId);
  }, [advanceQuestion, game]);

  useEffect(() => {
    const question = game?.currentQuestion;
    if (!game || !question?.outcome) {
      return;
    }

    const timerId = window.setTimeout(
      () => void advanceQuestion(game.gameId),
      850,
    );
    return () => window.clearTimeout(timerId);
  }, [advanceQuestion, game]);

  useEffect(() => {
    if (feedback?.outcome !== 'timeout' || game?.currentQuestion?.outcome) {
      return;
    }

    const timerId = window.setTimeout(() => setFeedback(null), 1400);
    return () => window.clearTimeout(timerId);
  }, [feedback, game?.currentQuestion?.number, game?.currentQuestion?.outcome]);

  const positions = game?.currentQuestion
    ? getTargetPositions(game.gameId, game.currentQuestion.number)
    : TARGET_POSITIONS;

  const updateAim = (event: PointerEvent<HTMLDivElement>) => {
    const bounds = event.currentTarget.getBoundingClientRect();
    const x = event.clientX - bounds.left;
    const y = event.clientY - bounds.top;
    const gunX = bounds.width / 2;
    const gunY = bounds.height - 46;
    setAimPosition({ x, y });
    setGunAngle(Math.atan2(y - gunY, x - gunX) * 180 / Math.PI + 90);
  };

  const spawnProjectile = (targetX: number, targetY: number) => {
    const arena = arenaRef.current;
    if (!arena) {
      return;
    }

    const gunX = arena.clientWidth / 2;
    const gunY = arena.clientHeight - 46;
    setProjectile({
      id: ++projectileSequence.current,
      dx: targetX - gunX,
      dy: targetY - gunY,
    });
    setAimPosition({ x: targetX, y: targetY });
    setGunAngle(Math.atan2(targetY - gunY, targetX - gunX) * 180 / Math.PI + 90);
  };

  const handleArenaPointerDown = (event: PointerEvent<HTMLDivElement>) => {
    if (event.button !== 0) {
      return;
    }

    if (event.target instanceof Element && event.target.closest('[data-wordblast-option]')) {
      return;
    }

    const bounds = event.currentTarget.getBoundingClientRect();
    spawnProjectile(event.clientX - bounds.left, event.clientY - bounds.top);
    prepareAudio();
    playShotSound();
  };

  const shootTarget = async (
    option: WordBlastOption,
    event: MouseEvent<HTMLButtonElement>,
  ) => {
    if (!game || !game.currentQuestion || game.currentQuestion.outcome ||
        shotPending || advancePending) {
      return;
    }

    const arena = arenaRef.current;
    if (!arena) {
      return;
    }

    const arenaBounds = arena.getBoundingClientRect();
    const targetBounds = event.currentTarget.getBoundingClientRect();
    const targetX = targetBounds.left + targetBounds.width / 2 - arenaBounds.left;
    const targetY = targetBounds.top + targetBounds.height / 2 - arenaBounds.top;
    spawnProjectile(targetX, targetY);
    prepareAudio();
    playShotSound();
    setShotPending(true);
    setError(null);

    try {
      const response = await shootWordBlastTarget(game.gameId, option.optionId);
      setGame(response.game);
      setFeedback({
        outcome: response.outcome,
        correctWord: response.correctWord,
        pointsEarned: response.pointsEarned,
      });
      if (response.outcome === 'correct') {
        playCorrectSound();
      } else {
        playWrongSound();
      }
    } catch (shotError) {
      const message = shotError instanceof Error
        ? shotError.message
        : 'Không thể xác nhận phát bắn.';
      try {
        const latestGame = await getWordBlastGame(game.gameId);
        setGame(latestGame);
        if (latestGame.currentQuestion?.outcome) {
          setFeedback({
            outcome: latestGame.currentQuestion.outcome,
            correctWord: latestGame.currentQuestion.correctWord,
            pointsEarned: 0,
          });
        } else {
          setError(message);
        }
      } catch (refreshError) {
        const refreshMessage = refreshError instanceof Error
          ? refreshError.message
          : 'Không thể đồng bộ trạng thái lượt chơi.';
        setError(`${message} ${refreshMessage}`);
      }
    } finally {
      setShotPending(false);
    }
  };

  const question = game?.currentQuestion;
  const timePercent = Math.min(100, Math.max(0, remainingMs / ROUND_DURATION_MS * 100));
  const result = game?.result;
  const resolvedOutcome = question?.outcome ?? feedback?.outcome;
  const resolvedWord = question?.correctWord ?? feedback?.correctWord;
  const resolvedPoints = feedback?.pointsEarned ?? (resolvedOutcome === 'correct' ? 10 : 0);

  return (
    <section className="wordblast-page">
      <header className="wordblast-topbar">
        <Link className="wordblast-back" to="/games" aria-label="Quay lại Game Center">
          <AppIcon name="arrowLeft" size={16} />
          <span>Game Center</span>
        </Link>
        <div className="wordblast-brand">
          <AppIcon name="crosshair" size={20} />
          <span>WORD BLAST</span>
        </div>
        <SoundToggle />
      </header>

      {error && (
        <div className="wordblast-error" role="alert">
          <span>{error}</span>
          <button type="button" onClick={() => void retryGameSync()} disabled={loading}>
            {loading ? 'Đang thử…' : 'Thử lại'}
          </button>
        </div>
      )}

      {!game && (
        <main className="wordblast-intro">
          <span className="wordblast-intro__rocket" aria-hidden="true">
            <AppIcon name="rocket" size={42} />
          </span>
          <p className="wordblast-eyebrow">AIM · SHOOT · LEARN</p>
          <h1>Bắn trúng từ đúng nghĩa!</h1>
          <p>
            Đọc nghĩa tiếng Việt, ngắm súng vào mục tiêu tiếng Anh phù hợp
            đang di chuyển và bắn trước khi đồng hồ đếm ngược.
          </p>
          <ul>
            <li>10 câu · 10 giây mỗi câu</li>
            <li>+10 điểm cho mỗi mục tiêu đúng</li>
            <li>Mục tiêu di chuyển nhanh dần theo từng câu</li>
            <li>Di chuột để ngắm, nhấn chuột hoặc chạm để bắn</li>
          </ul>
          <button
            type="button"
            className="wordblast-start"
            onClick={() => void startGame()}
            disabled={loading}
          >
            {loading ? 'Đang tải…' : 'Bắt đầu chơi'}
          </button>
        </main>
      )}

      {game?.status === 'completed' && result && (
        <main className="wordblast-result">
          <span className="wordblast-result__badge" aria-hidden="true">
            <AppIcon name="trophy" size={42} />
          </span>
          <p className="wordblast-eyebrow">ROUND COMPLETE</p>
          <h1>Hoàn thành lượt chơi!</h1>
          <strong className="wordblast-result__score">{result.score}</strong>
          <span className="wordblast-result__caption">ĐIỂM</span>
          <div className="wordblast-result__stats">
            <div><strong>{result.correctAnswers}</strong><span>Đúng</span></div>
            <div><strong>{result.wrongAnswers}</strong><span>Sai / hết giờ</span></div>
            <div><strong>{result.accuracyPercentage}%</strong><span>Chính xác</span></div>
          </div>
          <div className="wordblast-result__actions">
            <button type="button" onClick={() => void startGame()} disabled={loading}>
              Chơi lại
            </button>
            <Link to="/games">Về Game Center</Link>
          </div>
        </main>
      )}

      {game?.status === 'inProgress' && question && (
        <main className="wordblast-game">
          <div className="wordblast-hud">
            <div className="wordblast-hud__metric">
              <span>CÂU</span>
              <strong>{question.number}<small>/{question.totalQuestions}</small></strong>
            </div>
            <div className="wordblast-hud__score">
              <span>ĐIỂM</span>
              <strong>{game.score.toString().padStart(3, '0')}</strong>
            </div>
            <div className={`wordblast-hud__timer${remainingMs <= 3000 && !question.outcome ? ' is-urgent' : ''}`}>
              <span>THỜI GIAN</span>
              <strong>{(remainingMs / 1000).toFixed(1)}s</strong>
            </div>
          </div>

          <div className="wordblast-timebar" aria-label={`Còn ${(remainingMs / 1000).toFixed(1)} giây`}>
            <span style={{ width: `${timePercent}%` }} />
          </div>

          <section className="wordblast-prompt" aria-live="polite">
            <span className="wordblast-prompt__icon" aria-hidden="true">
              <AppIcon name="circleHelp" size={24} />
            </span>
            <div>
              <span>HÃY TÌM TỪ CÓ NGHĨA</span>
              <h1>{question.meaning}</h1>
            </div>
          </section>

          <div
            className="wordblast-arena"
            ref={arenaRef}
            onPointerMove={updateAim}
            onPointerDown={handleArenaPointerDown}
            onPointerLeave={() => setAimPosition(null)}
          >
            <div className="wordblast-stars" aria-hidden="true" />
            <div className="wordblast-arena__hint">
              {question.outcome || feedback?.outcome === 'timeout'
                ? resolvedOutcome === 'correct'
                  ? `+${resolvedPoints} · Chính xác!`
                  : resolvedOutcome === 'timeout'
                    ? `Hết giờ · Đáp án: ${resolvedWord ?? 'đã được ghi nhận'}`
                    : `Chưa đúng · Đáp án: ${resolvedWord ?? 'đã được ghi nhận'}`
                : 'NGẮM MỤC TIÊU ĐANG DI CHUYỂN · BẤM ĐỂ BẮN'}
            </div>

            {question.options.map((option, index) => {
              const position = positions[index] ?? TARGET_POSITIONS[index];
              const isSelected = question.selectedOptionId === option.optionId;
              const isCorrect = question.outcome !== null &&
                option.word === question.correctWord;
              const classes = [
                'wordblast-target',
                `wordblast-target--${index + 1}`,
                isSelected && question.outcome === 'wrong' ? 'is-wrong' : '',
                isCorrect ? 'is-correct' : '',
                isSelected && question.outcome === 'correct' ? 'is-blasted' : '',
              ].filter(Boolean).join(' ');

              return (
                <button
                  type="button"
                  className={classes}
                  key={option.optionId}
                  style={{
                    left: `${position.left}%`,
                    top: `${position.top}%`,
                    animationDuration: `${Math.max(1.6, 4.8 - question.number * 0.32)}s`,
                    animationDelay: `${index * -0.75}s`,
                  }}
                  data-wordblast-option
                  onClick={(event) => void shootTarget(option, event)}
                  disabled={shotPending || advancePending || Boolean(question.outcome)}
                >
                  <span className="wordblast-target__orbit" aria-hidden="true" />
                  <span className="wordblast-target__word">{option.word}</span>
                  <span className="wordblast-target__lock" aria-hidden="true"><AppIcon name="plus" size={13} /></span>
                </button>
              );
            })}

            {aimPosition && (
              <span
                className="wordblast-crosshair"
                style={{ left: aimPosition.x, top: aimPosition.y }}
                aria-hidden="true"
              />
            )}

            {projectile && (
              <span
                key={projectile.id}
                className="wordblast-projectile"
                style={{
                  left: '50%',
                  top: 'calc(100% - 46px)',
                  '--shot-x': `${projectile.dx}px`,
                  '--shot-y': `${projectile.dy}px`,
                } as CSSProperties}
                onAnimationEnd={() => setProjectile(null)}
                aria-hidden="true"
              />
            )}

            <div
              className="wordblast-cannon"
              style={{ transform: `translate(-50%, 50%) rotate(${gunAngle}deg)` }}
              aria-hidden="true"
            >
              <span className="wordblast-cannon__barrel" />
              <span className="wordblast-cannon__body">
                <AppIcon name="sparkles" size={18} />
              </span>
              <span className="wordblast-cannon__base" />
            </div>
            {feedback?.outcome === 'correct' && question.outcome && (
              <span className="wordblast-score-pop" key={`${question.number}-score`}>
                +{feedback.pointsEarned}
              </span>
            )}
            {feedback?.outcome === 'timeout' && !question.outcome && (
              <span className="wordblast-feedback-toast" role="status">
                Hết giờ · Đáp án: {feedback.correctWord}
              </span>
            )}
          </div>

          <footer className="wordblast-footer">
            <span><i className="wordblast-footer__dot" />{game.correctAnswers} đúng</span>
            <span>{game.wrongAnswers} sai / hết giờ</span>
            <span>{advancePending ? 'Đang chuyển câu…' : 'Bắn vào một mục tiêu để chọn đáp án'}</span>
          </footer>
        </main>
      )}
    </section>
  );
}
