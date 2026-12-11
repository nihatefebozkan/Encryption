import type { ReactNode } from 'react'
import { useDocumentTitle } from '../../common/document-title'
import './styles/index.css'

type Props = {
  title: string
  subtitle?: ReactNode
  extra?: ReactNode
  children: ReactNode
}

/** Sayfa iskeleti: başlık, açıklama ve içerik. Sekme başlığını da ayarlar. */
export default function Page({ title, subtitle, extra, children }: Props) {
  useDocumentTitle(title)

  return (
    <div className="page">
      <header className="page__header">
        <div className="page__heading">
          <h1 className="page__title">{title}</h1>
          {subtitle && <p className="page__subtitle">{subtitle}</p>}
        </div>
        {extra && <div className="page__extra">{extra}</div>}
      </header>

      <div className="page__body">{children}</div>
    </div>
  )
}
