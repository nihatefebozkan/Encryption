import { useEffect, useState } from 'react'
import { Alert, Button, Descriptions, Form, Input, Radio, Steps, Table, Tabs, Tag } from 'antd'
import type { TableColumnsType } from 'antd'
import { ExperimentOutlined, SafetyCertificateOutlined } from '@ant-design/icons'
import { useTranslation } from 'react-i18next'
import { EmptyState, NoticeStack, Page, Panel } from '../../components'
import { useAsyncAction } from '../../context/use-async-action'
import type { NistKey, NistMeasure, NistRunResult, NistStandard, NistValue } from '../../types/nist'
import { getErrorKey } from '../../utils/errors'
import { groupHex } from '../../utils/format'
import { getNistStandards, runNist } from '../../utils/nist'
import './styles/index.css'

/**
 * NIST Standartları: kuantum sonrası üç standart (ML-KEM, ML-DSA, SLH-DSA),
 * değişmeden kalan simetrik taraf (AES-256-GCM, HMAC-SHA256) ve karşılaştırma
 * için Argon2id. Her biri anlatılır ve sunucuda canlı çalıştırılır.
 */
export default function NistPage() {
  const { t } = useTranslation()
  const [standards, setStandards] = useState<NistStandard[]>([])
  const [loadErrorKey, setLoadErrorKey] = useState<string | null>(null)
  const [active, setActive] = useState<NistKey>('ml-kem')

  useEffect(() => {
    const controller = new AbortController()
    let alive = true

    async function load() {
      try {
        const list = await getNistStandards(controller.signal)
        if (alive) setStandards(list)
      } catch (error) {
        if (alive) setLoadErrorKey(getErrorKey(error))
      }
    }

    void load()

    return () => {
      alive = false
      controller.abort()
    }
  }, [])

  const columns: TableColumnsType<NistStandard> = [
    {
      title: t('nist.columns.algorithm'),
      key: 'name',
      render: (_, row) => (
        <div className="nist__name">
          <b>{row.name}</b>
          <span className="nist__standard">
            {row.standard}
            {!row.isNist && <Tag color="orange" variant="filled">{t('nist.notNist')}</Tag>}
          </span>
        </div>
      ),
    },
    { title: t('nist.columns.purpose'), key: 'purpose', render: (_, row) => t(`nist.algorithms.${row.key}.purpose`) },
    { title: t('nist.columns.basis'), key: 'basis', render: (_, row) => t(`nist.algorithms.${row.key}.basis`) },
    { title: t('nist.columns.classical'), key: 'classical', render: (_, row) => t(`nist.algorithms.${row.key}.classical`) },
    {
      title: t('nist.columns.quantum'),
      key: 'quantum',
      render: (_, row) => (
        <Tag color={row.quantumSafe ? 'green' : 'red'} variant="filled">
          {t(row.quantumSafe ? 'nist.quantumSafe' : 'nist.quantumBroken')}
        </Tag>
      ),
    },
    {
      title: t('nist.columns.here'),
      key: 'available',
      render: (_, row) => row.available
        ? <Tag color="blue" variant="filled">{t('nist.available')}</Tag>
        : <Tag variant="filled">{t('common.unavailable')}</Tag>,
    },
  ]

  return (
    <Page title={t('nist.title')} subtitle={t('nist.subtitle')}>
      <NoticeStack notices={[loadErrorKey && { type: 'error', title: t(loadErrorKey) }]} />

      <Panel title={t('nist.overview')} hint={t('nist.overviewHint')}>
        <Table
          rowKey="key"
          size="small"
          pagination={false}
          columns={columns}
          dataSource={standards}
          scroll={{ x: 'max-content' }}
          rowClassName={row => (row.key === active ? 'nist__row nist__row--active' : 'nist__row')}
          onRow={row => ({ onClick: () => setActive(row.key) })}
        />
        <p className="nist__note">{t('nist.overviewNote')}</p>
      </Panel>

      {standards.length > 0 && (
        <Tabs
          activeKey={active}
          onChange={key => setActive(key as NistKey)}
          items={standards.map(standard => ({
            key: standard.key,
            label: standard.name,
            children: <NistDemo standard={standard} />,
          }))}
        />
      )}
    </Page>
  )
}

/** Tek bir algoritmanın anlatımı ve canlı denemesi. */
function NistDemo({ standard }: { standard: NistStandard }) {
  const { t, i18n } = useTranslation()
  const isPassword = standard.key === 'argon2id'

  const [text, setText] = useState(isPassword ? 'nihat123' : 'Merhaba dünya')
  const [tamper, setTamper] = useState('none')
  const [variant, setVariant] = useState(standard.variants[0])
  const run = useAsyncAction<NistRunResult>()

  const base = `nist.algorithms.${standard.key}`
  const steps = t(`${base}.steps`, { returnObjects: true }) as string[]
  const tips = t(`${base}.tips`, { returnObjects: true }) as string[]
  const result = run.data

  const number = (value: number, digits: number) =>
    new Intl.NumberFormat(i18n.resolvedLanguage, { maximumFractionDigits: digits }).format(value)

  const formatSize = (measure: NistMeasure) => measure.value >= 1024 * 1024
    ? `${number(measure.value / 1024 / 1024, 1)} MiB`
    : `${number(measure.value, 0)} ${t('common.bytes')}`

  const formatTime = (measure: NistMeasure) => `${number(measure.value, measure.value < 1 ? 3 : 1)} ms`

  return (
    <div className="nist__grid">
      <Panel
        title={t('nist.howItWorks')}
        extra={<Tag variant="filled">{standard.standard}</Tag>}
      >
        <p className="nist__what">{t(`${base}.what`)}</p>
        <Steps
          orientation="vertical"
          size="small"
          current={steps.length}
          items={steps.map(step => ({ title: step }))}
        />
        {!standard.isNist && <Alert type="warning" showIcon title={t('nist.argonNotice')} />}
        <div className="nist__tips">
          <div className="nist__tips-head"><ExperimentOutlined /> {t('nist.tryThis')}</div>
          <ul>{tips.map(tip => <li key={tip}>{tip}</li>)}</ul>
        </div>
      </Panel>

      <div className="nist__side">
        <Panel title={t('nist.runTitle')} hint={t('nist.runHint')}>
          {!standard.available && (
            <Alert className="nist__gap" type="warning" showIcon title={t('nist.unavailable')} />
          )}

          <Form
            layout="vertical"
            disabled={!standard.available}
            onFinish={() => void run.run(() => runNist(standard.key, text, tamper, variant))}
          >
            {/* ML-KEM metin almaz: yalnızca ortak bir sır üretir. */}
            {standard.key !== 'ml-kem' && (
              <Form.Item label={isPassword ? t('common.password') : t('common.text')}>
                {isPassword
                  ? <Input.Password value={text} onChange={event => setText(event.target.value)} autoComplete="off" />
                  : <Input.TextArea value={text} onChange={event => setText(event.target.value)} rows={3} maxLength={10000} />}
              </Form.Item>
            )}

            {standard.variants.length > 0 && (
              <Form.Item label={t('nist.variant')}>
                <Radio.Group
                  value={variant}
                  onChange={event => setVariant(event.target.value)}
                  options={standard.variants.map(value => ({ value, label: t(`${base}.variants.${value}`) }))}
                />
              </Form.Item>
            )}

            <Form.Item label={t('nist.tamper')} extra={t('nist.tamperHint')}>
              <Radio.Group
                optionType="button"
                value={tamper}
                onChange={event => setTamper(event.target.value)}
                options={standard.tamperTargets.map(value => ({ value, label: t(`nist.tamperTargets.${value}`) }))}
              />
            </Form.Item>

            <Button type="primary" htmlType="submit" icon={<SafetyCertificateOutlined />} loading={run.loading}>
              {t('nist.run')}
            </Button>
          </Form>
        </Panel>

        {run.errorKey && <Alert type="error" showIcon title={t(run.errorKey)} />}

        {result ? (
          <Panel title={t('nist.resultTitle')} extra={<Tag>{result.parameters}</Tag>}>
            <Alert
              className="nist__gap"
              type={result.verified ? 'success' : 'error'}
              showIcon
              title={t(result.verified ? 'nist.verifiedTitle' : 'nist.rejectedTitle')}
              description={t(`${base}.${result.verified ? 'ok' : 'fail'}`)}
            />

            <Descriptions size="small" column={1} bordered className="nist__values">
              {result.values.map(value => (
                <Descriptions.Item key={value.key} label={t(`nist.values.${value.key}`)}>
                  <NistValueView value={value} />
                </Descriptions.Item>
              ))}
            </Descriptions>

            <div className="nist__measures">
              <Descriptions size="small" column={1} title={t('nist.sizes')}>
                {result.sizes.map(measure => (
                  <Descriptions.Item key={measure.key} label={t(`nist.measures.${measure.key}`)}>
                    {formatSize(measure)}
                  </Descriptions.Item>
                ))}
              </Descriptions>
              <Descriptions size="small" column={1} title={t('nist.timings')}>
                {result.timings.map(measure => (
                  <Descriptions.Item key={measure.key} label={t(`nist.measures.${measure.key}`)}>
                    {formatTime(measure)}
                  </Descriptions.Item>
                ))}
              </Descriptions>
            </div>
          </Panel>
        ) : (
          <EmptyState description={t('nist.noResult')} />
        )}
      </div>
    </div>
  )
}

function NistValueView({ value }: { value: NistValue }) {
  const { t } = useTranslation()

  switch (value.kind) {
    case 'bool':
      return value.value === 'true'
        ? <Tag color="green">{t('nist.yes')}</Tag>
        : <Tag color="red">{t('nist.no')}</Tag>
    case 'hex':
      return (
        <span className="nist__hex">
          <code>{shortHex(value.value)}</code>
          <Tag variant="filled">{value.value.length / 2} {t('common.bytes')}</Tag>
        </span>
      )
    case 'fingerprint':
      return <code className="nist__fingerprint">{value.value}</code>
    default:
      return value.value ? <span className="nist__text">{value.value}</span> : <span className="nist__muted">—</span>
  }
}

/** Uzun değerin başını ve sonunu, 4'erli grupları bölmeden gösterir. */
function shortHex(hex: string, head = 64, tail = 16): string {
  if (hex.length <= head + tail + 8) return groupHex(hex)
  return `${groupHex(hex.slice(0, head))} … ${groupHex(hex.slice(-tail))}`
}
