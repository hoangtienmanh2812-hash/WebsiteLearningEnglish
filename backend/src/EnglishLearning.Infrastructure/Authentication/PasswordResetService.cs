using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EnglishLearning.Application.Features.Auth;
using EnglishLearning.Application.Features.Auth.Interfaces;
using EnglishLearning.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace EnglishLearning.Infrastructure.Authentication
{
    public sealed class PasswordResetService : IPasswordResetService
    {
        private static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
        private const int MaximumFailedAttempts = 5;

        private readonly IMemoryCache _cache;
        private readonly IEmailService _emailService;
        private readonly IUserRepository _userRepository;
        private readonly PasswordResetSynchronization _synchronization;
        private readonly byte[] _otpHashKey;

        public PasswordResetService(
            IMemoryCache cache,
            IEmailService emailService,
            IUserRepository userRepository,
            PasswordResetSynchronization synchronization,
            IConfiguration configuration)
        {
            _cache = cache;
            _emailService = emailService;
            _userRepository = userRepository;
            _synchronization = synchronization;

            var secret = configuration["Jwt:Secret"];
            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException("Cần cấu hình Jwt:Secret để bảo vệ OTP.");
            }

            _otpHashKey = Encoding.UTF8.GetBytes(secret);
        }

        public async Task RequestOtpAsync(string email)
        {
            _emailService.EnsureConfigured();
            var user = await _userRepository.GetByEmailAsync(email.Trim());
            if (user == null)
            {
                return;
            }

            var key = GetStateKey(email);
            var now = DateTimeOffset.UtcNow;
            var otp = CreateOtp();
            var state = CreateState(user.Id, otp, now);

            await _synchronization.ResetLock.WaitAsync();
            try
            {
                lock (_synchronization.CacheLock)
                {
                    EnsureCooldownElapsed(key, now);
                    RemoveResetGrantIfPresent(_cache.Get<ResetState>(key));
                    StoreState(key, state);
                    StoreCooldown(key, state.ResendAvailableAt);
                }
            }
            finally
            {
                _synchronization.ResetLock.Release();
            }

            await SendOtpOrRemoveStateAsync(user.Email, key, state, otp);
        }

        public async Task ResendOtpAsync(string email)
        {
            _emailService.EnsureConfigured();
            var user = await _userRepository.GetByEmailAsync(email.Trim());
            if (user == null)
            {
                return;
            }

            var key = GetStateKey(email);
            var now = DateTimeOffset.UtcNow;
            var otp = CreateOtp();
            var state = CreateState(user.Id, otp, now);

            await _synchronization.ResetLock.WaitAsync();
            try
            {
                lock (_synchronization.CacheLock)
                {
                    EnsureCooldownElapsed(key, now);
                    RemoveResetGrantIfPresent(_cache.Get<ResetState>(key));
                    StoreState(key, state);
                    StoreCooldown(key, state.ResendAvailableAt);
                }
            }
            finally
            {
                _synchronization.ResetLock.Release();
            }

            await SendOtpOrRemoveStateAsync(user.Email, key, state, otp);
        }

        public async Task<string> VerifyOtpAsync(string email, string otp)
        {
            if (otp.Length != 6 || otp.Any(character => character < '0' || character > '9'))
            {
                throw new PasswordResetException("Mã OTP không hợp lệ hoặc đã hết hạn.");
            }

            var key = GetStateKey(email);
            var now = DateTimeOffset.UtcNow;

            await _synchronization.ResetLock.WaitAsync();
            try
            {
                lock (_synchronization.CacheLock)
                {
                    if (!_cache.TryGetValue<ResetState>(key, out var state) ||
                        state == null ||
                        state.IsVerified ||
                        now >= state.OtpExpiresAt)
                    {
                        _cache.Remove(key);
                        throw new PasswordResetException("Mã OTP không hợp lệ hoặc đã hết hạn.");
                    }

                    var suppliedHash = HashOtp(otp);
                    if (!CryptographicOperations.FixedTimeEquals(
                        Convert.FromHexString(state.OtpHash),
                        Convert.FromHexString(suppliedHash)))
                    {
                        var failedAttempts = state.FailedAttempts + 1;
                        if (failedAttempts >= MaximumFailedAttempts)
                        {
                            _cache.Remove(key);
                            throw new PasswordResetException("Mã OTP không hợp lệ hoặc đã hết hạn.");
                        }

                        StoreState(key, state with { FailedAttempts = failedAttempts });
                        throw new PasswordResetException("Mã OTP không hợp lệ hoặc đã hết hạn.");
                    }

                    var resetToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                    var tokenHash = HashResetToken(resetToken);
                    var resetExpiresAt = now.Add(ResetTokenLifetime);
                    var verifiedState = state with
                    {
                        OtpHash = string.Empty,
                        IsVerified = true,
                        ResetTokenHash = tokenHash,
                        ResetTokenExpiresAt = resetExpiresAt
                    };

                    StoreState(key, verifiedState);
                    _cache.Set(
                        GetGrantKey(tokenHash),
                        key,
                        new MemoryCacheEntryOptions { AbsoluteExpiration = resetExpiresAt });

                    return resetToken;
                }
            }
            finally
            {
                _synchronization.ResetLock.Release();
            }
        }

        public async Task ResetPasswordAsync(string resetToken, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(resetToken) || newPassword.Length < 8)
            {
                throw new PasswordResetException("Yêu cầu đặt lại mật khẩu không hợp lệ.");
            }

            await _synchronization.ResetLock.WaitAsync();
            try
            {
                var tokenHash = HashResetToken(resetToken);
                string? stateKey;
                ResetState state;
                lock (_synchronization.CacheLock)
                {
                    if (!_cache.TryGetValue<string>(GetGrantKey(tokenHash), out stateKey) ||
                        stateKey == null ||
                        !_cache.TryGetValue<ResetState>(stateKey, out var cachedState) ||
                        cachedState == null ||
                        !cachedState.IsVerified ||
                        cachedState.ResetTokenExpiresAt <= DateTimeOffset.UtcNow ||
                        cachedState.ResetTokenHash == null ||
                        !CryptographicOperations.FixedTimeEquals(
                            Convert.FromHexString(cachedState.ResetTokenHash),
                            Convert.FromHexString(tokenHash)))
                    {
                        throw new PasswordResetException(
                            "Mã xác thực đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");
                    }

                    state = cachedState;
                }

                var passwordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
                if (!await _userRepository.UpdatePasswordHashAsync(state.UserId, passwordHash))
                {
                    throw new PasswordResetException(
                        "Không thể cập nhật mật khẩu cho tài khoản này.");
                }

                lock (_synchronization.CacheLock)
                {
                    _cache.Remove(GetGrantKey(tokenHash));
                    _cache.Remove(stateKey);
                }
            }
            finally
            {
                _synchronization.ResetLock.Release();
            }
        }

        private void EnsureCooldownElapsed(string key, DateTimeOffset now)
        {
            if (_cache.TryGetValue<DateTimeOffset>(GetCooldownKey(key), out var resendAvailableAt) &&
                resendAvailableAt > now)
            {
                var remaining = (int)Math.Ceiling((resendAvailableAt - now).TotalSeconds);
                throw new PasswordResetRateLimitException(remaining);
            }
        }

        private void StoreCooldown(string key, DateTimeOffset resendAvailableAt)
        {
            _cache.Set(
                GetCooldownKey(key),
                resendAvailableAt,
                new MemoryCacheEntryOptions { AbsoluteExpiration = resendAvailableAt });
        }

        private ResetState CreateState(Guid userId, string otp, DateTimeOffset now)
        {
            return new ResetState(
                userId,
                HashOtp(otp),
                0,
                now.Add(OtpLifetime),
                now.Add(ResendCooldown),
                false,
                null,
                null);
        }

        private void StoreState(string key, ResetState state)
        {
            var expiresAt = state.ResetTokenExpiresAt ?? state.OtpExpiresAt;
            _cache.Set(
                key,
                state,
                new MemoryCacheEntryOptions { AbsoluteExpiration = expiresAt });
        }

        private async Task SendOtpOrRemoveStateAsync(
            string email,
            string key,
            ResetState state,
            string otp)
        {
            try
            {
                await _emailService.SendPasswordResetCodeAsync(email, otp);
            }
            catch (EmailDeliveryException)
            {
                lock (_synchronization.CacheLock)
                {
                    if (_cache.TryGetValue<ResetState>(key, out var current) &&
                        ReferenceEquals(current, state))
                    {
                        _cache.Remove(key);
                    }
                }

                throw;
            }
        }

        private void RemoveResetGrantIfPresent(ResetState? state)
        {
            if (state?.ResetTokenHash != null)
            {
                _cache.Remove(GetGrantKey(state.ResetTokenHash));
            }
        }

        private string HashOtp(string otp)
        {
            var hash = HMACSHA256.HashData(_otpHashKey, Encoding.UTF8.GetBytes(otp));
            return Convert.ToHexString(hash);
        }

        private static string HashResetToken(string resetToken)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(resetToken));
            return Convert.ToHexString(hash);
        }

        private static string CreateOtp()
        {
            return RandomNumberGenerator.GetInt32(0, 1_000_000)
                .ToString("D6", CultureInfo.InvariantCulture);
        }

        private static string NormalizeEmail(string email)
        {
            return email.Trim().ToUpperInvariant();
        }

        private static string GetStateKey(string email)
        {
            return $"password-reset:email:{NormalizeEmail(email)}";
        }

        private static string GetGrantKey(string tokenHash)
        {
            return $"password-reset:grant:{tokenHash}";
        }

        private static string GetCooldownKey(string stateKey)
        {
            return $"password-reset:cooldown:{stateKey}";
        }

        private sealed record ResetState(
            Guid UserId,
            string OtpHash,
            int FailedAttempts,
            DateTimeOffset OtpExpiresAt,
            DateTimeOffset ResendAvailableAt,
            bool IsVerified,
            string? ResetTokenHash,
            DateTimeOffset? ResetTokenExpiresAt);
    }
}
