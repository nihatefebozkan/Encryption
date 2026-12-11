import { useTranslation } from 'react-i18next'
import type { TraceStep } from '../../types/flow'
import './styles/index.css'

type Props = { trace: TraceStep[] }

/** Harf harf: hangi karakter, hangi anahtar harfiyle, kaç kaydırıldı, ne oldu. */
export default function TraceTable({ trace }: Props) {
  const { t } = useTranslation()

  return (
    <div className="trace-table">
      <div className="trace-table__row trace-table__row--head">
        <span className="trace-table__label">{t('flow.traceColumns.input')}</span>
        {trace.map((step, index) => (
          <span key={index} className="trace-table__cell">{step.input}</span>
        ))}
      </div>

      <div className="trace-table__row">
        <span className="trace-table__label">{t('flow.traceColumns.keyLetter')}</span>
        {trace.map((step, index) => (
          <span key={index} className="trace-table__cell trace-table__cell--key">{step.keyLetter}</span>
        ))}
      </div>

      <div className="trace-table__row">
        <span className="trace-table__label">{t('flow.traceColumns.shift')}</span>
        {trace.map((step, index) => (
          <span key={index} className="trace-table__cell trace-table__cell--shift">
            {step.keyLetter === ' ' ? '·' : step.shift}
          </span>
        ))}
      </div>

      <div className="trace-table__row trace-table__row--out">
        <span className="trace-table__label">{t('flow.traceColumns.output')}</span>
        {trace.map((step, index) => (
          <span key={index} className="trace-table__cell">{step.output}</span>
        ))}
      </div>
    </div>
  )
}
