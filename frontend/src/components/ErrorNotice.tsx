import { Alert, Button } from 'antd';
import { describeError, type ErrorDescription } from '../utils/errors';

interface ErrorNoticeProps {
  error?: unknown;
  /** Lỗi đã được mô tả sẵn (vd: phần còn lại sau applyFormErrors). */
  description?: ErrorDescription | null;
  onRetry?: () => void;
}

/** Khung lỗi hiển thị rõ thông báo chính và từng lý do bị từ chối. */
export default function ErrorNotice({ error, description, onRetry }: ErrorNoticeProps) {
  const info = description ?? (error ? describeError(error) : null);
  if (!info) return null;

  return (
    <Alert
      type="error"
      showIcon
      title={info.message}
      description={
        info.reasons.length > 0 ? (
          <ul style={{ margin: 0, paddingLeft: 18 }}>
            {info.reasons.map((reason) => (
              <li key={reason}>{reason}</li>
            ))}
          </ul>
        ) : undefined
      }
      action={
        onRetry ? (
          <Button size="small" onClick={onRetry}>
            Thử lại
          </Button>
        ) : undefined
      }
      style={{ marginBottom: 16 }}
    />
  );
}
