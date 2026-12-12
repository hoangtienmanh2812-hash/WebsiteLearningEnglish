export function hasPassedAttempt(correctAnswers: number, totalQuestions: number): boolean {
  return Number.isInteger(correctAnswers) &&
    Number.isInteger(totalQuestions) &&
    totalQuestions > 0 &&
    correctAnswers >= 0 &&
    correctAnswers <= totalQuestions &&
    correctAnswers * 2 > totalQuestions;
}

export function getAccuracyPercentage(correctAnswers: number, totalQuestions: number): number {
  if (totalQuestions <= 0) {
    return 0;
  }

  return Math.round((correctAnswers / totalQuestions) * 1000) / 10;
}
