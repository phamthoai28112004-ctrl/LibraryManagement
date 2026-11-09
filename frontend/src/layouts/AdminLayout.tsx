import {
  AppstoreOutlined,
  AuditOutlined,
  BarChartOutlined,
  BookOutlined,
  ClockCircleOutlined,
  ContainerOutlined,
  DashboardOutlined,
  DollarOutlined,
  FormOutlined,
  HomeOutlined,
  ImportOutlined,
  MenuOutlined,
  ExportOutlined,
  SettingOutlined,
  TeamOutlined,
  UserOutlined,
} from '@ant-design/icons';
import { Button, Drawer, Grid, Layout, Menu, type MenuProps } from 'antd';
import { Suspense, useMemo, useState } from 'react';
import { Link, Outlet, useLocation } from 'react-router';
import PageSpin from '../components/PageSpin';
import UserMenu from '../components/UserMenu';
import { useAuth } from '../hooks/useAuth';

type Entry = { path: string; icon: React.ReactNode; label: string };

const entry = ({ path, icon, label }: Entry) => ({ key: path, icon, label: <Link to={path}>{label}</Link> });

function buildMenu(isAdmin: boolean): MenuProps['items'] {
  return [
    entry({ path: '/admin', icon: <DashboardOutlined />, label: 'Tổng quan' }),
    {
      type: 'group',
      label: 'Lưu thông',
      children: [
        entry({ path: '/admin/circulation/borrow', icon: <ExportOutlined />, label: 'Quầy mượn' }),
        entry({ path: '/admin/circulation/return', icon: <ImportOutlined />, label: 'Quầy trả' }),
        entry({ path: '/admin/loans', icon: <ContainerOutlined />, label: 'Phiếu mượn' }),
        entry({ path: '/admin/borrow-requests', icon: <FormOutlined />, label: 'Yêu cầu mượn' }),
        entry({ path: '/admin/reservations', icon: <ClockCircleOutlined />, label: 'Đặt trước' }),
        entry({ path: '/admin/fees', icon: <DollarOutlined />, label: 'Khoản phí' }),
      ],
    },
    {
      type: 'group',
      label: 'Tài liệu',
      children: [
        entry({ path: '/admin/books', icon: <BookOutlined />, label: 'Đầu sách' }),
        entry({ path: '/admin/catalog', icon: <AppstoreOutlined />, label: 'Danh mục' }),
        entry({ path: '/admin/inventories', icon: <AuditOutlined />, label: 'Kiểm kê' }),
      ],
    },
    {
      type: 'group',
      label: 'Bạn đọc & báo cáo',
      children: [
        entry({ path: '/admin/readers', icon: <TeamOutlined />, label: 'Bạn đọc' }),
        entry({ path: '/admin/reports', icon: <BarChartOutlined />, label: 'Thống kê' }),
      ],
    },
    ...(isAdmin
      ? [
          {
            type: 'group' as const,
            label: 'Hệ thống',
            children: [
              entry({ path: '/admin/users', icon: <UserOutlined />, label: 'Tài khoản' }),
              entry({ path: '/admin/settings', icon: <SettingOutlined />, label: 'Quy định' }),
            ],
          },
        ]
      : []),
  ];
}

const MENU_PATHS = [
  '/admin/circulation/borrow',
  '/admin/circulation/return',
  '/admin/loans',
  '/admin/borrow-requests',
  '/admin/reservations',
  '/admin/fees',
  '/admin/books',
  '/admin/catalog',
  '/admin/inventories',
  '/admin/readers',
  '/admin/reports',
  '/admin/users',
  '/admin/settings',
];

export default function AdminLayout() {
  const { isAdmin } = useAuth();
  const { pathname } = useLocation();
  const screens = Grid.useBreakpoint();
  const isMobile = screens.lg === false;
  const [drawerOpen, setDrawerOpen] = useState(false);

  const items = useMemo(() => buildMenu(isAdmin), [isAdmin]);
  const selected = MENU_PATHS.find((p) => pathname === p || pathname.startsWith(`${p}/`)) ?? '/admin';

  const brand = (
    <Link to="/admin" className="admin-brand">
      <BookOutlined /> Quản trị thư viện
    </Link>
  );
  const menu = (
    <Menu
      mode="inline"
      items={items}
      selectedKeys={[selected]}
      onClick={() => setDrawerOpen(false)}
      style={{ borderInlineEnd: 'none' }}
    />
  );

  return (
    <Layout style={{ minHeight: '100vh' }}>
      {!isMobile && (
        <Layout.Sider
          width={240}
          theme="light"
          style={{
            position: 'sticky',
            top: 0,
            height: '100vh',
            overflow: 'auto',
            borderInlineEnd: '1px solid var(--app-border)',
          }}
        >
          {brand}
          {menu}
        </Layout.Sider>
      )}
      {isMobile && (
        <Drawer
          placement="left"
          size={260}
          open={drawerOpen}
          onClose={() => setDrawerOpen(false)}
          title={null}
          closable={false}
          styles={{ body: { padding: 0 } }}
        >
          {brand}
          {menu}
        </Drawer>
      )}
      <Layout>
        <header className="admin-header">
          {isMobile && <Button type="text" icon={<MenuOutlined />} onClick={() => setDrawerOpen(true)} aria-label="Mở menu" />}
          <div className="app-header__actions">
            <Link to="/">
              <Button type="text" icon={<HomeOutlined />}>
                Trang bạn đọc
              </Button>
            </Link>
            <UserMenu />
          </div>
        </header>
        <Layout.Content className="admin-content">
          <Suspense fallback={<PageSpin />}>
            <Outlet />
          </Suspense>
        </Layout.Content>
      </Layout>
    </Layout>
  );
}
