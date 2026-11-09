import { LeftOutlined } from '@ant-design/icons';
import {
  Alert,
  Button,
  Card,
  Col,
  Input,
  Modal,
  Progress,
  Radio,
  Row,
  Space,
  Switch,
  Table,
  type InputRef,
  type TableColumnsType,
} from 'antd';
import { useRef, useState } from 'react';
import { Link, useParams } from 'react-router';
import { inventoryApi } from '../../api/inventoryApi';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import PageSpin from '../../components/PageSpin';
import StatCard from '../../components/StatCard';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { CIRCULATION_KEYS } from '../../hooks/useCirculation';
import { useInventory } from '../../hooks/useManagement';
import { usePaging } from '../../hooks/usePaging';
import type { ChiTietKiemKe, DotKiemKe, KetQuaHoanTatKiemKe, QuetKiemKeRequest } from '../../types/management';
import {
  KetQuaKiemKe,
  TrangThaiKiemKe,
  enumOptions,
  ketQuaKiemKeMeta,
  trangThaiBanSaoMeta,
  trangThaiKiemKeMeta,
  type TrangThaiBanSao,
} from '../../utils/enums';
import { errorText } from '../../utils/errors';
import { formatDateTime, formatNumber } from '../../utils/format';
import NotFoundPage from '../public/NotFoundPage';

const DETAIL_PAGE_SIZE = 50;
const SCAN_RESULTS = [KetQuaKiemKe.CoMat, KetQuaKiemKe.HuHong] as const;

const columns: TableColumnsType<ChiTietKiemKe> = [
  { title: 'Mã cá biệt', dataIndex: 'maCaBiet', width: 120 },
  { title: 'Tên sách', dataIndex: 'tenSach' },
  { title: 'Vị trí kệ', dataIndex: 'viTriKe', width: 110, render: (value: string | null) => value ?? '—' },
  {
    title: 'Hệ thống',
    dataIndex: 'trangThaiHeThong',
    width: 110,
    render: (value: TrangThaiBanSao) => <StatusTag meta={trangThaiBanSaoMeta} value={value} />,
  },
  {
    title: 'Kết quả',
    dataIndex: 'ketQua',
    width: 110,
    render: (value: KetQuaKiemKe | null) =>
      value === null ? <span style={{ color: 'var(--app-muted)' }}>Chưa quét</span> : <StatusTag meta={ketQuaKiemKeMeta} value={value} />,
  },
  { title: 'Thời gian quét', dataIndex: 'thoiGianQuet', width: 150, render: formatDateTime },
  { title: 'Ghi chú', dataIndex: 'ghiChu', render: (value: string | null) => value ?? '—' },
];

function CompleteModal({
  dot,
  open,
  onClose,
  onDone,
}: {
  dot: DotKiemKe;
  open: boolean;
  onClose: () => void;
  onDone: (result: KetQuaHoanTatKiemKe) => void;
}) {
  const [apply, setApply] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const notScanned = Math.max(0, dot.tongSoCanKiem - dot.soDaQuet);

  const complete = useAppMutation({
    mutationFn: () => inventoryApi.complete(dot.maDotKiemKe, { apDungThayDoi: apply }),
    invalidate: [['inventories'], ...CIRCULATION_KEYS],
    success: 'Đã hoàn tất đợt kiểm kê.',
    onSuccess: (result) => {
      onClose();
      onDone(result);
    },
    onError: setError,
  });

  return (
    <Modal
      open={open}
      title="Hoàn tất đợt kiểm kê"
      okText="Hoàn tất"
      cancelText="Đóng"
      confirmLoading={complete.isPending}
      onOk={() => {
        setError(null);
        complete.mutate();
      }}
      onCancel={onClose}
      destroyOnHidden
    >
      <ErrorNotice error={error} />
      {notScanned > 0 && (
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 12 }}
          title={`Còn ${formatNumber(notScanned)} bản chưa quét sẽ được ghi nhận là Thiếu.`}
        />
      )}
      <label style={{ display: 'flex', gap: 10, alignItems: 'flex-start', cursor: 'pointer' }}>
        <Switch checked={apply} onChange={setApply} />
        <span>
          <strong>Áp dụng thay đổi vào kho</strong>
          <br />
          <span style={{ color: 'var(--app-muted)' }}>
            Bản Thiếu chuyển sang Mất, bản Hư hỏng chuyển sang Hư hỏng. Không bật thì chỉ lưu kết quả kiểm kê.
          </span>
        </span>
      </label>
    </Modal>
  );
}

export default function InventoryDetailPage() {
  const { id } = useParams();
  const inventoryId = Number(id);
  const validId = Number.isInteger(inventoryId) && inventoryId > 0;
  const { page, pageSize, tablePagination } = usePaging(DETAIL_PAGE_SIZE);
  const detail = useInventory(validId ? inventoryId : undefined, { page, pageSize });

  const scanRef = useRef<InputRef>(null);
  const [code, setCode] = useState('');
  const [result, setResult] = useState<KetQuaKiemKe>(KetQuaKiemKe.CoMat);
  const [note, setNote] = useState('');
  const [lastScan, setLastScan] = useState<ChiTietKiemKe | null>(null);
  const [scanError, setScanError] = useState<string | null>(null);
  const [completing, setCompleting] = useState(false);
  const [summary, setSummary] = useState<KetQuaHoanTatKiemKe | null>(null);

  const focusScan = () => setTimeout(() => scanRef.current?.focus(), 0);

  const scan = useAppMutation({
    mutationFn: (body: QuetKiemKeRequest) => inventoryApi.scan(inventoryId, body),
    invalidate: [['inventories']],
    onSuccess: (data) => {
      setLastScan(data.chiTiet);
      setScanError(null);
      setCode('');
      setNote('');
      setResult(KetQuaKiemKe.CoMat);
      focusScan();
    },
    onError: (error) => {
      setLastScan(null);
      setScanError(errorText(error));
      focusScan();
    },
  });

  if (!validId) return <NotFoundPage />;
  if (detail.isPending) return <PageSpin />;
  if (detail.isError) return <ErrorNotice error={detail.error} onRetry={() => void detail.refetch()} />;

  const { dot, chiTiets } = detail.data;
  const running = dot.trangThai === TrangThaiKiemKe.DangThucHien;
  const percent = dot.tongSoCanKiem > 0 ? Math.round((dot.soDaQuet / dot.tongSoCanKiem) * 100) : 0;

  return (
    <>
      <Link to="/admin/inventories" style={{ color: 'var(--app-primary)' }}>
        <LeftOutlined /> Danh sách đợt kiểm kê
      </Link>
      <div style={{ marginTop: 8 }}>
        <PageHeader
          title={dot.tenDot}
          subtitle={
            <Space wrap size={8}>
              <StatusTag meta={trangThaiKiemKeMeta} value={dot.trangThai} />
              <span>Phạm vi: {dot.phamVi || 'Toàn kho'}</span>
              <span>Bắt đầu: {formatDateTime(dot.ngayBatDau)}</span>
              {dot.ngayKetThuc && <span>Kết thúc: {formatDateTime(dot.ngayKetThuc)}</span>}
            </Space>
          }
          extra={
            running ? (
              <Button type="primary" onClick={() => setCompleting(true)}>
                Hoàn tất đợt
              </Button>
            ) : undefined
          }
        />
      </div>

      <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
        <Col xs={12} md={8} xl={4}>
          <StatCard label="Cần kiểm" value={formatNumber(dot.tongSoCanKiem)} />
        </Col>
        <Col xs={12} md={8} xl={4}>
          <StatCard label="Đã quét" value={formatNumber(dot.soDaQuet)} />
        </Col>
        <Col xs={12} md={8} xl={4}>
          <StatCard label="Có mặt" value={formatNumber(dot.soCoMat)} />
        </Col>
        <Col xs={12} md={8} xl={4}>
          <StatCard label="Hư hỏng" value={formatNumber(dot.soHuHong)} />
        </Col>
        <Col xs={12} md={8} xl={4}>
          <StatCard label="Thiếu" value={formatNumber(dot.soThieu)} />
        </Col>
        <Col xs={12} md={8} xl={4}>
          <StatCard label="Thừa" value={formatNumber(dot.soThua)} />
        </Col>
      </Row>

      <Card style={{ marginBottom: 16 }}>
        <Progress percent={percent} format={() => `${dot.soDaQuet}/${dot.tongSoCanKiem}`} />

        {summary && (
          <Alert
            style={{ marginTop: 12 }}
            type="success"
            showIcon
            title="Đã hoàn tất đợt kiểm kê"
            description={
              summary.apDungThayDoi
                ? `Chuyển Mất: ${summary.soChuyenMat} · Chuyển Hư hỏng: ${summary.soChuyenHuHong} · Bỏ qua: ${summary.soBoQua} · Thu hồi lượt giữ: ${summary.soLuotGiuBiThuHoi}`
                : 'Chỉ lưu kết quả, không thay đổi trạng thái bản sao.'
            }
          />
        )}

        {running && (
          <div style={{ marginTop: 16 }}>
            <Row gutter={[12, 12]}>
              <Col xs={24} lg={10}>
                <Input.Search
                  ref={scanRef}
                  className="scan-input"
                  size="large"
                  autoFocus
                  placeholder="Quét mã cá biệt rồi nhấn Enter"
                  enterButton="Ghi nhận"
                  aria-label="Mã cá biệt"
                  value={code}
                  loading={scan.isPending}
                  onChange={(e) => setCode(e.target.value)}
                  onSearch={(value) => {
                    const maCaBiet = value.trim();
                    if (!maCaBiet) return;
                    scan.mutate({ maCaBiet, ketQua: result, ghiChu: note.trim() || null });
                  }}
                />
              </Col>
              <Col xs={24} sm={10} lg={6}>
                <Radio.Group
                  size="large"
                  optionType="button"
                  buttonStyle="solid"
                  options={enumOptions(ketQuaKiemKeMeta, SCAN_RESULTS)}
                  value={result}
                  onChange={(e) => {
                    setResult(e.target.value as KetQuaKiemKe);
                    focusScan();
                  }}
                />
              </Col>
              <Col xs={24} sm={14} lg={8}>
                <Input
                  size="large"
                  maxLength={300}
                  placeholder="Ghi chú (không bắt buộc)"
                  aria-label="Ghi chú"
                  value={note}
                  onChange={(e) => setNote(e.target.value)}
                />
              </Col>
            </Row>
            {scanError && <Alert style={{ marginTop: 12 }} type="error" showIcon title={scanError} />}
            {lastScan && (
              <Alert
                style={{ marginTop: 12 }}
                type={lastScan.ketQua === KetQuaKiemKe.CoMat ? 'success' : 'warning'}
                showIcon
                title={`${lastScan.maCaBiet} – ${lastScan.tenSach}: ${
                  lastScan.ketQua !== null ? ketQuaKiemKeMeta[lastScan.ketQua].label : ''
                }`}
              />
            )}
          </div>
        )}
      </Card>

      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maBanSao"
          size="small"
          columns={columns}
          dataSource={chiTiets.items}
          loading={detail.isPlaceholderData}
          pagination={tablePagination(chiTiets.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: 'Không có bản sao nào trong phạm vi kiểm kê' }}
        />
      </Card>

      <CompleteModal dot={dot} open={completing} onClose={() => setCompleting(false)} onDone={setSummary} />
    </>
  );
}
