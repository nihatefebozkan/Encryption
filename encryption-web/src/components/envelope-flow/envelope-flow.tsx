import { Alert, Collapse, Descriptions, Tag, Tooltip } from 'antd'
import { useTranslation } from 'react-i18next'
import type { EnvelopeFlow } from '../../types/flow'
import { isAead, isFeistel, isKeyPair } from '../../types/flow'
import { groupHex } from '../../utils/format'
import AeadPanel from '../aead-panel/aead-panel'
import BlockTable from '../block-table/block-table'
import ByteLayout from '../byte-layout/byte-layout'
import KdfPanel from '../kdf-panel/kdf-panel'
import KeyInfo from '../key-info/key-info'
import Panel from '../panel/panel'
import RoundTable from '../round-table/round-table'
import './styles/index.css'

type Props = { flow: EnvelopeFlow }

/**
 * Zarfın nasıl oluştuğunu gösteren bölüm. Yöntem ailesine göre farklı
 * panelleri birleştirir; hiçbiri paylaşılacak veri değildir.
 */
export default function EnvelopeFlowView({ flow }: Props) {
  const { t } = useTranslation()

  return (
    <div className="envelope-flow">
      <div className="envelope-flow__head">
        <h2 className="envelope-flow__title">{t('flow.title')}</h2>
        <Tag color="blue">{flow.name}</Tag>
      </div>
      <p className="envelope-flow__subtitle">{t('flow.subtitle')}</p>

      <Panel title={t('flow.envelope')} hint={t('flow.envelopeHint')}>
        <ByteLayout layout={flow.layout} />
        <p className="envelope-flow__note">
          {t('flow.totalBytes', { bytes: flow.envelopeBytes, plain: flow.bytes })}
        </p>
      </Panel>

      {(isFeistel(flow) || isAead(flow)) && <KdfPanel kdf={flow.kdf} />}

      {isKeyPair(flow) && (
        <>
          <Panel title={flow.key.label}>
            <Descriptions size="small" column={1}>
              <Descriptions.Item label={t('keypair.fingerprint')}>
                <code className="envelope-flow__hex">{flow.key.fingerprint}</code>
              </Descriptions.Item>
            </Descriptions>
          </Panel>
          <KeyInfo rsa={flow.rsa} kem={flow.kem} />
        </>
      )}

      {(isAead(flow) || isKeyPair(flow)) && <AeadPanel aead={flow.aead} />}

      {isFeistel(flow) && (
        <>
          <Panel
            title={t('flow.mac')}
            extra={
              <Tag color={flow.mac.ok ? 'green' : 'red'}>
                {flow.mac.ok ? t('flow.macOk') : t('flow.macFail')}
              </Tag>
            }
          >
            <Descriptions size="small" column={1}>
              <Descriptions.Item label={flow.mac.algorithm}>
                <code className="envelope-flow__hex">{groupHex(flow.mac.tagHex)}</code>
              </Descriptions.Item>
              <Descriptions.Item label={t('flow.macCovers')}>{flow.mac.covers}</Descriptions.Item>
            </Descriptions>
          </Panel>

          <Panel title={t('flow.roundKeys')} hint={t('flow.roundKeysHint')}>
            <div className="envelope-flow__keys">
              {flow.roundKeys.map((key, index) => (
                <Tooltip key={index} title={`${t('flow.rounds.round')} ${index + 1}`}>
                  <code className="envelope-flow__key">{key}</code>
                </Tooltip>
              ))}
            </div>
          </Panel>

          <Collapse
            className="envelope-flow__collapse"
            items={[
              {
                key: 'rounds',
                label: t('flow.block0'),
                children: (
                  <>
                    <Alert type="info" showIcon message={t('flow.block0Hint')} className="envelope-flow__alert" />
                    <Descriptions size="small" column={{ xs: 1, sm: 3 }} className="envelope-flow__block0">
                      <Descriptions.Item label={t('flow.ctrColumns.counter')}>
                        <code className="envelope-flow__hex">{flow.block0.counter}</code>
                      </Descriptions.Item>
                      <Descriptions.Item label="L₀">
                        <code className="envelope-flow__hex">{flow.block0.left0}</code>
                      </Descriptions.Item>
                      <Descriptions.Item label="R₀">
                        <code className="envelope-flow__hex">{flow.block0.right0}</code>
                      </Descriptions.Item>
                    </Descriptions>
                    <RoundTable rounds={flow.block0.rounds} />
                  </>
                ),
              },
              {
                key: 'blocks',
                label: t('flow.ctr'),
                children: (
                  <>
                    <Alert type="info" showIcon message={t('flow.ctrHint')} className="envelope-flow__alert" />
                    <BlockTable blocks={flow.blocks} />
                    {flow.blocks.length < flow.totalBlocks && (
                      <p className="envelope-flow__note">
                        {t('flow.ctrTruncated', { shown: flow.blocks.length, total: flow.totalBlocks })}
                      </p>
                    )}
                  </>
                ),
              },
              {
                key: 'sbox',
                label: t('flow.sbox'),
                children: (
                  <>
                    <Alert type="info" showIcon message={t('flow.sboxHint')} className="envelope-flow__alert" />
                    <div className="envelope-flow__sbox">
                      {flow.sbox.map((value, index) => (
                        <Tooltip key={index} title={`${index} → ${value}`}>
                          <span className="envelope-flow__sbox-cell">
                            {value.toString(16).toUpperCase().padStart(2, '0')}
                          </span>
                        </Tooltip>
                      ))}
                    </div>
                  </>
                ),
              },
            ]}
          />
        </>
      )}
    </div>
  )
}
