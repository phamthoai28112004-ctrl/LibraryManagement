import { PlusOutlined } from '@ant-design/icons';
import { Button, Card, DatePicker, Form, Input, InputNumber, Select, Table, type TableColumnsType } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { useState } from 'react';
import { booksApi, copiesApi } from '../../api/booksApi';
import ErrorNotice from '../../components/ErrorNotice';
import FormModal from '../../components/FormModal';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useBookCopies } from '../../hooks/useBooks';
import type { BanSao, CapNhatBanSaoRequest, TaoBanSaoRequest } from '../../types/books';
import { TrangThaiBanSao, enumOptions, trangThaiBanSaoMeta } from '../../utils/enums';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { DATE_FORMAT, formatDate, toApiDate } from '../../utils/format';
import { requiredValue } from '../../utils/validators';

const COPY_KEYS = [['books'], ['dashboard']];

// Chỉ được đổi giữa các trạng thái này; bản đang mượn/đang giữ do nghiệp vụ lưu thông quản lý.
const EDITABLE_STATUSES = [
  TrangThaiBanSao.SanSang,
  TrangThaiBanSao.HuHong,
  TrangThaiBanSao.ThanhLy,
  TrangThaiBanSao.Mat,
] as const;

const isInCirculation = (copy: BanSao) =>
  copy.trangThai === TrangThaiBanSao.DangMuon || copy.trangThai === TrangThaiBanSao.DangGiu;

type CreateCopiesForm = Omit<TaoBanSaoRequest, 'ngayNhap'> & { ngayNhap?: Dayjs | null };

function CreateCopiesModal({ bookId, open, onClose }: { bookId: number; open: boolean; onClose: () => void }) {
  const [form] = Form.useForm<CreateCopiesForm>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const create = useAppMutation({
    mutationFn: (body: TaoBanSaoRequest) => booksApi.createCopies(bookId, body),
    invalidate: COPY_KEYS,
    success: (data) => `Đã nhập ${data.length} bản sao.`,
    onSuccess: onClose,
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <FormModal<CreateCopiesForm>
      open={open}
      title="Nhập bản sao"
      okText="Nhập"
      form={form}
      initialValues={{ soLuong: 1, ngayNhap: dayjs() }}
      confirmLoading={create.isPending}
      error={formError}
      onCancel={() => {
        setFormError(null);
        onClose();
      }}
      onFinish={(values) => {
        setFormError(null);
        create.mutate({
          soLuong: values.soLuong,
          viTriKe: values.viTriKe || null,
          ngayNhap: toApiDate(values.ngayNhap) ?? null,
        });
      }}
    >
      <Form.Item label="Số lượng" name="soLuong" rules={[requiredValue('Vui lòng nhập số lượng.')]}>
        <InputNumber min={1} max={50} precision={0} style={{ width: '100%' }} autoFocus />
      </Form.Item>
      <Form.Item label="Vị trí kệ" name="viTriKe" rules={[{ max: 50, message: 'Vị trí kệ tối đa 50 ký tự.' }]}>
        <Input placeholder="Ví dụ: A1-03" />
      </Form.Item>
      <Form.Item label="Ngày nhập" name="ngayNhap">
        <DatePicker style={{ width: '100%' }} format={DATE_FORMAT} disabledDate={(d) => d.isAfter(dayjs(), 'day')} />
      </Form.Item>
    </FormModal>
  );
}

function EditCopyModal({ copy, onClose }: { copy: BanSao | null; onClose: () => void }) {
  const [form] = Form.useForm<CapNhatBanSaoRequest>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const update = useAppMutation({
    mutationFn: ({ id, body }: { id: number; body: CapNhatBanSaoRequest }) => copiesApi.update(id, body),
    invalidate: COPY_KEYS,
    success: 'Đã cập nhật bản sao.',
    onSuccess: onClose,
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  const locked = copy !== null && isInCirculation(copy);

  return (
    <FormModal<CapNhatBanSaoRequest>
      open={copy !== null}
      title={`Sửa bản sao ${copy?.maCaBiet ?? ''}`}
      form={form}
      initialValues={copy ? { viTriKe: copy.viTriKe, ghiChu: copy.ghiChu, trangThai: copy.trangThai } : undefined}
      confirmLoading={update.isPending}
      error={formError}
      onCancel={() => {
        setFormError(null);
        onClose();
      }}
      onFinish={(values) => {
        if (!copy) return;
        setFormError(null);
        update.mutate({
          id: copy.maBanSao,
          body: { viTriKe: values.viTriKe || null, ghiChu: values.ghiChu || null, trangThai: values.trangThai },
        });
      }}
    >
      <Form.Item label="Vị trí kệ" name="viTriKe" rules={[{ max: 50, message: 'Vị trí kệ tối đa 50 ký tự.' }]}>
        <Input />
      </Form.Item>
      <Form.Item
        label="Trạng thái"
        name="trangThai"
        extra={locked ? 'Bản sao đang được mượn hoặc đang giữ nên không thể đổi trạng thái.' : undefined}
      >
        <Select
          disabled={locked}
          options={locked ? enumOptions(trangThaiBanSaoMeta) : enumOptions(trangThaiBanSaoMeta, EDITABLE_STATUSES)}
        />
      </Form.Item>
      <Form.Item label="Ghi chú" name="ghiChu" rules={[{ max: 300, message: 'Ghi chú tối đa 300 ký tự.' }]}>
        <Input.TextArea rows={2} />
      </Form.Item>
    </FormModal>
  );
}

export default function BookCopiesTab({ bookId }: { bookId: number }) {
  const copies = useBookCopies(bookId);
  const [creating, setCreating] = useState(false);
  const [editing, setEditing] = useState<BanSao | null>(null);

  const columns: TableColumnsType<BanSao> = [
    { title: 'Mã cá biệt', dataIndex: 'maCaBiet', width: 130 },
    { title: 'Vị trí kệ', dataIndex: 'viTriKe', width: 130, render: (value: string | null) => value ?? '—' },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 120,
      render: (value: TrangThaiBanSao) => <StatusTag meta={trangThaiBanSaoMeta} value={value} />,
    },
    { title: 'Ngày nhập', dataIndex: 'ngayNhap', width: 110, render: formatDate },
    { title: 'Ghi chú', dataIndex: 'ghiChu', render: (value: string | null) => value ?? '—' },
    {
      title: '',
      key: 'action',
      width: 70,
      render: (_, copy) => (
        <Button size="small" onClick={() => setEditing(copy)}>
          Sửa
        </Button>
      ),
    },
  ];

  return (
    <>
      {copies.isError && <ErrorNotice error={copies.error} onRetry={() => void copies.refetch()} />}
      <Card
        title={`Bản sao (${copies.data?.length ?? 0})`}
        extra={
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>
            Nhập bản sao
          </Button>
        }
        styles={{ body: { padding: 0 } }}
      >
        <Table
          rowKey="maBanSao"
          columns={columns}
          dataSource={copies.data}
          loading={copies.isPending}
          pagination={{ pageSize: 20, hideOnSinglePage: true }}
          scroll={{ x: true }}
          locale={{ emptyText: 'Chưa có bản sao nào' }}
        />
      </Card>
      <CreateCopiesModal bookId={bookId} open={creating} onClose={() => setCreating(false)} />
      <EditCopyModal copy={editing} onClose={() => setEditing(null)} />
    </>
  );
}
