import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getCourseApiError, getCourses } from './courseApi';
import type { Course, CourseLevel } from './types';
import { getYouTubeThumbnailUrl } from './videoThumbnail';
import './course.css';

export default function CourseListPage() {
  const [courses, setCourses] = useState<Course[]>([]);
  const [search, setSearch] = useState('');
  const [level, setLevel] = useState<CourseLevel | ''>('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = async () => {
    setLoading(true);
    setError('');
    try {
      setCourses(await getCourses(search, level));
    } catch (caught: unknown) {
      setError(getCourseApiError(caught));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
  }, []);

  return (
    <section className="courses-page" aria-labelledby="courses-title">
      <header className="courses-page__header">
        <p className="courses-page__eyebrow">KHÓA HỌC TIẾNG ANH</p>
        <h1 id="courses-title">Khám phá khóa học</h1>
      </header>
      <div className="courses-page__toolbar">
        <input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm khóa học..." aria-label="Tìm khóa học" />
        <select value={level} onChange={(event) => setLevel(event.target.value as CourseLevel | '')} aria-label="Lọc trình độ">
          <option value="">Tất cả trình độ</option>
          <option value="Beginner">Beginner</option>
          <option value="Intermediate">Intermediate</option>
          <option value="Advanced">Advanced</option>
        </select>
        <button type="button" onClick={() => void load()}>Tìm kiếm</button>
      </div>
      {loading ? (
        <p>Đang tải khóa học...</p>
      ) : error ? (
        <p className="courses-page__error" role="alert">{error}</p>
      ) : courses.length === 0 ? (
        <div className="courses-page__empty">Chưa có khóa học đang hoạt động.</div>
      ) : (
        <div className="courses-page__grid">
          {courses.map((course) => {
            const firstVideoThumbnail = getYouTubeThumbnailUrl(course.firstLessonVideoUrl);
            const thumbnailUrl = firstVideoThumbnail ?? course.thumbnailUrl;
            const destination = course.firstLessonId
              ? `/courses/${course.id}/lessons/${course.firstLessonId}`
              : `/courses/${course.id}`;

            return (
              <article className="courses-page__card" key={course.id}>
                <Link className="courses-page__card-link" to={destination}>
                  {thumbnailUrl ? (
                    <img src={thumbnailUrl} alt="" />
                  ) : (
                    <div className="courses-page__thumbnail--empty">English Edu</div>
                  )}
                  <div>
                    <span className="courses-page__level">{course.level}</span>
                    <h2>{course.title}</h2>
                    <p>{course.description || 'Chưa có mô tả.'}</p>
                    <span className="courses-page__card-cta">Xem khóa học</span>
                  </div>
                </Link>
              </article>
            );
          })}
        </div>
      )}
    </section>
  );
}
