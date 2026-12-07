import { currentLocale } from '../../i18n'
import { useCalling } from './callingContext'
import { callingMessages as labels } from './messages'
import type { CallHistoryResponse } from './types'

export function CallHistoryEntry({ entry, userId }: {
  entry: CallHistoryResponse
  userId: string
}) {
  const calling = useCalling()
  const date = new Intl.DateTimeFormat(currentLocale(), { dateStyle: 'short', timeStyle: 'short' })
    .format(new Date(entry.createdAt))
  const duration = entry.connectedAt === null ? null
    : [Math.floor(entry.durationSeconds / 60), entry.durationSeconds % 60]
      .map((number) => String(number).padStart(2, '0')).join(':')
  return (
    <article className="calling-history-entry">
      <strong>{entry.callerId === userId ? labels.outgoing : labels.incoming}</strong>
      <span>{labels.type[entry.type]} · {labels.status[entry.status]}</span>
      <time dateTime={entry.createdAt}>{date}</time>
      {duration && <span>{duration}</span>}
      {entry.status === 'Missed' && <>
        <button type="button" disabled={calling?.busy} onClick={() => calling?.startCall(entry.conversationId, entry.type)}>
          {labels.callAgain}
        </button>
        {entry.isMissedCallUnread && (
          <button type="button" onClick={() => calling?.markMissedRead(entry.id)}>{labels.markRead}</button>
        )}
      </>}
    </article>
  )
}
