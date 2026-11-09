import { Button, Card, Col, Form, InputNumber, Row, type FormRule } from 'antd';
import { useState } from 'react';
import { settingsApi } from '../../api/adminApi';
import ErrorNotice from '../../components/ErrorNotice';
import PageHeader from '../../components/PageHeader';
import PageSpin from '../../components/PageSpin';
import { useAppMutation } from '../../hooks/useAppMutation';
import { useSettings } from '../../hooks/useManagement';
import type { QuyDinh } from '../../types/management';
import { applyFormErrors, type ErrorDescription } from '../../utils/errors';

const MAX_DAYS = 3650;
const MAX_FEE = 10_000_000;

function positiveIntRules(label: string): FormRule[] {
  return [
    { required: true, message: `${label} là bắt buộc.` },
    { type: 'number', min: 1, max: MAX_DAYS, message: `${label} phải từ 1 đến ${MAX_DAYS}.` },
  ];
}

interface FieldDef {
  name: keyof QuyDinh;
  label: string;
  hint: string;
  suffix: string;
}

const GROUPS: { title: string; fields: FieldDef[] }[] = [
  {
    title: 'Thẻ thư viện',
    fields: [{ name: 'soThangHieuLucThe', label: 'Số tháng hiệu lực thẻ', hint: 'QD01', suffix: 'tháng' }],
  },
  {
    title: 'Mượn và gia hạn',
    fields: [
      { name: 'soCuonToiDa', label: 'Số cuốn mượn tối đa', hint: 'QD02', suffix: 'cuốn' },
      { name: 'soNgayMuon', label: 'Số ngày mượn', hint: 'QD03', suffix: 'ngày' },
      { name: 'soLanGiaHanToiDa', label: 'Số lần gia hạn tối đa', hint: 'QD04', suffix: 'lần' },
      { name: 'soNgayGiaHan', label: 'Số ngày mỗi lần gia hạn', hint: 'QD04', suffix: 'ngày' },
    ],
  },
  {
    title: 'Đặt trước và yêu cầu mượn',
    fields: [
      { name: 'soDatTruocToiDa', label: 'Số đặt trước tối đa', hint: 'QD09', suffix: 'đặt trước' },
      { name: 'soNgayGiuDatTruoc', label: 'Số ngày giữ sách đặt trước', hint: 'QD09', suffix: 'ngày' },
      { name: 'soNgayNhanYeuCauMuon', label: 'Số ngày nhận yêu cầu mượn', hint: 'QD10', suffix: 'ngày' },
    ],
  },
];

function SettingsForm({ settings }: { settings: QuyDinh }) {
  const [form] = Form.useForm<QuyDinh>();
  const [formError, setFormError] = useState<ErrorDescription | null>(null);

  const save = useAppMutation({
    mutationFn: settingsApi.update,
    invalidate: [['settings']],
    success: 'Đã cập nhật quy định.',
    onSuccess: () => setFormError(null),
    onError: (error) => setFormError(applyFormErrors(form, error)),
  });

  return (
    <Form<QuyDinh>
      form={form}
      layout="vertical"
      requiredMark={false}
      initialValues={settings}
      onFinish={(values) => {
        setFormError(null);
        save.mutate(values);
      }}
    >
      <ErrorNotice description={formError} />
      <Row gutter={[16, 16]}>
        {GROUPS.map((group) => (
          <Col xs={24} xl={12} key={group.title}>
            <Card title={group.title} style={{ height: '100%' }}>
              <Row gutter={16}>
                {group.fields.map((field) => (
                  <Col xs={24} sm={12} key={field.name}>
                    <Form.Item
                      label={`${field.label} (${field.hint})`}
                      name={field.name}
                      rules={positiveIntRules(field.label)}
                    >
                      <InputNumber style={{ width: '100%' }} min={1} max={MAX_DAYS} precision={0} suffix={field.suffix} />
                    </Form.Item>
                  </Col>
                ))}
              </Row>
            </Card>
          </Col>
        ))}
        <Col xs={24} xl={12}>
          <Card title="Phí" style={{ height: '100%' }}>
            <Row gutter={16}>
              <Col xs={24} sm={12}>
                <Form.Item
                  label="Phí trễ hạn mỗi ngày (QD05)"
                  name="phiTreHanMoiNgay"
                  rules={[
                    { required: true, message: 'Phí trễ hạn mỗi ngày là bắt buộc.' },
                    { type: 'number', min: 1, max: MAX_FEE, message: 'Phí phải lớn hơn 0 và không quá 10.000.000 đ.' },
                  ]}
                >
                  <InputNumber style={{ width: '100%' }} min={1} max={MAX_FEE} precision={0} suffix="đ" />
                </Form.Item>
              </Col>
            </Row>
          </Card>
        </Col>
      </Row>
      <Button type="primary" htmlType="submit" size="large" loading={save.isPending} style={{ marginTop: 16 }}>
        Lưu quy định
      </Button>
    </Form>
  );
}

export default function SettingsPage() {
  const settings = useSettings();

  return (
    <>
      <PageHeader title="Quy định" subtitle="Thay đổi có hiệu lực ngay cho các giao dịch mới." />
      {settings.isPending && <PageSpin />}
      {settings.isError && <ErrorNotice error={settings.error} onRetry={() => void settings.refetch()} />}
      {settings.data && <SettingsForm key={settings.dataUpdatedAt} settings={settings.data} />}
    </>
  );
}
