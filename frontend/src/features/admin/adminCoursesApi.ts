import axios from 'axios';
import { getAuthToken } from '../auth/authStorage';
import type { Course, CourseDetail, CourseLesson, CourseLevel } from '../courses/types';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5219';

function headers() {
  const token = getAuthToken();
  if (!token) throw new Error('Phiên đăng nhập đã hết hạn.');
  return { Authorization: `Bearer ${token}` };
}

export type CourseRequest = {
  title: string;
  description: string;
  thumbnailUrl: string;
  level: CourseLevel;
  isActive: boolean;
};

export type LessonRequest = {
  title: string;
  description: string;
  videoUrl: string;
  duration: number;
  orderIndex: number;
  isActive: boolean;
};

export async function getAdminCourses(search = '', level = '', isActive?: boolean): Promise<Course[]> {
  const response = await axios.get<Course[]>(`${API_BASE_URL}/api/admin/courses`, {
    headers: headers(),
    params: { search: search || undefined, level: level || undefined, isActive },
  });
  return response.data;
}

export async function getAdminCourse(courseId: number): Promise<CourseDetail> {
  const response = await axios.get<CourseDetail>(`${API_BASE_URL}/api/admin/courses/${courseId}`, {
    headers: headers(),
  });
  return response.data;
}

export async function createCourse(request: CourseRequest): Promise<Course> {
  const response = await axios.post<Course>(`${API_BASE_URL}/api/admin/courses`, request, { headers: headers() });
  return response.data;
}

export async function updateCourse(courseId: number, request: CourseRequest): Promise<Course> {
  const response = await axios.put<Course>(`${API_BASE_URL}/api/admin/courses/${courseId}`, request, { headers: headers() });
  return response.data;
}

export async function setCourseActive(courseId: number, isActive: boolean): Promise<Course> {
  const response = await axios.patch<Course>(`${API_BASE_URL}/api/admin/courses/${courseId}/active`, isActive, {
    headers: headers(),
  });
  return response.data;
}

export async function deleteCourse(courseId: number): Promise<void> {
  await axios.delete(`${API_BASE_URL}/api/admin/courses/${courseId}`, { headers: headers() });
}

export async function getAdminLessons(courseId: number): Promise<CourseLesson[]> {
  const response = await axios.get<CourseLesson[]>(`${API_BASE_URL}/api/admin/courses/${courseId}/lessons`, {
    headers: headers(),
  });
  return response.data;
}

export async function createLesson(courseId: number, request: LessonRequest): Promise<CourseLesson> {
  const response = await axios.post<CourseLesson>(`${API_BASE_URL}/api/admin/courses/${courseId}/lessons`, request, {
    headers: headers(),
  });
  return response.data;
}

export async function updateLesson(courseId: number, lessonId: number, request: LessonRequest): Promise<CourseLesson> {
  const response = await axios.put<CourseLesson>(
    `${API_BASE_URL}/api/admin/courses/${courseId}/lessons/${lessonId}`,
    request,
    { headers: headers() },
  );
  return response.data;
}

export async function setLessonActive(courseId: number, lessonId: number, isActive: boolean): Promise<CourseLesson> {
  const response = await axios.patch<CourseLesson>(
    `${API_BASE_URL}/api/admin/courses/${courseId}/lessons/${lessonId}/active`,
    isActive,
    { headers: headers() },
  );
  return response.data;
}

export async function deleteLesson(courseId: number, lessonId: number): Promise<void> {
  await axios.delete(`${API_BASE_URL}/api/admin/courses/${courseId}/lessons/${lessonId}`, { headers: headers() });
}

export async function updateLessonOrder(courseId: number, lessons: CourseLesson[]): Promise<void> {
  await axios.put(
    `${API_BASE_URL}/api/admin/courses/${courseId}/lessons/order`,
    { lessons: lessons.map((lesson) => ({ id: lesson.id, orderIndex: lesson.orderIndex })) },
    { headers: headers() },
  );
}

export function getAdminCoursesError(error: unknown): string {
  if (axios.isAxiosError<{ message?: string }>(error)) {
    if (!error.response) return 'Không thể kết nối đến máy chủ.';
    if (error.response.status === 401) return 'Phiên đăng nhập đã hết hạn.';
    if (error.response.status === 403) return 'Tài khoản không có quyền quản trị khóa học.';
    return error.response.data?.message ?? 'Yêu cầu chưa thể xử lý.';
  }
  return error instanceof Error ? error.message : 'Đã có lỗi không mong muốn xảy ra.';
}
