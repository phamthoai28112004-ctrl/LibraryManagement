import { Tag } from 'antd';
import { Link } from 'react-router';
import type { BookListItem } from '../types/books';
import BookCover from './BookCover';

interface BookCardProps {
  book: BookListItem;
  /** Dòng phụ thay cho trạng thái còn sách (vd: số lượt mượn). */
  note?: string;
}

export default function BookCard({ book, note }: BookCardProps) {
  const available = book.soBanSanSang > 0;
  return (
    <Link to={`/books/${book.maDauSach}`} className="book-card">
      <BookCover title={book.tenSach} src={book.anhBia} />
      <div className="book-card__body">
        <div className="book-card__title line-clamp-2" title={book.tenSach}>
          {book.tenSach}
        </div>
        <div className="book-card__author">{book.tacGias.join(', ') || 'Không rõ tác giả'}</div>
        <div className="book-card__footer">
          {note && <Tag color="purple">{note}</Tag>}
          <Tag color={available ? 'green' : 'default'}>
            {available ? `Còn ${book.soBanSanSang}/${book.tongSoBan}` : 'Hết sách'}
          </Tag>
        </div>
      </div>
    </Link>
  );
}
