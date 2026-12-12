namespace EnglishLearning.Application.Features.Wordle;

public sealed class WordleWordsUnavailableException : Exception
{
    public WordleWordsUnavailableException()
        : base("Chưa có từ Wordle đang hoạt động và được chọn làm đáp án trong cơ sở dữ liệu.")
    {
    }
}

public sealed class WordleGameNotFoundException : Exception
{
    public WordleGameNotFoundException()
        : base("Không tìm thấy lượt chơi Wordle.")
    {
    }
}

public sealed class WordleGuessRejectedException : Exception
{
    public WordleGuessRejectedException(string message)
        : base(message)
    {
    }
}

public sealed class WordDictionaryUnavailableException : Exception
{
    public WordDictionaryUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

public sealed class WordleSubmissionInProgressException : Exception
{
    public WordleSubmissionInProgressException()
        : base("Đáp án trước đang được kiểm tra. Vui lòng chờ một chút.")
    {
    }
}

public sealed class WordleGameFinishedException : Exception
{
    public WordleGameFinishedException()
        : base("Lượt chơi này đã kết thúc.")
    {
    }
}
