import { Button, Card, Form, Input, Modal, Popconfirm, Select, Space, Table, Tag, type TableColumnsType } from 'antd';
import { useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { feesApi } from '../../api/feesApi';
import ErrorNotice from '../../components/ErrorNotice';
import MoneyText from '../../components/MoneyText';
import PageHeader from '../../components/PageHeader';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useAuth } from '../../hooks/useAuth';
import { CIRCULATION_KEYS } from '../../hooks/useCirculation';
import { useFeeList } from '../../hooks/useLoans';
import { usePaging } from '../../hooks/usePaging';
import type { KhoanPhi } from '../../types/circulation';
import { LoaiPhi, TrangThaiPhi, enumOptions, loaiPhiMeta, trangThaiPhiMeta } from '../../utils/enums';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { formatDateTime, formatMoney } from '../../utils/format';
import { required } from '../../utils/validators';

function WaiveModal({ fee, onClose }: { fee: KhoanPhi | null; onClose: () => void }) {
  const [form] = Form.useForm<{ lyDo: string }>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const waive = useAppMutation({
    mutationFn: ({ id, lyDo }: { id: number; lyDo: string }) => feesApi.waive(id, lyDo),
    invalidate: CIRCULATION_KEYS,
    success: 'Đã miễn khoản phí.',
    onSuccess: onClose,
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <Modal
      open={fee !== null}
      title="Miễn khoản phí"
      okText="Xác nhận miễn"
      cancelText="Đóng"
      confirmLoading={waive.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      afterClose={() => setFormError(null)}
      destroyOnHidden
      modalRender={(node) => (
        <Form
          form={form}
          layout="vertical"
          requiredMark={false}
          clearOnDestroy
          onFinish={({ lyDo }) => {
            if (!fee) return;
            setFormError(null);
            waive.mutate({ id: fee.maKhoanPhi, lyDo });
          }}
        >
          {node}
        </Form>
      )}
    >
      {fee && (
        <p>
          {fee.hoTenBanDoc} – {loaiPhiMeta[fee.loaiPhi].label}: <strong>{formatMoney(fee.soTien)}</strong>
        </p>
      )}
      <ErrorNotice description={formError} />
      <Form.Item
        label="Lý do miễn phí"
        name="lyDo"
        rules={[required('Phải nhập lý do miễn phí.'), { max: 280, message: 'Lý do tối đa 280 ký tự.' }]}
      >
        <Input.TextArea rows={3} autoFocus />
      </Form.Item>
    </Modal>
  );
}

export default function FeesPage() {
  const { isAdmin } = useAuth();
  const [searchParams, setSearchParams] = useSearchParams();
  const maBanDoc = Number(searchParams.get('maBanDoc')) || undefined;
  const { page, pageSize, reset, tablePagination } = usePaging();
  const [trangThai, setTrangThai] = useState<TrangThaiPhi | undefined>(TrangThaiPhi.ChuaThanhToan);
  const [loaiPhi, setLoaiPhi] = useState<LoaiPhi>();
  const [waiving, setWaiving] = useState<KhoanPhi | null>(null);

  const fees = useFeeList({ page, pageSize, trangThai, loaiPhi, maBanDoc });

  const pay = useAppMutation({
    mutationFn: feesApi.pay,
    invalidate: CIRCULATION_KEYS,
    success: (data) => `Đã thu ${formatMoney(data.soTien)}.`,
  });

  const columns: TableColumnsType<KhoanPhi> = [
    {
      title: 'Bạn đọc',
      dataIndex: 'hoTenBanDoc',
      render: (value: string, item) => (
        <Link to={`/admin/readers/${item.maBanDoc}`} style={{ color: 'var(--app-primary)' }}>
          {value}
        </Link>
      ),
    },
    {
      title: 'Loại phí',
      dataIndex: 'loaiPhi',
      width: 100,
      render: (value: LoaiPhi) => <StatusTag meta={loaiPhiMeta} value={value} />,
    },
    {
      title: 'Sách',
      dataIndex: 'tenSach',
      render: (value: string | null, item) =>
        value ? (
          <>
            {value}
            <div style={{ fontSize: 12, color: 'var(--app-muted)' }}>{item.maCaBiet}</div>
          </>
        ) : (
          '—'
        ),
    },
    {
      title: 'Số tiền',
      dataIndex: 'soTien',
      width: 120,
      align: 'right',
      render: (value: number) => <MoneyText value={value} strong />,
    },
    { title: 'Ngày lập', dataIndex: 'ngayLap', width: 150, render: formatDateTime },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 140,
      render: (value: TrangThaiPhi) => <StatusTag meta={trangThaiPhiMeta} value={value} />,
    },
    { title: 'Ngày thanh toán', dataIndex: 'ngayThanhToan', width: 150, render: formatDateTime },
    { title: 'Ghi chú', dataIndex: 'ghiChu', render: (value: string | null) => value ?? '—' },
    {
      title: '',
      key: 'action',
      width: 130,
      render: (_, item) =>
        item.trangThai === TrangThaiPhi.ChuaThanhToan ? (
          <Space size={4}>
            <Popconfirm
              title={`Thu ${formatMoney(item.soTien)} của ${item.hoTenBanDoc}?`}
              okText="Thu phí"
              cancelText="Không"
              onConfirm={() => pay.mutate(item.maKhoanPhi)}
            >
              <Button size="small" type="primary" loading={pay.isPending && pay.variables === item.maKhoanPhi}>
                Thu
              </Button>
            </Popconfirm>
            {isAdmin && (
              <Button size="small" onClick={() => setWaiving(item)}>
                Miễn
              </Button>
            )}
          </Space>
        ) : null,
    },
  ];

  return (
    <>
      <PageHeader title="Khoản phí" />
      <div className="filter-bar">
        <Select
          allowClear
          placeholder="Tất cả trạng thái"
          style={{ width: 180 }}
          options={enumOptions(trangThaiPhiMeta)}
          value={trangThai}
          onChange={(value) => {
            setTrangThai(value);
            reset();
          }}
        />
        <Select
          allowClear
          placeholder="Tất cả loại phí"
          style={{ width: 160 }}
          options={enumOptions(loaiPhiMeta)}
          value={loaiPhi}
          onChange={(value) => {
            setLoaiPhi(value);
            reset();
          }}
        />
        {maBanDoc && (
          <Tag
            closable
            style={{ alignSelf: 'center', margin: 0 }}
            onClose={() => {
              setSearchParams({});
              reset();
            }}
          >
            Theo bạn đọc #{maBanDoc}
          </Tag>
        )}
      </div>
      {fees.isError && <ErrorNotice error={fees.error} onRetry={() => void fees.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maKhoanPhi"
          columns={columns}
          dataSource={fees.data?.items}
          loading={fees.isPending || fees.isPlaceholderData}
          pagination={tablePagination(fees.data?.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: 'Không có khoản phí phù hợp' }}
        />
      </Card>
      <WaiveModal fee={waiving} onClose={() => setWaiving(null)} />
    </>
  );
}
