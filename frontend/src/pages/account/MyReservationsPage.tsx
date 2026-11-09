import { Button, Card, Popconfirm, Table, type TableColumnsType } from 'antd';
import { Link } from 'react-router';
import { reservationsApi } from '../../api/reservationsApi';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { CIRCULATION_KEYS, useMyReservations } from '../../hooks/useCirculation';
import { usePaging } from '../../hooks/usePaging';
import type { DatTruoc } from '../../types/circulation';
import { TrangThaiDatTruoc, trangThaiDatTruocMeta } from '../../utils/enums';
import { formatDateTime } from '../../utils/format';

export default function MyReservationsPage() {
  const { page, pageSize, tablePagination } = usePaging();
  const reservations = useMyReservations({ page, pageSize });

  const cancel = useAppMutation({
    mutationFn: reservationsApi.cancel,
    invalidate: CIRCULATION_KEYS,
    success: 'Đã hủy đặt trước.',
  });

  const columns: TableColumnsType<DatTruoc> = [
    {
      title: 'Sách',
      dataIndex: 'tenSach',
      render: (value: string, item) => (
        <Link to={`/books/${item.maDauSach}`} style={{ color: 'var(--app-primary)' }}>
          {value}
        </Link>
      ),
    },
    { title: 'Ngày đặt', dataIndex: 'ngayDat', width: 150, render: formatDateTime },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 130,
      render: (value: TrangThaiDatTruoc) => <StatusTag meta={trangThaiDatTruocMeta} value={value} />,
    },
    {
      title: 'Vị trí chờ',
      dataIndex: 'viTri',
      width: 90,
      align: 'center',
      render: (value: number | null) => value ?? '—',
    },
    {
      title: 'Bản giữ cho bạn',
      key: 'giu',
      width: 190,
      render: (_, item) =>
        item.trangThai === TrangThaiDatTruoc.DangGiuSach ? (
          <>
            <strong>{item.maCaBietGiu}</strong>
            <div style={{ fontSize: 12, color: '#d46b08' }}>Nhận trước {formatDateTime(item.hanGiu)}</div>
          </>
        ) : (
          '—'
        ),
    },
    {
      title: '',
      key: 'action',
      width: 80,
      render: (_, item) =>
        item.trangThai === TrangThaiDatTruoc.DangCho || item.trangThai === TrangThaiDatTruoc.DangGiuSach ? (
          <Popconfirm
            title="Hủy đặt trước này?"
            okText="Hủy đặt trước"
            cancelText="Không"
            okButtonProps={{ danger: true }}
            onConfirm={() => cancel.mutate(item.maDatTruoc)}
          >
            <Button size="small" danger loading={cancel.isPending && cancel.variables === item.maDatTruoc}>
              Hủy
            </Button>
          </Popconfirm>
        ) : null,
    },
  ];

  return (
    <>
      <PageHeader title="Đặt trước" subtitle="Khi có sách được giữ cho bạn, hệ thống sẽ gửi thông báo." />
      {reservations.isError && <ErrorNotice error={reservations.error} onRetry={() => void reservations.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maDatTruoc"
          columns={columns}
          dataSource={reservations.data?.items}
          loading={reservations.isPending || reservations.isPlaceholderData}
          pagination={tablePagination(reservations.data?.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: 'Bạn chưa đặt trước cuốn sách nào' }}
        />
      </Card>
    </>
  );
}
