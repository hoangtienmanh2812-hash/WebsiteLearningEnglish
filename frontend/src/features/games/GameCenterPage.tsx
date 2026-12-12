import { Link } from 'react-router-dom';
import AppIcon from '../../components/common/AppIcon';
import './games.css';

const games = [
  {
    path: '/wordle',
    icon: 'wordle',
    title: 'Wordle',
    description: 'Đoán từ tiếng Anh bí mật qua các gợi ý màu sắc.',
    label: 'Từ vựng',
  },
  {
    path: '/word-blast',
    icon: 'wordBlast',
    title: 'Word Blast',
    description: 'Ngắm mục tiêu, bắn từ khớp với nghĩa tiếng Việt trước khi hết giờ.',
    label: 'Arcade',
  },
] as const;

export default function GameCenterPage() {
  return (
    <section className="games-center">
      <header className="games-center__heading">
        <p>ENGLISH EDU ARCADE</p>
        <h1>Game Center</h1>
        <span>Chọn một trò chơi để vừa học vừa thử thách bản thân.</span>
      </header>

      <div className="games-center__grid">
        {games.map((game) => (
          <article className="games-center__card" key={game.path}>
            <span className={`games-center__icon games-center__icon--${game.icon}`} aria-hidden="true">
              <AppIcon name={game.icon} size={30} />
            </span>
            <span className="games-center__label">{game.label}</span>
            <h2>{game.title}</h2>
            <p>{game.description}</p>
            <Link to={game.path} className="games-center__play">
              Chơi ngay <AppIcon name="arrowRight" size={18} />
            </Link>
          </article>
        ))}
      </div>
    </section>
  );
}
