import { useState } from 'react'
import { currentLanguage } from '../../../i18n'
import { listingMessages } from '../messages'
import type { Announcement } from '../types'
import { useAnnouncements } from '../useAnnouncements'
import '../listings.css'

interface AnnouncementListProps {
  vehicleId?: string
  refreshVersion: number
}

function getStatusLabel(status: Announcement['status']) {
  switch (status) {
    case 'Draft':
      return listingMessages.statusDraft
    case 'Published':
      return listingMessages.statusPublished
    case 'Archived':
      return listingMessages.statusArchived
  }
}

function AnnouncementList({ vehicleId, refreshVersion }: AnnouncementListProps) {
  const [page, setPage] = useState(1)
  const { state, reload } = useAnnouncements(vehicleId, page, refreshVersion)

  const scoped = Boolean(vehicleId)
  const title = scoped ? listingMessages.announcementsTitle : listingMessages.allAnnouncementsTitle
  const emptyMessage = scoped
    ? listingMessages.announcementsEmpty
    : listingMessages.allAnnouncementsEmpty

  return (
    <section className="panel announcement-list">
      <h2>{title}</h2>

      {state.status === 'loading' && <p role="status">{listingMessages.announcementsLoading}</p>}

      {state.status === 'error' && (
        <div className="form-banner" role="alert">
          <p>{listingMessages.announcementsError}</p>
          <button onClick={reload} type="button">
            {listingMessages.retry}
          </button>
        </div>
      )}

      {state.status === 'ready' && (
        <>
          {state.data.items.length === 0 ? (
            <p>{emptyMessage}</p>
          ) : (
            <div className="announcement-items">
              {state.data.items.map((item) => (
                <article className="announcement-card" key={item.id}>
                  <div className="announcement-header">
                    <h3>{item.title}</h3>
                    <span className={`announcement-status ${item.status.toLowerCase()}`}>
                      {getStatusLabel(item.status)}
                    </span>
                  </div>
                  <p className="announcement-description">{item.description}</p>
                  <p className="announcement-date">
                    {listingMessages.createdOn}{' '}
                    {new Date(item.createdAt).toLocaleString(currentLanguage())}
                  </p>
                </article>
              ))}
            </div>
          )}

          <div className="announcement-pagination">
            <button disabled={page === 1} onClick={() => setPage(page - 1)} type="button">
              {listingMessages.previousPage}
            </button>
            <span>{listingMessages.pageLabel(page)}</span>
            <button
              disabled={page >= Math.ceil(state.data.totalCount / state.data.pageSize)}
              onClick={() => setPage(page + 1)}
              type="button"
            >
              {listingMessages.nextPage}
            </button>
          </div>
        </>
      )}
    </section>
  )
}

export default AnnouncementList