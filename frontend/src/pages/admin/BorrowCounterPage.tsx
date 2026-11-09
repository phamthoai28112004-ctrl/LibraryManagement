import { DeleteOutlined, PlusOutlined } from '@ant-design/icons';
import {
  Alert,
  Button,
  Card,
  Col,
  Descriptions,
  Input,
  Row,
  Space,
  Table,
  type InputRef,
  type TableColumnsType,
} from 'antd';
import { useEffect, useRef, useState } from 'react';
import { copiesApi } from '../../api/booksApi';
import { loansApi } from '../../api/loansApi';
import ErrorNotice from '../../components/ErrorNotice';
import LoanSlipModal from '../../components/LoanSlipModal';
import PageHeader from '../../components/PageHeader';
import StatusTag from '../../components/StatusTag';
import { useAppMutation } from '../../hooks/useAppMutation';
import { CIRCULATION_KEYS } from '../../hooks/useCirculation';
import type { BanSao } from '../../types/books';
import type { BanSaoDangGiu, Eligibility, PhieuMuon } from '../../types/loans';
import { TrangThaiBanSao, loaiBanDocMeta, trangThaiBanSaoMeta, trangThaiTheMeta } from '../../utils/enums';
import { errorText } from '../../utils/errors';
import { formatDate, formatDateTime } from '../../utils/format';

interface SelectedCopy {
  maCaBiet: string;
  tenSach: string;
}

const normalizeCode = (code: string) => code.trim().toUpperCase();

/** Lý do không cho thêm bản sao vào phiếu; null là được phép. */
function copyRejection(copy: BanSao): string | null {
  if (copy.trangThai === TrangThaiBanSao.SanSang) return null;
  if (copy.trangThai === TrangThaiBanSao.DangGiu) return `Bản sao ${copy.maCaBiet} đang được giữ cho bạn đọc khác.`;
  return `Bản sao ${copy.maCaBiet} đang ở trạng thái "${trangThaiBanSaoMeta[copy.trangThai].label}", không thể cho mượn.`;
}

export default function BorrowCounterPage() {
  const cardRef = useRef<InputRef>(null);
  const copyRef = useRef<InputRef>(null);
  const [cardCode, setCardCode] = useState('');
  const [cardError, setCardError] = useState<unknown>(null);
  const [eligibility, setEligibility] = useState<Eligibility | null>(null);
  const [copyCode, setCopyCode] = useState('');
  const [copyError, setCopyError] = useState<string | null>(null);
  const [items, setItems] = useState<SelectedCopy[]>([]);
  const [note, setNote] = useState('');
  const [submitError, setSubmitError] = useState<unknown>(null);
  const [slip, setSlip] = useState<PhieuMuon | null>(null);

  const focusLater = (ref: React.RefObject<InputRef | null>) => setTimeout(() => ref.current?.focus(), 0);

  const startReader = () => {
    setItems([]);
    setNote('');
    setCopyCode('');
    setCopyError(null);
    setSubmitError(null);
  };

  // Ô mã cá biệt chỉ bật sau khi render kết quả đủ điều kiện nên phải focus sau khi commit.
  useEffect(() => {
    if (eligibility?.eligible) copyRef.current?.focus();
  }, [eligibility]);

  const lookupCard = useAppMutation({
    mutationFn: loansApi.eligibility,
    onSuccess: (data) => {
      setEligibility(data);
      startReader();
    },
    onError: (error) => {
      setEligibility(null);
      startReader();
      setCardError(error);
      focusLater(cardRef);
    },
  });

  const remaining = eligibility ? eligibility.soCuonConDuocMuon - items.length : 0;

  /** Trả về lý do nếu không thêm được cuốn này vào danh sách. */
  const addToList = (copy: SelectedCopy): boolean => {
    if (items.some((i) => i.maCaBiet === copy.maCaBiet)) {
      setCopyError(`Mã ${copy.maCaBiet} đã có trong danh sách.`);
      return false;
    }
    if (remaining <= 0) {
      setCopyError(`Bạn đọc chỉ được mượn thêm ${eligibility?.soCuonConDuocMuon ?? 0} cuốn.`);
      return false;
    }
    setItems((current) => [...current, copy]);
    setCopyCode('');
    setCopyError(null);
    setSubmitError(null);
    return true;
  };

  const lookupCopy = useAppMutation({
    mutationFn: copiesApi.getByCode,
    onSuccess: (copy) => {
      const rejection = copyRejection(copy);
      if (rejection) setCopyError(rejection);
      else addToList({ maCaBiet: copy.maCaBiet.toUpperCase(), tenSach: copy.tenSach });
      focusLater(copyRef);
    },
    onError: (error) => {
      setCopyError(errorText(error));
      focusLater(copyRef);
    },
  });

  const submitCopyCode = (raw: string) => {
    const code = normalizeCode(raw);
    if (!code || !eligibility?.eligible) return;
    setCopyError(null);
    // Bản sao đang giữ cho chính bạn đọc này được phép mượn, không cần tra lại.
    const held = eligibility.banSaoDangGiu.find((h) => h.maCaBiet.toUpperCase() === code);
    if (held) {
      addToList({ maCaBiet: code, tenSach: held.tenSach });
      focusLater(copyRef);
      return;
    }
    lookupCopy.mutate(code);
  };

  const addHeld = (held: BanSaoDangGiu) => {
    addToList({ maCaBiet: held.maCaBiet.toUpperCase(), tenSach: held.tenSach });
    focusLater(copyRef);
  };

  const createLoan = useAppMutation({
    mutationFn: loansApi.create,
    invalidate: CIRCULATION_KEYS,
    success: 'Lập phiếu mượn thành công.',
    onSuccess: setSlip,
    onError: setSubmitError,
  });

  const closeSlip = () => {
    setSlip(null);
    setEligibility(null);
    setCardCode('');
    startReader();
    focusLater(cardRef);
  };

  const columns: TableColumnsType<SelectedCopy> = [
    { title: 'Mã cá biệt', dataIndex: 'maCaBiet', width: 120 },
    { title: 'Tên sách', dataIndex: 'tenSach' },
    {
      title: 'Hạn trả dự kiến',
      key: 'hanTra',
      width: 130,
      render: () => formatDate(eligibility?.hanTraDuKien),
    },
    {
      title: '',
      key: 'action',
      width: 56,
      render: (_, item) => (
        <Button
          type="text"
          danger
          size="small"
          icon={<DeleteOutlined />}
          aria-label={`Bỏ ${item.maCaBiet}`}
          onClick={() => {
            setItems((current) => current.filter((i) => i.maCaBiet !== item.maCaBiet));
            focusLater(copyRef);
          }}
        />
      ),
    },
  ];

  const heldColumns: TableColumnsType<BanSaoDangGiu> = [
    { title: 'Mã', dataIndex: 'maCaBiet', width: 100 },
    { title: 'Sách', dataIndex: 'tenSach' },
    { title: 'Giữ đến', dataIndex: 'hanGiu', width: 140, render: formatDateTime },
    {
      title: '',
      key: 'action',
      width: 64,
      render: (_, held) => (
        <Button
          size="small"
          icon={<PlusOutlined />}
          aria-label={`Thêm ${held.maCaBiet}`}
          disabled={items.some((i) => i.maCaBiet === held.maCaBiet.toUpperCase())}
          onClick={() => addHeld(held)}
        />
      ),
    },
  ];

  return (
    <>
      <PageHeader title="Quầy mượn" subtitle="Quét hoặc nhập số thẻ, sau đó quét mã cá biệt từng cuốn." />
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={10}>
          <Card title="1. Thẻ bạn đọc">
            <Input.Search
              ref={cardRef}
              className="scan-input"
              size="large"
              autoFocus
              placeholder="Nhập số thẻ rồi nhấn Enter"
              enterButton="Kiểm tra"
              aria-label="Số thẻ"
              value={cardCode}
              loading={lookupCard.isPending}
              onChange={(e) => setCardCode(e.target.value)}
              onSearch={(value) => {
                const code = value.trim();
                if (!code) return;
                setCardError(null);
                lookupCard.mutate(code);
              }}
            />

            <div style={{ marginTop: 16 }}>
              <ErrorNotice error={cardError} />
              {eligibility && (
                <>
                  <Descriptions column={1} size="small" style={{ marginBottom: 12 }}>
                    <Descriptions.Item label="Bạn đọc">
                      <strong>{eligibility.banDoc.hoTen}</strong>
                    </Descriptions.Item>
                    <Descriptions.Item label="Loại">
                      <StatusTag meta={loaiBanDocMeta} value={eligibility.banDoc.loaiBanDoc} />
                    </Descriptions.Item>
                    <Descriptions.Item label="Số giấy tờ">{eligibility.banDoc.soGiayTo}</Descriptions.Item>
                    <Descriptions.Item label="Số thẻ">{eligibility.the.soThe}</Descriptions.Item>
                    <Descriptions.Item label="Hạn thẻ">{formatDate(eligibility.the.ngayHetHan)}</Descriptions.Item>
                    <Descriptions.Item label="Trạng thái thẻ">
                      <StatusTag meta={trangThaiTheMeta} value={eligibility.the.trangThai} />
                    </Descriptions.Item>
                    <Descriptions.Item label="Đang mượn">
                      {eligibility.soCuonDangMuon} cuốn, còn được mượn {eligibility.soCuonConDuocMuon} cuốn
                    </Descriptions.Item>
                  </Descriptions>
                  {eligibility.eligible ? (
                    <Alert type="success" showIcon title="Đủ điều kiện mượn sách" />
                  ) : (
                    <Alert
                      type="error"
                      showIcon
                      title="Không đủ điều kiện mượn sách"
                      description={
                        <ul style={{ margin: 0, paddingLeft: 18 }}>
                          {eligibility.reasons.map((reason) => (
                            <li key={reason}>{reason}</li>
                          ))}
                        </ul>
                      }
                    />
                  )}
                  {eligibility.banSaoDangGiu.length > 0 && (
                    <div style={{ marginTop: 16 }}>
                      <strong>Bản sao đang giữ cho bạn đọc này</strong>
                      <Table
                        style={{ marginTop: 8 }}
                        rowKey="maBanSao"
                        size="small"
                        columns={heldColumns}
                        dataSource={eligibility.banSaoDangGiu}
                        pagination={false}
                        scroll={{ x: true }}
                      />
                    </div>
                  )}
                </>
              )}
            </div>
          </Card>
        </Col>

        <Col xs={24} xl={14}>
          <Card title="2. Sách cho mượn">
            <Input.Search
              ref={copyRef}
              className="scan-input"
              size="large"
              placeholder="Nhập mã cá biệt rồi nhấn Enter"
              enterButton="Thêm"
              aria-label="Mã cá biệt"
              disabled={!eligibility?.eligible}
              value={copyCode}
              loading={lookupCopy.isPending}
              onChange={(e) => setCopyCode(e.target.value)}
              onSearch={submitCopyCode}
            />
            {copyError && <Alert style={{ marginTop: 12 }} type="error" showIcon title={copyError} />}

            <Table
              style={{ marginTop: 16 }}
              rowKey="maCaBiet"
              size="small"
              columns={columns}
              dataSource={items}
              pagination={false}
              scroll={{ x: true }}
              locale={{ emptyText: 'Chưa có cuốn nào trong phiếu' }}
            />

            <Input.TextArea
              style={{ marginTop: 16 }}
              rows={2}
              maxLength={300}
              placeholder="Ghi chú (không bắt buộc)"
              aria-label="Ghi chú"
              value={note}
              onChange={(e) => setNote(e.target.value)}
              disabled={!eligibility?.eligible}
            />

            <div style={{ marginTop: 16 }}>
              <ErrorNotice error={submitError} />
              <Space wrap>
                <Button
                  type="primary"
                  size="large"
                  disabled={!eligibility?.eligible || items.length === 0}
                  loading={createLoan.isPending}
                  onClick={() => {
                    if (!eligibility) return;
                    setSubmitError(null);
                    createLoan.mutate({
                      soThe: eligibility.the.soThe,
                      maCaBiet: items.map((i) => i.maCaBiet),
                      ghiChu: note.trim() || null,
                    });
                  }}
                >
                  Lập phiếu ({items.length} cuốn)
                </Button>
                {eligibility?.eligible && <span style={{ color: 'var(--app-muted)' }}>Còn được thêm {remaining} cuốn</span>}
              </Space>
            </div>
          </Card>
        </Col>
      </Row>

      <LoanSlipModal loan={slip} onClose={closeSlip} />
    </>
  );
}
