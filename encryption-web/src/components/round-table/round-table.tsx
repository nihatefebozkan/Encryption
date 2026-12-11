import { Table } from 'antd'
import { useTranslation } from 'react-i18next'
import type { FeistelRound } from '../../types/flow'
import './styles/index.css'

type Props = { rounds: FeistelRound[] }

/** Feistel'in 16 turu: her satır bir turun giriş, ara ve çıkış değerleri. */
export default function RoundTable({ rounds }: Props) {
  const { t } = useTranslation()

  const hex = (value: string) => <code className="round-table__hex">{value}</code>

  return (
    <Table<FeistelRound>
      className="round-table"
      size="small"
      rowKey="round"
      dataSource={rounds}
      pagination={false}
      scroll={{ x: 'max-content' }}
      columns={[
        { title: t('flow.rounds.round'), dataIndex: 'round', width: 64, align: 'right' },
        { title: t('flow.rounds.left'), dataIndex: 'l', render: hex },
        { title: t('flow.rounds.right'), dataIndex: 'r', render: hex },
        { title: t('flow.rounds.key'), dataIndex: 'k', render: hex },
        { title: t('flow.rounds.xor'), dataIndex: 'x', render: hex },
        { title: t('flow.rounds.sbox'), dataIndex: 's', render: hex },
        { title: t('flow.rounds.f'), dataIndex: 'f', render: hex },
        { title: t('flow.rounds.newLeft'), dataIndex: 'newL', render: hex },
        { title: t('flow.rounds.newRight'), dataIndex: 'newR', render: hex },
      ]}
    />
  )
}
