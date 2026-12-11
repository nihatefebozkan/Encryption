import { Card, Tooltip } from 'antd'
import { QuestionCircleOutlined } from '@ant-design/icons'
import type { ReactNode } from 'react'
import './styles/index.css'

type Props = {
  title?: ReactNode
  /** Soru işareti ikonunda gösterilecek açıklama. */
  hint?: ReactNode
  extra?: ReactNode
  children: ReactNode
}

export default function Panel({ title, hint, extra, children }: Props) {
  const heading = title && (
    <span className="panel__title">
      {title}
      {hint && (
        <Tooltip title={hint}>
          <QuestionCircleOutlined className="panel__hint" />
        </Tooltip>
      )}
    </span>
  )

  return (
    <Card className="panel" title={heading} extra={extra} size="small">
      {children}
    </Card>
  )
}
