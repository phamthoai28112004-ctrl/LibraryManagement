// Đã kiểm tra tách biệt cho người mù màu; thứ tự cố định, màu theo đối tượng chứ không theo thứ hạng.
export const chartTheme = {
  series: ['#0d9488', '#eb6834', '#6250d6'],
  grid: '#eef0f2',
  axisText: '#6b7280',
  labelText: '#374151',
  surface: '#ffffff',
  hover: 'rgba(15, 23, 42, 0.05)',
} as const;

const compactFormatter = new Intl.NumberFormat('vi-VN', { notation: 'compact', maximumFractionDigits: 1 });

/** Rút gọn số lớn cho nhãn trục: 50000 → "50 N". */
export function formatCompact(value: number): string {
  return compactFormatter.format(value);
}
