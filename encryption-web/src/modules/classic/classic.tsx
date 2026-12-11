import { useEffect, useMemo, useState } from 'react'
import { Alert, Button, Descriptions, Form, Input, Radio, Select, Tag } from 'antd'
import { SwapOutlined } from '@ant-design/icons'
import { useTranslation } from 'react-i18next'
import { BruteForceTable, FrequencyChart, NoticeStack, Page, Panel, TraceTable } from '../../components'
import { useAsyncAction } from '../../context/use-async-action'
import { CipherAlgorithms } from '../../types/cipher'
import type { AlgorithmItem } from '../../types/cipher'
import type { ClassicFlow } from '../../types/flow'
import { getAlgorithms } from '../../utils/algorithms'
import { runClassic } from '../../utils/classic'
import { getErrorKey } from '../../utils/errors'
import './styles/index.css'

export default function ClassicPage() {
  const { t } = useTranslation()
  const [algorithms, setAlgorithms] = useState<AlgorithmItem[]>([])
  const [algorithmsErrorKey, setAlgorithmsErrorKey] = useState<string | null>(null)

  const [algorithm, setAlgorithm] = useState<number>(CipherAlgorithms.Caesar)
  const [key, setKey] = useState('3')
  const [text, setText] = useState('')
  const [decryptMode, setDecryptMode] = useState(false)

  const run = useAsyncAction<{ text: string; flow: unknown }>()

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
      .filter(item => item.family === 'classic')
      .map(item => ({ value: item.id, label: item.name })),
    [algorithms],
  )

  const isCaesar = algorithm === CipherAlgorithms.Caesar
  const flow = run.data?.flow as ClassicFlow | undefined

  return (
    <Page title={t('classic.title')} subtitle={t('classic.subtitle')}>
      <Alert type="warning" showIcon message={t('classic.insecure')} />

      <NoticeStack
        notices={[
          algorithmsErrorKey && { type: 'error', title: t(algorithmsErrorKey) },
          run.errorKey && { type: 'error', title: t(run.errorKey) },
        ]}
      />

      <div className="classic__grid">
        <Panel title={decryptMode ? t('common.decrypt') : t('common.encrypt')}>
          <Form layout="vertical" onFinish={() => void run.run(() => runClassic(algorithm, key, text, decryptMode))}>
            <Form.Item label={t('common.algorithm')}>
              <Select
                value={algorithm}
                onChange={next => {
                  setAlgorithm(next)
                  setKey(next === CipherAlgorithms.Caesar ? '3' : 'KEDİ')
                }}
                options={options}
              />
            </Form.Item>

            <Form.Item>
              <Radio.Group
                value={decryptMode}
                onChange={event => setDecryptMode(event.target.value)}
                optionType="button"
                buttonStyle="solid"
                options={[
                  { value: false, label: t('common.encrypt') },
                  { value: true, label: t('common.decrypt') },
                ]}
              />
            </Form.Item>

            <Form.Item label={t('classic.key')}>
              <Input
                value={key}
                onChange={event => setKey(event.target.value)}
                placeholder={isCaesar ? t('classic.caesarKeyPlaceholder') : t('classic.vigenereKeyPlaceholder')}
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

            <Button type="primary" htmlType="submit" icon={<SwapOutlined />} loading={run.loading}>
              {decryptMode ? t('common.decrypt') : t('common.encrypt')}
            </Button>
          </Form>
        </Panel>

        {flow && run.data && (
          <Panel title={t('classic.output')} extra={<Tag>{t('classic.letters', { count: flow.letters })}</Tag>}>
            <pre className="classic__output">{run.data.text}</pre>

            <Descriptions size="small" column={1} className="classic__meta">
              <Descriptions.Item label={t('classic.alphabet')}>
                <code className="classic__mono">{flow.alphabet}</code>
              </Descriptions.Item>
              {flow.caesarRow && (
                <Descriptions.Item label={t('classic.shiftedAlphabet')}>
                  <code className="classic__mono">{flow.caesarRow}</code>
                </Descriptions.Item>
              )}
              {!flow.caesarRow && (
                <Descriptions.Item label={t('classic.keyLetters')}>
                  <code className="classic__mono">{flow.keyLetters}</code>
                </Descriptions.Item>
              )}
            </Descriptions>
          </Panel>
        )}
      </div>

      {flow && (
        <>
          <Panel title={t('flow.trace')}>
            <TraceTable trace={flow.trace} />
            {flow.trace.length < flow.letters && (
              <p className="classic__note">{t('flow.traceTruncated', { shown: flow.trace.length })}</p>
            )}
          </Panel>

          <Panel title={t('flow.frequency')} hint={t('flow.frequencyHint')}>
            <FrequencyChart
              alphabet={flow.alphabet}
              plain={flow.freqPlain}
              cipher={flow.freqCipher}
              reference={flow.freqTurkish}
            />
          </Panel>

          {flow.brute && (
            <Panel title={t('flow.brute')} hint={t('flow.bruteHint')}>
              <BruteForceTable candidates={flow.brute} />
            </Panel>
          )}
        </>
      )}
    </Page>
  )
}
