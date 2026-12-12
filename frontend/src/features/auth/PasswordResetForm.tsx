import { useEffect, useRef, useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { AuthLayout, FieldIcon } from './AuthLayout';
import {
  getAuthError,
  requestPasswordReset,
  resendPasswordResetOtp,
  resetPassword,
  verifyPasswordResetOtp,
} from './authApi';

type ResetLocationState = {
  email?: string;
};

type ResetStep = 'email' | 'otp' | 'password';

export default function PasswordResetForm() {
  const location = useLocation();
  const navigate = useNavigate();
  const locationState = location.state as ResetLocationState | null;
  const [step, setStep] = useState<ResetStep>('email');
  const [email, setEmail] = useState(locationState?.email ?? '');
  const [otp, setOtp] = useState<string[]>(Array(6).fill(''));
  const [resetToken, setResetToken] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isResending, setIsResending] = useState(false);
  const [resendSeconds, setResendSeconds] = useState(0);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const otpInputs = useRef<Array<HTMLInputElement | null>>([]);

  useEffect(() => {
    if (resendSeconds === 0) {
      return undefined;
    }

    const timer = window.setTimeout(() => setResendSeconds((seconds) => seconds - 1), 1000);
    return () => window.clearTimeout(timer);
  }, [resendSeconds]);

  const startResendCooldown = () => setResendSeconds(60);

  const handleRequestCode = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError('');
    setNotice('');
    setIsSubmitting(true);

    try {
      await requestPasswordReset(email.trim());
      setStep('otp');
      setOtp(Array(6).fill(''));
      startResendCooldown();
      setNotice('Nếu email đã đăng ký, mã xác thực sẽ được gửi đến hộp thư của bạn.');
    } catch (requestError: unknown) {
      setError(getAuthError(requestError));
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleOtpChange = (index: number, value: string) => {
    const digits = value.replace(/\D/g, '');
    if (digits.length > 1) {
      const pastedDigits = digits.slice(0, 6).split('');
      setOtp(pastedDigits.concat(Array(6).fill('')).slice(0, 6));
      otpInputs.current[Math.min(pastedDigits.length, 5)]?.focus();
      return;
    }

    setOtp((current) => current.map((digit, position) => position === index ? digits : digit));
    if (digits && index < 5) {
      otpInputs.current[index + 1]?.focus();
    }
  };

  const handleOtpKeyDown = (index: number, event: React.KeyboardEvent<HTMLInputElement>) => {
    if (event.key === 'Backspace' && !otp[index] && index > 0) {
      otpInputs.current[index - 1]?.focus();
    }
  };

  const handleVerifyCode = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError('');
    setNotice('');
    setIsSubmitting(true);

    try {
      const result = await verifyPasswordResetOtp(email.trim(), otp.join(''));
      setResetToken(result.resetToken);
      setStep('password');
    } catch (requestError: unknown) {
      setError(getAuthError(requestError));
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleResendCode = async () => {
    setError('');
    setNotice('');
    setIsResending(true);

    try {
      await resendPasswordResetOtp(email.trim());
      setOtp(Array(6).fill(''));
      startResendCooldown();
      setNotice('Nếu email đã đăng ký, mã xác thực mới sẽ được gửi đến hộp thư của bạn.');
      otpInputs.current[0]?.focus();
    } catch (requestError: unknown) {
      setError(getAuthError(requestError));
    } finally {
      setIsResending(false);
    }
  };

  const handleResetPassword = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError('');
    setNotice('');

    if (newPassword.length < 8) {
      setError('Mật khẩu cần có ít nhất 8 ký tự.');
      return;
    }

    if (newPassword !== confirmPassword) {
      setError('Mật khẩu xác nhận chưa khớp. Vui lòng kiểm tra lại.');
      return;
    }

    setIsSubmitting(true);
    try {
      await resetPassword(resetToken, newPassword);
      navigate('/login', {
        replace: true,
        state: { notice: 'Đổi mật khẩu thành công. Hãy đăng nhập bằng mật khẩu mới.' },
      });
    } catch (requestError: unknown) {
      setError(getAuthError(requestError));
    } finally {
      setIsSubmitting(false);
    }
  };

  const backToLogin = (
    <p className="auth-switch">
      <Link className="auth-link" to="/login">Quay lại đăng nhập</Link>
    </p>
  );

  return (
    <AuthLayout>
      <header>
        <h2 className="auth-heading">
          {step === 'email' && 'Quên mật khẩu?'}
          {step === 'otp' && 'Xác thực email'}
          {step === 'password' && 'Tạo mật khẩu mới'}
        </h2>
        <p className="auth-subheading">
          {step === 'email' && 'Nhập email đã đăng ký để nhận mã xác thực đặt lại mật khẩu.'}
          {step === 'otp' && <>Nhập mã gồm 6 chữ số đã gửi đến <strong>{email}</strong>.</>}
          {step === 'password' && 'Chọn mật khẩu mới có ít nhất 8 ký tự cho tài khoản của bạn.'}
        </p>
      </header>

      {error && <p className="form-message form-message--error" role="alert">{error}</p>}
      {notice && <p className="form-message form-message--info" role="status">{notice}</p>}

      {step === 'email' && (
        <form className="auth-form" onSubmit={handleRequestCode}>
          <div className="form-field">
            <label className="form-label" htmlFor="reset-email">Email</label>
            <div className="input-wrap">
              <FieldIcon name="email" />
              <input
                className="form-input"
                id="reset-email"
                type="email"
                autoComplete="email"
                placeholder="name@example.com"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                required
              />
            </div>
          </div>
          <button className="auth-button" type="submit" disabled={isSubmitting}>
            {isSubmitting && <span className="button-loader" aria-hidden="true" />}
            {isSubmitting ? 'Đang gửi mã...' : 'Gửi mã xác thực'}
          </button>
        </form>
      )}

      {step === 'otp' && (
        <form className="auth-form" onSubmit={handleVerifyCode}>
          <div className="form-field">
            <label className="form-label" htmlFor="reset-otp-0">Mã xác thực</label>
            <div className="otp-inputs" role="group" aria-label="Mã xác thực gồm 6 chữ số">
              {otp.map((digit, index) => (
                <input
                  key={index}
                  ref={(element) => { otpInputs.current[index] = element; }}
                  className="otp-input"
                  id={`reset-otp-${index}`}
                  type="text"
                  inputMode="numeric"
                  autoComplete={index === 0 ? 'one-time-code' : 'off'}
                  aria-label={`Chữ số thứ ${index + 1}`}
                  maxLength={index === 0 ? 6 : 1}
                  value={digit}
                  onChange={(event) => handleOtpChange(index, event.target.value)}
                  onKeyDown={(event) => handleOtpKeyDown(index, event)}
                  onPaste={(event) => {
                    if (index === 0) {
                      event.preventDefault();
                      handleOtpChange(0, event.clipboardData.getData('text'));
                    }
                  }}
                  required
                />
              ))}
            </div>
          </div>
          <button
            className="auth-button"
            type="submit"
            disabled={isSubmitting || isResending || otp.join('').length !== 6}
          >
            {isSubmitting && <span className="button-loader" aria-hidden="true" />}
            {isSubmitting ? 'Đang xác thực...' : 'Xác thực mã'}
          </button>
          <button
            className="auth-link auth-link--button"
            type="button"
            onClick={handleResendCode}
            disabled={resendSeconds > 0 || isResending}
          >
            {isResending
              ? 'Đang gửi lại...'
              : resendSeconds > 0
                ? `Gửi lại mã sau ${resendSeconds} giây`
                : 'Gửi lại mã'}
          </button>
        </form>
      )}

      {step === 'password' && (
        <form className="auth-form" onSubmit={handleResetPassword}>
          <div className="form-field">
            <label className="form-label" htmlFor="reset-new-password">Mật khẩu mới</label>
            <input
              className="form-input"
              id="reset-new-password"
              type="password"
              autoComplete="new-password"
              placeholder="Ít nhất 8 ký tự"
              value={newPassword}
              onChange={(event) => setNewPassword(event.target.value)}
              minLength={8}
              required
            />
          </div>
          <div className="form-field">
            <label className="form-label" htmlFor="reset-confirm-password">Xác nhận mật khẩu</label>
            <input
              className="form-input"
              id="reset-confirm-password"
              type="password"
              autoComplete="new-password"
              placeholder="Nhập lại mật khẩu mới"
              value={confirmPassword}
              onChange={(event) => setConfirmPassword(event.target.value)}
              minLength={8}
              required
            />
          </div>
          <button className="auth-button" type="submit" disabled={isSubmitting}>
            {isSubmitting && <span className="button-loader" aria-hidden="true" />}
            {isSubmitting ? 'Đang cập nhật...' : 'Đổi mật khẩu'}
          </button>
        </form>
      )}

      {backToLogin}
    </AuthLayout>
  );
}
