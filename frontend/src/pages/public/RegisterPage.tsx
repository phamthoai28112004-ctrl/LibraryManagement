import { Button, Card, Col, DatePicker, Form, Input, Row, Select, Typography } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { authApi } from '../../api/authApi';
import ErrorNotice from '../../components/ErrorNotice';
import { useAppMutation } from '../../hooks/useAppMutation';
import type { RegisterRequest } from '../../types/auth';
import { LoaiBanDoc, enumOptions, loaiBanDocMeta } from '../../utils/enums';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { DATE_FORMAT, toApiDate } from '../../utils/format';
import {
  confirmPasswordRules,
  emailRules,
  passwordRules,
  phoneRules,
  required,
  requiredValue,
  usernameRules,
} from '../../utils/validators';

type RegisterForm = Omit<RegisterRequest, 'ngaySinh'> & { ngaySinh?: Dayjs; xacNhanMatKhau: string };

export default function RegisterPage() {
  const [form] = Form.useForm<RegisterForm>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);
  const navigate = useNavigate();

  const mutation = useAppMutation({
    mutationFn: authApi.register,
    success: 'Đăng ký thành công. Vui lòng đăng nhập.',
    onSuccess: () => void navigate('/login', { replace: true }),
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  const onFinish = (values: RegisterForm) => {
    setFormError(null);
    mutation.mutate({
      tenDangNhap: values.tenDangNhap,
      email: values.email,
      matKhau: values.matKhau,
      hoTen: values.hoTen,
      soGiayTo: values.soGiayTo,
      loaiBanDoc: values.loaiBanDoc,
      soDienThoai: values.soDienThoai || undefined,
      ngaySinh: toApiDate(values.ngaySinh),
    });
  };

  return (
    <div className="auth-wrapper">
      <Card className="auth-card auth-card--wide">
        <Typography.Title level={3} style={{ marginTop: 0, textAlign: 'center' }}>
          Đăng ký tài khoản bạn đọc
        </Typography.Title>
        <ErrorNotice description={formError} />
        <Form
          form={form}
          layout="vertical"
          requiredMark={false}
          initialValues={{ loaiBanDoc: LoaiBanDoc.SinhVien }}
          onFinish={onFinish}
        >
          <Row gutter={16}>
            <Col xs={24} sm={12}>
              <Form.Item label="Họ và tên" name="hoTen" rules={[required('Vui lòng nhập họ tên.'), { max: 150 }]}>
                <Input autoFocus autoComplete="name" />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12}>
              <Form.Item label="Tên đăng nhập" name="tenDangNhap" rules={usernameRules}>
                <Input autoComplete="username" />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12}>
              <Form.Item label="Email" name="email" rules={emailRules}>
                <Input autoComplete="email" />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12}>
              <Form.Item label="Số điện thoại" name="soDienThoai" rules={phoneRules}>
                <Input autoComplete="tel" />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12}>
              <Form.Item
                label="Số giấy tờ (CCCD / mã SV)"
                name="soGiayTo"
                rules={[
                  required('Vui lòng nhập số giấy tờ.'),
                  { pattern: /^[A-Za-z0-9]{6,20}$/, message: 'Gồm 6–20 chữ và số, không có khoảng trắng.' },
                ]}
              >
                <Input />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12}>
              <Form.Item label="Loại bạn đọc" name="loaiBanDoc" rules={[requiredValue('Vui lòng chọn loại bạn đọc.')]}>
                <Select options={enumOptions(loaiBanDocMeta)} />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12}>
              <Form.Item label="Ngày sinh" name="ngaySinh">
                <DatePicker
                  style={{ width: '100%' }}
                  format={DATE_FORMAT}
                  disabledDate={(d) => d.isAfter(dayjs(), 'day')}
                  placeholder="Chọn ngày"
                />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={16}>
            <Col xs={24} sm={12}>
              <Form.Item label="Mật khẩu" name="matKhau" rules={passwordRules} hasFeedback>
                <Input.Password autoComplete="new-password" />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12}>
              <Form.Item
                label="Nhập lại mật khẩu"
                name="xacNhanMatKhau"
                dependencies={['matKhau']}
                rules={confirmPasswordRules('matKhau')}
                hasFeedback
              >
                <Input.Password autoComplete="new-password" />
              </Form.Item>
            </Col>
          </Row>
          <Button type="primary" htmlType="submit" size="large" block loading={mutation.isPending}>
            Đăng ký
          </Button>
        </Form>
        <div style={{ marginTop: 16, textAlign: 'center' }}>
          Đã có tài khoản?{' '}
          <Link to="/login" style={{ color: 'var(--app-primary)' }}>
            Đăng nhập
          </Link>
        </div>
      </Card>
    </div>
  );
}
