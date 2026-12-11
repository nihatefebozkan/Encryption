import { Descriptions, Tag } from 'antd'
import { useTranslation } from 'react-i18next'
import type { KdfInfo } from '../../types/flow'
import { groupHex } from '../../utils/format'
import Panel from '../panel/panel'
import './styles/index.css'

type Props = { kdf: KdfInfo }

/** Parola → ana anahtar → alt anahtarlar zinciri. */
export default function KdfPanel({ kdf }: Props) {
  const { t } = useTranslation()

  return (
    <Panel title={t('flow.kdf')} hint={t('flow.kdfHint')} extra={<Tag>{kdf.algorithm}</Tag>}>
      <Descriptions size="small" column={{ xs: 1, sm: 2, md: 4 }} className="kdf-panel__meta">
        <Descriptions.Item label={t('flow.kdfMemory')}>{kdf.memoryMiB} MiB</Descriptions.Item>
        <Descriptions.Item label={t('flow.kdfIterations')}>{kdf.iterations}</Descriptions.Item>
        <Descriptions.Item label={t('flow.kdfTime')}>{kdf.ms} ms</Descriptions.Item>
        <Descriptions.Item label={t('flow.kdfSalt')}>
          <code className="kdf-panel__hex">{groupHex(kdf.saltHex)}</code>
        </Descriptions.Item>
      </Descriptions>

      <div className="kdf-panel__keys">
        {kdf.subkeys.map((subkey, index) => (
          <div key={index} className="kdf-panel__key">
            <div className="kdf-panel__key-head">
              <span className="kdf-panel__key-label">{subkey.label}</span>
              <Tag bordered={false}>{subkey.bits} {t('common.bits')}</Tag>
              <span className="kdf-panel__key-info">{t('flow.kdfInfo')}: <code>{subkey.info}</code></span>
            </div>
            <code className="kdf-panel__hex kdf-panel__hex--block">{groupHex(subkey.hex)}</code>
          </div>
        ))}
      </div>
    </Panel>
  )
}
