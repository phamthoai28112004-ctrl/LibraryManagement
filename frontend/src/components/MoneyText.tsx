import { formatMoney } from '../utils/format';

interface MoneyTextProps {
  value: number | null | undefined;
  strong?: boolean;
  danger?: boolean;
}

export default function MoneyText({ value, strong, danger }: MoneyTextProps) {
  return (
    <span style={{ fontWeight: strong ? 600 : undefined, color: danger ? '#cf1322' : undefined, whiteSpace: 'nowrap' }}>
      {formatMoney(value)}
    </span>
  );
}
