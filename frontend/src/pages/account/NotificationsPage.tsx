import { CheckOutlined } from '@ant-design/icons';
import { Badge, Button, Card, Empty, Pagination, Spin } from 'antd';
import { meApi } from '../../api/meApi';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import PageSpin from '../../components/PageSpin';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useMyNotifications } from '../../hooks/useMe';
import { usePaging } from '../../hooks/usePaging';
import type { ThongBao } from '../../types/circulation';
import { formatDateTime } from '../../utils/format';

const NOTIFICATION_KEYS = [['me', 'notifications']];

export default function NotificationsPage() {
  const { page, pageSize, tablePagination } = usePaging();
  const notifications = useMyNotifications({ page, pageSize });

  const markRead = useAppMutation({
    mutationFn: meApi.markNotificationRead,
    invalidate: NOTIFICATION_KEYS,
  });

  const markAll = useAppMutation({
    mutationFn: meApi.markAllNotificationsRead,
    invalidate: NOTIFICATION_KEYS,
    success: 'Đã đánh dấu tất cả là đã đọc.',
  });

  const unread = notifications.data?.soChuaDoc ?? 0;

  const renderItem = (item: ThongBao) => (
    <div
      key={item.maThongBao}
      className={`notification-item${item.daDoc ? '' : ' notification-item--unread'}`}
      role="button"
      tabIndex={0}
      style={{ padding: '12px 16px', borderBottom: '1px solid var(--app-border)' }}
      onClick={() => {
        if (!item.daDoc) markRead.mutate(item.maThongBao);
      }}
      onKeyDown={(e) => {
        if (e.key === 'Enter' && !item.daDoc) markRead.mutate(item.maThongBao);
      }}
    >
      <div style={{ display: 'flex', justifyContent: 'space-between', gap: 12 }}>
        <span style={{ fontWeight: item.daDoc ? 500 : 700 }}>
          {!item.daDoc && <Badge status="processing" style={{ marginRight: 4 }} />}
          {item.tieuDe}
        </span>
        <span style={{ flexShrink: 0, color: 'var(--app-muted)', fontSize: 12 }}>{formatDateTime(item.ngayTao)}</span>
      </div>
      <div style={{ marginTop: 4 }}>{item.noiDung}</div>
    </div>
  );

  const paging = tablePagination(notifications.data?.totalItems);

  return (
    <>
      <PageHeader
        title="Thông báo"
        subtitle={unread > 0 ? `Bạn có ${unread} thông báo chưa đọc. Bấm vào thông báo để đánh dấu đã đọc.` : undefined}
        extra={
          <Button icon={<CheckOutlined />} disabled={unread === 0} loading={markAll.isPending} onClick={() => markAll.mutate()}>
            Đánh dấu tất cả đã đọc
          </Button>
        }
      />
      {notifications.isPending && <PageSpin />}
      {notifications.isError && <ErrorNotice error={notifications.error} onRetry={() => void notifications.refetch()} />}
      {notifications.data && (
        <Spin spinning={notifications.isPlaceholderData}>
          <Card styles={{ body: { padding: 0 } }}>
            {notifications.data.items.length > 0 ? (
              notifications.data.items.map(renderItem)
            ) : (
              <Empty style={{ padding: 32 }} description="Chưa có thông báo nào" />
            )}
          </Card>
          {notifications.data.totalItems > pageSize && (
            <div style={{ display: 'flex', justifyContent: 'flex-end', marginTop: 16 }}>
              <Pagination {...paging} />
            </div>
          )}
        </Spin>
      )}
    </>
  );
}
