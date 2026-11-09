import { Card, Table, type TableColumnsType } from 'antd';
import { Link } from 'react-router';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import StatusTag from '../../components/StatusTag';
import { useMyHistory } from '../../hooks/useMe';
import { usePaging } from '../../hooks/usePaging';
import type { LichSuMuon } from '../../types/loans';
import {
  tinhTrangKhiTraMeta,
  trangThaiChiTietMuonMeta,
  type TinhTrangKhiTra,
  type TrangThaiChiTietMuon,
} from '../../utils/enums';
import { formatDate, formatDateTime } from '../../utils/format';

const columns: TableColumnsType<LichSuMuon> = [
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
  { title: 'Ngày mượn', dataIndex: 'ngayMuon', width: 150, render: formatDateTime },
  { title: 'Hạn trả', dataIndex: 'hanTra', width: 110, render: formatDate },
  { title: 'Ngày trả', dataIndex: 'ngayTra', width: 150, render: formatDateTime },
  { title: 'Gia hạn', dataIndex: 'soLanGiaHan', width: 80, align: 'center' },
  {
    title: 'Trạng thái',
    dataIndex: 'trangThai',
    width: 120,
    render: (value: TrangThaiChiTietMuon) => <StatusTag meta={trangThaiChiTietMuonMeta} value={value} />,
  },
  {
    title: 'Tình trạng khi trả',
    dataIndex: 'tinhTrangKhiTra',
    width: 140,
    render: (value: TinhTrangKhiTra | null) => <StatusTag meta={tinhTrangKhiTraMeta} value={value} />,
  },
];

export default function MyHistoryPage() {
  const { page, pageSize, tablePagination } = usePaging();
  const history = useMyHistory({ page, pageSize });

  return (
    <>
      <PageHeader title="Lịch sử mượn" />
      {history.isError && <ErrorNotice error={history.error} onRetry={() => void history.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maChiTiet"
          columns={columns}
          dataSource={history.data?.items}
          loading={history.isPending || history.isPlaceholderData}
          pagination={tablePagination(history.data?.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: 'Chưa có lịch sử mượn' }}
        />
      </Card>
    </>
  );
}
