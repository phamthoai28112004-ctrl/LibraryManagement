import { PlusOutlined } from '@ant-design/icons';
import type { UseQueryResult } from '@tanstack/react-query';
import { Button, Card, Form, Input, InputNumber, Popconfirm, Space, Table, Tabs, type TableColumnsType } from 'antd';
import { useState, type ReactNode } from 'react';
import { authorsApi, categoriesApi, publishersApi } from '../../api/catalogApi';
import ErrorNotice from '../../components/ErrorNotice';
import FormModal from '../../components/FormModal';
import PageHeader from '../../components/PageHeader';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useAuthors, useCategories, usePublishers } from '../../hooks/useCatalog';
import { usePaging } from '../../hooks/usePaging';
import type { PagedResult } from '../../types/api';
import type {
  CatalogParams,
  LuuNhaXuatBanRequest,
  LuuTacGiaRequest,
  LuuTheLoaiRequest,
  NhaXuatBan,
  TacGia,
  TheLoai,
} from '../../types/catalog';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { optionalEmailRules, phoneRules, required } from '../../utils/validators';

interface CatalogTabProps<TItem extends object, TBody extends object> {
  /** Khóa query, cũng là tên nhóm cần làm mới. */
  queryKey: string;
  /** Tên hiển thị của đối tượng, viết thường: "tác giả". */
  noun: string;
  getId: (item: TItem) => number;
  getName: (item: TItem) => string;
  useList: (params: CatalogParams) => UseQueryResult<PagedResult<TItem>>;
  api: {
    create: (body: TBody) => Promise<TItem>;
    update: (id: number, body: TBody) => Promise<TItem>;
    remove: (id: number) => Promise<void>;
  };
  columns: TableColumnsType<TItem>;
  fields: ReactNode;
  toBody: (values: TBody) => TBody;
}

function CatalogTab<TItem extends object, TBody extends object>({
  queryKey,
  noun,
  getId,
  getName,
  useList,
  api,
  columns,
  fields,
  toBody,
}: CatalogTabProps<TItem, TBody>) {
  const { page, pageSize, reset, tablePagination } = usePaging();
  const [keyword, setKeyword] = useState('');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<TItem | null>(null);
  const [form] = Form.useForm<TBody>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const list = useList({ keyword: keyword || undefined, page, pageSize });
  const keys = [[queryKey], ['books']];

  const close = () => {
    setModalOpen(false);
    setEditing(null);
    setFormError(null);
  };

  const save = useAppMutation({
    mutationFn: (body: TBody) => (editing ? api.update(getId(editing), body) : api.create(body)),
    invalidate: keys,
    success: editing ? `Đã cập nhật ${noun}.` : `Đã thêm ${noun}.`,
    onSuccess: close,
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  const remove = useAppMutation({
    mutationFn: api.remove,
    invalidate: keys,
    success: `Đã xóa ${noun}.`,
  });

  const allColumns: TableColumnsType<TItem> = [
    ...columns,
    {
      title: '',
      key: 'action',
      width: 120,
      render: (_, item) => (
        <Space size={4}>
          <Button
            size="small"
            onClick={() => {
              setEditing(item);
              setModalOpen(true);
            }}
          >
            Sửa
          </Button>
          <Popconfirm
            title={`Xóa ${noun} "${getName(item)}"?`}
            okText="Xóa"
            cancelText="Không"
            okButtonProps={{ danger: true }}
            onConfirm={() => remove.mutate(getId(item))}
          >
            <Button size="small" danger loading={remove.isPending && remove.variables === getId(item)}>
              Xóa
            </Button>
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <>
      <div className="filter-bar" style={{ justifyContent: 'space-between' }}>
        <Input.Search
          allowClear
          style={{ width: 300 }}
          placeholder={`Tìm ${noun}`}
          onSearch={(value) => {
            setKeyword(value.trim());
            reset();
          }}
        />
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setModalOpen(true)}>
          Thêm {noun}
        </Button>
      </div>
      {list.isError && <ErrorNotice error={list.error} onRetry={() => void list.refetch()} />}
      <Card styles={{ body: { padding: 0 } }}>
        <Table<TItem>
          rowKey={getId}
          columns={allColumns}
          dataSource={list.data?.items}
          loading={list.isPending || list.isPlaceholderData}
          pagination={tablePagination(list.data?.totalItems)}
          scroll={{ x: true }}
          locale={{ emptyText: `Không có ${noun} phù hợp` }}
        />
      </Card>
      <FormModal<TBody>
        open={modalOpen}
        title={editing ? `Sửa ${noun}` : `Thêm ${noun}`}
        form={form}
        initialValues={(editing ?? undefined) as Partial<TBody> | undefined}
        confirmLoading={save.isPending}
        error={formError}
        onCancel={close}
        onFinish={(values) => {
          setFormError(null);
          save.mutate(toBody(values));
        }}
      >
        {fields}
      </FormModal>
    </>
  );
}

const emptyToNull = (value: string | null | undefined) => value?.trim() || null;

const authorColumns: TableColumnsType<TacGia> = [
  { title: 'Tên tác giả', dataIndex: 'tenTacGia' },
  { title: 'Năm sinh', dataIndex: 'namSinh', width: 100, render: (value: number | null) => value ?? '—' },
  { title: 'Quốc tịch', dataIndex: 'quocTich', width: 160, render: (value: string | null) => value ?? '—' },
  { title: 'Số đầu sách', dataIndex: 'soDauSach', width: 110, align: 'center' },
];

const categoryColumns: TableColumnsType<TheLoai> = [
  { title: 'Tên thể loại', dataIndex: 'tenTheLoai', width: 260 },
  { title: 'Mô tả', dataIndex: 'moTa', render: (value: string | null) => value ?? '—' },
  { title: 'Số đầu sách', dataIndex: 'soDauSach', width: 110, align: 'center' },
];

const publisherColumns: TableColumnsType<NhaXuatBan> = [
  { title: 'Tên nhà xuất bản', dataIndex: 'tenNXB' },
  { title: 'Địa chỉ', dataIndex: 'diaChi', render: (value: string | null) => value ?? '—' },
  { title: 'Điện thoại', dataIndex: 'soDienThoai', width: 130, render: (value: string | null) => value ?? '—' },
  { title: 'Email', dataIndex: 'email', width: 200, render: (value: string | null) => value ?? '—' },
  { title: 'Số đầu sách', dataIndex: 'soDauSach', width: 110, align: 'center' },
];

export default function CatalogPage() {
  return (
    <>
      <PageHeader title="Danh mục" subtitle="Danh mục đang được đầu sách sử dụng thì không xóa được." />
      <Tabs
        items={[
          {
            key: 'authors',
            label: 'Tác giả',
            children: (
              <CatalogTab<TacGia, LuuTacGiaRequest>
                queryKey="authors"
                noun="tác giả"
                getId={(a) => a.maTacGia}
                getName={(a) => a.tenTacGia}
                useList={useAuthors}
                api={authorsApi}
                columns={authorColumns}
                toBody={(v) => ({
                  tenTacGia: v.tenTacGia,
                  namSinh: v.namSinh ?? null,
                  quocTich: emptyToNull(v.quocTich),
                  tieuSu: emptyToNull(v.tieuSu),
                })}
                fields={
                  <>
                    <Form.Item
                      label="Tên tác giả"
                      name="tenTacGia"
                      rules={[required('Vui lòng nhập tên tác giả.'), { max: 150, message: 'Tối đa 150 ký tự.' }]}
                    >
                      <Input autoFocus />
                    </Form.Item>
                    <Form.Item label="Năm sinh" name="namSinh">
                      <InputNumber style={{ width: '100%' }} controls={false} precision={0} />
                    </Form.Item>
                    <Form.Item label="Quốc tịch" name="quocTich" rules={[{ max: 100, message: 'Tối đa 100 ký tự.' }]}>
                      <Input />
                    </Form.Item>
                    <Form.Item label="Tiểu sử" name="tieuSu">
                      <Input.TextArea rows={3} />
                    </Form.Item>
                  </>
                }
              />
            ),
          },
          {
            key: 'categories',
            label: 'Thể loại',
            children: (
              <CatalogTab<TheLoai, LuuTheLoaiRequest>
                queryKey="categories"
                noun="thể loại"
                getId={(c) => c.maTheLoai}
                getName={(c) => c.tenTheLoai}
                useList={useCategories}
                api={categoriesApi}
                columns={categoryColumns}
                toBody={(v) => ({ tenTheLoai: v.tenTheLoai, moTa: emptyToNull(v.moTa) })}
                fields={
                  <>
                    <Form.Item
                      label="Tên thể loại"
                      name="tenTheLoai"
                      rules={[required('Vui lòng nhập tên thể loại.'), { max: 100, message: 'Tối đa 100 ký tự.' }]}
                    >
                      <Input autoFocus />
                    </Form.Item>
                    <Form.Item label="Mô tả" name="moTa" rules={[{ max: 500, message: 'Tối đa 500 ký tự.' }]}>
                      <Input.TextArea rows={3} />
                    </Form.Item>
                  </>
                }
              />
            ),
          },
          {
            key: 'publishers',
            label: 'Nhà xuất bản',
            children: (
              <CatalogTab<NhaXuatBan, LuuNhaXuatBanRequest>
                queryKey="publishers"
                noun="nhà xuất bản"
                getId={(p) => p.maNXB}
                getName={(p) => p.tenNXB}
                useList={usePublishers}
                api={publishersApi}
                columns={publisherColumns}
                toBody={(v) => ({
                  tenNXB: v.tenNXB,
                  diaChi: emptyToNull(v.diaChi),
                  soDienThoai: emptyToNull(v.soDienThoai),
                  email: emptyToNull(v.email),
                })}
                fields={
                  <>
                    <Form.Item
                      label="Tên nhà xuất bản"
                      name="tenNXB"
                      rules={[required('Vui lòng nhập tên nhà xuất bản.'), { max: 200, message: 'Tối đa 200 ký tự.' }]}
                    >
                      <Input autoFocus />
                    </Form.Item>
                    <Form.Item label="Địa chỉ" name="diaChi" rules={[{ max: 300, message: 'Tối đa 300 ký tự.' }]}>
                      <Input />
                    </Form.Item>
                    <Form.Item label="Số điện thoại" name="soDienThoai" rules={phoneRules}>
                      <Input />
                    </Form.Item>
                    <Form.Item label="Email" name="email" rules={optionalEmailRules}>
                      <Input />
                    </Form.Item>
                  </>
                }
              />
            ),
          },
        ]}
      />
    </>
  );
}
