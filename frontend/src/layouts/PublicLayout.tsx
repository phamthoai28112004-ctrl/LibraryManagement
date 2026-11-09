import { Suspense } from 'react';
import { Outlet } from 'react-router';
import AppHeader from '../components/AppHeader';
import PageSpin from '../components/PageSpin';

export default function PublicLayout() {
  return (
    <div style={{ display: 'flex', flexDirection: 'column', minHeight: '100vh' }}>
      <AppHeader />
      <main style={{ flex: 1 }}>
        <Suspense fallback={<PageSpin />}>
          <Outlet />
        </Suspense>
      </main>
      <footer className="app-footer">Hệ thống quản lý thư viện – Đồ án chuyên ngành</footer>
    </div>
  );
}
