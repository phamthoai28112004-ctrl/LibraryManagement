import type { ReactNode } from 'react';
import { Link } from 'react-router';

interface StatCardProps {
  label: string;
  value: string;
  icon?: ReactNode;
  /** Bấm vào thẻ để mở danh sách chi tiết. */
  to?: string;
}

export default function StatCard({ label, value, icon, to }: StatCardProps) {
  const body = (
    <div className={`stat-card${to ? ' stat-card--link' : ''}`}>
      <div className="stat-card__label">
        {icon}
        <span>{label}</span>
      </div>
      <div className="stat-card__value">{value}</div>
    </div>
  );

  return to ? (
    <Link to={to} style={{ textDecoration: 'none', color: 'inherit' }}>
      {body}
    </Link>
  ) : (
    body
  );
}
