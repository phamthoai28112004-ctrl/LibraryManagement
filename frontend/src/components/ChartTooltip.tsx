import type { TooltipContentProps } from 'recharts';
import { formatNumber } from '../utils/format';

type ChartTooltipProps = Partial<TooltipContentProps<number, string>> & {
  formatValue?: (value: number) => string;
};

/** Tooltip chung: giá trị nổi bật, tên series phụ; nhãn đặt bên cạnh vạch màu nên chữ luôn dễ đọc. */
export default function ChartTooltip({ active, payload, label, formatValue = formatNumber }: ChartTooltipProps) {
  if (!active || !payload?.length) return null;

  return (
    <div className="chart-tooltip">
      <div className="chart-tooltip__label">{label}</div>
      {payload.map((entry) => (
        <div key={String(entry.dataKey)} className="chart-tooltip__row">
          <span className="chart-tooltip__key" style={{ background: entry.color }} />
          <strong>{formatValue(Number(entry.value))}</strong>
          <span className="chart-tooltip__name">{entry.name}</span>
        </div>
      ))}
    </div>
  );
}
