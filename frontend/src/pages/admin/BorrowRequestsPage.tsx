import { Button, Card, Popconfirm, Select, Space, Table, type TableColumnsType } from 'antd';
import { useState } from 'react';
import { Link } from 'react-router';
import { borrowRequestsApi } from '../../api/borrowRequestsApi';
import ErrorNotice from '../../components/ErrorNotice';
import LoanSlipModal from '../../components/LoanSlipModal';
import PageHeader from '../../components/PageHeader';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { CIRCULATION_KEYS, useBorrowRequests } from '../../hooks/useCirculation';
import { usePaging } from '../../hooks/usePaging';
import type { YeuCauMuon } from '../../types/circulation';
import type { PhieuMuon } from '../../types/loans';
import { TrangThaiYeuCauMuon, enumOptions, trangThaiYeuCauMuonMeta } from '../../utils/enums';
import { formatDateTime } from '../../utils/format';

export default function BorrowRequestsPage() {
  const { page, pageSize, reset, tablePagination } = usePaging();
  const [trangThai, setTrangThai] = useState<TrangThaiYeuCauMuon | undefined>(TrangThaiYeuCauMuon.ChoNhan);
  const [slip, setSlip] = useState<PhieuMuon | null>(null);
  const [actionError, setActionError] = useState<unknown>(null);

  const requests = useBorrowRequests({ page, pageSize, trangThai });

  const fulfill = useAppMutation({
    mutationFn: borrowRequestsApi.fulfill,
    invalidate: CIRCULATION_KEYS,
    success: 'Đã giao sách và lập phiếu mượn.',
    onSuccess: (loan) => {
      setActionError(null);
      setSlip(loan);
    },
    onError: setActionError,
  });

  const cancel = useAppMutation({
    mutationFn: borrowRequestsApi.cancel,
    invalidate: CIRCULATION_KEYS,
    success: 'Đã hủy yêu cầu mượn.',
    onSuccess: () => setActionError(null),
    onError: setActionError,
  });

  const columns: TableColumnsType<YeuCauMuon> = [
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
      title: 'Sách',
      dataIndex: 'tenSach',
      render: (value: string, item) => (
        <>
          {value}
          <div style={{ fontSize: 12, color: 'var(--app-muted)' }}>{item.maCaBiet}</div>
        </>
      ),
    },
    { title: 'Ngày yêu cầu', dataIndex: 'ngayYeuCau', width: 150, render: formatDateTime },
    { title: 'Hạn nhận', dataIndex: 'hanNhan', width: 150, render: formatDateTime },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 110,
      render: (value: TrangThaiYeuCauMuon) => <StatusTag meta={trangThaiYeuCauMuonMeta} value={value} />,
    },
    {
      title: '',
      key: 'action',
      width: 170,
      render: (_, item) =>
        item.trangThai === TrangThaiYeuCauMuon.ChoNhan ? (
          <Space size={4}>
            <Popconfirm
              title="Giao sách và lập phiếu mượn?"
              okText="Giao sách"
              cancelText="Không"
              onConfirm={() => fulfill.mutate(item.maYeuCau)}
            >
              <Button size="small" type="primary" loading={fulfill.isPending && fulfill.variables === item.maYeuCau}>
                Giao sách
              </Button>
            </Popconfirm>
            <Popconfirm
              title="Hủy yêu cầu mượn này?"
              okText="Hủy yêu cầu"
              cancelText="Không"
              okButtonProps={{ danger: true }}
              onConfirm={() => cancel.mutate(item.maYeuCau)}
            >
              <Button size="small" danger loading={cancel.isPending && cancel.variables === item.maYeuCau}>
                Hủy
              </Button>
            </Popconfirm>
          </Space>
        ) : null,
    },
  ];

  return (
    <>
      <PageHeader title="Yêu cầu mượn trực tuyến" />
      <div className="filter-bar">
        <Select
          allowClear
          placeholder="Tất cả trạng thái"
          style={{ width: 180 }}
          options={enumOptions(trangThaiYeuCauMuonMeta)}
          value={trangThai}
          onChange={(value) => {
            setTrangThai(value);
            reset();
          }}
        />
      </div>
      <ErrorNotice error={actionError} />
      {requests.isError && <ErrorNotice error={requests.error} onRetry={() => void requests.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maYeuCau"
          columns={columns}
          dataSource={requests.data?.items}
          loading={requests.isPending || requests.isPlaceholderData}
          pagination={tablePagination(requests.data?.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: 'Không có yêu cầu mượn phù hợp' }}
        />
      </Card>
      <LoanSlipModal loan={slip} onClose={() => setSlip(null)} />
    </>
  );
}
