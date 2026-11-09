import { BellOutlined } from '@ant-design/icons';
import { Badge, Button, Tooltip } from 'antd';
import { Link } from 'react-router';
import { useAuth } from '../hooks/useAuth';
import { useUnreadNotifications } from '../hooks/useMe';

export default function NotificationBell() {
  const { isReader } = useAuth();
  const unread = useUnreadNotifications(isReader);
  if (!isReader) return null;

  return (
    <Tooltip title="Thông báo">
      <Link to="/account/notifications" aria-label="Thông báo">
        <Badge count={unread.data ?? 0} size="small" overflowCount={99}>
          <Button type="text" shape="circle" icon={<BellOutlined style={{ fontSize: 18 }} />} tabIndex={-1} />
        </Badge>
      </Link>
    </Tooltip>
  );
}
