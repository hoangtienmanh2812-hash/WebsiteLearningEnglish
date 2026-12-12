export type CourseLevel = 'Beginner' | 'Intermediate' | 'Advanced';

export type Course = {
  id: number;
  title: string;
  description: string;
  thumbnailUrl: string;
  firstLessonId?: number | null;
  firstLessonVideoUrl?: string | null;
  level: CourseLevel;
  isActive: boolean;
  createdAt: string;
};

export type CourseLesson = {
  id: number;
  courseId: number;
  title: string;
  description: string;
  videoUrl: string;
  duration: number;
  orderIndex: number;
  isActive: boolean;
};

export type CourseDetail = Course & {
  lessons: CourseLesson[];
};
