import { LeftOutlined } from '@ant-design/icons';
import {
  Alert,
  Button,
  Card,
  Col,
  Descriptions,
  Form,
  Input,
  Popconfirm,
  Row,
  Space,
  Table,
  type TableColumnsType,
} from 'antd';
import { useState } from 'react';
import { Link, useParams } from 'react-router';
import { readersApi } from '../../api/readersApi';
import ErrorNotice from '../../components/ErrorNotice';
import FormModal from '../../components/FormModal';
import MoneyText from '../../components/MoneyText';
import PageHeader from '../../components/PageHeader';
import PageSpin from '../../components/PageSpin';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { CIRCULATION_KEYS } from '../../hooks/useCirculation';
import { useReader } from '../../hooks/useManagement';
import type { PhiChuaTra, ReaderDetail, SachBanDocDangMuon, TheThuVien } from '../../types/readers';
import {
  TrangThaiChiTietMuon,
  TrangThaiThe,
  gioiTinhMeta,
  loaiBanDocMeta,
  loaiPhiMeta,
  trangThaiChiTietMuonMeta,
  trangThaiTheMeta,
  type LoaiPhi,
} from '../../utils/enums';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { daysFromToday, formatDate, formatDateTime, formatMoney } from '../../utils/format';
import { required } from '../../utils/validators';
import NotFoundPage from '../public/NotFoundPage';
import ReaderFormModal from './ReaderFormModal';

function LockCardModal({ card, onClose }: { card: TheThuVien | null; onClose: () => void }) {
  const [form] = Form.useForm<{ lyDo: string }>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const lock = useAppMutation({
    mutationFn: ({ id, lyDo }: { id: number; lyDo: string }) => readersApi.lockCard(id, lyDo),
    invalidate: CIRCULATION_KEYS,
    success: 'Đã khóa thẻ.',
    onSuccess: onClose,
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <FormModal<{ lyDo: string }>
      open={card !== null}
      title={`Khóa thẻ ${card?.soThe ?? ''}`}
      okText="Khóa thẻ"
      form={form}
      confirmLoading={lock.isPending}
      error={formError}
      onCancel={() => {
        setFormError(null);
        onClose();
      }}
      onFinish={({ lyDo }) => {
        if (!card) return;
        setFormError(null);
        lock.mutate({ id: card.maThe, lyDo });
      }}
    >
      <Form.Item
        label="Lý do khóa"
        name="lyDo"
        rules={[required('Phải nhập lý do khóa thẻ.'), { max: 300, message: 'Lý do tối đa 300 ký tự.' }]}
      >
        <Input.TextArea rows={3} autoFocus />
      </Form.Item>
    </FormModal>
  );
}

function CardPanel({ reader }: { reader: ReaderDetail }) {
  const [locking, setLocking] = useState<TheThuVien | null>(null);
  const the = reader.the;

  const issue = useAppMutation({
    mutationFn: () => readersApi.issueCard(reader.maBanDoc),
    invalidate: CIRCULATION_KEYS,
    success: (data) => `Đã cấp thẻ mới ${data.soThe}.`,
  });

  const renew = useAppMutation({
    mutationFn: readersApi.renewCard,
    invalidate: CIRCULATION_KEYS,
    success: (data) => `Đã gia hạn thẻ đến ${formatDate(data.ngayHetHan)}.`,
  });

  const unlock = useAppMutation({
    mutationFn: readersApi.unlockCard,
    invalidate: CIRCULATION_KEYS,
    success: 'Đã mở khóa thẻ.',
  });

  const expired = the !== null && daysFromToday(the.ngayHetHan) < 0;
  const locked = the?.trangThai === TrangThaiThe.BiKhoa;

  return (
    <Card title="Thẻ thư viện">
      {the ? (
        <>
          <Descriptions column={1} size="small">
            <Descriptions.Item label="Số thẻ">
              <strong>{the.soThe}</strong>
            </Descriptions.Item>
            <Descriptions.Item label="Trạng thái">
              <StatusTag meta={trangThaiTheMeta} value={the.trangThai} />
            </Descriptions.Item>
            <Descriptions.Item label="Ngày cấp">{formatDate(the.ngayCap)}</Descriptions.Item>
            <Descriptions.Item label="Ngày hết hạn">
              <span style={{ color: expired ? '#cf1322' : undefined }}>{formatDate(the.ngayHetHan)}</span>
            </Descriptions.Item>
            {the.lyDoKhoa && <Descriptions.Item label="Lý do khóa">{the.lyDoKhoa}</Descriptions.Item>}
          </Descriptions>
          {expired && <Alert style={{ marginTop: 8 }} type="warning" showIcon title="Thẻ đã hết hạn" />}
        </>
      ) : (
        <Alert type="info" showIcon title="Bạn đọc chưa có thẻ thư viện" />
      )}

      <Space wrap style={{ marginTop: 16 }}>
        {the && !locked && (
          <Popconfirm
            title="Gia hạn thẻ này?"
            okText="Gia hạn"
            cancelText="Không"
            onConfirm={() => renew.mutate(the.maThe)}
          >
            <Button type="primary" loading={renew.isPending}>
              Gia hạn
            </Button>
          </Popconfirm>
        )}
        {the && !locked && (
          <Button danger onClick={() => setLocking(the)}>
            Khóa thẻ
          </Button>
        )}
        {the && locked && (
          <Popconfirm
            title="Mở khóa thẻ này?"
            okText="Mở khóa"
            cancelText="Không"
            onConfirm={() => unlock.mutate(the.maThe)}
          >
            <Button type="primary" loading={unlock.isPending}>
              Mở khóa
            </Button>
          </Popconfirm>
        )}
        <Popconfirm
          title="Cấp thẻ mới?"
          description={the ? 'Thẻ hiện tại sẽ chuyển sang trạng thái Đã thay thế.' : undefined}
          okText="Cấp thẻ"
          cancelText="Không"
          onConfirm={() => issue.mutate()}
        >
          <Button loading={issue.isPending}>Cấp thẻ mới</Button>
        </Popconfirm>
      </Space>

      <LockCardModal card={locking} onClose={() => setLocking(null)} />
    </Card>
  );
}

const loanColumns: TableColumnsType<SachBanDocDangMuon> = [
  { title: 'Mã cá biệt', dataIndex: 'maCaBiet', width: 120 },
  { title: 'Tên sách', dataIndex: 'tenSach' },
  { title: 'Hạn trả', dataIndex: 'hanTra', width: 110, render: formatDate },
  {
    title: 'Trạng thái',
    dataIndex: 'trangThai',
    width: 120,
    render: (value: TrangThaiChiTietMuon) => <StatusTag meta={trangThaiChiTietMuonMeta} value={value} />,
  },
];

const feeColumns: TableColumnsType<PhiChuaTra> = [
  {
    title: 'Loại phí',
    dataIndex: 'loaiPhi',
    render: (value: LoaiPhi) => <StatusTag meta={loaiPhiMeta} value={value} />,
  },
  { title: 'Ngày lập', dataIndex: 'ngayLap', width: 150, render: formatDateTime },
  {
    title: 'Số tiền',
    dataIndex: 'soTien',
    width: 120,
    align: 'right',
    render: (value: number) => <MoneyText value={value} strong />,
  },
];

export default function ReaderDetailPage() {
  const { id } = useParams();
  const readerId = Number(id);
  const validId = Number.isInteger(readerId) && readerId > 0;
  const reader = useReader(validId ? readerId : undefined);
  const [editing, setEditing] = useState(false);

  if (!validId) return <NotFoundPage />;
  if (reader.isPending) return <PageSpin />;
  if (reader.isError) return <ErrorNotice error={reader.error} onRetry={() => void reader.refetch()} />;

  const data = reader.data;

  return (
    <>
      <Link to="/admin/readers" style={{ color: 'var(--app-primary)' }}>
        <LeftOutlined /> Danh sách bạn đọc
      </Link>
      <div style={{ marginTop: 8 }}>
        <PageHeader
          title={data.hoTen}
          subtitle={data.coTaiKhoan ? 'Đã có tài khoản trực tuyến' : 'Chưa có tài khoản trực tuyến'}
          extra={<Button onClick={() => setEditing(true)}>Sửa thông tin</Button>}
        />
      </div>

      <Row gutter={[16, 16]}>
        <Col xs={24} lg={14}>
          <Card title="Thông tin bạn đọc" style={{ height: '100%' }}>
            <Descriptions column={{ xs: 1, sm: 2 }} size="small">
              <Descriptions.Item label="Loại">
                <StatusTag meta={loaiBanDocMeta} value={data.loaiBanDoc} />
              </Descriptions.Item>
              <Descriptions.Item label="Số giấy tờ">{data.soGiayTo}</Descriptions.Item>
              <Descriptions.Item label="Ngày sinh">{formatDate(data.ngaySinh)}</Descriptions.Item>
              <Descriptions.Item label="Giới tính">
                {data.gioiTinh !== null ? gioiTinhMeta[data.gioiTinh].label : '—'}
              </Descriptions.Item>
              <Descriptions.Item label="Điện thoại">{data.soDienThoai ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Email">{data.email ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Địa chỉ">{data.diaChi ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Ngày tạo">{formatDateTime(data.ngayTao)}</Descriptions.Item>
            </Descriptions>
          </Card>
        </Col>
        <Col xs={24} lg={10}>
          <CardPanel reader={data} />
        </Col>
        <Col xs={24} lg={14}>
          <Card
            title={`Đang mượn (${data.dangMuon.length})`}
            extra={
              <Link to={`/admin/loans?maBanDoc=${data.maBanDoc}`} style={{ color: 'var(--app-primary)' }}>
                Tất cả phiếu mượn
              </Link>
            }
            styles={{ body: { padding: 0 } }}
          >
            <Table
              rowKey="maChiTiet"
              size="small"
              columns={loanColumns}
              dataSource={data.dangMuon}
              pagination={false}
              scroll={{ x: true }}
              locale={{ emptyText: 'Không có sách đang mượn' }}
            />
          </Card>
        </Col>
        <Col xs={24} lg={10}>
          <Card
            title={`Phí chưa trả: ${formatMoney(data.tongPhiChuaTra)}`}
            extra={
              <Link to={`/admin/fees?maBanDoc=${data.maBanDoc}`} style={{ color: 'var(--app-primary)' }}>
                Thu phí
              </Link>
            }
            styles={{ body: { padding: 0 } }}
          >
            <Table
              rowKey="maKhoanPhi"
              size="small"
              columns={feeColumns}
              dataSource={data.phiChuaTra}
              pagination={false}
              scroll={{ x: true }}
              locale={{ emptyText: 'Không có khoản phí chưa trả' }}
            />
          </Card>
        </Col>
      </Row>

      <ReaderFormModal open={editing} reader={data} onClose={() => setEditing(false)} />
    </>
  );
}
