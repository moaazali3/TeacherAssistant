
import { describe, it, expect } from 'vitest';
import {
  extractYouTubeVideoId,
  getYouTubeEmbedUrl,
  getGoogleDriveEmbedUrl,
  isPdfUrl,
  parseEmbedType,
  getEmbedInfo,
} from './embed';

describe('YouTube URL validation', () => {
  const videoId = 'dQw4w9WgXcQ';

  it('accepts standard YouTube watch URLs', () => {
    expect(
      extractYouTubeVideoId(`https://www.youtube.com/watch?v=${videoId}`)
    ).toBe(videoId);
  });

  it('accepts youtu.be URLs', () => {
    expect(extractYouTubeVideoId(`https://youtu.be/${videoId}`)).toBe(videoId);
  });

  it('accepts YouTube Shorts URLs', () => {
    expect(
      extractYouTubeVideoId(`https://www.youtube.com/shorts/${videoId}`)
    ).toBe(videoId);
  });

  it('rejects non-YouTube websites containing youtube.com in the path', () => {
    expect(
      extractYouTubeVideoId(`https://evil.com/youtube.com/watch?v=${videoId}`)
    ).toBeNull();
  });

  it('rejects IDs longer than 11 characters', () => {
    expect(
      extractYouTubeVideoId(`https://www.youtube.com/watch?v=${videoId}ABC`)
    ).toBeNull();
  });

  it('accepts a direct 11-character video ID', () => {
    expect(extractYouTubeVideoId(videoId)).toBe(videoId);
  });

  it('accepts uppercase letters in the hostname', () => {
    expect(
      extractYouTubeVideoId(`https://WWW.YouTube.COM/watch?v=${videoId}`)
    ).toBe(videoId);
  });

  it('generates the correct privacy-enhanced embed URL', () => {
    expect(getYouTubeEmbedUrl(videoId)).toBe(
      `https://www.youtube-nocookie.com/embed/${videoId}?rel=0`
    );
  });

  it('detects direct video IDs as YouTube embeds', () => {
    expect(parseEmbedType(videoId)).toBe('youtube');
    expect(getEmbedInfo(videoId).type).toBe('youtube');
  });
});

describe('Google Drive URL validation', () => {
  const fileId = '1BxiMVs0XRA5nFMdKvBdBZjgmUUqptlbs';

  it('accepts Google Drive file URLs', () => {
    expect(
      getGoogleDriveEmbedUrl(
        `https://drive.google.com/file/d/${fileId}/view?usp=sharing`
      )
    ).toBe(`https://drive.google.com/file/d/${fileId}/preview`);
  });

  it('accepts Google Drive open URLs', () => {
    expect(
      getGoogleDriveEmbedUrl(`https://drive.google.com/open?id=${fileId}`)
    ).toBe(`https://drive.google.com/file/d/${fileId}/preview`);
  });

  it('rejects non-Google websites containing drive.google.com in the path', () => {
    expect(
      getGoogleDriveEmbedUrl(
        `https://evil.com/drive.google.com/file/d/${fileId}`
      )
    ).toBeNull();
  });
});

describe('PDF detection', () => {
  it('detects PDF URLs', () => {
    expect(isPdfUrl('https://example.com/handout.pdf')).toBe(true);
    expect(isPdfUrl('https://example.com/handout.pdf?token=123')).toBe(true);
  });

  it('detects PDF from explicit content type', () => {
    expect(isPdfUrl('https://example.com/article', 'Pdf')).toBe(true);
  });
});

describe('Embed type detection', () => {
  it('detects YouTube, Drive, PDF and generic URLs', () => {
    expect(parseEmbedType('https://www.youtube.com/watch?v=dQw4w9WgXcQ')).toBe('youtube');
    expect(parseEmbedType('https://drive.google.com/file/d/12345/view')).toBe('drive');
    expect(parseEmbedType('https://example.com/file.pdf')).toBe('pdf');
    expect(parseEmbedType('https://wikipedia.org')).toBe('generic');
  });
});

describe('Embed information', () => {
  it('returns correct information for a YouTube URL', () => {
    const info = getEmbedInfo('https://www.youtube.com/watch?v=dQw4w9WgXcQ');

    expect(info.type).toBe('youtube');
    expect(info.isValidUrl).toBe(true);
    expect(info.embedUrl).toBe(
      'https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ?rel=0'
    );
  });
});
