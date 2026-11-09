import { lazy } from 'react';
import { createBrowserRouter } from 'react-router';
import AccountLayout from '../layouts/AccountLayout';
import AdminLayout from '../layouts/AdminLayout';
import PublicLayout from '../layouts/PublicLayout';
import NotFoundPage from '../pages/public/NotFoundPage';
import { Role } from '../utils/enums';
import ProtectedRoute from './ProtectedRoute';

const HomePage = lazy(() => import('../pages/public/HomePage'));
const BooksPage = lazy(() => import('../pages/public/BooksPage'));
const BookDetailPage = lazy(() => import('../pages/public/BookDetailPage'));
const LoginPage = lazy(() => import('../pages/public/LoginPage'));
const RegisterPage = lazy(() => import('../pages/public/RegisterPage'));
const ForgotPasswordPage = lazy(() => import('../pages/public/ForgotPasswordPage'));
const ResetPasswordPage = lazy(() => import('../pages/public/ResetPasswordPage'));

const ProfilePage = lazy(() => import('../pages/account/ProfilePage'));
const MyLoansPage = lazy(() => import('../pages/account/MyLoansPage'));
const MyHistoryPage = lazy(() => import('../pages/account/MyHistoryPage'));
const MyReservationsPage = lazy(() => import('../pages/account/MyReservationsPage'));
const MyRequestsPage = lazy(() => import('../pages/account/MyRequestsPage'));
const MyFeesPage = lazy(() => import('../pages/account/MyFeesPage'));
const NotificationsPage = lazy(() => import('../pages/account/NotificationsPage'));

const BorrowCounterPage = lazy(() => import('../pages/admin/BorrowCounterPage'));
const ReturnCounterPage = lazy(() => import('../pages/admin/ReturnCounterPage'));
const LoansPage = lazy(() => import('../pages/admin/LoansPage'));
const BorrowRequestsPage = lazy(() => import('../pages/admin/BorrowRequestsPage'));
const ReservationsPage = lazy(() => import('../pages/admin/ReservationsPage'));
const FeesPage = lazy(() => import('../pages/admin/FeesPage'));
const DashboardPage = lazy(() => import('../pages/admin/DashboardPage'));
const BooksAdminPage = lazy(() => import('../pages/admin/BooksAdminPage'));
const BookNewPage = lazy(() => import('../pages/admin/BookNewPage'));
const BookEditPage = lazy(() => import('../pages/admin/BookEditPage'));
const CatalogPage = lazy(() => import('../pages/admin/CatalogPage'));
const ReadersPage = lazy(() => import('../pages/admin/ReadersPage'));
const ReaderDetailPage = lazy(() => import('../pages/admin/ReaderDetailPage'));
const InventoriesPage = lazy(() => import('../pages/admin/InventoriesPage'));
const InventoryDetailPage = lazy(() => import('../pages/admin/InventoryDetailPage'));
const ReportsPage = lazy(() => import('../pages/admin/ReportsPage'));
const UsersPage = lazy(() => import('../pages/admin/UsersPage'));
const SettingsPage = lazy(() => import('../pages/admin/SettingsPage'));

export const router = createBrowserRouter([
  {
    path: 'admin',
    element: <ProtectedRoute roles={[Role.Admin, Role.ThuThu]} />,
    children: [
      {
        element: <AdminLayout />,
        children: [
          { index: true, element: <DashboardPage /> },
          { path: 'circulation/borrow', element: <BorrowCounterPage /> },
          { path: 'circulation/return', element: <ReturnCounterPage /> },
          { path: 'loans', element: <LoansPage /> },
          { path: 'borrow-requests', element: <BorrowRequestsPage /> },
          { path: 'reservations', element: <ReservationsPage /> },
          { path: 'fees', element: <FeesPage /> },
          { path: 'books', element: <BooksAdminPage /> },
          { path: 'books/new', element: <BookNewPage /> },
          { path: 'books/:id', element: <BookEditPage /> },
          { path: 'catalog', element: <CatalogPage /> },
          { path: 'readers', element: <ReadersPage /> },
          { path: 'readers/:id', element: <ReaderDetailPage /> },
          { path: 'inventories', element: <InventoriesPage /> },
          { path: 'inventories/:id', element: <InventoryDetailPage /> },
          { path: 'reports', element: <ReportsPage /> },
          {
            element: <ProtectedRoute roles={[Role.Admin]} />,
            children: [
              { path: 'users', element: <UsersPage /> },
              { path: 'settings', element: <SettingsPage /> },
            ],
          },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
  {
    path: 'account',
    element: <ProtectedRoute roles={[Role.BanDoc]} />,
    children: [
      {
        element: <AccountLayout />,
        children: [
          { index: true, element: <ProfilePage /> },
          { path: 'loans', element: <MyLoansPage /> },
          { path: 'history', element: <MyHistoryPage /> },
          { path: 'reservations', element: <MyReservationsPage /> },
          { path: 'requests', element: <MyRequestsPage /> },
          { path: 'fees', element: <MyFeesPage /> },
          { path: 'notifications', element: <NotificationsPage /> },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
  {
    element: <PublicLayout />,
    children: [
      { index: true, element: <HomePage /> },
      { path: 'books', element: <BooksPage /> },
      { path: 'books/:id', element: <BookDetailPage /> },
      { path: 'login', element: <LoginPage /> },
      { path: 'register', element: <RegisterPage /> },
      { path: 'forgot-password', element: <ForgotPasswordPage /> },
      { path: 'reset-password', element: <ResetPasswordPage /> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
]);
