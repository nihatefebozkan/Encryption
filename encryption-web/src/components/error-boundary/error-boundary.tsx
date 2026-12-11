import { Component } from 'react'
import type { ErrorInfo, ReactNode } from 'react'
import { Alert, Button } from 'antd'
import './styles/index.css'

type Props = {
  children: ReactNode
  /** Değişince hata ekranı sıfırlanır; genelde adres yolu verilir. */
  resetKey?: string
}

type State = { failed: boolean }

export default class ErrorBoundary extends Component<Props, State> {
  state: State = { failed: false }

  static getDerivedStateFromError(): State {
    return { failed: true }
  }

  componentDidCatch(error: Error, info: ErrorInfo) {
    console.error('Unhandled render error', error, info)
  }

  componentDidUpdate(previous: Props) {
    if (this.state.failed && previous.resetKey !== this.props.resetKey) {
      this.setState({ failed: false })
    }
  }

  render() {
    if (!this.state.failed) return this.props.children

    return (
      <div className="error-boundary">
        <Alert
          type="error"
          showIcon
          title="Bir şeyler ters gitti / Something went wrong"
          action={<Button onClick={() => window.location.reload()}>Yenile / Reload</Button>}
        />
      </div>
    )
  }
}
