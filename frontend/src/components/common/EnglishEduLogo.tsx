import './englishEduLogo.css';

interface EnglishEduLogoProps {
  variant?: 'full' | 'mark';
  className?: string;
}

export default function EnglishEduLogo({
  variant = 'full',
  className,
}: EnglishEduLogoProps) {
  const classes = [
    'english-edu-logo',
    `english-edu-logo--${variant}`,
    className,
  ].filter(Boolean).join(' ');

  return (
    <span
      className={classes}
      role={variant === 'mark' ? 'img' : undefined}
      aria-label={variant === 'mark' ? 'English Edu' : undefined}
    >
      <svg className="english-edu-logo__mark" viewBox="0 0 48 48" aria-hidden="true">
        <rect x="2" y="2" width="44" height="44" rx="13" fill="#294b40" />
        <path
          d="M24 17.5c-4.5-3-8.8-3.8-14-2.8v18.1c5.1-1 9.5-.1 14 3.1V17.5Zm0 0c4.5-3 8.8-3.8 14-2.8v18.1c-5.1-1-9.5-.1-14 3.1V17.5Z"
          fill="#fcfbf1"
          stroke="#e5b53f"
          strokeLinejoin="round"
          strokeWidth="1.7"
        />
        <path d="M24 17.5v18.4" stroke="#e5b53f" strokeWidth="2" />
        <path d="M14 20.5h5m-5 4h5m10-4h5m-5 4h5" stroke="#3f7654" strokeLinecap="round" strokeWidth="1.4" />
        <path d="M32 7.5h6v11l-3-2-3 2v-11Z" fill="#e5b53f" />
      </svg>
      {variant === 'full' && (
        <span className="english-edu-logo__wordmark">
          English <strong>Edu</strong>
        </span>
      )}
    </span>
  );
}
