import { PlusOutlined } from '@ant-design/icons';
import { Button, Card, Checkbox, Form, Input, Popconfirm, Select, Space, Table, Tag, type TableColumnsType } from 'antd';
import { useState } from 'react';
import { usersApi } from '../../api/adminApi';
import ErrorNotice from '../../components/ErrorNotice';
import FormModal from '../../components/FormModal';
import PageHeader from '../../components/PageHeader';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useAuth } from '../../hooks/useAuth';
import { useUserList } from '../../hooks/useManagement';
import { usePaging } from '../../hooks/usePaging';
import type { CreateUserRequest, User } from '../../types/management';
import { Role, roleMeta } from '../../utils/enums';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { formatDateTime } from '../../utils/format';
import { confirmPasswordRules, emailRules, passwordRules, required, usernameRules } from '../../utils/validators';

const USER_KEYS = [['users']];

const ROLE_OPTIONS = (Object.keys(roleMeta) as Role[]).map((role) => ({ value: role, label: roleMeta[role].label }));

function CreateUserModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const [form] = Form.useForm<CreateUserRequest>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const create = useAppMutation({
    mutationFn: usersApi.create,
    invalidate: USER_KEYS,
    success: 'Đã tạo tài khoản thủ thư.',
    onSuccess: onClose,
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <FormModal<CreateUserRequest>
      open={open}
      title="Tạo tài khoản thủ thư"
      okText="Tạo"
      form={form}
      confirmLoading={create.isPending}
      error={formError}
      onCancel={() => {
        setFormError(null);
        onClose();
      }}
      onFinish={(values) => {
        setFormError(null);
        create.mutate(values);
      }}
    >
      <Form.Item label="Tên đăng nhập" name="tenDangNhap" rules={usernameRules}>
        <Input autoFocus autoComplete="off" />
      </Form.Item>
      <Form.Item label="Họ và tên" name="hoTen" rules={[required('Vui lòng nhập họ tên.'), { max: 150 }]}>
        <Input />
      </Form.Item>
      <Form.Item label="Email" name="email" rules={emailRules}>
        <Input autoComplete="off" />
      </Form.Item>
      <Form.Item label="Mật khẩu" name="matKhau" rules={passwordRules}>
        <Input.Password autoComplete="new-password" />
      </Form.Item>
    </FormModal>
  );
}

function RolesModal({ user, onClose }: { user: User | null; onClose: () => void }) {
  const [form] = Form.useForm<{ roles: string[] }>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const update = useAppMutation({
    mutationFn: ({ id, roles }: { id: number; roles: string[] }) => usersApi.updateRoles(id, roles),
    invalidate: USER_KEYS,
    success: 'Đã cập nhật vai trò.',
    onSuccess: onClose,
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <FormModal<{ roles: string[] }>
      open={user !== null}
      title={`Phân quyền: ${user?.tenDangNhap ?? ''}`}
      form={form}
      initialValues={{ roles: user?.roles ?? [] }}
      confirmLoading={update.isPending}
      error={formError}
      onCancel={() => {
        setFormError(null);
        onClose();
      }}
      onFinish={({ roles }) => {
        if (!user) return;
        setFormError(null);
        update.mutate({ id: user.maNguoiDung, roles });
      }}
    >
      <Form.Item
        label="Vai trò"
        name="roles"
        rules={[{ required: true, type: 'array', min: 1, message: 'Phải chọn ít nhất một vai trò.' }]}
      >
        <Checkbox.Group options={ROLE_OPTIONS} />
      </Form.Item>
    </FormModal>
  );
}

interface ResetPasswordForm {
  matKhauMoi: string;
  xacNhanMatKhau: string;
}

function ResetPasswordModal({ user, onClose }: { user: User | null; onClose: () => void }) {
  const [form] = Form.useForm<ResetPasswordForm>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const reset = useAppMutation({
    mutationFn: ({ id, matKhauMoi }: { id: number; matKhauMoi: string }) => usersApi.resetPassword(id, matKhauMoi),
    invalidate: USER_KEYS,
    success: 'Đã đặt lại mật khẩu.',
    onSuccess: onClose,
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <FormModal<ResetPasswordForm>
      open={user !== null}
      title={`Đặt lại mật khẩu: ${user?.tenDangNhap ?? ''}`}
      form={form}
      confirmLoading={reset.isPending}
      error={formError}
      onCancel={() => {
        setFormError(null);
        onClose();
      }}
      onFinish={({ matKhauMoi }) => {
        if (!user) return;
        setFormError(null);
        reset.mutate({ id: user.maNguoiDung, matKhauMoi });
      }}
    >
      <Form.Item label="Mật khẩu mới" name="matKhauMoi" rules={passwordRules}>
        <Input.Password autoFocus autoComplete="new-password" />
      </Form.Item>
      <Form.Item
        label="Nhập lại mật khẩu mới"
        name="xacNhanMatKhau"
        dependencies={['matKhauMoi']}
        rules={confirmPasswordRules('matKhauMoi')}
      >
        <Input.Password autoComplete="new-password" />
      </Form.Item>
    </FormModal>
  );
}

function AccountStatus({ user }: { user: User }) {
  if (!user.hoatDong) return <Tag color="red">Bị khóa</Tag>;
  if (user.khoaDen) return <Tag color="orange">Tạm khóa đến {formatDateTime(user.khoaDen)}</Tag>;
  return <Tag color="green">Hoạt động</Tag>;
}

export default function UsersPage() {
  const { user: currentUser } = useAuth();
  const { page, pageSize, reset, tablePagination } = usePaging();
  const [keyword, setKeyword] = useState('');
  const [role, setRole] = useState<string>();
  const [creating, setCreating] = useState(false);
  const [editingRoles, setEditingRoles] = useState<User | null>(null);
  const [resetting, setResetting] = useState<User | null>(null);

  const users = useUserList({ keyword: keyword || undefined, role, page, pageSize });

  const lock = useAppMutation({ mutationFn: usersApi.lock, invalidate: USER_KEYS, success: 'Đã khóa tài khoản.' });
  const unlock = useAppMutation({ mutationFn: usersApi.unlock, invalidate: USER_KEYS, success: 'Đã mở khóa tài khoản.' });

  const columns: TableColumnsType<User> = [
    { title: 'Tên đăng nhập', dataIndex: 'tenDangNhap', width: 150 },
    { title: 'Họ tên', dataIndex: 'hoTen' },
    { title: 'Email', dataIndex: 'email' },
    {
      title: 'Vai trò',
      dataIndex: 'roles',
      width: 190,
      render: (roles: string[]) =>
        roles.map((r) => (
          <Tag key={r} color={roleMeta[r as Role]?.color}>
            {roleMeta[r as Role]?.label ?? r}
          </Tag>
        )),
    },
    { title: 'Trạng thái', key: 'status', width: 170, render: (_, user) => <AccountStatus user={user} /> },
    { title: 'Ngày tạo', dataIndex: 'ngayTao', width: 150, render: formatDateTime },
    {
      title: '',
      key: 'action',
      width: 260,
      render: (_, user) => {
        const isSelf = user.maNguoiDung === currentUser?.maNguoiDung;
        const canUnlock = !user.hoatDong || user.khoaDen !== null;
        return (
          <Space size={4}>
            <Button size="small" onClick={() => setEditingRoles(user)}>
              Phân quyền
            </Button>
            <Button size="small" onClick={() => setResetting(user)}>
              Đặt lại MK
            </Button>
            {canUnlock ? (
              <Popconfirm
                title="Mở khóa tài khoản này?"
                okText="Mở khóa"
                cancelText="Không"
                onConfirm={() => unlock.mutate(user.maNguoiDung)}
              >
                <Button size="small" loading={unlock.isPending && unlock.variables === user.maNguoiDung}>
                  Mở khóa
                </Button>
              </Popconfirm>
            ) : (
              <Popconfirm
                title="Khóa tài khoản này?"
                okText="Khóa"
                cancelText="Không"
                okButtonProps={{ danger: true }}
                disabled={isSelf}
                onConfirm={() => lock.mutate(user.maNguoiDung)}
              >
                <Button
                  size="small"
                  danger
                  disabled={isSelf}
                  title={isSelf ? 'Không thể tự khóa tài khoản của mình' : undefined}
                  loading={lock.isPending && lock.variables === user.maNguoiDung}
                >
                  Khóa
                </Button>
              </Popconfirm>
            )}
          </Space>
        );
      },
    },
  ];

  return (
    <>
      <PageHeader
        title="Tài khoản"
        extra={
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>
            Tạo tài khoản thủ thư
          </Button>
        }
      />
      <div className="filter-bar">
        <Input.Search
          allowClear
          style={{ width: 320 }}
          placeholder="Tên đăng nhập, họ tên hoặc email"
          onSearch={(value) => {
            setKeyword(value.trim());
            reset();
          }}
        />
        <Select
          allowClear
          placeholder="Tất cả vai trò"
          style={{ width: 170 }}
          options={ROLE_OPTIONS}
          value={role}
          onChange={(value) => {
            setRole(value);
            reset();
          }}
        />
      </div>
      {users.isError && <ErrorNotice error={users.error} onRetry={() => void users.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maNguoiDung"
          columns={columns}
          dataSource={users.data?.items}
          loading={users.isPending || users.isPlaceholderData}
          pagination={tablePagination(users.data?.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: 'Không có tài khoản phù hợp' }}
        />
      </Card>
      <CreateUserModal open={creating} onClose={() => setCreating(false)} />
      <RolesModal user={editingRoles} onClose={() => setEditingRoles(null)} />
      <ResetPasswordModal user={resetting} onClose={() => setResetting(null)} />
    </>
  );
}
