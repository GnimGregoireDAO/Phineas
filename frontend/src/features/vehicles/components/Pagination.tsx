import i18n from '../../../i18n'
import { messages } from '../messages'

interface PaginationProps {
  page: number
  pageSize: number
  totalCount: number
  onPageChange: (page: number) => void
}

function Pagination({ page, pageSize, totalCount, onPageChange }: PaginationProps) {
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize))
  const first = totalCount === 0 ? 0 : (page - 1) * pageSize + 1
  const last = Math.min(totalCount, page * pageSize)

  return (
    <nav aria-label={i18n.t('pagination')} className="vehicle-pagination">
      <p className="vehicle-pagination-summary">
        {messages.showing(first, last, totalCount)} · {messages.pageOf(page, totalPages)}
      </p>
      <div className="vehicle-pagination-buttons">
        <button
          disabled={page <= 1}
          onClick={() => onPageChange(page - 1)}
          type="button"
        >
          {messages.previous}
        </button>
        <button
          disabled={page >= totalPages}
          onClick={() => onPageChange(page + 1)}
          type="button"
        >
          {messages.next}
        </button>
      </div>
    </nav>
  )
}

export default Pagination
