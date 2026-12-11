import { useEffect, useMemo, useState } from 'react'
import { Button, Form, Input, Select, Space, Tabs, Tag, Typography, message } from 'antd'
import { CopyOutlined, LockOutlined, UnlockOutlined } from '@ant-design/icons'
import { useTranslation } from 'react-i18next'
import { EnvelopeFlowView, NoticeStack, Page, Panel } from '../../components'
import { useAsyncAction } from '../../context/use-async-action'
import type { AlgorithmItem } from '../../types/cipher'
import type { EnvelopeFlow } from '../../types/flow'
import { getAlgorithms } from '../../utils/algorithms'
import { decrypt, encrypt } from '../../utils/encryption'
import { copyToClipboard, groupHex } from '../../utils/format'
import { getErrorKey, isAuthenticationFailure } from '../../utils/errors'
import './styles/index.css'

export default function PasswordPage() {
  const { t } = useTranslation()
  const [algorithms, setAlgorithms] = useState<AlgorithmItem[]>([])
  const [algorithmsErrorKey, setAlgorithmsErrorKey] = useState<string | null>(null)

  const [algorithm, setAlgorithm] = useState<number>(1)
  const [password, setPassword] = useState('')
  const [text, setText] = useState('')
  const [cipherHex, setCipherHex] = useState('')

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
      .filter(item => item.family === 'password')
      .map(item => ({
        value: item.id,
        disabled: !item.available,
        label: (
          <span className="password__option">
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

  const encryptPanel = (
    <div className="password__grid">
      <Panel title={t('common.encrypt')}>
        <Form layout="vertical" onFinish={() => void encryption.run(() => encrypt(algorithm, password, text))}>
          <Form.Item label={t('common.algorithm')}>
            <Select value={algorithm} onChange={setAlgorithm} options={options} />
          </Form.Item>

          <Form.Item label={t('common.password')}>
            <Input.Password
              value={password}
              onChange={event => setPassword(event.target.value)}
              placeholder={t('password.passwordPlaceholder')}
              autoComplete="new-password"
            />
          </Form.Item>

          <Form.Item label={t('common.text')}>
            <Input.TextArea
              value={text}
              onChange={event => setText(event.target.value)}
              placeholder={t('password.textPlaceholder')}
              rows={5}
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
          <code className="password__share">{groupHex(encryption.data.share)}</code>
          <Typography.Paragraph type="secondary" className="password__hint">
            {t('password.shareHint')}
          </Typography.Paragraph>
        </Panel>
      )}
    </div>
  )

  const decryptPanel = (
    <div className="password__grid">
      <Panel title={t('common.decrypt')} hint={t('password.decryptHint')}>
        <Form layout="vertical" onFinish={() => void decryption.run(() => decrypt(cipherHex, { password }))}>
          <Form.Item label={t('password.cipherLabel')}>
            <Input.TextArea
              value={cipherHex}
              onChange={event => setCipherHex(event.target.value)}
              placeholder={t('password.cipherPlaceholder')}
              rows={5}
              className="password__mono"
            />
          </Form.Item>

          <Form.Item label={t('common.password')}>
            <Input.Password
              value={password}
              onChange={event => setPassword(event.target.value)}
              placeholder={t('password.passwordPlaceholder')}
              autoComplete="current-password"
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
          <pre className="password__plain">{decryption.data.text}</pre>
        </Panel>
      )}
    </div>
  )

  const flow = (encryption.data?.flow ?? decryption.data?.flow) as EnvelopeFlow | undefined

  return (
    <Page title={t('password.title')} subtitle={t('password.subtitle')}>
      <NoticeStack
        notices={[
          algorithmsErrorKey && { type: 'error', title: t(algorithmsErrorKey) },
          encryption.errorKey && { type: 'error', title: t(encryption.errorKey) },
          decryption.errorKey && {
            type: isAuthenticationFailure(decryption.error) ? 'warning' : 'error',
            title: t(decryption.errorKey),
          },
        ]}
      />

      <Tabs
        items={[
          { key: 'encrypt', label: <Space><LockOutlined />{t('password.encryptTab')}</Space>, children: encryptPanel },
          { key: 'decrypt', label: <Space><UnlockOutlined />{t('password.decryptTab')}</Space>, children: decryptPanel },
        ]}
      />

      {flow && <EnvelopeFlowView flow={flow} />}
    </Page>
  )
}
