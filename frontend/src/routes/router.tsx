import { lazy } from 'react';
import { createBrowserRouter } from 'react-router';
import PublicLayout from '../layouts/PublicLayout';
import NotFoundPage from '../pages/public/NotFoundPage';

const HomePage = lazy(() => import('../pages/public/HomePage'));
const BooksPage = lazy(() => import('../pages/public/BooksPage'));
const BookDetailPage = lazy(() => import('../pages/public/BookDetailPage'));
const LoginPage = lazy(() => import('../pages/public/LoginPage'));
const RegisterPage = lazy(() => import('../pages/public/RegisterPage'));
const ForgotPasswordPage = lazy(() => import('../pages/public/ForgotPasswordPage'));
const ResetPasswordPage = lazy(() => import('../pages/public/ResetPasswordPage'));

export const router = createBrowserRouter([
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
