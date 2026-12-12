import { useState, useEffect, useRef } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { getAuthToken, getAuthUser } from '../auth/authStorage';
import { SkeletonBlock } from '../../components/common/Skeleton';
import SoundToggle from '../../components/common/SoundToggle';
import AppIcon from '../../components/common/AppIcon';
import { playCorrectSound, playWrongSound } from '../../services/audioService';
import { getAccuracyPercentage, hasPassedAttempt } from '../../services/lessonPassCriteria';
import './Quiz.css';

const INITIAL_HEARTS = 5;

interface Question {
  id: number;
  question: string;
  options: string[];
  correctAnswer: string;
}

type Attachment =
  | { kind: 'text'; content: string }
  | { kind: 'audio' | 'document'; url: string };

export default function QuizPage() {
  const navigate = useNavigate();
  const { id } = useParams(); // Lấy ID bài học từ URL (ví dụ: /quiz/1 thì id = '1')
  const user = getAuthUser();
  
  const [questions, setQuestions] = useState<Question[]>([]);
  const [loading, setLoading] = useState(true);
  const [currentIdx, setCurrentIdx] = useState(0);
  const [selectedOption, setSelectedOption] = useState<string | null>(null);
  const [isSubmitted, setIsSubmitted] = useState(false);
  const [score, setScore] = useState(0);
  const [hearts, setHearts] = useState(INITIAL_HEARTS);
  const [showResult, setShowResult] = useState(false);
  const [attachmentPath, setAttachmentPath] = useState<string | null>(null);
  const [attachment, setAttachment] = useState<Attachment | null>(null);
  const [attachmentLoading, setAttachmentLoading] = useState(false);
  const [attachmentError, setAttachmentError] = useState<string | null>(null);
  const [xpEarned, setXpEarned] = useState(0);
  const [xpError, setXpError] = useState<string | null>(null);
  const feedbackQuestion = useRef<string | null>(null);

  useEffect(() => {
    async function fetchQuestions() {
      try {
        setLoading(true);
        setAttachmentPath(null);
        setAttachment(null);
        setAttachmentLoading(false);
        setAttachmentError(null);
        // Gọi đúng cổng HTTP http://localhost:5219
        const response = await fetch(`http://localhost:5219/api/quiz/${id}?lessonType=lesson`);
        if (!response.ok) {
          throw new Error('Không thể tải dữ liệu câu hỏi từ server');
        }
        const data = await response.json() as {
          questions?: Array<{
            question: string;
            "1": string;
            "2": string;
            "3": string;
            "4": string;
            "correct-ans": string;
          }>;
          file_dinh_kem?: string;
          attachment_error?: string | null;
        };
        if (!Array.isArray(data.questions)) {
          throw new Error('Dữ liệu câu hỏi không đúng định dạng');
        }

        setQuestions(data.questions.map((item, index) => {
          const options = [item["1"], item["2"], item["3"], item["4"]];
          return {
            id: index + 1,
            question: item.question,
            options,
            correctAnswer: options[Number(item["correct-ans"]) - 1] ?? "",
          };
        }));
        setAttachmentPath(
          typeof data.file_dinh_kem === 'string' && data.file_dinh_kem.trim()
            ? `http://localhost:5219/api/quiz/${id}/attachment`
            : null,
        );
        setAttachmentError(data.attachment_error ?? null);
      } catch (error) {
        console.error('Lỗi khi gọi API:', error);
        setAttachmentPath(null);
      } finally {
        setLoading(false);
      }
    }

    fetchQuestions();
  }, [id]);

  useEffect(() => {
    if (!attachmentPath) {
      return;
    }

    const path = attachmentPath;
    const controller = new AbortController();
    let objectUrl: string | null = null;

    async function fetchAttachment() {
      try {
        setAttachmentLoading(true);
        setAttachment(null);
        setAttachmentError(null);

        const response = await fetch(path, { signal: controller.signal });
        if (!response.ok) {
          throw new Error('Không thể tải file đọc/nghe đính kèm.');
        }

        const contentType = response.headers.get('content-type')?.split(';')[0].trim().toLowerCase() ?? '';
        if (contentType.startsWith('audio/')) {
          objectUrl = URL.createObjectURL(await response.blob());
          setAttachment({ kind: 'audio', url: objectUrl });
        } else if (contentType === 'application/pdf') {
          objectUrl = URL.createObjectURL(await response.blob());
          setAttachment({ kind: 'document', url: objectUrl });
        } else if (contentType.startsWith('text/')) {
          setAttachment({ kind: 'text', content: await response.text() });
        } else {
          throw new Error(`Định dạng file chưa được hỗ trợ để hiển thị (${contentType || 'không xác định'}).`);
        }
      } catch (error) {
        if (error instanceof Error && error.name !== 'AbortError') {
          setAttachmentError(error.message);
          console.error('Lỗi khi tải file đính kèm:', error);
        }
      } finally {
        if (!controller.signal.aborted) {
          setAttachmentLoading(false);
        }
      }
    }

    fetchAttachment();

    return () => {
      controller.abort();
      if (objectUrl) {
        URL.revokeObjectURL(objectUrl);
      }
    };
  }, [attachmentPath]);

  // Hàm gọi API báo hoàn thành bài học khi user bấm kết thúc
  const markLessonAsCompleted = async (correctAnswers: number, totalQuestions: number) => {
    if (!user?.id || !id) return;
    if (!hasPassedAttempt(correctAnswers, totalQuestions)) return;
    const token = getAuthToken();
    if (!token) {
      setXpError('Đăng nhập lại để nhận EXP hoàn thành bài học.');
      return;
    }

    try {
      const response = await fetch('http://localhost:5219/api/progress/complete', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          Authorization: `Bearer ${token}`,
        },
        body: JSON.stringify({
          userId: user.id,
          lessonId: Number(id), // Gửi đúng số thứ tự bài học hiện tại lên để mở khóa bài tiếp theo
          correctAnswers,
          totalQuestions,
        }),
      });
      if (!response.ok) {
        throw new Error('Không thể ghi nhận EXP hoàn thành bài học.');
      }
      const result = await response.json() as { xpReward?: number };
      setXpEarned((previous) => previous + (result.xpReward ?? 0));
    } catch (err) {
      console.error('Lỗi cập nhật tiến độ:', err);
      setXpError(err instanceof Error ? err.message : 'Không thể ghi nhận EXP hoàn thành bài học.');
    }
  };

  const submitCorrectAnswerForXp = async (questionIndex: number, answerIndex: number) => {
    const token = getAuthToken();
    if (!user?.id || !token || !id) {
      setXpError('Đăng nhập lại để nhận EXP cho câu trả lời đúng.');
      return;
    }

    try {
      const response = await fetch(`http://localhost:5219/api/quiz/${id}/answers/${questionIndex}`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          Authorization: `Bearer ${token}`,
        },
        body: JSON.stringify({ answer: String(answerIndex + 1) }),
      });
      if (!response.ok) {
        throw new Error('Không thể xác minh EXP cho câu trả lời.');
      }
      const result = await response.json() as { awarded: boolean; xpReward: number };
      if (result.awarded) {
        setXpEarned((previous) => previous + result.xpReward);
      }
    } catch (err) {
      console.error('Lỗi xác minh câu trả lời:', err);
      setXpError(err instanceof Error ? err.message : 'Không thể xác minh EXP cho câu trả lời.');
    }
  };

  if (loading) {
    return (
      <div className="quiz-layout quiz-skeleton" role="status" aria-label="Đang tải câu hỏi">
        <header className="quiz-header">
          <SkeletonBlock className="quiz-skeleton__close" height="40px" width="40px" />
          <SkeletonBlock className="quiz-skeleton__progress" height="16px" width="100%" />
          <SkeletonBlock className="skeleton-block--pill" height="22px" width="55px" />
        </header>
        <main className="quiz-content quiz-skeleton__content">
          <SkeletonBlock height="13px" width="140px" />
          <SkeletonBlock height="32px" width="85%" />
          <div className="quiz-skeleton__options">
            {[0, 1, 2, 3].map((item) => (
              <SkeletonBlock height="64px" width="100%" key={item} />
            ))}
          </div>
        </main>
        <footer className="quiz-footer">
          <div className="footer-content quiz-skeleton__footer">
            <SkeletonBlock height="22px" width="120px" />
            <SkeletonBlock height="50px" width="160px" />
          </div>
        </footer>
      </div>
    );
  }

  if (questions.length === 0) {
    return (
      <div className="quiz-layout" style={{ justifyContent: 'center', alignItems: 'center', textAlign: 'center' }}>
        <h2>Chưa có câu hỏi nào cho bài học này!</h2>
        <button className="action-btn" style={{ marginTop: '20px' }} onClick={() => navigate('/dashboard')}>
          Quay lại lộ trình
        </button>
      </div>
    );
  }

  const currentQuestion = questions[currentIdx];
  const progressPercent = (currentIdx / questions.length) * 100;

  const handleCheck = async () => {
    if (isSubmitted || !selectedOption) {
      return;
    }

    const questionKey = `${id}:${currentIdx}`;
    if (feedbackQuestion.current !== questionKey) {
      feedbackQuestion.current = questionKey;
      if (selectedOption === currentQuestion.correctAnswer) {
        playCorrectSound();
      } else {
        playWrongSound();
      }
    }

    setIsSubmitted(true);
    if (selectedOption === currentQuestion.correctAnswer) {
      setScore(score + 1);
      await submitCorrectAnswerForXp(
        currentIdx,
        currentQuestion.options.indexOf(selectedOption),
      );
    } else {
      setHearts((previous) => Math.max(0, previous - 1));
    }
  };

  const handleNext = async () => {
    if (currentIdx < questions.length - 1) {
      setCurrentIdx(currentIdx + 1);
      setSelectedOption(null);
      setIsSubmitted(false);
    } else {
      if (hasPassedAttempt(score, questions.length)) {
        await markLessonAsCompleted(score, questions.length);
      }
      setShowResult(true);
    }
  };

  const handleRetry = () => {
    setCurrentIdx(0);
    setSelectedOption(null);
    setIsSubmitted(false);
    setScore(0);
    setHearts(INITIAL_HEARTS);
    setShowResult(false);
    setXpEarned(0);
    setXpError(null);
    feedbackQuestion.current = null;
  };

  if (showResult) {
    const hasPassed = hasPassedAttempt(score, questions.length);
    const wrongAnswers = questions.length - score;
    const accuracy = getAccuracyPercentage(score, questions.length);

    return (
      <div className="quiz-layout">
        <main className="quiz-result">
          <div className="result-icon">
            <AppIcon
              name={hasPassed ? 'trophy' : 'rotateCcw'}
              size={64}
              className={hasPassed ? 'result-icon__success' : 'result-icon__retry'}
            />
          </div>
          <h2 className={`result-title${hasPassed ? '' : ' result-title--failed'}`}>
            {hasPassed ? 'Hoàn thành bài học!' : 'Chưa đạt yêu cầu'}
          </h2>
          <p className="result-stats">
            Số câu đúng: <strong>{score}/{questions.length}</strong>
          </p>
          <p className="result-stats">
            Số câu sai: <strong>{wrongAnswers}</strong>
          </p>
          <p className="result-stats">
            Tỷ lệ chính xác: <strong>{accuracy}%</strong>
          </p>
          <p className="result-stats">EXP nhận được trong lượt này: <strong>{xpEarned}</strong></p>
          {xpError && <p role="alert">{xpError}</p>}
          <div className="result-actions">
            {!hasPassed && (
              <button className="action-btn" onClick={handleRetry}>
                Làm lại bài
              </button>
            )}
            <button className="action-btn" onClick={() => navigate('/dashboard')}>
              Quay lại lộ trình
            </button>
          </div>
        </main>
      </div>
    );
  }

  return (
    <div className="quiz-layout">
      <header className="quiz-header">
        <button
          className="close-btn"
          onClick={() => navigate('/dashboard')}
          title="Thoát"
          aria-label="Thoát khỏi bài học"
        >
          <AppIcon name="x" size={22} />
        </button>
        <div className="progress-bar">
          <div className="progress-fill" style={{ width: `${progressPercent}%` }}></div>
        </div>
        <div className="heart-count" aria-label={`Còn ${hearts} lượt trả lời sai`}>
          <AppIcon name="heart" size={19} /> {hearts}
        </div>
        <SoundToggle />
      </header>

      <main className="quiz-content">
        {(attachmentPath || attachmentLoading || attachmentError) && (
          <section className="quiz-attachment" aria-label="Tài liệu bài học">
            <h3 className="attachment-title">
              {attachment?.kind === 'audio' ? 'Bài nghe' : 'Bài đọc'}
            </h3>
            {attachmentLoading && (
              <div className="quiz-skeleton__attachment" role="status" aria-label="Đang tải tài liệu">
                <SkeletonBlock height="16px" width="55%" />
                <SkeletonBlock height="16px" width="82%" />
                <SkeletonBlock height="16px" width="68%" />
              </div>
            )}
            {attachmentError && <p className="attachment-error">{attachmentError}</p>}
            {attachment?.kind === 'text' && (
              <div className="reading-passage">{attachment.content}</div>
            )}
            {attachment?.kind === 'audio' && (
              <audio className="listening-audio" controls preload="metadata" src={attachment.url}>
                Trình duyệt của bạn không hỗ trợ phát âm thanh.
              </audio>
            )}
            {attachment?.kind === 'document' && (
              <iframe className="reading-document" title="Tài liệu bài đọc" src={attachment.url} />
            )}
          </section>
        )}
        <h2 className="question-title">{currentQuestion.question}</h2>
        
        <div className="options-grid">
          {currentQuestion.options.map((option, index) => {
            const isSelected = selectedOption === option;
            const isCorrect = isSubmitted && option === currentQuestion.correctAnswer;
            const isWrong = isSubmitted && isSelected && option !== currentQuestion.correctAnswer;

            let optionClass = "option-btn";
            if (isSelected) optionClass += " selected";
            if (isCorrect) optionClass += " correct";
            if (isWrong) optionClass += " wrong";

            return (
              <button 
                key={index} 
                className={optionClass}
                onClick={() => !isSubmitted && setSelectedOption(option)}
                disabled={isSubmitted}
              >
                {option}
              </button>
            );
          })}
        </div>
      </main>

      <footer className={`quiz-footer ${isSubmitted ? (selectedOption === currentQuestion.correctAnswer ? 'footer-correct' : 'footer-wrong') : ''}`}>
        <div className="footer-content">
          {isSubmitted ? (
            <div className="result-message">
              {selectedOption === currentQuestion.correctAnswer ? (
                <>
                  <AppIcon name="partyPopper" size={23} />
                  <span>Tuyệt vời! Bạn đã chọn đúng.</span>
                </>
              ) : (
                <>
                  <AppIcon name="circleX" size={23} />
                  <span>Sai rồi. Đáp án đúng là: {currentQuestion.correctAnswer}</span>
                </>
              )}
            </div>
          ) : (
            <div></div> 
          )}
          
          <button 
            className="action-btn" 
            onClick={isSubmitted ? handleNext : handleCheck}
            disabled={!selectedOption && !isSubmitted}
          >
            {isSubmitted ? 'Tiếp tục' : 'Kiểm tra'}
          </button>
        </div>
      </footer>
    </div>
  );
}
