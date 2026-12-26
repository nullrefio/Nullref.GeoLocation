import type { ZipInfo } from '../lib/api'

/** Shows the exact request behind a result, and what the API sent back. */
export function ApiPanel({ path, data }: { path: string; data: ZipInfo | null }) {
  const url = path.startsWith('http') ? path : `${window.location.origin}${path}`
  return (
    <details className="card api-panel">
      <summary>API request and response</summary>
      <p className="label">Request</p>
      <pre>
        <code>{`curl "${url}"`}</code>
      </pre>
      <p className="label">Response</p>
      <pre>
        <code>{data ? JSON.stringify(data, null, 2) : '404 Not Found: no match'}</code>
      </pre>
    </details>
  )
}
