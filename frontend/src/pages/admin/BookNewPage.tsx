import { LeftOutlined } from '@ant-design/icons';
import { Card } from 'antd';
import { Link, useNavigate } from 'react-router';
import PageHeader from '../../components/PageHeader';
import BookForm from './BookForm';

export default function BookNewPage() {
  const navigate = useNavigate();

  return (
    <>
      <Link to="/admin/books" style={{ color: 'var(--app-primary)' }}>
        <LeftOutlined /> Danh sách đầu sách
      </Link>
      <div style={{ marginTop: 8 }}>
        <PageHeader title="Thêm đầu sách" subtitle="Sau khi lưu, bạn có thể tải ảnh bìa và nhập bản sao." />
      </div>
      <Card style={{ maxWidth: 860 }}>
        <BookForm onSaved={(book) => void navigate(`/admin/books/${book.maDauSach}?tab=copies`, { replace: true })} />
      </Card>
    </>
  );
}
