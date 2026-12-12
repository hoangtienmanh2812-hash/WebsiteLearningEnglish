import { getAuthToken } from '../auth/authStorage';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5219';

export type WordleLetterStatus = 'correct' | 'present' | 'absent';

export interface WordleGuess {
  guess: string;
  feedback: Array<{
    letter: string;
    status: WordleLetterStatus;
  }>;
}

export interface WordleAnswer {
  word: string;
  meaning: string;
  phonetic: string | null;
  example: string | null;
}

export interface WordleGame {
  gameId: string;
  mode: 'daily' | 'practice';
  dailyDate: string | null;
  guesses: WordleGuess[];
  remainingAttempts: number;
  status: 'inProgress' | 'won' | 'lost';
  answer: WordleAnswer | null;
}

export class WordleApiError extends Error {
  public readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = 'WordleApiError';
    this.status = status;
  }
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = getAuthToken();
  if (!token) {
    throw new Error('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.');
  }

  const response = await fetch(`${API_BASE_URL}/api/wordle${path}`, {
    ...init,
    headers: {
      Authorization: `Bearer ${token}`,
      ...(init.body ? { 'Content-Type': 'application/json' } : {}),
      ...init.headers,
    },
  });

  if (!response.ok) {
    let message = 'Không thể kết nối với trò chơi Wordle.';
    try {
      const body = await response.json() as { message?: string };
      if (body.message) {
        message = body.message;
      }
    } catch {
      // Keep the generic message when the server does not return JSON.
    }

    throw new WordleApiError(message, response.status);
  }

  return await response.json() as T;
}

export function getDailyGame(): Promise<WordleGame> {
  return request<WordleGame>('/daily');
}

export function startPracticeGame(): Promise<WordleGame> {
  return request<WordleGame>('/practice', { method: 'POST' });
}

export function getGame(gameId: string): Promise<WordleGame> {
  return request<WordleGame>(`/games/${encodeURIComponent(gameId)}`);
}

export function submitWordleGuess(gameId: string, guess: string): Promise<WordleGame> {
  return request<WordleGame>(`/games/${encodeURIComponent(gameId)}/guesses`, {
    method: 'POST',
    body: JSON.stringify({ guess }),
  });
}
