import { Button, Popconfirm, Space } from 'antd';
import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router';
import { borrowRequestsApi } from '../../api/borrowRequestsApi';
import { reservationsApi } from '../../api/reservationsApi';
import ErrorNotice from '../../components/ErrorNotice';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useAuth } from '../../hooks/useAuth';
import { CIRCULATION_KEYS } from '../../hooks/useCirculation';
import type { BookDetail } from '../../types/books';

/** Đăng ký mượn khi còn sách, đặt trước khi hết. Chỉ bạn đọc và khách thấy nút này. */
export default function BookActions({ book }: { book: BookDetail }) {
  const { isAuthenticated, isReader } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [actionError, setActionError] = useState<unknown>(null);
  const [done, setDone] = useState<'request' | 'reservation' | null>(null);

  const available = book.soBanSanSang > 0;

  const requestBorrow = useAppMutation({
    mutationFn: () => borrowRequestsApi.create(book.maDauSach),
    invalidate: CIRCULATION_KEYS,
    success: 'Đăng ký mượn thành công. Vui lòng đến thư viện nhận sách.',
    onSuccess: () => {
      setActionError(null);
      setDone('request');
    },
    onError: setActionError,
  });

  const reserve = useAppMutation({
    mutationFn: () => reservationsApi.create(book.maDauSach),
    invalidate: CIRCULATION_KEYS,
    success: (data) => `Đặt trước thành công. Bạn ở vị trí số ${data.viTri} trong hàng chờ.`,
    onSuccess: () => {
      setActionError(null);
      setDone('reservation');
    },
    onError: setActionError,
  });

  if (!isAuthenticated) {
    return (
      <Button
        type="primary"
        size="large"
        onClick={() => void navigate('/login', { state: { from: location.pathname } })}
      >
        {available ? 'Đăng ký mượn' : 'Đặt trước'}
      </Button>
    );
  }

  if (!isReader) return null;

  return (
    <>
      <ErrorNotice error={actionError} />
      <Space wrap>
        {available ? (
          <Popconfirm
            title="Đăng ký mượn cuốn sách này?"
            description="Thư viện sẽ giữ một bản cho bạn trong thời gian quy định."
            okText="Đăng ký"
            cancelText="Hủy"
            onConfirm={() => requestBorrow.mutate()}
          >
            <Button type="primary" size="large" loading={requestBorrow.isPending}>
              Đăng ký mượn
            </Button>
          </Popconfirm>
        ) : (
          <Popconfirm
            title="Đặt trước cuốn sách này?"
            description="Bạn sẽ nhận thông báo khi có sách được giữ cho mình."
            okText="Đặt trước"
            cancelText="Hủy"
            onConfirm={() => reserve.mutate()}
          >
            <Button type="primary" size="large" loading={reserve.isPending}>
              Đặt trước
            </Button>
          </Popconfirm>
        )}
        {done === 'request' && (
          <Link to="/account/requests" style={{ color: 'var(--app-primary)' }}>
            Xem yêu cầu mượn của tôi
          </Link>
        )}
        {done === 'reservation' && (
          <Link to="/account/reservations" style={{ color: 'var(--app-primary)' }}>
            Xem danh sách đặt trước
          </Link>
        )}
      </Space>
    </>
  );
}
