import type { ReactNode } from 'react';
import AppIcon, { type AppIconName } from '../../components/common/AppIcon';
import EnglishEduLogo from '../../components/common/EnglishEduLogo';
import './auth.css';

const fieldIcons: Record<'email' | 'lock' | 'user', AppIconName> = {
  email: 'mail',
  lock: 'lock',
  user: 'user',
};

type AuthLayoutProps = {
  children: ReactNode;
};

export function AuthLayout({ children }: AuthLayoutProps) {
  return (
    <main className="auth-page">
      <section className="auth-visual" aria-label="English Edu">
        <div className="auth-visual__copy">
          <EnglishEduLogo variant="full" className="auth-visual__logo" />
          <p>Chinh phục tiếng Anh cùng English Edu</p>
        </div>
      </section>

      <section className="auth-content">
        <div className="auth-card">{children}</div>
      </section>
    </main>
  );
}

export function FieldIcon({ name }: { name: 'email' | 'lock' | 'user' }) {
  return <AppIcon name={fieldIcons[name]} />;
}

export function EyeIcon({ hidden }: { hidden: boolean }) {
  return <AppIcon name={hidden ? 'eyeOff' : 'eye'} />;
}
