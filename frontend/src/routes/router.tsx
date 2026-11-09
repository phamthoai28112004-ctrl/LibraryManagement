import { lazy } from 'react';
import { Navigate, createBrowserRouter } from 'react-router';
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

export const router = createBrowserRouter([
  {
    path: 'admin',
    element: <ProtectedRoute roles={[Role.Admin, Role.ThuThu]} />,
    children: [
      {
        element: <AdminLayout />,
        children: [
          { index: true, element: <Navigate to="circulation/borrow" replace /> },
          { path: 'circulation/borrow', element: <BorrowCounterPage /> },
          { path: 'circulation/return', element: <ReturnCounterPage /> },
          { path: 'loans', element: <LoansPage /> },
          { path: 'borrow-requests', element: <BorrowRequestsPage /> },
          { path: 'reservations', element: <ReservationsPage /> },
          { path: 'fees', element: <FeesPage /> },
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
