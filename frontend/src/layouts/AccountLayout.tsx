import {
  BellOutlined,
  BookOutlined,
  ClockCircleOutlined,
  DollarOutlined,
  FormOutlined,
  HistoryOutlined,
  UserOutlined,
} from '@ant-design/icons';
import { Grid, Menu, type MenuProps } from 'antd';
import { Suspense } from 'react';
import { Link, Outlet, useLocation } from 'react-router';
import AppHeader from '../components/AppHeader';
import PageSpin from '../components/PageSpin';

const MENU_ITEMS: MenuProps['items'] = [
  { key: '/account', icon: <UserOutlined />, label: <Link to="/account">Hồ sơ của tôi</Link> },
  { key: '/account/loans', icon: <BookOutlined />, label: <Link to="/account/loans">Sách đang mượn</Link> },
  { key: '/account/history', icon: <HistoryOutlined />, label: <Link to="/account/history">Lịch sử mượn</Link> },
  {
    key: '/account/reservations',
    icon: <ClockCircleOutlined />,
    label: <Link to="/account/reservations">Đặt trước</Link>,
  },
  { key: '/account/requests', icon: <FormOutlined />, label: <Link to="/account/requests">Yêu cầu mượn</Link> },
  { key: '/account/fees', icon: <DollarOutlined />, label: <Link to="/account/fees">Khoản phí</Link> },
  { key: '/account/notifications', icon: <BellOutlined />, label: <Link to="/account/notifications">Thông báo</Link> },
];

export default function AccountLayout() {
  const { pathname } = useLocation();
  const screens = Grid.useBreakpoint();
  const isMobile = screens.lg === false;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', minHeight: '100vh' }}>
      <AppHeader />
      <main className="page-container" style={{ flex: 1 }}>
        <div className="account-shell">
          <nav className="account-shell__nav">
            <Menu mode={isMobile ? 'horizontal' : 'inline'} items={MENU_ITEMS} selectedKeys={[pathname]} />
          </nav>
          <div className="account-shell__content">
            <Suspense fallback={<PageSpin />}>
              <Outlet />
            </Suspense>
          </div>
        </div>
      </main>
    </div>
  );
}
