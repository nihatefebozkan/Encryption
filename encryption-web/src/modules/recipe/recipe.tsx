import { useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { Alert, App, Button, Descriptions, Form, Input, Radio, Segmented, Table, Tabs, Tag, Tooltip } from 'antd'
import type { TableColumnsType } from 'antd'
import {
  BarChartOutlined,
  CheckCircleFilled,
  CloseCircleFilled,
  CopyOutlined,
  KeyOutlined,
  LockOutlined,
  UnlockOutlined,
  WarningFilled,
} from '@ant-design/icons'
import { useTranslation } from 'react-i18next'
import { EmptyState, NoticeStack, Page, Panel } from '../../components'
import { partColors } from '../../common/theme'
import { useAsyncAction } from '../../context/use-async-action'
import type { KeyPairResult } from '../../types/cipher'
import type {
  RecipeCompareResult,
  RecipeCompareRow,
  RecipeDecryptResult,
  RecipeDescribeResult,
  RecipeEncryptResult,
  RecipeOption,
  RecipePart,
  RecipeSelection,
  RecipeSlot,
  RecipeSummary,
} from '../../types/recipe'
import { getErrorKey, isAuthenticationFailure } from '../../utils/errors'
import { copyToClipboard, groupHex } from '../../utils/format'
import { generateKeyPair } from '../../utils/keypair'
import {
  compareRecipes,
  decryptWithRecipe,
  describeRecipe,
  encryptWithRecipe,
  generateSigningKey,
  getRecipeOptions,
  readRecipeFromHex,
  utf8Bytes,
} from '../../utils/recipe'
import './styles/index.css'

/** Zarf parçalarının renkleri: ortak renklere imza eklenir. */
const colors: Record<string, string> = { ...partColors, sig: '#EB2F96' }

/** Anahtar yuvası → "Anahtar çifti" sayfasındaki üretim numarası (ML-KEM 7, RSA 6). */
const keyPairAlgorithm: Record<number, number> = { 3: 7, 4: 6 }

const slots: RecipeSlot[] = ['keySource', 'cipher', 'signature']

/**
 * Kendi Şifreni Kur: her yuvadan bir parça seç, sunucu onları tek bir zarfta birleştirsin.
 *
 *   ① anahtar nereden  ② şifre + mühür  ③ imza
 *
 * Tarif zarfın içine yazılır; çözerken seçilmez.
 */
export default function RecipePage() {
  const { t } = useTranslation()
  const { message } = App.useApp()

  const [options, setOptions] = useState<RecipeOption[]>([])
  const [loadErrorKey, setLoadErrorKey] = useState<string | null>(null)
  const [selection, setSelection] = useState<RecipeSelection>({ keySource: 1, cipher: 1, signature: 0 })
  const [preview, setPreview] = useState<RecipeDescribeResult | null>(null)
  const [tab, setTab] = useState('encrypt')

  // Şifrele
  const [text, setText] = useState('Merhaba dünya')
  const [password, setPassword] = useState('')
  const [publicKey, setPublicKey] = useState('')
  const [signingKey, setSigningKey] = useState('')
  // Çöz
  const [cipherHex, setCipherHex] = useState('')
  const [decryptPassword, setDecryptPassword] = useState('')
  const [privateKey, setPrivateKey] = useState('')
  const [senderPublicKey, setSenderPublicKey] = useState('')
  // Anahtarlar
  const [recipientPair, setRecipientPair] = useState<KeyPairResult | null>(null)
  const [senderPair, setSenderPair] = useState<KeyPairResult | null>(null)
  // Karşılaştırma
  const [compareSize, setCompareSize] = useState(1024)

  const encryption = useAsyncAction<RecipeEncryptResult>()
  const decryption = useAsyncAction<RecipeDecryptResult>()
  const recipientGeneration = useAsyncAction<KeyPairResult>()
  const senderGeneration = useAsyncAction<KeyPairResult>()
  const comparison = useAsyncAction<RecipeCompareResult>()

  useEffect(() => {
    const controller = new AbortController()
    let alive = true

    getRecipeOptions(controller.signal)
      .then(list => { if (alive) setOptions(list) })
      .catch(error => { if (alive) setLoadErrorKey(getErrorKey(error)) })

    return () => {
      alive = false
      controller.abort()
    }
  }, [])

  // Seçim ya da metin değişince önizleme yenilenir (yazarken her tuşta değil).
  const textBytes = utf8Bytes(text)
  useEffect(() => {
    const controller = new AbortController()
    const timer = window.setTimeout(() => {
      describeRecipe(selection, textBytes, controller.signal)
        .then(setPreview)
        .catch(() => { /* önizleme hatası sayfayı durdurmaz */ })
    }, 200)

    return () => {
      window.clearTimeout(timer)
      controller.abort()
    }
  }, [selection, textBytes])

  const optionsBySlot = useMemo(() => {
    const map: Record<RecipeSlot, RecipeOption[]> = { keySource: [], cipher: [], signature: [] }
    options.forEach(option => map[option.slot].push(option))
    return map
  }, [options])

  const find = (slot: RecipeSlot, id: number) => optionsBySlot[slot].find(option => option.id === id)
  const keySource = find('keySource', selection.keySource)
  const usesPassword = keySource?.family !== 'keypair'
  const signs = selection.signature !== 0

  // Çözme ekranında hangi alanlar gösterilsin? Zarfın içindeki tarif söyler.
  const detected = readRecipeFromHex(cipherHex)
  const detectedKeySource = detected ? find('keySource', detected.keySource) : undefined
  const detectedSigner = detected && detected.signature !== 0 ? find('signature', detected.signature) : undefined

  function choose(slot: RecipeSlot, id: number) {
    setSelection(current => ({ ...current, [slot]: id }))
    // Anahtar türü değişince eski anahtarlar bu tarife uymaz.
    if (slot === 'keySource') {
      setRecipientPair(null)
      setPublicKey('')
    }
    if (slot === 'signature') {
      setSenderPair(null)
      setSigningKey('')
    }
  }

  async function copy(value: string) {
    const ok = await copyToClipboard(value)
    void (ok ? message.success(t('common.copied')) : message.error(t('common.copyFailed')))
  }

  async function handleRecipientGenerate() {
    const algorithm = keyPairAlgorithm[selection.keySource]
    if (!algorithm) return
    const pair = await recipientGeneration.run(() => generateKeyPair(algorithm))
    if (!pair) return
    setRecipientPair(pair)
    setPublicKey(pair.publicKey)
    setPrivateKey(pair.privateKey)
  }

  async function handleSenderGenerate() {
    const pair = await senderGeneration.run(() => generateSigningKey(selection.signature))
    if (!pair) return
    setSenderPair(pair)
    setSigningKey(pair.privateKey)
    setSenderPublicKey(pair.publicKey)
  }

  function handleEncrypt() {
    void encryption.run(() => encryptWithRecipe(selection, text, {
      password: usesPassword ? password : undefined,
      publicKey: usesPassword ? undefined : publicKey,
      signingKey: signs ? signingKey : undefined,
    }))
  }

  function handleDecrypt() {
    const keypair = detectedKeySource?.family === 'keypair'
    void decryption.run(() => decryptWithRecipe(cipherHex, {
      password: keypair ? undefined : decryptPassword,
      privateKey: keypair ? privateKey : undefined,
      senderPublicKey: detectedSigner && senderPublicKey.trim() ? senderPublicKey : undefined,
    }))
  }

  function moveToDecrypt() {
    if (!encryption.data) return
    setCipherHex(encryption.data.share)
    if (usesPassword) setDecryptPassword(password)
    decryption.reset()
    setTab('decrypt')
  }

  // ── Bölümler ───────────────────────────────────────────────────

  const builder = (
    <Panel title={t('recipe.builder')} hint={t('recipe.builderHint')}>
      <div className="recipe__slots">
        {slots.map((slot, index) => (
          <div key={slot} className="recipe__slot">
            <div className="recipe__slot-head">
              <span className="recipe__slot-number">{index + 1}</span>
              <div>
                <div className="recipe__slot-title">{t(`recipe.slots.${slot}.title`)}</div>
                <div className="recipe__slot-hint">{t(`recipe.slots.${slot}.hint`)}</div>
              </div>
            </div>
            <Radio.Group
              className="recipe__choices"
              value={selection[slot]}
              onChange={event => choose(slot, event.target.value as number)}
            >
              {optionsBySlot[slot].map((option, position, list) => (
                <div key={option.id}>
                  {slot === 'keySource' && option.family !== list[position - 1]?.family && (
                    <div className="recipe__group">{t(`recipe.families.${option.family}`)}</div>
                  )}
                  <Radio value={option.id} disabled={!option.available || !option.ready} className="recipe__choice">
                    <span className="recipe__choice-name">
                      {option.slot === 'signature' && option.id === 0 ? t('recipe.noSignature') : option.name}
                      {!option.available && <Tag variant="filled">{t('common.unavailable')}</Tag>}
                      {option.available && !option.quantumSafe && (
                        <Tag color="red" variant="filled">{t('recipe.quantumBroken')}</Tag>
                      )}
                      {option.warning && option.warning !== 'noSender' && (
                        <Tooltip title={t(`recipe.warnings.${option.warning}`)}>
                          <WarningFilled className="recipe__warn-icon" />
                        </Tooltip>
                      )}
                    </span>
                    <span className="recipe__choice-desc">{t(`recipe.options.${option.key}`)}</span>
                  </Radio>
                </div>
              ))}
            </Radio.Group>
          </div>
        ))}
      </div>
    </Panel>
  )

  const summary = preview && (
    <Panel
      title={t('recipe.summary')}
      extra={<Tag className="recipe__code">{`01 09 ${groupHex(preview.summary.code, 2)}`}</Tag>}
    >
      <div className="recipe__name">{preview.summary.name}</div>
      <div className="recipe__badges">
        <Verdict ok={preview.summary.quantumSafe} label={t(preview.summary.quantumSafe ? 'recipe.quantumSafe' : 'recipe.notQuantumSafe')} />
        <Verdict ok={preview.summary.authenticatesSender} label={t(preview.summary.authenticatesSender ? 'recipe.provesSender' : 'recipe.noSender')} />
        <Verdict ok label={t('recipe.sealed')} />
      </div>

      <SizeStrip layout={preview.layout} />
      <p className="recipe__note">
        {t('recipe.envelopeSize', { bytes: preview.envelopeBytes, text: textBytes, overhead: preview.envelopeBytes - textBytes })}
      </p>

      {preview.summary.warnings.filter(code => code !== 'noSender').map(code => (
        <Alert key={code} className="recipe__gap" type="warning" showIcon title={t(`recipe.warnings.${code}`)} />
      ))}
    </Panel>
  )

  const keysPanel = (
    <div className="recipe__grid">
      <Panel title={t('recipe.recipientKeys')} hint={t('recipe.recipientKeysHint')}>
        {usesPassword ? (
          <EmptyState description={t('recipe.passwordNoKeys')} />
        ) : (
          <>
            <Button icon={<KeyOutlined />} onClick={() => void handleRecipientGenerate()} loading={recipientGeneration.loading}>
              {t('recipe.generateRecipient', { name: keySource?.name ?? '' })}
            </Button>
            {recipientGeneration.errorKey && <Alert className="recipe__gap-top" type="error" showIcon title={t(recipientGeneration.errorKey)} />}
            {recipientPair && <KeyView pair={recipientPair} onCopy={copy} />}
          </>
        )}
      </Panel>

      <Panel title={t('recipe.senderKeys')} hint={t('recipe.senderKeysHint')}>
        {!signs ? (
          <EmptyState description={t('recipe.noSigningNeeded')} />
        ) : (
          <>
            <Button icon={<KeyOutlined />} onClick={() => void handleSenderGenerate()} loading={senderGeneration.loading}>
              {t('recipe.generateSender', { name: find('signature', selection.signature)?.name ?? '' })}
            </Button>
            {senderGeneration.errorKey && <Alert className="recipe__gap-top" type="error" showIcon title={t(senderGeneration.errorKey)} />}
            {senderPair && <KeyView pair={senderPair} onCopy={copy} />}
          </>
        )}
      </Panel>
    </div>
  )

  const encryptPanel = (
    <div className="recipe__grid">
      <Panel title={t('common.encrypt')}>
        <Form layout="vertical" onFinish={handleEncrypt}>
          <Form.Item label={t('common.text')}>
            <Input.TextArea value={text} onChange={event => setText(event.target.value)} rows={3} />
          </Form.Item>

          {usesPassword ? (
            <Form.Item label={t('common.password')}>
              <Input.Password
                value={password}
                onChange={event => setPassword(event.target.value)}
                placeholder={t('password.passwordPlaceholder')}
                autoComplete="new-password"
              />
            </Form.Item>
          ) : (
            <Form.Item label={t('recipe.recipientPublicKey')} extra={t('recipe.recipientPublicKeyHint')}>
              <Input.TextArea
                value={publicKey}
                onChange={event => setPublicKey(event.target.value)}
                placeholder={t('keypair.publicKeyPlaceholder')}
                rows={4}
                className="recipe__mono"
              />
            </Form.Item>
          )}

          {signs && (
            <Form.Item label={t('recipe.signingKey')} extra={t('recipe.signingKeyHint')}>
              <Input.TextArea
                value={signingKey}
                onChange={event => setSigningKey(event.target.value)}
                placeholder={t('keypair.privateKeyPlaceholder')}
                rows={4}
                className="recipe__mono"
              />
            </Form.Item>
          )}

          <Button type="primary" htmlType="submit" icon={<LockOutlined />} loading={encryption.loading}>
            {t('common.encrypt')}
          </Button>
        </Form>
      </Panel>

      {encryption.data ? (
        <Panel
          title={t('password.share')}
          extra={
            <Button size="small" icon={<CopyOutlined />} onClick={() => void copy(encryption.data!.share)}>
              {t('common.copy')}
            </Button>
          }
        >
          <code className="recipe__share">{groupHex(encryption.data.share)}</code>
          <Descriptions size="small" column={1} className="recipe__gap-top">
            <Descriptions.Item label={t('recipe.recipeUsed')}>{encryption.data.summary.name}</Descriptions.Item>
            <Descriptions.Item label={t('recipe.envelopeTotal')}>{encryption.data.envelopeBytes} {t('common.bytes')}</Descriptions.Item>
            <Descriptions.Item label={t('recipe.elapsed')}>{encryption.data.ms} ms</Descriptions.Item>
            {encryption.data.signature && (
              <Descriptions.Item label={t('recipe.signedBy')}>
                <code>{encryption.data.signature.senderFingerprint}</code>
              </Descriptions.Item>
            )}
          </Descriptions>
          <HexStrip layout={encryption.data.layout} />
          <Button className="recipe__gap-top" icon={<UnlockOutlined />} onClick={moveToDecrypt}>
            {t('recipe.moveToDecrypt')}
          </Button>
        </Panel>
      ) : (
        <EmptyState description={t('recipe.noEnvelopeYet')} />
      )}
    </div>
  )

  const decryptPanel = (
    <div className="recipe__grid">
      <Panel title={t('common.decrypt')} hint={t('recipe.decryptHint')}>
        <Form layout="vertical" onFinish={handleDecrypt}>
          <Form.Item label={t('password.cipherLabel')}>
            <Input.TextArea
              value={cipherHex}
              onChange={event => setCipherHex(event.target.value)}
              placeholder={t('password.cipherPlaceholder')}
              rows={4}
              className="recipe__mono"
            />
          </Form.Item>

          {cipherHex.trim() && (
            detected && detectedKeySource ? (
              <Alert
                className="recipe__gap"
                type="info"
                showIcon
                title={t('recipe.detected', {
                  name: [detectedKeySource.name, find('cipher', detected.cipher)?.name, detectedSigner?.name].filter(Boolean).join(' + '),
                })}
              />
            ) : (
              <Alert className="recipe__gap" type="warning" showIcon title={t('recipe.notRecipe')} />
            )
          )}

          {detectedKeySource?.family === 'keypair' ? (
            <Form.Item label={t('keypair.privateKey')}>
              <Input.TextArea
                value={privateKey}
                onChange={event => setPrivateKey(event.target.value)}
                placeholder={t('keypair.privateKeyPlaceholder')}
                rows={4}
                className="recipe__mono"
              />
            </Form.Item>
          ) : (
            <Form.Item label={t('common.password')}>
              <Input.Password value={decryptPassword} onChange={event => setDecryptPassword(event.target.value)} autoComplete="off" />
            </Form.Item>
          )}

          {detectedSigner && (
            <Form.Item label={t('recipe.expectedSender')} extra={t('recipe.expectedSenderHint')}>
              <Input.TextArea
                value={senderPublicKey}
                onChange={event => setSenderPublicKey(event.target.value)}
                placeholder={t('keypair.publicKeyPlaceholder')}
                rows={4}
                className="recipe__mono"
              />
            </Form.Item>
          )}

          <Button type="primary" htmlType="submit" icon={<UnlockOutlined />} loading={decryption.loading}>
            {t('common.decrypt')}
          </Button>
        </Form>
      </Panel>

      {decryption.data ? (
        <Panel
          title={t('password.plainResult')}
          extra={
            <Button size="small" icon={<CopyOutlined />} onClick={() => void copy(decryption.data!.text)}>
              {t('common.copy')}
            </Button>
          }
        >
          <pre className="recipe__plain">{decryption.data.text}</pre>
          <SignatureVerdict result={decryption.data} />
          <Descriptions size="small" column={1} className="recipe__gap-top">
            <Descriptions.Item label={t('recipe.recipeUsed')}>{decryption.data.summary.name}</Descriptions.Item>
            <Descriptions.Item label={t('recipe.elapsed')}>{decryption.data.ms} ms</Descriptions.Item>
          </Descriptions>
          <HexStrip layout={decryption.data.layout} />
        </Panel>
      ) : (
        <EmptyState description={t('recipe.noPlainYet')} />
      )}
    </div>
  )

  const comparePanel = (
    <Panel title={t('recipe.compare')} hint={t('recipe.compareHint')}>
      <div className="recipe__compare-bar">
        <Segmented
          value={compareSize}
          onChange={value => setCompareSize(value as number)}
          options={[64, 1024, 16384, 262144].map(size => ({ value: size, label: formatBytes(size) }))}
        />
        <Button type="primary" icon={<BarChartOutlined />} loading={comparison.loading} onClick={() => void comparison.run(() => compareRecipes(compareSize))}>
          {comparison.loading ? t('recipe.comparing') : t('recipe.runCompare')}
        </Button>
      </div>
      {comparison.errorKey && <Alert className="recipe__gap-top" type="error" showIcon title={t(comparison.errorKey)} />}
      {comparison.data && <CompareTable result={comparison.data} current={selection} />}
    </Panel>
  )

  return (
    <Page title={t('recipe.title')} subtitle={t('recipe.subtitle')}>
      <NoticeStack
        notices={[
          loadErrorKey && { type: 'error', title: t(loadErrorKey) },
          encryption.errorKey && { type: 'error', title: t(encryption.errorKey) },
          decryption.errorKey && {
            type: isAuthenticationFailure(decryption.error) || isSignatureFailure(decryption.errorKey) ? 'warning' : 'error',
            title: t(decryption.errorKey),
          },
        ]}
      />

      <div className="recipe__top">
        {builder}
        {summary}
      </div>

      <Tabs
        activeKey={tab}
        onChange={setTab}
        items={[
          { key: 'keys', label: <span><KeyOutlined /> {t('recipe.tabs.keys')}</span>, children: keysPanel },
          { key: 'encrypt', label: <span><LockOutlined /> {t('recipe.tabs.encrypt')}</span>, children: encryptPanel },
          { key: 'decrypt', label: <span><UnlockOutlined /> {t('recipe.tabs.decrypt')}</span>, children: decryptPanel },
          { key: 'compare', label: <span><BarChartOutlined /> {t('recipe.tabs.compare')}</span>, children: comparePanel },
        ]}
      />
    </Page>
  )
}

// ── Küçük bileşenler ────────────────────────────────────────────────

function isSignatureFailure(errorKey: string | null) {
  return errorKey === 'errors.signatureInvalid' || errorKey === 'errors.senderMismatch'
}

function Verdict({ ok, label }: { ok: boolean; label: ReactNode }) {
  return (
    <span className={`recipe__verdict ${ok ? 'recipe__verdict--ok' : 'recipe__verdict--no'}`}>
      {ok ? <CheckCircleFilled /> : <CloseCircleFilled />}
      {label}
    </span>
  )
}

/** Zarfın parçaları, boyları oranında (önizleme: içerik yok). */
function SizeStrip({ layout }: { layout: RecipePart[] }) {
  const { t } = useTranslation()
  const total = layout.reduce((sum, part) => sum + part.bytes, 0) || 1

  return (
    <div className="recipe__strip-wrap">
      <div className="recipe__strip" role="img" aria-label={t('recipe.summary')}>
        {layout.filter(part => part.bytes > 0).map(part => (
          <Tooltip key={part.key} title={`${t(`recipe.parts.${part.key}`)} · ${part.bytes} ${t('common.bytes')}`}>
            <span
              className="recipe__strip-part"
              style={{ background: colors[part.kind], flexGrow: part.bytes, minWidth: Math.max(4, (part.bytes / total) * 100) }}
            />
          </Tooltip>
        ))}
      </div>
      <div className="recipe__legend">
        {layout.map(part => (
          <span key={part.key} className="recipe__chip">
            <span className="recipe__dot" style={{ background: colors[part.kind] }} />
            {t(`recipe.parts.${part.key}`)}
            <b>{part.bytes}</b>
          </span>
        ))}
      </div>
    </div>
  )
}

/** Gerçek zarf: parçalar renkli, uzun parçalar kısaltılmış. */
function HexStrip({ layout }: { layout: RecipePart[] }) {
  const { t } = useTranslation()
  const short = (hex: string) => (hex.length > 96 ? `${hex.slice(0, 64)}…${hex.slice(-16)}` : hex)

  return (
    <div className="recipe__hex">
      {layout.map(part => (
        <Tooltip key={part.key} title={`${t(`recipe.parts.${part.key}`)} · ${part.bytes} ${t('common.bytes')}`}>
          <span style={{ color: colors[part.kind] }}>{short(part.hex)}</span>
        </Tooltip>
      ))}
    </div>
  )
}

function KeyView({ pair, onCopy }: { pair: KeyPairResult; onCopy: (value: string) => Promise<void> }) {
  const { t } = useTranslation()

  return (
    <div className="recipe__keys">
      <Descriptions size="small" column={1}>
        <Descriptions.Item label={t('keypair.fingerprint')}><code>{pair.fingerprint}</code></Descriptions.Item>
        <Descriptions.Item label={t('recipe.algorithm')}>{pair.label}</Descriptions.Item>
        <Descriptions.Item label={t('recipe.elapsed')}>{pair.ms} ms</Descriptions.Item>
      </Descriptions>
      <div className="recipe__key-head">
        {t('keypair.publicKey')}
        <Button size="small" icon={<CopyOutlined />} onClick={() => void onCopy(pair.publicKey)}>{t('common.copy')}</Button>
      </div>
      <pre className="recipe__pem">{pair.publicKey.trim()}</pre>
      <div className="recipe__key-head">
        {t('keypair.privateKey')}
        <Button size="small" icon={<CopyOutlined />} onClick={() => void onCopy(pair.privateKey)}>{t('common.copy')}</Button>
      </div>
      <pre className="recipe__pem recipe__pem--secret">{pair.privateKey.trim()}</pre>
      <Alert type="warning" showIcon title={t('keypair.privateKeyHint')} />
    </div>
  )
}

function SignatureVerdict({ result }: { result: RecipeDecryptResult }) {
  const { t } = useTranslation()
  const signature = result.signature

  if (!signature) {
    return <Alert className="recipe__gap-top" type="info" showIcon title={t('recipe.verdict.unsigned')} />
  }

  return signature.senderMatched ? (
    <Alert
      className="recipe__gap-top"
      type="success"
      showIcon
      title={t('recipe.verdict.matched')}
      description={t('recipe.verdict.fingerprint', { algorithm: signature.algorithm, fingerprint: signature.senderFingerprint })}
    />
  ) : (
    <Alert
      className="recipe__gap-top"
      type="warning"
      showIcon
      title={t('recipe.verdict.validUnknown')}
      description={t('recipe.verdict.checkFingerprint', { algorithm: signature.algorithm, fingerprint: signature.senderFingerprint })}
    />
  )
}

function CompareTable({ result, current }: { result: RecipeCompareResult; current: RecipeSelection }) {
  const { t, i18n } = useTranslation()
  const number = (value: number, digits = 1) =>
    new Intl.NumberFormat(i18n.resolvedLanguage, { maximumFractionDigits: digits }).format(value)
  const isCurrent = (summary: RecipeSummary) =>
    summary.recipe.keySource === current.keySource && summary.recipe.cipher === current.cipher && summary.recipe.signature === current.signature

  const columns: TableColumnsType<RecipeCompareRow> = [
    {
      title: t('recipe.columns.recipe'),
      key: 'name',
      render: (_, row) => (
        <span className={row.available ? '' : 'recipe__muted'}>
          {row.summary.name}
          {isCurrent(row.summary) && <Tag color="blue" variant="filled" className="recipe__current">{t('recipe.yourRecipe')}</Tag>}
        </span>
      ),
      sorter: (a, b) => a.summary.name.localeCompare(b.summary.name),
    },
    {
      title: t('recipe.columns.overhead'),
      key: 'overhead',
      align: 'right',
      render: (_, row) => (row.available ? `${number(row.overheadBytes, 0)} ${t('common.bytes')}` : '—'),
      sorter: (a, b) => a.overheadBytes - b.overheadBytes,
    },
    {
      title: t('recipe.columns.encrypt'),
      key: 'encrypt',
      align: 'right',
      render: (_, row) => (row.available ? `${number(row.encryptMs, row.encryptMs < 1 ? 2 : 1)} ms` : '—'),
      sorter: (a, b) => a.encryptMs - b.encryptMs,
    },
    {
      title: t('recipe.columns.decrypt'),
      key: 'decrypt',
      align: 'right',
      render: (_, row) => (row.available ? `${number(row.decryptMs, row.decryptMs < 1 ? 2 : 1)} ms` : '—'),
      sorter: (a, b) => a.decryptMs - b.decryptMs,
    },
    {
      title: t('recipe.columns.quantum'),
      key: 'quantum',
      align: 'center',
      render: (_, row) => <Verdict ok={row.summary.quantumSafe} label="" />,
      filters: [
        { text: t('recipe.quantumSafe'), value: true },
        { text: t('recipe.notQuantumSafe'), value: false },
      ],
      onFilter: (value, row) => row.summary.quantumSafe === value,
    },
    {
      title: t('recipe.columns.sender'),
      key: 'sender',
      align: 'center',
      render: (_, row) => <Verdict ok={row.summary.authenticatesSender} label="" />,
      filters: [
        { text: t('recipe.provesSender'), value: true },
        { text: t('recipe.noSender'), value: false },
      ],
      onFilter: (value, row) => row.summary.authenticatesSender === value,
    },
  ]

  return (
    <>
      <p className="recipe__note">
        {t('recipe.compareDone', { count: result.rows.filter(row => row.available).length, size: formatBytes(result.textBytes), ms: number(result.totalMs, 0) })}
      </p>
      <Table
        rowKey={row => row.summary.code}
        size="small"
        columns={columns}
        dataSource={result.rows}
        pagination={false}
        scroll={{ x: 'max-content' }}
        rowClassName={row => (isCurrent(row.summary) ? 'recipe__row--current' : '')}
      />
    </>
  )
}

function formatBytes(bytes: number) {
  return bytes >= 1024 ? `${bytes / 1024} KB` : `${bytes} B`
}
