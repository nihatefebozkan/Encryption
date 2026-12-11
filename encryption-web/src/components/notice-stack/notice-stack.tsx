import { Alert } from 'antd'
import type { ReactNode } from 'react'
import './styles/index.css'

export type Notice = {
  type: 'error' | 'warning' | 'info' | 'success'
  title: ReactNode
  description?: ReactNode
}

type Props = {
  /** Falsy girdiler atlanır; çağıran taraf koşulu doğrudan dizide yazabilir. */
  notices: (Notice | string | false | null | undefined)[]
}

export default function NoticeStack({ notices }: Props) {
  const visible = notices.filter((notice): notice is Notice => typeof notice === 'object' && notice !== null)

  if (visible.length === 0) return null

  return (
    <div className="notice-stack">
      {visible.map((notice, index) => (
        <Alert
          key={index}
          type={notice.type}
          showIcon
          title={notice.title}
          description={notice.description}
        />
      ))}
    </div>
  )
}
