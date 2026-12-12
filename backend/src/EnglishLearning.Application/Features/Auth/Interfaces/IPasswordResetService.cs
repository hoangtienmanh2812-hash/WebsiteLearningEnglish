namespace EnglishLearning.Application.Features.Auth.Interfaces
{
    public interface IPasswordResetService
    {
        Task RequestOtpAsync(string email);
        Task ResendOtpAsync(string email);
        Task<string> VerifyOtpAsync(string email, string otp);
        Task ResetPasswordAsync(string resetToken, string newPassword);
    }
}
