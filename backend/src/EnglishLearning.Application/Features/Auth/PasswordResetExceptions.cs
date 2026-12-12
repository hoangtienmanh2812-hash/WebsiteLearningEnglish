namespace EnglishLearning.Application.Features.Auth
{
    public sealed class PasswordResetException : Exception
    {
        public PasswordResetException(string message) : base(message)
        {
        }
    }

    public sealed class PasswordResetRateLimitException : Exception
    {
        public PasswordResetRateLimitException(int retryAfterSeconds)
            : base("Vui lòng đợi trước khi yêu cầu gửi lại mã.")
        {
            RetryAfterSeconds = retryAfterSeconds;
        }

        public int RetryAfterSeconds { get; }
    }

    public sealed class EmailDeliveryException : Exception
    {
        public EmailDeliveryException(string message, Exception? innerException = null)
            : base(message, innerException)
        {
        }
    }
}
