import {
  BookOutlined,
  ContainerOutlined,
  CopyOutlined,
  DollarOutlined,
  TeamOutlined,
  WarningOutlined,
} from '@ant-design/icons';
import { Col, Row } from 'antd';
import dayjs from 'dayjs';
import BarChartCard from '../../components/BarChartCard';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import PageSpin from '../../components/PageSpin';
import StatCard from '../../components/StatCard';
import { useDashboard } from '../../hooks/useManagement';
import { formatMoney, formatNumber } from '../../utils/format';

export default function DashboardPage() {
  const dashboard = useDashboard();

  if (dashboard.isPending) return <PageSpin />;
  if (dashboard.isError) return <ErrorNotice error={dashboard.error} onRetry={() => void dashboard.refetch()} />;

  const data = dashboard.data;

  return (
    <>
      <PageHeader title="Tổng quan" subtitle="Số liệu hiện tại của thư viện." />
      <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
        <Col xs={12} md={8} xl={4}>
          <StatCard label="Đầu sách" value={formatNumber(data.tongDauSach)} icon={<BookOutlined />} to="/admin/books" />
        </Col>
        <Col xs={12} md={8} xl={4}>
          <StatCard label="Bản sao" value={formatNumber(data.tongBanSao)} icon={<CopyOutlined />} />
        </Col>
        <Col xs={12} md={8} xl={4}>
          <StatCard label="Bạn đọc" value={formatNumber(data.tongBanDoc)} icon={<TeamOutlined />} to="/admin/readers" />
        </Col>
        <Col xs={12} md={8} xl={4}>
          <StatCard
            label="Phiếu đang mượn"
            value={formatNumber(data.soPhieuDangMuon)}
            icon={<ContainerOutlined />}
            to="/admin/loans"
          />
        </Col>
        <Col xs={12} md={8} xl={4}>
          <StatCard
            label="Cuốn quá hạn"
            value={formatNumber(data.soCuonQuaHan)}
            icon={<WarningOutlined />}
            to="/admin/reports?tab=overdue"
          />
        </Col>
        <Col xs={12} md={8} xl={4}>
          <StatCard
            label="Phí chưa thu"
            value={formatMoney(data.phiChuaThu)}
            icon={<DollarOutlined />}
            to="/admin/fees"
          />
        </Col>
      </Row>

      <BarChartCard
        title="Lượt mượn 30 ngày gần nhất"
        seriesName="Lượt mượn"
        categoryHeader="Ngày"
        data={data.luotMuon30Ngay.map((d) => ({
          key: d.ky,
          label: dayjs(d.ky).format('DD/MM'),
          value: d.soLuot,
        }))}
        emptyText="Chưa có lượt mượn trong 30 ngày gần nhất"
      />
    </>
  );
}
