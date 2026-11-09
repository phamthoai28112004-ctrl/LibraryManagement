import { Alert, Button, Card, Form, Input, Typography } from 'antd';
import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router';
import { authApi } from '../../api/authApi';
import ErrorNotice from '../../components/ErrorNotice';
import { useAppMutation } from '../../hooks/useAppMutation';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { confirmPasswordRules, passwordRules } from '../../utils/validators';

interface ResetForm {
  matKhauMoi: string;
  xacNhanMatKhau: string;
}

export default function ResetPasswordPage() {
  const [searchParams] = useSearchParams();
  const email = searchParams.get('email');
  const token = searchParams.get('token');
  const [form] = Form.useForm<ResetForm>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);
  const navigate = useNavigate();

  const mutation = useAppMutation({
    mutationFn: authApi.resetPassword,
    success: 'Đặt lại mật khẩu thành công. Vui lòng đăng nhập.',
    onSuccess: () => void navigate('/login', { replace: true }),
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <div className="auth-wrapper">
      <Card className="auth-card">
        <Typography.Title level={3} style={{ marginTop: 0, textAlign: 'center' }}>
          Đặt lại mật khẩu
        </Typography.Title>
        {!email || !token ? (
          <Alert
            type="error"
            showIcon
            title="Liên kết không hợp lệ"
            description={
              <Link to="/forgot-password" style={{ color: 'var(--app-primary)' }}>
                Yêu cầu gửi lại liên kết
              </Link>
            }
          />
        ) : (
          <>
            <ErrorNotice description={formError} />
            <Form
              form={form}
              layout="vertical"
              requiredMark={false}
              onFinish={({ matKhauMoi }) => {
                setFormError(null);
                mutation.mutate({ email, token, matKhauMoi });
              }}
            >
              <Form.Item label="Mật khẩu mới" name="matKhauMoi" rules={passwordRules} hasFeedback>
                <Input.Password size="large" autoFocus autoComplete="new-password" />
              </Form.Item>
              <Form.Item
                label="Nhập lại mật khẩu mới"
                name="xacNhanMatKhau"
                dependencies={['matKhauMoi']}
                rules={confirmPasswordRules('matKhauMoi')}
                hasFeedback
              >
                <Input.Password size="large" autoComplete="new-password" />
              </Form.Item>
              <Button type="primary" htmlType="submit" size="large" block loading={mutation.isPending}>
                Đặt lại mật khẩu
              </Button>
            </Form>
          </>
        )}
      </Card>
    </div>
  );
}
