import { Card, Empty, Grid, Segmented, Space, Spin, Table, type TableColumnsType } from 'antd';
import { useState, type ReactNode } from 'react';
import { Bar, BarChart, CartesianGrid, LabelList, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { chartTheme } from '../utils/chartTheme';
import { formatNumber } from '../utils/format';
import ChartTooltip from './ChartTooltip';

export interface BarDatum {
  key: string;
  label: string;
  value: number;
}

interface BarChartCardProps {
  title: ReactNode;
  data: BarDatum[] | undefined;
  /** Tên đại lượng trong tooltip và tiêu đề cột của bảng. */
  seriesName: string;
  /** Tiêu đề cột nhãn của bảng. */
  categoryHeader: string;
  /** true: cột nằm ngang, phù hợp nhãn dài như tên sách. */
  horizontal?: boolean;
  loading?: boolean;
  extra?: ReactNode;
  emptyText?: string;
}

type ViewMode = 'chart' | 'table';

const VIEW_OPTIONS: { value: ViewMode; label: string }[] = [
  { value: 'chart', label: 'Biểu đồ' },
  { value: 'table', label: 'Bảng' },
];

const AXIS_TICK = { fill: chartTheme.axisText, fontSize: 12 };
const ROW_HEIGHT = 38;

function truncate(text: string, maxLength: number): string {
  return text.length > maxLength ? `${text.slice(0, maxLength - 1)}…` : text;
}

/** Biểu đồ cột một series, có thể chuyển sang bảng để đọc từng giá trị. */
export default function BarChartCard({
  title,
  data,
  seriesName,
  categoryHeader,
  horizontal = false,
  loading,
  extra,
  emptyText = 'Chưa có dữ liệu trong khoảng thời gian này',
}: BarChartCardProps) {
  const [view, setView] = useState<ViewMode>('chart');
  const screens = Grid.useBreakpoint();
  const isNarrow = screens.md === false;

  const hasData = (data?.length ?? 0) > 0 && data?.some((d) => d.value > 0);

  const columns: TableColumnsType<BarDatum> = [
    { title: categoryHeader, dataIndex: 'label' },
    { title: seriesName, dataIndex: 'value', width: 140, align: 'right', render: formatNumber },
  ];

  const renderChart = (items: BarDatum[]) => {
    if (horizontal) {
      return (
        <ResponsiveContainer width="100%" height={items.length * ROW_HEIGHT + 16}>
          <BarChart layout="vertical" data={items} margin={{ top: 4, right: 36, bottom: 4, left: 0 }}>
            <XAxis type="number" hide allowDecimals={false} />
            <YAxis
              type="category"
              dataKey="label"
              width={isNarrow ? 120 : 260}
              tickLine={false}
              axisLine={false}
              tick={AXIS_TICK}
              interval={0}
              tickFormatter={(value: string) => truncate(value, isNarrow ? 17 : 40)}
            />
            <Tooltip cursor={{ fill: chartTheme.hover }} content={<ChartTooltip />} />
            <Bar dataKey="value" name={seriesName} fill={chartTheme.series[0]} maxBarSize={20} radius={[0, 4, 4, 0]}>
              <LabelList dataKey="value" position="right" fill={chartTheme.labelText} fontSize={12} />
            </Bar>
          </BarChart>
        </ResponsiveContainer>
      );
    }

    return (
      <ResponsiveContainer width="100%" height={300}>
        <BarChart data={items} margin={{ top: 8, right: 8, bottom: 0, left: -16 }}>
          <CartesianGrid vertical={false} stroke={chartTheme.grid} />
          <XAxis
            dataKey="label"
            tickLine={false}
            axisLine={{ stroke: chartTheme.grid }}
            tick={AXIS_TICK}
            minTickGap={18}
          />
          <YAxis allowDecimals={false} tickLine={false} axisLine={false} tick={AXIS_TICK} />
          <Tooltip cursor={{ fill: chartTheme.hover }} content={<ChartTooltip />} />
          <Bar dataKey="value" name={seriesName} fill={chartTheme.series[0]} maxBarSize={24} radius={[4, 4, 0, 0]} />
        </BarChart>
      </ResponsiveContainer>
    );
  };

  return (
    <Card
      title={title}
      extra={
        <Space wrap>
          {extra}
          <Segmented<ViewMode> size="small" options={VIEW_OPTIONS} value={view} onChange={setView} />
        </Space>
      }
    >
      <Spin spinning={loading === true}>
        {!hasData || !data ? (
          <Empty style={{ padding: 32 }} description={loading ? ' ' : emptyText} />
        ) : view === 'chart' ? (
          renderChart(data)
        ) : (
          <Table
            rowKey="key"
            size="small"
            columns={columns}
            dataSource={data}
            pagination={{ pageSize: 10, hideOnSinglePage: true }}
            scroll={{ x: true }}
          />
        )}
      </Spin>
    </Card>
  );
}
