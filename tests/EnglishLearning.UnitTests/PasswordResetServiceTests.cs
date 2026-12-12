using EnglishLearning.Application.Features.Auth;
using EnglishLearning.Application.Features.Auth.Interfaces;
using EnglishLearning.Application.Interfaces;
using EnglishLearning.Domain.Entities;
using EnglishLearning.Infrastructure.Authentication;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;

namespace EnglishLearning.UnitTests;

public class PasswordResetServiceTests
{
    private const string Email = "learner@example.com";

    [Fact]
    public async Task VerifyOtpAsync_DisablesOtpAfterFiveIncorrectAttempts()
    {
        var users = new FakeUserRepository();
        var email = new FakeEmailService();
        var service = CreateService(users, email);

        await service.RequestOtpAsync(Email);
        var incorrectOtp = email.LastOtp == "000000" ? "000001" : "000000";

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await Assert.ThrowsAsync<PasswordResetException>(
                () => service.VerifyOtpAsync(Email, incorrectOtp));
        }

        await Assert.ThrowsAsync<PasswordResetException>(
            () => service.VerifyOtpAsync(Email, email.LastOtp));
        await Assert.ThrowsAsync<PasswordResetRateLimitException>(
            () => service.ResendOtpAsync(Email));
    }

    [Fact]
    public async Task ResetPasswordAsync_RequiresVerifiedSingleUseToken()
    {
        var users = new FakeUserRepository();
        var email = new FakeEmailService();
        var service = CreateService(users, email);

        await service.RequestOtpAsync(Email);
        await Assert.ThrowsAsync<PasswordResetException>(
            () => service.ResetPasswordAsync("unverified-token", "new-password-123"));
        Assert.True(BCrypt.Net.BCrypt.Verify("old-password-123", users.PasswordHash));

        var resetToken = await service.VerifyOtpAsync(Email, email.LastOtp);
        await service.ResetPasswordAsync(resetToken, "new-password-123");

        Assert.True(BCrypt.Net.BCrypt.Verify("new-password-123", users.PasswordHash));
        await Assert.ThrowsAsync<PasswordResetException>(
            () => service.ResetPasswordAsync(resetToken, "another-password-123"));
    }

    private static PasswordResetService CreateService(
        FakeUserRepository users,
        FakeEmailService email)
    {
        return new PasswordResetService(
            new MemoryCache(new MemoryCacheOptions()),
            email,
            users,
            new PasswordResetSynchronization(),
            new TestConfiguration());
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        private readonly User _user = new()
        {
            Id = Guid.NewGuid(),
            Email = Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("old-password-123")
        };

        public string? PasswordHash => _user.PasswordHash;

        public Task<User?> GetByIdAsync(Guid id)
        {
            return Task.FromResult<User?>(_user.Id == id ? _user : null);
        }

        public Task<User?> GetByEmailAsync(string email)
        {
            return Task.FromResult<User?>(
                string.Equals(_user.Email, email, StringComparison.OrdinalIgnoreCase)
                    ? _user
                    : null);
        }

        public Task AddAsync(User user)
        {
            throw new NotSupportedException();
        }

        public Task<bool> UpdatePasswordHashAsync(Guid userId, string passwordHash)
        {
            if (_user.Id != userId)
            {
                return Task.FromResult(false);
            }

            _user.PasswordHash = passwordHash;
            return Task.FromResult(true);
        }
    }

    private sealed class FakeEmailService : IEmailService
    {
        public string LastOtp { get; private set; } = string.Empty;

        public void EnsureConfigured()
        {
        }

        public Task SendPasswordResetCodeAsync(string email, string otp)
        {
            LastOtp = otp;
            return Task.CompletedTask;
        }
    }

    private sealed class TestConfiguration : IConfiguration
    {
        public string? this[string key]
        {
            get => key == "Jwt:Secret" ? "test-key-with-at-least-32-bytes-long" : null;
            set => throw new NotSupportedException();
        }

        public IEnumerable<IConfigurationSection> GetChildren()
        {
            return Array.Empty<IConfigurationSection>();
        }

        public IChangeToken GetReloadToken()
        {
            throw new NotSupportedException();
        }

        public IConfigurationSection GetSection(string key)
        {
            throw new NotSupportedException();
        }
    }
}
