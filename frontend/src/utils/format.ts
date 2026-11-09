import dayjs, { type Dayjs } from 'dayjs';

const numberFormatter = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });

export const DATE_FORMAT = 'DD/MM/YYYY';
const DATE_TIME_FORMAT = 'DD/MM/YYYY HH:mm';
const API_DATE_FORMAT = 'YYYY-MM-DD';

export function formatNumber(value: number | null | undefined): string {
  return value === null || value === undefined ? '—' : numberFormatter.format(value);
}

/** 12000 → "12.000 đ". */
export function formatMoney(value: number | null | undefined): string {
  return value === null || value === undefined ? '—' : `${numberFormatter.format(value)} đ`;
}

export function formatDate(value: string | null | undefined): string {
  return value ? dayjs(value).format(DATE_FORMAT) : '—';
}

export function formatDateTime(value: string | null | undefined): string {
  return value ? dayjs(value).format(DATE_TIME_FORMAT) : '—';
}

/** Định dạng ngày gửi lên API (DateOnly). */
export function toApiDate(value: Dayjs | null | undefined): string | undefined {
  return value ? value.format(API_DATE_FORMAT) : undefined;
}

/** Số ngày từ hôm nay đến ngày cho trước; âm nghĩa là đã qua. */
export function daysFromToday(value: string): number {
  return dayjs(value).startOf('day').diff(dayjs().startOf('day'), 'day');
}
