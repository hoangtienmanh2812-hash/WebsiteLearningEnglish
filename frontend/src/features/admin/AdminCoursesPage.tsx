import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import type { Course, CourseLevel } from '../courses/types';
import { getYouTubeThumbnailUrl } from '../courses/videoThumbnail';
import {
  createCourse,
  deleteCourse,
  getAdminCourses,
  getAdminCoursesError,
  setCourseActive,
  updateCourse,
  type CourseRequest,
} from './adminCoursesApi';
import './adminCourses.css';

const emptyCourse: CourseRequest = {
  title: '',
  description: '',
  thumbnailUrl: '',
  level: 'Beginner',
  isActive: true,
};

export default function AdminCoursesPage() {
  const [courses, setCourses] = useState<Course[]>([]);
  const [search, setSearch] = useState('');
  const [level, setLevel] = useState('');
  const [isActive, setIsActive] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [form, setForm] = useState<CourseRequest>(emptyCourse);

  const load = async () => {
    setLoading(true);
    setError('');
    try {
      setCourses(await getAdminCourses(search, level, isActive === '' ? undefined : isActive === 'true'));
    } catch (caught: unknown) {
      setError(getAdminCoursesError(caught));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
  }, []);

  const openCreate = () => {
    setEditingId(null);
    setForm(emptyCourse);
    setDialogOpen(true);
  };

  const openEdit = (course: Course) => {
    setEditingId(course.id);
    setForm({
      title: course.title,
      description: course.description,
      thumbnailUrl: course.thumbnailUrl,
      level: course.level,
      isActive: course.isActive,
    });
    setDialogOpen(true);
  };

  return (
    <section className="admin-courses" aria-labelledby="admin-courses-title">
      <header className="admin-courses__header">
        <div>
          <p className="admin-courses__eyebrow">QUẢN TRỊ NỘI DUNG</p>
          <h1 id="admin-courses-title">Quản lý khóa học</h1>
        </div>
        <button type="button" className="admin-courses__button" onClick={openCreate}>Thêm khóa học</button>
      </header>

      {notice && <p className="admin-courses__notice" role="status">{notice}</p>}
      {error && <p className="admin-courses__error" role="alert">{error}</p>}

      <div className="admin-courses__toolbar">
        <input
          value={search}
          onChange={(event) => setSearch(event.target.value)}
          placeholder="Tìm theo tên khóa học"
          aria-label="Tìm khóa học"
        />
        <select value={level} onChange={(event) => setLevel(event.target.value)} aria-label="Lọc trình độ">
          <option value="">Tất cả trình độ</option>
          <option value="Beginner">Beginner</option>
          <option value="Intermediate">Intermediate</option>
          <option value="Advanced">Advanced</option>
        </select>
        <select value={isActive} onChange={(event) => setIsActive(event.target.value)} aria-label="Lọc trạng thái">
          <option value="">Tất cả trạng thái</option>
          <option value="true">Đang hoạt động</option>
          <option value="false">Đã tắt</option>
        </select>
        <button type="button" className="admin-courses__button admin-courses__button--secondary" onClick={load}>Tìm kiếm</button>
      </div>

      {loading ? (
        <p>Đang tải khóa học...</p>
      ) : courses.length === 0 ? (
        <div className="admin-courses__empty">Chưa có khóa học phù hợp.</div>
      ) : (
        <div className="admin-courses__grid">
          {courses.map((course) => {
            const thumbnailUrl = getYouTubeThumbnailUrl(course.firstLessonVideoUrl) ?? course.thumbnailUrl;

            return (
              <article className="admin-courses__card" key={course.id}>
                {thumbnailUrl ? (
                  <img src={thumbnailUrl} alt="" className="admin-courses__thumbnail" />
                ) : (
                  <div className="admin-courses__thumbnail admin-courses__thumbnail--empty">English Edu</div>
                )}
                <div className="admin-courses__card-body">
                  <div className="admin-courses__card-title">
                    <h2>{course.title}</h2>
                    <span className={course.isActive ? 'admin-courses__badge--active' : 'admin-courses__badge--off'}>
                      {course.isActive ? 'Đang hoạt động' : 'Đã tắt'}
                    </span>
                  </div>
                  <p>{course.description || 'Chưa có mô tả.'}</p>
                  <strong>{course.level}</strong>
                  <div className="admin-courses__actions">
                    <Link className="admin-courses__text-button" to={`/admin/courses/${course.id}/lessons`}>Nội dung</Link>
                    <button type="button" className="admin-courses__text-button" onClick={() => openEdit(course)}>Sửa</button>
                    <button
                      type="button"
                      className="admin-courses__text-button"
                      onClick={async () => {
                        try {
                          await setCourseActive(course.id, !course.isActive);
                          setNotice(course.isActive ? 'Đã tắt khóa học.' : 'Đã bật khóa học.');
                          await load();
                        } catch (caught: unknown) {
                          setError(getAdminCoursesError(caught));
                        }
                      }}
                    >
                      {course.isActive ? 'Tắt' : 'Bật'}
                    </button>
                    <button
                      type="button"
                      className="admin-courses__text-button admin-courses__text-button--danger"
                      onClick={async () => {
                        if (!window.confirm(`Bạn có chắc muốn xóa khóa học "${course.title}"?`)) return;
                        try {
                          await deleteCourse(course.id);
                          setNotice('Đã xóa khóa học.');
                          await load();
                        } catch (caught: unknown) {
                          setError(getAdminCoursesError(caught));
                        }
                      }}
                    >
                      Xóa
                    </button>
                  </div>
                </div>
              </article>
            );
          })}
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
                  await updateCourse(editingId, form);
                  setNotice('Đã cập nhật khóa học.');
                } else {
                  await createCourse(form);
                  setNotice('Đã thêm khóa học.');
                }
                setDialogOpen(false);
                await load();
              } catch (caught: unknown) {
                setError(getAdminCoursesError(caught));
              }
            }}
          >
            <h2>{editingId ? 'Chỉnh sửa khóa học' : 'Thêm khóa học'}</h2>
            <label>Tên khóa học<input value={form.title} onChange={(event) => setForm({ ...form, title: event.target.value })} required maxLength={255} /></label>
            <label>Mô tả<textarea value={form.description} onChange={(event) => setForm({ ...form, description: event.target.value })} /></label>
            <label>Ảnh đại diện<input value={form.thumbnailUrl} onChange={(event) => setForm({ ...form, thumbnailUrl: event.target.value })} maxLength={500} /></label>
            <label>Trình độ
              <select value={form.level} onChange={(event) => setForm({ ...form, level: event.target.value as CourseLevel })}>
                <option value="Beginner">Beginner</option>
                <option value="Intermediate">Intermediate</option>
                <option value="Advanced">Advanced</option>
              </select>
            </label>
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
