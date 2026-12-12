import { getYouTubeVideoId } from './videoDuration';

export function getYouTubeThumbnailUrl(videoUrl?: string | null): string | null {
  if (!videoUrl) return null;

  const videoId = getYouTubeVideoId(videoUrl);
  return videoId ? `https://img.youtube.com/vi/${videoId}/hqdefault.jpg` : null;
}
