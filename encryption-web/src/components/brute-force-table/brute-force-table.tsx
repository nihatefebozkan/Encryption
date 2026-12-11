import { Table, Tag } from 'antd'
import { useTranslation } from 'react-i18next'
import type { BruteCandidate } from '../../types/flow'
import './styles/index.css'

type Props = { candidates: BruteCandidate[] }

/** 28 anahtarın hepsi denenir; en düşük ki-kare puanı doğru metne en yakın adaydır. */
export default function BruteForceTable({ candidates }: Props) {
  const { t } = useTranslation()

  return (
    <Table<BruteCandidate>
      className="brute-force-table"
      size="small"
      rowKey="shift"
      dataSource={candidates}
      pagination={false}
      scroll={{ x: 'max-content', y: 320 }}
      rowClassName={row => (row.rank === 1 ? 'brute-force-table__row--best' : '')}
      columns={[
        { title: t('flow.bruteColumns.rank'), dataIndex: 'rank', width: 52, align: 'right' },
        { title: t('flow.bruteColumns.shift'), dataIndex: 'shift', width: 80, align: 'right' },
        {
          title: t('flow.bruteColumns.keyLetter'),
          dataIndex: 'keyLetter',
          width: 72,
          render: (value: string) => <Tag bordered={false}>{value}</Tag>,
        },
        {
          title: t('flow.bruteColumns.candidate'),
          dataIndex: 'candidate',
          render: (value: string) => <code className="brute-force-table__text">{value}</code>,
        },
        {
          title: t('flow.bruteColumns.score'),
          dataIndex: 'score',
          width: 90,
          align: 'right',
          render: (value: number) => <span className="brute-force-table__score">{value}</span>,
        },
      ]}
    />
  )
}
