import { BookOutlined, DashboardOutlined, LogoutOutlined, UserOutlined } from '@ant-design/icons';
import { Avatar, Button, Dropdown, type MenuProps } from 'antd';
import { useNavigate } from 'react-router';
import { useAuth } from '../hooks/useAuth';

export default function UserMenu() {
  const { user, isStaff, isReader, logout } = useAuth();
  const navigate = useNavigate();
  if (!user) return null;

  const items: MenuProps['items'] = [
    ...(isReader
      ? [
          { key: '/account', icon: <UserOutlined />, label: 'Tài khoản của tôi' },
          { key: '/account/loans', icon: <BookOutlined />, label: 'Sách đang mượn' },
        ]
      : []),
    ...(isStaff ? [{ key: '/admin', icon: <DashboardOutlined />, label: 'Trang quản trị' }] : []),
    { type: 'divider' as const },
    { key: 'logout', icon: <LogoutOutlined />, danger: true, label: 'Đăng xuất' },
  ];

  const onClick: MenuProps['onClick'] = async ({ key }) => {
    if (key === 'logout') {
      // Rời trang được bảo vệ trước, nếu không ProtectedRoute sẽ chuyển sang /login.
      await navigate('/');
      logout();
    } else {
      await navigate(key);
    }
  };

  return (
    <Dropdown menu={{ items, onClick }} trigger={['click']} placement="bottomRight">
      <Button type="text" style={{ paddingInline: 6 }}>
        <Avatar size="small" icon={<UserOutlined />} style={{ background: 'var(--app-primary)' }} />
        <span className="user-menu__name">{user.hoTen}</span>
      </Button>
    </Dropdown>
  );
}
