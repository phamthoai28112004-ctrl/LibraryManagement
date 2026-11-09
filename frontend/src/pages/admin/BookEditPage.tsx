import { LeftOutlined, UploadOutlined } from '@ant-design/icons';
import { useQueryClient } from '@tanstack/react-query';
import { Button, Card, Col, Popconfirm, Row, Space, Tabs, Upload } from 'antd';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router';
import { booksApi } from '../../api/booksApi';
import BookCover from '../../components/BookCover';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import PageSpin from '../../components/PageSpin';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useBook } from '../../hooks/useBooks';
import type { BookDetail } from '../../types/books';
import NotFoundPage from '../public/NotFoundPage';
import BookCopiesTab from './BookCopiesTab';
import BookForm from './BookForm';

function CoverPanel({ book }: { book: BookDetail }) {
  const upload = useAppMutation({
    mutationFn: (file: File) => booksApi.uploadCover(book.maDauSach, file),
    invalidate: [['books']],
    success: 'Đã cập nhật ảnh bìa.',
  });

  return (
    <div style={{ maxWidth: 220 }}>
      <div style={{ overflow: 'hidden', borderRadius: 10 }}>
        <BookCover key={book.anhBia} title={book.tenSach} src={book.anhBia} />
      </div>
      <Upload
        accept="image/jpeg,image/png,image/webp"
        showUploadList={false}
        beforeUpload={(file) => {
          upload.mutate(file);
          return false;
        }}
      >
        <Button icon={<UploadOutlined />} loading={upload.isPending} style={{ marginTop: 12 }} block>
          Tải ảnh bìa
        </Button>
      </Upload>
      <div style={{ marginTop: 6, color: 'var(--app-muted)', fontSize: 12 }}>JPG, PNG hoặc WEBP.</div>
    </div>
  );
}

export default function BookEditPage() {
  const { id } = useParams();
  const bookId = Number(id);
  const validId = Number.isInteger(bookId) && bookId > 0;
  const book = useBook(validId ? bookId : undefined);
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [searchParams, setSearchParams] = useSearchParams();
  const activeTab = searchParams.get('tab') === 'copies' ? 'copies' : 'info';

  const remove = useAppMutation({
    mutationFn: booksApi.remove,
    invalidate: [['authors'], ['categories'], ['publishers'], ['dashboard']],
    success: (data) =>
      data.xoaCung ? 'Đã xóa đầu sách.' : 'Đầu sách đã từng phát sinh giao dịch nên được ẩn khỏi tra cứu (xóa mềm).',
    onSuccess: async () => {
      // Rời trang trước để không tải lại đầu sách vừa xóa (404).
      await navigate('/admin/books', { replace: true });
      void queryClient.invalidateQueries({ queryKey: ['books'] });
    },
  });

  if (!validId) return <NotFoundPage />;
  if (book.isPending) return <PageSpin />;
  if (book.isError) return <ErrorNotice error={book.error} onRetry={() => void book.refetch()} />;

  const data = book.data;

  return (
    <>
      <Link to="/admin/books" style={{ color: 'var(--app-primary)' }}>
        <LeftOutlined /> Danh sách đầu sách
      </Link>
      <div style={{ marginTop: 8 }}>
        <PageHeader
          title={data.tenSach}
          subtitle={
            <>
              {data.soBanSanSang}/{data.tongSoBan} bản sẵn sàng
              {data.soNguoiDangCho > 0 && (
                <>
                  {' · '}
                  <Link to={`/admin/reservations?maDauSach=${data.maDauSach}`} style={{ color: 'var(--app-primary)' }}>
                    {data.soNguoiDangCho} người đang chờ
                  </Link>
                </>
              )}
            </>
          }
          extra={
            <Space wrap>
              <Link to={`/books/${data.maDauSach}`}>
                <Button>Xem trang công khai</Button>
              </Link>
              <Popconfirm
                title="Xóa đầu sách này?"
                description="Sách đã từng được mượn sẽ chỉ bị ẩn khỏi tra cứu."
                okText="Xóa"
                cancelText="Không"
                okButtonProps={{ danger: true }}
                onConfirm={() => remove.mutate(data.maDauSach)}
              >
                <Button danger loading={remove.isPending}>
                  Xóa
                </Button>
              </Popconfirm>
            </Space>
          }
        />
      </div>
      <Tabs
        activeKey={activeTab}
        onChange={(key) => setSearchParams(key === 'copies' ? { tab: 'copies' } : {}, { replace: true })}
        items={[
          {
            key: 'info',
            label: 'Thông tin',
            children: (
              <Card>
                <Row gutter={[24, 24]}>
                  <Col xs={24} md={7}>
                    <CoverPanel book={data} />
                  </Col>
                  <Col xs={24} md={17}>
                    <BookForm key={data.ngayTao + data.tenSach} book={data} />
                  </Col>
                </Row>
              </Card>
            ),
          },
          { key: 'copies', label: 'Bản sao', children: <BookCopiesTab bookId={data.maDauSach} /> },
        ]}
      />
    </>
  );
}
