type YouTubePlayer = {
  getDuration: () => number;
  destroy: () => void;
};

type YouTubeApi = {
  Player: new (
    element: HTMLElement,
    options: {
      videoId: string;
      playerVars?: Record<string, number>;
      events?: {
        onReady?: (event: { target: YouTubePlayer }) => void;
        onError?: () => void;
      };
    },
  ) => YouTubePlayer;
};

declare global {
  interface Window {
    YT?: YouTubeApi;
    onYouTubeIframeAPIReady?: () => void;
  }
}

export function getYouTubeVideoId(url: string): string | null {
  const match = url.trim().match(
    /(?:youtube\.com\/(?:watch\?v=|embed\/)|youtu\.be\/)([^?&#/]+)/i,
  );
  return match?.[1] ?? null;
}

function loadYouTubeIframeApi(): Promise<YouTubeApi> {
  if (window.YT) {
    return Promise.resolve(window.YT);
  }

  return new Promise((resolve, reject) => {
    const existing = document.querySelector<HTMLScriptElement>('script[src="https://www.youtube.com/iframe_api"]');
    if (!existing) {
      const script = document.createElement('script');
      script.src = 'https://www.youtube.com/iframe_api';
      script.onerror = () => reject(new Error('Không thể tải YouTube IFrame API.'));
      document.head.appendChild(script);
    }

    const previousCallback = window.onYouTubeIframeAPIReady;
    window.onYouTubeIframeAPIReady = () => {
      previousCallback?.();
      if (window.YT) {
        resolve(window.YT);
      } else {
        reject(new Error('YouTube IFrame API chưa sẵn sàng.'));
      }
    };
  });
}

export async function getDirectVideoDuration(url: string): Promise<number> {
  return new Promise((resolve, reject) => {
    const video = document.createElement('video');
    video.preload = 'metadata';
    video.src = url;

    const cleanup = () => {
      video.onloadedmetadata = null;
      video.onerror = null;
      video.removeAttribute('src');
      video.load();
    };

    video.onloadedmetadata = () => {
      const duration = Number.isFinite(video.duration) ? Math.round(video.duration) : 0;
      cleanup();
      duration > 0
        ? resolve(duration)
        : reject(new Error('Không đọc được thời lượng video.'));
    };
    video.onerror = () => {
      cleanup();
      reject(new Error('Không thể đọc metadata video từ đường dẫn này.'));
    };
  });
}

export async function getYouTubeDuration(url: string): Promise<number> {
  const videoId = getYouTubeVideoId(url);
  if (!videoId) {
    throw new Error('Đường dẫn YouTube không hợp lệ.');
  }

  const api = await loadYouTubeIframeApi();
  return new Promise((resolve, reject) => {
    const host = document.createElement('div');
    host.style.cssText = 'position:absolute;width:1px;height:1px;overflow:hidden';
    document.body.appendChild(host);
    let settled = false;

    const finish = (duration?: number, error?: Error) => {
      if (settled) return;
      settled = true;
      window.clearTimeout(timeoutId);
      player?.destroy();
      host.remove();
      if (duration && duration > 0) resolve(Math.round(duration));
      else reject(error ?? new Error('Không đọc được thời lượng YouTube.'));
    };

    let timeoutId = window.setTimeout(
      () => finish(undefined, new Error('Hết thời gian đọc thời lượng YouTube.')),
      12000,
    );
    let player: YouTubePlayer | undefined;

    try {
      player = new api.Player(host, {
        videoId,
        playerVars: { autoplay: 0, controls: 0 },
        events: {
          onReady: (event) => {
            const duration = event.target.getDuration();
            finish(duration);
          },
          onError: () => finish(undefined, new Error('YouTube không cho phép đọc video này.')),
        },
      });
    } catch {
      finish(undefined, new Error('Không thể khởi tạo YouTube IFrame Player.'));
    }
  });
}
