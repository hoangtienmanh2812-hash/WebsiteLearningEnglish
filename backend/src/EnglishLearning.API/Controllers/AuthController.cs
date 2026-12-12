using EnglishLearning.Application.Features.Auth.DTOs;
using EnglishLearning.Application.Features.Auth.Interfaces;
using EnglishLearning.Application.Features.Auth;
using Microsoft.AspNetCore.Mvc;

namespace EnglishLearning.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IPasswordResetService _passwordResetService;

        public AuthController(IAuthService authService, IPasswordResetService passwordResetService)
        {
            _authService = authService;
            _passwordResetService = passwordResetService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest request)
        {
            try
            {
                var response = await _authService.RegisterAsync(request);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            try
            {
                var response = await _authService.LoginAsync(request);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
        {
            try
            {
                await _passwordResetService.RequestOtpAsync(request.Email);
                return Ok(new
                {
                    message = "Nếu email đã đăng ký, mã xác thực sẽ được gửi đến hộp thư của bạn."
                });
            }
            catch (PasswordResetRateLimitException)
            {
                return Ok(new
                {
                    message = "Nếu email đã đăng ký, mã xác thực sẽ được gửi đến hộp thư của bạn."
                });
            }
            catch (EmailDeliveryException exception)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    message = exception.Message
                });
            }
        }

        [HttpPost("resend-otp")]
        public async Task<IActionResult> ResendOtp(ForgotPasswordRequest request)
        {
            try
            {
                await _passwordResetService.ResendOtpAsync(request.Email);
                return Ok(new
                {
                    message = "Nếu email đã đăng ký, mã xác thực sẽ được gửi đến hộp thư của bạn."
                });
            }
            catch (PasswordResetRateLimitException)
            {
                return Ok(new
                {
                    message = "Nếu email đã đăng ký, mã xác thực sẽ được gửi đến hộp thư của bạn."
                });
            }
            catch (EmailDeliveryException exception)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    message = exception.Message
                });
            }
        }

        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp(VerifyOtpRequest request)
        {
            try
            {
                var resetToken = await _passwordResetService.VerifyOtpAsync(
                    request.Email,
                    request.Otp);
                return Ok(new { resetToken });
            }
            catch (PasswordResetException exception)
            {
                return BadRequest(new { message = exception.Message });
            }
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
        {
            try
            {
                await _passwordResetService.ResetPasswordAsync(
                    request.ResetToken,
                    request.NewPassword);
                return Ok(new { message = "Mật khẩu đã được cập nhật thành công." });
            }
            catch (PasswordResetException exception)
            {
                return BadRequest(new { message = exception.Message });
            }
        }
    }
}

