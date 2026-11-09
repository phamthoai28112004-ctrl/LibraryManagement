import { BookOutlined } from '@ant-design/icons';
import { Button, Menu, type MenuProps } from 'antd';
import { Link, useLocation } from 'react-router';
import { useAuth } from '../hooks/useAuth';
import NotificationBell from './NotificationBell';
import UserMenu from './UserMenu';

const NAV_ITEMS: MenuProps['items'] = [
  { key: '/', label: <Link to="/">Trang chủ</Link> },
  { key: '/books', label: <Link to="/books">Tra cứu sách</Link> },
];

export default function AppHeader() {
  const { isAuthenticated } = useAuth();
  const { pathname } = useLocation();
  const selected = pathname.startsWith('/books') ? '/books' : pathname === '/' ? '/' : '';

  return (
    <header className="app-header">
      <div className="app-header__inner">
        <Link to="/" className="app-brand">
          <BookOutlined /> Thư viện
        </Link>
        <Menu mode="horizontal" items={NAV_ITEMS} selectedKeys={[selected]} className="app-header__menu" />
        <div className="app-header__actions">
          {isAuthenticated ? (
            <>
              <NotificationBell />
              <UserMenu />
            </>
          ) : (
            <>
              <Link to="/login">
                <Button type="text">Đăng nhập</Button>
              </Link>
              <Link to="/register">
                <Button type="primary">Đăng ký</Button>
              </Link>
            </>
          )}
        </div>
      </div>
    </header>
  );
}
