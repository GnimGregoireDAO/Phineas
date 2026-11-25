import { transactionMessages } from '../messages'
import type { Transaction, TransactionStatus } from '../types'

export function TransactionStatusBadge({ status }: { status: TransactionStatus }) {
  return (
    <span className={`transaction-badge transaction-badge-${status.toLowerCase()}`}>
      {transactionMessages.status[status]}
    </span>
  )
}

export function PaymentBadge({ transaction }: { transaction: Transaction }) {
  if (!transaction.payment) {
    return <span>{transactionMessages.notApplicable}</span>
  }

  return transaction.payment.isPaid ? (
    <span className="transaction-badge transaction-badge-paid">{transactionMessages.paid}</span>
  ) : (
    <span className="transaction-badge transaction-badge-unpaid">{transactionMessages.unpaid}</span>
  )
}