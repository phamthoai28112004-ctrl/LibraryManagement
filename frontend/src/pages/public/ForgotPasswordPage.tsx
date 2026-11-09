import { Alert, Button, Card, Form, Input, Typography } from 'antd';
import { useState } from 'react';
import { Link } from 'react-router';
import { authApi } from '../../api/authApi';
import ErrorNotice from '../../components/ErrorNotice';
import { useAppMutation } from '../../hooks/useAppMutation';
import type { ForgotPasswordRequest } from '../../types/auth';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { emailRules } from '../../utils/validators';

export default function ForgotPasswordPage() {
  const [form] = Form.useForm<ForgotPasswordRequest>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const mutation = useAppMutation({
    mutationFn: authApi.forgotPassword,
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <div className="auth-wrapper">
      <Card className="auth-card">
        <Typography.Title level={3} style={{ marginTop: 0, textAlign: 'center' }}>
          Quên mật khẩu
        </Typography.Title>
        {mutation.isSuccess ? (
          <Alert
            type="success"
            showIcon
            title="Đã ghi nhận yêu cầu"
            description="Nếu email tồn tại trong hệ thống, chúng tôi đã gửi hướng dẫn đặt lại mật khẩu. Liên kết có hiệu lực trong 2 giờ."
          />
        ) : (
          <>
            <Typography.Paragraph type="secondary">
              Nhập email đã đăng ký, chúng tôi sẽ gửi liên kết đặt lại mật khẩu.
            </Typography.Paragraph>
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
              <Form.Item label="Email" name="email" rules={emailRules}>
                <Input size="large" autoFocus autoComplete="email" />
              </Form.Item>
              <Button type="primary" htmlType="submit" size="large" block loading={mutation.isPending}>
                Gửi liên kết
              </Button>
            </Form>
          </>
        )}
        <div style={{ marginTop: 16, textAlign: 'center' }}>
          <Link to="/login" style={{ color: 'var(--app-primary)' }}>
            Quay lại đăng nhập
          </Link>
        </div>
      </Card>
    </div>
  );
}
