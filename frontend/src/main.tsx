import { QueryClientProvider } from '@tanstack/react-query';
import { App as AntApp, ConfigProvider } from 'antd';
import viVN from 'antd/locale/vi_VN';
import dayjs from 'dayjs';
import 'dayjs/locale/vi';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { RouterProvider } from 'react-router/dom';
import { queryClient } from './api/queryClient';
import { AuthProvider } from './contexts/AuthContext';
import './index.css';
import { router } from './routes/router';

dayjs.locale('vi');

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ConfigProvider
      locale={viVN}
      theme={{
        token: {
          colorPrimary: '#0f766e',
          // Dải màu antd tự sinh từ teal đậm cho nền chọn quá tối, đặt lại cho dễ đọc.
          colorPrimaryBg: '#e6f4f1',
          colorPrimaryBgHover: '#cdeae4',
          controlItemBgActive: '#e6f4f1',
          controlItemBgActiveHover: '#cdeae4',
          borderRadius: 8,
        },
        components: {
          Progress: { defaultColor: '#0f766e' },
        },
      }}
    >
      <AntApp>
        <QueryClientProvider client={queryClient}>
          <AuthProvider>
            <RouterProvider router={router} />
          </AuthProvider>
        </QueryClientProvider>
      </AntApp>
    </ConfigProvider>
  </StrictMode>,
);
