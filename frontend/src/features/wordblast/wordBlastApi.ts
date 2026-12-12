import { getAuthToken } from '../auth/authStorage';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5219';

export type WordBlastOutcome = 'correct' | 'wrong' | 'timeout';

export interface WordBlastOption {
  optionId: string;
  word: string;
}

export interface WordBlastQuestion {
  number: number;
  totalQuestions: number;
  meaning: string;
  deadlineUtc: string;
  options: WordBlastOption[];
  outcome: WordBlastOutcome | null;
  selectedOptionId: string | null;
  correctWord: string | null;
}

export interface WordBlastResult {
  totalQuestions: number;
  score: number;
  correctAnswers: number;
  wrongAnswers: number;
  accuracyPercentage: number;
}

export interface WordBlastGame {
  gameId: string;
  status: 'inProgress' | 'completed';
  score: number;
  correctAnswers: number;
  wrongAnswers: number;
  currentQuestion: WordBlastQuestion | null;
  result: WordBlastResult | null;
}

export interface WordBlastShotResponse {
  outcome: WordBlastOutcome;
  correctWord: string;
  pointsEarned: number;
  game: WordBlastGame;
}

export interface WordBlastAdvanceResponse {
  previousOutcome: WordBlastOutcome | null;
  correctWord: string | null;
  game: WordBlastGame;
}

export class WordBlastApiError extends Error {
  public readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = 'WordBlastApiError';
    this.status = status;
  }
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = getAuthToken();
  if (!token) {
    throw new Error('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.');
  }

  const response = await fetch(`${API_BASE_URL}/api/wordblast${path}`, {
    ...init,
    headers: {
      Authorization: `Bearer ${token}`,
      ...(init.body ? { 'Content-Type': 'application/json' } : {}),
      ...init.headers,
    },
  });

  if (!response.ok) {
    let message = `Máy chủ Word Blast trả lỗi HTTP ${response.status}.`;
    try {
      const body = await response.json() as { message?: string };
      if (body.message) {
        message = body.message;
      }
    } catch {
      // Keep the HTTP status message when the server does not return JSON.
    }

    throw new WordBlastApiError(message, response.status);
  }

  return await response.json() as T;
}

export function startWordBlastGame(): Promise<WordBlastGame> {
  return request<WordBlastGame>('/games', { method: 'POST' });
}

export function getWordBlastGame(gameId: string): Promise<WordBlastGame> {
  return request<WordBlastGame>(`/games/${encodeURIComponent(gameId)}`);
}

export function shootWordBlastTarget(
  gameId: string,
  optionId: string,
): Promise<WordBlastShotResponse> {
  return request<WordBlastShotResponse>(`/games/${encodeURIComponent(gameId)}/shots`, {
    method: 'POST',
    body: JSON.stringify({ optionId }),
  });
}

export function advanceWordBlastGame(gameId: string): Promise<WordBlastAdvanceResponse> {
  return request<WordBlastAdvanceResponse>(`/games/${encodeURIComponent(gameId)}/next`, {
    method: 'POST',
  });
}
