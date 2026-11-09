import { PlusOutlined } from '@ant-design/icons';
import { Button, Card, Input, Select, Table, Tag, type TableColumnsType } from 'antd';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import StatusTag from '../../components/StatusTag';
import { useReaderList } from '../../hooks/useManagement';
import { usePaging } from '../../hooks/usePaging';
import type { ReaderListItem } from '../../types/readers';
import { enumOptions, loaiBanDocMeta, trangThaiTheMeta, type LoaiBanDoc } from '../../utils/enums';
import { formatDate } from '../../utils/format';
import ReaderFormModal from './ReaderFormModal';

const columns: TableColumnsType<ReaderListItem> = [
  {
    title: 'Họ tên',
    dataIndex: 'hoTen',
    render: (value: string, reader) => (
      <Link to={`/admin/readers/${reader.maBanDoc}`} style={{ color: 'var(--app-primary)', fontWeight: 500 }}>
        {value}
      </Link>
    ),
  },
  {
    title: 'Loại',
    dataIndex: 'loaiBanDoc',
    width: 110,
    render: (value: LoaiBanDoc) => <StatusTag meta={loaiBanDocMeta} value={value} />,
  },
  { title: 'Số giấy tờ', dataIndex: 'soGiayTo', width: 140 },
  { title: 'Điện thoại', dataIndex: 'soDienThoai', width: 130, render: (value: string | null) => value ?? '—' },
  { title: 'Email', dataIndex: 'email', render: (value: string | null) => value ?? '—' },
  {
    title: 'Số thẻ',
    key: 'soThe',
    width: 150,
    render: (_, reader) => reader.the?.soThe ?? '—',
  },
  {
    title: 'Hạn thẻ',
    key: 'hanThe',
    width: 110,
    render: (_, reader) => formatDate(reader.the?.ngayHetHan),
  },
  {
    title: 'Trạng thái thẻ',
    key: 'trangThaiThe',
    width: 120,
    render: (_, reader) =>
      reader.the ? <StatusTag meta={trangThaiTheMeta} value={reader.the.trangThai} /> : <Tag>Chưa có thẻ</Tag>,
  },
  {
    title: 'Tài khoản',
    dataIndex: 'coTaiKhoan',
    width: 90,
    align: 'center',
    render: (value: boolean) => (value ? 'Có' : '—'),
  },
];

export default function ReadersPage() {
  const navigate = useNavigate();
  const { page, pageSize, reset, tablePagination } = usePaging();
  const [keyword, setKeyword] = useState('');
  const [loaiBanDoc, setLoaiBanDoc] = useState<LoaiBanDoc>();
  const [creating, setCreating] = useState(false);

  const readers = useReaderList({ keyword: keyword || undefined, loaiBanDoc, page, pageSize });

  return (
    <>
      <PageHeader
        title="Bạn đọc"
        extra={
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>
            Thêm bạn đọc
          </Button>
        }
      />
      <div className="filter-bar">
        <Input.Search
          allowClear
          style={{ width: 320 }}
          placeholder="Họ tên, số giấy tờ hoặc số thẻ"
          onSearch={(value) => {
            setKeyword(value.trim());
            reset();
          }}
        />
        <Select
          allowClear
          placeholder="Tất cả loại bạn đọc"
          style={{ width: 190 }}
          options={enumOptions(loaiBanDocMeta)}
          value={loaiBanDoc}
          onChange={(value) => {
            setLoaiBanDoc(value);
            reset();
          }}
        />
      </div>
      {readers.isError && <ErrorNotice error={readers.error} onRetry={() => void readers.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maBanDoc"
          columns={columns}
          dataSource={readers.data?.items}
          loading={readers.isPending || readers.isPlaceholderData}
          pagination={tablePagination(readers.data?.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: 'Không có bạn đọc phù hợp' }}
        />
      </Card>
      <ReaderFormModal
        open={creating}
        onClose={() => setCreating(false)}
        onSaved={(reader) => void navigate(`/admin/readers/${reader.maBanDoc}`)}
      />
    </>
  );
}
