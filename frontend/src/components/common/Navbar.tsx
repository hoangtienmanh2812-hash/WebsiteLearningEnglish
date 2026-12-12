import { NavLink } from 'react-router-dom';
import { getAuthUser, isAdmin } from '../../features/auth/authStorage';
import AppIcon from './AppIcon';
import EnglishEduLogo from './EnglishEduLogo';
import './navbar.css';

export default function Navbar() {
  const user = getAuthUser();
  const displayName = user?.fullName?.trim() || user?.email || 'Người học';
  const initial = displayName.charAt(0).toUpperCase();

  return (
    <header className="navbar-shell">
      <div className="navbar">
        <NavLink className="navbar__brand" to="/dashboard" aria-label="English Edu - Trang chủ">
          <EnglishEduLogo variant="full" />
        </NavLink>

        <nav className="navbar__navigation" aria-label="Điều hướng chính">
          <NavLink className="navbar__link" to="/dashboard" end>
            <AppIcon name="home" className="navbar__link-icon" />
            Trang chủ
          </NavLink>

          <NavLink className="navbar__link" to="/daily-tasks">
            <AppIcon name="calendar" className="navbar__link-icon" />
            Nhiệm vụ hàng ngày
          </NavLink>

          <NavLink className="navbar__link" to="/games">
            <AppIcon name="gamepad" className="navbar__link-icon" />
            Game Center
          </NavLink>

          <NavLink className="navbar__link" to="/leaderboard">
            <AppIcon name="trophy" className="navbar__link-icon" />
            Bảng xếp hạng
          </NavLink>

          <NavLink className="navbar__link" to="/tests">
            <AppIcon name="fileText" className="navbar__link-icon" />
            Bài học & Test
          </NavLink>
          <NavLink className="navbar__link" to="/courses">
            <AppIcon name="bookOpen" className="navbar__link-icon" />
            Khóa học
          </NavLink>
          {isAdmin() && (
            <NavLink className="navbar__link" to="/admin/courses">
              <AppIcon name="clipboardList" className="navbar__link-icon" />
              Quản lý khóa học
            </NavLink>
          )}
          {isAdmin() && (
            <NavLink className="navbar__link" to="/admin/lessons">
              <AppIcon name="bookOpenCheck" className="navbar__link-icon" />
              Quản lý nội dung
            </NavLink>
          )}
          {isAdmin() && (
            <NavLink className="navbar__link" to="/admin/users">
              <AppIcon name="users" className="navbar__link-icon" />
              Quản lý người dùng
            </NavLink>
          )}
          {isAdmin() && (
            <NavLink className="navbar__link" to="/admin/system">
              <AppIcon name="settings" className="navbar__link-icon" />
              Quản lý hệ thống
            </NavLink>
          )}
        </nav>

        <NavLink className="user-menu__trigger" to="/account" aria-label="Quản lý tài khoản cá nhân">
            <span className="user-menu__avatar" aria-hidden="true">{initial}</span>
            <span className="user-menu__details">
              <span className="user-menu__name">{displayName}</span>
              <span className="user-menu__caption">Quản lý tài khoản</span>
            </span>
            <AppIcon name="chevronDown" className="user-menu__chevron" size={16} strokeWidth={2.2} />
        </NavLink>
      </div>
    </header>
  );
}
