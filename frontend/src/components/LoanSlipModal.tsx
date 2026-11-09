import { PrinterOutlined } from '@ant-design/icons';
import { Button, Descriptions, Modal, Table, type TableColumnsType } from 'antd';
import type { ChiTietMuon, PhieuMuon } from '../types/loans';
import { nguonPhieuMuonMeta } from '../utils/enums';
import { formatDate, formatDateTime } from '../utils/format';

const columns: TableColumnsType<ChiTietMuon> = [
  { title: 'STT', key: 'stt', width: 56, align: 'center', render: (_, __, index) => index + 1 },
  { title: 'Mã cá biệt', dataIndex: 'maCaBiet', width: 120 },
  { title: 'Tên sách', dataIndex: 'tenSach' },
  { title: 'Hạn trả', dataIndex: 'hanTra', width: 110, render: formatDate },
];

interface LoanSlipModalProps {
  loan: PhieuMuon | null;
  onClose: () => void;
}

/** Phiếu mượn có nút In; khi in chỉ phần .print-area được hiển thị. */
export default function LoanSlipModal({ loan, onClose }: LoanSlipModalProps) {
  return (
    <Modal
      open={loan !== null}
      title="Phiếu mượn sách"
      width={680}
      onCancel={onClose}
      destroyOnHidden
      footer={[
        <Button key="close" onClick={onClose}>
          Đóng
        </Button>,
        <Button key="print" type="primary" icon={<PrinterOutlined />} onClick={() => window.print()}>
          In phiếu
        </Button>,
      ]}
    >
      {loan && (
        <div className="print-area">
          <h2 className="print-only" style={{ textAlign: 'center', margin: '0 0 12px' }}>
            PHIẾU MƯỢN SÁCH
          </h2>
          <Descriptions column={2} size="small" style={{ marginBottom: 16 }}>
            <Descriptions.Item label="Số phiếu">
              <strong>#{loan.maPhieuMuon}</strong>
            </Descriptions.Item>
            <Descriptions.Item label="Ngày mượn">{formatDateTime(loan.ngayMuon)}</Descriptions.Item>
            <Descriptions.Item label="Bạn đọc">{loan.hoTenBanDoc}</Descriptions.Item>
            <Descriptions.Item label="Số thẻ">{loan.soThe}</Descriptions.Item>
            <Descriptions.Item label="Thủ thư">{loan.tenThuThu}</Descriptions.Item>
            <Descriptions.Item label="Hình thức">{nguonPhieuMuonMeta[loan.nguon].label}</Descriptions.Item>
            {loan.ghiChu && <Descriptions.Item label="Ghi chú">{loan.ghiChu}</Descriptions.Item>}
          </Descriptions>
          <Table
            rowKey="maChiTiet"
            size="small"
            columns={columns}
            dataSource={loan.chiTiets}
            pagination={false}
          />
          <p style={{ marginTop: 12, fontSize: 13 }}>
            Tổng cộng: <strong>{loan.chiTiets.length}</strong> cuốn. Vui lòng trả sách đúng hạn để tránh phát sinh phí.
          </p>
        </div>
      )}
    </Modal>
  );
}
