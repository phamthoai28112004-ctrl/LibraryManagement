import { Button, Card, Popconfirm, Table, type TableColumnsType } from 'antd';
import { Link } from 'react-router';
import { borrowRequestsApi } from '../../api/borrowRequestsApi';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { CIRCULATION_KEYS, useMyBorrowRequests } from '../../hooks/useCirculation';
import { usePaging } from '../../hooks/usePaging';
import type { YeuCauMuon } from '../../types/circulation';
import { TrangThaiYeuCauMuon, trangThaiYeuCauMuonMeta } from '../../utils/enums';
import { formatDateTime } from '../../utils/format';

export default function MyRequestsPage() {
  const { page, pageSize, tablePagination } = usePaging();
  const requests = useMyBorrowRequests({ page, pageSize });

  const cancel = useAppMutation({
    mutationFn: borrowRequestsApi.cancel,
    invalidate: CIRCULATION_KEYS,
    success: 'Đã hủy yêu cầu mượn.',
  });

  const columns: TableColumnsType<YeuCauMuon> = [
    {
      title: 'Sách',
      dataIndex: 'tenSach',
      render: (value: string, item) => (
        <Link to={`/books/${item.maDauSach}`} style={{ color: 'var(--app-primary)' }}>
          {value}
        </Link>
      ),
    },
    { title: 'Mã cá biệt', dataIndex: 'maCaBiet', width: 120 },
    { title: 'Ngày yêu cầu', dataIndex: 'ngayYeuCau', width: 150, render: formatDateTime },
    { title: 'Hạn nhận sách', dataIndex: 'hanNhan', width: 150, render: formatDateTime },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 110,
      render: (value: TrangThaiYeuCauMuon) => <StatusTag meta={trangThaiYeuCauMuonMeta} value={value} />,
    },
    {
      title: '',
      key: 'action',
      width: 80,
      render: (_, item) =>
        item.trangThai === TrangThaiYeuCauMuon.ChoNhan ? (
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
        ) : null,
    },
  ];

  return (
    <>
      <PageHeader title="Yêu cầu mượn" subtitle="Đến quầy thủ thư để nhận sách trước hạn nhận." />
      {requests.isError && <ErrorNotice error={requests.error} onRetry={() => void requests.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maYeuCau"
          columns={columns}
          dataSource={requests.data?.items}
          loading={requests.isPending || requests.isPlaceholderData}
          pagination={tablePagination(requests.data?.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: 'Bạn chưa có yêu cầu mượn nào' }}
        />
      </Card>
    </>
  );
}
