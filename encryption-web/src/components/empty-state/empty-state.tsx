import { Empty } from 'antd'
import type { ReactNode } from 'react'
import './styles/index.css'

type Props = {
  description: ReactNode
  children?: ReactNode
}

export default function EmptyState({ description, children }: Props) {
  return (
    <div className="empty-state">
      <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={description}>
        {children}
      </Empty>
    </div>
  )
}
