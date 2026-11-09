import { LockOutlined, UserOutlined } from '@ant-design/icons';
import { Button, Card, Form, Input, Typography } from 'antd';
import { useState } from 'react';
import { Link, Navigate, useLocation, useNavigate, useSearchParams } from 'react-router';
import { authApi } from '../../api/authApi';
import ErrorNotice from '../../components/ErrorNotice';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useAuth } from '../../hooks/useAuth';
import type { LoginRequest, UserInfo } from '../../types/auth';
import { Role } from '../../utils/enums';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { required } from '../../utils/validators';

/** Chỉ nhận đường dẫn nội bộ để không bị lợi dụng chuyển hướng ra trang ngoài. */
function safePath(path: string | null | undefined): string | null {
  return path && path.startsWith('/') && !path.startsWith('//') ? path : null;
}

function homeFor(roles: string[]): string {
  return roles.includes(Role.Admin) || roles.includes(Role.ThuThu) ? '/admin' : '/';
}

export default function LoginPage() {
  const { login, user } = useAuth();
  const [form] = Form.useForm<LoginRequest>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);
  const navigate = useNavigate();
  const location = useLocation();
  const [searchParams] = useSearchParams();

  const state = location.state as { from?: string } | null;
  const target = safePath(state?.from) ?? safePath(searchParams.get('redirect'));

  const mutation = useAppMutation({
    mutationFn: authApi.login,
    onSuccess: (data) => {
      login(data);
      void navigate(target ?? homeFor(data.user.roles), { replace: true });
    },
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  if (user && !mutation.isSuccess) return <RedirectHome user={user} target={target} />;

  return (
    <div className="auth-wrapper">
      <Card className="auth-card">
        <Typography.Title level={3} style={{ marginTop: 0, textAlign: 'center' }}>
          Đăng nhập
        </Typography.Title>
        <ErrorNotice description={formError} />
        <Form
          form={form}
          layout="vertical"
          requiredMark={false}
          onFinish={(values) => {
            setFormError(null);
            mutation.mutate(values);
          }}
        >
          <Form.Item label="Tên đăng nhập hoặc email" name="tenDangNhap" rules={[required('Vui lòng nhập tên đăng nhập.')]}>
            <Input prefix={<UserOutlined />} size="large" autoFocus autoComplete="username" />
          </Form.Item>
          <Form.Item label="Mật khẩu" name="matKhau" rules={[{ required: true, message: 'Vui lòng nhập mật khẩu.' }]}>
            <Input.Password prefix={<LockOutlined />} size="large" autoComplete="current-password" />
          </Form.Item>
          <div style={{ marginBottom: 16, textAlign: 'right' }}>
            <Link to="/forgot-password" style={{ color: 'var(--app-primary)' }}>
              Quên mật khẩu?
            </Link>
          </div>
          <Button type="primary" htmlType="submit" size="large" block loading={mutation.isPending}>
            Đăng nhập
          </Button>
        </Form>
        <div style={{ marginTop: 16, textAlign: 'center' }}>
          Chưa có tài khoản?{' '}
          <Link to="/register" style={{ color: 'var(--app-primary)' }}>
            Đăng ký
          </Link>
        </div>
      </Card>
    </div>
  );
}

function RedirectHome({ user, target }: { user: UserInfo; target: string | null }) {
  return <Navigate to={target ?? homeFor(user.roles)} replace />;
}
