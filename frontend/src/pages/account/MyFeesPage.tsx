import { Alert, Card, Table, type TableColumnsType } from 'antd';
import ErrorNotice from '../../components/ErrorNotice';
import MoneyText from '../../components/MoneyText';
import PageHeader from '../../components/PageHeader';
import StatusTag from '../../components/StatusTag';
import { useMyFees } from '../../hooks/useMe';
import type { KhoanPhi } from '../../types/circulation';
import { TrangThaiPhi, loaiPhiMeta, trangThaiPhiMeta, type LoaiPhi } from '../../utils/enums';
import { formatDateTime, formatMoney } from '../../utils/format';

// Lấy trọn một lần để tính đúng tổng chưa thanh toán; API giới hạn tối đa 100 dòng mỗi trang.
const MAX_ROWS = 100;

const columns: TableColumnsType<KhoanPhi> = [
  {
    title: 'Loại phí',
    dataIndex: 'loaiPhi',
    width: 110,
    render: (value: LoaiPhi) => <StatusTag meta={loaiPhiMeta} value={value} />,
  },
  {
    title: 'Sách',
    dataIndex: 'tenSach',
    render: (value: string | null, item) => (value ? `${value} (${item.maCaBiet})` : '—'),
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
];

export default function MyFeesPage() {
  const fees = useMyFees({ page: 1, pageSize: MAX_ROWS });
  const unpaid = (fees.data?.items ?? [])
    .filter((f) => f.trangThai === TrangThaiPhi.ChuaThanhToan)
    .reduce((sum, f) => sum + f.soTien, 0);

  return (
    <>
      <PageHeader title="Khoản phí" />
      {fees.isError && <ErrorNotice error={fees.error} onRetry={() => void fees.refetch()} />}
      {fees.data &&
        (unpaid > 0 ? (
          <Alert
            type="warning"
            showIcon
            style={{ marginBottom: 16 }}
            title={`Bạn còn ${formatMoney(unpaid)} chưa thanh toán`}
            description="Vui lòng thanh toán tại quầy thủ thư. Bạn không thể mượn thêm sách khi còn khoản phí chưa thanh toán."
          />
        ) : (
          <Alert type="success" showIcon style={{ marginBottom: 16 }} title="Bạn không có khoản phí nào chưa thanh toán." />
        ))}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maKhoanPhi"
          columns={columns}
          dataSource={fees.data?.items}
          loading={fees.isPending}
          pagination={{ pageSize: 20, hideOnSinglePage: true }}
          scroll={{ x: true }}
          locale={{ emptyText: 'Không có khoản phí nào' }}
        />
      </Card>
    </>
  );
}
