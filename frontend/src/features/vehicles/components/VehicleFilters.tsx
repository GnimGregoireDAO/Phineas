import type { VehicleStatus } from '../types'
import { messages, statusLabels } from '../messages'

interface VehicleFiltersProps {
  searchInput: string
  onSearchChange: (value: string) => void
  status?: VehicleStatus
  onStatusChange: (status?: VehicleStatus) => void
  sortBy: string
  onSortByChange: (sortBy: string) => void
  descending: boolean
  onDescendingChange: (descending: boolean) => void
}

const statuses = Object.keys(statusLabels) as VehicleStatus[]

function VehicleFilters({
  searchInput,
  onSearchChange,
  status,
  onStatusChange,
  sortBy,
  onSortByChange,
  descending,
  onDescendingChange,
}: VehicleFiltersProps) {
  return (
    <form
      className="vehicle-filters"
      onSubmit={(event) => event.preventDefault()}
      role="search"
    >
      <div className="vehicle-filter-field vehicle-filter-search">
        <label htmlFor="vehicle-search">{messages.searchLabel}</label>
        <input
          id="vehicle-search"
          onChange={(event) => onSearchChange(event.target.value)}
          placeholder={messages.searchPlaceholder}
          type="search"
          value={searchInput}
        />
      </div>

      <div className="vehicle-filter-field">
        <label htmlFor="vehicle-status">{messages.statusLabel}</label>
        <select
          id="vehicle-status"
          onChange={(event) =>
            onStatusChange((event.target.value || undefined) as VehicleStatus | undefined)
          }
          value={status ?? ''}
        >
          <option value="">{messages.statusAll}</option>
          {statuses.map((item) => (
            <option key={item} value={item}>
              {statusLabels[item]}
            </option>
          ))}
        </select>
      </div>

      <div className="vehicle-filter-field">
        <label htmlFor="vehicle-sort">{messages.sortLabel}</label>
        <select
          id="vehicle-sort"
          onChange={(event) => onSortByChange(event.target.value)}
          value={sortBy}
        >
          {Object.entries(messages.sortFields).map(([value, label]) => (
            <option key={value} value={value}>
              {label}
            </option>
          ))}
        </select>
      </div>

      <div className="vehicle-filter-field">
        <label htmlFor="vehicle-order">{descending ? '↓' : '↑'}</label>
        <select
          id="vehicle-order"
          onChange={(event) => onDescendingChange(event.target.value === 'true')}
          value={descending ? 'true' : 'false'}
        >
          <option value="false">{messages.orderAscending}</option>
          <option value="true">{messages.orderDescending}</option>
        </select>
      </div>
    </form>
  )
}

export default VehicleFilters
