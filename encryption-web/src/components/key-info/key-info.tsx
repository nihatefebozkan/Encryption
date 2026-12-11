import { Descriptions, Tag } from 'antd'
import { useTranslation } from 'react-i18next'
import type { KemDetail, RsaDetail } from '../../types/flow'
import { groupHex, shortenHex } from '../../utils/format'
import Panel from '../panel/panel'
import './styles/index.css'

type Props = {
  rsa?: RsaDetail
  kem?: KemDetail
}

/** RSA ya da ML-KEM'in sayısal ayrıntıları. */
export default function KeyInfo({ rsa, kem }: Props) {
  const { t } = useTranslation()

  if (rsa) {
    return (
      <Panel
        title={t('flow.rsa')}
        hint={t('flow.rsaHint', { max: rsa.maxDirectBytes })}
        extra={<Tag>{rsa.bits} {t('common.bits')}</Tag>}
      >
        <Descriptions size="small" column={{ xs: 1, sm: 2 }}>
          <Descriptions.Item label={t('flow.rsaBits')}>{rsa.bits} {t('common.bits')}</Descriptions.Item>
          <Descriptions.Item label={t('flow.rsaPadding')}>{rsa.padding}</Descriptions.Item>
          <Descriptions.Item label={t('flow.rsaExponent')}>
            <code className="key-info__hex">{rsa.exponent}</code>
          </Descriptions.Item>
          <Descriptions.Item label={t('flow.rsaModulus')}>
            <code className="key-info__hex">{rsa.modulusHead}…</code>
            <div className="key-info__note">{t('flow.rsaModulusDigits', { count: rsa.modulusDigits })}</div>
          </Descriptions.Item>
        </Descriptions>

        <div className="key-info__block">
          <div className="key-info__block-head">
            {t('flow.rsaWrapped')}
            <Tag bordered={false}>{rsa.wrappedBytes} {t('common.bytes')}</Tag>
          </div>
          <code className="key-info__hex key-info__hex--block">{groupHex(shortenHex(rsa.wrappedHex, 128, 32))}</code>
        </div>
      </Panel>
    )
  }

  if (!kem) return null

  return (
    <Panel title={t('flow.kem')} hint={t('flow.kemHint')} extra={<Tag>{kem.name}</Tag>}>
      <Descriptions size="small" column={{ xs: 1, sm: 2, md: 3 }}>
        <Descriptions.Item label={t('flow.kemName')}>{kem.name}</Descriptions.Item>
        <Descriptions.Item label={t('flow.kemPublic')}>{kem.publicKeyBytes} {t('common.bytes')}</Descriptions.Item>
        <Descriptions.Item label={t('flow.kemPrivate')}>{kem.privateKeyBytes} {t('common.bytes')}</Descriptions.Item>
        <Descriptions.Item label={t('flow.kemCapsule')}>{kem.capsuleBytes} {t('common.bytes')}</Descriptions.Item>
        <Descriptions.Item label={t('flow.kemSecret')}>{kem.secretBits} {t('common.bits')}</Descriptions.Item>
        <Descriptions.Item label={t('flow.kemAesKey')}>{kem.aesKeyBits} {t('common.bits')}</Descriptions.Item>
      </Descriptions>

      <div className="key-info__block">
        <div className="key-info__block-head">
          {t('flow.kemCapsule')}
          <Tag bordered={false}>{kem.capsuleBytes} {t('common.bytes')}</Tag>
        </div>
        <code className="key-info__hex key-info__hex--block">{groupHex(shortenHex(kem.capsuleHex, 128, 32))}</code>
      </div>
    </Panel>
  )
}
