import { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import AppIcon from '../../components/common/AppIcon';
import { getCourseApiError, getCourseDetail } from './courseApi';
import type { CourseDetail } from './types';

export default function CourseVideoPage() {
  const { courseId, lessonId } = useParams();
  const courseNumericId = Number(courseId);
  const selectedLessonId = Number(lessonId);
  const navigate = useNavigate();
  const [course, setCourse] = useState<CourseDetail | null>(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    void getCourseDetail(courseNumericId)
      .then(setCourse)
      .catch((caught: unknown) => setError(getCourseApiError(caught)))
      .finally(() => setLoading(false));
  }, [courseNumericId]);

  const selectedIndex = useMemo(
    () => course?.lessons.findIndex((lesson) => lesson.id === selectedLessonId) ?? -1,
    [course, selectedLessonId],
  );
  const selectedLesson = selectedIndex >= 0 ? course?.lessons[selectedIndex] : undefined;

  if (loading) return <section className="courses-page"><p>Đang tải video...</p></section>;
  if (error) return <section className="courses-page"><p className="courses-page__error" role="alert">{error}</p></section>;
  if (!course || !selectedLesson) {
    return <section className="courses-page"><p className="courses-page__error" role="alert">Không tìm thấy bài giảng đang hoạt động.</p></section>;
  }

  const previous = selectedIndex > 0 ? course.lessons[selectedIndex - 1] : undefined;
  const next = selectedIndex >= 0 && selectedIndex < course.lessons.length - 1
    ? course.lessons[selectedIndex + 1]
    : undefined;

  return (
    <section className="courses-page course-video" aria-labelledby="course-video-title">
      <Link className="course-detail__back" to={`/courses/${course.id}`}><AppIcon name="arrowLeft" size={16} /> Quay lại chi tiết khóa học</Link>
      <div className="course-video__layout">
        <div className="course-video__main">
          <VideoPlayer url={selectedLesson.videoUrl} title={selectedLesson.title} />
          <span className="courses-page__level">{course.level}</span>
          <h1 id="course-video-title">{selectedLesson.title}</h1>
          <p>{selectedLesson.description || 'Chưa có mô tả.'}</p>
          <div className="course-video__navigation">
            <button type="button" disabled={!previous} onClick={() => previous && navigate(`/courses/${course.id}/lessons/${previous.id}`)}>
              <AppIcon name="arrowLeft" size={16} /> Video trước
            </button>
            <button type="button" disabled={!next} onClick={() => next && navigate(`/courses/${course.id}/lessons/${next.id}`)}>
              Video tiếp theo <AppIcon name="arrowRight" size={16} />
            </button>
          </div>
        </div>

        <aside className="course-video__playlist" aria-label="Danh sách bài giảng">
          <h2>{course.title}</h2>
          {course.lessons.map((lesson) => (
            <button
              type="button"
              className={lesson.id === selectedLesson.id ? 'course-video__playlist-item--active' : ''}
              key={lesson.id}
              onClick={() => navigate(`/courses/${course.id}/lessons/${lesson.id}`)}
            >
              <span>{lesson.orderIndex}</span>
              <div>
                <strong>{lesson.title}</strong>
                <small>{formatDuration(lesson.duration)}</small>
              </div>
            </button>
          ))}
        </aside>
      </div>
    </section>
  );
}

function VideoPlayer({ url, title }: { url: string; title: string }) {
  const directUrl = url.trim();
  const driveMatch = directUrl.match(/(?:drive\.google\.com\/(?:file\/d\/|open\?id=|uc\?[^#]*id=))([^/?&#]+)/i);
  if (driveMatch?.[1]) {
    return (
      <div className="course-video__embed">
        <iframe
          src={`https://drive.google.com/file/d/${driveMatch[1]}/preview`}
          title={title}
          allow="autoplay; fullscreen"
          allowFullScreen
        />
      </div>
    );
  }

  const youtubeMatch = directUrl.match(/(?:youtube\.com\/(?:watch\?v=|embed\/)|youtu\.be\/)([^?&#]+)/i);
  if (youtubeMatch?.[1]) {
    return (
      <div className="course-video__embed">
        <iframe
          src={`https://www.youtube.com/embed/${youtubeMatch[1]}`}
          title={title}
          allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture"
          allowFullScreen
        />
      </div>
    );
  }

  if (/\.(mp4|webm|ogg)(?:$|[?])/i.test(directUrl)) {
    return <video className="course-video__video" src={directUrl} title={title} controls preload="metadata" />;
  }

  return (
    <div className="course-video__unsupported">
      Định dạng URL này không được nhận diện để phát trực tiếp.
      <a href={directUrl} target="_blank" rel="noreferrer">Mở video trong tab mới</a>
    </div>
  );
}

function formatDuration(duration: number): string {
  const minutes = Math.floor(duration / 60);
  const seconds = duration % 60;
  return `${minutes}:${seconds.toString().padStart(2, '0')}`;
}
