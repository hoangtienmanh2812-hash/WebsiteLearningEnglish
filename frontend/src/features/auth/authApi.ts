import axios from 'axios';

const API_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5219/api/auth';

export type AuthResponse = {
  userId: string;
  email: string;
  fullName: string;
  token: string;
  isAdmin: boolean;
};

export type ResetPasswordVerification = {
  resetToken: string;
};

type ApiError = {
  message?: string;
};

export async function login(email: string, password: string): Promise<AuthResponse> {
  const response = await axios.post<AuthResponse>(`${API_URL}/login`, { email, password });
  return response.data;
}

export async function register(fullName: string, email: string, password: string): Promise<AuthResponse> {
  const response = await axios.post<AuthResponse>(`${API_URL}/register`, { fullName, email, password });
  return response.data;
}

export async function requestPasswordReset(email: string): Promise<void> {
  await axios.post(`${API_URL}/forgot-password`, { email });
}

export async function resendPasswordResetOtp(email: string): Promise<void> {
  await axios.post(`${API_URL}/resend-otp`, { email });
}

export async function verifyPasswordResetOtp(
  email: string,
  otp: string,
): Promise<ResetPasswordVerification> {
  const response = await axios.post<ResetPasswordVerification>(`${API_URL}/verify-otp`, { email, otp });
  return response.data;
}

export async function resetPassword(resetToken: string, newPassword: string): Promise<void> {
  await axios.post(`${API_URL}/reset-password`, { resetToken, newPassword });
}

export function getAuthError(error: unknown): string {
  if (axios.isAxiosError<ApiError>(error)) {
    if (!error.response) {
      return 'Không thể kết nối đến máy chủ. Vui lòng thử lại sau.';
    }

    return error.response.data?.message ?? 'Yêu cầu chưa thể xử lý. Vui lòng thử lại.';
  }

  return 'Đã có lỗi không mong muốn xảy ra. Vui lòng thử lại.';
}
