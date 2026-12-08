import axios from 'axios';
import { getAuthToken } from '../auth/authStorage';
import type { Course, CourseDetail } from './types';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5219';

function authorizationHeaders() {
  const token = getAuthToken();
  if (!token) {
    throw new Error('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.');
  }
  return { Authorization: `Bearer ${token}` };
}

export async function getCourses(search = '', level = ''): Promise<Course[]> {
  const response = await axios.get<Course[]>(`${API_BASE_URL}/api/courses`, {
    headers: authorizationHeaders(),
    params: { search: search || undefined, level: level || undefined },
  });
  return response.data;
}

export async function getCourseDetail(courseId: number): Promise<CourseDetail> {
  const response = await axios.get<CourseDetail>(`${API_BASE_URL}/api/courses/${courseId}`, {
    headers: authorizationHeaders(),
  });
  return response.data;
}

export function getCourseApiError(error: unknown): string {
  if (axios.isAxiosError<{ message?: string }>(error)) {
    if (!error.response) return 'Không thể kết nối đến máy chủ. Vui lòng thử lại.';
    if (error.response.status === 401) return 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.';
    return error.response.data?.message ?? 'Yêu cầu chưa thể xử lý.';
  }
  return error instanceof Error ? error.message : 'Đã có lỗi không mong muốn xảy ra.';
}
