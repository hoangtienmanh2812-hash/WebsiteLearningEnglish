namespace EnglishLearning.Infrastructure.Authentication
{
    public sealed class PasswordResetSynchronization
    {
        public object CacheLock { get; } = new();
        public SemaphoreSlim ResetLock { get; } = new(1, 1);
    }
}
