import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import AppIcon from '../../components/common/AppIcon';
import { getCourseApiError, getCourseDetail } from './courseApi';
import type { CourseDetail } from './types';

export default function CourseDetailPage() {
  const { courseId } = useParams();
  const id = Number(courseId);
  const [course, setCourse] = useState<CourseDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!Number.isFinite(id)) {
      setError('Khóa học không hợp lệ.');
      setLoading(false);
      return;
    }
    void getCourseDetail(id)
      .then(setCourse)
      .catch((caught: unknown) => setError(getCourseApiError(caught)))
      .finally(() => setLoading(false));
  }, [id]);

  if (loading) return <section className="courses-page"><p>Đang tải khóa học...</p></section>;
  if (error) return <section className="courses-page"><p className="courses-page__error" role="alert">{error}</p></section>;
  if (!course) return null;

  return (
    <section className="courses-page course-detail" aria-labelledby="course-detail-title">
      <Link className="course-detail__back" to="/courses"><AppIcon name="arrowLeft" size={16} /> Danh sách khóa học</Link>
      <header className="course-detail__header">
        {course.thumbnailUrl && <img src={course.thumbnailUrl} alt="" />}
        <div>
          <span className="courses-page__level">{course.level}</span>
          <h1 id="course-detail-title">{course.title}</h1>
          <p>{course.description || 'Chưa có mô tả.'}</p>
        </div>
      </header>

      <h2>Nội dung khóa học</h2>
      {course.lessons.length === 0 ? (
        <div className="courses-page__empty">Khóa học chưa có video đang hoạt động.</div>
      ) : (
        <div className="course-detail__lesson-list">
          {course.lessons.map((lesson) => (
            <Link
              className="course-detail__lesson"
              to={`/courses/${course.id}/lessons/${lesson.id}`}
              key={lesson.id}
            >
              <span className="course-detail__lesson-order">{lesson.orderIndex}</span>
              <div>
                <h3>{lesson.title}</h3>
                <p>{lesson.description || 'Chưa có mô tả.'}</p>
              </div>
              <strong>{formatDuration(lesson.duration)}</strong>
            </Link>
          ))}
        </div>
      )}
    </section>
  );
}

function formatDuration(duration: number): string {
  const minutes = Math.floor(duration / 60);
  const seconds = duration % 60;
  return `${minutes}:${seconds.toString().padStart(2, '0')}`;
}
