import { Card, Col, Empty, Input, InputNumber, Pagination, Row, Select, Spin, Switch } from 'antd';
import { useSearchParams } from 'react-router';
import BookCard from '../../components/BookCard';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import PageSpin from '../../components/PageSpin';
import { useBookSearch } from '../../hooks/useBooks';
import { useAllAuthors, useAllCategories, useAllPublishers } from '../../hooks/useCatalog';
import type { BookSearchParams, BookSort } from '../../types/books';
import { formatNumber } from '../../utils/format';

const PAGE_SIZE = 20;

const SORT_OPTIONS: { value: BookSort; label: string }[] = [
  { value: 'newest', label: 'Mới nhất' },
  { value: 'title', label: 'Tên sách A–Z' },
  { value: 'popular', label: 'Mượn nhiều' },
];

function toNumber(value: string | null): number | undefined {
  if (!value) return undefined;
  const parsed = Number(value);
  return Number.isInteger(parsed) && parsed > 0 ? parsed : undefined;
}

function toSort(value: string | null): BookSort {
  return SORT_OPTIONS.some((o) => o.value === value) ? (value as BookSort) : 'newest';
}

type FilterPatch = Record<string, string | number | boolean | undefined | null>;

export default function BooksPage() {
  // Bộ lọc nằm trên URL để chia sẻ link và quay lại đúng kết quả.
  const [searchParams, setSearchParams] = useSearchParams();

  const params: BookSearchParams = {
    keyword: searchParams.get('keyword') ?? undefined,
    categoryId: toNumber(searchParams.get('categoryId')),
    authorId: toNumber(searchParams.get('authorId')),
    publisherId: toNumber(searchParams.get('publisherId')),
    year: toNumber(searchParams.get('year')),
    available: searchParams.get('available') === 'true' ? true : undefined,
    sort: toSort(searchParams.get('sort')),
    page: toNumber(searchParams.get('page')) ?? 1,
    pageSize: PAGE_SIZE,
  };

  const books = useBookSearch(params);
  const authors = useAllAuthors();
  const categories = useAllCategories();
  const publishers = useAllPublishers();

  const update = (patch: FilterPatch) =>
    setSearchParams((previous) => {
      const next = new URLSearchParams(previous);
      if (!('page' in patch)) next.delete('page');
      for (const [key, value] of Object.entries(patch)) {
        if (value === undefined || value === null || value === '' || value === false) next.delete(key);
        else next.set(key, String(value));
      }
      return next;
    });

  const applyYear = (raw: string) => {
    const year = Number(raw);
    update({ year: raw && year >= 1000 && year <= 3000 ? year : undefined });
  };

  return (
    <div className="page-container">
      <PageHeader title="Tra cứu sách" subtitle="Lọc theo thể loại, tác giả, nhà xuất bản hoặc năm xuất bản." />

      <Card size="small" style={{ marginBottom: 16 }}>
        <Row gutter={[12, 12]} align="middle">
          <Col xs={24} lg={10}>
            <Input.Search
              key={params.keyword ?? ''}
              defaultValue={params.keyword}
              placeholder="Tên sách, ISBN hoặc tên tác giả"
              allowClear
              onSearch={(value) => update({ keyword: value.trim() })}
            />
          </Col>
          <Col xs={24} sm={12} lg={7}>
            <Select
              style={{ width: '100%' }}
              placeholder="Thể loại"
              allowClear
              showSearch
              optionFilterProp="label"
              loading={categories.isPending}
              value={params.categoryId}
              onChange={(value) => update({ categoryId: value })}
              options={categories.data?.map((c) => ({ value: c.maTheLoai, label: c.tenTheLoai }))}
            />
          </Col>
          <Col xs={24} sm={12} lg={7}>
            <Select
              style={{ width: '100%' }}
              placeholder="Tác giả"
              allowClear
              showSearch
              optionFilterProp="label"
              loading={authors.isPending}
              value={params.authorId}
              onChange={(value) => update({ authorId: value })}
              options={authors.data?.map((a) => ({ value: a.maTacGia, label: a.tenTacGia }))}
            />
          </Col>
          <Col xs={24} sm={12} lg={7}>
            <Select
              style={{ width: '100%' }}
              placeholder="Nhà xuất bản"
              allowClear
              showSearch
              optionFilterProp="label"
              loading={publishers.isPending}
              value={params.publisherId}
              onChange={(value) => update({ publisherId: value })}
              options={publishers.data?.map((p) => ({ value: p.maNXB, label: p.tenNXB }))}
            />
          </Col>
          <Col xs={12} sm={6} lg={4}>
            <InputNumber
              key={params.year ?? 'none'}
              style={{ width: '100%' }}
              placeholder="Năm XB"
              controls={false}
              defaultValue={params.year}
              onPressEnter={(e) => applyYear(e.currentTarget.value)}
              onBlur={(e) => {
                if (e.target.value !== String(params.year ?? '')) applyYear(e.target.value);
              }}
            />
          </Col>
          <Col xs={12} sm={6} lg={6}>
            <Select
              style={{ width: '100%' }}
              value={params.sort}
              onChange={(value) => update({ sort: value })}
              options={SORT_OPTIONS}
              aria-label="Sắp xếp"
            />
          </Col>
          <Col xs={24} sm={12} lg={7}>
            <label style={{ display: 'inline-flex', gap: 8, alignItems: 'center', cursor: 'pointer' }}>
              <Switch checked={params.available === true} onChange={(checked) => update({ available: checked })} />
              Chỉ hiện sách còn bản sẵn sàng
            </label>
          </Col>
        </Row>
      </Card>

      {books.isPending && <PageSpin />}
      {books.isError && <ErrorNotice error={books.error} onRetry={() => void books.refetch()} />}
      {books.data && (
        <Spin spinning={books.isPlaceholderData}>
          <div style={{ marginBottom: 12, color: 'var(--app-muted)' }}>
            Tìm thấy {formatNumber(books.data.totalItems)} đầu sách
          </div>
          {books.data.items.length > 0 ? (
            <div className="book-grid">
              {books.data.items.map((book) => (
                <BookCard key={book.maDauSach} book={book} />
              ))}
            </div>
          ) : (
            <Card>
              <Empty description="Không có sách phù hợp với bộ lọc" />
            </Card>
          )}
          {books.data.totalItems > PAGE_SIZE && (
            <div style={{ display: 'flex', justifyContent: 'center', marginTop: 24 }}>
              <Pagination
                current={params.page}
                pageSize={PAGE_SIZE}
                total={books.data.totalItems}
                showSizeChanger={false}
                onChange={(page) => {
                  update({ page: page === 1 ? undefined : page });
                  window.scrollTo({ top: 0 });
                }}
              />
            </div>
          )}
        </Spin>
      )}
    </div>
  );
}
