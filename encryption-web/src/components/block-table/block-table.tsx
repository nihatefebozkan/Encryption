import { Table } from 'antd'
import { useTranslation } from 'react-i18next'
import { partColors } from '../../common/theme'
import type { CtrBlock } from '../../types/flow'
import './styles/index.css'

type Props = { blocks: CtrBlock[] }

/** CTR blokları: sayaç → anahtar akışı → düz metin ⊕ akış = şifreli. */
export default function BlockTable({ blocks }: Props) {
  const { t } = useTranslation()

  return (
    <Table<CtrBlock>
      className="block-table"
      size="small"
      rowKey="index"
      dataSource={blocks}
      pagination={false}
      scroll={{ x: 'max-content' }}
      columns={[
        { title: t('flow.ctrColumns.index'), dataIndex: 'index', width: 52, align: 'right' },
        {
          title: t('flow.ctrColumns.counter'),
          dataIndex: 'counter',
          render: (value: string) => <code className="block-table__hex">{value}</code>,
        },
        {
          title: t('flow.ctrColumns.keystream'),
          dataIndex: 'keystream',
          render: (value: string) => <code className="block-table__hex">{value}</code>,
        },
        {
          title: t('flow.ctrColumns.plain'),
          dataIndex: 'plainHex',
          render: (value: string, row) => (
            <div className="block-table__plain">
              <code className="block-table__hex">{value}</code>
              <span className="block-table__text">{row.plainText}</span>
            </div>
          ),
        },
        {
          title: t('flow.ctrColumns.cipher'),
          dataIndex: 'cipherHex',
          render: (value: string) => (
            <code className="block-table__hex" style={{ color: partColors.body }}>{value}</code>
          ),
        },
      ]}
    />
  )
}
