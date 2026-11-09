import { LeftOutlined } from '@ant-design/icons';
import { Alert, Button, Card, Col, Descriptions, Row, Space, Tag, Typography } from 'antd';
import { Link, useLocation, useNavigate, useParams } from 'react-router';
import BookCover from '../../components/BookCover';
import ErrorNotice from '../../components/ErrorNotice';
import MoneyText from '../../components/MoneyText';
import PageSpin from '../../components/PageSpin';
import { useAuth } from '../../hooks/useAuth';
import { useBook } from '../../hooks/useBooks';

export default function BookDetailPage() {
  const { id } = useParams();
  const bookId = Number(id);
  const book = useBook(Number.isInteger(bookId) && bookId > 0 ? bookId : undefined);
  const { isAuthenticated, isStaff } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  if (book.isPending) return <PageSpin />;
  if (book.isError) {
    return (
      <div className="page-container">
        <ErrorNotice error={book.error} onRetry={() => void book.refetch()} />
        <Link to="/books">
          <Button icon={<LeftOutlined />}>Quay lại tra cứu</Button>
        </Link>
      </div>
    );
  }

  const data = book.data;
  const available = data.soBanSanSang > 0;
  const goLogin = () => void navigate('/login', { state: { from: location.pathname } });

  return (
    <div className="page-container">
      <Link to="/books" style={{ color: 'var(--app-primary)' }}>
        <LeftOutlined /> Quay lại tra cứu
      </Link>

      <Card style={{ marginTop: 12 }}>
        <Row gutter={[24, 24]}>
          <Col xs={24} sm={9} md={7}>
            <div style={{ maxWidth: 260, margin: '0 auto', overflow: 'hidden', borderRadius: 10 }}>
              <BookCover title={data.tenSach} src={data.anhBia} />
            </div>
          </Col>
          <Col xs={24} sm={15} md={17}>
            <Typography.Title level={3} style={{ marginTop: 0 }}>
              {data.tenSach}
            </Typography.Title>
            <div style={{ marginBottom: 12 }}>
              {data.tacGias.length > 0
                ? data.tacGias.map((a, index) => (
                    <span key={a.maTacGia}>
                      {index > 0 && ', '}
                      <Link to={`/books?authorId=${a.maTacGia}`} style={{ color: 'var(--app-primary)' }}>
                        {a.tenTacGia}
                      </Link>
                    </span>
                  ))
                : 'Không rõ tác giả'}
            </div>

            <Space wrap style={{ marginBottom: 16 }}>
              <Tag color={available ? 'green' : 'red'}>
                {available ? `Còn ${data.soBanSanSang}/${data.tongSoBan} bản sẵn sàng` : 'Đã hết bản sẵn sàng'}
              </Tag>
              {data.soNguoiDangCho > 0 && <Tag color="blue">{data.soNguoiDangCho} người đang chờ</Tag>}
            </Space>

            <Descriptions column={{ xs: 1, md: 2 }} size="small">
              <Descriptions.Item label="Thể loại">
                <Link to={`/books?categoryId=${data.maTheLoai}`} style={{ color: 'var(--app-primary)' }}>
                  {data.tenTheLoai}
                </Link>
              </Descriptions.Item>
              <Descriptions.Item label="Nhà xuất bản">{data.tenNXB ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Năm xuất bản">{data.namXuatBan ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Số trang">{data.soTrang ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Ngôn ngữ">{data.ngonNgu ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="ISBN">{data.isbn ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Giá bìa">
                <MoneyText value={data.giaBia} />
              </Descriptions.Item>
            </Descriptions>

            {!isStaff && (
              <div style={{ marginTop: 20 }}>
                {!isAuthenticated && (
                  <Button type="primary" size="large" onClick={goLogin}>
                    {available ? 'Đăng ký mượn' : 'Đặt trước'}
                  </Button>
                )}
              </div>
            )}
            {isStaff && (
              <Alert
                style={{ marginTop: 20 }}
                type="info"
                showIcon
                title="Bạn đang đăng nhập bằng tài khoản thư viện. Đăng ký mượn và đặt trước chỉ dành cho bạn đọc."
              />
            )}
          </Col>
        </Row>

        {data.moTa && (
          <>
            <Typography.Title level={5} style={{ marginTop: 24 }}>
              Giới thiệu
            </Typography.Title>
            <Typography.Paragraph style={{ whiteSpace: 'pre-line', marginBottom: 0 }}>{data.moTa}</Typography.Paragraph>
          </>
        )}
      </Card>
    </div>
  );
}
