import { Tooltip } from 'antd'
import { useTranslation } from 'react-i18next'
import { partColors } from '../../common/theme'
import { partKeys } from '../../common/algorithm-labels'
import type { LayoutPart } from '../../types/flow'
import { hexBytes } from '../../utils/format'
import './styles/index.css'

type Props = { layout: LayoutPart[] }

/**
 * Zarfın baytları tek şerit hâlinde, parça parça renklendirilmiş.
 * Altındaki rozetler her parçanın adını ve kaç bayt olduğunu söyler.
 */
export default function ByteLayout({ layout }: Props) {
  const { t } = useTranslation()

  const label = (part: LayoutPart) => {
    const key = partKeys[part.kind]
    return key ? t(key) : part.kind
  }

  return (
    <div className="byte-layout">
      <div className="byte-layout__strip">
        {layout.map((part, index) => (
          <Tooltip key={index} title={`${label(part)} · ${hexBytes(part.hex)} ${t('common.bytes')}`}>
            <span
              className="byte-layout__part"
              style={{ color: partColors[part.kind], flexGrow: Math.max(hexBytes(part.hex), 1) }}
            >
              {part.hex}
            </span>
          </Tooltip>
        ))}
      </div>

      <div className="byte-layout__legend">
        {layout.map((part, index) => (
          <span key={index} className="byte-layout__chip">
            <span className="byte-layout__dot" style={{ background: partColors[part.kind] }} />
            {label(part)}
            <b>{hexBytes(part.hex)}</b>
            {t('common.bytes')}
          </span>
        ))}
      </div>
    </div>
  )
}
