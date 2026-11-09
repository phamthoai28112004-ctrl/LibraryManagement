import { PlusOutlined } from '@ant-design/icons';
import { Button, Card, Form, Input, Progress, Table, type TableColumnsType } from 'antd';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { inventoryApi } from '../../api/inventoryApi';
import ErrorNotice from '../../components/ErrorNotice';
import FormModal from '../../components/FormModal';
import PageHeader from '../../components/PageHeader';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useInventoryList } from '../../hooks/useManagement';
import { usePaging } from '../../hooks/usePaging';
import type { DotKiemKe, TaoDotKiemKeRequest } from '../../types/management';
import { trangThaiKiemKeMeta, type TrangThaiKiemKe } from '../../utils/enums';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { formatDateTime } from '../../utils/format';
import { required } from '../../utils/validators';

const columns: TableColumnsType<DotKiemKe> = [
  {
    title: 'Tên đợt',
    dataIndex: 'tenDot',
    render: (value: string, item) => (
      <Link to={`/admin/inventories/${item.maDotKiemKe}`} style={{ color: 'var(--app-primary)', fontWeight: 500 }}>
        {value}
      </Link>
    ),
  },
  { title: 'Phạm vi', dataIndex: 'phamVi', width: 150, render: (value: string | null) => value || 'Toàn kho' },
  { title: 'Bắt đầu', dataIndex: 'ngayBatDau', width: 150, render: formatDateTime },
  { title: 'Kết thúc', dataIndex: 'ngayKetThuc', width: 150, render: formatDateTime },
  {
    title: 'Tiến độ',
    key: 'progress',
    width: 220,
    render: (_, item) => (
      <Progress
        percent={item.tongSoCanKiem > 0 ? Math.round((item.soDaQuet / item.tongSoCanKiem) * 100) : 0}
        size="small"
        format={() => `${item.soDaQuet}/${item.tongSoCanKiem}`}
      />
    ),
  },
  {
    title: 'Trạng thái',
    dataIndex: 'trangThai',
    width: 130,
    render: (value: TrangThaiKiemKe) => <StatusTag meta={trangThaiKiemKeMeta} value={value} />,
  },
  { title: 'Người tạo', dataIndex: 'tenNguoiTao', width: 130 },
];

export default function InventoriesPage() {
  const navigate = useNavigate();
  const { page, pageSize, tablePagination } = usePaging();
  const inventories = useInventoryList({ page, pageSize });
  const [creating, setCreating] = useState(false);
  const [form] = Form.useForm<TaoDotKiemKeRequest>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const create = useAppMutation({
    mutationFn: inventoryApi.create,
    invalidate: [['inventories']],
    success: 'Đã tạo đợt kiểm kê.',
    onSuccess: (data) => {
      setCreating(false);
      void navigate(`/admin/inventories/${data.maDotKiemKe}`);
    },
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <>
      <PageHeader
        title="Kiểm kê"
        extra={
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>
            Tạo đợt kiểm kê
          </Button>
        }
      />
      {inventories.isError && <ErrorNotice error={inventories.error} onRetry={() => void inventories.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maDotKiemKe"
          columns={columns}
          dataSource={inventories.data?.items}
          loading={inventories.isPending || inventories.isPlaceholderData}
          pagination={tablePagination(inventories.data?.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: 'Chưa có đợt kiểm kê nào' }}
        />
      </Card>
      <FormModal<TaoDotKiemKeRequest>
        open={creating}
        title="Tạo đợt kiểm kê"
        okText="Tạo"
        form={form}
        confirmLoading={create.isPending}
        error={formError}
        onCancel={() => {
          setFormError(null);
          setCreating(false);
        }}
        onFinish={(values) => {
          setFormError(null);
          create.mutate({ tenDot: values.tenDot, phamVi: values.phamVi?.trim() || null });
        }}
      >
        <Form.Item
          label="Tên đợt"
          name="tenDot"
          rules={[required('Vui lòng nhập tên đợt kiểm kê.'), { max: 150, message: 'Tối đa 150 ký tự.' }]}
        >
          <Input autoFocus placeholder="Ví dụ: Kiểm kê quý IV" />
        </Form.Item>
        <Form.Item
          label="Phạm vi (vị trí kệ)"
          name="phamVi"
          rules={[{ max: 200, message: 'Tối đa 200 ký tự.' }]}
          extra="Lọc theo vị trí kệ bắt đầu bằng chuỗi này. Để trống: kiểm kê toàn kho."
        >
          <Input placeholder="Ví dụ: A1" />
        </Form.Item>
      </FormModal>
    </>
  );
}
