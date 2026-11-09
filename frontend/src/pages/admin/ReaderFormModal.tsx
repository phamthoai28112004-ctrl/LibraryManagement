import { Col, DatePicker, Form, Input, Row, Select } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { useState } from 'react';
import { readersApi } from '../../api/readersApi';
import FormModal from '../../components/FormModal';
import { useAppMutation } from '../../hooks/useAppMutation';
import type { LuuBanDocRequest, ReaderDetail } from '../../types/readers';
import { LoaiBanDoc, enumOptions, gioiTinhMeta, loaiBanDocMeta } from '../../utils/enums';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';
import { DATE_FORMAT, toApiDate } from '../../utils/format';
import { optionalEmailRules, phoneRules, required, requiredValue } from '../../utils/validators';

type ReaderForm = Omit<LuuBanDocRequest, 'ngaySinh'> & { ngaySinh?: Dayjs | null };

interface ReaderFormModalProps {
  open: boolean;
  /** Có giá trị: sửa; không có: thêm mới. */
  reader?: ReaderDetail;
  onClose: () => void;
  onSaved?: (reader: ReaderDetail) => void;
}

export default function ReaderFormModal({ open, reader, onClose, onSaved }: ReaderFormModalProps) {
  const [form] = Form.useForm<ReaderForm>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const save = useAppMutation({
    mutationFn: (body: LuuBanDocRequest) => (reader ? readersApi.update(reader.maBanDoc, body) : readersApi.create(body)),
    invalidate: [['readers'], ['dashboard']],
    success: reader ? 'Đã cập nhật bạn đọc.' : 'Đã thêm bạn đọc.',
    onSuccess: (data) => {
      onClose();
      onSaved?.(data);
    },
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <FormModal<ReaderForm>
      open={open}
      title={reader ? 'Sửa thông tin bạn đọc' : 'Thêm bạn đọc'}
      width={640}
      form={form}
      initialValues={
        reader
          ? {
              hoTen: reader.hoTen,
              ngaySinh: reader.ngaySinh ? dayjs(reader.ngaySinh) : null,
              gioiTinh: reader.gioiTinh,
              loaiBanDoc: reader.loaiBanDoc,
              soGiayTo: reader.soGiayTo,
              email: reader.email,
              soDienThoai: reader.soDienThoai,
              diaChi: reader.diaChi,
            }
          : { loaiBanDoc: LoaiBanDoc.SinhVien }
      }
      confirmLoading={save.isPending}
      error={formError}
      onCancel={() => {
        setFormError(null);
        onClose();
      }}
      onFinish={(values) => {
        setFormError(null);
        save.mutate({
          hoTen: values.hoTen,
          ngaySinh: toApiDate(values.ngaySinh) ?? null,
          gioiTinh: values.gioiTinh ?? null,
          loaiBanDoc: values.loaiBanDoc,
          soGiayTo: values.soGiayTo,
          email: values.email || null,
          soDienThoai: values.soDienThoai || null,
          diaChi: values.diaChi || null,
        });
      }}
    >
      <Row gutter={16}>
        <Col xs={24} sm={12}>
          <Form.Item label="Họ và tên" name="hoTen" rules={[required('Vui lòng nhập họ tên.'), { max: 150 }]}>
            <Input autoFocus />
          </Form.Item>
        </Col>
        <Col xs={24} sm={12}>
          <Form.Item
            label="Số giấy tờ"
            name="soGiayTo"
            rules={[
              required('Vui lòng nhập số giấy tờ.'),
              { max: 20, message: 'Số giấy tờ tối đa 20 ký tự.' },
              { pattern: /^[A-Za-z0-9]*$/, message: 'Chỉ gồm chữ không dấu và chữ số.' },
            ]}
          >
            <Input />
          </Form.Item>
        </Col>
        <Col xs={24} sm={12}>
          <Form.Item label="Loại bạn đọc" name="loaiBanDoc" rules={[requiredValue('Vui lòng chọn loại bạn đọc.')]}>
            <Select options={enumOptions(loaiBanDocMeta)} />
          </Form.Item>
        </Col>
        <Col xs={24} sm={12}>
          <Form.Item label="Giới tính" name="gioiTinh">
            <Select allowClear placeholder="Chọn giới tính" options={enumOptions(gioiTinhMeta)} />
          </Form.Item>
        </Col>
        <Col xs={24} sm={12}>
          <Form.Item label="Ngày sinh" name="ngaySinh">
            <DatePicker
              style={{ width: '100%' }}
              format={DATE_FORMAT}
              placeholder="Chọn ngày"
              disabledDate={(d) => d.isAfter(dayjs(), 'day')}
            />
          </Form.Item>
        </Col>
        <Col xs={24} sm={12}>
          <Form.Item label="Số điện thoại" name="soDienThoai" rules={phoneRules}>
            <Input />
          </Form.Item>
        </Col>
        <Col xs={24}>
          <Form.Item label="Email" name="email" rules={optionalEmailRules}>
            <Input />
          </Form.Item>
        </Col>
        <Col xs={24}>
          <Form.Item label="Địa chỉ" name="diaChi" rules={[{ max: 300, message: 'Địa chỉ tối đa 300 ký tự.' }]}>
            <Input />
          </Form.Item>
        </Col>
      </Row>
    </FormModal>
  );
}
