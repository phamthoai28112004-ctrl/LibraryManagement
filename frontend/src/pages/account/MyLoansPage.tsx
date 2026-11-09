import { Button, Card, Popconfirm, Table, Tooltip, type TableColumnsType } from 'antd';
import { Link } from 'react-router';
import { loansApi } from '../../api/loansApi';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { CIRCULATION_KEYS } from '../../hooks/useCirculation';
import { useMyLoans } from '../../hooks/useMe';
import type { SachDangMuon } from '../../types/loans';
import { TrangThaiChiTietMuon, trangThaiChiTietMuonMeta } from '../../utils/enums';
import { daysFromToday, formatDate, formatDateTime } from '../../utils/format';

/** Số ngày còn lại mà từ đó tô cam (SPEC: còn ≤ 2 ngày). */
const DUE_SOON_DAYS = 2;

function isOverdue(item: SachDangMuon): boolean {
  return item.trangThai === TrangThaiChiTietMuon.QuaHan || item.soNgayTre > 0;
}

function rowClass(item: SachDangMuon): string {
  if (isOverdue(item)) return 'row-overdue';
  return daysFromToday(item.hanTra) <= DUE_SOON_DAYS ? 'row-due-soon' : '';
}

function DueNote({ item }: { item: SachDangMuon }) {
  if (isOverdue(item)) return <div style={{ color: '#cf1322', fontSize: 12 }}>Trễ {item.soNgayTre} ngày</div>;
  const days = daysFromToday(item.hanTra);
  return (
    <div style={{ color: days <= DUE_SOON_DAYS ? '#d46b08' : 'var(--app-muted)', fontSize: 12 }}>
      {days === 0 ? 'Hết hạn hôm nay' : `Còn ${days} ngày`}
    </div>
  );
}

export default function MyLoansPage() {
  const loans = useMyLoans();

  const renew = useAppMutation({
    mutationFn: loansApi.renewItem,
    invalidate: CIRCULATION_KEYS,
    success: (data) => `Gia hạn thành công. Hạn trả mới: ${formatDate(data.hanTraMoi)}.`,
  });

  const columns: TableColumnsType<SachDangMuon> = [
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
    {
      title: 'Hạn trả',
      dataIndex: 'hanTra',
      width: 130,
      render: (value: string, item) => (
        <>
          {formatDate(value)}
          <DueNote item={item} />
        </>
      ),
    },
    { title: 'Đã gia hạn', dataIndex: 'soLanGiaHan', width: 100, align: 'center' },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 120,
      render: (value: TrangThaiChiTietMuon) => <StatusTag meta={trangThaiChiTietMuonMeta} value={value} />,
    },
    {
      title: '',
      key: 'action',
      width: 110,
      render: (_, item) =>
        item.coTheGiaHan ? (
          <Popconfirm
            title="Gia hạn cuốn sách này?"
            okText="Gia hạn"
            cancelText="Hủy"
            onConfirm={() => renew.mutate(item.maChiTiet)}
          >
            <Button size="small" type="primary" loading={renew.isPending && renew.variables === item.maChiTiet}>
              Gia hạn
            </Button>
          </Popconfirm>
        ) : (
          <Tooltip title={item.lyDoKhongGiaHan ?? 'Không thể gia hạn'}>
            <Button size="small" disabled>
              Gia hạn
            </Button>
          </Tooltip>
        ),
    },
  ];

  return (
    <>
      <PageHeader title="Sách đang mượn" subtitle="Dòng đỏ là sách quá hạn, dòng cam là sách còn tối đa 2 ngày." />
      {loans.isError && <ErrorNotice error={loans.error} onRetry={() => void loans.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maChiTiet"
          columns={columns}
          dataSource={loans.data}
          loading={loans.isPending}
          pagination={false}
          rowClassName={rowClass}
          scroll={{ x: true }}
          locale={{ emptyText: 'Bạn không có sách đang mượn' }}
        />
      </Card>
    </>
  );
}
