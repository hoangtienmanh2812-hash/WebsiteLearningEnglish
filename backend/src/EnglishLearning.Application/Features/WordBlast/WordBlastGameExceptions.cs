namespace EnglishLearning.Application.Features.WordBlast;

public sealed class WordBlastWordsUnavailableException : Exception
{
    public WordBlastWordsUnavailableException()
        : base("Word Blast cần ít nhất 4 từ Wordle đang hoạt động để tạo câu hỏi.")
    {
    }
}

public sealed class WordBlastGameNotFoundException : Exception
{
    public WordBlastGameNotFoundException()
        : base("Không tìm thấy lượt chơi Word Blast.")
    {
    }
}

public sealed class WordBlastInvalidOptionException : Exception
{
    public WordBlastInvalidOptionException()
        : base("Mục tiêu không thuộc câu hỏi hiện tại.")
    {
    }
}

public sealed class WordBlastGameFinishedException : Exception
{
    public WordBlastGameFinishedException()
        : base("Lượt chơi Word Blast đã kết thúc.")
    {
    }
}

public sealed class WordBlastQuestionAlreadyResolvedException : Exception
{
    public WordBlastQuestionAlreadyResolvedException()
        : base("Câu hỏi hiện tại đã được trả lời.")
    {
    }
}

public sealed class WordBlastQuestionNotExpiredException : Exception
{
    public WordBlastQuestionNotExpiredException()
        : base("Chưa hết thời gian của câu hỏi hiện tại.")
    {
    }
}
