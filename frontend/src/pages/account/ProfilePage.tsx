import { Alert, Button, Card, Col, DatePicker, Descriptions, Form, Input, Row, Select, Space } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { useState } from 'react';
import { authApi } from '../../api/authApi';
import { meApi } from '../../api/meApi';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import PageSpin from '../../components/PageSpin';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useAuth } from '../../hooks/useAuth';
import { useProfile } from '../../hooks/useMe';
import type { ChangePasswordRequest, Profile, UpdateProfileRequest } from '../../types/auth';
import { TrangThaiThe, enumOptions, gioiTinhMeta, loaiBanDocMeta, trangThaiTheMeta } from '../../utils/enums';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { DATE_FORMAT, daysFromToday, formatDate, toApiDate } from '../../utils/format';
import { confirmPasswordRules, passwordRules, phoneRules, required } from '../../utils/validators';

type ProfileForm = Omit<UpdateProfileRequest, 'ngaySinh'> & { ngaySinh?: Dayjs | null };

function PersonalInfoCard({ profile }: { profile: Profile }) {
  const [form] = Form.useForm<ProfileForm>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);
  const { updateDisplayName } = useAuth();

  const save = useAppMutation({
    mutationFn: meApi.updateProfile,
    invalidate: [['me', 'profile']],
    success: 'Đã cập nhật hồ sơ.',
    onSuccess: (data) => updateDisplayName(data.hoTen),
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <Card title="Thông tin cá nhân">
      <Descriptions column={{ xs: 1, sm: 2 }} size="small" style={{ marginBottom: 16 }}>
        <Descriptions.Item label="Tên đăng nhập">{profile.tenDangNhap}</Descriptions.Item>
        <Descriptions.Item label="Email">{profile.email}</Descriptions.Item>
        {profile.banDoc && (
          <>
            <Descriptions.Item label="Số giấy tờ">{profile.banDoc.soGiayTo}</Descriptions.Item>
            <Descriptions.Item label="Loại bạn đọc">
              <StatusTag meta={loaiBanDocMeta} value={profile.banDoc.loaiBanDoc} />
            </Descriptions.Item>
          </>
        )}
      </Descriptions>
      <ErrorNotice description={formError} />
      <Form
        form={form}
        layout="vertical"
        requiredMark={false}
        initialValues={{
          hoTen: profile.hoTen,
          soDienThoai: profile.soDienThoai,
          ngaySinh: profile.banDoc?.ngaySinh ? dayjs(profile.banDoc.ngaySinh) : null,
          gioiTinh: profile.banDoc?.gioiTinh,
          diaChi: profile.banDoc?.diaChi,
        }}
        onFinish={(values) => {
          setFormError(null);
          save.mutate({
            hoTen: values.hoTen,
            soDienThoai: values.soDienThoai || null,
            ngaySinh: toApiDate(values.ngaySinh) ?? null,
            gioiTinh: values.gioiTinh ?? null,
            diaChi: values.diaChi || null,
          });
        }}
      >
        <Row gutter={16}>
          <Col xs={24} sm={12}>
            <Form.Item label="Họ và tên" name="hoTen" rules={[required('Vui lòng nhập họ tên.'), { max: 150 }]}>
              <Input />
            </Form.Item>
          </Col>
          <Col xs={24} sm={12}>
            <Form.Item label="Số điện thoại" name="soDienThoai" rules={phoneRules}>
              <Input />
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
          <Col xs={24} sm={12}>
            <Form.Item label="Giới tính" name="gioiTinh">
              <Select allowClear placeholder="Chọn giới tính" options={enumOptions(gioiTinhMeta)} />
            </Form.Item>
          </Col>
          <Col xs={24}>
            <Form.Item label="Địa chỉ" name="diaChi" rules={[{ max: 300, message: 'Địa chỉ tối đa 300 ký tự.' }]}>
              <Input />
            </Form.Item>
          </Col>
        </Row>
        <Button type="primary" htmlType="submit" loading={save.isPending}>
          Lưu thay đổi
        </Button>
      </Form>
    </Card>
  );
}

function LibraryCardInfo({ profile }: { profile: Profile }) {
  const the = profile.the;
  if (!the) {
    return (
      <Card title="Thẻ thư viện">
        <Alert type="info" showIcon title="Bạn chưa có thẻ thư viện. Vui lòng đến quầy thủ thư để được cấp thẻ." />
      </Card>
    );
  }

  const remaining = daysFromToday(the.ngayHetHan);
  return (
    <Card title="Thẻ thư viện">
      <Descriptions column={{ xs: 1, sm: 2 }} size="small">
        <Descriptions.Item label="Số thẻ">
          <strong>{the.soThe}</strong>
        </Descriptions.Item>
        <Descriptions.Item label="Trạng thái">
          <StatusTag meta={trangThaiTheMeta} value={the.trangThai} />
        </Descriptions.Item>
        <Descriptions.Item label="Ngày cấp">{formatDate(the.ngayCap)}</Descriptions.Item>
        <Descriptions.Item label="Ngày hết hạn">{formatDate(the.ngayHetHan)}</Descriptions.Item>
      </Descriptions>
      {the.trangThai === TrangThaiThe.BiKhoa && (
        <Alert
          style={{ marginTop: 12 }}
          type="error"
          showIcon
          title="Thẻ đang bị khóa"
          description={the.lyDoKhoa ?? undefined}
        />
      )}
      {the.trangThai === TrangThaiThe.HoatDong && remaining < 0 && (
        <Alert
          style={{ marginTop: 12 }}
          type="warning"
          showIcon
          title="Thẻ đã hết hạn. Vui lòng đến thư viện để gia hạn trước khi mượn sách."
        />
      )}
    </Card>
  );
}

type PasswordForm = ChangePasswordRequest & { xacNhanMatKhau: string };

function ChangePasswordCard() {
  const [form] = Form.useForm<PasswordForm>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const change = useAppMutation({
    mutationFn: authApi.changePassword,
    success: 'Đổi mật khẩu thành công.',
    onSuccess: () => form.resetFields(),
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <Card title="Đổi mật khẩu">
      <ErrorNotice description={formError} />
      <Form
        form={form}
        layout="vertical"
        requiredMark={false}
        onFinish={({ matKhauCu, matKhauMoi }) => {
          setFormError(null);
          change.mutate({ matKhauCu, matKhauMoi });
        }}
      >
        <Row gutter={16}>
          <Col xs={24} md={8}>
            <Form.Item
              label="Mật khẩu hiện tại"
              name="matKhauCu"
              rules={[{ required: true, message: 'Vui lòng nhập mật khẩu hiện tại.' }]}
            >
              <Input.Password autoComplete="current-password" />
            </Form.Item>
          </Col>
          <Col xs={24} md={8}>
            <Form.Item label="Mật khẩu mới" name="matKhauMoi" rules={passwordRules}>
              <Input.Password autoComplete="new-password" />
            </Form.Item>
          </Col>
          <Col xs={24} md={8}>
            <Form.Item
              label="Nhập lại mật khẩu mới"
              name="xacNhanMatKhau"
              dependencies={['matKhauMoi']}
              rules={confirmPasswordRules('matKhauMoi')}
            >
              <Input.Password autoComplete="new-password" />
            </Form.Item>
          </Col>
        </Row>
        <Button type="primary" htmlType="submit" loading={change.isPending}>
          Đổi mật khẩu
        </Button>
      </Form>
    </Card>
  );
}

export default function ProfilePage() {
  const profile = useProfile();

  return (
    <>
      <PageHeader title="Hồ sơ của tôi" />
      {profile.isPending && <PageSpin />}
      {profile.isError && <ErrorNotice error={profile.error} onRetry={() => void profile.refetch()} />}
      {profile.data && (
        <Space orientation="vertical" size={16} style={{ width: '100%' }}>
          <LibraryCardInfo profile={profile.data} />
          <PersonalInfoCard key={profile.dataUpdatedAt} profile={profile.data} />
          <ChangePasswordCard />
        </Space>
      )}
    </>
  );
}
