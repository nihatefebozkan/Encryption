import { Descriptions, Tag } from 'antd'
import { useTranslation } from 'react-i18next'
import type { AeadInfo } from '../../types/flow'
import { groupHex } from '../../utils/format'
import Panel from '../panel/panel'
import './styles/index.css'

type Props = { aead: AeadInfo }

/** Şifreleme motoru, mühür ve mühre katılan açık veri (AAD). */
export default function AeadPanel({ aead }: Props) {
  const { t } = useTranslation()

  return (
    <Panel title={t('flow.aead')} extra={<Tag color="green">{aead.mac}</Tag>}>
      <Descriptions size="small" column={{ xs: 1, sm: 2, md: 4 }}>
        <Descriptions.Item label={t('flow.aeadEngine')}>
          <b>{aead.engine}</b>
          <div className="aead-panel__kind">{aead.kind}</div>
        </Descriptions.Item>
        <Descriptions.Item label={t('flow.aeadMac')}>{aead.mac}</Descriptions.Item>
        <Descriptions.Item label={t('flow.aeadNonce')}>{aead.nonceBits} {t('common.bits')}</Descriptions.Item>
        <Descriptions.Item label={t('flow.aeadTag')}>{aead.tagBits} {t('common.bits')}</Descriptions.Item>
      </Descriptions>

      <div className="aead-panel__aad">
        <div className="aead-panel__aad-head">
          {t('flow.aeadAad')}
          {aead.aadExtra && <Tag bordered={false}>{aead.aadExtra}</Tag>}
        </div>
        <code className="aead-panel__hex">{groupHex(aead.aadHex)}</code>
        <p className="aead-panel__note">{t('flow.aeadAadHint')}</p>
      </div>
    </Panel>
  )
}
