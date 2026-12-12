namespace EnglishLearning.Application.Features.Auth.Interfaces
{
    public interface IEmailService
    {
        void EnsureConfigured();
        Task SendPasswordResetCodeAsync(string email, string otp);
    }
}
