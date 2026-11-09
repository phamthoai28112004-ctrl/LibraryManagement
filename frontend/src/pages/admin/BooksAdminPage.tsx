import { PlusOutlined } from '@ant-design/icons';
import { Button, Card, Input, Popconfirm, Select, Space, Table, Tag, type TableColumnsType } from 'antd';
import { useState } from 'react';
import { Link } from 'react-router';
import { booksApi } from '../../api/booksApi';
import BookCover from '../../components/BookCover';
import ErrorNotice from '../../components/ErrorNotice';
import MoneyText from '../../components/MoneyText';
import PageHeader from '../../components/PageHeader';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useBookSearch } from '../../hooks/useBooks';
import { useAllCategories } from '../../hooks/useCatalog';
import { usePaging } from '../../hooks/usePaging';
import type { BookListItem } from '../../types/books';

export default function BooksAdminPage() {
  const { page, pageSize, reset, tablePagination } = usePaging();
  const [keyword, setKeyword] = useState('');
  const [categoryId, setCategoryId] = useState<number>();
  const categories = useAllCategories();

  const books = useBookSearch({ keyword: keyword || undefined, categoryId, sort: 'newest', page, pageSize });

  const remove = useAppMutation({
    mutationFn: booksApi.remove,
    invalidate: [['books'], ['authors'], ['categories'], ['publishers'], ['dashboard']],
    success: (data) =>
      data.xoaCung ? 'Đã xóa đầu sách.' : 'Đầu sách đã từng phát sinh giao dịch nên được ẩn khỏi tra cứu (xóa mềm).',
  });

  const columns: TableColumnsType<BookListItem> = [
    {
      title: 'Bìa',
      dataIndex: 'anhBia',
      width: 64,
      render: (value: string | null, book) => (
        <div style={{ width: 40, overflow: 'hidden', borderRadius: 4 }}>
          <BookCover title="" src={value ?? undefined} key={book.maDauSach} />
        </div>
      ),
    },
    {
      title: 'Tên sách',
      dataIndex: 'tenSach',
      render: (value: string, book) => (
        <>
          <Link to={`/admin/books/${book.maDauSach}`} style={{ color: 'var(--app-primary)', fontWeight: 500 }}>
            {value}
          </Link>
          <div style={{ fontSize: 12, color: 'var(--app-muted)' }}>{book.tacGias.join(', ') || 'Không rõ tác giả'}</div>
        </>
      ),
    },
    { title: 'ISBN', dataIndex: 'isbn', width: 150, render: (value: string | null) => value ?? '—' },
    { title: 'Thể loại', dataIndex: 'tenTheLoai', width: 170 },
    { title: 'Năm', dataIndex: 'namXuatBan', width: 70, render: (value: number | null) => value ?? '—' },
    {
      title: 'Giá bìa',
      dataIndex: 'giaBia',
      width: 110,
      align: 'right',
      render: (value: number) => <MoneyText value={value} />,
    },
    {
      title: 'Sẵn sàng',
      key: 'copies',
      width: 90,
      align: 'center',
      render: (_, book) => (
        <Tag color={book.soBanSanSang > 0 ? 'green' : 'default'}>
          {book.soBanSanSang}/{book.tongSoBan}
        </Tag>
      ),
    },
    {
      title: '',
      key: 'action',
      width: 120,
      render: (_, book) => (
        <Space size={4}>
          <Link to={`/admin/books/${book.maDauSach}`}>
            <Button size="small">Sửa</Button>
          </Link>
          <Popconfirm
            title="Xóa đầu sách này?"
            description="Sách đã từng được mượn sẽ chỉ bị ẩn khỏi tra cứu."
            okText="Xóa"
            cancelText="Không"
            okButtonProps={{ danger: true }}
            onConfirm={() => remove.mutate(book.maDauSach)}
          >
            <Button size="small" danger loading={remove.isPending && remove.variables === book.maDauSach}>
              Xóa
            </Button>
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <>
      <PageHeader
        title="Đầu sách"
        extra={
          <Link to="/admin/books/new">
            <Button type="primary" icon={<PlusOutlined />}>
              Thêm đầu sách
            </Button>
          </Link>
        }
      />
      <div className="filter-bar">
        <Input.Search
          allowClear
          style={{ width: 320 }}
          placeholder="Tên sách, ISBN hoặc tác giả"
          onSearch={(value) => {
            setKeyword(value.trim());
            reset();
          }}
        />
        <Select
          allowClear
          showSearch
          optionFilterProp="label"
          placeholder="Tất cả thể loại"
          style={{ width: 220 }}
          loading={categories.isPending}
          options={categories.data?.map((c) => ({ value: c.maTheLoai, label: c.tenTheLoai }))}
          value={categoryId}
          onChange={(value) => {
            setCategoryId(value);
            reset();
          }}
        />
      </div>
      {books.isError && <ErrorNotice error={books.error} onRetry={() => void books.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table
          rowKey="maDauSach"
          columns={columns}
          dataSource={books.data?.items}
          loading={books.isPending || books.isPlaceholderData}
          pagination={tablePagination(books.data?.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: 'Không có đầu sách phù hợp' }}
        />
      </Card>
    </>
  );
}
