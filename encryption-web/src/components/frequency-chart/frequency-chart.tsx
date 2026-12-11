import { Tooltip } from 'antd'
import { useTranslation } from 'react-i18next'
import './styles/index.css'

type Props = {
  alphabet: string
  plain: number[]
  cipher: number[]
  reference: number[]
}

/**
 * Harf sıklığı: her harf için düz metin, şifreli metin ve dilin beklenen
 * dağılımı yan yana. Şifreli sütunlar dilin dağılımına benziyorsa yöntem zayıftır.
 */
export default function FrequencyChart({ alphabet, plain, cipher, reference }: Props) {
  const { t } = useTranslation()
  const letters = [...alphabet]
  const max = Math.max(1, ...plain, ...cipher, ...reference)

  const series = [
    { key: 'plain', label: t('flow.frequencyPlain'), values: plain },
    { key: 'cipher', label: t('flow.frequencyCipher'), values: cipher },
    { key: 'reference', label: t('flow.frequencyTurkish'), values: reference },
  ]

  return (
    <div className="frequency-chart">
      <div className="frequency-chart__legend">
        {series.map(item => (
          <span key={item.key} className="frequency-chart__legend-item">
            <span className={`frequency-chart__swatch frequency-chart__swatch--${item.key}`} />
            {item.label}
          </span>
        ))}
      </div>

      <div className="frequency-chart__grid">
        {letters.map((letter, index) => (
          <div key={letter} className="frequency-chart__column">
            <div className="frequency-chart__bars">
              {series.map(item => (
                <Tooltip
                  key={item.key}
                  title={`${letter} · ${item.label}: %${(item.values[index] ?? 0).toFixed(2)}`}
                >
                  <span
                    className={`frequency-chart__bar frequency-chart__bar--${item.key}`}
                    style={{ height: `${((item.values[index] ?? 0) / max) * 100}%` }}
                  />
                </Tooltip>
              ))}
            </div>
            <span className="frequency-chart__letter">{letter}</span>
          </div>
        ))}
      </div>
    </div>
  )
}
