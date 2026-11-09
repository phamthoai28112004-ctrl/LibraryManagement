import { Tag } from 'antd';
import type { EnumMeta } from '../utils/enums';

interface StatusTagProps<V extends number | string> {
  meta: Record<V, EnumMeta>;
  value: V | null | undefined;
}

/** Tag có nhãn tiếng Việt và màu theo bảng trong utils/enums.ts. */
export default function StatusTag<V extends number | string>({ meta, value }: StatusTagProps<V>) {
  if (value === null || value === undefined) return <span>—</span>;
  const item = meta[value];
  return <Tag color={item?.color}>{item?.label ?? String(value)}</Tag>;
}
