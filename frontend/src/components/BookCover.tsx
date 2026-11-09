import { BookOutlined } from '@ant-design/icons';
import { useState } from 'react';

const PALETTES = [
  ['#0f766e', '#134e4a'],
  ['#1d4ed8', '#1e3a8a'],
  ['#7c3aed', '#4c1d95'],
  ['#b45309', '#78350f'],
  ['#be123c', '#881337'],
  ['#0e7490', '#164e63'],
  ['#4d7c0f', '#365314'],
  ['#475569', '#1e293b'],
];

function paletteFor(title: string): string[] {
  let hash = 0;
  for (const char of title) hash = (hash * 31 + char.charCodeAt(0)) | 0;
  return PALETTES[Math.abs(hash) % PALETTES.length];
}

interface BookCoverProps {
  title: string;
  src?: string | null;
}

/** Ảnh bìa; chưa có ảnh (hoặc ảnh lỗi) thì dựng bìa màu kèm tên sách. */
export default function BookCover({ title, src }: BookCoverProps) {
  const [failed, setFailed] = useState(false);

  if (src && !failed) {
    return (
      <div className="book-cover">
        <img src={src} alt={title} loading="lazy" onError={() => setFailed(true)} />
      </div>
    );
  }

  const [from, to] = paletteFor(title);
  return (
    <div className="book-cover">
      <div
        className="book-cover__placeholder"
        style={{ background: `linear-gradient(150deg, ${from}, ${to})` }}
        role="img"
        aria-label={title}
      >
        <span className="book-cover__placeholder-title line-clamp-3">{title}</span>
        <BookOutlined className="book-cover__placeholder-icon" />
      </div>
    </div>
  );
}
