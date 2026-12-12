namespace EnglishLearning.Application.Features.Progress;

public static class LessonPassCriteria
{
    public static bool HasPassed(int correctAnswers, int totalQuestions)
    {
        return totalQuestions > 0 &&
            correctAnswers >= 0 &&
            correctAnswers <= totalQuestions &&
            correctAnswers > totalQuestions / 2;
    }
}
