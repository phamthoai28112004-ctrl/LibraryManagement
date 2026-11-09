import { DownloadOutlined } from '@ant-design/icons';
import {
  Button,
  Card,
  Col,
  DatePicker,
  Empty,
  InputNumber,
  Radio,
  Row,
  Segmented,
  Space,
  Spin,
  Table,
  Tabs,
  type TableColumnsType,
} from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { Bar, BarChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { reportsApi } from '../../api/reportsApi';
import BarChartCard from '../../components/BarChartCard';
import ChartTooltip from '../../components/ChartTooltip';
import ErrorNotice from '../../components/ErrorNotice';
import MoneyText from '../../components/MoneyText';
import PageHeader from '../../components/PageHeader';
import StatCard from '../../components/StatCard';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useFeeReport, useLoanReport, useOverdueReport, useTopBooksReport } from '../../hooks/useManagement';
import { usePaging } from '../../hooks/usePaging';
import type {
  BaoCaoPhiTheoLoai,
  BaoCaoQuaHan,
  ReportExportType,
  ReportGroupBy,
  ReportRangeParams,
} from '../../types/management';
import { chartTheme, formatCompact } from '../../utils/chartTheme';
import { saveBlob } from '../../utils/download';
import { loaiPhiMeta, type LoaiPhi } from '../../utils/enums';
import { DATE_FORMAT, formatDate, formatDateTime, formatMoney, toApiDate } from '../../utils/format';

const AXIS_TICK = { fill: chartTheme.axisText, fontSize: 12 };
const DEFAULT_TOP = 10;
const MAX_TOP = 100;

function rangePresets(): { label: string; value: [Dayjs, Dayjs] }[] {
  const today = dayjs();
  return [
    { label: '7 ngày qua', value: [today.subtract(6, 'day'), today] },
    { label: '30 ngày qua', value: [today.subtract(29, 'day'), today] },
    { label: '90 ngày qua', value: [today.subtract(89, 'day'), today] },
    { label: 'Năm nay', value: [today.startOf('year'), today] },
  ];
}

interface ExportButtonProps {
  type: ReportExportType;
  range?: ReportRangeParams;
  groupBy?: ReportGroupBy;
  top?: number;
}

function ExportButton({ type, range, groupBy, top }: ExportButtonProps) {
  const exportFile = useAppMutation({
    mutationFn: () => reportsApi.exportExcel({ type, ...range, groupBy, top }),
    success: 'Đã xuất file Excel.',
    onSuccess: ({ blob, fileName }) => saveBlob(blob, fileName ?? `bao-cao-${type}.xlsx`),
  });

  return (
    <Button size="small" icon={<DownloadOutlined />} loading={exportFile.isPending} onClick={() => exportFile.mutate()}>
      Xuất Excel
    </Button>
  );
}

function LoansTab({ range }: { range: ReportRangeParams }) {
  const [groupBy, setGroupBy] = useState<ReportGroupBy>('day');
  const report = useLoanReport({ ...range, groupBy });

  const data = report.data?.map((d) => ({
    key: d.ky,
    label: groupBy === 'day' ? dayjs(d.ky).format('DD/MM') : dayjs(`${d.ky}-01`).format('MM/YYYY'),
    value: d.soLuot,
  }));

  return (
    <>
      {report.isError && <ErrorNotice error={report.error} onRetry={() => void report.refetch()} />}
      <BarChartCard
        title="Lượt mượn theo thời gian"
        seriesName="Lượt mượn"
        categoryHeader={groupBy === 'day' ? 'Ngày' : 'Tháng'}
        data={data}
        loading={report.isPending || report.isPlaceholderData}
        extra={
          <>
            <Radio.Group
              size="small"
              optionType="button"
              value={groupBy}
              onChange={(e) => setGroupBy(e.target.value as ReportGroupBy)}
              options={[
                { value: 'day', label: 'Theo ngày' },
                { value: 'month', label: 'Theo tháng' },
              ]}
            />
            <ExportButton type="loans" range={range} groupBy={groupBy} />
          </>
        }
      />
    </>
  );
}

function TopBooksTab({ range }: { range: ReportRangeParams }) {
  const [top, setTop] = useState(DEFAULT_TOP);
  const report = useTopBooksReport({ ...range, top });

  const data = report.data?.map((d) => ({ key: String(d.maDauSach), label: d.tenSach, value: d.soLuotMuon }));

  return (
    <>
      {report.isError && <ErrorNotice error={report.error} onRetry={() => void report.refetch()} />}
      <BarChartCard
        horizontal
        title="Sách được mượn nhiều"
        seriesName="Lượt mượn"
        categoryHeader="Tên sách"
        data={data}
        loading={report.isPending || report.isPlaceholderData}
        extra={
          <>
            <Space size={4}>
              <span>Top</span>
              <InputNumber
                size="small"
                min={1}
                max={MAX_TOP}
                precision={0}
                style={{ width: 64 }}
                aria-label="Số đầu sách"
                value={top}
                onChange={(value) => {
                  if (value) setTop(value);
                }}
              />
            </Space>
            <ExportButton type="top-books" range={range} top={top} />
          </>
        }
      />
    </>
  );
}

const overdueColumns: TableColumnsType<BaoCaoQuaHan> = [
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
  {
    title: 'Bạn đọc',
    dataIndex: 'hoTenBanDoc',
    render: (value: string, item) => (
      <>
        <Link to={`/admin/readers/${item.maBanDoc}`} style={{ color: 'var(--app-primary)' }}>
          {value}
        </Link>
        <div style={{ fontSize: 12, color: 'var(--app-muted)' }}>{item.soThe}</div>
      </>
    ),
  },
  { title: 'Điện thoại', dataIndex: 'soDienThoai', width: 120, render: (value: string | null) => value ?? '—' },
  { title: 'Ngày mượn', dataIndex: 'ngayMuon', width: 150, render: formatDateTime },
  { title: 'Hạn trả', dataIndex: 'hanTra', width: 110, render: formatDate },
  { title: 'Số ngày trễ', dataIndex: 'soNgayTre', width: 100, align: 'center' },
  {
    title: 'Phí dự kiến',
    dataIndex: 'phiTreHanDuKien',
    width: 120,
    align: 'right',
    render: (value: number) => <MoneyText value={value} danger strong />,
  },
];

function OverdueTab() {
  const { page, pageSize, tablePagination } = usePaging();
  const report = useOverdueReport({ page, pageSize });

  return (
    <>
      {report.isError && <ErrorNotice error={report.error} onRetry={() => void report.refetch()} />}
      <Card
        title="Sách quá hạn hiện tại"
        extra={<ExportButton type="overdue" />}
        styles={{ body: { padding: 0 } }}
      >
        <Table
          rowKey="maChiTiet"
          columns={overdueColumns}
          dataSource={report.data?.items}
          loading={report.isPending || report.isPlaceholderData}
          pagination={tablePagination(report.data?.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: 'Không có sách quá hạn' }}
        />
      </Card>
    </>
  );
}

const FEE_SERIES = [
  { key: 'daThu', name: 'Đã thu', color: chartTheme.series[0] },
  { key: 'chuaThu', name: 'Chưa thu', color: chartTheme.series[1] },
  { key: 'mien', name: 'Miễn', color: chartTheme.series[2] },
] as const;

const feeColumns: TableColumnsType<BaoCaoPhiTheoLoai> = [
  {
    title: 'Loại phí',
    dataIndex: 'loaiPhi',
    render: (value: LoaiPhi) => loaiPhiMeta[value].label,
  },
  ...FEE_SERIES.map((series) => ({
    title: series.name,
    dataIndex: series.key,
    width: 150,
    align: 'right' as const,
    render: (value: number) => <MoneyText value={value} />,
  })),
];

function FeesTab({ range }: { range: ReportRangeParams }) {
  const [view, setView] = useState<'chart' | 'table'>('chart');
  const report = useFeeReport(range);

  const chartData = useMemo(
    () => report.data?.theoLoai.map((row) => ({ ...row, label: loaiPhiMeta[row.loaiPhi].label })),
    [report.data],
  );
  const hasData = report.data && report.data.tongDaThu + report.data.tongChuaThu + report.data.tongMien > 0;

  return (
    <>
      {report.isError && <ErrorNotice error={report.error} onRetry={() => void report.refetch()} />}
      <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
        <Col xs={24} sm={8}>
          <StatCard label="Tổng đã thu" value={formatMoney(report.data?.tongDaThu)} />
        </Col>
        <Col xs={24} sm={8}>
          <StatCard label="Tổng chưa thu" value={formatMoney(report.data?.tongChuaThu)} />
        </Col>
        <Col xs={24} sm={8}>
          <StatCard label="Tổng đã miễn" value={formatMoney(report.data?.tongMien)} />
        </Col>
      </Row>
      <Card
        title="Phí theo loại"
        extra={
          <Space wrap>
            <ExportButton type="fees" range={range} />
            <Segmented
              size="small"
              value={view}
              onChange={setView}
              options={[
                { value: 'chart', label: 'Biểu đồ' },
                { value: 'table', label: 'Bảng' },
              ]}
            />
          </Space>
        }
      >
        <Spin spinning={report.isPending || report.isPlaceholderData}>
          {!hasData ? (
            <Empty style={{ padding: 32 }} description="Chưa có khoản phí trong khoảng thời gian này" />
          ) : view === 'chart' ? (
            <ResponsiveContainer width="100%" height={300}>
              <BarChart data={chartData} margin={{ top: 8, right: 8, bottom: 0, left: 0 }}>
                <CartesianGrid vertical={false} stroke={chartTheme.grid} />
                <XAxis dataKey="label" tickLine={false} axisLine={{ stroke: chartTheme.grid }} tick={AXIS_TICK} />
                <YAxis tickLine={false} axisLine={false} tick={AXIS_TICK} width={56} tickFormatter={formatCompact} />
                <Tooltip
                  cursor={{ fill: chartTheme.hover }}
                  itemSorter={(item) => FEE_SERIES.findIndex((series) => series.key === item.dataKey)}
                  content={<ChartTooltip formatValue={formatMoney} />}
                />
                <Legend
                  verticalAlign="top"
                  align="left"
                  iconType="square"
                  itemSorter={null}
                  iconSize={10}
                  wrapperStyle={{ paddingBottom: 8 }}
                  formatter={(value: string) => <span style={{ color: chartTheme.labelText }}>{value}</span>}
                />
                {FEE_SERIES.map((series) => (
                  <Bar
                    key={series.key}
                    dataKey={series.key}
                    name={series.name}
                    stackId="fees"
                    fill={series.color}
                    stroke={chartTheme.surface}
                    strokeWidth={2}
                    maxBarSize={48}
                  />
                ))}
              </BarChart>
            </ResponsiveContainer>
          ) : (
            <Table
              rowKey="loaiPhi"
              size="small"
              columns={feeColumns}
              dataSource={report.data?.theoLoai}
              pagination={false}
              scroll={{ x: true }}
            />
          )}
        </Spin>
      </Card>
    </>
  );
}

const TAB_KEYS = ['loans', 'top-books', 'overdue', 'fees'];

export default function ReportsPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const presets = useMemo(() => rangePresets(), []);
  const [dates, setDates] = useState<[Dayjs, Dayjs]>(presets[1].value);

  const range: ReportRangeParams = { from: toApiDate(dates[0]), to: toApiDate(dates[1]) };
  const tabParam = searchParams.get('tab');
  const activeTab = tabParam && TAB_KEYS.includes(tabParam) ? tabParam : 'loans';

  return (
    <>
      <PageHeader title="Thống kê" />
      <div className="filter-bar">
        <DatePicker.RangePicker
          format={DATE_FORMAT}
          allowClear={false}
          presets={presets}
          value={dates}
          aria-label="Khoảng thời gian"
          onChange={(value) => {
            if (value?.[0] && value[1]) setDates([value[0], value[1]]);
          }}
        />
      </div>
      <Tabs
        activeKey={activeTab}
        onChange={(key) => setSearchParams({ tab: key }, { replace: true })}
        items={[
          { key: 'loans', label: 'Lượt mượn', children: <LoansTab range={range} /> },
          { key: 'top-books', label: 'Sách mượn nhiều', children: <TopBooksTab range={range} /> },
          { key: 'overdue', label: 'Quá hạn', children: <OverdueTab /> },
          { key: 'fees', label: 'Phí', children: <FeesTab range={range} /> },
        ]}
      />
    </>
  );
}
