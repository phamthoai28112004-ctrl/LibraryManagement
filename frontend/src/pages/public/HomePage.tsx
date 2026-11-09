import { Empty, Input } from 'antd';
import { Link, useNavigate } from 'react-router';
import BookCard from '../../components/BookCard';
import ErrorNotice from '../../components/ErrorNotice';
import PageSpin from '../../components/PageSpin';
import { useBookSearch, useTopBooks } from '../../hooks/useBooks';
import { useAllCategories } from '../../hooks/useCatalog';

const SECTION_SIZE = 10;

export default function HomePage() {
  const navigate = useNavigate();
  const newest = useBookSearch({ sort: 'newest', pageSize: SECTION_SIZE });
  const top = useTopBooks(SECTION_SIZE);
  const categories = useAllCategories();

  const onSearch = (keyword: string) => {
    const value = keyword.trim();
    void navigate(value ? `/books?keyword=${encodeURIComponent(value)}` : '/books');
  };

  return (
    <>
      <section className="hero">
        <h1>Tìm cuốn sách bạn cần</h1>
        <p>Tra cứu theo tên sách, tác giả hoặc ISBN và đăng ký mượn trực tuyến.</p>
        <div className="hero__search">
          <Input.Search
            size="large"
            placeholder="Nhập tên sách, tác giả, ISBN..."
            enterButton="Tìm kiếm"
            allowClear
            onSearch={onSearch}
          />
        </div>
        {categories.data && (
          <div className="hero__chips">
            {categories.data.slice(0, 12).map((c) => (
              <Link key={c.maTheLoai} to={`/books?categoryId=${c.maTheLoai}`} className="hero__chip">
                {c.tenTheLoai}
              </Link>
            ))}
          </div>
        )}
      </section>

      <div className="page-container">
        <div className="section-heading">
          <h2>Sách mới</h2>
          <Link to="/books?sort=newest" style={{ color: 'var(--app-primary)' }}>
            Xem tất cả
          </Link>
        </div>
        {newest.isPending && <PageSpin />}
        {newest.isError && <ErrorNotice error={newest.error} onRetry={() => void newest.refetch()} />}
        {newest.data && (
          <div className="book-grid">
            {newest.data.items.map((book) => (
              <BookCard key={book.maDauSach} book={book} />
            ))}
          </div>
        )}

        <div className="section-heading" style={{ marginTop: 32 }}>
          <h2>Được mượn nhiều</h2>
          <Link to="/books?sort=popular" style={{ color: 'var(--app-primary)' }}>
            Xem tất cả
          </Link>
        </div>
        {top.isPending && <PageSpin />}
        {top.isError && <ErrorNotice error={top.error} onRetry={() => void top.refetch()} />}
        {top.data &&
          (top.data.length > 0 ? (
            <div className="book-grid">
              {top.data.map(({ sach, soLuotMuon }) => (
                <BookCard key={sach.maDauSach} book={sach} note={`${soLuotMuon} lượt`} />
              ))}
            </div>
          ) : (
            <Empty description="Chưa có lượt mượn trong 30 ngày gần nhất" />
          ))}
      </div>
    </>
  );
}
