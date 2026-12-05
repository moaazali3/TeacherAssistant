/**
 * ==============================================================================
 * EMBED HELPER UTILITIES
 * ==============================================================================
 * Pure, unit-friendly functions for parsing and transforming lesson content URLs:
 * - YouTube: extract video ID -> embed player URL
 * - Google Drive: extract file ID / convert /view to /preview
 * - PDF: detect PDF URLs for embedded iframe / object viewing
 * - Generic: fallback for external educational links
 * ==============================================================================
 */

export type EmbedType = 'youtube' | 'drive' | 'pdf' | 'generic';

export interface EmbedInfo {
  type: EmbedType;
  originalUrl: string;
  embedUrl: string | null;
  isValidUrl: boolean;
}

export function isValidHttpUrl(urlString: string): boolean {
  if (!urlString || typeof urlString !== 'string') return false;

  try {
    const url = new URL(urlString.trim());
    return url.protocol === 'http:' || url.protocol === 'https:';
  } catch {
    return false;
  }
}

export function extractYouTubeVideoId(url: string): string | null {
  if (!url || typeof url !== 'string') return null;

  const trimmed = url.trim();

  // Support direct YouTube video IDs.
  if (/^[A-Za-z0-9_-]{11}$/.test(trimmed)) {
    return trimmed;
  }

  if (!isValidHttpUrl(trimmed)) return null;

  try {
    const parsed = new URL(trimmed);
    const hostname = parsed.hostname.toLowerCase();

    const isYouTubeHost =
      hostname === 'youtube.com' ||
      hostname.endsWith('.youtube.com');

    const isShortYouTubeHost = hostname === 'youtu.be';

    if (isShortYouTubeHost) {
      const match = parsed.pathname.match(/^\/([A-Za-z0-9_-]{11})\/?$/);
      return match?.[1] ?? null;
    }

    if (!isYouTubeHost) return null;

    let videoId: string | null = null;

    if (parsed.pathname === '/watch') {
      videoId = parsed.searchParams.get('v');
    } else {
      const match = parsed.pathname.match(
        /^\/(?:embed|v|shorts)\/([A-Za-z0-9_-]{11})\/?$/
      );
      videoId = match?.[1] ?? null;
    }

    return videoId && /^[A-Za-z0-9_-]{11}$/.test(videoId)
      ? videoId
      : null;
  } catch {
    return null;
  }
}

export function getYouTubeEmbedUrl(url: string): string | null {
  const videoId = extractYouTubeVideoId(url);

  if (!videoId) return null;

  return `https://www.youtube-nocookie.com/embed/${videoId}?rel=0`;
}

export function getGoogleDriveEmbedUrl(url: string): string | null {
  if (!isValidHttpUrl(url)) return null;

  try {
    const parsed = new URL(url.trim());

    // Accept only the actual Google Drive hostname.
    if (parsed.hostname.toLowerCase() !== 'drive.google.com') {
      return null;
    }

    const filePathMatch = parsed.pathname.match(
      /^\/file\/d\/([A-Za-z0-9_-]+)(?:\/|$)/
    );

    const fileId =
      filePathMatch?.[1] ?? parsed.searchParams.get('id');

    if (!fileId || !/^[A-Za-z0-9_-]+$/.test(fileId)) {
      return null;
    }

    return `https://drive.google.com/file/d/${fileId}/preview`;
  } catch {
    return null;
  }
}

export function isPdfUrl(
  url: string,
  explicitContentType?: string
): boolean {
  if (
    explicitContentType?.toLowerCase() === 'pdf' ||
    explicitContentType === '2'
  ) {
    return true;
  }

  if (!isValidHttpUrl(url)) return false;

  try {
    const parsed = new URL(url.trim());
    return parsed.pathname.toLowerCase().endsWith('.pdf');
  } catch {
    return false;
  }
}

export function parseEmbedType(
  url: string,
  explicitContentType?: string
): EmbedType {
  if (!isValidHttpUrl(url) && !extractYouTubeVideoId(url)) {
    return 'generic';
  }

  if (extractYouTubeVideoId(url)) return 'youtube';
  if (getGoogleDriveEmbedUrl(url)) return 'drive';
  if (isPdfUrl(url, explicitContentType)) return 'pdf';

  return 'generic';
}

export function getEmbedInfo(
  url: string,
  explicitContentType?: string
): EmbedInfo {
  const isValid = isValidHttpUrl(url);

  if (!isValid) {
    // Direct YouTube IDs are supported even though they are not URLs.
    const videoId = extractYouTubeVideoId(url);

    if (videoId) {
      return {
        type: 'youtube',
        originalUrl: url.trim(),
        embedUrl: `https://www.youtube-nocookie.com/embed/${videoId}?rel=0`,
        isValidUrl: true,
      };
    }

    return {
      type: 'generic',
      originalUrl: url,
      embedUrl: null,
      isValidUrl: false,
    };
  }

  const type = parseEmbedType(url, explicitContentType);

  let embedUrl: string | null = null;

  if (type === 'youtube') {
    embedUrl = getYouTubeEmbedUrl(url);
  } else if (type === 'drive') {
    embedUrl = getGoogleDriveEmbedUrl(url);
  } else if (type === 'pdf') {
    embedUrl = url.trim();
  }

  return {
    type,
    originalUrl: url.trim(),
    embedUrl,
    isValidUrl: true,
  };
}

