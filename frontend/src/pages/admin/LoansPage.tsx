import { PrinterOutlined } from '@ant-design/icons';
import { Button, Card, DatePicker, Popconfirm, Select, Space, Table, Tag, type TableColumnsType } from 'antd';
import type { Dayjs } from 'dayjs';
import { useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { loansApi } from '../../api/loansApi';
import ErrorNotice from '../../components/ErrorNotice';
import LoanSlipModal from '../../components/LoanSlipModal';
import PageHeader from '../../components/PageHeader';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { CIRCULATION_KEYS } from '../../hooks/useCirculation';
import { useLoanList } from '../../hooks/useLoans';
import { usePaging } from '../../hooks/usePaging';
import type { ChiTietMuon, PhieuMuon } from '../../types/loans';
import {
  TrangThaiChiTietMuon,
  enumOptions,
  nguonPhieuMuonMeta,
  tinhTrangKhiTraMeta,
  trangThaiChiTietMuonMeta,
  trangThaiPhieuMuonMeta,
  type NguonPhieuMuon,
  type TinhTrangKhiTra,
  type TrangThaiPhieuMuon,
} from '../../utils/enums';
import { DATE_FORMAT, formatDate, formatDateTime, formatMoney, toApiDate } from '../../utils/format';

const isActive = (item: ChiTietMuon) =>
  item.trangThai === TrangThaiChiTietMuon.DangMuon || item.trangThai === TrangThaiChiTietMuon.QuaHan;

function LoanItems({ loan }: { loan: PhieuMuon }) {
  const renew = useAppMutation({
    mutationFn: loansApi.renewItem,
    invalidate: CIRCULATION_KEYS,
    success: (data) => `Gia hạn thành công. Hạn trả mới: ${formatDate(data.hanTraMoi)}.`,
  });

  const reportLost = useAppMutation({
    mutationFn: loansApi.reportLost,
    invalidate: CIRCULATION_KEYS,
    success: (data) => `Đã báo mất. Tổng phí: ${formatMoney(data.tongPhi)}.`,
  });

  const columns: TableColumnsType<ChiTietMuon> = [
    { title: 'Mã cá biệt', dataIndex: 'maCaBiet', width: 120 },
    { title: 'Tên sách', dataIndex: 'tenSach' },
    { title: 'Hạn trả', dataIndex: 'hanTra', width: 110, render: formatDate },
    { title: 'Ngày trả', dataIndex: 'ngayTra', width: 150, render: formatDateTime },
    { title: 'Gia hạn', dataIndex: 'soLanGiaHan', width: 80, align: 'center' },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 110,
      render: (value: TrangThaiChiTietMuon) => <StatusTag meta={trangThaiChiTietMuonMeta} value={value} />,
    },
    {
      title: 'Tình trạng',
      dataIndex: 'tinhTrangKhiTra',
      width: 110,
      render: (value: TinhTrangKhiTra | null) => <StatusTag meta={tinhTrangKhiTraMeta} value={value} />,
    },
    {
      title: '',
      key: 'action',
      width: 150,
      render: (_, item) =>
        isActive(item) ? (
          <Space size={4}>
            <Button
              size="small"
              loading={renew.isPending && renew.variables === item.maChiTiet}
              onClick={() => renew.mutate(item.maChiTiet)}
            >
              Gia hạn
            </Button>
            <Popconfirm
              title="Báo mất cuốn sách này?"
              description="Hệ thống sẽ lập phí bồi thường và phí trễ hạn (nếu có)."
              okText="Báo mất"
              cancelText="Không"
              okButtonProps={{ danger: true }}
              onConfirm={() => reportLost.mutate(item.maChiTiet)}
            >
              <Button size="small" danger loading={reportLost.isPending && reportLost.variables === item.maChiTiet}>
                Báo mất
              </Button>
            </Popconfirm>
          </Space>
        ) : null,
    },
  ];

  return <Table rowKey="maChiTiet" size="small" columns={columns} dataSource={loan.chiTiets} pagination={false} scroll={{ x: true }} />;
}

const OVERDUE_OPTIONS = [
  { value: 'true', label: 'Có cuốn quá hạn' },
  { value: 'false', label: 'Không quá hạn' },
];

export default function LoansPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const maBanDoc = Number(searchParams.get('maBanDoc')) || undefined;
  const { page, pageSize, reset, tablePagination } = usePaging();
  const [trangThai, setTrangThai] = useState<TrangThaiPhieuMuon>();
  const [quaHan, setQuaHan] = useState<string>();
  const [range, setRange] = useState<[Dayjs, Dayjs] | null>(null);
  const [slip, setSlip] = useState<PhieuMuon | null>(null);

  const loans = useLoanList({
    page,
    pageSize,
    trangThai,
    maBanDoc,
    quaHan: quaHan === undefined ? undefined : quaHan === 'true',
    from: toApiDate(range?.[0]),
    to: toApiDate(range?.[1]),
  });

  const columns: TableColumnsType<PhieuMuon> = [
    { title: 'Số phiếu', dataIndex: 'maPhieuMuon', width: 90, render: (value: number) => `#${value}` },
    {
      title: 'Bạn đọc',
      dataIndex: 'hoTenBanDoc',
      render: (value: string, loan) => (
        <>
          <Link to={`/admin/readers/${loan.maBanDoc}`} style={{ color: 'var(--app-primary)' }}>
            {value}
          </Link>
          <div style={{ fontSize: 12, color: 'var(--app-muted)' }}>{loan.soThe}</div>
        </>
      ),
    },
    { title: 'Ngày mượn', dataIndex: 'ngayMuon', width: 150, render: formatDateTime },
    {
      title: 'Số cuốn',
      key: 'soCuon',
      width: 80,
      align: 'center',
      render: (_, loan) => loan.chiTiets.length,
    },
    {
      title: 'Quá hạn',
      key: 'quaHan',
      width: 90,
      align: 'center',
      render: (_, loan) => {
        const count = loan.chiTiets.filter((c) => c.trangThai === TrangThaiChiTietMuon.QuaHan).length;
        return count > 0 ? <Tag color="red">{count}</Tag> : '—';
      },
    },
    {
      title: 'Nguồn',
      dataIndex: 'nguon',
      width: 100,
      render: (value: NguonPhieuMuon) => <StatusTag meta={nguonPhieuMuonMeta} value={value} />,
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 110,
      render: (value: TrangThaiPhieuMuon) => <StatusTag meta={trangThaiPhieuMuonMeta} value={value} />,
    },
    { title: 'Thủ thư', dataIndex: 'tenThuThu', width: 130 },
    {
      title: '',
      key: 'print',
      width: 56,
      render: (_, loan) => (
        <Button
          type="text"
          size="small"
          icon={<PrinterOutlined />}
          aria-label={`In phiếu ${loan.maPhieuMuon}`}
          onClick={() => setSlip(loan)}
        />
      ),
    },
  ];

  return (
    <>
      <PageHeader title="Phiếu mượn" subtitle="Mở rộng từng phiếu để xem chi tiết, gia hạn hoặc báo mất." />
      <div className="filter-bar">
        <Select
          allowClear
          placeholder="Trạng thái phiếu"
          style={{ width: 170 }}
          options={enumOptions(trangThaiPhieuMuonMeta)}
          value={trangThai}
          onChange={(value) => {
            setTrangThai(value);
            reset();
          }}
        />
        <Select
          allowClear
          placeholder="Tình trạng quá hạn"
          style={{ width: 180 }}
          options={OVERDUE_OPTIONS}
          value={quaHan}
          onChange={(value) => {
            setQuaHan(value);
            reset();
          }}
        />
        <DatePicker.RangePicker
          format={DATE_FORMAT}
          value={range}
          placeholder={['Mượn từ ngày', 'Đến ngày']}
          onChange={(value) => {
            setRange(value as [Dayjs, Dayjs] | null);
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
      {loans.isError && <ErrorNotice error={loans.error} onRetry={() => void loans.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maPhieuMuon"
          columns={columns}
          dataSource={loans.data?.items}
          loading={loans.isPending || loans.isPlaceholderData}
          pagination={tablePagination(loans.data?.totalItems)}
          expandable={{ expandedRowRender: (loan) => <LoanItems loan={loan} /> }}
          scroll={{ x: true }}
          locale={{ emptyText: 'Không có phiếu mượn phù hợp' }}
        />
      </Card>
      <LoanSlipModal loan={slip} onClose={() => setSlip(null)} />
    </>
  );
}
