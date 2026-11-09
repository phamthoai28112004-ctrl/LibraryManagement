import {
  Alert,
  Button,
  Card,
  Col,
  Descriptions,
  Input,
  InputNumber,
  Popconfirm,
  Radio,
  Row,
  Space,
  Table,
  Tag,
  type InputRef,
  type TableColumnsType,
} from 'antd';
import { useRef, useState } from 'react';
import { loansApi } from '../../api/loansApi';
import ErrorNotice from '../../components/ErrorNotice';
import MoneyText from '../../components/MoneyText';
import PageHeader from '../../components/PageHeader';
import { useAppMutation } from '../../hooks/useAppMutation';
import { CIRCULATION_KEYS } from '../../hooks/useCirculation';
import type { ReturnPreview } from '../../types/loans';
import { TinhTrangKhiTra, enumOptions, tinhTrangKhiTraMeta } from '../../utils/enums';
import { formatDate, formatDateTime, formatMoney } from '../../utils/format';

// QD07: hư hỏng bồi thường từ 10% đến 100% giá bìa.
const MIN_DAMAGE_PERCENT = 10;
const MAX_DAMAGE_PERCENT = 100;

interface ProcessedItem {
  key: number;
  maCaBiet: string;
  tenSach: string;
  ketQua: string;
  soNgayTre: number;
  tongPhi: number;
  ghiChu: string;
}

const columns: TableColumnsType<ProcessedItem> = [
  { title: 'Mã cá biệt', dataIndex: 'maCaBiet', width: 120 },
  { title: 'Tên sách', dataIndex: 'tenSach' },
  {
    title: 'Kết quả',
    dataIndex: 'ketQua',
    width: 110,
    render: (value: string) => <Tag color={value === 'Mất sách' ? 'red' : 'green'}>{value}</Tag>,
  },
  { title: 'Trễ (ngày)', dataIndex: 'soNgayTre', width: 90, align: 'center' },
  {
    title: 'Tổng phí',
    dataIndex: 'tongPhi',
    width: 120,
    align: 'right',
    render: (value: number) => <MoneyText value={value} danger={value > 0} strong={value > 0} />,
  },
  { title: 'Ghi chú', dataIndex: 'ghiChu' },
];

export default function ReturnCounterPage() {
  const inputRef = useRef<InputRef>(null);
  const [code, setCode] = useState('');
  const [preview, setPreview] = useState<ReturnPreview | null>(null);
  const [lookupError, setLookupError] = useState<unknown>(null);
  const [condition, setCondition] = useState<TinhTrangKhiTra>(TinhTrangKhiTra.BinhThuong);
  const [percent, setPercent] = useState<number | null>(null);
  const [submitError, setSubmitError] = useState<unknown>(null);
  const [lastResult, setLastResult] = useState<ProcessedItem | null>(null);
  const [processed, setProcessed] = useState<ProcessedItem[]>([]);

  const focusInput = () =>
    setTimeout(() => {
      inputRef.current?.focus();
      inputRef.current?.select();
    }, 0);

  const resetForm = () => {
    setPreview(null);
    setCondition(TinhTrangKhiTra.BinhThuong);
    setPercent(null);
    setSubmitError(null);
  };

  const finish = (item: ProcessedItem) => {
    setLastResult(item);
    setProcessed((current) => [item, ...current]);
    setCode('');
    resetForm();
    focusInput();
  };

  const lookup = useAppMutation({
    mutationFn: loansApi.returnPreview,
    onSuccess: (data) => {
      setPreview(data);
      setCondition(TinhTrangKhiTra.BinhThuong);
      setPercent(null);
      setSubmitError(null);
      focusInput();
    },
    onError: (error) => {
      resetForm();
      setLookupError(error);
      focusInput();
    },
  });

  const confirmReturn = useAppMutation({
    mutationFn: loansApi.returnBook,
    invalidate: CIRCULATION_KEYS,
    success: 'Đã nhận trả sách.',
    onSuccess: (data) => {
      const notes: string[] = [];
      if (data.phiHuHong > 0) notes.push(`Hư hỏng: ${formatMoney(data.phiHuHong)}`);
      if (data.phiTreHan > 0) notes.push(`Trễ hạn: ${formatMoney(data.phiTreHan)}`);
      if (data.chuyenChoDatTruoc) notes.push('Đã chuyển giữ cho người đặt trước');
      if (data.phieuDaTraHet) notes.push('Phiếu đã trả hết');
      finish({
        key: Date.now(),
        maCaBiet: data.maCaBiet,
        tenSach: data.tenSach,
        ketQua: 'Đã trả',
        soNgayTre: data.soNgayTre,
        tongPhi: data.phiTreHan + data.phiHuHong,
        ghiChu: notes.join(' · '),
      });
    },
    onError: setSubmitError,
  });

  const reportLost = useAppMutation({
    mutationFn: loansApi.reportLost,
    invalidate: CIRCULATION_KEYS,
    success: 'Đã ghi nhận mất sách.',
    onSuccess: (data) =>
      finish({
        key: Date.now(),
        maCaBiet: data.maCaBiet,
        tenSach: data.tenSach,
        ketQua: 'Mất sách',
        soNgayTre: data.soNgayTre,
        tongPhi: data.tongPhi,
        ghiChu: `Bồi thường: ${formatMoney(data.phiMatSach)}${data.phiTreHan > 0 ? ` · Trễ hạn: ${formatMoney(data.phiTreHan)}` : ''}`,
      }),
    onError: setSubmitError,
  });

  const isDamaged = condition === TinhTrangKhiTra.HuHong;
  const percentValid = !isDamaged || (percent !== null && percent >= MIN_DAMAGE_PERCENT && percent <= MAX_DAMAGE_PERCENT);
  const estimatedDamage = preview && isDamaged && percentValid ? Math.round((preview.giaBia * (percent as number)) / 100) : 0;

  const onLookup = (value: string) => {
    const trimmed = value.trim();
    if (!trimmed) return;
    setLookupError(null);
    setLastResult(null);
    lookup.mutate(trimmed);
  };

  return (
    <>
      <PageHeader title="Quầy trả" subtitle="Quét hoặc nhập mã cá biệt của cuốn sách được trả." />
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={12}>
          <Card>
            <Input.Search
              ref={inputRef}
              className="scan-input"
              size="large"
              autoFocus
              placeholder="Nhập mã cá biệt rồi nhấn Enter"
              enterButton="Tra cứu"
              aria-label="Mã cá biệt"
              value={code}
              loading={lookup.isPending}
              onChange={(e) => setCode(e.target.value)}
              onSearch={onLookup}
            />
            <div style={{ marginTop: 16 }}>
              <ErrorNotice error={lookupError} />
              {lastResult && (
                <Alert
                  type={lastResult.tongPhi > 0 ? 'warning' : 'success'}
                  showIcon
                  title={`${lastResult.ketQua}: ${lastResult.tenSach}`}
                  description={
                    lastResult.tongPhi > 0
                      ? `Phát sinh phí ${formatMoney(lastResult.tongPhi)}. ${lastResult.ghiChu}`
                      : lastResult.ghiChu || 'Không phát sinh phí.'
                  }
                />
              )}
            </div>
          </Card>
        </Col>

        <Col xs={24} xl={12}>
          {preview ? (
            <Card title={preview.tenSach}>
              <Descriptions column={{ xs: 1, sm: 2 }} size="small">
                <Descriptions.Item label="Mã cá biệt">{preview.maCaBiet}</Descriptions.Item>
                <Descriptions.Item label="Giá bìa">
                  <MoneyText value={preview.giaBia} />
                </Descriptions.Item>
                <Descriptions.Item label="Bạn đọc">
                  <strong>{preview.banDoc.hoTen}</strong>
                </Descriptions.Item>
                <Descriptions.Item label="Số thẻ">{preview.soThe}</Descriptions.Item>
                <Descriptions.Item label="Ngày mượn">{formatDateTime(preview.ngayMuon)}</Descriptions.Item>
                <Descriptions.Item label="Hạn trả">{formatDate(preview.hanTra)}</Descriptions.Item>
                <Descriptions.Item label="Số ngày trễ">
                  <strong style={{ color: preview.soNgayTre > 0 ? '#cf1322' : undefined }}>{preview.soNgayTre}</strong>
                </Descriptions.Item>
                <Descriptions.Item label="Phí trễ dự kiến">
                  <MoneyText value={preview.phiTreHanDuKien} danger={preview.phiTreHanDuKien > 0} strong />
                </Descriptions.Item>
              </Descriptions>

              <div style={{ margin: '16px 0 8px', fontWeight: 600 }}>Tình trạng khi trả</div>
              <Radio.Group
                optionType="button"
                buttonStyle="solid"
                options={enumOptions(tinhTrangKhiTraMeta)}
                value={condition}
                onChange={(e) => setCondition(e.target.value as TinhTrangKhiTra)}
              />

              {isDamaged && (
                <div style={{ marginTop: 12 }}>
                  <Space wrap>
                    <span>% bồi thường</span>
                    <InputNumber
                      min={MIN_DAMAGE_PERCENT}
                      max={MAX_DAMAGE_PERCENT}
                      precision={0}
                      suffix="%"
                      aria-label="Phần trăm bồi thường"
                      status={percentValid ? undefined : 'error'}
                      value={percent}
                      onChange={(value) => setPercent(value)}
                    />
                    {percentValid && (
                      <span>
                        Phí hư hỏng dự kiến: <MoneyText value={estimatedDamage} danger strong />
                      </span>
                    )}
                  </Space>
                  {!percentValid && (
                    <div style={{ marginTop: 4, color: '#cf1322' }}>
                      Nhập phần trăm từ {MIN_DAMAGE_PERCENT} đến {MAX_DAMAGE_PERCENT}.
                    </div>
                  )}
                </div>
              )}

              <div style={{ marginTop: 16 }}>
                <ErrorNotice error={submitError} />
                <Space wrap>
                  <Button
                    type="primary"
                    size="large"
                    disabled={!percentValid || reportLost.isPending}
                    loading={confirmReturn.isPending}
                    onClick={() => {
                      setSubmitError(null);
                      confirmReturn.mutate({
                        maCaBiet: preview.maCaBiet,
                        tinhTrang: condition,
                        phanTramBoiThuong: isDamaged ? percent : null,
                      });
                    }}
                  >
                    Xác nhận trả
                  </Button>
                  <Popconfirm
                    title="Báo mất cuốn sách này?"
                    description={`Bồi thường ${formatMoney(preview.giaBia)} (100% giá bìa) và phí trễ hạn ${formatMoney(preview.phiTreHanDuKien)}.`}
                    okText="Báo mất"
                    cancelText="Không"
                    okButtonProps={{ danger: true }}
                    onConfirm={() => {
                      setSubmitError(null);
                      reportLost.mutate(preview.maChiTiet);
                    }}
                  >
                    <Button danger size="large" disabled={confirmReturn.isPending} loading={reportLost.isPending}>
                      Báo mất
                    </Button>
                  </Popconfirm>
                  <Button
                    size="large"
                    onClick={() => {
                      resetForm();
                      setCode('');
                      focusInput();
                    }}
                  >
                    Bỏ qua
                  </Button>
                </Space>
              </div>
            </Card>
          ) : (
            <Card>
              <span style={{ color: 'var(--app-muted)' }}>Thông tin cuốn sách sẽ hiển thị ở đây sau khi tra cứu.</span>
            </Card>
          )}
        </Col>

        {processed.length > 0 && (
          <Col xs={24}>
            <Card title={`Đã xử lý trong phiên (${processed.length})`} styles={{ body: { padding: 0 } }}>
              <Table
                rowKey="key"
                size="small"
                columns={columns}
                dataSource={processed}
                pagination={false}
                scroll={{ x: true }}
              />
            </Card>
          </Col>
        )}
      </Row>
    </>
  );
}
