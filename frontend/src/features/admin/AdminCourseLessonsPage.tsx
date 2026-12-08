import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import type { CourseDetail, CourseLesson } from '../courses/types';
import { getDirectVideoDuration, getYouTubeDuration, getYouTubeVideoId } from '../courses/videoDuration';
import {
  createLesson,
  deleteLesson,
  getAdminCourse,
  getAdminCoursesError,
  getAdminLessons,
  setLessonActive,
  updateLesson,
  updateLessonOrder,
  type LessonRequest,
} from './adminCoursesApi';

const emptyLesson: LessonRequest = {
  title: '',
  description: '',
  videoUrl: '',
  duration: 0,
  orderIndex: 1,
  isActive: true,
};

export default function AdminCourseLessonsPage() {
  const { courseId } = useParams();
  const id = Number(courseId);
  const [course, setCourse] = useState<CourseDetail | null>(null);
  const [lessons, setLessons] = useState<CourseLesson[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [form, setForm] = useState<LessonRequest>(emptyLesson);
  const [durationLoading, setDurationLoading] = useState(false);
  const [durationError, setDurationError] = useState('');

  const load = async () => {
    if (!Number.isFinite(id)) return;
    setLoading(true);
    setError('');
    try {
      const [courseResult, lessonResult] = await Promise.all([
        getAdminCourse(id),
        getAdminLessons(id),
      ]);
      setCourse(courseResult);
      setLessons(lessonResult);
    } catch (caught: unknown) {
      setError(getAdminCoursesError(caught));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
  }, [id]);

  const openCreate = () => {
    setEditingId(null);
    setForm({ ...emptyLesson, orderIndex: lessons.length + 1 });
    setDurationError('');
    setDialogOpen(true);
  };

  const openEdit = (lesson: CourseLesson) => {
    setEditingId(lesson.id);
    setForm({
      title: lesson.title,
      description: lesson.description,
      videoUrl: lesson.videoUrl,
      duration: lesson.duration,
      orderIndex: lesson.orderIndex,
      isActive: lesson.isActive,
    });
    setDurationError('');
    setDialogOpen(true);
    if (getYouTubeVideoId(lesson.videoUrl)) {
      void detectDurationForUrl(lesson.videoUrl);
    }
  };

  const detectDurationForUrl = async (url: string) => {
    const normalizedUrl = url.trim();
    if (!normalizedUrl) {
      setDurationError('Hãy nhập đường dẫn video trước khi lấy thời lượng.');
      return;
    }

    setDurationLoading(true);
    setDurationError('');
    try {
      const duration = getYouTubeVideoId(normalizedUrl)
        ? await getYouTubeDuration(normalizedUrl)
        : /\.(mp4|webm|ogg)(?:$|[?])/i.test(normalizedUrl)
          ? await getDirectVideoDuration(normalizedUrl)
          : 0;

      if (duration > 0) {
        setForm((current) => ({ ...current, videoUrl: normalizedUrl, duration }));
      } else {
        setDurationError('URL này không hỗ trợ tự lấy thời lượng. Hãy nhập số giây thủ công.');
      }
    } catch (caught: unknown) {
      setDurationError(caught instanceof Error ? caught.message : 'Không thể lấy thời lượng video.');
    } finally {
      setDurationLoading(false);
    }
  };

  const detectDuration = async () => {
    await detectDurationForUrl(form.videoUrl);
  };

  const move = async (index: number, direction: -1 | 1) => {
    const target = index + direction;
    if (target < 0 || target >= lessons.length) return;
    const reordered = [...lessons];
    [reordered[index], reordered[target]] = [reordered[target], reordered[index]];
    reordered.forEach((lesson, lessonIndex) => {
      lesson.orderIndex = lessonIndex + 1;
    });
    setLessons(reordered);
    try {
      await updateLessonOrder(id, reordered);
      setNotice('Đã cập nhật thứ tự video.');
    } catch (caught: unknown) {
      setError(getAdminCoursesError(caught));
      await load();
    }
  };

  if (loading) return <section className="admin-courses"><p>Đang tải nội dung khóa học...</p></section>;

  return (
    <section className="admin-courses" aria-labelledby="course-lessons-title">
      <header className="admin-courses__header">
        <div>
          <p className="admin-courses__eyebrow">NỘI DUNG KHÓA HỌC</p>
          <h1 id="course-lessons-title">{course?.title ?? 'Khóa học'}</h1>
        </div>
        <div className="admin-courses__header-actions">
          <Link className="admin-courses__button admin-courses__button--secondary" to="/admin/courses">Quay lại</Link>
          <button type="button" className="admin-courses__button" onClick={openCreate}>Thêm video</button>
        </div>
      </header>

      {notice && <p className="admin-courses__notice" role="status">{notice}</p>}
      {error && <p className="admin-courses__error" role="alert">{error}</p>}

      {lessons.length === 0 ? (
        <div className="admin-courses__empty">Khóa học chưa có video bài giảng.</div>
      ) : (
        <div className="admin-courses__lesson-list">
          {lessons.map((lesson, index) => (
            <article className="admin-courses__lesson" key={lesson.id}>
              <div className="admin-courses__lesson-order">{lesson.orderIndex}</div>
              <div className="admin-courses__lesson-main">
                <h2>{lesson.title}</h2>
                <p>{lesson.description || 'Chưa có mô tả.'}</p>
                <span>{formatDuration(lesson.duration)} • {lesson.isActive ? 'Đang hoạt động' : 'Đã tắt'}</span>
              </div>
              <div className="admin-courses__actions">
                <button type="button" className="admin-courses__text-button" disabled={index === 0} onClick={() => void move(index, -1)}>Lên</button>
                <button type="button" className="admin-courses__text-button" disabled={index === lessons.length - 1} onClick={() => void move(index, 1)}>Xuống</button>
                <button type="button" className="admin-courses__text-button" onClick={() => openEdit(lesson)}>Sửa</button>
                <button
                  type="button"
                  className="admin-courses__text-button"
                  onClick={async () => {
                    try {
                      await setLessonActive(id, lesson.id, !lesson.isActive);
                      setNotice(lesson.isActive ? 'Đã tắt video.' : 'Đã bật video.');
                      await load();
                    } catch (caught: unknown) {
                      setError(getAdminCoursesError(caught));
                    }
                  }}
                >
                  {lesson.isActive ? 'Tắt' : 'Bật'}
                </button>
                <button
                  type="button"
                  className="admin-courses__text-button admin-courses__text-button--danger"
                  onClick={async () => {
                    if (!window.confirm(`Bạn có chắc muốn xóa video "${lesson.title}"?`)) return;
                    try {
                      await deleteLesson(id, lesson.id);
                      setNotice('Đã xóa video.');
                      await load();
                    } catch (caught: unknown) {
                      setError(getAdminCoursesError(caught));
                    }
                  }}
                >
                  Xóa
                </button>
              </div>
            </article>
          ))}
        </div>
      )}

      {dialogOpen && (
        <div className="admin-courses__dialog-backdrop" role="presentation">
          <form
            className="admin-courses__dialog"
            onSubmit={async (event) => {
              event.preventDefault();
              setError('');
              try {
                if (editingId) {
                  await updateLesson(id, editingId, form);
                  setNotice('Đã cập nhật video.');
                } else {
                  await createLesson(id, form);
                  setNotice('Đã thêm video.');
                }
                setDialogOpen(false);
                await load();
              } catch (caught: unknown) {
                setError(getAdminCoursesError(caught));
              }
            }}
          >
            <h2>{editingId ? 'Chỉnh sửa video' : 'Thêm video'}</h2>
            <label>Tên bài giảng<input value={form.title} onChange={(event) => setForm({ ...form, title: event.target.value })} required maxLength={255} /></label>
            <label>Mô tả<textarea value={form.description} onChange={(event) => setForm({ ...form, description: event.target.value })} /></label>
            <label>
              Đường dẫn video
              <input
                value={form.videoUrl}
                onChange={(event) => setForm({ ...form, videoUrl: event.target.value })}
                onBlur={() => {
                  if (form.videoUrl.trim() && getYouTubeVideoId(form.videoUrl)) {
                    void detectDuration();
                  }
                }}
                required
                maxLength={500}
              />
            </label>
            <label>
              Thời lượng (giây)
              <div className="admin-courses__duration">
                <input type="number" min="0" value={form.duration} onChange={(event) => setForm({ ...form, duration: Number(event.target.value) })} />
                <button type="button" className="admin-courses__duration-button" disabled={durationLoading || !form.videoUrl.trim()} onClick={() => void detectDuration()}>
                  {durationLoading ? 'Đang lấy...' : 'Tự lấy thời lượng'}
                </button>
              </div>
              {durationError && <span className="admin-courses__duration-error">{durationError}</span>}
            </label>
            <label>Thứ tự hiển thị<input type="number" min="1" value={form.orderIndex} onChange={(event) => setForm({ ...form, orderIndex: Number(event.target.value) })} /></label>
            <label className="admin-courses__checkbox"><input type="checkbox" checked={form.isActive} onChange={(event) => setForm({ ...form, isActive: event.target.checked })} />Đang hoạt động</label>
            <div className="admin-courses__dialog-actions">
              <button type="button" className="admin-courses__button admin-courses__button--secondary" onClick={() => setDialogOpen(false)}>Hủy</button>
              <button type="submit" className="admin-courses__button">Lưu</button>
            </div>
          </form>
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
