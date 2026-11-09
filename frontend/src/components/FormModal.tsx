import { Form, Modal, type FormInstance } from 'antd';
import type { ReactNode } from 'react';
import type { ErrorDescription } from '../utils/errors';
import ErrorNotice from './ErrorNotice';

interface FormModalProps<T extends object> {
  open: boolean;
  title: string;
  form: FormInstance<T>;
  initialValues?: Partial<T>;
  okText?: string;
  width?: number;
  confirmLoading?: boolean;
  error?: ErrorDescription | null;
  onCancel: () => void;
  onFinish: (values: T) => void;
  children: ReactNode;
}

/** Modal chứa Form: Enter để gửi, mỗi lần mở là một form mới theo initialValues. */
export default function FormModal<T extends object>({
  open,
  title,
  form,
  initialValues,
  okText = 'Lưu',
  width,
  confirmLoading,
  error,
  onCancel,
  onFinish,
  children,
}: FormModalProps<T>) {
  return (
    <Modal
      open={open}
      title={title}
      okText={okText}
      cancelText="Đóng"
      width={width}
      confirmLoading={confirmLoading}
      onOk={() => form.submit()}
      onCancel={onCancel}
      destroyOnHidden
      modalRender={(node) => (
        <Form
          form={form}
          layout="vertical"
          requiredMark={false}
          preserve={false}
          initialValues={initialValues}
          onFinish={onFinish}
        >
          {node}
        </Form>
      )}
    >
      <ErrorNotice description={error} />
      {children}
    </Modal>
  );
}
