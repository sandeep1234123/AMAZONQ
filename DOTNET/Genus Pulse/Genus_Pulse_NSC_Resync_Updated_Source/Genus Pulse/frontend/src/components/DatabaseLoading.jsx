export default function DatabaseLoading({ message = 'Loading data', className = '' }) {
  return (
    <div
      className={`database-loading ${className}`.trim()}
      role="status"
      aria-live="polite"
      aria-busy="true"
    >
      <span className="database-loading__spinner" aria-hidden="true" />
      <div className="database-loading__content" aria-hidden="true">
        <p className="database-loading__message">{message}</p>
        <span className="database-loading__bar" />
        <span className="database-loading__bar" />
      </div>
    </div>
  )
}
