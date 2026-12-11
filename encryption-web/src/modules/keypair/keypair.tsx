import { useEffect, useMemo, useState } from 'react'
import { Alert, Button, Descriptions, Form, Input, Select, Space, Tabs, Tag, Typography, message } from 'antd'
import { CopyOutlined, KeyOutlined, LockOutlined, UnlockOutlined } from '@ant-design/icons'
import { useTranslation } from 'react-i18next'
import { EmptyState, EnvelopeFlowView, NoticeStack, Page, Panel } from '../../components'
import { useAsyncAction } from '../../context/use-async-action'
import type { AlgorithmItem, KeyPairResult } from '../../types/cipher'
import type { EnvelopeFlow } from '../../types/flow'
import { getAlgorithms } from '../../utils/algorithms'
import { decrypt } from '../../utils/encryption'
import { encryptWithPublicKey, generateKeyPair } from '../../utils/keypair'
import { copyToClipboard, groupHex } from '../../utils/format'
import { getErrorKey, isAuthenticationFailure } from '../../utils/errors'
import './styles/index.css'

export default function KeyPairPage() {
  const { t } = useTranslation()
  const [algorithms, setAlgorithms] = useState<AlgorithmItem[]>([])
  const [algorithmsErrorKey, setAlgorithmsErrorKey] = useState<string | null>(null)

  const [algorithm, setAlgorithm] = useState<number>(6)
  const [publicKey, setPublicKey] = useState('')
  const [privateKey, setPrivateKey] = useState('')
  const [text, setText] = useState('')
  const [cipherHex, setCipherHex] = useState('')
  const [pair, setPair] = useState<KeyPairResult | null>(null)

  const generation = useAsyncAction<KeyPairResult>()
  const encryption = useAsyncAction<{ share: string; flow: unknown }>()
  const decryption = useAsyncAction<{ text: string; flow: unknown }>()

  useEffect(() => {
    const controller = new AbortController()
    let active = true

    async function load() {
      try {
        const list = await getAlgorithms(controller.signal)
        if (active) setAlgorithms(list)
      } catch (error) {
        if (active) setAlgorithmsErrorKey(getErrorKey(error))
      }
    }

    void load()

    return () => {
      active = false
      controller.abort()
    }
  }, [])

  const options = useMemo(
    () => algorithms
      .filter(item => item.family === 'keypair')
      .map(item => ({
        value: item.id,
        disabled: !item.available,
        label: (
          <span className="keypair__option">
            {item.name}
            {!item.available && <Tag bordered={false}>{t('common.unavailable')}</Tag>}
          </span>
        ),
      })),
    [algorithms, t],
  )

  async function copy(value: string) {
    const ok = await copyToClipboard(value)
    void (ok ? message.success(t('common.copied')) : message.error(t('common.copyFailed')))
  }

  // Üretilen çift, şifreleme ve çözme alanlarına da düşsün.
  async function handleGenerate() {
    const result = await generation.run(() => generateKeyPair(algorithm))
    if (!result) return

    setPair(result)
    setPublicKey(result.publicKey)
    setPrivateKey(result.privateKey)
  }

  const generatePanel = (
    <div className="keypair__grid">
      <Panel title={t('keypair.generateTab')}>
        <Form layout="vertical" onFinish={() => void handleGenerate()}>
          <Form.Item label={t('common.algorithm')}>
            <Select value={algorithm} onChange={setAlgorithm} options={options} />
          </Form.Item>

          <Button type="primary" htmlType="submit" icon={<KeyOutlined />} loading={generation.loading}>
            {generation.loading ? t('keypair.generating') : t('keypair.generate')}
          </Button>
        </Form>
      </Panel>

      {pair ? (
        <div className="keypair__keys">
          <Panel title={pair.label} extra={<Tag>{t('keypair.generatedIn', { ms: pair.ms })}</Tag>}>
            <Descriptions size="small" column={1}>
              <Descriptions.Item label={t('keypair.fingerprint')}>
                <code className="keypair__fingerprint">{pair.fingerprint}</code>
              </Descriptions.Item>
            </Descriptions>
          </Panel>

          <Panel
            title={t('keypair.publicKey')}
            extra={
              <Button size="small" icon={<CopyOutlined />} onClick={() => void copy(pair.publicKey)}>
                {t('common.copy')}
              </Button>
            }
          >
            <pre className="keypair__pem">{pair.publicKey.trim()}</pre>
            <Typography.Paragraph type="secondary" className="keypair__hint">
              {t('keypair.publicKeyHint')}
            </Typography.Paragraph>
          </Panel>

          <Panel
            title={t('keypair.privateKey')}
            extra={
              <Button size="small" icon={<CopyOutlined />} onClick={() => void copy(pair.privateKey)}>
                {t('common.copy')}
              </Button>
            }
          >
            <pre className="keypair__pem keypair__pem--secret">{pair.privateKey.trim()}</pre>
            <Alert type="warning" showIcon message={t('keypair.privateKeyHint')} />
          </Panel>
        </div>
      ) : (
        <EmptyState description={t('keypair.noKeyYet')} />
      )}
    </div>
  )

  const encryptPanel = (
    <div className="keypair__grid">
      <Panel title={t('common.encrypt')}>
        <Form
          layout="vertical"
          onFinish={() => void encryption.run(() => encryptWithPublicKey(algorithm, publicKey, text))}
        >
          <Form.Item label={t('common.algorithm')}>
            <Select value={algorithm} onChange={setAlgorithm} options={options} />
          </Form.Item>

          <Form.Item label={t('keypair.publicKey')}>
            <Input.TextArea
              value={publicKey}
              onChange={event => setPublicKey(event.target.value)}
              placeholder={t('keypair.publicKeyPlaceholder')}
              rows={6}
              className="keypair__mono"
            />
          </Form.Item>

          <Form.Item label={t('common.text')}>
            <Input.TextArea
              value={text}
              onChange={event => setText(event.target.value)}
              placeholder={t('password.textPlaceholder')}
              rows={4}
            />
          </Form.Item>

          <Button type="primary" htmlType="submit" icon={<LockOutlined />} loading={encryption.loading}>
            {t('common.encrypt')}
          </Button>
        </Form>
      </Panel>

      {encryption.data && (
        <Panel
          title={t('password.share')}
          extra={
            <Button size="small" icon={<CopyOutlined />} onClick={() => void copy(encryption.data!.share)}>
              {t('common.copy')}
            </Button>
          }
        >
          <code className="keypair__share">{groupHex(encryption.data.share)}</code>
          <Alert
            className="keypair__warning"
            type="info"
            showIcon
            message={t('keypair.authenticityWarning')}
          />
        </Panel>
      )}
    </div>
  )

  const decryptPanel = (
    <div className="keypair__grid">
      <Panel title={t('common.decrypt')} hint={t('password.decryptHint')}>
        <Form layout="vertical" onFinish={() => void decryption.run(() => decrypt(cipherHex, { privateKey }))}>
          <Form.Item label={t('password.cipherLabel')}>
            <Input.TextArea
              value={cipherHex}
              onChange={event => setCipherHex(event.target.value)}
              placeholder={t('password.cipherPlaceholder')}
              rows={5}
              className="keypair__mono"
            />
          </Form.Item>

          <Form.Item label={t('keypair.privateKey')}>
            <Input.TextArea
              value={privateKey}
              onChange={event => setPrivateKey(event.target.value)}
              placeholder={t('keypair.privateKeyPlaceholder')}
              rows={6}
              className="keypair__mono"
            />
          </Form.Item>

          <Button type="primary" htmlType="submit" icon={<UnlockOutlined />} loading={decryption.loading}>
            {t('common.decrypt')}
          </Button>
        </Form>
      </Panel>

      {decryption.data && (
        <Panel
          title={t('password.plainResult')}
          extra={
            <Button size="small" icon={<CopyOutlined />} onClick={() => void copy(decryption.data!.text)}>
              {t('common.copy')}
            </Button>
          }
        >
          <pre className="keypair__plain">{decryption.data.text}</pre>
        </Panel>
      )}
    </div>
  )

  const flow = (encryption.data?.flow ?? decryption.data?.flow) as EnvelopeFlow | undefined

  return (
    <Page title={t('keypair.title')} subtitle={t('keypair.subtitle')}>
      <NoticeStack
        notices={[
          algorithmsErrorKey && { type: 'error', title: t(algorithmsErrorKey) },
          generation.errorKey && { type: 'error', title: t(generation.errorKey) },
          encryption.errorKey && { type: 'error', title: t(encryption.errorKey) },
          decryption.errorKey && {
            type: isAuthenticationFailure(decryption.error) ? 'warning' : 'error',
            title: t(decryption.errorKey),
          },
        ]}
      />

      <Tabs
        items={[
          { key: 'generate', label: <Space><KeyOutlined />{t('keypair.generateTab')}</Space>, children: generatePanel },
          { key: 'encrypt', label: <Space><LockOutlined />{t('keypair.encryptTab')}</Space>, children: encryptPanel },
          { key: 'decrypt', label: <Space><UnlockOutlined />{t('keypair.decryptTab')}</Space>, children: decryptPanel },
        ]}
      />

      {flow && <EnvelopeFlowView flow={flow} />}
    </Page>
  )
}
