import { Button, Card, Popconfirm, Select, Table, Tag, type TableColumnsType } from 'antd';
import { useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { reservationsApi } from '../../api/reservationsApi';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { CIRCULATION_KEYS, useReservations } from '../../hooks/useCirculation';
import { usePaging } from '../../hooks/usePaging';
import type { DatTruoc } from '../../types/circulation';
import { TrangThaiDatTruoc, enumOptions, trangThaiDatTruocMeta } from '../../utils/enums';
import { formatDateTime } from '../../utils/format';

export default function ReservationsPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const maDauSach = Number(searchParams.get('maDauSach')) || undefined;
  const { page, pageSize, reset, tablePagination } = usePaging();
  const [trangThai, setTrangThai] = useState<TrangThaiDatTruoc>();

  const reservations = useReservations({ page, pageSize, trangThai, maDauSach });

  const cancel = useAppMutation({
    mutationFn: reservationsApi.cancel,
    invalidate: CIRCULATION_KEYS,
    success: 'Đã hủy đặt trước.',
  });

  const columns: TableColumnsType<DatTruoc> = [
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
        <Link to={`/admin/books/${item.maDauSach}`} style={{ color: 'var(--app-primary)' }}>
          {value}
        </Link>
      ),
    },
    { title: 'Ngày đặt', dataIndex: 'ngayDat', width: 150, render: formatDateTime },
    {
      title: 'Vị trí chờ',
      dataIndex: 'viTri',
      width: 90,
      align: 'center',
      render: (value: number | null) => value ?? '—',
    },
    {
      title: 'Bản đang giữ',
      key: 'giu',
      width: 170,
      render: (_, item) =>
        item.maCaBietGiu ? (
          <>
            <strong>{item.maCaBietGiu}</strong>
            <div style={{ fontSize: 12, color: 'var(--app-muted)' }}>Đến {formatDateTime(item.hanGiu)}</div>
          </>
        ) : (
          '—'
        ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 130,
      render: (value: TrangThaiDatTruoc) => <StatusTag meta={trangThaiDatTruocMeta} value={value} />,
    },
    {
      title: '',
      key: 'action',
      width: 80,
      render: (_, item) =>
        item.trangThai === TrangThaiDatTruoc.DangCho || item.trangThai === TrangThaiDatTruoc.DangGiuSach ? (
          <Popconfirm
            title="Hủy đặt trước này?"
            description={
              item.trangThai === TrangThaiDatTruoc.DangGiuSach
                ? 'Bản sao đang giữ sẽ được chuyển cho người kế tiếp hoặc trả về kho.'
                : undefined
            }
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
      <PageHeader title="Đặt trước" />
      <div className="filter-bar">
        <Select
          allowClear
          placeholder="Tất cả trạng thái"
          style={{ width: 180 }}
          options={enumOptions(trangThaiDatTruocMeta)}
          value={trangThai}
          onChange={(value) => {
            setTrangThai(value);
            reset();
          }}
        />
        {maDauSach && (
          <Tag
            closable
            style={{ alignSelf: 'center', margin: 0 }}
            onClose={() => {
              setSearchParams({});
              reset();
            }}
          >
            Theo đầu sách #{maDauSach}
          </Tag>
        )}
      </div>
      {reservations.isError && <ErrorNotice error={reservations.error} onRetry={() => void reservations.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maDatTruoc"
          columns={columns}
          dataSource={reservations.data?.items}
          loading={reservations.isPending || reservations.isPlaceholderData}
          pagination={tablePagination(reservations.data?.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: 'Không có đặt trước phù hợp' }}
        />
      </Card>
    </>
  );
}
