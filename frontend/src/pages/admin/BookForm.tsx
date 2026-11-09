import { Button, Col, Form, Input, InputNumber, Row, Select } from 'antd';
import { useState } from 'react';
import { booksApi } from '../../api/booksApi';
import ErrorNotice from '../../components/ErrorNotice';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useAllAuthors, useAllCategories, useAllPublishers } from '../../hooks/useCatalog';
import type { BookDetail, LuuDauSachRequest } from '../../types/books';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { required, requiredValue } from '../../utils/validators';

const groupThousands = (value: number | string | undefined) =>
  value === undefined || value === '' ? '' : String(value).replace(/\B(?=(\d{3})+(?!\d))/g, '.');

interface BookFormProps {
  book?: BookDetail;
  onSaved?: (book: BookDetail) => void;
}

export default function BookForm({ book, onSaved }: BookFormProps) {
  const [form] = Form.useForm<LuuDauSachRequest>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);
  const authors = useAllAuthors();
  const categories = useAllCategories();
  const publishers = useAllPublishers();

  const save = useAppMutation({
    mutationFn: (body: LuuDauSachRequest) => (book ? booksApi.update(book.maDauSach, body) : booksApi.create(body)),
    invalidate: [['books'], ['authors'], ['categories'], ['publishers'], ['dashboard']],
    success: book ? 'Đã cập nhật đầu sách.' : 'Đã thêm đầu sách.',
    onSuccess: (data) => {
      setFormError(null);
      onSaved?.(data);
    },
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <Form<LuuDauSachRequest>
      form={form}
      layout="vertical"
      requiredMark={false}
      initialValues={
        book
          ? {
              isbn: book.isbn,
              tenSach: book.tenSach,
              maTheLoai: book.maTheLoai,
              maNXB: book.maNXB,
              namXuatBan: book.namXuatBan,
              soTrang: book.soTrang,
              ngonNgu: book.ngonNgu,
              giaBia: book.giaBia,
              moTa: book.moTa,
              maTacGias: book.tacGias.map((a) => a.maTacGia),
            }
          : { maTacGias: [], ngonNgu: 'Tiếng Việt' }
      }
      onFinish={(values) => {
        setFormError(null);
        save.mutate({
          ...values,
          isbn: values.isbn?.trim() || null,
          maNXB: values.maNXB ?? null,
          namXuatBan: values.namXuatBan ?? null,
          soTrang: values.soTrang ?? null,
          ngonNgu: values.ngonNgu || null,
          moTa: values.moTa || null,
          maTacGias: values.maTacGias ?? [],
        });
      }}
    >
      <ErrorNotice description={formError} />
      <Row gutter={16}>
        <Col xs={24}>
          <Form.Item
            label="Tên sách"
            name="tenSach"
            rules={[required('Vui lòng nhập tên sách.'), { max: 300, message: 'Tên sách tối đa 300 ký tự.' }]}
          >
            <Input />
          </Form.Item>
        </Col>
        <Col xs={24}>
          <Form.Item label="Tác giả" name="maTacGias" extra="Thứ tự chọn là thứ tự hiển thị.">
            <Select
              mode="multiple"
              showSearch
              optionFilterProp="label"
              placeholder="Chọn tác giả"
              loading={authors.isPending}
              options={authors.data?.map((a) => ({ value: a.maTacGia, label: a.tenTacGia }))}
            />
          </Form.Item>
        </Col>
        <Col xs={24} sm={12}>
          <Form.Item label="Thể loại" name="maTheLoai" rules={[requiredValue('Vui lòng chọn thể loại.')]}>
            <Select
              showSearch
              optionFilterProp="label"
              placeholder="Chọn thể loại"
              loading={categories.isPending}
              options={categories.data?.map((c) => ({ value: c.maTheLoai, label: c.tenTheLoai }))}
            />
          </Form.Item>
        </Col>
        <Col xs={24} sm={12}>
          <Form.Item label="Nhà xuất bản" name="maNXB">
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn nhà xuất bản"
              loading={publishers.isPending}
              options={publishers.data?.map((p) => ({ value: p.maNXB, label: p.tenNXB }))}
            />
          </Form.Item>
        </Col>
        <Col xs={24} sm={12}>
          <Form.Item label="ISBN" name="isbn">
            <Input placeholder="10 hoặc 13 ký tự" />
          </Form.Item>
        </Col>
        <Col xs={24} sm={12}>
          <Form.Item label="Giá bìa (đ)" name="giaBia" rules={[requiredValue('Vui lòng nhập giá bìa.')]}>
            <InputNumber<number>
              style={{ width: '100%' }}
              min={0}
              precision={0}
              controls={false}
              formatter={groupThousands}
              parser={(value) => Number(value?.replace(/\./g, '') ?? 0)}
            />
          </Form.Item>
        </Col>
        <Col xs={12} sm={8}>
          <Form.Item label="Năm xuất bản" name="namXuatBan">
            <InputNumber style={{ width: '100%' }} controls={false} precision={0} />
          </Form.Item>
        </Col>
        <Col xs={12} sm={8}>
          <Form.Item label="Số trang" name="soTrang">
            <InputNumber style={{ width: '100%' }} controls={false} min={1} precision={0} />
          </Form.Item>
        </Col>
        <Col xs={24} sm={8}>
          <Form.Item label="Ngôn ngữ" name="ngonNgu" rules={[{ max: 50, message: 'Ngôn ngữ tối đa 50 ký tự.' }]}>
            <Input />
          </Form.Item>
        </Col>
        <Col xs={24}>
          <Form.Item label="Mô tả" name="moTa" rules={[{ max: 10000, message: 'Mô tả tối đa 10.000 ký tự.' }]}>
            <Input.TextArea rows={4} />
          </Form.Item>
        </Col>
      </Row>
      <Button type="primary" htmlType="submit" loading={save.isPending}>
        {book ? 'Lưu thay đổi' : 'Thêm đầu sách'}
      </Button>
    </Form>
  );
}
